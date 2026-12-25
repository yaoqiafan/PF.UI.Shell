using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace PF.UI.Controls;

internal static class MouseCaptureHelper
{
    /// <summary>
    ///     捕获还在这个控件（含它的下拉弹层）里才释放：用代码关下拉时，别的控件可能正在拖动，不能把它的捕获也放掉。
    /// </summary>
    public static void Release(DependencyObject owner)
    {
        for (var current = Mouse.Captured as DependencyObject; current != null; current = GetParent(current))
        {
            if (ReferenceEquals(current, owner))
            {
                Mouse.Capture(null);
                return;
            }
        }
    }

    private static DependencyObject GetParent(DependencyObject element) =>
        (element is Visual or Visual3D ? VisualTreeHelper.GetParent(element) : null)
        ?? LogicalTreeHelper.GetParent(element)
        ?? (element as FrameworkElement)?.TemplatedParent;
}