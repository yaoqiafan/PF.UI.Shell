using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     <see cref="LiquidSelection" /> 流动时的水滴，盖在各项上面，背景取自各项本身，所以文字透过水滴看得见。
///     停下后从装饰层拿掉。
/// </summary>
internal sealed class LiquidSelectionLayer : Adorner
{

    /// <summary>走到这里时选中项开始画自己的选中，水滴在它上面淡出。</summary>
    private const double Settle = 0.86;

    /// <summary>目标太远时只画最后这一段。</summary>
    private const double MaxTravel = 420;

    /// <summary>流动时一行的左右两头各往里收多少，见 <see cref="KeepWide" />。</summary>
    private const double MaxRetreat = 120;

    private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress", typeof(double), typeof(LiquidSelectionLayer),
        // 不用 AffectsRender：那样每一帧都会让整个窗口排一次版
        new PropertyMetadata(1.0, (d, _) => ((LiquidSelectionLayer) d).OnProgress()));

    private readonly ScrollContentPresenter _viewport;
    private readonly AdornerLayer _layer;
    private readonly FrameworkElement _items;
    private readonly Action _settling;
    private readonly LiquidDrop _drop = new();

    private FrameworkElement? _target;
    private object? _targetItem;
    private bool _settled;
    private bool _shown;

    private LiquidMotion _motion;
    private LiquidState _start;
    private bool _interrupted;
    private Rect _from;
    private double _fromRadius;
    private Rect _to;
    private double _toRadius;
    private LiquidLook _look;

    private LiquidSelectionLayer(FrameworkElement items, ScrollContentPresenter viewport, AdornerLayer layer, Action settling) : base(items)
    {
        _items = items;
        _viewport = viewport;
        _layer = layer;
        _settling = settling;
        IsHitTestVisible = false;
        AddVisualChild(_drop);
    }

    public static LiquidSelectionLayer? Create(FrameworkElement item, Action settling)
    {
        var viewport = VisualHelper.GetParent<ScrollContentPresenter>(item);
        return viewport is { AdornerLayer: { } layer, Content: FrameworkElement items } && items.IsAncestorOf(item)
            ? new LiquidSelectionLayer(items, viewport, layer, settling)
            : null;
    }

    /// <summary>容器现在对应的数据，用来判断它有没有被回收给别的数据。</summary>
    public static object? GetItem(FrameworkElement item) => item is DataGridRow row
        ? row.Item
        : ItemsControl.ItemsControlFromItemContainer(item)?.ItemContainerGenerator.ItemFromContainer(item);

    public bool IsAttachedTo(FrameworkElement item) => _items.IsAncestorOf(item) && _viewport.IsAncestorOf(_items);

    /// <summary>水滴正显示着，再换目标时要从它现在的样子接过去。</summary>
    public bool IsFlowing => _shown;

    /// <summary>只是按在旧位置上，还没出发。</summary>
    public bool IsHeld => _target == null;

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index) => _drop;

    /// <summary>按在某一项上不动；这一项不在画面里时返回 false。</summary>
    public bool Hold(FrameworkElement item)
    {
        if (!TryGetShape(item, out var shape, out var radius))
        {
            return false;
        }

        _target = null;
        _from = _to = shape;
        _fromRadius = _toRadius = radius;
        _look = GetLook(item);
        BeginAnimation(ProgressProperty, null);
        Show();
        return true;
    }

    /// <summary>流向某一项；这一项不在画面里时返回 false。</summary>
    public bool FlowTo(FrameworkElement item)
    {
        if (!TryGetShape(item, out var shape, out var radius))
        {
            return false;
        }

        var t = (double) GetValue(ProgressProperty);
        var state = Flow(t);
        _interrupted = t < 1;
        var delta = LiquidFlow.Center(shape) - LiquidFlow.Center(state.A);
        if (delta.Length > MaxTravel)
        {
            state = LiquidFlow.Offset(state, delta * (1 - MaxTravel / delta.Length));
        }

        _start = state;
        _from = state.A;
        _fromRadius = state.RadiusA;
        _to = shape;
        _toRadius = radius;
        _target = item;
        _targetItem = GetItem(item);
        _look = GetLook(item);
        _settled = false;
        _motion = LiquidFlow.Pick(LiquidGlassOptions.Motion, _motion);
        Show();
        BeginAnimation(ProgressProperty, new DoubleAnimation(0, 1, LiquidGlassOptions.FlowTime), HandoffBehavior.SnapshotAndReplace);
        return true;
    }

    public void Hide()
    {
        if (!_shown)
        {
            return;
        }

        _shown = false;
        _target = null;
        LayoutUpdated -= OnLayoutUpdated;
        BeginAnimation(ProgressProperty, null);
        _drop.Clear();
        _layer.Remove(this);
    }

    private void Show()
    {
        _drop.Opacity = 1;
        if (!_shown)
        {
            _shown = true;
            _layer.Add(this);
            LayoutUpdated += OnLayoutUpdated;
        }

        InvalidateVisual();
    }

    /// <summary>流动途中滚动了，或者上面的节点展开了：整段路一起平移；目标这一行被回收就停下。</summary>
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (_target == null)
        {
            return;
        }

        if (!Equals(GetItem(_target), _targetItem) || !TryGetShape(_target, out var shape, out _))
        {
            _settling();
            Hide();
            return;
        }

        var delta = LiquidFlow.Center(shape) - LiquidFlow.Center(_to);
        if (shape == _to)
        {
            return;
        }

        _to = shape;
        _from.Offset(delta);
        _start = LiquidFlow.Offset(_start, delta);
        InvalidateVisual();
    }

    private void OnProgress()
    {
        RenderDrop();
        var t = (double) GetValue(ProgressProperty);
        if (!_shown || _target == null || t < Settle)
        {
            return;
        }

        if (!_settled)
        {
            _settled = true;
            _settling();
        }

        if (t >= 1)
        {
            // 动画的最后一次回调里不能直接改可视树，等它走完
            var target = _target;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (ReferenceEquals(_target, target) && (double) GetValue(ProgressProperty) >= 1)
                {
                    Hide();
                }
            }));
        }
    }

    private LiquidState Flow(double t)
    {
        if (t >= 1)
        {
            return LiquidFlow.Rest(_to, _toRadius);
        }

        var state = KeepWide(LiquidFlow.At(_motion, _from, _fromRadius, _to, _toRadius, t));
        return _interrupted && t < 0.35 ? LiquidFlow.Blend(_start, state, LiquidFlow.Smooth(t / 0.35)) : state;
    }

    /// <summary>
    ///     表格的一行常有上千像素宽，按原样缩成一颗再摊开会晃眼。这里只让两头各往里收 <see cref="MaxRetreat" />，
    ///     其余的宽度保留；窄的树节点、下拉项几乎不受影响。
    /// </summary>
    private LiquidState KeepWide(in LiquidState state)
    {
        var full = Math.Min(_from.Width, _to.Width);
        var keep = full - MaxRetreat * 2;
        if (keep <= 0)
        {
            return state;
        }

        return state with
        {
            A = Widen(state.A), RadiusA = Math.Min(state.RadiusA, state.A.Height / 2),
            B = Widen(state.B), RadiusB = Math.Min(state.RadiusB, state.B.Height / 2),
            C = Widen(state.C)
        };

        Rect Widen(Rect rect)
        {
            if (rect.Width <= 0.5)
            {
                return rect;
            }

            var width = rect.Width + keep * Math.Max(0, 1 - rect.Width / full);
            return new Rect(rect.X - (width - rect.Width) / 2, rect.Y, width, rect.Height);
        }
    }

    protected override void OnRender(DrawingContext drawingContext) => RenderDrop();

    private void RenderDrop()
    {
        if (!_shown || PresentationSource.FromVisual(this) == null)
        {
            return;
        }

        var t = (double) GetValue(ProgressProperty);
        _drop.Opacity = _target == null ? 1 : 1 - LiquidFlow.Smooth((t - Settle) / (1 - Settle));
        var reserve = t < 1 ? LiquidFlow.Reserve(_start, _from, _to) : LiquidReserve.None;
        _drop.Render(this, _items, Flow(t), _look, reserve);
    }

    /// <summary>一项的选中块在画面里的范围。横向滚动的宽表格只取看得见的一段，否则水滴比屏幕还宽。</summary>
    private bool TryGetShape(FrameworkElement item, out Rect shape, out double radius)
    {
        shape = Rect.Empty;
        radius = 0;
        if (!item.IsVisible || !_items.IsAncestorOf(item))
        {
            return false;
        }

        // 各项模板里画选中底色的那个边框；树节点的容器还包着子节点，不能用整个容器
        var part = item is Control { Template: { } template } control
            ? (template.FindName("Bd", control) ?? template.FindName("DGR_Border", control)) as Border
            : null;
        var body = (FrameworkElement?) part ?? item;
        if (body.ActualWidth <= 0 || body.ActualHeight <= 0)
        {
            return false;
        }

        var bounds = body.TransformToVisual(_items).TransformBounds(new Rect(body.RenderSize));
        var viewport = _viewport.TransformToVisual(_items).TransformBounds(new Rect(_viewport.RenderSize));
        // 露出不到一半就算不在画面里
        var visible = Math.Min(bounds.Bottom, viewport.Bottom) - Math.Max(bounds.Top, viewport.Top);
        var left = Math.Max(bounds.Left, viewport.Left);
        var right = Math.Min(bounds.Right, viewport.Right);
        if (visible < bounds.Height / 2 || right - left < 8)
        {
            return false;
        }

        shape = new Rect(left, bounds.Top, right - left, bounds.Height);
        // 扁平风格的表格行是直角铺满，流动时也给一点圆角
        radius = Math.Max(part?.CornerRadius.TopLeft ?? 0, 6);
        return true;
    }

    private LiquidLook GetLook(FrameworkElement item)
    {
        // 列表时钟的时分秒，选中是主色底白字，其余列表是浅色底
        var isClock = item is ListBoxItem and not ComboBoxItem
                      && ItemsControl.ItemsControlFromItemContainer(item)?.TemplatedParent is ClockBase;
        // 与各项样式里选中时用的画刷一致；下拉列表里高亮但没选中的一项用悬停色
        var (fillKey, baseKey) = item switch
        {
            DataGridRow => ("RowActiveBrush", "RowBrush"),
            ComboBoxItem { IsSelected: false } => ("PopupItemHoverBrush", "PopupItemBrush"),
            ComboBoxItem => ("ItemActiveVividBrush", "PopupItemBrush"),
            SearchComboBoxItem { IsSelected: false } => ("PopupItemHoverBrush", "PopupItemBrush"),
            SearchComboBoxItem => ("ItemActiveBrush", "PopupItemBrush"),
            ListBoxItem when isClock => ("DarkPrimaryBrush", ""),
            ListViewItem => ("ItemActiveVividBrush", "ItemBrush"),
            ListBoxItem => ("ItemActiveBrush", "ItemBrush"),
            _ => ("ItemActiveBrush", "")
        };
        var fill = TryFindResource(fillKey) as Brush;
        var look = new LiquidLook
        {
            Fill = fill,
            Refraction = 7,
            Bezel = 8,
            Highlight = 0.7,
            Edge = 0.2,
            Shadow = 0.6,
            ShadowSize = 8
        };

        if (item is DataGridRow && TryFindResource("PrimarySolidBrush") is SolidColorBrush primary)
        {
            // 选中行的底色很浅，流动时加重一点才跟得住
            look.Fill = new SolidColorBrush(Mix(GetColor(fill), primary.Color, 0.3));
        }

        if (GetColor(TryFindResource(baseKey) as Brush).A > 0x80)
        {
            // 微浮雕的每一行是不透明的卡片，垫在下面的底色看不见，改成盖一层透明着色
            var tint = Mix(GetColor(look.Fill), GetColor(TryFindResource("PrimarySolidBrush") as Brush), 0.3);
            tint.A = 0x55;
            look.Tint = tint;
            // 行与行之间的空隙垫上行的底色，水滴里就不会露出一道道深色条
            look.Fill = TryFindResource(baseKey) as Brush;
        }
        else if (item is not (DataGridRow or ComboBoxItem { IsSelected: false } or SearchComboBoxItem { IsSelected: false }))
        {
            look.Ink = TryFindResource(isClock ? "OnPrimaryBrush" : "ItemActiveTextBrush") as Brush;
            look.InkSource = TryFindResource("PrimaryTextBrush") as Brush;
        }

        return look;
    }

    private static Color GetColor(Brush? brush) => brush switch
    {
        SolidColorBrush solid => solid.Color,
        GradientBrush { GradientStops: { Count: > 0 } stops } => stops[^1].Color,
        _ => Colors.Transparent
    };

    private static Color Mix(Color a, Color b, double k) => Color.FromArgb(a.A,
        (byte) (a.R + (b.R - a.R) * k), (byte) (a.G + (b.G - a.G) * k), (byte) (a.B + (b.B - a.B) * k));
}
