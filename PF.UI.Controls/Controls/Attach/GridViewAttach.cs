using System.Windows;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

public class GridViewAttach
{
    /// <summary>加在 ListView 上：GridView 列头的最小高度。</summary>
    public static readonly DependencyProperty ColumnHeaderHeightProperty = DependencyProperty.RegisterAttached(
        "ColumnHeaderHeight", typeof(double), typeof(GridViewAttach), new PropertyMetadata(ValueBoxes.Double0Box));

    public static void SetColumnHeaderHeight(DependencyObject element, double value)
        => element.SetValue(ColumnHeaderHeightProperty, value);

    public static double GetColumnHeaderHeight(DependencyObject element)
        => (double) element.GetValue(ColumnHeaderHeightProperty);
}
