using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     区间滑块的液态玻璃数值提示，放在 RangeSlider 的模板里：每个圆钮各鼓出一个气泡，两个值靠近时另一个也鼓出来，
///     两个气泡并排靠在一起、融成一条，数字不会互相盖住。标准质感下什么也不画，由圆钮模板里的 Label 显示。
/// </summary>
public class RangeSliderTip : FrameworkElement
{
    /// <summary>圆钮外沿到气泡的距离加上圆钮直径，与模板里 Label 的位置一致。</summary>
    private const double Distance = 28;

    /// <summary>两个气泡离得比这近时一起打开。</summary>
    private const double NearGap = 28;

    /// <summary>两个气泡从离得多近开始融合。</summary>
    private const double MergeGap = 12;

    /// <summary>并排时互相压住多少，融合后中间才没有缺口。</summary>
    private const double Overlap = 4;

    private readonly LiquidDrop _startDrop = new();
    private readonly LiquidDrop _endDrop = new();
    private readonly LiquidDrop _pairDrop = new();
    private readonly DrawingVisual _text = new();
    private bool _startOpen;
    private bool _endOpen;
    private bool _tracking;
    private bool _drawn;

    // 上次画的时候的位置和数值，布局变了但这些没变时不重画
    private (Rect, Rect, object?, object?) _last;

    public RangeSliderTip()
    {
        IsHitTestVisible = false;
        Focusable = false;
        AddVisualChild(_startDrop);
        AddVisualChild(_endDrop);
        AddVisualChild(_pairDrop);
        AddVisualChild(_text);
        Loaded += (_, _) => Refresh();
        Unloaded += (_, _) => Reset();
        IsVisibleChanged += (_, _) => Refresh();
    }

    public static readonly DependencyProperty StartProperty = DependencyProperty.Register(
        nameof(Start), typeof(RangeThumb), typeof(RangeSliderTip),
        new PropertyMetadata(null, (d, e) => ((RangeSliderTip) d).Watch((Thumb?) e.NewValue, StartOverProperty, StartDraggingProperty)));

    /// <summary>起始值的圆钮，数值取自它的 Content。</summary>
    public RangeThumb? Start
    {
        get => (RangeThumb?) GetValue(StartProperty);
        set => SetValue(StartProperty, value);
    }

    public static readonly DependencyProperty EndProperty = DependencyProperty.Register(
        nameof(End), typeof(RangeThumb), typeof(RangeSliderTip),
        new PropertyMetadata(null, (d, e) => ((RangeSliderTip) d).Watch((Thumb?) e.NewValue, EndOverProperty, EndDraggingProperty)));

    /// <summary>结束值的圆钮。</summary>
    public RangeThumb? End
    {
        get => (RangeThumb?) GetValue(EndProperty);
        set => SetValue(EndProperty, value);
    }

    public static readonly DependencyProperty SideProperty = DependencyProperty.Register(
        nameof(Side), typeof(Dock), typeof(RangeSliderTip), new PropertyMetadata(Dock.Top));

    /// <summary>气泡在圆钮的哪一边。</summary>
    public Dock Side
    {
        get => (Dock) GetValue(SideProperty);
        set => SetValue(SideProperty, value);
    }

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(RangeSliderTip));

    /// <summary>气泡底色。</summary>
    public Brush? Fill
    {
        get => (Brush?) GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public static readonly DependencyProperty ForegroundProperty = DependencyProperty.Register(
        nameof(Foreground), typeof(Brush), typeof(RangeSliderTip));

    /// <summary>数字的颜色。</summary>
    public Brush? Foreground
    {
        get => (Brush?) GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    // ─── 圆钮的状态，用绑定取得，不用自己退订 ───────────────────────

    private static readonly DependencyProperty StartOverProperty = RegisterState("StartOver");
    private static readonly DependencyProperty StartDraggingProperty = RegisterState("StartDragging");
    private static readonly DependencyProperty EndOverProperty = RegisterState("EndOver");
    private static readonly DependencyProperty EndDraggingProperty = RegisterState("EndDragging");

    private static DependencyProperty RegisterState(string name) => DependencyProperty.Register(
        name, typeof(bool), typeof(RangeSliderTip), new PropertyMetadata(ValueBoxes.FalseBox, (d, _) => ((RangeSliderTip) d).Refresh()));

    private void Watch(Thumb? thumb, DependencyProperty over, DependencyProperty dragging)
    {
        if (thumb == null)
        {
            BindingOperations.ClearBinding(this, over);
            BindingOperations.ClearBinding(this, dragging);
            return;
        }

        SetBinding(over, new Binding { Source = thumb, Path = new PropertyPath(IsMouseOverProperty), Mode = BindingMode.OneWay });
        SetBinding(dragging, new Binding { Source = thumb, Path = new PropertyPath(Thumb.IsDraggingProperty), Mode = BindingMode.OneWay });
    }

    private static readonly DependencyProperty StartProgressProperty = RegisterProgress("StartProgress");
    private static readonly DependencyProperty EndProgressProperty = RegisterProgress("EndProgress");

    private static DependencyProperty RegisterProgress(string name) => DependencyProperty.Register(
        name, typeof(double), typeof(RangeSliderTip), new PropertyMetadata(0.0, (d, _) => ((RangeSliderTip) d).Render()));

    protected override int VisualChildrenCount => 4;

    protected override Visual GetVisualChild(int index) => index switch
    {
        0 => _startDrop,
        1 => _endDrop,
        2 => _pairDrop,
        3 => _text,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    private bool IsVertical => Side is Dock.Left or Dock.Right;

    /// <summary>决定两个气泡各自开着还是关着。</summary>
    private void Refresh()
    {
        var enabled = IsLoaded && IsVisible && LiquidGlassSupport.IsActive;
        var start = enabled && ((bool) GetValue(StartOverProperty) || (bool) GetValue(StartDraggingProperty));
        var end = enabled && ((bool) GetValue(EndOverProperty) || (bool) GetValue(EndDraggingProperty));
        if (start != end && IsNear())
        {
            start = end = true;
        }

        SetOpen(StartProgressProperty, ref _startOpen, start);
        SetOpen(EndProgressProperty, ref _endOpen, end);
        Track(_startOpen || _endOpen);
    }

    private void SetOpen(DependencyProperty property, ref bool current, bool open)
    {
        if (current == open)
        {
            return;
        }

        current = open;
        if (!IsVisible || !AnimationAssist.IsEnabled)
        {
            BeginAnimation(property, null);
            SetValue(property, open ? 1.0 : 0.0);
            return;
        }

        BeginAnimation(property, new DoubleAnimation(open ? 1 : 0, LiquidGlassOptions.Scale(open ? 300 : 200))
        {
            EasingFunction = new CubicEase { EasingMode = open ? EasingMode.EaseOut : EasingMode.EaseIn }
        }, HandoffBehavior.SnapshotAndReplace);
    }

    private void Reset()
    {
        _startOpen = _endOpen = false;
        Track(false);
        BeginAnimation(StartProgressProperty, null);
        BeginAnimation(EndProgressProperty, null);
        SetValue(StartProgressProperty, 0.0);
        SetValue(EndProgressProperty, 0.0);
        Clear();
    }

    private void Track(bool track)
    {
        if (_tracking == track)
        {
            return;
        }

        _tracking = track;
        if (track)
        {
            LayoutUpdated += OnLayoutUpdated;
        }
        else
        {
            LayoutUpdated -= OnLayoutUpdated;
        }
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (GetKnob(Start) is { } start && GetKnob(End) is { } end && (start, end, Start!.Content, End!.Content) != _last)
        {
            // 拖动时两个值越来越近或越来越远，另一个气泡跟着开关
            Refresh();
            Render();
        }
    }

    // ─── 位置 ─────────────────────────────────────────────────────────

    private Rect? GetKnob(FrameworkElement? thumb) =>
        thumb is { ActualWidth: > 0 } && PresentationSource.FromVisual(this) is { } source
                                      && ReferenceEquals(source, PresentationSource.FromVisual(thumb))
            ? thumb.TransformToVisual(this).TransformBounds(new Rect(thumb.RenderSize))
            : null;

    private Rect GetLabel(Rect knob, FormattedText text)
    {
        var width = Math.Ceiling(text.Width) + 20;
        var height = TryFindResource("DefaultControlHeight") is double value ? value : 30;
        var center = LiquidFlow.Center(knob);
        return Side switch
        {
            Dock.Bottom => new Rect(center.X - width / 2, knob.Top + Distance, width, height),
            Dock.Left => new Rect(knob.Right - Distance - width, center.Y - height / 2, width, height),
            Dock.Right => new Rect(knob.Left + Distance, center.Y - height / 2, width, height),
            _ => new Rect(center.X - width / 2, knob.Bottom - Distance - height, width, height)
        };
    }

    /// <summary>沿轨道方向两个气泡之间的空隙，重叠时是负数。</summary>
    private double GetGap(Rect a, Rect b) => IsVertical
        ? Math.Max(a.Top, b.Top) - Math.Min(a.Bottom, b.Bottom)
        : Math.Max(a.Left, b.Left) - Math.Min(a.Right, b.Right);

    private bool IsNear() =>
        GetKnob(Start) is { } start && GetKnob(End) is { } end
                                    && GetGap(GetLabel(start, GetText(Start!)), GetLabel(end, GetText(End!))) < NearGap;

    private FormattedText GetText(RangeThumb thumb)
    {
        var format = TemplatedParent is DependencyObject host ? TipElement.GetStringFormat(host) : null;
        var text = string.IsNullOrEmpty(format)
            ? Convert.ToString(thumb.Content, CultureInfo.CurrentCulture)
            : string.Format(CultureInfo.CurrentCulture, format!.Contains('{') ? format : "{0:" + format + "}", thumb.Content);
        return new FormattedText(text ?? "", CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(TextElement.GetFontFamily(this), TextElement.GetFontStyle(this), TextElement.GetFontWeight(this), TextElement.GetFontStretch(this)),
            TextElement.GetFontSize(this), Foreground ?? Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
    }

    // ─── 画 ───────────────────────────────────────────────────────────

    private void Clear()
    {
        if (!_drawn)
        {
            return;
        }

        _drawn = false;
        _startDrop.Clear();
        _endDrop.Clear();
        _pairDrop.Clear();
        using var context = _text.RenderOpen();
    }

    private void Render()
    {
        var s = (double) GetValue(StartProgressProperty);
        var e = (double) GetValue(EndProgressProperty);
        if (s <= 0 && e <= 0 || GetKnob(Start) is not { } startKnob || GetKnob(End) is not { } endKnob)
        {
            Clear();
            return;
        }

        _drawn = true;
        _last = (startKnob, endKnob, Start!.Content, End!.Content);
        var startText = GetText(Start);
        var endText = GetText(End);
        var startLabel = GetLabel(startKnob, startText);
        var endLabel = GetLabel(endKnob, endText);

        // 会重叠时沿轨道往两边让开，另一个气泡开了多少就让多少
        var push = Math.Max(0, -GetGap(startLabel, endLabel) - Overlap);
        if (push > 0)
        {
            var sign = IsVertical ? Math.Sign(startKnob.Top - endKnob.Top) : Math.Sign(startKnob.Left - endKnob.Left);
            if (sign == 0)
            {
                // 两个值相同：小的在左边，竖着时在下边
                sign = IsVertical ? 1 : -1;
            }

            // 一个完全包住另一个时，空隙算出来偏小，直接按两者的一半长度算
            var need = IsVertical
                ? (startLabel.Height + endLabel.Height) / 2 - Overlap - Math.Abs(startKnob.Top - endKnob.Top)
                : (startLabel.Width + endLabel.Width) / 2 - Overlap - Math.Abs(startKnob.Left - endKnob.Left);
            var offset = Math.Max(need, 0) / 2 * Math.Min(s, e) * sign;
            var shift = IsVertical ? new Vector(0, offset) : new Vector(offset, 0);
            startLabel.Offset(shift);
            endLabel.Offset(-shift);
        }

        var startBubble = SliderTip.GetBubble(startKnob, startLabel, s);
        var endBubble = SliderTip.GetBubble(endKnob, endLabel, e);
        var gap = GetGap(startBubble, endBubble);
        var isPair = s > 0.02 && e > 0.02 && gap < MergeGap;

        RenderOne(_startDrop, startKnob, startBubble, startLabel, s, isPair);
        RenderOne(_endDrop, endKnob, endBubble, endLabel, e, isPair);
        if (isPair)
        {
            var merge = MergeGap * LiquidFlow.Smooth((MergeGap - gap) / MergeGap) * Math.Min(s, e);
            _pairDrop.Opacity = Math.Min(Math.Min(s, e) * 5, 1);
            _pairDrop.Render(this, null, new LiquidState(startBubble, GetRadius(startBubble), endBubble, GetRadius(endBubble),
                new Rect(LiquidFlow.Center(startBubble), new Size()), merge, 0), GetLook(), new LiquidReserve(Rect.Union(startLabel, endLabel), MergeGap));
        }
        else
        {
            _pairDrop.Clear();
        }

        using var context = _text.RenderOpen();
        DrawText(context, startText, startLabel, s);
        DrawText(context, endText, endLabel, e);
    }

    private void RenderOne(LiquidDrop drop, Rect knob, Rect bubble, Rect label, double t, bool isPair)
    {
        if (t <= 0)
        {
            drop.Clear();
            return;
        }

        var neck = GetNeck(knob, bubble, t, isPair);
        // 融合时气泡由 _pairDrop 一起画，这里只留圆钮和脖子
        var state = new LiquidState(knob, knob.Height / 2, isPair ? knob : bubble, isPair ? knob.Height / 2 : GetRadius(bubble),
            neck, isPair ? 6 : 14 * Math.Min(t * 4, 1), 0);
        drop.Opacity = Math.Min(t * 5, 1);
        drop.Render(this, null, state, GetLook(), new LiquidReserve(Rect.Union(knob, label), 14));
    }

    /// <summary>脖子从圆钮正对着气泡伸出去；气泡往旁边让开时脖子不跟着斜。</summary>
    private Rect GetNeck(Rect knob, Rect bubble, double t, bool toEdge)
    {
        var from = LiquidFlow.Center(knob);
        var to = LiquidFlow.Center(bubble);
        if (IsVertical)
        {
            to.Y = from.Y;
            if (toEdge)
            {
                to.X = Side == Dock.Left ? bubble.Right - 1 : bubble.Left + 1;
            }
        }
        else
        {
            to.X = from.X;
            if (toEdge)
            {
                to.Y = Side == Dock.Bottom ? bubble.Top + 1 : bubble.Bottom - 1;
            }
        }

        var neck = new Rect(from, to);
        var half = 2 + knob.Width * 0.25 * (1 - t);
        neck.Inflate(IsVertical && toEdge ? 0 : half, !IsVertical && toEdge ? 0 : half);
        return neck;
    }

    private static double GetRadius(Rect bubble) => Math.Min(bubble.Height / 2, 10);

    private LiquidLook GetLook() => new()
    {
        Fill = Fill,
        Bezel = 7,
        Highlight = 0.6,
        Edge = 0.1,
        Shadow = 0.8,
        ShadowSize = 8
    };

    private static void DrawText(DrawingContext context, FormattedText text, Rect label, double t)
    {
        var opacity = Math.Clamp((t - 0.72) / 0.25, 0, 1);
        if (opacity <= 0)
        {
            return;
        }

        context.PushOpacity(opacity);
        context.DrawText(text, new Point(label.X + (label.Width - text.Width) / 2, label.Y + (label.Height - text.Height) / 2));
        context.Pop();
    }
}
