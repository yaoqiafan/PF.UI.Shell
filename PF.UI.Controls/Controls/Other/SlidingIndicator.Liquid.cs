using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

/// <summary>选中指示的液态玻璃画法。</summary>
/// <remarks>
///     切换时有两块水滴：头滴先走，尾滴缩小后跟上，中间连着一段越来越细的脖子，走到一半断开，尾滴再追上去融进头滴。
///     连续点击时，两块都从正在显示的位置和大小出发，直接流向最新一项，不排队。
/// </remarks>
public abstract partial class SlidingIndicator
{
    private static readonly TimeSpan FlowDuration = TimeSpan.FromMilliseconds(320);

    /// <summary>目标太远时（长菜单跨很多组）只画最后这一段，否则一帧要跨过半个屏幕，看着是闪。</summary>
    private const double MaxTravel = 560;

    private bool _isLiquid;
    private LiquidDrop? _drop;

    // 这一段流动出发时头滴、尾滴的实际大小和位置
    private Rect _fromTail = Rect.Empty;
    private double _fromMerge;

    private static readonly DependencyPropertyKey IsLiquidPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "IsLiquid", typeof(bool), typeof(SlidingIndicator), new PropertyMetadata(ValueBoxes.FalseBox));

    /// <summary>
    ///     指示条正在画玻璃水滴（由指示条设在宿主上）。子项样式据此去掉自己的底色和边框，让水滴垫在文字下面。
    /// </summary>
    public static readonly DependencyProperty IsLiquidProperty = IsLiquidPropertyKey.DependencyProperty;

    public static bool GetIsLiquid(DependencyObject element) => (bool) element.GetValue(IsLiquidProperty);

    public static readonly DependencyProperty BackdropProperty = DependencyProperty.Register(
        nameof(Backdrop), typeof(FrameworkElement), typeof(SlidingIndicator), new PropertyMetadata(null, (d, _) => ((SlidingIndicator) d).UpdateActive()));

    /// <summary>液态玻璃背后的元素（放文字的那一层），不能包含指示条自己；没有设置时不启用液态玻璃。</summary>
    public FrameworkElement? Backdrop
    {
        get => (FrameworkElement?) GetValue(BackdropProperty);
        set => SetValue(BackdropProperty, value);
    }

    public static readonly DependencyProperty LiquidFillProperty = DependencyProperty.Register(
        nameof(LiquidFill), typeof(Brush), typeof(SlidingIndicator),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>水滴的底色，没有设置时用 <see cref="Fill" />。标准质感下不起作用。</summary>
    public Brush? LiquidFill
    {
        get => (Brush?) GetValue(LiquidFillProperty);
        set => SetValue(LiquidFillProperty, value);
    }

    /// <summary>这个指示条会不会画水滴；宿主里没有可单选的子项时也返回 false。</summary>
    protected virtual bool SupportsLiquid(FrameworkElement host) => false;

    /// <summary>只在液态玻璃质感下出现，标准质感下整个隐藏、由子项自己画选中。</summary>
    protected virtual bool IsLiquidOnly => false;

    /// <summary>水滴停下来时的形状，默认与 <see cref="GetShape" /> 相同。</summary>
    protected virtual Rect GetLiquidShape(FrameworkElement item, Rect itemBounds, out CornerRadius radius) =>
        GetShape(item, itemBounds, out radius);

    /// <summary>水滴的外观。<paramref name="motion" /> 是流动的程度：停下时 0，流动中间最大到 1。</summary>
    private protected virtual LiquidLook GetLiquidLook(double motion) => new()
    {
        Fill = LiquidFill ?? Fill,
        Refraction = 10,
        Bezel = 9,
        Highlight = 0.75,
        Edge = 0.16,
        Shadow = 0.7,
        ShadowSize = 10
    };

    /// <summary>胶囊形底槽里的水滴（按钮组、胶囊选项卡）：折射和阴影收小；深色主题下中性的底色提亮，免得比底槽还暗。</summary>
    private protected LiquidLook GetCapsuleLook()
    {
        var fill = LiquidFill ?? Fill;
        if (fill is SolidColorBrush { Color: var c } && Math.Max(c.R, Math.Max(c.G, c.B)) is var max and < 0x60
                                                     && max - Math.Min(c.R, Math.Min(c.G, c.B)) < max / 3)
        {
            fill = new SolidColorBrush(Color.FromArgb(c.A, Lift(c.R), Lift(c.G), Lift(c.B)));
            fill.Freeze();
        }

        return new LiquidLook
        {
            Fill = fill,
            Refraction = 8,
            Bezel = 7,
            Highlight = 0.75,
            Edge = 0.16,
            Shadow = 0.7,
            ShadowSize = 7
        };

        static byte Lift(byte value) => (byte) (value + (255 - value) * 0.15);
    }

    protected override int VisualChildrenCount => _drop == null ? 0 : 1;

    protected override Visual GetVisualChild(int index) =>
        _drop != null && index == 0 ? _drop : throw new ArgumentOutOfRangeException(nameof(index));

    private void OnLiquidSupportChanged(object? sender, EventArgs e) => UpdateActive();

    private void UpdateLiquid()
    {
        var wasLiquid = _isLiquid;
        _isLiquid = LiquidGlassSupport.IsActive && _host != null && Backdrop != null && SupportsLiquid(_host);
        if (_isLiquid)
        {
            _host!.SetValue(IsLiquidPropertyKey, ValueBoxes.TrueBox);
            if (_drop == null)
            {
                _drop = new LiquidDrop();
                AddVisualChild(_drop);
            }
        }
        else if (wasLiquid)
        {
            // 同一宿主可能有不止一个指示条，只清掉自己设的
            _host?.ClearValue(IsLiquidPropertyKey);
            ClearDrop();
        }

        InvalidateVisual();
    }

    private void ClearDrop()
    {
        _drop?.Clear();
        _isLiquid = false;
    }

    /// <summary>开始流向新的形状。</summary>
    private void StartFlow(Rect shape, CornerRadius radius)
    {
        var state = Flow((double) GetValue(ProgressProperty));
        _from = Approach(state.Head, shape);
        _fromTail = Approach(state.Tail, shape);
        _fromRadius = new CornerRadius(state.HeadRadius);
        _fromMerge = state.Merge;
        _to = shape;
        _toRadius = radius;
        BeginAnimation(ProgressProperty, new DoubleAnimation(0, 1, FlowDuration), HandoffBehavior.SnapshotAndReplace);
    }

    private static Rect Approach(Rect from, Rect to)
    {
        var delta = Center(to) - Center(from);
        if (delta.Length > MaxTravel)
        {
            from.Offset(delta * (1 - MaxTravel / delta.Length));
        }

        return from;
    }

    private static Point Center(Rect rect) => new(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);

    private readonly record struct FlowState(Rect Head, double HeadRadius, Rect Tail, double TailRadius, Rect Neck, double Merge, double Motion);

    /// <summary>某一时刻两块水滴的样子。t 是 0～1 的时间，各段的快慢在这里定。</summary>
    private FlowState Flow(double t)
    {
        var rest = Math.Max(_toRadius.TopLeft, _toRadius.BottomRight);
        if (t >= 1 || _from.IsEmpty || _fromTail.IsEmpty)
        {
            return new FlowState(_to, rest, _to, rest, Rect.Empty, 0, 0);
        }

        var travel = Center(_to) - Center(_from);
        var vertical = Math.Abs(travel.Y) > Math.Abs(travel.X);

        // 头滴：先快后慢，四分之三处到位；途中垂直于前进方向的那一边收窄，到位后再摊开
        var move = 1 - Math.Pow(1 - Math.Min(t / 0.75, 1), 3);
        var squeeze = Math.Sin(Math.PI * Math.Min(t / 0.9, 1));
        var head = Lerp(_from, _to, move);
        head = Scale(head, vertical, 1 - (vertical ? 0.4 : 0.22) * squeeze, 1);

        // 尾滴：先缩小，拉到一半才跟上，最后藏进头滴里
        var shrink = Smooth(t / 0.45);
        var follow = Smooth((t - 0.22) / 0.72);
        var small = Scale(_to, vertical, vertical ? 0.22 : 0.45, 0.5);
        var tail = Lerp(_fromTail, small, shrink);
        tail.Offset(Center(Lerp(_fromTail, _to, follow)) - Center(tail));

        // 脖子：连着两块的中心，越来越细，t = 0.55 时断开
        var size = Math.Min(_to.Width, _to.Height);
        var thickness = size * 0.8 * (1 - Smooth(t / 0.55));
        var neck = Rect.Empty;
        if (thickness > 0.5)
        {
            Point a = Center(head), b = Center(tail);
            neck = vertical
                ? new Rect((a.X + b.X - thickness) / 2, Math.Min(a.Y, b.Y), thickness, Math.Abs(a.Y - b.Y))
                : new Rect(Math.Min(a.X, b.X), (a.Y + b.Y - thickness) / 2, Math.Abs(a.X - b.X), thickness);
        }

        // 流动中两块都变圆
        var headRadius = Lerp(Lerp(_fromRadius.TopLeft, rest, t), Math.Min(head.Width, head.Height) / 2, squeeze);
        var tailRadius = Lerp(Lerp(_fromRadius.TopLeft, rest, t), Math.Min(tail.Width, tail.Height) / 2, shrink);

        // 两块重叠时合并会让外形胀大，所以开头和结尾都要收到 0
        var merge = Math.Max(size * 0.6 * Smooth(t / 0.3) * (1 - Smooth((t - 0.65) / 0.35)), _fromMerge * (1 - Smooth(t / 0.3)));
        return new FlowState(head, headRadius, tail, tailRadius, neck, merge, Math.Sin(Math.PI * t));
    }

    private static double Smooth(double x)
    {
        x = Math.Clamp(x, 0, 1);
        return x * x * (3 - 2 * x);
    }

    private static Rect Lerp(Rect a, Rect b, double t) => new(
        Lerp(a.X, b.X, t), Lerp(a.Y, b.Y, t), Lerp(a.Width, b.Width, t), Lerp(a.Height, b.Height, t));

    /// <summary>以中心为准缩放：across 是垂直于前进方向的比例，along 是沿前进方向的比例。</summary>
    private static Rect Scale(Rect rect, bool vertical, double across, double along)
    {
        var width = rect.Width * (vertical ? across : along);
        var height = rect.Height * (vertical ? along : across);
        return new Rect(rect.X + (rect.Width - width) / 2, rect.Y + (rect.Height - height) / 2, width, height);
    }

    private void RenderDrop()
    {
        if (_drop == null)
        {
            return;
        }

        if (_to.IsEmpty || _to.Width <= 0 || _to.Height <= 0 || Backdrop is not { } backdrop || PresentationSource.FromVisual(this) == null)
        {
            _drop.Clear();
            return;
        }

        var t = (double) GetValue(ProgressProperty);
        var state = Flow(t);
        var reserve = t < 1 && !_from.IsEmpty ? Rect.Union(Rect.Union(_from, _fromTail), _to) : Rect.Empty;
        _drop.Render(this, backdrop, state.Head, state.HeadRadius, state.Tail, state.TailRadius, state.Neck, state.Merge,
            GetLiquidLook(state.Motion), reserve);
    }
}
