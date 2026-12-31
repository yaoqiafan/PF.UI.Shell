using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

/// <summary>选中指示的液态玻璃画法。</summary>
/// <remarks>
///     切换时的形状变化有几种，见 <see cref="LiquidMotion" />；算式在 LiquidFlow.cs。
///     连续点击时从正在显示的样子出发，直接流向最新一项，不排队。
/// </remarks>
public abstract partial class SlidingIndicator
{
    /// <summary>目标太远时（长菜单跨很多组）只画最后这一段，否则一帧要跨过半个屏幕，看着是闪。</summary>
    private const double MaxTravel = 560;

    private bool _isLiquid;
    private LiquidDrop? _drop;

    // 这一段流动用的动效；出发时的样子，上一段没走完就又点了时要从它接过来
    private LiquidMotion _motion;
    private LiquidState _start;
    private bool _interrupted;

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

    public static readonly DependencyProperty LiquidInkProperty = DependencyProperty.Register(
        nameof(LiquidInk), typeof(Brush), typeof(SlidingIndicator),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    ///     水滴里文字的颜色。水滴盖到哪里，哪里的文字就换成这个颜色，所以流动途中也看得清；
    ///     这时子项自己不要再因为选中而变色。没有设置时文字保持原样。
    /// </summary>
    public Brush? LiquidInk
    {
        get => (Brush?) GetValue(LiquidInkProperty);
        set => SetValue(LiquidInkProperty, value);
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
            ShadowSize = 7,
            Ink = LiquidInk,
            InkSource = (_selected as Control)?.Foreground
        };

        static byte Lift(byte value) => (byte) (value + (255 - value) * 0.15);
    }

    protected override int VisualChildrenCount => _drop == null ? 0 : 1;

    protected override Visual GetVisualChild(int index) =>
        _drop != null && index == 0 ? _drop : throw new ArgumentOutOfRangeException(nameof(index));

    private void OnLiquidSupportChanged(object? sender, EventArgs e) => UpdateActive();

    private void OnLiquidOptionsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_isLiquid)
        {
            InvalidateVisual();
        }
    }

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
        var t = (double) GetValue(ProgressProperty);
        var state = Flow(t);
        _interrupted = t < 1 && !_from.IsEmpty;

        // 目标太远时把出发点挪近
        var delta = LiquidFlow.Center(shape) - LiquidFlow.Center(state.A);
        if (delta.Length > MaxTravel)
        {
            state = LiquidFlow.Offset(state, delta * (1 - MaxTravel / delta.Length));
        }

        _start = state;
        _from = state.A;
        _fromRadius = new CornerRadius(state.RadiusA);
        _to = shape;
        _toRadius = radius;
        _motion = LiquidFlow.Pick(LiquidGlassOptions.Motion, _motion);
        BeginAnimation(ProgressProperty, new DoubleAnimation(0, 1, LiquidGlassOptions.FlowTime), HandoffBehavior.SnapshotAndReplace);
    }

    private LiquidState Flow(double t)
    {
        var rest = Math.Max(_toRadius.TopLeft, _toRadius.BottomRight);
        if (t >= 1 || _from.IsEmpty)
        {
            return LiquidFlow.Rest(_to, rest);
        }

        var state = LiquidFlow.At(_motion, _from, _fromRadius.TopLeft, _to, rest, t);
        return _interrupted && t < 0.35 ? LiquidFlow.Blend(_start, state, LiquidFlow.Smooth(t / 0.35)) : state;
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
        var reserve = t < 1 && !_from.IsEmpty ? LiquidFlow.Reserve(_start, _from, _to) : LiquidReserve.None;
        _drop.Render(this, backdrop, state, GetLiquidLook(state.Motion), reserve);
    }
}
