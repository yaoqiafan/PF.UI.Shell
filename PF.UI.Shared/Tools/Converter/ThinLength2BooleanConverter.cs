using System;
using System.Globalization;
using System.Windows.Data;

namespace PF.UI.Shared.Tools.Converter;

/// <summary>
///     长度大于 0 且小于参数时返回 True。用于控件太矮、放不下文字时把文字收起来。
/// </summary>
public class ThinLength2BooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is double length && length > 0
           && double.TryParse(parameter?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var limit)
           && length < limit;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
