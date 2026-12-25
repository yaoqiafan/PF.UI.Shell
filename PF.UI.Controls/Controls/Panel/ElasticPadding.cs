using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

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

        var available = new Size(
            Math.Max(0, constraint.Width - horizontal),
            Math.Max(0, constraint.Height - vertical));
        child.Measure(available);

        // 触摸密度只加大能长高的按钮：写死了大小、放不下时先退回标准内边距，内容与标准密度一样大
        if (ThemeManager.Density == UIDensity.Touch
            && (child.DesiredSize.Height >= available.Height - 0.01 || child.DesiredSize.Width >= available.Width - 0.01)
            && TryFindResource("ControlPadding") is Thickness densityPadding && densityPadding == padding)
        {
            vertical = Math.Min(vertical, 10);
            available = new Size(
                Math.Max(0, constraint.Width - Math.Min(horizontal, 20)),
                Math.Max(0, constraint.Height - vertical));
            child.Measure(available);
        }

        // DesiredSize 会被截到可用高度以内，看不出文字放不下；高度用满时再核对一行文字实际要多高，
        // 不够就让出上下内边距。只看文字：没设大小的图标会撑满可用高度，不能跟着放大。
        if (vertical > 0 && child.DesiredSize.Height >= available.Height - 0.01)
        {
            var textHeight = Math.Min(constraint.Height, GetTextLineHeight(child));
            if (textHeight > available.Height)
            {
                child.Measure(new Size(available.Width, textHeight));
            }
        }

        // 不能超过可用大小：否则 WPF 按期望大小排版再从左上角裁剪，内边距没有机会收缩，文字会偏下
        return new Size(
            Math.Min(constraint.Width, child.DesiredSize.Width + horizontal),
            Math.Min(constraint.Height, child.DesiredSize.Height + padding.Top + padding.Bottom));
    }

    /// <summary>内容里可见文字的最大单行高度，没有文字时为 0。</summary>
    private static double GetTextLineHeight(DependencyObject element)
    {
        if (element is UIElement { Visibility: Visibility.Collapsed })
        {
            return 0;
        }

        if (element is TextBlock text)
        {
            var line = double.IsNaN(text.LineHeight) ? text.FontSize * text.FontFamily.LineSpacing : text.LineHeight;
            return line + text.Padding.Top + text.Padding.Bottom + text.Margin.Top + text.Margin.Bottom;
        }

        var height = 0d;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            height = Math.Max(height, GetTextLineHeight(VisualTreeHelper.GetChild(element, i)));
        }

        return height;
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
