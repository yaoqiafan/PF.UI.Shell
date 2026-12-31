using System.Windows;
using System.Windows.Media;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

/// <summary>
///     侧边菜单的共享选中色条（3.0）：放在 SideMenu 模板的滚动内容里（随内容滚动），
///     在选中的菜单项（Role = Item）左侧画一条 <see cref="BarWidth" />×16 px 的圆头主色短条，切换时 0.25 秒滑过去，跨分组也是；
///     分组展开、折叠引起的位置变化直接对齐。活动时菜单项自己不画色条。
///     <c>pf:SlidingIndicator.IsAnimated="False"</c>（设在 SideMenu 上）时回到每项自己画。
///     <para>
///         3.1：设了 <see cref="BlockFill" /> 时连同选中项的立体底块（渐变、描边、顶缘高光、底部投影）一起画、一起滑动。
///         这时要放在菜单项面板的下面一层，菜单项和分组的背景要透明。投影用半透明圆角块叠出来，不用 Effect。
///     </para>
/// </summary>
public class SideMenuIndicator : SlidingIndicator
{
    public static readonly DependencyProperty BarWidthProperty = DependencyProperty.Register(
        nameof(BarWidth), typeof(double), typeof(SideMenuIndicator),
        new FrameworkPropertyMetadata(3.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>色条高度，竖向居中；菜单项更矮时跟着缩短。</summary>
    private const double BarHeight = 16;

    /// <summary>色条到菜单左边的距离，等于菜单项圆角块的左外边距。</summary>
    private const double Inset = 6;

    /// <summary>
    ///     扁平外观（3.2），设在 SideMenu 上、可继承：底块铺满整行、直角，只画 <see cref="BlockFill" />；
    ///     色条贴左边、与菜单项等高。模板里要放两个：底块在菜单项下面，色条（不设 BlockFill）在菜单项上面，才不会被各项自己的灰色竖条盖住。
    /// </summary>
    public static readonly DependencyProperty IsFlatProperty = DependencyProperty.RegisterAttached(
        "IsFlat", typeof(bool), typeof(SideMenuIndicator),
        new FrameworkPropertyMetadata(ValueBoxes.FalseBox,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public static void SetIsFlat(DependencyObject element, bool value) => element.SetValue(IsFlatProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsFlat(DependencyObject element) => (bool) element.GetValue(IsFlatProperty);

    private static DependencyProperty RegisterBrush(string name) => DependencyProperty.Register(
        name, typeof(Brush), typeof(SideMenuIndicator),
        new FrameworkPropertyMetadata(default(Brush), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty BlockFillProperty = RegisterBrush(nameof(BlockFill));

    /// <summary>选中底块的填充；null（默认）时只画色条。</summary>
    public Brush? BlockFill
    {
        get => (Brush?) GetValue(BlockFillProperty);
        set => SetValue(BlockFillProperty, value);
    }

    public static readonly DependencyProperty BlockStrokeProperty = RegisterBrush(nameof(BlockStroke));

    /// <summary>选中底块的描边。</summary>
    public Brush? BlockStroke
    {
        get => (Brush?) GetValue(BlockStrokeProperty);
        set => SetValue(BlockStrokeProperty, value);
    }

    public static readonly DependencyProperty BlockHighlightProperty = RegisterBrush(nameof(BlockHighlight));

    /// <summary>选中底块的顶缘高光。</summary>
    public Brush? BlockHighlight
    {
        get => (Brush?) GetValue(BlockHighlightProperty);
        set => SetValue(BlockHighlightProperty, value);
    }

    public static readonly DependencyProperty BlockShadowProperty = RegisterBrush(nameof(BlockShadow));

    /// <summary>选中底块的投影颜色（半透明）。</summary>
    public Brush? BlockShadow
    {
        get => (Brush?) GetValue(BlockShadowProperty);
        set => SetValue(BlockShadowProperty, value);
    }

    /// <summary>底块圆角，与菜单项模板一致。</summary>
    private const double BlockRadius = 6;

    /// <summary>色条宽度，默认 3，两头是圆的（与菜单项模板里的色条一致）。</summary>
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
        Rect shape;
        if (GetIsFlat(this))
        {
            radius = new CornerRadius(0);
            shape = BlockFill == null ? new Rect(b.Left, b.Top, System.Math.Min(BarWidth, b.Width), b.Height) : b;
        }
        else if (BlockFill == null)
        {
            radius = new CornerRadius(BarWidth / 2);
            var height = System.Math.Min(BarHeight, b.Height);
            shape = new Rect(b.Left + Inset, b.Top + (b.Height - height) / 2, BarWidth, height);
        }
        else
        {
            radius = new CornerRadius(BlockRadius);
            shape = new Rect(b.Left + Inset, b.Top + 2, System.Math.Max(0, b.Width - Inset * 2), System.Math.Max(0, b.Height - 4));
        }

        // 分组展开、收起过程中只画露出来的部分，不盖到下面的分组上
        if ((item as SideMenuItem)?.FindParentItem()?.GetPanelBounds(this) is { } panel)
        {
            shape.Intersect(panel);
            if (shape.IsEmpty)
            {
                shape = new Rect(b.Left + Inset, b.Top, 0, 0);
            }
        }

        return shape;
    }

    /// <summary>单独的色条：没有颜色（微浮雕），或者底块正在画水滴时，都没有东西可画。</summary>
    protected override bool IsIdle => BlockFill == null && (Fill == null || Host != null && GetIsLiquid(Host));

    /// <summary>底块变成水滴；单独的色条不变，见 <see cref="Draw" />。</summary>
    protected override bool SupportsLiquid(FrameworkElement host) => BlockFill != null;

    /// <summary>两种界面风格都用内缩的圆角块：水滴不能是直角、铺满整行。</summary>
    protected override Rect GetLiquidShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        radius = new CornerRadius(12);
        var shape = new Rect(b.Left + Inset, b.Top + 2, System.Math.Max(0, b.Width - Inset * 2), System.Math.Max(0, b.Height - 4));
        if ((item as SideMenuItem)?.FindParentItem()?.GetPanelBounds(this) is { } panel)
        {
            shape.Intersect(panel);
            if (shape.IsEmpty)
            {
                shape = new Rect(b.Left + Inset, b.Top, 0, 0);
            }
        }

        return shape;
    }

    private protected override LiquidLook GetLiquidLook(double motion)
    {
        var look = base.GetLiquidLook(motion);
        look.Fill = BlockFill;
        // 经过分组标题时背后不透明，底色看不见，加一点着色让水滴一路都是同一种颜色；停下时没有，不影响文字对比度
        if (Fill is SolidColorBrush accent)
        {
            var color = accent.Color;
            color.A = (byte) (60 * motion);
            look.Tint = color;
        }

        return look;
    }

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius)
    {
        if (Host != null && GetIsLiquid(Host))
        {
            // 底块正在画水滴，色条不再叠在上面
            return;
        }

        if (GetIsFlat(this))
        {
            drawingContext.DrawRectangle(BlockFill ?? Fill, null, shape);
            return;
        }

        if (BlockFill == null)
        {
            drawingContext.DrawRoundedRectangle(Fill, null, shape, radius.TopLeft, radius.TopLeft);
            return;
        }

        var r = System.Math.Min(radius.TopLeft, shape.Height / 2);
        if (BlockShadow != null)
        {
            // 两层错开的半透明圆角块：贴近的一层更实，外面一层更虚
            var far = shape;
            far.Inflate(1, 0);
            far.Offset(0, 3);
            drawingContext.DrawRoundedRectangle(BlockShadow, null, far, r + 1, r + 1);
            var near = shape;
            near.Offset(0, 1.5);
            drawingContext.DrawRoundedRectangle(BlockShadow, null, near, r, r);
        }

        drawingContext.DrawRoundedRectangle(BlockFill, null, shape, r, r);
        if (shape.Width <= 2 * r + 2 || shape.Height <= 4)
        {
            return;
        }

        if (BlockStroke != null)
        {
            var edge = shape;
            edge.Inflate(-0.5, -0.5);
            drawingContext.DrawRoundedRectangle(null, new Pen(BlockStroke, 1), edge, r - 0.5, r - 0.5);
        }

        if (BlockHighlight != null)
        {
            drawingContext.DrawRectangle(BlockHighlight, null, new Rect(shape.Left + r, shape.Top + 1, shape.Width - 2 * r, 1));
        }

        var bar = System.Math.Min(BarHeight, shape.Height);
        drawingContext.DrawRoundedRectangle(Fill, null,
            new Rect(shape.Left + 4, shape.Top + (shape.Height - bar) / 2, BarWidth, bar), BarWidth / 2, BarWidth / 2);
    }
}