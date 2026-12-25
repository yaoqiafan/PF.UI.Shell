using System.Windows;
using PF.UI.Shared.Data;

namespace PF.UI.Shared.Tools;

/// <summary>非标准密度的尺寸，叠在资源的最后面。键和标准值见 Themes/Basic/09_Sizes.xaml「界面密度」。</summary>
internal sealed class DensityMetrics : ResourceDictionary
{
    public DensityMetrics(UIDensity density)
    {
        Density = density;
        var touch = density == UIDensity.Touch;

        this["DefaultControlHeight"] = touch ? 44d : 28d;
        // 按钮、菜单项的高度由文字加内边距撑出来
        this["ControlPadding"] = touch ? new Thickness(12, 12, 12, 12) : new Thickness(10, 4, 10, 4);
        this["TableRowHeight"] = touch ? 52d : 34d;
        this["TableHeaderHeight"] = touch ? 48d : 32d;
        if (!touch)
        {
            return;     // 紧凑只收高度，勾选框和图标不再缩小
        }

        this["IndicatorSize"] = 24d;
        this["RadioIndicatorSize"] = 26d;
        this["IndicatorMarkSize"] = 18d;
        this["IndicatorMarkThickness"] = 3d;
        this["IndicatorDotSize"] = 12d;
        this["SwitchHeight"] = 28d;
        this["InputIconSize"] = 20d;
        this["SpinnerIconHeight"] = 9d;
    }

    public UIDensity Density { get; }
}