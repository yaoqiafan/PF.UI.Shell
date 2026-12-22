using System;
using System.Windows;
using System.Windows.Controls;

namespace PF.UI.Controls;

/// <summary>
///     可收缩的内边距：空间够时按 Padding 留白；外部把控件设得比“内容 + 内边距”还小时，
///     先按比例缩小内边距，内容放不下了才会被裁剪。
///     用在按钮类模板里，避免设了较小的 Height / Width 或较大字号后文字被内边距挤掉一半。
/// </summary>
public class ElasticPadding : Decorator
{
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding), typeof(Thickness), typeof(ElasticPadding),
        new FrameworkPropertyMetadata(default(Thickness),
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

    public Thickness Padding
    {
        get => (Thickness) GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    protected override Size MeasureOverride(Size constraint)
    {
        var padding = Padding;
        var horizontal = padding.Left + padding.Right;
        var vertical = padding.Top + padding.Bottom;

        var child = Child;
        if (child == null)
        {
            return new Size(horizontal, vertical);
        }

        child.Measure(new Size(
            Math.Max(0, constraint.Width - horizontal),
            Math.Max(0, constraint.Height - vertical)));

        return new Size(child.DesiredSize.Width + horizontal, child.DesiredSize.Height + vertical);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var child = Child;
        if (child == null)
        {
            return arrangeSize;
        }

        var padding = Padding;
        var (left, right) = Shrink(padding.Left, padding.Right, arrangeSize.Width - child.DesiredSize.Width);
        var (top, bottom) = Shrink(padding.Top, padding.Bottom, arrangeSize.Height - child.DesiredSize.Height);

        child.Arrange(new Rect(
            left,
            top,
            Math.Max(0, arrangeSize.Width - left - right),
            Math.Max(0, arrangeSize.Height - top - bottom)));

        return arrangeSize;
    }

    /// <summary>剩余空间不够两侧内边距时按比例缩小，两侧比例不变。</summary>
    private static (double, double) Shrink(double first, double second, double room)
    {
        var total = first + second;
        if (total <= 0 || room >= total)
        {
            return (first, second);
        }

        var scale = Math.Max(0, room) / total;
        return (first * scale, second * scale);
    }
}
