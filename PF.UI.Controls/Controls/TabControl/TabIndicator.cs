using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PF.UI.Controls;

/// <summary>
///     TabControl 的共享选中线（3.0）：默认 TabControl 与 TabControlInLine 模板里盖住整个模板，
///     画一条 <see cref="Thickness" /> px 主色线，切换标签时 0.25 秒滑到新标签并改变长度（标签在上下左右都支持）。
///     <para>
///         活动时在 TabControl 上设 IsActive，TabItem 样式据此不再画自己的下划线；
///         <c>pf:TabIndicator.IsAnimated="False"</c>（设在 TabControl 上，可继承）时隐藏，回到每个标签自己画。
///         过渡、对齐、开关逻辑见 <see cref="SlidingIndicator" />。
///     </para>
/// </summary>
public class TabIndicator : SlidingIndicator
{
    /// <summary>同 <see cref="SlidingIndicator.IsAnimatedProperty" />（XAML 写 pf:TabIndicator.IsAnimated）。</summary>
    public new static readonly DependencyProperty IsAnimatedProperty = SlidingIndicator.IsAnimatedProperty;

    public new static void SetIsAnimated(DependencyObject element, bool value) => SlidingIndicator.SetIsAnimated(element, value);

    public new static bool GetIsAnimated(DependencyObject element) => SlidingIndicator.GetIsAnimated(element);

    /// <summary>同 <see cref="SlidingIndicator.IsActiveProperty" />（TabItem 样式绑定 pf:TabIndicator.IsActive）。</summary>
    public new static readonly DependencyProperty IsActiveProperty = SlidingIndicator.IsActiveProperty;

    public new static void SetIsActive(DependencyObject element, bool value) => SlidingIndicator.SetIsActive(element, value);

    public new static bool GetIsActive(DependencyObject element) => SlidingIndicator.GetIsActive(element);

    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
        nameof(Thickness), typeof(double), typeof(TabIndicator),
        new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>选中线粗细（px），默认 2。</summary>
    public double Thickness
    {
        get => (double) GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    protected override void Attach(FrameworkElement host)
    {
        if (host is System.Windows.Controls.TabControl tab) tab.SelectionChanged += OnSelectionChanged;
    }

    protected override void Detach(FrameworkElement host)
    {
        if (host is System.Windows.Controls.TabControl tab) tab.SelectionChanged -= OnSelectionChanged;
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // SelectionChanged 会从页面里的 ComboBox、ListBox 冒泡上来，只处理 TabControl 自己的
        if (ReferenceEquals(e.OriginalSource, Host))
        {
            RequestUpdate();
        }
    }

    protected override FrameworkElement? FindSelected(FrameworkElement host) =>
        host is System.Windows.Controls.TabControl { SelectedItem: { } selected } tab
            ? tab.ItemContainerGenerator.ContainerFromItem(selected) as System.Windows.Controls.TabItem
            : null;

    protected override Rect GetShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        radius = default;
        var t = Thickness;
        return (Host as System.Windows.Controls.TabControl)?.TabStripPlacement switch
        {
            Dock.Left => new Rect(b.Right - t, b.Top, t, b.Height),
            Dock.Right => new Rect(b.Left, b.Top, t, b.Height),
            Dock.Bottom => new Rect(b.Left, b.Top, b.Width, t),
            _ => new Rect(b.Left, b.Bottom - t, b.Width, t)
        };
    }

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius) =>
        drawingContext.DrawRectangle(Fill, null, shape);
}
