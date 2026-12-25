using System.Windows;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

public class MenuAttach
{
    /// <summary>子菜单弹出位置的垂直偏移。</summary>
    public static readonly DependencyProperty PopupVerticalOffsetProperty = DependencyProperty.RegisterAttached(
        "PopupVerticalOffset", typeof(double), typeof(MenuAttach), new PropertyMetadata(ValueBoxes.Double0Box));

    public static void SetPopupVerticalOffset(DependencyObject element, double value)
        => element.SetValue(PopupVerticalOffsetProperty, value);

    public static double GetPopupVerticalOffset(DependencyObject element)
        => (double) element.GetValue(PopupVerticalOffsetProperty);

    /// <summary>子菜单弹出位置的水平偏移。</summary>
    public static readonly DependencyProperty PopupHorizontalOffsetProperty = DependencyProperty.RegisterAttached(
        "PopupHorizontalOffset", typeof(double), typeof(MenuAttach), new PropertyMetadata(ValueBoxes.Double0Box));

    public static void SetPopupHorizontalOffset(DependencyObject element, double value)
        => element.SetValue(PopupHorizontalOffsetProperty, value);

    public static double GetPopupHorizontalOffset(DependencyObject element)
        => (double) element.GetValue(PopupHorizontalOffsetProperty);

    /// <summary>菜单项的内边距，决定菜单项的高度。加在 Menu 或 ContextMenu 上。</summary>
    public static readonly DependencyProperty ItemPaddingProperty = DependencyProperty.RegisterAttached(
        "ItemPadding", typeof(Thickness), typeof(MenuAttach), new PropertyMetadata(default(Thickness)));

    public static void SetItemPadding(DependencyObject element, Thickness value)
        => element.SetValue(ItemPaddingProperty, value);

    public static Thickness GetItemPadding(DependencyObject element)
        => (Thickness) element.GetValue(ItemPaddingProperty);
}
