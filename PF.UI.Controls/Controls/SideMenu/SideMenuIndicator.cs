using System.Windows;
using System.Windows.Media;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

/// <summary>
///     侧边菜单的共享选中色条（3.0）：放在 SideMenu 模板的滚动内容里（随内容滚动），
///     在选中的菜单项（Role = Item）左侧画一条 <see cref="BarWidth" /> px 主色条，切换时 0.25 秒滑过去，跨分组也是；
///     分组展开、折叠引起的位置变化直接对齐。活动时菜单项选中只保留灰色轨道，主色由它画。
///     <c>pf:SlidingIndicator.IsAnimated="False"</c>（设在 SideMenu 上）时回到每项自己画。
/// </summary>
public class SideMenuIndicator : SlidingIndicator
{
    public static readonly DependencyProperty BarWidthProperty = DependencyProperty.Register(
        nameof(BarWidth), typeof(double), typeof(SideMenuIndicator),
        new FrameworkPropertyMetadata(4.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>色条宽度，默认 4（与菜单项模板里的色条一致）。</summary>
    public double BarWidth
    {
        get => (double) GetValue(BarWidthProperty);
        set => SetValue(BarWidthProperty, value);
    }

    private static readonly System.ComponentModel.DependencyPropertyDescriptor SelectedItemDescriptor =
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(SideMenu.SelectedItemProperty, typeof(SideMenu));

    protected override void Attach(FrameworkElement host)
    {
        host.AddHandler(SideMenu.SelectionChangedEvent, new System.EventHandler<PF.UI.Shared.Data.FunctionEventArgs<object>>(OnSelectionChanged));
        // ViewModel 设置 SelectedItem 时 SideMenu 直接改 IsSelected，不发 SelectionChanged，这里也要跟上
        SelectedItemDescriptor.AddValueChanged(host, OnSelectedItemChanged);
    }

    protected override void Detach(FrameworkElement host)
    {
        host.RemoveHandler(SideMenu.SelectionChangedEvent, new System.EventHandler<PF.UI.Shared.Data.FunctionEventArgs<object>>(OnSelectionChanged));
        SelectedItemDescriptor.RemoveValueChanged(host, OnSelectedItemChanged);
    }

    private void OnSelectionChanged(object? sender, PF.UI.Shared.Data.FunctionEventArgs<object> e) => RequestUpdate();

    private void OnSelectedItemChanged(object? sender, System.EventArgs e) => RequestUpdate();

    protected override FrameworkElement? FindSelected(FrameworkElement host) => FindSelectedItem(host);

    /// <summary>深度优先找选中的叶子项（嵌套的 SideMenu 不进去）。</summary>
    private static SideMenuItem? FindSelectedItem(DependencyObject parent)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is SideMenu)
            {
                continue;
            }

            if (child is SideMenuItem { Role: SideMenuItemRole.Item, IsSelected: true, IsVisible: true } item)
            {
                return item;
            }

            if (child is UIElement { IsVisible: false })
            {
                continue;
            }

            var found = FindSelectedItem(child);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    protected override Rect GetShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        radius = default;
        return new Rect(b.Left, b.Top, BarWidth, b.Height);
    }

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius) =>
        drawingContext.DrawRectangle(Fill, null, shape);
}
