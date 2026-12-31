using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     步骤条的液态玻璃水滴，放在 StepBar 的模板里：换步骤时从旧的圆点流到新的圆点，到位后淡出，由圆点自己画当前步骤。
///     标准质感下不起作用。
/// </summary>
public class StepBarIndicator : FrameworkElement
{
    /// <summary>走到这里时圆点开始画自己的样子，水滴在它上面淡出。</summary>
    private const double Settle = 0.86;

    /// <summary>目标太远时只画最后这一段。</summary>
    private const double MaxTravel = 560;

    private readonly LiquidDrop _drop = new();
    private StepBar? _host;
    private int _index = -1;
    private StepBarItem? _flowing;
    private bool _running;
    private LiquidMotion _motion;
    private LiquidState _start;
    private bool _interrupted;
    private Rect _from;
    private double _fromRadius;
    private Rect _to;

    public StepBarIndicator()
    {
        IsHitTestVisible = false;
        Focusable = false;
        AddVisualChild(_drop);
        Loaded += (_, _) =>
        {
            Detach();
            _host = TemplatedParent as StepBar;
            if (_host != null)
            {
                _index = _host.StepIndex;
                _host.StepChanged += OnStepChanged;
            }
        };
        Unloaded += (_, _) => Detach();
        // 步骤条自己变了大小，圆点都挪了位置，直接停下
        SizeChanged += (_, _) => Stop();
    }

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(StepBarIndicator));

    /// <summary>水滴的颜色，与当前步骤的圆点一致。</summary>
    public Brush? Fill
    {
        get => (Brush?) GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress", typeof(double), typeof(StepBarIndicator), new PropertyMetadata(1.0, (d, _) => ((StepBarIndicator) d).OnProgress()));

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index) => _drop;

    private void Detach()
    {
        if (_host != null)
        {
            _host.StepChanged -= OnStepChanged;
            _host = null;
        }

        Stop();
    }

    private void OnStepChanged(object? sender, FunctionEventArgs<int> e)
    {
        // 步骤的内容里嵌着另一个步骤条时，它的事件也会冒泡上来
        if (_host == null || !ReferenceEquals(e.OriginalSource, _host) || e.Info == _index)
        {
            return;
        }

        var old = _index;
        _index = e.Info;
        if (!LiquidGlassSupport.IsActive || !IsVisible || GetItem(_index) is not { } item
            || GetNode(GetItem(old)) is not { } from || GetNode(item) is not { } to)
        {
            Stop();
            return;
        }

        var t = (double) GetValue(ProgressProperty);
        _interrupted = _running && t < 1;
        var state = _interrupted ? Flow(t) : LiquidFlow.Rest(from, from.Height / 2);
        var delta = LiquidFlow.Center(to) - LiquidFlow.Center(state.A);
        if (delta.Length > MaxTravel)
        {
            state = LiquidFlow.Offset(state, delta * (1 - MaxTravel / delta.Length));
        }

        _start = state;
        _from = state.A;
        _fromRadius = state.RadiusA;
        _to = to;
        _motion = LiquidFlow.Pick(LiquidGlassOptions.Motion, _motion);
        SetFlowing(item);
        _running = true;
        BeginAnimation(ProgressProperty, new DoubleAnimation(0, 1, LiquidGlassOptions.FlowTime), HandoffBehavior.SnapshotAndReplace);
    }

    private StepBarItem? GetItem(int index) =>
        index < 0 ? null : _host?.ItemContainerGenerator.ContainerFromIndex(index) as StepBarItem;

    private Rect? GetNode(StepBarItem? item) => item != null && FindNode(item) is { ActualWidth: > 0, IsVisible: true } node
        ? node.TransformToVisual(this).TransformBounds(new Rect(node.RenderSize))
        : null;

    /// <summary>圆点是节点模板里名为 Node 的边框。</summary>
    private static Border? FindNode(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is Border { Name: "Node" } node)
            {
                return node;
            }

            if (FindNode(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private void SetFlowing(StepBarItem? item)
    {
        if (ReferenceEquals(_flowing, item))
        {
            return;
        }

        _flowing?.ClearValue(LiquidSelection.IsFlowingPropertyKey);
        _flowing = item;
        _flowing?.SetValue(LiquidSelection.IsFlowingPropertyKey, ValueBoxes.TrueBox);
    }

    private void Stop()
    {
        if (!_running)
        {
            return;
        }

        _running = false;
        BeginAnimation(ProgressProperty, null);
        SetFlowing(null);
        _drop.Clear();
    }

    private LiquidState Flow(double t)
    {
        var state = LiquidFlow.At(_motion, _from, _fromRadius, _to, _to.Height / 2, t);
        return _interrupted && t < 0.35 ? LiquidFlow.Blend(_start, state, LiquidFlow.Smooth(t / 0.35)) : state;
    }

    private void OnProgress()
    {
        if (!_running)
        {
            return;
        }

        var t = (double) GetValue(ProgressProperty);
        if (t >= 1)
        {
            Stop();
            return;
        }

        if (t >= Settle)
        {
            SetFlowing(null);
        }

        _drop.Opacity = 1 - LiquidFlow.Smooth((t - Settle) / (1 - Settle));
        _drop.Render(this, null, Flow(t), new LiquidLook
        {
            Fill = Fill,
            Bezel = 7,
            Highlight = 0.75,
            Edge = 0.16,
            Shadow = 0.7,
            ShadowSize = 7
        }, LiquidFlow.Reserve(_start, _from, _to));
    }
}
