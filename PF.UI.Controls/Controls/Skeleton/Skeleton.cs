using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>骨架块的形状。</summary>
public enum SkeletonShape
{
    /// <summary>若干行文字（<see cref="Skeleton.Lines" />），最后一行 60% 宽。</summary>
    Text,

    /// <summary>圆角矩形，大小由 Width / Height 决定（图片、按钮、表格单元）。</summary>
    Rect,

    /// <summary>圆形（头像、图标），未设大小时 32×32。</summary>
    Circle
}

/// <summary>
///     加载骨架块（3.0）：数据到来之前占位的灰块，通常放在 <see cref="SkeletonPanel" /> 的占位内容里。
///     <para>
///         光带：全程序共用一支渐变画刷、只有一个动画时钟（1.5 秒一圈），所有骨架块都用它，不是每块一个动画；
///         没有正在显示的骨架块时时钟停止。光带会让骨架所在区域每帧重绘，整页大表格在弱显卡上可设 <see cref="ShimmerEnabledProperty" /> = False 只留灰块。
///         <see cref="AnimationAssist.IsEnabled" /> 为 False（Windows 关闭动画效果、远程桌面）时只画灰块。
///     </para>
///     只画、不含子元素；颜色默认 Surface3Brush（放在 Surface1 卡片上），可用 <see cref="Fill" /> 改。
/// </summary>
public class Skeleton : FrameworkElement
{
    public Skeleton()
    {
        SetResourceReference(FillProperty, "Surface3Brush");
        Loaded += (_, _) =>
        {
            // Loaded 可能连续触发两次而中间没有 Unloaded：先退订，不会重复订阅静态事件
            AnimationAssist.Changed -= OnAnimationAssistChanged;
            AnimationAssist.Changed += OnAnimationAssistChanged;
            UpdateShimmer();
        };
        Unloaded += (_, _) =>
        {
            AnimationAssist.Changed -= OnAnimationAssistChanged;
            Shimmer.Release(this);
        };
        // 加载完成后占位只是折叠、还在树上：看不见就要让出时钟，否则动画一直空转
        IsVisibleChanged += (_, _) => UpdateShimmer();
    }

    #region 属性

    public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(
        nameof(Shape), typeof(SkeletonShape), typeof(Skeleton),
        new FrameworkPropertyMetadata(SkeletonShape.Text, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public SkeletonShape Shape
    {
        get => (SkeletonShape) GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    public static readonly DependencyProperty LinesProperty = DependencyProperty.Register(
        nameof(Lines), typeof(int), typeof(Skeleton),
        new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>文字行数（<see cref="SkeletonShape.Text" />），默认 1。</summary>
    public int Lines
    {
        get => (int) GetValue(LinesProperty);
        set => SetValue(LinesProperty, value);
    }

    public static readonly DependencyProperty LineHeightProperty = DependencyProperty.Register(
        nameof(LineHeight), typeof(double), typeof(Skeleton),
        new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>每行高度，默认 12。</summary>
    public double LineHeight
    {
        get => (double) GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    public static readonly DependencyProperty LineSpacingProperty = DependencyProperty.Register(
        nameof(LineSpacing), typeof(double), typeof(Skeleton),
        new FrameworkPropertyMetadata(8.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>行间距，默认 8。</summary>
    public double LineSpacing
    {
        get => (double) GetValue(LineSpacingProperty);
        set => SetValue(LineSpacingProperty, value);
    }

    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius), typeof(double), typeof(Skeleton),
        new FrameworkPropertyMetadata(4.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>圆角（矩形与文字行），默认 4。</summary>
    public double CornerRadius
    {
        get => (double) GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(Skeleton),
        new FrameworkPropertyMetadata(default(Brush), FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>块颜色，默认 Surface3Brush（跟随主题）。</summary>
    public Brush Fill
    {
        get => (Brush) GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>骨架屏是否播放流光动画，默认 True。会传给子元素，设在外层即可统一关闭。</summary>
    public static readonly DependencyProperty ShimmerEnabledProperty = DependencyProperty.RegisterAttached(
        "ShimmerEnabled", typeof(bool), typeof(Skeleton),
        new FrameworkPropertyMetadata(ValueBoxes.TrueBox, FrameworkPropertyMetadataOptions.Inherits, OnShimmerEnabledChanged));

    /// <summary>是否显示光带，可继承（设在 SkeletonPanel 或页面上），默认 True。</summary>
    public static void SetShimmerEnabled(DependencyObject element, bool value) => element.SetValue(ShimmerEnabledProperty, ValueBoxes.BooleanBox(value));

    public static bool GetShimmerEnabled(DependencyObject element) => (bool) element.GetValue(ShimmerEnabledProperty);

    private static void OnShimmerEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Skeleton skeleton)
        {
            skeleton.UpdateShimmer();
        }
    }

    #endregion

    private bool _shimmering;

    private void OnAnimationAssistChanged(object? sender, EventArgs e) => UpdateShimmer();

    private void UpdateShimmer()
    {
        var on = IsLoaded && IsVisible && GetShimmerEnabled(this) && AnimationAssist.IsEnabled;
        if (on)
        {
            Shimmer.Acquire(this);
        }
        else
        {
            Shimmer.Release(this);
        }

        if (_shimmering != on)
        {
            _shimmering = on;
            InvalidateVisual();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        switch (Shape)
        {
            case SkeletonShape.Text:
                var lines = Math.Max(1, Lines);
                return new Size(0, lines * LineHeight + (lines - 1) * LineSpacing);
            case SkeletonShape.Circle:
                return new Size(double.IsNaN(Width) ? 32 : 0, double.IsNaN(Height) ? 32 : 0);
            default:
                return new Size(0, 0);
        }
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var size = RenderSize;
        if (size.Width <= 0 || size.Height <= 0)
        {
            return;
        }

        var geometry = BuildGeometry(size);
        if (Fill != null)
        {
            drawingContext.DrawGeometry(Fill, null, geometry);
        }

        if (_shimmering)
        {
            drawingContext.DrawGeometry(Shimmer.Brush, null, geometry);
        }
    }

    private Geometry BuildGeometry(Size size)
    {
        switch (Shape)
        {
            case SkeletonShape.Circle:
                var d = Math.Min(size.Width, size.Height);
                return new EllipseGeometry(new Rect((size.Width - d) / 2, (size.Height - d) / 2, d, d));
            case SkeletonShape.Text:
                var group = new GeometryGroup();
                var lines = Math.Max(1, Lines);
                for (var i = 0; i < lines; i++)
                {
                    var width = i == lines - 1 && lines > 1 ? size.Width * 0.6 : size.Width;
                    var y = i * (LineHeight + LineSpacing);
                    var r = Math.Min(CornerRadius, LineHeight / 2);
                    group.Children.Add(new RectangleGeometry(new Rect(0, y, width, LineHeight), r, r));
                }

                // 光带移动时 WPF 每帧都要取图形范围：冻结的 PathGeometry 有缓存，GeometryGroup 每次都重新生成
                var path = PathGeometry.CreateFromGeometry(group);
                path.Freeze();
                return path;
            default:
                var radius = Math.Min(CornerRadius, Math.Min(size.Width, size.Height) / 2);
                return new RectangleGeometry(new Rect(size), radius, radius);
        }
    }

    /// <summary>全程序共用的光带画刷与唯一的动画时钟。</summary>
    private static class Shimmer
    {
        private static readonly HashSet<Skeleton> Users = new();

        private static readonly TranslateTransform Move = new(-1, 0);

        private static AnimationClock? _clock;

        public static readonly LinearGradientBrush Brush = CreateBrush();

        private static LinearGradientBrush CreateBrush()
        {
            // 半透明白色光带，深浅主题的灰块上都看得见；按每个块自己的范围映射
            var brush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0.5),
                EndPoint = new Point(1, 0.5),
                RelativeTransform = Move
            };
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.3));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0x4D, 255, 255, 255), 0.5));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.7));
            return brush;
        }

        public static void Acquire(Skeleton skeleton)
        {
            if (Users.Add(skeleton) && Users.Count == 1)
            {
                _clock = new DoubleAnimation(-1, 1, TimeSpan.FromMilliseconds(1500))
                {
                    RepeatBehavior = RepeatBehavior.Forever
                }.CreateClock();
                Move.ApplyAnimationClock(TranslateTransform.XProperty, _clock);
            }
        }

        public static void Release(Skeleton skeleton)
        {
            if (Users.Remove(skeleton) && Users.Count == 0)
            {
                // 只摘掉动画不够：循环的时钟在被垃圾回收之前还会一直走，界面静止时也每帧唤醒界面线程
                Move.ApplyAnimationClock(TranslateTransform.XProperty, null);
                _clock?.Controller?.Stop();
                _clock = null;
            }
        }
    }
}
