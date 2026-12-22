using System.Windows;

namespace PF.UI.Controls;

public class TimePropertyEditor : PropertyEditorBase
{
    public override FrameworkElement CreateElement(PropertyItem propertyItem) => new TimePicker
    {
        IsEnabled = !propertyItem.IsReadOnly
    };

    public override DependencyProperty GetDependencyProperty() => TimePicker.SelectedTimeProperty;
}
