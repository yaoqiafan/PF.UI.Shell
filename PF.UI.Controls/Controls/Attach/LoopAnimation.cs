using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

/// <summary>
///     模板里的循环动画（不确定进度、波浪、角标扩散）：加在模板根元素上，由触发器设 <see cref="IsActiveProperty" />。
///     <para>
///         不用触发器的 BeginStoryboard：模板套用时条件已经成立，它会启动两次，第一次的时钟从此停不掉，
///         控件隐藏以后仍每帧唤醒界面线程，直到被垃圾回收。这里保证只启动一份，元素看不见时停掉。
///     </para>
/// </summary>
public static class LoopAnimation
{
    /// <summary>要播放的故事板，可以用 TargetName 引用模板里的元素。</summary>
    public static readonly DependencyProperty StoryboardProperty = DependencyProperty.RegisterAttached(
        "Storyboard", typeof(Storyboard), typeof(LoopAnimation), new PropertyMetadata(null));

    public static void SetStoryboard(DependencyObject element, Storyboard value) => element.SetValue(StoryboardProperty, value);

    public static Storyboard GetStoryboard(DependencyObject element) => (Storyboard) element.GetValue(StoryboardProperty);

    /// <summary>是否播放，默认 False；元素不可见时自动停止，重新可见再从头播放。</summary>
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.RegisterAttached(
        "IsActive", typeof(bool), typeof(LoopAnimation), new PropertyMetadata(ValueBoxes.FalseBox, OnIsActiveChanged));

    public static void SetIsActive(DependencyObject element, bool value) => element.SetValue(IsActiveProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsActive(DependencyObject element) => (bool) element.GetValue(IsActiveProperty);

    /// <summary>正在播放的故事板。</summary>
    private static readonly DependencyProperty RunningProperty = DependencyProperty.RegisterAttached(
        "Running", typeof(Storyboard), typeof(LoopAnimation), new PropertyMetadata(null));

    private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        element.IsVisibleChanged -= OnIsVisibleChanged;
        if ((bool) e.NewValue)
        {
            element.IsVisibleChanged += OnIsVisibleChanged;
        }

        Update(element);
    }

    private static void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e) => Update((FrameworkElement) sender);

    private static void Update(FrameworkElement element)
    {
        if (!ShouldRun(element))
        {
            if (element.GetValue(RunningProperty) is Storyboard running && element.TemplatedParent is FrameworkElement owner)
            {
                element.ClearValue(RunningProperty);
                running.Stop(owner);
            }

            return;
        }

        // 模板套用的过程中就会走到这里，等套用完再启动
        element.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (ShouldRun(element) && element.GetValue(RunningProperty) == null &&
                GetStoryboard(element) is { } storyboard && element.TemplatedParent is Control { Template: { } template } control)
            {
                element.SetValue(RunningProperty, storyboard);
                storyboard.Begin(control, template, true);
            }
        }), DispatcherPriority.Loaded);
    }

    private static bool ShouldRun(FrameworkElement element) => GetIsActive(element) && element.IsVisible;

    /// <summary>限制动画帧率；程序用 ConfigHelper.SetTimelineFrameRate 统一设过时以程序为准。</summary>
    internal static void LimitFrameRate(Timeline timeline, int rate)
    {
        if (Timeline.DesiredFrameRateProperty.GetMetadata(typeof(Timeline)).DefaultValue == null)
        {
            Timeline.SetDesiredFrameRate(timeline, rate);
        }
    }
}
