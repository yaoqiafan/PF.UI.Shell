using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace PF.UI.Controls;

/// <summary>水滴的外观。长度是设备无关像素。</summary>
internal struct LiquidLook
{
    /// <summary>底色：垫在背景（文字、图标）下面，所以文字不会被冲淡。支持纯色和线性渐变（取首尾两个颜色）。</summary>
    public Brush? Fill;

    /// <summary>盖在背景上面的着色，透明度是浓度。背景不透明时只有它能看见。</summary>
    public Color Tint;

    /// <summary>水滴里文字换成的颜色；null 时不换。</summary>
    public Brush? Ink;

    /// <summary>文字原来的颜色，只换这个颜色，彩色图标和图片不动。</summary>
    public Brush? InkSource;

    /// <summary>最外沿的折射位移。</summary>
    public double Refraction;

    /// <summary>边缘弧面的宽度。</summary>
    public double Bezel;

    /// <summary>高光强度，0～1。</summary>
    public double Highlight;

    /// <summary>外沿描暗的强度，0～1：浅色底上靠它看出边界。</summary>
    public double Edge;

    /// <summary>投影强度，0～1。</summary>
    public double Shadow;

    /// <summary>投影淡出范围。</summary>
    public double ShadowSize;

    /// <summary>不跟随全局不透明度（开关的圆钮：停着时要是实心）。</summary>
    public bool IsSolid;
}

/// <summary>
///     会融合的玻璃水滴：三块圆角矩形，接缝处圆滑过渡。
///     只是一个绘图层，由 <see cref="SlidingIndicator" />、<see cref="SliderTip" /> 挂在自己下面，不参与布局。
/// </summary>
internal sealed class LiquidDrop : DrawingVisual
{
    /// <summary>显卡纹理有上限，也没必要画屏幕外的部分。</summary>
    private const double MaxExtent = 2000;

    private readonly LiquidGlassEffect _effect = new();

    private readonly VisualBrush _brush = new()
    {
        ViewboxUnits = BrushMappingMode.Absolute,
        ViewportUnits = BrushMappingMode.Absolute,
        Stretch = Stretch.Fill,
        AutoLayoutContent = false
    };

    private Rect _region = Rect.Empty;

    /// <summary>画出水滴。</summary>
    /// <param name="owner">挂着这个绘图层的元素，坐标都以它为准。</param>
    /// <param name="backdrop">玻璃背后的元素，不能包含 owner；null 时只有底色。不在可视树里的绘图层，坐标与 owner 相同。</param>
    /// <param name="state">三块的位置、大小、圆角和合并范围。</param>
    /// <param name="look">外观。</param>
    /// <param name="reserve">动画期间预留的范围，避免每一帧都换大小；停着时是 <see cref="LiquidReserve.None" />。</param>
    public void Render(FrameworkElement owner, Visual? backdrop, in LiquidState state, in LiquidLook look, in LiquidReserve reserve)
    {
        var region = Rect.Union(Rect.Union(state.A, state.B), reserve.Area);
        var margin = Math.Ceiling(look.ShadowSize + Math.Max(state.Merge, reserve.Merge) / 4 + 2);
        region.Inflate(margin, margin);
        region = SnapToDevice(owner, region);
        if (region.Width <= 0 || region.Height <= 0 || region.Width > MaxExtent || region.Height > MaxExtent)
        {
            Clear();
            return;
        }

        // 着色完全不透明时（停着的开关圆钮）背景看不见，断开引用，背景变化就不会带着这里重画
        if (look.Tint.A == 255)
        {
            backdrop = null;
        }

        _brush.Visual = backdrop;
        // VisualBrush 的绝对坐标包含背景元素自己的偏移，所以换算到它父元素的坐标系
        if (backdrop != null && VisualTreeHelper.GetParent(backdrop) is Visual parent)
        {
            var viewbox = owner.TransformToVisual(parent).TransformBounds(region);
            if (viewbox != _brush.Viewbox)
            {
                _brush.Viewbox = viewbox;
            }
        }
        else if (backdrop != null)
        {
            _brush.Viewbox = region;
        }

        if (region != _region)
        {
            _region = region;
            _brush.Viewport = region;
            using var context = RenderOpen();
            // 透明矩形保证没有背景时这一层仍有大小
            context.DrawRectangle(Brushes.Transparent, null, region);
            context.DrawRectangle(_brush, null, region);
        }

        _effect.ElementSize = region.Size;
        _effect.BoxA = ToBox(state.A, region);
        _effect.BoxB = ToBox(state.B, region);
        _effect.BoxC = ToBox(state.C, region);
        _effect.Blocks = state.IsSingle ? 1 : 3;
        _effect.Shape = new Point4D(state.RadiusA, state.RadiusB, state.Merge, look.Bezel * LiquidGlassOptions.BezelWidth);
        _effect.Optics = new Point4D(look.Refraction * LiquidGlassOptions.Refraction, 0.1 * LiquidGlassOptions.Dispersion,
            look.Highlight * LiquidGlassOptions.Highlight, look.Shadow * LiquidGlassOptions.Shadow);
        _effect.Finish = new Point4D(look.ShadowSize, look.ShadowSize / 5, 1, look.Edge);
        _effect.Tint = look.IsSolid ? look.Tint : LiquidGlassOptions.Fade(look.Tint);
        var (top, bottom) = GetColors(look.Fill);
        // 底色一直按不透明画，主题画刷自带的透明度不看；透明只由全局参数决定
        top.A = 255;
        _effect.FillTop = look.IsSolid ? top : LiquidGlassOptions.Fade(top);
        _effect.FillBottom = bottom;
        var recolor = look is { Ink: SolidColorBrush ink, InkSource: SolidColorBrush source }
                      && IsReadable(ink.Color, source.Color, top, LiquidGlassOptions.Opacity);
        _effect.Ink = recolor ? ((SolidColorBrush) look.Ink!).Color : Colors.Transparent;
        _effect.InkSource = recolor ? ((SolidColorBrush) look.InkSource!).Color : Colors.Black;
        _effect.Attach();
        Effect = _effect;
    }

    /// <summary>不再显示，并放开对背景的引用。</summary>
    public void Clear()
    {
        if (_region.IsEmpty)
        {
            return;
        }

        _region = Rect.Empty;
        _brush.Visual = null;
        Effect = null;
        _effect.Detach();
        using var context = RenderOpen();
    }

    /// <summary>
    ///     底色变淡后，换上的文字颜色还看不看得清。真正的背后是什么颜色不知道，按文字原来的颜色推断：深色字压在浅底上，反之亦然。
    /// </summary>
    private static bool IsReadable(Color ink, Color source, Color fill, double opacity)
    {
        if (opacity >= 1)
        {
            return true;
        }

        var behind = GetLuminance(source) < 0.4 ? 1.0 : 0.02;
        var back = GetLuminance(fill) * opacity + behind * (1 - opacity);
        var contrast = GetContrast(GetLuminance(ink), back);
        return contrast >= 3 || contrast >= GetContrast(GetLuminance(source), back);
    }

    private static double GetContrast(double a, double b) => (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);

    private static double GetLuminance(Color color) => 0.2126 * color.ScR + 0.7152 * color.ScG + 0.0722 * color.ScB;

    private static Point4D ToBox(Rect rect, Rect region) => new(
        rect.X + rect.Width / 2 - region.X, rect.Y + rect.Height / 2 - region.Y, rect.Width / 2, rect.Height / 2);

    private static (Color Top, Color Bottom) GetColors(Brush? brush) => brush switch
    {
        SolidColorBrush solid => (solid.Color, solid.Color),
        LinearGradientBrush { GradientStops: { Count: > 0 } stops } => (stops[0].Color, stops[^1].Color),
        _ => (Colors.White, Colors.White)
    };

    /// <summary>
    ///     把范围对齐到屏幕像素。玻璃里的文字是背景的一份拷贝，差半个像素就会发虚。
    ///     所在位置有缩放或旋转时（例如 Viewbox 里的开关）无从对齐，保持原样。
    /// </summary>
    private static Rect SnapToDevice(FrameworkElement owner, Rect rect)
    {
        if (PresentationSource.FromVisual(owner) is not { RootVisual: { } root, CompositionTarget: { } target }
            || owner.TransformToAncestor(root) is not MatrixTransform { Matrix: { M11: 1, M12: 0, M21: 0, M22: 1 } matrix })
        {
            return rect;
        }

        var scaleX = target.TransformToDevice.M11;
        var scaleY = target.TransformToDevice.M22;
        var left = Math.Floor((rect.Left + matrix.OffsetX) * scaleX) / scaleX - matrix.OffsetX;
        var top = Math.Floor((rect.Top + matrix.OffsetY) * scaleY) / scaleY - matrix.OffsetY;
        var right = Math.Ceiling((rect.Right + matrix.OffsetX) * scaleX) / scaleX - matrix.OffsetX;
        var bottom = Math.Ceiling((rect.Bottom + matrix.OffsetY) * scaleY) / scaleY - matrix.OffsetY;
        return new Rect(left, top, right - left, bottom - top);
    }
}
