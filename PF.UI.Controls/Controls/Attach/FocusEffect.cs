using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>输入类控件获得焦点（或下拉打开）时的效果。</summary>
public enum FocusEffectMode
{
    /// <summary>底部 2 px 主色线从中间展开（默认）。</summary>
    Underline,

    /// <summary>整圈主色边框从中心放大出现（2.x 的效果）。</summary>
    Border,

    /// <summary>不显示焦点效果。</summary>
    None
}

/// <summary>
///     输入类控件的焦点效果：文本框、密码框、下拉框（含可编辑、多选、搜索、自动完成）、数字框、日期 / 时间选择器、搜索框、富文本框
///     获得焦点或打开下拉时，由各自模板的触发器把 <see cref="IsActiveProperty" /> 设为 True，这里在控件上方的装饰层画出效果。
///     <para>
///         选择效果：<c>pf:FocusEffect.Mode</c>（可继承），设在窗口上即对整个窗口生效，也可以单独设在某个控件上；
///         默认 <see cref="FocusEffectMode.Underline" />。<c>pf:BorderElement.IsFocusAnimationEnabled="False"</c> 时不播放动画，直接显示整圈主色边框（与旧版一致）。
///         Windows 关闭“动画效果”时同样不播放动画。
///     </para>
/// </summary>
public static class FocusEffect
{
    /// <summary>效果样式，可继承，默认 Underline。</summary>
    public static readonly DependencyProperty ModeProperty = DependencyProperty.RegisterAttached(
        "Mode", typeof(FocusEffectMode), typeof(FocusEffect),
        new FrameworkPropertyMetadata(FocusEffectMode.Underline, FrameworkPropertyMetadataOptions.Inherits, OnModeChanged));

    public static void SetMode(DependencyObject element, FocusEffectMode value) => element.SetValue(ModeProperty, value);

    public static FocusEffectMode GetMode(DependencyObject element) => (FocusEffectMode) element.GetValue(ModeProperty);

    /// <summary>是否显示焦点效果。由控件模板的触发器设置（获得焦点、下拉打开），一般不需要手动设置。</summary>
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.RegisterAttached(
        "IsActive", typeof(bool), typeof(FocusEffect),
        new PropertyMetadata(ValueBoxes.FalseBox, OnIsActiveChanged));

    public static void SetIsActive(DependencyObject element, bool value) => element.SetValue(IsActiveProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsActive(DependencyObject element) => (bool) element.GetValue(IsActiveProperty);

    private static readonly DependencyProperty AdornerProperty = DependencyProperty.RegisterAttached(
        "Adorner", typeof(FocusEffectAdorner), typeof(FocusEffect), new PropertyMetadata(null));

    private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d.GetValue(AdornerProperty) is FocusEffectAdorner adorner)
        {
            adorner.InvalidateVisual();
        }
    }

    private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        if ((bool) e.NewValue)
        {
            if (GetMode(element) == FocusEffectMode.None)
            {
                return;
            }

            if (element.GetValue(AdornerProperty) is not FocusEffectAdorner adorner)
            {
                // 画在模板里的输入框边框上（带标题的模板，边框不等于整个控件）
                var target = FindTarget(element);

                // 装饰层：滚动容器（ScrollContentPresenter）自带一层，滚出可见区域的部分会一起被裁掉
                var layer = AdornerLayer.GetAdornerLayer(target);
                if (layer == null)
                {
                    return;
                }

                adorner = new FocusEffectAdorner(target);
                layer.Add(adorner);
                element.SetValue(AdornerProperty, adorner);
            }

            adorner.Show();
        }
        else if (element.GetValue(AdornerProperty) is FocusEffectAdorner adorner)
        {
            adorner.Hide(() =>
            {
                // 收起动画结束时仍未激活才移除（期间可能又获得了焦点）
                if (!GetIsActive(element) && ReferenceEquals(element.GetValue(AdornerProperty), adorner))
                {
                    AdornerLayer.GetAdornerLayer(adorner.AdornedElement)?.Remove(adorner);
                    element.ClearValue(AdornerProperty);
                }
            });
        }
    }

    /// <summary>模板里名为 border（其次 PART_Border）的元素；没有就是控件本身。</summary>
    private static FrameworkElement FindTarget(FrameworkElement element)
    {
        if (element is Control { Template: { } template } control)
        {
            foreach (var name in new[] { "border", "PART_Border" })
            {
                if (template.FindName(name, control) is FrameworkElement { IsVisible: true } part)
                {
                    return part;
                }
            }
        }

        return element;
    }

    private sealed class FocusEffectAdorner : Adorner
    {
        private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
            "Progress", typeof(double), typeof(FocusEffectAdorner),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly DependencyProperty BrushProperty = DependencyProperty.Register(
            "Brush", typeof(Brush), typeof(FocusEffectAdorner),
            new FrameworkPropertyMetadata(Brushes.Transparent, FrameworkPropertyMetadataOptions.AffectsRender));

        public FocusEffectAdorner(UIElement adornedElement) : base(adornedElement)
        {
            IsHitTestVisible = false;
            SnapsToDevicePixels = true;
            SetResourceReference(BrushProperty, "PrimarySolidBrush");
            Loaded += (_, _) =>
            {
                LiquidGlassSupport.Changed -= OnLiquidSupportChanged;
                LiquidGlassSupport.Changed += OnLiquidSupportChanged;
            };
            Unloaded += (_, _) => LiquidGlassSupport.Changed -= OnLiquidSupportChanged;
        }

        private void OnLiquidSupportChanged(object? sender, EventArgs e) => InvalidateVisual();

        private bool IsAnimated => AnimationHelper.IsAnimationEnabled && BorderElement.GetIsFocusAnimationEnabled(AdornedElement);

        public void Show()
        {
            if (!IsAnimated)
            {
                BeginAnimation(ProgressProperty, null);
                SetValue(ProgressProperty, 1.0);
                return;
            }

            var animation = new DoubleAnimation(1, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            BeginAnimation(ProgressProperty, animation, HandoffBehavior.SnapshotAndReplace);
        }

        public void Hide(Action completed)
        {
            if (!IsAnimated)
            {
                BeginAnimation(ProgressProperty, null);
                SetValue(ProgressProperty, 0.0);
                completed();
                return;
            }

            var animation = new DoubleAnimation(0, TimeSpan.FromMilliseconds(150))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            animation.Completed += (_, _) => completed();
            BeginAnimation(ProgressProperty, animation, HandoffBehavior.SnapshotAndReplace);
        }

        protected override void OnRender(DrawingContext dc)
        {
            var progress = (double) GetValue(ProgressProperty);
            var mode = GetMode(AdornedElement);
            if (progress <= 0 || mode == FocusEffectMode.None || !AdornedElement.IsEnabled)
            {
                return;
            }

            var size = AdornedElement.RenderSize;
            if (size.Width <= 0 || size.Height <= 0)
            {
                return;
            }

            var brush = (Brush) GetValue(BrushProperty);
            double radius, thickness;
            switch (AdornedElement)
            {
                case System.Windows.Controls.Border border:
                    radius = border.CornerRadius.TopLeft;
                    thickness = border.BorderThickness.Left;
                    break;
                case Control control:
                    radius = BorderElement.GetCornerRadius(control).TopLeft;
                    thickness = control.BorderThickness.Left;
                    break;
                default:
                    radius = BorderElement.GetCornerRadius(AdornedElement).TopLeft;
                    thickness = 1;
                    break;
            }

            if (thickness <= 0)
            {
                thickness = 1;
            }

            if (LiquidGlassSupport.IsActive)
            {
                DrawGlow(dc, size, radius, ((brush as SolidColorBrush)?.Color).GetValueOrDefault(Colors.Transparent), progress);
                return;
            }

            // 关闭动画（IsFocusAnimationEnabled=False）时显示整圈边框，与旧版一致
            if (mode == FocusEffectMode.Border || !BorderElement.GetIsFocusAnimationEnabled(AdornedElement))
            {
                var pen = new Pen(brush, thickness);
                var half = thickness / 2;
                var rect = new Rect(half, half, Math.Max(0, size.Width - thickness), Math.Max(0, size.Height - thickness));
                dc.PushTransform(new ScaleTransform(progress, progress, size.Width / 2, size.Height / 2));
                dc.DrawRoundedRectangle(null, pen, rect, Math.Max(0, radius - half), Math.Max(0, radius - half));
                dc.Pop();
                return;
            }

            // 下划线：贴着底边、左右各让出边框宽度，从中间向两边展开
            var lineWidth = Math.Max(0, size.Width - thickness * 2) * progress;
            var line = new Rect((size.Width - lineWidth) / 2, size.Height - thickness - 2, lineWidth, 2);
            dc.DrawRectangle(brush, null, line);
        }

        /// <summary>沿边缘的一圈柔光：外侧逐圈变淡，边线最亮，内侧再透进来一点，像光照在玻璃边上。</summary>
        private static void DrawGlow(DrawingContext dc, Size size, double radius, Color color, double progress)
        {
            const int outer = 6;
            for (var i = outer; i >= 1; i--)
            {
                Ring(-i + 0.5, 0.26 * Math.Pow(1 - (i - 1) / (double) outer, 1.6), 1);
            }

            Ring(1.5, 0.22, 1);
            Ring(2.5, 0.1, 1);
            Ring(0.5, 1, 1);
            return;

            // inset 是离外边线多远，负数在外面；光圈随进度从边线往外长
            void Ring(double inset, double alpha, double thickness)
            {
                var offset = inset < 0 ? inset * progress : inset;
                var brush = new SolidColorBrush(Color.FromArgb((byte) (color.A * alpha * progress), color.R, color.G, color.B));
                var rect = new Rect(offset, offset, Math.Max(0, size.Width - offset * 2), Math.Max(0, size.Height - offset * 2));
                var r = Math.Max(0, radius - offset);
                dc.DrawRoundedRectangle(null, new Pen(brush, thickness), rect, r, r);
            }
        }
    }
}
