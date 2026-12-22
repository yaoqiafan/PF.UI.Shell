using System.Collections;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

public class ListBoxAttach
{
    /// <summary>
    ///     新增项淡入（3.0，默认 False）：ListBox、ListView 等列表只对集合“新增”通知里的项淡入（0.2 秒）。
    ///     插入很频繁的列表不要开。跟随 AnimationAssist。
    /// </summary>
    public static readonly DependencyProperty FadeInNewItemsProperty = DependencyProperty.RegisterAttached(
        "FadeInNewItems", typeof(bool), typeof(ListBoxAttach),
        new PropertyMetadata(ValueBoxes.FalseBox, (d, e) => { if (d is ItemsControl list) NewItemFade.Attach(list, (bool) e.NewValue); }));

    public static void SetFadeInNewItems(DependencyObject element, bool value) => element.SetValue(FadeInNewItemsProperty, ValueBoxes.BooleanBox(value));

    public static bool GetFadeInNewItems(DependencyObject element) => (bool) element.GetValue(FadeInNewItemsProperty);

    public static readonly DependencyProperty SelectedItemsProperty = DependencyProperty.RegisterAttached(
        "SelectedItems", typeof(IList), typeof(ListBoxAttach),
        new FrameworkPropertyMetadata(default(IList), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnSelectedItemsChanged));

    public static void SetSelectedItems(DependencyObject element, IList value)
        => element.SetValue(SelectedItemsProperty, value);

    public static IList GetSelectedItems(DependencyObject element)
        => (IList) element.GetValue(SelectedItemsProperty);

    public static readonly DependencyProperty InternalActionProperty = DependencyProperty.RegisterAttached(
        "InternalAction", typeof(bool), typeof(ListBoxAttach), new PropertyMetadata(ValueBoxes.FalseBox));

    public static void SetInternalAction(DependencyObject element, bool value)
        => element.SetValue(InternalActionProperty, ValueBoxes.BooleanBox(value));

    public static bool GetInternalAction(DependencyObject element)
        => (bool) element.GetValue(InternalActionProperty);

    private static void OnSelectedItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ListBox listBox)
        {
            return;
        }

        if (GetInternalAction(listBox))
        {
            return;
        }

        listBox.SelectionChanged -= OnListBoxSelectionChanged;
        listBox.SelectedItems.Clear();

        if (e.NewValue is IList selectedItems)
        {
            foreach (object selectedItem in selectedItems)
            {
                listBox.SelectedItems.Add(selectedItem);
            }
        }

        listBox.SelectionChanged += OnListBoxSelectionChanged;
    }

    private static void OnListBoxSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox listBox)
        {
            SetInternalAction(listBox, true);
            SetSelectedItems(listBox, listBox.SelectedItems.Cast<object>().ToArray());
            SetInternalAction(listBox, false);
        }
    }
}
