using System.Windows;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

public class TipElement
{
    /// <summary>是否显示提示，默认 Collapsed。</summary>
    public static readonly DependencyProperty VisibilityProperty = DependencyProperty.RegisterAttached(
        "Visibility", typeof(Visibility), typeof(TipElement), new PropertyMetadata(Visibility.Collapsed));

    public static void SetVisibility(DependencyObject element, Visibility value) => element.SetValue(VisibilityProperty, value);

    public static Visibility GetVisibility(DependencyObject element) => (Visibility) element.GetValue(VisibilityProperty);

    /// <summary>提示相对控件的位置。</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.RegisterAttached(
        "Placement", typeof(TipPlacementType), typeof(TipElement), new PropertyMetadata(default(TipPlacementType)));

    public static void SetPlacement(DependencyObject element, TipPlacementType value) => element.SetValue(PlacementProperty, value);

    public static TipPlacementType GetPlacement(DependencyObject element) => (TipPlacementType) element.GetValue(PlacementProperty);

    /// <summary>提示中数值的格式，默认 "#0.0"。</summary>
    public static readonly DependencyProperty StringFormatProperty = DependencyProperty.RegisterAttached(
        "StringFormat", typeof(string), typeof(TipElement), new PropertyMetadata("#0.0"));

    public static void SetStringFormat(DependencyObject element, string value)
        => element.SetValue(StringFormatProperty, value);

    public static string GetStringFormat(DependencyObject element)
        => (string) element.GetValue(StringFormatProperty);

    /// <summary>提示的内容。</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.RegisterAttached(
        "Content", typeof(object), typeof(TipElement), new PropertyMetadata(default(object)));

    public static void SetContent(DependencyObject element, object value) => element.SetValue(ContentProperty, value);
    public static object GetContent(DependencyObject element) => element.GetValue(ContentProperty);
}
