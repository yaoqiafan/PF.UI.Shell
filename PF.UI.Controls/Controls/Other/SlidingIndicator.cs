using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     选中指示的共用基类（3.0）：TabIndicator（标签下划线）、SideMenuIndicator（侧边菜单左侧色条）、ButtonGroupIndicator（按钮组选中描边）。
///     <para>
///         放在宿主控件模板里、盖住选中项所在的区域（不接收鼠标）；选中项变化时 0.25 秒从旧形状过渡到新形状
///         （位置、大小、圆角一起插值），只影响绘制、不重新布局。选中项位置因缩放、增删、展开折叠变化时（LayoutUpdated）直接对齐。
///     </para>
///     <para>
///         活动时在宿主上设 <see cref="IsActiveProperty" />，宿主的子项样式据此不再画自己的选中标记；
///         <see cref="IsAnimatedProperty" />（可继承，设在宿主上）为 False 时指示条隐藏，回到每项自己画。
///         跟随 <see cref="AnimationAssist.IsEnabled" />：关闭时直接跳到新位置。
///     </para>
///     <para>
///         控件质感是液态玻璃时（<see cref="LiquidGlassSupport.IsActive" />），会液态效果的指示条改画一块玻璃水滴：
///         切换时从旧项拉长、中间变细断开，再融进新项，见 SlidingIndicator.Liquid.cs。
///     </para>
/// </summary>
public abstract partial class SlidingIndicator : FrameworkElement
{
    private FrameworkElement? _host;

    private Rect _from = Rect.Empty;
    private CornerRadius _fromRadius;
    private Rect _to = Rect.Empty;
    private CornerRadius _toRadius;

    private bool _pending;

    protected SlidingIndicator()
    {
        IsHitTestVisible = false;
        Focusable = false;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsVisibleChanged += (_, _) => UpdateTracking();
        SizeChanged += (_, _) =>
        {
            if (!TracksLayout)
            {
                Update(false, false);
            }
        };
    }

    #region 附加属性（设在宿主上）

    /// <summary>是否使用滑动指示，设在宿主（TabControl、SideMenu、ButtonGroup）上，可继承，默认 True。</summary>
    public static readonly DependencyProperty IsAnimatedProperty = DependencyProperty.RegisterAttached(
        "IsAnimated", typeof(bool), typeof(SlidingIndicator),
        new FrameworkPropertyMetadata(ValueBoxes.TrueBox, FrameworkPropertyMetadataOptions.Inherits, OnIsAnimatedChanged));

    public static void SetIsAnimated(DependencyObject element, bool value) => element.SetValue(IsAnimatedProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsAnimated(DependencyObject element) => (bool) element.GetValue(IsAnimatedProperty);

    private static void OnIsAnimatedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SlidingIndicator indicator)
        {
            indicator.UpdateActive();
        }
    }

    /// <summary>
    ///     指示条正在工作（由指示条设在宿主上）：子项样式按“最近的宿主”读取，隐藏自己的选中标记。
    ///     不可继承：否则内容里嵌套的同类控件也会继承到 True，它的子项就没有选中标记了。
    /// </summary>
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.RegisterAttached(
        "IsActive", typeof(bool), typeof(SlidingIndicator), new PropertyMetadata(ValueBoxes.FalseBox));

    public static void SetIsActive(DependencyObject element, bool value) => element.SetValue(IsActiveProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsActive(DependencyObject element) => (bool) element.GetValue(IsActiveProperty);

    #endregion

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(SlidingIndicator),
        new FrameworkPropertyMetadata(default(Brush), FrameworkPropertyMetadataOptions.AffectsRender,
            (d, _) => ((SlidingIndicator) d).UpdateTracking()));

    /// <summary>指示的颜色（条的填充，或描边的颜色）。</summary>
    public Brush Fill
    {
        get => (Brush) GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>过渡进度 0→1：当前形状 = 旧形状与新形状按进度插值。</summary>
    private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress", typeof(double), typeof(SlidingIndicator),
        new FrameworkPropertyMetadata(1.0, (d, _) => ((SlidingIndicator) d).OnProgress()));

    /// <summary>
    ///     水滴是单独的绘图层，每一帧直接改它的参数；InvalidateVisual 会让整个窗口排一次版，还会叫醒所有监听 LayoutUpdated 的控件。
    /// </summary>
    private void OnProgress()
    {
        if (_isLiquid)
        {
            RenderDrop();
        }
        else
        {
            InvalidateVisual();
        }
    }

    /// <summary>宿主控件（模板的 TemplatedParent）。</summary>
    protected FrameworkElement? Host => _host;

    /// <summary>订阅宿主的选中变化，变化时调用 <see cref="RequestUpdate()" />。</summary>
    protected abstract void Attach(FrameworkElement host);

    protected abstract void Detach(FrameworkElement host);

    /// <summary>当前选中的子项（没有或不可见时返回 null）。</summary>
    protected abstract FrameworkElement? FindSelected(FrameworkElement host);

    /// <summary>由选中项在指示条坐标系里的范围算出要画的形状。</summary>
    protected abstract Rect GetShape(FrameworkElement item, Rect itemBounds, out CornerRadius radius);

    /// <summary>画出当前形状。</summary>
    protected abstract void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius);

    /// <summary>
    ///     形状太细、看不出玻璃的指示条（选项卡下划线）只借用流动的形状，不用着色器：返回 true 时过渡由 <see cref="DrawFlow" /> 画。
    /// </summary>
    private protected virtual bool FlowsAsLine => false;

    /// <summary>画流动途中的样子，<paramref name="t" /> 是 0～1 的进度。</summary>
    private protected virtual void DrawFlow(DrawingContext drawingContext, Rect from, Rect to, double t)
    {
    }

    /// <summary>流动途中占住的整个范围，被打断时从它出发。</summary>
    private protected virtual Rect GetFlowBody(Rect from, Rect to, double t) => to;

    /// <summary>位置会不会随窗口里别处的布局变化。只取决于自己大小的（开关）返回 false，不监听全局的 LayoutUpdated。</summary>
    protected virtual bool TracksLayout => true;

    /// <summary>现在没有东西可画（例如水滴已经代替了色条）：不监听布局，也不播放动画。</summary>
    protected virtual bool IsIdle => false;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _host = TemplatedParent as FrameworkElement;
        if (_host == null)
        {
            return;
        }

        if (_host.GetValue(PeersProperty) is not List<SlidingIndicator> peers)
        {
            _host.SetValue(PeersProperty, peers = new List<SlidingIndicator>());
        }

        if (!peers.Contains(this))
        {
            peers.Add(this);
        }

        Attach(_host);
        LiquidGlassSupport.Changed += OnLiquidSupportChanged;
        LiquidGlassOptions.StaticPropertyChanged += OnLiquidOptionsChanged;
        UpdateActive();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_host != null)
        {
            (_host.GetValue(PeersProperty) as List<SlidingIndicator>)?.Remove(this);
            Detach(_host);
            _host.ClearValue(IsActiveProperty);
            if (_isLiquid)
            {
                _host.ClearValue(IsLiquidPropertyKey);
            }
        }

        LiquidGlassSupport.Changed -= OnLiquidSupportChanged;
        LiquidGlassOptions.StaticPropertyChanged -= OnLiquidOptionsChanged;
        _active = _working = false;
        TrackLayout(false);
        ClearDrop();
        _host = null;
        _selected = null;
        _to = Rect.Empty;
    }

    private void UpdateActive()
    {
        if (_host == null)
        {
            return;
        }

        UpdateLiquid();
        var active = GetIsAnimated(this) && (_isLiquid || !IsLiquidOnly);
        _active = active;
        Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        if (active)
        {
            SetIsActive(_host, true);
            _to = Rect.Empty;
        }
        else
        {
            _host.ClearValue(IsActiveProperty);
        }

        UpdateTracking();
        if (active)
        {
            Update(false, true);
        }

        // 色条画不画取决于同一菜单里的底块是不是水滴，谁先更新不一定，所以都重新看一次
        foreach (var peer in (_host.GetValue(PeersProperty) as List<SlidingIndicator>)?.ToArray() ?? Array.Empty<SlidingIndicator>())
        {
            if (!ReferenceEquals(peer, this))
            {
                peer.UpdateTracking();
            }
        }
    }

    private bool _active;
    private bool _working;

    /// <summary>
    ///     看不见（在折叠的页里）或没有东西可画时不监听布局：LayoutUpdated 是全局的，窗口里每排一次版都会叫醒所有监听者。
    ///     重新开始时直接对齐，不从旧位置滑过来。
    /// </summary>
    private void UpdateTracking()
    {
        var working = _active && IsVisible && !IsIdle;
        TrackLayout(working && TracksLayout);
        if (_working == working)
        {
            return;
        }

        _working = working;
        _to = Rect.Empty;
        BeginAnimation(ProgressProperty, null);
        if (working)
        {
            Update(false, true);
        }

        InvalidateVisual();
    }

    private bool _tracking;

    private void TrackLayout(bool track)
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

    private bool _pendingAnimate;

    /// <summary>
    ///     选中变化：等这一轮布局完（新选中项可能还没排好）再取位置，滑过去。
    /// </summary>
    protected void RequestUpdate() => RequestUpdate(true);

    /// <summary>
    ///     同 <see cref="RequestUpdate()" />；<paramref name="animate" /> 为 False 时直接对齐，用于内容整个换掉（日历翻月）。
    ///     同一轮里只要有一次要滑就滑。
    /// </summary>
    protected void RequestUpdate(bool animate)
    {
        _pendingAnimate |= animate;
        if (_pending)
        {
            return;
        }

        _pending = true;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_pending)
            {
                return;
            }

            // 同一宿主有多个指示条时（扁平侧边菜单的底块和色条）一起开始，否则中间隔一帧，滑动时会错开
            var peers = _host?.GetValue(PeersProperty) as List<SlidingIndicator>;
            foreach (var indicator in peers?.ToArray() ?? new[] { this })
            {
                if (indicator._pending)
                {
                    indicator._pending = false;
                    var slide = indicator._pendingAnimate;
                    indicator._pendingAnimate = false;
                    indicator.Update(slide, true);
                }
            }

            _pending = false;
        }), DispatcherPriority.Loaded);
    }

    /// <summary>同一宿主模板里正在工作的指示条。</summary>
    private static readonly DependencyProperty PeersProperty = DependencyProperty.RegisterAttached(
        "Peers", typeof(List<SlidingIndicator>), typeof(SlidingIndicator));

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        // LayoutUpdated 是全局的：窗口里任何地方排一次版都会到这里。只重新取缓存的选中项位置，
        // 不再每次遍历宿主的可视树（侧边菜单项多时每一帧几百个元素）；选中项还没找到时才重新找
        if (!_pending)
        {
            // 还没找到（容器还没生成、暂时没有选中项）：最多每 250 ms 重新找一次
            var refind = false;
            if (_selected == null)
            {
                var now = Environment.TickCount64;
                if (now - _lastFind >= 250)
                {
                    _lastFind = now;
                    refind = true;
                }
            }

            Update(false, refind);
        }
    }

    private long _lastFind;

    /// <summary>上次找到的选中项（选中变化时重新找）。</summary>
    private FrameworkElement? _selected;

    private void Update(bool animate, bool refind)
    {
        if (_host == null || !_working)
        {
            return;
        }

        if (refind || _selected != null && PresentationSource.FromVisual(_selected) == null)
        {
            _selected = FindSelected(_host);
        }

        var item = _selected;
        var bounds = item == null ? Rect.Empty : GetBounds(item);
        if (bounds.IsEmpty)
        {
            if (!_to.IsEmpty)
            {
                _to = Rect.Empty;
                BeginAnimation(ProgressProperty, null);
                InvalidateVisual();
            }

            return;
        }

        var shape = _isLiquid ? GetLiquidShape(item!, bounds, out var radius) : GetShape(item!, bounds, out radius);
        if (shape == _to && radius == _toRadius)
        {
            return;
        }

        var hadShape = !_to.IsEmpty;
        if (!animate && hadShape && (double) GetValue(ProgressProperty) < 1)
        {
            // 过渡还没走完时位置又变了（例如分组正在展开）：只改终点继续滑，不直接跳过去
            _to = shape;
            _toRadius = radius;
            InvalidateVisual();
            return;
        }

        if (animate && hadShape && AnimationAssist.IsEnabled)
        {
            // 从“正在显示的形状”出发（上一段过渡可能还没走完）
            if (_isLiquid)
            {
                StartFlow(shape, radius);
                return;
            }

            _from = Current(out _fromRadius);
            _to = shape;
            _toRadius = radius;
            _flowsAsLine = FlowsAsLine;
            BeginAnimation(ProgressProperty, _flowsAsLine
                ? new DoubleAnimation(0, 1, LiquidGlassOptions.FlowTime)
                : new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(250))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                }, HandoffBehavior.SnapshotAndReplace);
        }
        else
        {
            _to = shape;
            _toRadius = radius;
            BeginAnimation(ProgressProperty, null);
            SetValue(ProgressProperty, 1.0);
            InvalidateVisual();
        }
    }

    /// <summary>这一段过渡是不是按 <see cref="DrawFlow" /> 画。出发时定下，中途切换质感不受影响。</summary>
    private bool _flowsAsLine;

    private Rect GetBounds(FrameworkElement item)
    {
        if (!item.IsVisible || item.ActualWidth <= 0 || item.ActualHeight <= 0
            || PresentationSource.FromVisual(this) is not { } a || !ReferenceEquals(a, PresentationSource.FromVisual(item)))
        {
            return Rect.Empty;
        }

        try
        {
            return item.TransformToVisual(this).TransformBounds(new Rect(item.RenderSize));
        }
        catch (InvalidOperationException)
        {
            return Rect.Empty;
        }
    }

    private Rect Current(out CornerRadius radius)
    {
        var t = (double) GetValue(ProgressProperty);
        if (t >= 1 || _from.IsEmpty)
        {
            radius = _toRadius;
            return _to;
        }

        if (_flowsAsLine)
        {
            radius = _toRadius;
            return GetFlowBody(_from, _to, t);
        }

        radius = new CornerRadius(
            Lerp(_fromRadius.TopLeft, _toRadius.TopLeft, t),
            Lerp(_fromRadius.TopRight, _toRadius.TopRight, t),
            Lerp(_fromRadius.BottomRight, _toRadius.BottomRight, t),
            Lerp(_fromRadius.BottomLeft, _toRadius.BottomLeft, t));
        return new Rect(
            Lerp(_from.X, _to.X, t),
            Lerp(_from.Y, _to.Y, t),
            Math.Max(0, Lerp(_from.Width, _to.Width, t)),
            Math.Max(0, Lerp(_from.Height, _to.Height, t)));
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (_isLiquid)
        {
            RenderDrop();
            return;
        }

        if (_to.IsEmpty || Fill == null)
        {
            return;
        }

        if (_flowsAsLine && !_from.IsEmpty && (double) GetValue(ProgressProperty) is var t and < 1)
        {
            DrawFlow(drawingContext, _from, _to, t);
            return;
        }

        var shape = Current(out var radius);
        if (shape.Width > 0 && shape.Height > 0)
        {
            Draw(drawingContext, shape, radius);
        }
    }

    /// <summary>画四个角各自不同的圆角矩形（填充或描边）。</summary>
    protected static Geometry RoundedRect(Rect rect, CornerRadius r)
    {
        if (r.TopLeft <= 0 && r.TopRight <= 0 && r.BottomRight <= 0 && r.BottomLeft <= 0)
        {
            return new RectangleGeometry(rect);
        }

        var max = Math.Min(rect.Width, rect.Height) / 2;
        double tl = Math.Min(r.TopLeft, max), tr = Math.Min(r.TopRight, max), br = Math.Min(r.BottomRight, max), bl = Math.Min(r.BottomLeft, max);
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(new Point(rect.Left + tl, rect.Top), true, true);
            ctx.LineTo(new Point(rect.Right - tr, rect.Top), true, false);
            if (tr > 0) ctx.ArcTo(new Point(rect.Right, rect.Top + tr), new Size(tr, tr), 0, false, SweepDirection.Clockwise, true, false);
            ctx.LineTo(new Point(rect.Right, rect.Bottom - br), true, false);
            if (br > 0) ctx.ArcTo(new Point(rect.Right - br, rect.Bottom), new Size(br, br), 0, false, SweepDirection.Clockwise, true, false);
            ctx.LineTo(new Point(rect.Left + bl, rect.Bottom), true, false);
            if (bl > 0) ctx.ArcTo(new Point(rect.Left, rect.Bottom - bl), new Size(bl, bl), 0, false, SweepDirection.Clockwise, true, false);
            ctx.LineTo(new Point(rect.Left, rect.Top + tl), true, false);
            if (tl > 0) ctx.ArcTo(new Point(rect.Left + tl, rect.Top), new Size(tl, tl), 0, false, SweepDirection.Clockwise, true, false);
        }

        geometry.Freeze();
        return geometry;
    }
}
