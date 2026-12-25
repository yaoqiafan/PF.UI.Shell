using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools.Converter;


namespace PF.UI.Controls;

public class BorderElement
{
    /// <summary>控件的圆角。会传给子元素，嵌套的控件需要不同圆角时要自己再设一次。</summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.RegisterAttached(
        "CornerRadius", typeof(CornerRadius), typeof(BorderElement), new FrameworkPropertyMetadata(default(CornerRadius), FrameworkPropertyMetadataOptions.Inherits));

    public static void SetCornerRadius(DependencyObject element, CornerRadius value) => element.SetValue(CornerRadiusProperty, value);

    public static CornerRadius GetCornerRadius(DependencyObject element) => (CornerRadius) element.GetValue(CornerRadiusProperty);

    /// <summary>加在 Border 上：圆角始终取宽高较小值的一半，画成圆形或胶囊形。</summary>
    public static readonly DependencyProperty CircularProperty = DependencyProperty.RegisterAttached(
        "Circular", typeof(bool), typeof(BorderElement), new PropertyMetadata(ValueBoxes.FalseBox, OnCircularChanged));

    private static void OnCircularChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Border border)
        {
            if ((bool) e.NewValue)
            {
                var binding = new MultiBinding
                {
                    Converter = new BorderCircularConverter()
                };
                binding.Bindings.Add(new Binding(FrameworkElement.ActualWidthProperty.Name) { Source = border });
                binding.Bindings.Add(new Binding(FrameworkElement.ActualHeightProperty.Name) { Source = border });
                border.SetBinding(Border.CornerRadiusProperty, binding);
            }
            else
            {
                BindingOperations.ClearBinding(border, FrameworkElement.ActualWidthProperty);
                BindingOperations.ClearBinding(border, FrameworkElement.ActualHeightProperty);
                BindingOperations.ClearBinding(border, Border.CornerRadiusProperty);
            }
        }
    }

    public static void SetCircular(DependencyObject element, bool value)
        => element.SetValue(CircularProperty, ValueBoxes.BooleanBox(value));

    public static bool GetCircular(DependencyObject element)
        => (bool) element.GetValue(CircularProperty);

    /// <summary>输入框获得焦点时是否播放动画，默认 True；设为 False 时直接显示整圈主色边框。</summary>
    public static readonly DependencyProperty IsFocusAnimationEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsFocusAnimationEnabled",
            typeof(bool),
            typeof(BorderElement),
            new FrameworkPropertyMetadata(ValueBoxes.TrueBox, FrameworkPropertyMetadataOptions.Inherits));

    public static bool GetIsFocusAnimationEnabled(DependencyObject element) =>
        (bool)element.GetValue(IsFocusAnimationEnabledProperty);

    public static void SetIsFocusAnimationEnabled(DependencyObject element, bool value) =>
        element.SetValue(IsFocusAnimationEnabledProperty, ValueBoxes.BooleanBox(value));
}
