using System.Windows;
using System.Windows.Media;

namespace PF.UI.Controls;

/// <summary>
///     胶囊选项卡（TabControlCapsule、TabControlCapsuleSolid）的液态玻璃选中块。
///     标准质感下整个隐藏，由各标签自己画选中，外观与没有它时一样。
/// </summary>
public class TabCapsuleIndicator : TabIndicator
{
    protected override bool IsLiquidOnly => true;

    protected override bool SupportsLiquid(FrameworkElement host) => true;

    protected override Rect GetLiquidShape(FrameworkElement item, Rect b, out CornerRadius radius)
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
