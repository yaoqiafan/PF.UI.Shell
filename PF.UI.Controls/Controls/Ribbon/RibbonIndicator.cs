using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PF.UI.Controls;

/// <summary>
///     Ribbon 选项卡的液态玻璃选中块，切换时像水滴一样流到新的选项卡。
///     标准质感下整个隐藏，由各选项卡自己画下划线，外观与没有它时一样。
/// </summary>
public class RibbonIndicator : SlidingIndicator
{
    protected override bool IsLiquidOnly => true;

    protected override bool SupportsLiquid(FrameworkElement host) => host is Ribbon;

    protected override void Attach(FrameworkElement host)
    {
        if (host is Ribbon ribbon) ribbon.SelectionChanged += OnSelectionChanged;
    }

    protected override void Detach(FrameworkElement host)
    {
        if (host is Ribbon ribbon) ribbon.SelectionChanged -= OnSelectionChanged;
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // SelectionChanged 会从 Ribbon 里的 ComboBox、ListBox 冒泡上来，只处理 Ribbon 自己的
        if (ReferenceEquals(e.OriginalSource, Host))
        {
            RequestUpdate();
        }
    }

    /// <summary>折叠起来时没有选中的选项卡，水滴随之消失。</summary>
    protected override FrameworkElement? FindSelected(FrameworkElement host) =>
        host is Ribbon { SelectedIndex: >= 0 and var index } ribbon
            ? ribbon.RibbonTabHeaderItemsControl?.ItemContainerGenerator.ContainerFromIndex(index) as RibbonTabHeader
            : null;

    protected override Rect GetShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        radius = new CornerRadius(8);
        b.Inflate(-2, -2);
        return b;
    }

    private protected override LiquidLook GetLiquidLook(double motion) => GetCapsuleLook();

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius)
    {
    }
}
