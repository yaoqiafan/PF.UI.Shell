using System.Windows;
using System.Windows.Media;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

public class TitleElement
{
    /// <summary>标题文字，例如输入框前面或上面的标签。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.RegisterAttached(
        "Title", typeof(string), typeof(TitleElement), new PropertyMetadata(default(string)));

    public static void SetTitle(DependencyObject element, string value)
        => element.SetValue(TitleProperty, value);

    public static string GetTitle(DependencyObject element)
        => (string) element.GetValue(TitleProperty);

    /// <summary>标题部分的背景。</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.RegisterAttached(
        "Background", typeof(Brush), typeof(TitleElement), new FrameworkPropertyMetadata(default(Brush), FrameworkPropertyMetadataOptions.Inherits));

    public static void SetBackground(DependencyObject element, Brush value)
        => element.SetValue(BackgroundProperty, value);

    public static Brush GetBackground(DependencyObject element)
        => (Brush) element.GetValue(BackgroundProperty);

    /// <summary>标题部分的文字颜色；进度条、角标用它做自身文字的颜色。</summary>
    public static readonly DependencyProperty ForegroundProperty = DependencyProperty.RegisterAttached(
        "Foreground", typeof(Brush), typeof(TitleElement), new FrameworkPropertyMetadata(default(Brush), FrameworkPropertyMetadataOptions.Inherits));

    public static void SetForeground(DependencyObject element, Brush value)
        => element.SetValue(ForegroundProperty, value);

    public static Brush GetForeground(DependencyObject element)
        => (Brush) element.GetValue(ForegroundProperty);

    /// <summary>标题部分的边框颜色。</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.RegisterAttached(
        "BorderBrush", typeof(Brush), typeof(TitleElement), new FrameworkPropertyMetadata(default(Brush), FrameworkPropertyMetadataOptions.Inherits));

    public static void SetBorderBrush(DependencyObject element, Brush value)
        => element.SetValue(BorderBrushProperty, value);

    public static Brush GetBorderBrush(DependencyObject element)
        => (Brush) element.GetValue(BorderBrushProperty);

    /// <summary>标题在控件的上方（Top，默认）还是左侧（Left）。</summary>
    public static readonly DependencyProperty TitlePlacementProperty = DependencyProperty.RegisterAttached(
        "TitlePlacement", typeof(TitlePlacementType), typeof(TitleElement), new FrameworkPropertyMetadata(TitlePlacementType.Top, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetTitlePlacement(DependencyObject element, TitlePlacementType value)
        => element.SetValue(TitlePlacementProperty, value);

    public static TitlePlacementType GetTitlePlacement(DependencyObject element)
        => (TitlePlacementType) element.GetValue(TitlePlacementProperty);

    /// <summary>标题在左侧时的宽度，默认 Auto。多行表单设成同一个值可以对齐。</summary>
    public static readonly DependencyProperty TitleWidthProperty = DependencyProperty.RegisterAttached(
        "TitleWidth", typeof(GridLength), typeof(TitleElement), new FrameworkPropertyMetadata(GridLength.Auto, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetTitleWidth(DependencyObject element, GridLength value) => element.SetValue(TitleWidthProperty, value);

    public static GridLength GetTitleWidth(DependencyObject element) => (GridLength) element.GetValue(TitleWidthProperty);

    /// <summary>标题的水平对齐。</summary>
    public static readonly DependencyProperty HorizontalAlignmentProperty = DependencyProperty.RegisterAttached(
        "HorizontalAlignment", typeof(HorizontalAlignment), typeof(TitleElement), new FrameworkPropertyMetadata(default(HorizontalAlignment), FrameworkPropertyMetadataOptions.Inherits));

    public static void SetHorizontalAlignment(DependencyObject element, HorizontalAlignment value)
        => element.SetValue(HorizontalAlignmentProperty, value);

    public static HorizontalAlignment GetHorizontalAlignment(DependencyObject element)
        => (HorizontalAlignment) element.GetValue(HorizontalAlignmentProperty);

    /// <summary>标题的垂直对齐。</summary>
    public static readonly DependencyProperty VerticalAlignmentProperty = DependencyProperty.RegisterAttached(
        "VerticalAlignment", typeof(VerticalAlignment), typeof(TitleElement), new FrameworkPropertyMetadata(default(VerticalAlignment), FrameworkPropertyMetadataOptions.Inherits));

    public static void SetVerticalAlignment(DependencyObject element, VerticalAlignment value)
        => element.SetValue(VerticalAlignmentProperty, value);

    public static VerticalAlignment GetVerticalAlignment(DependencyObject element)
        => (VerticalAlignment) element.GetValue(VerticalAlignmentProperty);

    /// <summary>标题在左侧时的外边距。</summary>
    public static readonly DependencyProperty MarginOnTheLeftProperty = DependencyProperty.RegisterAttached(
        "MarginOnTheLeft", typeof(Thickness), typeof(TitleElement), new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.Inherits));

    public static void SetMarginOnTheLeft(DependencyObject element, Thickness value)
        => element.SetValue(MarginOnTheLeftProperty, value);

    public static Thickness GetMarginOnTheLeft(DependencyObject element)
        => (Thickness) element.GetValue(MarginOnTheLeftProperty);

    /// <summary>标题在上方时的外边距。</summary>
    public static readonly DependencyProperty MarginOnTheTopProperty = DependencyProperty.RegisterAttached(
        "MarginOnTheTop", typeof(Thickness), typeof(TitleElement), new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.Inherits));

    public static void SetMarginOnTheTop(DependencyObject element, Thickness value)
        => element.SetValue(MarginOnTheTopProperty, value);

    public static Thickness GetMarginOnTheTop(DependencyObject element)
        => (Thickness) element.GetValue(MarginOnTheTopProperty);

    /// <summary>标题部分的内边距。</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.RegisterAttached(
        "Padding", typeof(Thickness), typeof(TitleElement), new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.Inherits));

    public static void SetPadding(DependencyObject element, Thickness value) => element.SetValue(PaddingProperty, value);

    public static Thickness GetPadding(DependencyObject element) => (Thickness) element.GetValue(PaddingProperty);

    /// <summary>标题部分的最小高度。</summary>
    public static readonly DependencyProperty MinHeightProperty =
        DependencyProperty.RegisterAttached("MinHeight", typeof(double), typeof(TitleElement), new PropertyMetadata(ValueBoxes.Double0Box));

    public static double GetMinHeight(DependencyObject obj) => (double) obj.GetValue(MinHeightProperty);

    public static void SetMinHeight(DependencyObject obj, double value) => obj.SetValue(MinHeightProperty, value);

    /// <summary>标题部分的最小宽度。</summary>
    public static readonly DependencyProperty MinWidthProperty =
        DependencyProperty.RegisterAttached("MinWidth", typeof(double), typeof(TitleElement), new PropertyMetadata(ValueBoxes.Double0Box));

    public static double GetMinWidth(DependencyObject obj) => (double) obj.GetValue(MinWidthProperty);

    public static void SetMinWidth(DependencyObject obj, double value) => obj.SetValue(MinWidthProperty, value);
}
