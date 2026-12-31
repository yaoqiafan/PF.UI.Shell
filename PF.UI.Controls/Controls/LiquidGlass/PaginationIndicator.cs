using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     分页的液态玻璃当前页。翻页时中间的页码按钮会全部重建，所以听的是 PageUpdated，不是按钮的 Checked。
///     标准质感下整个隐藏，由页码按钮自己画选中，外观与没有它时一样。
/// </summary>
public class PaginationIndicator : SlidingIndicator
{
    protected override bool IsLiquidOnly => true;

    protected override bool SupportsLiquid(FrameworkElement host) => host is Pagination;

    protected override void Attach(FrameworkElement host)
    {
        if (host is Pagination pagination)
        {
            pagination.PageUpdated += OnPageUpdated;
        }
    }

    protected override void Detach(FrameworkElement host)
    {
        if (host is Pagination pagination)
        {
            pagination.PageUpdated -= OnPageUpdated;
        }
    }

    private void OnPageUpdated(object? sender, FunctionEventArgs<int> e) => RequestUpdate();

    protected override FrameworkElement? FindSelected(FrameworkElement host) => Backdrop == null ? null : Find(Backdrop);

    private static RadioButton? Find(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is RadioButton radio)
            {
                if (radio is { IsChecked: true, IsVisible: true })
                {
                    return radio;
                }
            }
            else if (Find(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    protected override Rect GetShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        // 底槽两头是半圆，首页、尾页要跟它同心
        b.Inflate(-2, -2);
        radius = new CornerRadius(b.Height / 2);
        return b;
    }

    private protected override LiquidLook GetLiquidLook(double motion) => GetCapsuleLook();

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius)
    {
    }
}
