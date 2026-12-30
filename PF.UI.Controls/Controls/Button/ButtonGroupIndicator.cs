using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PF.UI.Controls;

/// <summary>
///     按钮组（RadioButton 单选）的共享选中描边（3.0）：画在按钮上方，只画 1 px 描边（颜色 = 按钮组的 HighlightBorderBrush），
///     切换时 0.25 秒滑到新按钮，大小和圆角（首、中、尾项圆角不同）一起过渡；选中项文字颜色照旧立即变化。
///     <para>
///         只画描边不画填充：按钮自己的底色不透明，滑动的填充块放在下面会被挡住、放在上面会盖住文字。
///         所以填充型的 ButtonGroupSolid 不用它（样式里已关闭），选中照旧整块切换。
///         <c>pf:SlidingIndicator.IsAnimated="False"</c>（设在 ButtonGroup 上）时回到每个按钮自己画描边。
///     </para>
/// </summary>
public class ButtonGroupIndicator : SlidingIndicator
{
    protected override void Attach(FrameworkElement host) =>
        host.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnChecked));

    protected override void Detach(FrameworkElement host) =>
        host.RemoveHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnChecked));

    private void OnChecked(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is RadioButton radio && Host is ItemsControl group && group.Items.Contains(radio))
        {
            RequestUpdate();
        }
    }

    protected override FrameworkElement? FindSelected(FrameworkElement host) =>
        host is ItemsControl group
            ? group.Items.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true && r.IsVisible)
            : null;

    protected override Rect GetShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        radius = BorderElement.GetCornerRadius(item);
        // 描边画在边框线的中心（向内半个像素），与按钮自己的 1 px 边框重合
        b.Inflate(-0.5, -0.5);
        return b;
    }

    protected override bool SupportsLiquid(FrameworkElement host) =>
        host is ItemsControl group && group.Items.OfType<RadioButton>().Any();

    protected override Rect GetLiquidShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        radius = new CornerRadius(8);
        b.Inflate(-2, -2);
        return b;
    }

    private protected override LiquidLook GetLiquidLook(double motion) => GetCapsuleLook();

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius)
    {
        var pen = new Pen(Fill, 1);
        pen.Freeze();
        drawingContext.DrawGeometry(null, pen, RoundedRect(shape, radius));
    }
}
