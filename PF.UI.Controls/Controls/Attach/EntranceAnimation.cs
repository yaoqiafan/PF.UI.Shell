using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     面板子元素依次入场（3.0）：加在 Panel 上，面板第一次 Loaded 时前 <see cref="MaxItemsProperty" /> 个子元素
///     每隔 <see cref="StaggerMillisecondsProperty" /> 毫秒依次淡入并上移 <see cref="OffsetProperty" /> px（每个 0.25 秒）。
///     <list type="bullet">
///         <item>默认关闭（<see cref="IsEnabledProperty" />），同一个面板实例只播一次；页面每次导航都重建时每次都会播。</item>
///         <item>子元素已有 RenderTransform 时套一层 TransformGroup，不覆盖原来的变换。</item>
///         <item>跟随 <see cref="AnimationAssist.IsEnabled" />：关闭时直接显示。</item>
///     </list>
/// </summary>
public static class EntranceAnimation
{
    /// <summary>加在 Panel 上，打开子元素依次入场的动画，默认 False。</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(EntranceAnimation),
        new PropertyMetadata(ValueBoxes.FalseBox, OnIsEnabledChanged));

    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsEnabled(DependencyObject element) => (bool) element.GetValue(IsEnabledProperty);

    /// <summary>相邻两个子元素的间隔（毫秒），默认 30。</summary>
    public static readonly DependencyProperty StaggerMillisecondsProperty = DependencyProperty.RegisterAttached(
        "StaggerMilliseconds", typeof(double), typeof(EntranceAnimation), new PropertyMetadata(30.0));

    public static void SetStaggerMilliseconds(DependencyObject element, double value) => element.SetValue(StaggerMillisecondsProperty, value);

    public static double GetStaggerMilliseconds(DependencyObject element) => (double) element.GetValue(StaggerMillisecondsProperty);

    /// <summary>起始下移距离（px），默认 12。</summary>
    public static readonly DependencyProperty OffsetProperty = DependencyProperty.RegisterAttached(
        "Offset", typeof(double), typeof(EntranceAnimation), new PropertyMetadata(12.0));

    public static void SetOffset(DependencyObject element, double value) => element.SetValue(OffsetProperty, value);

    public static double GetOffset(DependencyObject element) => (double) element.GetValue(OffsetProperty);

    /// <summary>最多对前几个子元素播放，默认 12；之后的直接显示（长列表不必等）。</summary>
    public static readonly DependencyProperty MaxItemsProperty = DependencyProperty.RegisterAttached(
        "MaxItems", typeof(int), typeof(EntranceAnimation), new PropertyMetadata(12));

    public static void SetMaxItems(DependencyObject element, int value) => element.SetValue(MaxItemsProperty, value);

    public static int GetMaxItems(DependencyObject element) => (int) element.GetValue(MaxItemsProperty);

    private static readonly DependencyProperty PlayedProperty = DependencyProperty.RegisterAttached(
        "Played", typeof(bool), typeof(EntranceAnimation), new PropertyMetadata(ValueBoxes.FalseBox));

    /// <summary>入场时套在子元素上的位移（仍挂在子元素的 RenderTransform 上时才复用）。</summary>
    private static readonly DependencyProperty MoveProperty = DependencyProperty.RegisterAttached(
        "Move", typeof(TranslateTransform), typeof(EntranceAnimation), new PropertyMetadata(null));

    private static TranslateTransform? GetMove(UIElement child)
    {
        if (child.GetValue(MoveProperty) is not TranslateTransform move)
        {
            return null;
        }

        var current = child.RenderTransform;
        return ReferenceEquals(current, move) || current is TransformGroup group && group.Children.Contains(move) ? move : null;
    }

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Panel panel)
        {
            return;
        }

        panel.Loaded -= OnPanelLoaded;
        if ((bool) e.NewValue)
        {
            panel.Loaded += OnPanelLoaded;
        }
    }

    private static void OnPanelLoaded(object sender, RoutedEventArgs e)
    {
        var panel = (Panel) sender;
        panel.Loaded -= OnPanelLoaded;
        if ((bool) panel.GetValue(PlayedProperty))
        {
            return;
        }

        panel.SetValue(PlayedProperty, ValueBoxes.TrueBox);
        Play(panel);
    }

    /// <summary>
    ///     立即（重新）播放一次入场，不管是否播过、是否设了 <see cref="IsEnabledProperty" />（间隔、位移、个数仍读面板上的设置）。
    ///     例如刷新看板数据后调用。注意：模板不变时 ContentControl 换内容不会重建面板，面板不会自己再播一次。
    /// </summary>
    public static void Replay(Panel panel)
    {
        if (panel == null) throw new ArgumentNullException(nameof(panel));
        panel.SetValue(PlayedProperty, ValueBoxes.TrueBox);
        Play(panel);
    }

    private static void Play(Panel panel)
    {
        if (!AnimationAssist.IsEnabled)
        {
            return;
        }

        var stagger = Math.Max(0, GetStaggerMilliseconds(panel));
        var offset = GetOffset(panel);
        var max = Math.Min(GetMaxItems(panel), panel.Children.Count);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        for (var i = 0; i < max; i++)
        {
            if (panel.Children[i] is not UIElement child || child.Visibility != Visibility.Visible)
            {
                continue;
            }

            // 重播时复用上次套上的位移，不再一层层加 TransformGroup
            var move = GetMove(child);
            if (move == null)
            {
                move = new TranslateTransform();
                child.RenderTransform = child.RenderTransform is null || ReferenceEquals(child.RenderTransform, Transform.Identity)
                    ? move
                    : new TransformGroup { Children = { child.RenderTransform, move } };
                child.SetValue(MoveProperty, move);
            }

            var delay = stagger * i;
            child.BeginAnimation(UIElement.OpacityProperty, Frames(0, (double) child.GetAnimationBaseValue(UIElement.OpacityProperty), delay, 250, ease));
            move.BeginAnimation(TranslateTransform.YProperty, Frames(offset, 0, delay, 250, ease));
        }
    }

    /// <summary>
    ///     起点保持到 delay，再缓动到终点。不用 BeginTime：延迟期间会显示基础值（完全不透明），出现一闪。
    ///     播完即去掉（FillBehavior.Stop），回到基础值：元素原来的透明度、位移 0。
    /// </summary>
    private static DoubleAnimationUsingKeyFrames Frames(double from, double to, double delayMs, double durationMs, IEasingFunction ease)
    {
        var animation = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delayMs))));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(to, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delayMs + durationMs)), ease));
        return animation;
    }
}
