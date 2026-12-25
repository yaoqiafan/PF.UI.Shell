using System;
using System.Runtime.InteropServices;
using System.Windows.Media;

using PF.UI.Shared.Tools.Interop;

using PF.UI.Shared.Data;
namespace PF.UI.Controls;

public class GlowBitmap : DisposableObject
{
    public const int GlowBitmapPartCount = 16;

    private const int BytesPerPixelBgra32 = 4;

    private static readonly CachedBitmapInfo[] _transparencyMasks = new CachedBitmapInfo[GlowBitmapPartCount];

    private readonly InteropValues.BITMAPINFO _bitmapInfo;

    private readonly IntPtr _pbits;

    public GlowBitmap(IntPtr hdcScreen, int width, int height)
    {
        _bitmapInfo.biSize = Marshal.SizeOf(typeof(InteropValues.BITMAPINFOHEADER));
        _bitmapInfo.biPlanes = 1;
        _bitmapInfo.biBitCount = 32;
        _bitmapInfo.biCompression = 0;
        _bitmapInfo.biXPelsPerMeter = 0;
        _bitmapInfo.biYPelsPerMeter = 0;
        _bitmapInfo.biWidth = width;
        _bitmapInfo.biHeight = -height;

        Handle = InteropMethods.CreateDIBSection(
            hdcScreen,
            ref _bitmapInfo,
            0u,
            out _pbits,
            IntPtr.Zero,
            0u);
    }

    public IntPtr Handle { get; }

    public IntPtr DIBits => _pbits;

    public int Width => _bitmapInfo.biWidth;

    public int Height => -_bitmapInfo.biHeight;

    protected override void DisposeNativeResources() => InteropMethods.DeleteObject(Handle);

    private static byte PremultiplyAlpha(byte channel, byte alpha) => (byte) (channel * alpha / 255.0);

    public static GlowBitmap Create(GlowDrawingContext drawingContext, GlowBitmapPart bitmapPart, Color color)
    {
        var orCreateAlphaMask =
            GetOrCreateAlphaMask(bitmapPart);

        var glowBitmap =
            new GlowBitmap(
                drawingContext.ScreenDC,
                orCreateAlphaMask.Width,
                orCreateAlphaMask.Height);

        for (var i = 0; i < orCreateAlphaMask.DIBits.Length; i += BytesPerPixelBgra32)
        {
            var b = orCreateAlphaMask.DIBits[i + 3];
            var val = PremultiplyAlpha(color.R, b);
            var val2 = PremultiplyAlpha(color.G, b);
            var val3 = PremultiplyAlpha(color.B, b);
            Marshal.WriteByte(glowBitmap.DIBits, i, val3);
            Marshal.WriteByte(glowBitmap.DIBits, i + 1, val2);
            Marshal.WriteByte(glowBitmap.DIBits, i + 2, val);
            Marshal.WriteByte(glowBitmap.DIBits, i + 3, b);
        }

        return glowBitmap;
    }

    private static CachedBitmapInfo GetOrCreateAlphaMask(GlowBitmapPart bitmapPart)
    {
        if (_transparencyMasks[(int) bitmapPart] == null)
        {
            _transparencyMasks[(int) bitmapPart] = CreateAlphaMask(bitmapPart);
        }

        return _transparencyMasks[(int) bitmapPart];
    }

    /// <summary>
    ///     发光遮罩：只用透明度，离窗口边缘越远越淡。四个角 9×9、按到角点的距离算，
    ///     其余各段沿边方向都一样，1 像素就够，画的时候拉伸。
    /// </summary>
    private static CachedBitmapInfo CreateAlphaMask(GlowBitmapPart part)
    {
        const int depth = GlowEdge.GlowDepth;
        const double edgeAlpha = 150;

        var name = part.ToString();
        var isCorner = name.StartsWith("Corner", StringComparison.Ordinal);
        var isLeft = isCorner ? name.EndsWith("Left", StringComparison.Ordinal) : name.StartsWith("Left", StringComparison.Ordinal);
        var isRight = isCorner ? !isLeft : name.StartsWith("Right", StringComparison.Ordinal);
        var isTop = name.StartsWith(isCorner ? "CornerTop" : "Top", StringComparison.Ordinal);
        var isBottom = name.StartsWith(isCorner ? "CornerBottom" : "Bottom", StringComparison.Ordinal);

        var width = isLeft || isRight ? depth : 1;
        var height = isTop || isBottom ? depth : 1;
        var bits = new byte[BytesPerPixelBgra32 * width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var dx = isLeft ? depth - x - 0.5 : isRight ? x + 0.5 : 0;
                var dy = isTop ? depth - y - 0.5 : isBottom ? y + 0.5 : 0;
                var fade = Math.Max(0, 1 - Math.Sqrt(dx * dx + dy * dy) / depth);
                bits[BytesPerPixelBgra32 * (y * width + x) + 3] = (byte) (edgeAlpha * fade * fade);
            }
        }

        return new CachedBitmapInfo(bits, width, height);
    }

    private sealed class CachedBitmapInfo
    {
        public readonly byte[] DIBits;
        public readonly int Height;
        public readonly int Width;

        public CachedBitmapInfo(byte[] diBits, int width, int height)
        {
            Width = width;
            Height = height;
            DIBits = diBits;
        }
    }
}
