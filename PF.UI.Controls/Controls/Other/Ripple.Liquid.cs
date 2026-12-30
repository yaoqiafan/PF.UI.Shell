using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>液态玻璃质感下的按压反馈，代替水波纹。</summary>
/// <remarks>
///     按下处亮起一团柔光，跟着指针走，松开淡出；按钮同时像果冻一样压扁一点，松开弹回。
///     自己就是滑动选中块的子项（按钮组、胶囊选项卡、侧边菜单的叶子项）不加，水滴流过来已经是反馈。
/// </remarks>
public partial class Ripple
{
    private static readonly DependencyProperty GlowProperty = DependencyProperty.Register(
        "Glow", typeof(double), typeof(Ripple), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private bool _liquidPressed;
    private Point _glowCenter;
    private FrameworkElement? _squashed;
    private ScaleTransform? _squash;

    private void PressLiquid(Point point)
    {
        if (IsLiquidItem())
        {
            return;
        }

        _liquidPressed = true;
        _glowCenter = point;
        PressedInstances.Add(this);
        BeginAnimation(GlowProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(90)));

        if (TemplatedParent is not ButtonBase { ActualWidth: > 0, ActualHeight: > 0 } button
            || VisualTreeHelper.GetChildrenCount(button) == 0
            || VisualTreeHelper.GetChild(button, 0) is not FrameworkElement root)
        {
            return;
        }

        if (!ReferenceEquals(_squashed, root))
        {
            // 模板根元素自己带变换的不动它
            if (root.RenderTransform is not { Value.IsIdentity: true })
            {
                return;
            }

            _squashed = root;
            _squash = new ScaleTransform();
            root.RenderTransformOrigin = new Point(0.5, 0.5);
            root.RenderTransform = _squash;
        }

        // 每边最多缩进 3 px 左右，大按钮不会晃得厉害
        Squash(ScaleTransform.ScaleXProperty, 1 - Math.Min(0.05, 6 / button.ActualWidth), null, 90);
        Squash(ScaleTransform.ScaleYProperty, 1 - Math.Min(0.08, 4 / button.ActualHeight), null, 90);
    }

    private void ReleaseLiquid()
    {
        _liquidPressed = false;
        BeginAnimation(GlowProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(260)));
        if (_squash == null)
        {
            return;
        }

        // 横竖弹回的快慢不同，看着是软的
        Squash(ScaleTransform.ScaleXProperty, 1, new ElasticEase { Oscillations = 1, Springiness = 5 }, 380);
        Squash(ScaleTransform.ScaleYProperty, 1, new ElasticEase { Oscillations = 2, Springiness = 5 }, 440);
    }

    private void Squash(DependencyProperty property, double to, IEasingFunction? ease, double milliseconds) =>
        _squash?.BeginAnimation(property, new DoubleAnimation(to, TimeSpan.FromMilliseconds(milliseconds)) { EasingFunction = ease });

    private void MoveGlow(Point point)
    {
        _glowCenter = point;
        InvalidateVisual();
    }

    /// <summary>所在的子项由滑动的水滴表示选中。</summary>
    private bool IsLiquidItem()
    {
        if (TemplatedParent is not FrameworkElement item || item is SideMenuItem { HasItems: true })
        {
            return false;
        }

        DependencyObject? host = item is SideMenuItem
            ? VisualHelper.GetParent<SideMenu>(item)
            : ItemsControl.ItemsControlFromItemContainer(item);
        return host != null && SlidingIndicator.GetIsLiquid(host);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var glow = (double) GetValue(GlowProperty);
        if (glow <= 0)
        {
            return;
        }

        var color = GetGlowColor();
        var radius = Math.Clamp(Math.Max(ActualWidth, ActualHeight) * 0.6, 24, 110);
        var brush = new RadialGradientBrush
        {
            MappingMode = BrushMappingMode.Absolute,
            Center = _glowCenter,
            GradientOrigin = _glowCenter,
            RadiusX = radius,
            RadiusY = radius,
            GradientStops =
            {
                new GradientStop(WithAlpha(color, 0.34 * glow), 0),
                new GradientStop(WithAlpha(color, 0.16 * glow), 0.45),
                new GradientStop(WithAlpha(color, 0), 1)
            }
        };
        brush.Freeze();
        drawingContext.DrawRectangle(brush, null, new Rect(RenderSize));
    }

    /// <summary>用水波纹的颜色；它是灰黑色时（浅色主题的普通按钮）改用主色，灰黑的光晕看着像污渍。</summary>
    private Color GetGlowColor()
    {
        var color = Feedback switch
        {
            SolidColorBrush solid => solid.Color,
            GradientBrush { GradientStops: { Count: > 0 } stops } => stops[0].Color,
            _ => Colors.White
        };
        var max = Math.Max(color.R, Math.Max(color.G, color.B));
        var min = Math.Min(color.R, Math.Min(color.G, color.B));
        return max < 0x90 && max - min < 0x20 && TryFindResource("PrimarySolidBrush") is SolidColorBrush primary
            ? primary.Color
            : color;
    }

    private static Color WithAlpha(Color color, double alpha) =>
        Color.FromArgb((byte) (color.A * Math.Clamp(alpha, 0, 1)), color.R, color.G, color.B);
}
