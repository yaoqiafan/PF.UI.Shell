using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace PF.UI.Controls;

/// <summary>
///     对一张小图模糊一次（WallpaperBackdrop 的壁纸、DialogOverlay 的背景快照共用）。
///     只在处理时用一次 BlurEffect 渲染到位图，结果冻结后当普通图片显示，没有持续开销。
/// </summary>
internal static class BitmapBlur
{
    /// <summary>四周各多画一圈，避免边缘被模糊成透明发暗。</summary>
    public static BitmapSource Blur(BitmapSource source, double radius)
    {
        var width = source.PixelWidth;
        var height = source.PixelHeight;
        var visual = new DrawingVisual { Effect = new BlurEffect { Radius = radius, KernelType = KernelType.Gaussian } };
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(source, new Rect(-radius, -radius, width + radius * 2, height + radius * 2));
        }

        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        target.Freeze();
        return target;
    }
}
