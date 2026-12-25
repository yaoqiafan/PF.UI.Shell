using System.Windows;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

public class ToggleButtonAttach
{
    /// <summary>开关上显示“|”和“○”标记，不靠颜色也能区分开和关，默认 False。</summary>
    public static readonly DependencyProperty ShowLabelProperty = DependencyProperty.RegisterAttached(
        "ShowLabel", typeof(bool), typeof(ToggleButtonAttach), new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetShowLabel(DependencyObject element, bool value) => element.SetValue(ShowLabelProperty, ValueBoxes.BooleanBox(value));

    public static bool GetShowLabel(DependencyObject element) => (bool) element.GetValue(ShowLabelProperty);
}
