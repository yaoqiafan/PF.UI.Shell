using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

/// <summary>
///     单选列表（ListBox 做的一排胶囊，例如时间选择的快捷时段）的液态玻璃选中块。
///     标准质感下整个隐藏，由各项自己画选中，外观与没有它时一样。
/// </summary>
public class SelectorIndicator : SlidingIndicator
{
    private Selector? _selector;

    public static readonly DependencyProperty SelectorProperty = DependencyProperty.Register(
        nameof(Selector), typeof(Selector), typeof(SelectorIndicator));

    /// <summary>要跟踪的列表。指示条直接放在列表自己的模板里时不用设。</summary>
    public Selector? Selector
    {
        get => (Selector?) GetValue(SelectorProperty);
        set => SetValue(SelectorProperty, value);
    }

    public static readonly DependencyProperty UnselectedElementProperty = DependencyProperty.Register(
        nameof(UnselectedElement), typeof(FrameworkElement), typeof(SelectorIndicator));

    /// <summary>列表没有选中项时，选中块停在哪个元素上（快捷时段最后的“自定义”）。不设就不显示。</summary>
    public FrameworkElement? UnselectedElement
    {
        get => (FrameworkElement?) GetValue(UnselectedElementProperty);
        set => SetValue(UnselectedElementProperty, value);
    }

    public static readonly DependencyProperty IsUnselectedProperty = DependencyProperty.Register(
        nameof(IsUnselected), typeof(bool), typeof(SelectorIndicator),
        new PropertyMetadata(ValueBoxes.FalseBox, (d, _) => ((SelectorIndicator) d).RequestUpdate()));

    /// <summary>列表有选中项时也停在 <see cref="UnselectedElement" /> 上（正在选“自定义”，还没确定）。</summary>
    public bool IsUnselected
    {
        get => (bool) GetValue(IsUnselectedProperty);
        set => SetValue(IsUnselectedProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty InsetProperty = DependencyProperty.Register(
        nameof(Inset), typeof(double), typeof(SelectorIndicator), new PropertyMetadata(0d));

    /// <summary>选中块比一项四边各小多少。</summary>
    public double Inset
    {
        get => (double) GetValue(InsetProperty);
        set => SetValue(InsetProperty, value);
    }

    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius), typeof(double), typeof(SelectorIndicator), new PropertyMetadata(8d));

    /// <summary>选中块的圆角。</summary>
    public double CornerRadius
    {
        get => (double) GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public static readonly DependencyProperty LiquidTintProperty = DependencyProperty.Register(
        nameof(LiquidTint), typeof(Brush), typeof(SelectorIndicator),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>淡淡地盖在各项上面的着色，只认纯色画刷。各项自己有不透明底色、垫在下面的底色看不见时用它。</summary>
    public Brush? LiquidTint
    {
        get => (Brush?) GetValue(LiquidTintProperty);
        set => SetValue(LiquidTintProperty, value);
    }

    protected override bool IsLiquidOnly => true;

    protected override bool SupportsLiquid(FrameworkElement host) => true;

    protected override void Attach(FrameworkElement host)
    {
        _selector = Selector ?? host as Selector;
        if (_selector != null)
        {
            _selector.SelectionChanged += OnSelectionChanged;
        }
    }

    protected override void Detach(FrameworkElement host)
    {
        if (_selector != null)
        {
            _selector.SelectionChanged -= OnSelectionChanged;
            _selector = null;
        }
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => RequestUpdate();

    protected override FrameworkElement? FindSelected(FrameworkElement host) => _selector switch
    {
        null => null,
        _ when IsUnselected => UnselectedElement,
        { SelectedIndex: < 0 } => UnselectedElement,
        var selector => selector.ItemContainerGenerator.ContainerFromIndex(selector.SelectedIndex) as FrameworkElement
    };

    protected override Rect GetShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        radius = new CornerRadius(CornerRadius);
        b.Inflate(-Inset, -Inset);
        return b;
    }

    private protected override LiquidLook GetLiquidLook(double motion)
    {
        var look = GetCapsuleLook();
        if (LiquidTint is SolidColorBrush { Color: var color })
        {
            look.Tint = Color.FromArgb(0x38, color.R, color.G, color.B);
        }

        return look;
    }

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius)
    {
    }
}
