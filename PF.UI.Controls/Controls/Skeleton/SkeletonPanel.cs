using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;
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

    private DispatcherTimer? _delayTimer;

    // 正处在 EntryDelay 占位阶段（首次创建到加载完成后的一小段时间）
    private bool _entering;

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

    public static readonly DependencyProperty ShowDelayProperty = DependencyProperty.Register(
        nameof(ShowDelay), typeof(int), typeof(SkeletonPanel), new PropertyMetadata(0));

    /// <summary>
    ///     骨架延迟出现的毫秒数（3.1），默认 0 = 立即出现。加载在这段时间内完成就不显示骨架，避免快速加载时闪一下；
    ///     延迟期间保留原内容但不响应鼠标。
    /// </summary>
    public int ShowDelay
    {
        get => (int) GetValue(ShowDelayProperty);
        set => SetValue(ShowDelayProperty, value);
    }

    public static readonly DependencyProperty EntryDelayProperty = DependencyProperty.Register(
        nameof(EntryDelay), typeof(int), typeof(SkeletonPanel), new PropertyMetadata(0));

    /// <summary>
    ///     页面打开时先显示骨架的毫秒数（3.1），默认 0 = 不占位。只在控件第一次加载时起作用：
    ///     这段时间内不生成真实内容，让切页动画先播完；到点后数据已就绪就显示内容，否则骨架继续显示到加载完成。
    ///     内容较重的表格页一般设 300。
    /// </summary>
    public int EntryDelay
    {
        get => (int) GetValue(EntryDelayProperty);
        set => SetValue(EntryDelayProperty, value);
    }

    public SkeletonPanel()
    {
        Loaded += OnFirstLoaded;
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        if (EntryDelay > 0 && !DesignerProperties.GetIsInDesignMode(this))
        {
            // 赶在第一次布局之前折叠内容，表格的行才不会先生成一遍
            _entering = true;
            SetValue(IsPlaceholderVisiblePropertyKey, ValueBoxes.TrueBox);
        }
    }

    private void OnFirstLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnFirstLoaded;
        if (!_entering)
        {
            return;
        }

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(1, EntryDelay)) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            _entering = false;
            if (!IsLoading)
            {
                SetValue(IsPlaceholderVisiblePropertyKey, ValueBoxes.FalseBox);
                FadeInContent();
            }
        };
        timer.Start();
    }

    private static readonly DependencyPropertyKey IsPlaceholderVisiblePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsPlaceholderVisible), typeof(bool), typeof(SkeletonPanel), new PropertyMetadata(ValueBoxes.FalseBox));

    public static readonly DependencyProperty IsPlaceholderVisibleProperty = IsPlaceholderVisiblePropertyKey.DependencyProperty;

    /// <summary>骨架当前是否显示（3.1）：<see cref="IsLoading" /> 为 True 且已过 <see cref="ShowDelay" />，或处在 <see cref="EntryDelay" /> 占位阶段。</summary>
    public bool IsPlaceholderVisible => (bool) GetValue(IsPlaceholderVisibleProperty);

    private void UpdatePlaceholder(bool loading)
    {
        _delayTimer?.Stop();
        _delayTimer = null;

        // 占位阶段骨架一直显示，到点后由计时器按 IsLoading 决定
        if (_entering)
        {
            return;
        }

        if (loading && ShowDelay > 0 && !IsPlaceholderVisible)
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ShowDelay) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                if (ReferenceEquals(_delayTimer, timer) && IsLoading)
                {
                    SetValue(IsPlaceholderVisiblePropertyKey, ValueBoxes.TrueBox);
                }
            };
            _delayTimer = timer;
            timer.Start();
            return;
        }

        SetValue(IsPlaceholderVisiblePropertyKey, ValueBoxes.BooleanBox(loading));
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _content = GetTemplateChild(ElementContent) as FrameworkElement;
    }

    private static void OnIsLoadingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not SkeletonPanel panel)
        {
            return;
        }

        var wasVisible = panel.IsPlaceholderVisible;
        panel.UpdatePlaceholder((bool) e.NewValue);

        // 骨架没有真正出现过（加载很快）时内容一直在，不再淡入
        if ((bool) e.NewValue || !wasVisible || panel.IsPlaceholderVisible)
        {
            return;
        }

        panel.FadeInContent();
    }

    private void FadeInContent()
    {
        if (!IsLoaded || _content is not { } content || !AnimationAssist.IsEnabled)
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
