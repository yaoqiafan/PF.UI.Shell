using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     滑块圆钮按住时变成的镜片，放在 Thumb 的模板里：按下时圆钮鼓大、变透，透出并折弯下面的轨道（CompareSlider 是两张图片），松开恢复。
///     没按住时不画，也不占开销；标准质感下不起作用。
/// </summary>
/// <remarks>
///     轨道的各段和圆钮是兄弟元素，不能整个拿来当背景（那样会包含圆钮自己），所以逐段取画面，在 <see cref="_scene" /> 里拼起来。
/// </remarks>
public class LiquidThumb : FrameworkElement
{
    private readonly LiquidDrop _drop = new();
    private readonly DrawingVisual _scene = new();
    private readonly List<(FrameworkElement Element, VisualBrush Brush)> _layers = new();
    private bool _tracking;

    public LiquidThumb()
    {
        IsHitTestVisible = false;
        Focusable = false;
        AddVisualChild(_drop);
        Unloaded += (_, _) =>
        {
            BeginAnimation(ProgressProperty, null);
            SetValue(ProgressProperty, 0.0);
            Clear();
        };
    }

    public static readonly DependencyProperty KnobProperty = DependencyProperty.Register(
        nameof(Knob), typeof(FrameworkElement), typeof(LiquidThumb));

    /// <summary>圆钮，镜片的位置和大小以它为准。</summary>
    public FrameworkElement? Knob
    {
        get => (FrameworkElement?) GetValue(KnobProperty);
        set => SetValue(KnobProperty, value);
    }

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(LiquidThumb));

    /// <summary>镜片的颜色：开始时与圆钮一样是实心的，按住后变淡。</summary>
    public Brush? Fill
    {
        get => (Brush?) GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public static readonly DependencyProperty TintOpacityProperty = DependencyProperty.Register(
        nameof(TintOpacity), typeof(double), typeof(LiquidThumb), new PropertyMetadata(0.15));

    /// <summary>按住时剩下多少颜色，0～1。</summary>
    public double TintOpacity
    {
        get => (double) GetValue(TintOpacityProperty);
        set => SetValue(TintOpacityProperty, value);
    }

    public static readonly DependencyProperty StartOpacityProperty = DependencyProperty.Register(
        nameof(StartOpacity), typeof(double), typeof(LiquidThumb), new PropertyMetadata(1.0));

    /// <summary>刚按下时的颜色浓度，0～1。默认 1，与实心圆钮衔接；圆钮是空心圆环时设成与 <see cref="TintOpacity" /> 一样，否则会先闪一下实心。</summary>
    public double StartOpacity
    {
        get => (double) GetValue(StartOpacityProperty);
        set => SetValue(StartOpacityProperty, value);
    }

    public static readonly DependencyProperty RefractionProperty = DependencyProperty.Register(
        nameof(Refraction), typeof(double), typeof(LiquidThumb), new PropertyMetadata(6.0));

    /// <summary>最外沿的折射位移。</summary>
    public double Refraction
    {
        get => (double) GetValue(RefractionProperty);
        set => SetValue(RefractionProperty, value);
    }

    public static readonly DependencyProperty PressedScaleProperty = DependencyProperty.Register(
        nameof(PressedScale), typeof(double), typeof(LiquidThumb), new PropertyMetadata(1.4));

    /// <summary>按住时放大到几倍。</summary>
    public double PressedScale
    {
        get => (double) GetValue(PressedScaleProperty);
        set => SetValue(PressedScaleProperty, value);
    }

    public static readonly DependencyProperty IsPressedProperty = DependencyProperty.Register(
        nameof(IsPressed), typeof(bool), typeof(LiquidThumb),
        new PropertyMetadata(ValueBoxes.FalseBox, (d, _) => ((LiquidThumb) d).OnIsPressedChanged()));

    /// <summary>是否按住，由模板触发器设置。</summary>
    public bool IsPressed
    {
        get => (bool) GetValue(IsPressedProperty);
        set => SetValue(IsPressedProperty, ValueBoxes.BooleanBox(value));
    }

    private static readonly DependencyPropertyKey KnobOpacityPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(KnobOpacity), typeof(double), typeof(LiquidThumb), new PropertyMetadata(1.0));

    public static readonly DependencyProperty KnobOpacityProperty = KnobOpacityPropertyKey.DependencyProperty;

    /// <summary>圆钮自己的透明度，供模板绑定：镜片出来时圆钮隐去。</summary>
    public double KnobOpacity => (double) GetValue(KnobOpacityProperty);

    private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress", typeof(double), typeof(LiquidThumb), new PropertyMetadata(0.0, (d, _) => ((LiquidThumb) d).OnProgress()));

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index) => _drop;

    private void OnIsPressedChanged()
    {
        var pressed = IsPressed && IsVisible && LiquidGlassSupport.IsActive;
        if (!pressed && (double) GetValue(ProgressProperty) <= 0)
        {
            return;
        }

        if (pressed)
        {
            FindLayers();
        }

        BeginAnimation(ProgressProperty, new DoubleAnimation(pressed ? 1 : 0, LiquidGlassOptions.Scale(pressed ? 180 : 240))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        }, HandoffBehavior.SnapshotAndReplace);
    }

    private void OnProgress()
    {
        var t = (double) GetValue(ProgressProperty);
        SetValue(KnobOpacityPropertyKey, 1 - Math.Min(t * 4, 1));
        if (t <= 0)
        {
            Clear();
            return;
        }

        if (!_tracking)
        {
            _tracking = true;
            LayoutUpdated += OnLayoutUpdated;
        }

        Render();
    }

    /// <summary>拖动时轨道重新排布，镜片里的画面要跟着换。</summary>
    private void OnLayoutUpdated(object? sender, EventArgs e) => Render();

    private void Clear()
    {
        if (_tracking)
        {
            _tracking = false;
            LayoutUpdated -= OnLayoutUpdated;
        }

        _drop.Clear();
        foreach (var (_, brush) in _layers)
        {
            brush.Visual = null;
        }

        _layers.Clear();
        using var context = _scene.RenderOpen();
    }

    /// <summary>找出圆钮后面的各层：轨道前面的底条（取色板是几层渐变矩形），再加轨道里除圆钮以外的各段。</summary>
    private void FindLayers()
    {
        _layers.Clear();
        if (TemplatedParent is not Thumb thumb || VisualTreeHelper.GetParent(thumb) is not FrameworkElement track)
        {
            return;
        }

        if (VisualTreeHelper.GetParent(track) is Panel panel)
        {
            foreach (UIElement child in panel.Children)
            {
                if (ReferenceEquals(child, track))
                {
                    break;
                }

                if (child is Border or Shape && child is FrameworkElement { IsVisible: true } layer)
                {
                    Add(layer);
                }
            }
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(track); i++)
        {
            if (VisualTreeHelper.GetChild(track, i) is FrameworkElement { IsVisible: true } child and not Thumb)
            {
                Add(child);
            }
        }

        void Add(FrameworkElement element) => _layers.Add((element, new VisualBrush(element)
        {
            ViewboxUnits = BrushMappingMode.Absolute,
            Stretch = Stretch.Fill,
            AutoLayoutContent = false
        }));
    }

    private void Render()
    {
        if (Knob is not { ActualWidth: > 0 } knob || PresentationSource.FromVisual(this) == null || !IsInSameWindow(knob))
        {
            return;
        }

        var t = (double) GetValue(ProgressProperty);
        var lens = knob.TransformToVisual(this).TransformBounds(new Rect(knob.RenderSize));
        var grow = lens.Width * (PressedScale - 1) / 2 * t;
        lens.Inflate(grow, grow);
        RenderScene(Rect.Inflate(lens, 24, 24));

        var color = GetColor(Fill);
        var start = Math.Clamp(StartOpacity, 0, 1);
        var alpha = start + (Math.Clamp(TintOpacity, 0, 1) - start) * t;
        _drop.Opacity = Math.Min(t * 4, 1);
        _drop.Render(this, _scene, LiquidFlow.Rest(lens, lens.Width / 2), new LiquidLook
        {
            Fill = Fill,
            Tint = Color.FromArgb((byte) (255 * alpha), color.R, color.G, color.B),
            Refraction = Refraction,
            Bezel = lens.Width * 0.3,
            Highlight = 0.85,
            Edge = 0.2,
            Shadow = 0.9,
            ShadowSize = 8,
            IsSolid = true
        }, LiquidReserve.None);
    }

    private bool IsInSameWindow(Visual visual) =>
        ReferenceEquals(PresentationSource.FromVisual(visual), PresentationSource.FromVisual(this));

    /// <summary>只取镜片附近的一小块，图片再大也不用整张重画。</summary>
    private void RenderScene(Rect area)
    {
        using var context = _scene.RenderOpen();
        foreach (var (element, brush) in _layers)
        {
            if (!IsInSameWindow(element) || VisualTreeHelper.GetParent(element) is not Visual parent)
            {
                continue;
            }

            var bounds = element.TransformToVisual(this).TransformBounds(new Rect(element.RenderSize));
            bounds.Intersect(area);
            if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
            {
                continue;
            }

            // VisualBrush 的绝对坐标包含元素自己的偏移，所以换算到它父元素的坐标系
            brush.Viewbox = TransformToVisual(parent).TransformBounds(bounds);
            context.DrawRectangle(brush, null, bounds);
        }
    }

    private static Color GetColor(Brush? brush) => brush switch
    {
        SolidColorBrush solid => solid.Color,
        GradientBrush { GradientStops: { Count: > 0 } stops } => stops[^1].Color,
        _ => Colors.White
    };
}
