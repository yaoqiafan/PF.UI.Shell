using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace PF.UI.Shared.Tools.Converter;

/// <summary>
///     不透明的纯色画刷返回 Visible，其余（渐变、透明、半透明、空）返回 Collapsed。
///     按钮模板用它判断是否叠加明暗层：默认按钮的底色本身就是渐变，透明底的按钮不该有立体效果。
/// </summary>
public class SolidBrush2VisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is SolidColorBrush { Color.A: 255 } ? Visibility.Visible : Visibility.Collapsed;

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}