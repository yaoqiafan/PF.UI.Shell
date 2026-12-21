using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace PF.UI.Controls;

/// <summary>
/// <see cref="ImageViewer"/> 大图模式（<see cref="ImageViewer.DecodeMaxSide"/> &gt; 0）的后台解码：
/// 按长边上限等比降采样解码（WIC 边解边缩，不先铺满原图内存）、冻结后可跨线程交给 UI；
/// 最近解过的几张按字节预算留在内存里，切页、切回同一张不用重解；同时解码的张数受限。
/// </summary>
internal static class ImageDecodeService
{
    /// <summary>默认内存缓存上限（字节，按解码后像素算）。</summary>
    internal const long DefaultCacheBudgetBytes = 384L * 1024 * 1024;

    private static long _cacheBudgetBytes = DefaultCacheBudgetBytes;

    /// <summary>内存缓存上限（字节）。调小时立即按新上限清掉最久没用的；0 表示不缓存。</summary>
    internal static long CacheBudgetBytes
    {
        get => Interlocked.Read(ref _cacheBudgetBytes);
        set
        {
            Interlocked.Exchange(ref _cacheBudgetBytes, Math.Max(0, value));
            Trim(Math.Max(0, value));
        }
    }

    /// <summary>当前缓存占用（字节）。</summary>
    internal static long CachedBytes
    {
        get
        {
            lock (CacheLock) return _cacheBytes;
        }
    }

    /// <summary>清掉最久没用的缓存，直到占用不超过 <paramref name="targetBytes"/>（0 即全部清空）。</summary>
    internal static void Trim(long targetBytes)
    {
        lock (CacheLock)
        {
            while (_cacheBytes > targetBytes && Cache.Count > 0)
            {
                _cacheBytes -= Cache.Last!.Value.Bytes;
                Cache.RemoveLast();
            }
        }
    }

    /// <summary>清空全部缓存。</summary>
    internal static void Clear() => Trim(0);

    /// <summary>同时解码的张数：大 PNG 解一张就吃满一个核，几张一起解反而谁都慢。</summary>
    private static readonly SemaphoreSlim DecodeGate = new(2, 2);

    /// <summary>一次解码的结果：显示用的位图 + 原图像素尺寸（缩放比例按原图算）。</summary>
    internal sealed record Decoded(BitmapFrame Frame, int OriginalWidth, int OriginalHeight);

    /// <summary>查缓存；同一路径文件被重写后修改时间变了，自然不命中。</summary>
    public static Decoded? TryGetCached(string path, int maxSide)
    {
        var key = CacheKey(path, maxSide);
        if (key == null) return null;
        lock (CacheLock)
        {
            for (var node = Cache.First; node != null; node = node.Next)
            {
                if (node.Value.Key != key) continue;
                Cache.Remove(node);
                Cache.AddFirst(node);
                return node.Value.Item;
            }
        }
        return null;
    }

    /// <summary>
    /// 后台解码（排队受 <see cref="DecodeGate"/> 限制）。<paramref name="isStale"/> 在拿到解码名额后、真正开解前
    /// 再问一次调用方是否还需要（控件可能已经换了图），不需要就返回 null。解码失败也返回 null。
    /// </summary>
    public static async Task<Decoded?> DecodeAsync(string path, int maxSide, Func<Task<bool>> isStale)
    {
        var key = CacheKey(path, maxSide);
        await DecodeGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (key != null && TryGetCached(path, maxSide) is { } hit) return hit;
            if (await isStale().ConfigureAwait(false)) return null;

            var decoded = await Task.Run(() => Decode(path, maxSide)).ConfigureAwait(false);
            if (key != null) AddCached(key, decoded);
            return decoded;
        }
        catch
        {
            return null;
        }
        finally
        {
            DecodeGate.Release();
        }
    }

    private static Decoded Decode(string path, int maxSide)
    {
        int width, height;
        using (var head = OpenShared(path))
        {
            var decoder = BitmapDecoder.Create(head,
                BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
            width = decoder.Frames[0].PixelWidth;
            height = decoder.Frames[0].PixelHeight;
        }

        using var stream = OpenShared(path);
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.StreamSource = stream;
        bmp.CacheOption = BitmapCacheOption.OnLoad;   // 解完即释放文件，不锁原图
        bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        if (Math.Max(width, height) > maxSide)
        {
            if (width >= height) bmp.DecodePixelWidth = maxSide;
            else bmp.DecodePixelHeight = maxSide;
        }
        bmp.EndInit();
        bmp.Freeze();

        var frame = BitmapFrame.Create(bmp);
        frame.Freeze();
        return new Decoded(frame, width, height);
    }

    private static FileStream OpenShared(string path)
        => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    #region 缓存（最近使用的留下）

    private static readonly object CacheLock = new();
    private static readonly LinkedList<(string Key, Decoded Item, long Bytes)> Cache = new();
    private static long _cacheBytes;

    private static string? CacheKey(string path, int maxSide)
    {
        try { return $"{path}|{File.GetLastWriteTimeUtc(path).Ticks}|{maxSide}"; }
        catch { return null; }
    }

    private static void AddCached(string key, Decoded item)
    {
        var f = item.Frame;
        long bytes = (long)f.PixelWidth * f.PixelHeight * Math.Max(1, f.Format.BitsPerPixel / 8);
        lock (CacheLock)
        {
            for (var node = Cache.First; node != null; node = node.Next)
                if (node.Value.Key == key) return;

            var budget = CacheBudgetBytes;
            if (budget <= 0) return;

            Cache.AddFirst((key, item, bytes));
            _cacheBytes += bytes;
            while (_cacheBytes > budget && Cache.Count > 1)
            {
                _cacheBytes -= Cache.Last!.Value.Bytes;
                Cache.RemoveLast();
            }
        }
    }

    #endregion
}
