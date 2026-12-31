using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     滑块数值提示的液态玻璃气泡：打开时从圆钮里鼓出来，关闭时融回去。只画底，文字仍是模板里的 Label（<see cref="Target" />）。
///     标准质感下在模板里隐藏，不起作用。
/// </summary>
public class SliderTip : FrameworkElement
{
    private readonly LiquidDrop _drop = new();

    public SliderTip()
    {
        IsHitTestVisible = false;
        Focusable = false;
        AddVisualChild(_drop);
        Loaded += (_, _) => Track();
        Unloaded += (_, _) =>
        {
            LayoutUpdated -= OnLayoutUpdated;
            _drop.Clear();
        };
        IsVisibleChanged += (_, _) => Track();
    }

    public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(
        nameof(Target), typeof(FrameworkElement), typeof(SliderTip), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>数值文字，气泡的位置和大小跟它一致。</summary>
    public FrameworkElement? Target
    {
        get => (FrameworkElement?) GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    public static readonly DependencyProperty KnobProperty = DependencyProperty.Register(
        nameof(Knob), typeof(FrameworkElement), typeof(SliderTip), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>滑块圆钮，气泡从它里面出来。</summary>
    public FrameworkElement? Knob
    {
        get => (FrameworkElement?) GetValue(KnobProperty);
        set => SetValue(KnobProperty, value);
    }

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(SliderTip), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>气泡底色。</summary>
    public Brush? Fill
    {
        get => (Brush?) GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen), typeof(bool), typeof(SliderTip), new PropertyMetadata(ValueBoxes.FalseBox, (d, _) => ((SliderTip) d).OnIsOpenChanged()));

    /// <summary>是否显示气泡。</summary>
    public bool IsOpen
    {
        get => (bool) GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, ValueBoxes.BooleanBox(value));
    }

    private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress", typeof(double), typeof(SliderTip),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender,
            (d, e) => d.SetValue(TextOpacityPropertyKey, Math.Clamp(((double) e.NewValue - 0.72) / 0.25, 0, 1))));

    private static readonly DependencyPropertyKey TextOpacityPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(TextOpacity), typeof(double), typeof(SliderTip), new PropertyMetadata(0.0));

    public static readonly DependencyProperty TextOpacityProperty = TextOpacityPropertyKey.DependencyProperty;

    /// <summary>文字的透明度：气泡快到位时才淡入，供模板里的 Label 绑定。</summary>
    public double TextOpacity => (double) GetValue(TextOpacityProperty);

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index) => _drop;

    private void OnIsOpenChanged()
    {
        Track();
        var to = IsOpen ? 1.0 : 0.0;
        if (!AnimationAssist.IsEnabled || !IsVisible)
        {
            BeginAnimation(ProgressProperty, null);
            SetValue(ProgressProperty, to);
            return;
        }

        BeginAnimation(ProgressProperty, new DoubleAnimation(to, LiquidGlassOptions.Scale(IsOpen ? 300 : 200))
        {
            EasingFunction = new CubicEase { EasingMode = IsOpen ? EasingMode.EaseOut : EasingMode.EaseIn }
        }, HandoffBehavior.SnapshotAndReplace);
    }

    /// <summary>打开期间数值变化会改变文字宽度，跟着重画。</summary>
    private void Track()
    {
        LayoutUpdated -= OnLayoutUpdated;
        if (IsOpen && IsLoaded && IsVisible)
        {
            LayoutUpdated += OnLayoutUpdated;
        }
    }

    private Rect _lastTarget;

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (GetRect(Target) is { } rect && rect != _lastTarget)
        {
            InvalidateVisual();
        }
    }

    private Rect? GetRect(FrameworkElement? element) =>
        element is { ActualWidth: > 0 } && PresentationSource.FromVisual(element) != null && PresentationSource.FromVisual(this) != null
            ? element.TransformToVisual(this).TransformBounds(new Rect(element.RenderSize))
            : null;

    /// <summary>脖子从半个圆钮粗收到 4 px，停下后留着，像气泡的小尖指向圆钮。</summary>
    private static Rect GetNeck(Rect knob, Rect bubble, double t)
    {
        var from = new Point(knob.X + knob.Width / 2, knob.Y + knob.Height / 2);
        var to = new Point(bubble.X + bubble.Width / 2, bubble.Y + bubble.Height / 2);
        var neck = new Rect(from, to);
        var half = 2 + knob.Width * 0.25 * (1 - t);
        neck.Inflate(half, half);
        return neck;
    }

    /// <summary>气泡从圆钮中心升到文字的位置，边走边变大。</summary>
    internal static Rect GetBubble(Rect knob, Rect target, double t)
    {
        var small = knob;
        small.Inflate(-knob.Width * 0.2, -knob.Height * 0.2);
        var grow = Math.Pow(t, 1.6);
        var bubble = new Rect(0, 0, small.Width + (target.Width - small.Width) * grow, small.Height + (target.Height - small.Height) * grow);
        bubble.Offset(
            knob.X + knob.Width / 2 + (target.X + target.Width / 2 - knob.X - knob.Width / 2) * t - bubble.Width / 2,
            knob.Y + knob.Height / 2 + (target.Y + target.Height / 2 - knob.Y - knob.Height / 2) * t - bubble.Height / 2);
        return bubble;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var t = (double) GetValue(ProgressProperty);
        if (t <= 0 || GetRect(Knob) is not { } knob || GetRect(Target) is not { } target)
        {
            _drop.Clear();
            return;
        }

        _lastTarget = target;

        // 离开圆钮后脖子变细，最后收成一个小尖
        var bubble = GetBubble(knob, target, t);

        _drop.Opacity = Math.Min(t * 5, 1);
        var state = new LiquidState(knob, knob.Height / 2, bubble, Math.Min(bubble.Height / 2, 10), GetNeck(knob, bubble, t), 14 * Math.Min(t * 4, 1), 0);
        _drop.Render(this, null, state, new LiquidLook
        {
            Fill = Fill,
            Refraction = 0,
            Bezel = 7,
            Highlight = 0.6,
            Edge = 0.1,
            Shadow = 0.8,
            ShadowSize = 8
        }, new LiquidReserve(Rect.Union(knob, target), 14));
    }
}
