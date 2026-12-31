using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     分页的液态玻璃底槽：中间一条放页码，左右各一个圆放翻页按钮。
///     翻到首页时左边的圆并进中间（已经不能再往前翻），离开首页再分出来；尾页在右边同理。
///     只在液态玻璃质感下显示。
/// </summary>
public class PaginationTrack : FrameworkElement
{
    private const double MergeDuration = 360;

    private readonly LiquidDrop _drop = new();

    public PaginationTrack()
    {
        IsHitTestVisible = false;
        AddVisualChild(_drop);
        SizeChanged += (_, _) => InvalidateVisual();
        Loaded += (_, _) =>
        {
            // Loaded 可能连续触发两次
            LiquidGlassOptions.StaticPropertyChanged -= OnOptionsChanged;
            LiquidGlassOptions.StaticPropertyChanged += OnOptionsChanged;
        };
        Unloaded += (_, _) =>
        {
            LiquidGlassOptions.StaticPropertyChanged -= OnOptionsChanged;
            _drop.Clear();
        };
        IsVisibleChanged += (_, _) =>
        {
            // 刚显示出来时直接到位
            Snap();
            if (!IsVisible)
            {
                _drop.Clear();
            }
        };
    }

    private void OnOptionsChanged(object? sender, PropertyChangedEventArgs e) => InvalidateVisual();

    public static readonly DependencyProperty PagesProperty = DependencyProperty.Register(
        nameof(Pages), typeof(FrameworkElement), typeof(PaginationTrack), new PropertyMetadata(null, OnPagesChanged));

    /// <summary>放页码的一条，底槽中间那段与它一样大。</summary>
    public FrameworkElement? Pages
    {
        get => (FrameworkElement?) GetValue(PagesProperty);
        set => SetValue(PagesProperty, value);
    }

    private static void OnPagesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var track = (PaginationTrack) d;
        if (e.OldValue is FrameworkElement old)
        {
            old.SizeChanged -= track.OnPagesSizeChanged;
        }

        if (e.NewValue is FrameworkElement pages)
        {
            pages.SizeChanged += track.OnPagesSizeChanged;
        }

        track.InvalidateVisual();
    }

    private void OnPagesSizeChanged(object sender, SizeChangedEventArgs e) => InvalidateVisual();

    public static readonly DependencyProperty PageIndexProperty = DependencyProperty.Register(
        nameof(PageIndex), typeof(int), typeof(PaginationTrack), new PropertyMetadata(1, OnPageChanged));

    public int PageIndex
    {
        get => (int) GetValue(PageIndexProperty);
        set => SetValue(PageIndexProperty, value);
    }

    public static readonly DependencyProperty MaxPageCountProperty = DependencyProperty.Register(
        nameof(MaxPageCount), typeof(int), typeof(PaginationTrack), new PropertyMetadata(1, OnPageChanged));

    public int MaxPageCount
    {
        get => (int) GetValue(MaxPageCountProperty);
        set => SetValue(MaxPageCountProperty, value);
    }

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(PaginationTrack),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>底槽的颜色。</summary>
    public Brush? Fill
    {
        get => (Brush?) GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    // 两边各自并入的程度：0 是分开的圆，1 是完全并进中间
    private static readonly DependencyProperty LeftMergeProperty = DependencyProperty.Register(
        "LeftMerge", typeof(double), typeof(PaginationTrack),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly DependencyProperty RightMergeProperty = DependencyProperty.Register(
        "RightMerge", typeof(double), typeof(PaginationTrack),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private double LeftTarget => PageIndex <= 1 ? 1 : 0;

    private double RightTarget => PageIndex >= MaxPageCount ? 1 : 0;

    private static void OnPageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var track = (PaginationTrack) d;
        if (!track.IsVisible || !AnimationAssist.IsEnabled)
        {
            track.Snap();
            return;
        }

        // 从现在的样子出发，连续点击时直接改向
        track.Flow(LeftMergeProperty, track.LeftTarget);
        track.Flow(RightMergeProperty, track.RightTarget);
    }

    private void Snap()
    {
        BeginAnimation(LeftMergeProperty, null);
        BeginAnimation(RightMergeProperty, null);
        SetValue(LeftMergeProperty, _leftTo = LeftTarget);
        SetValue(RightMergeProperty, _rightTo = RightTarget);
        InvalidateVisual();
    }

    private void Flow(DependencyProperty property, double to)
    {
        var target = property == LeftMergeProperty ? _leftTo : _rightTo;
        if (target == to)
        {
            return;
        }

        if (property == LeftMergeProperty)
        {
            _leftTo = to;
        }
        else
        {
            _rightTo = to;
        }

        BeginAnimation(property, new DoubleAnimation(to, LiquidGlassOptions.Scale(MergeDuration))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        }, HandoffBehavior.SnapshotAndReplace);
    }

    private double _leftTo = double.NaN;
    private double _rightTo = double.NaN;

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index) => _drop;

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Pages is not { ActualWidth: > 0 } pages || ActualWidth <= 0 || ActualHeight <= 0
            || !IsVisible || PresentationSource.FromVisual(this) is not { } source
            || !ReferenceEquals(source, PresentationSource.FromVisual(pages)))
        {
            _drop.Clear();
            return;
        }

        var height = ActualHeight;
        var middle = pages.TransformToVisual(this).TransformBounds(new Rect(pages.RenderSize));
        middle = new Rect(middle.X, 0, middle.Width, height);
        var left = (double) GetValue(LeftMergeProperty);
        var right = (double) GetValue(RightMergeProperty);

        // 圆朝中间伸长，伸进底槽一个半圆后外形就连成一条
        var leftBox = new Rect(0, 0, Lerp(height, middle.Left + height, left), height);
        var rightWidth = Lerp(height, ActualWidth - middle.Right + height, right);
        var rightBox = new Rect(ActualWidth - rightWidth, 0, rightWidth, height);

        // 融合只在两边靠近的那一段打开：完全重叠时再融合会让外形胀大
        var merge = 12 * Math.Max(Neck(left), Neck(right));
        var state = new LiquidState(middle, height / 2, leftBox, height / 2, rightBox, merge, 0);
        var look = new LiquidLook
        {
            Fill = Fill,
            Bezel = 7,
            Highlight = 0.55,
            Edge = 0.12,
            Shadow = 0.35,
            ShadowSize = 6
        };
        _drop.Render(this, null, state, look, new LiquidReserve(new Rect(RenderSize), 12));
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    private static double Neck(double t) => LiquidFlow.Smooth(t / 0.2) * (1 - LiquidFlow.Smooth((t - 0.5) / 0.45));
}
