using System;
using System.Globalization;
using System.Windows.Data;
using PF.UI.Shared.Drawing;
using PF.UI.Shared.Tools.Extension;

namespace PF.UI.Shared.Tools.Converter;

/// <summary>按最大值换算成百分比。绑定依次为当前值、最大值，可再加一个最小值（不加按 0 算）。</summary>
public class Number2PercentageConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values == null || values.Length is < 2 or > 3) return .0;

        var obj1 = values[0];
        var obj2 = values[1];

        if (obj1 == null || obj2 == null) return .0;

        var str1 = values[0].ToString();
        var str2 = values[1].ToString();

        var v1 = str1.Value<double>();
        var v2 = str2.Value<double>();

        var min = values.Length == 3 && values[2] != null ? values[2].ToString().Value<double>() : 0;
        var range = v2 - min;

        if (MathHelper.IsVerySmall(range)) return 100.0;

        return (v1 - min) / range * 100;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
