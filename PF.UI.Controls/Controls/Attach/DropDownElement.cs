using System.Windows;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

public class DropDownElement
{
    /// <summary>下拉面板与输入框等宽，默认 False（内容更宽时面板可以更宽）。</summary>
    public static readonly DependencyProperty ConsistentWidthProperty = DependencyProperty.RegisterAttached(
        "ConsistentWidth", typeof(bool), typeof(DropDownElement),
        new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetConsistentWidth(DependencyObject element, bool value)
        => element.SetValue(ConsistentWidthProperty, ValueBoxes.BooleanBox(value));

    public static bool GetConsistentWidth(DependencyObject element)
        => (bool) element.GetValue(ConsistentWidthProperty);

    /// <summary>下拉面板的宽度完全由内容决定（可以比输入框窄，也不限制最大宽度），默认 False。</summary>
    public static readonly DependencyProperty AutoWidthProperty = DependencyProperty.RegisterAttached(
        "AutoWidth", typeof(bool), typeof(DropDownElement),
        new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetAutoWidth(DependencyObject element, bool value)
        => element.SetValue(AutoWidthProperty, ValueBoxes.BooleanBox(value));

    public static bool GetAutoWidth(DependencyObject element)
        => (bool) element.GetValue(AutoWidthProperty);
}
