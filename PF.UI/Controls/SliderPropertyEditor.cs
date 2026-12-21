using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using PF.UI.Controls;

namespace PF.UI.Views.Controls
{
    /// <summary>
    ///     自定义 PropertyGrid 编辑器示例：数值属性用滑块编辑。
    ///     在属性上加 [Editor(typeof(SliderPropertyEditor), typeof(PropertyEditorBase))] 即可替换默认编辑器。
    /// </summary>
    public class SliderPropertyEditor : PropertyEditorBase
    {
        public override FrameworkElement CreateElement(PropertyItem propertyItem) => new Slider
        {
            Minimum = 0,
            Maximum = 100,
            IsSnapToTickEnabled = true,
            TickFrequency = 1,
            IsEnabled = !propertyItem.IsReadOnly
        };

        public override DependencyProperty GetDependencyProperty() => RangeBase.ValueProperty;
    }
}
