using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

public class Card : ContentControl
{
    private static readonly DependencyPropertyKey IsTextHeaderPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsTextHeader), typeof(bool), typeof(Card), new PropertyMetadata(ValueBoxes.FalseBox));

    public static readonly DependencyProperty IsTextHeaderProperty = IsTextHeaderPropertyKey.DependencyProperty;

    /// <summary>Header 是纯文字且没有模板（3.2）：样式据此补内边距和字重；自带布局的 Header 不受影响。</summary>
    public bool IsTextHeader => (bool) GetValue(IsTextHeaderProperty);

    private static readonly DependencyPropertyKey IsTextFooterPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsTextFooter), typeof(bool), typeof(Card), new PropertyMetadata(ValueBoxes.FalseBox));

    public static readonly DependencyProperty IsTextFooterProperty = IsTextFooterPropertyKey.DependencyProperty;

    /// <summary>Footer 是纯文字且没有模板（3.2），同 <see cref="IsTextHeader" />。</summary>
    public bool IsTextFooter => (bool) GetValue(IsTextFooterProperty);

    private static void OnTextPartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var card = (Card) d;
        card.SetValue(IsTextHeaderPropertyKey, ValueBoxes.BooleanBox(
            card.Header is string && card.HeaderTemplate == null && card.HeaderTemplateSelector == null));
        card.SetValue(IsTextFooterPropertyKey, ValueBoxes.BooleanBox(
            card.Footer is string && card.FooterTemplate == null && card.FooterTemplateSelector == null));
    }

    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header), typeof(object), typeof(Card), new PropertyMetadata(default(object), OnTextPartChanged));

    public object Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(
        nameof(HeaderTemplate), typeof(DataTemplate), typeof(Card), new PropertyMetadata(default(DataTemplate), OnTextPartChanged));

    [Bindable(true), Category("Content")]
    public DataTemplate HeaderTemplate
    {
        get => (DataTemplate) GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public static readonly DependencyProperty HeaderTemplateSelectorProperty = DependencyProperty.Register(
        nameof(HeaderTemplateSelector), typeof(DataTemplateSelector), typeof(Card), new PropertyMetadata(default(DataTemplateSelector), OnTextPartChanged));

    [Bindable(true), Category("Content")]
    public DataTemplateSelector HeaderTemplateSelector
    {
        get => (DataTemplateSelector) GetValue(HeaderTemplateSelectorProperty);
        set => SetValue(HeaderTemplateSelectorProperty, value);
    }

    public static readonly DependencyProperty HeaderStringFormatProperty = DependencyProperty.Register(
        nameof(HeaderStringFormat), typeof(string), typeof(Card), new PropertyMetadata(default(string)));

    [Bindable(true), Category("Content")]
    public string HeaderStringFormat
    {
        get => (string) GetValue(HeaderStringFormatProperty);
        set => SetValue(HeaderStringFormatProperty, value);
    }

    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(
        nameof(Footer), typeof(object), typeof(Card), new PropertyMetadata(default(object), OnTextPartChanged));

    public object Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    public static readonly DependencyProperty FooterTemplateProperty = DependencyProperty.Register(
        nameof(FooterTemplate), typeof(DataTemplate), typeof(Card), new PropertyMetadata(default(DataTemplate), OnTextPartChanged));

    [Bindable(true), Category("Content")]
    public DataTemplate FooterTemplate
    {
        get => (DataTemplate) GetValue(FooterTemplateProperty);
        set => SetValue(FooterTemplateProperty, value);
    }

    public static readonly DependencyProperty FooterTemplateSelectorProperty = DependencyProperty.Register(
        nameof(FooterTemplateSelector), typeof(DataTemplateSelector), typeof(Card), new PropertyMetadata(default(DataTemplateSelector), OnTextPartChanged));

    [Bindable(true), Category("Content")]
    public DataTemplateSelector FooterTemplateSelector
    {
        get => (DataTemplateSelector) GetValue(FooterTemplateSelectorProperty);
        set => SetValue(FooterTemplateSelectorProperty, value);
    }

    public static readonly DependencyProperty FooterStringFormatProperty = DependencyProperty.Register(
        nameof(FooterStringFormat), typeof(string), typeof(Card), new PropertyMetadata(default(string)));

    [Bindable(true), Category("Content")]
    public string FooterStringFormat
    {
        get => (string) GetValue(FooterStringFormatProperty);
        set => SetValue(FooterStringFormatProperty, value);
    }
}
