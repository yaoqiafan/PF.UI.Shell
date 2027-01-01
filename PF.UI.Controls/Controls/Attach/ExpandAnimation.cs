using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     展开 / 折叠动效（Expander、TreeView、PropertyGrid 分组）：箭头旋转，展开的内容淡入并轻微滑入。
///     模板触发器只设附加属性，动画由这里播放：
///     <list type="bullet">
///         <item><see cref="ArrowAngleProperty" />（设在箭头上）：0.15 秒转到目标角度。</item>
///         <item><see cref="IsContentShownProperty" />（设在内容上）：变为 True 时 0.2 秒透明度 0→1、位移 <see cref="OffsetProperty" />→0；折叠直接收起。</item>
///     </list>
///     不做高度伸缩（每帧重新布局）。<see cref="IsEnabledProperty" />（可继承，默认 True）设为 False 关闭，
///     <see cref="AnimationAssist.IsEnabled" /> 为 False（Windows 关闭动画效果、远程桌面）时同样直接显示终点。
///     页面加载时已经展开的不播放。
/// </summary>
public static class ExpandAnimation
{
    /// <summary>是否播放展开动效，可继承，默认 True。设在 Expander、TreeView、PropertyGrid 或窗口上。</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(ExpandAnimation),
        new FrameworkPropertyMetadata(ValueBoxes.TrueBox, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsEnabled(DependencyObject element) => (bool) element.GetValue(IsEnabledProperty);

    /// <summary>箭头角度（度）。由模板触发器设置，变化时旋转过去。</summary>
    public static readonly DependencyProperty ArrowAngleProperty = DependencyProperty.RegisterAttached(
        "ArrowAngle", typeof(double), typeof(ExpandAnimation),
        new PropertyMetadata(0.0, OnArrowAngleChanged));

    public static void SetArrowAngle(DependencyObject element, double value) => element.SetValue(ArrowAngleProperty, value);

    public static double GetArrowAngle(DependencyObject element) => (double) element.GetValue(ArrowAngleProperty);

    /// <summary>内容是否展开。由模板触发器设置，变为 True 时淡入。</summary>
    public static readonly DependencyProperty IsContentShownProperty = DependencyProperty.RegisterAttached(
        "IsContentShown", typeof(bool), typeof(ExpandAnimation),
        new PropertyMetadata(ValueBoxes.FalseBox, OnIsContentShownChanged));

    public static void SetIsContentShown(DependencyObject element, bool value) => element.SetValue(IsContentShownProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsContentShown(DependencyObject element) => (bool) element.GetValue(IsContentShownProperty);

    /// <summary>内容淡入时的起始纵向位移（px），默认 -4（从上方滑下）；内容在标题上方时用正值。</summary>
    public static readonly DependencyProperty OffsetProperty = DependencyProperty.RegisterAttached(
        "Offset", typeof(double), typeof(ExpandAnimation), new PropertyMetadata(-4.0));

    public static void SetOffset(DependencyObject element, double value) => element.SetValue(OffsetProperty, value);

    public static double GetOffset(DependencyObject element) => (double) element.GetValue(OffsetProperty);

    private static bool ShouldAnimate(UIElement element) =>
        element is FrameworkElement { IsLoaded: true } && element.IsVisible && AnimationAssist.IsEnabled && GetIsEnabled(element);

    private static void OnArrowAngleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        // 用自己创建的变换：模板里声明的变换是冻结的，不能直接改，也不能对它播动画
        if (element.RenderTransform is not RotateTransform rotate || rotate.IsFrozen)
        {
            rotate = new RotateTransform((double) e.OldValue);
            element.RenderTransform = rotate;
            element.RenderTransformOrigin = new Point(0.5, 0.5);
        }

        var angle = (double) e.NewValue;
        if (!ShouldAnimate(element))
        {
            rotate.BeginAnimation(RotateTransform.AngleProperty, null);
            rotate.Angle = angle;
            return;
        }

        var animation = new DoubleAnimation(angle, TimeSpan.FromMilliseconds(150))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        // 结束后把终值写回基础值再去掉动画，之后直接设角度不会被动画层盖住
        animation.Completed += (_, _) =>
        {
            if (GetArrowAngle(element).Equals(angle))
            {
                rotate.Angle = angle;
                rotate.BeginAnimation(RotateTransform.AngleProperty, null);
            }
        };
        rotate.BeginAnimation(RotateTransform.AngleProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private static void OnIsContentShownChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // 页面加载时已经展开的不播放：模板应用时触发器先于 Loaded 设置
        if (d is not FrameworkElement { IsLoaded: true } element || !(bool) e.NewValue)
        {
            return;
        }

        // Visibility 由同一个触发器设置，这时可能还没生效：等这一轮属性更新完、布局之前再判断
        element.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!GetIsContentShown(element) || !ShouldAnimate(element))
            {
                return;
            }

            if (element.RenderTransform is not TranslateTransform move || move.IsFrozen)
            {
                move = new TranslateTransform();
                element.RenderTransform = move;
            }

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var duration = TimeSpan.FromMilliseconds(200);
            element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, (double) element.GetAnimationBaseValue(UIElement.OpacityProperty), duration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
            move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(GetOffset(element), 0, duration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
        }), System.Windows.Threading.DispatcherPriority.Loaded);
    }
}
