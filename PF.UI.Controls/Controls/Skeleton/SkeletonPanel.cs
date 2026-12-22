using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     骨架屏容器（3.0）：<see cref="IsLoading" /> 为 True 时显示占位（<see cref="Placeholder" /> 或 <see cref="PlaceholderTemplate" />，
///     一般由若干 <see cref="Skeleton" /> 组成），为 False 时显示真实内容并 0.2 秒淡入。
///     预设占位模板：SkeletonTableTemplate（表格行）、SkeletonCardTemplate（总览卡片）。
///     <code>&lt;pf:SkeletonPanel IsLoading="{Binding IsBusy}" PlaceholderTemplate="{StaticResource SkeletonTableTemplate}"&gt;...&lt;/pf:SkeletonPanel&gt;</code>
/// </summary>
[TemplatePart(Name = ElementContent, Type = typeof(FrameworkElement))]
public class SkeletonPanel : ContentControl
{
    private const string ElementContent = "PART_Content";

    private FrameworkElement? _content;

    public static readonly DependencyProperty IsLoadingProperty = DependencyProperty.Register(
        nameof(IsLoading), typeof(bool), typeof(SkeletonPanel),
        new PropertyMetadata(ValueBoxes.FalseBox, OnIsLoadingChanged));

    /// <summary>是否正在加载（显示骨架）。</summary>
    public bool IsLoading
    {
        get => (bool) GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder), typeof(object), typeof(SkeletonPanel), new PropertyMetadata(default(object)));

    /// <summary>加载时显示的占位内容。</summary>
    public object Placeholder
    {
        get => GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public static readonly DependencyProperty PlaceholderTemplateProperty = DependencyProperty.Register(
        nameof(PlaceholderTemplate), typeof(DataTemplate), typeof(SkeletonPanel), new PropertyMetadata(default(DataTemplate)));

    /// <summary>加载时显示的占位模板（可用预设 SkeletonTableTemplate / SkeletonCardTemplate）。</summary>
    public DataTemplate PlaceholderTemplate
    {
        get => (DataTemplate) GetValue(PlaceholderTemplateProperty);
        set => SetValue(PlaceholderTemplateProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _content = GetTemplateChild(ElementContent) as FrameworkElement;
    }

    private static void OnIsLoadingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if ((bool) e.NewValue || d is not SkeletonPanel { IsLoaded: true, _content: { } content })
        {
            return;
        }

        if (!AnimationAssist.IsEnabled)
        {
            return;
        }

        content.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        });
    }
}
