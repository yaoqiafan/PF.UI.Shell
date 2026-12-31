using System;
using System.Windows;
using System.Windows.Media;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     一圈玻璃高光：左上和右下亮，中间暗，内侧有一道很淡的反光。只是几条描边，没有着色器，
///     可以放心用在很多行上（多选的表格）。放在底色上面、内容下面或上面都行，不接收鼠标。
/// </summary>
public class LiquidRim : FrameworkElement
{
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius), typeof(CornerRadius), typeof(LiquidRim),
        new FrameworkPropertyMetadata(new CornerRadius(6), FrameworkPropertyMetadataOptions.AffectsRender));

    static LiquidRim() => IsHitTestVisibleProperty.OverrideMetadata(typeof(LiquidRim), new UIPropertyMetadata(false));

    /// <summary>圆角，只取左上角的值。</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius) GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public static readonly DependencyProperty AccentProperty = DependencyProperty.Register(
        nameof(Accent), typeof(Brush), typeof(LiquidRim),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>最外一圈的颜色，半透明地画，浅色底上靠它看出边界；只认纯色画刷，不设时没有这一圈。</summary>
    public Brush? Accent
    {
        get => (Brush?) GetValue(AccentProperty);
        set => SetValue(AccentProperty, value);
    }

    // 画笔固定不变，所有行共用；深色底上同样的白会显得很硬，所以减半
    private static readonly (Pen Shine, Pen Glow) Light = CreatePens(1);
    private static readonly (Pen Shine, Pen Glow) Dark = CreatePens(0.45);

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (ActualWidth < 6 || ActualHeight < 6)
        {
            return;
        }

        var accent = (Accent as SolidColorBrush)?.Color;
        if (accent is { } color)
        {
            var brush = new SolidColorBrush(Color.FromArgb((byte) (color.A * 0.5), color.R, color.G, color.B));
            Stroke(new Pen(brush, 1), 0.5);
        }

        var pens = ThemeManager.IsDark ? Dark : Light;
        Stroke(pens.Glow, 2.25);
        Stroke(pens.Shine, accent == null ? 0.5 : 1.5);
        return;

        void Stroke(Pen pen, double inset)
        {
            var rect = new Rect(inset, inset, ActualWidth - inset * 2, ActualHeight - inset * 2);
            // 扁平风格的行是直角，高光仍带一点圆角才像玻璃
            var r = Math.Max(0, Math.Max(CornerRadius.TopLeft, 5) - inset);
            drawingContext.DrawRoundedRectangle(null, pen, rect, r, r);
        }
    }

    private static (Pen Shine, Pen Glow) CreatePens(double strength) => (
        CreatePen(1, strength, (0xF0, 0), (0x60, 0.35), (0x40, 0.65), (0xB0, 1)),
        CreatePen(2.5, strength, (0x70, 0), (0x20, 0.4), (0x18, 0.6), (0x48, 1)));

    private static Pen CreatePen(double thickness, double strength, params (byte Alpha, double Offset)[] stops)
    {
        // 斜向渐变：宽的一行上，左上和右下各亮一段
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        foreach (var (alpha, offset) in stops)
        {
            brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte) (alpha * strength), 255, 255, 255), offset));
        }

        var pen = new Pen(brush, thickness);
        pen.Freeze();
        return pen;
    }
}
