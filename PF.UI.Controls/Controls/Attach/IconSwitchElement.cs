using System.Windows;
using System.Windows.Media;

namespace PF.UI.Controls;

public class IconSwitchElement : IconElement
{
    /// <summary>选中后显示的图标；不设时选中前后用同一个图标。</summary>
    public static readonly DependencyProperty GeometrySelectedProperty = DependencyProperty.RegisterAttached(
        "GeometrySelected", typeof(Geometry), typeof(IconSwitchElement), new PropertyMetadata(default(Geometry)));

    public static void SetGeometrySelected(DependencyObject element, Geometry value)
    {
        element.SetValue(GeometrySelectedProperty, value);
    }

    public static Geometry GetGeometrySelected(DependencyObject element)
    {
        return (Geometry) element.GetValue(GeometrySelectedProperty);
    }
}
