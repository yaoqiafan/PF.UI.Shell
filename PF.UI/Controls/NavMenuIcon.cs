using PF.UI.Controls;
using PF.UI.Shared.Data;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace PF.UI.Views.Controls;

/// <summary>
///     侧边菜单图标，效果与 PF.AutoFramework 主窗口一致：分组 20 px；页面 18 px，
///     鼠标进入时先描边、再淡入填充并略微放大，离开时恢复。
/// </summary>
internal static class NavMenuIcon
{
    private const double GroupSize = 20;
    private const double PageSize = 18;
    private const double HoverScale = 1.18;

    private static readonly TimeSpan StrokeDuration = TimeSpan.FromSeconds(0.4);

    public static FrameworkElement CreateGroup(PackIconKind kind)
    {
        var path = new Path { Width = GroupSize, Height = GroupSize, Stretch = Stretch.Uniform, Data = GetGeometry(kind) };
        path.SetResourceReference(Shape.FillProperty, "TextIconBrush");
        return path;
    }

    public static void AttachPage(SideMenuItem item, PackIconKind kind)
    {
        if (GetGeometry(kind) is not { } geometry) return;

        var fill = new Path { Width = PageSize, Height = PageSize, Stretch = Stretch.Uniform, Data = geometry };
        fill.SetResourceReference(Shape.FillProperty, "TextIconBrush");

        var stroke = new AnimationPath
        {
            Width = PageSize,
            Height = PageSize,
            Data = geometry,
            PathLength = ComputeStrokePathLength(geometry, PageSize),
            StrokeThickness = 0,
            RepeatBehavior = new RepeatBehavior(1),
            FillBehavior = FillBehavior.HoldEnd,
            Duration = new Duration(StrokeDuration)
        };
        stroke.SetResourceReference(Shape.StrokeProperty, "TextIconBrush");

        var scale = new ScaleTransform(1, 1);
        item.Icon = new Grid
        {
            Width = PageSize,
            Height = PageSize,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = scale,
            Children = { fill, stroke }
        };

        item.MouseEnter += (_, _) =>
        {
            ScaleTo(scale, HoverScale, 0.18);
            stroke.StrokeThickness = 1;
            stroke.IsPlaying = false;
            stroke.IsPlaying = true;
            fill.BeginAnimation(UIElement.OpacityProperty, null);
            fill.Opacity = 0;
            fill.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.2)) { BeginTime = StrokeDuration });
        };
        item.MouseLeave += (_, _) =>
        {
            ScaleTo(scale, 1, 0.15);
            stroke.IsPlaying = false;
            stroke.StrokeThickness = 0;
            fill.BeginAnimation(UIElement.OpacityProperty, null);
            fill.Opacity = 1;
        };
    }

    private static void ScaleTo(ScaleTransform scale, double to, double seconds)
    {
        var animation = new DoubleAnimation(to, TimeSpan.FromSeconds(seconds))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    private static Geometry? GetGeometry(PackIconKind kind)
    {
        var data = new PackIcon { Kind = kind }.Data;
        return string.IsNullOrEmpty(data) ? null : Geometry.Parse(data);
    }

    /// <summary>描边总长度：展平为折线逐段求和，再按 Uniform 缩放换算，各图标描边速度一致。</summary>
    private static double ComputeStrokePathLength(Geometry geometry, double boxSize)
    {
        if (geometry == null || boxSize <= 0) return 0;

        var bounds = geometry.Bounds;
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0) return 0;

        double rawLength = 0;
        var flattened = geometry.GetFlattenedPathGeometry(0.05, ToleranceType.Absolute);
        foreach (var figure in flattened.Figures)
        {
            var previous = figure.StartPoint;
            foreach (var segment in figure.Segments)
            {
                switch (segment)
                {
                    case PolyLineSegment poly:
                        foreach (var point in poly.Points)
                        {
                            rawLength += (point - previous).Length;
                            previous = point;
                        }
                        break;
                    case LineSegment line:
                        rawLength += (line.Point - previous).Length;
                        previous = line.Point;
                        break;
                }
            }
            if (figure.IsClosed)
                rawLength += (previous - figure.StartPoint).Length;
        }

        var scale = Math.Min(boxSize / bounds.Width, boxSize / bounds.Height);
        return rawLength * scale;
    }
}
