using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PF.UI.Controls;

/// <summary>
///     开关（ToggleButtonSwitch）的液态玻璃圆钮：切换时拉长、流到另一头，途中透出下面的轨道。
///     标准质感下整个隐藏，圆钮由模板自己画。
/// </summary>
public class SwitchIndicator : SlidingIndicator
{
    protected override bool IsLiquidOnly => true;

    protected override bool SupportsLiquid(FrameworkElement host) => true;

    /// <summary>圆钮的位置只取决于轨道大小和 IsChecked。</summary>
    protected override bool TracksLayout => false;

    protected override void Attach(FrameworkElement host)
    {
        host.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnToggled));
        host.AddHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(OnToggled));
        host.AddHandler(ToggleButton.IndeterminateEvent, new RoutedEventHandler(OnToggled));
    }

    protected override void Detach(FrameworkElement host)
    {
        host.RemoveHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnToggled));
        host.RemoveHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(OnToggled));
        host.RemoveHandler(ToggleButton.IndeterminateEvent, new RoutedEventHandler(OnToggled));
    }

    private void OnToggled(object sender, RoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, Host))
        {
            RequestUpdate();
        }
    }

    /// <summary>指示条铺满轨道，以自己的范围为准算圆钮位置。</summary>
    protected override FrameworkElement? FindSelected(FrameworkElement host) => this;

    protected override Rect GetShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        var gap = b.Height * 0.15;
        var height = b.Height - gap * 2;
        var width = height * 1.4;
        radius = new CornerRadius(height / 2);
        var x = Host is ToggleButton { IsChecked: true } ? b.Right - gap - width : b.Left + gap;
        return new Rect(x, b.Top + gap, width, height);
    }

    private protected override LiquidLook GetLiquidLook(double motion) => new()
    {
        Fill = Brushes.White,
        Tint = Color.FromArgb((byte) (255 - 185 * motion), 255, 255, 255),
        Refraction = 6,
        Bezel = 5,
        Highlight = 0.8,
        Edge = 0.12,
        Shadow = 0.8,
        ShadowSize = 5,
        IsSolid = true
    };

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius)
    {
    }
}
