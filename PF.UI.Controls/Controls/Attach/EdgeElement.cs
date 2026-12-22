using System.Windows;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

public class EdgeElement
{
    public static readonly DependencyProperty LeftContentProperty = DependencyProperty.RegisterAttached(
        "LeftContent", typeof(object), typeof(EdgeElement), new PropertyMetadata(default(object), OnEdgeContentChanged));

    public static void SetLeftContent(DependencyObject element, object value) => element.SetValue(LeftContentProperty, value);

    public static object GetLeftContent(DependencyObject element) => element.GetValue(LeftContentProperty);

    public static readonly DependencyProperty ShowEdgeContentProperty = DependencyProperty.RegisterAttached(
        "ShowEdgeContent", typeof(bool), typeof(EdgeElement), new PropertyMetadata(ValueBoxes.FalseBox));

    public static void SetShowEdgeContent(DependencyObject element, bool value) => element.SetValue(ShowEdgeContentProperty, ValueBoxes.BooleanBox(value));

    public static bool GetShowEdgeContent(DependencyObject element) => (bool) element.GetValue(ShowEdgeContentProperty);

    // 3.0：只有 LeftContent 有模板显示，Top / Right / Bottom 三个属性已删除（设置后看不到，还会让列表项多出左侧空位）
    private static void OnEdgeContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        SetShowEdgeContent(d, GetLeftContent(d) != null);
}
