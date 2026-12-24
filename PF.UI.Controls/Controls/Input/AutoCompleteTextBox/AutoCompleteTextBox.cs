using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools.Helper;

namespace PF.UI.Controls;

[TemplatePart(Name = SearchTextBox, Type = typeof(System.Windows.Controls.TextBox))]
public class AutoCompleteTextBox : ComboBox
{
    private const string SearchTextBox = "PART_SearchTextBox";

    private bool ignoreTextChanging;

    private System.Windows.Controls.TextBox _searchTextBox;

    private object _selectedItem;

    static AutoCompleteTextBox()
    {
        TextProperty.OverrideMetadata(typeof(AutoCompleteTextBox), new FrameworkPropertyMetadata(default(string), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
    }

    public override void OnApplyTemplate()
    {
        if (_searchTextBox != null)
        {
            _searchTextBox.GotFocus -= SearchTextBoxGotFocus;
            _searchTextBox.KeyDown -= SearchTextBoxKeyDown;
            _searchTextBox.TextChanged -= SearchTextBoxTextChanged;
        }

        base.OnApplyTemplate();

        _searchTextBox = GetTemplateChild(SearchTextBox) as System.Windows.Controls.TextBox;
        if (_searchTextBox != null)
        {
            _searchTextBox.GotFocus += SearchTextBoxGotFocus;
            _searchTextBox.PreviewKeyDown += SearchTextBoxKeyDown;
            _searchTextBox.TextChanged += SearchTextBoxTextChanged;
        }

        UpdateTextBoxBySelectedItem(_selectedItem);
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);

        if (e.AddedItems.Count > 0)
        {
            _selectedItem = e.AddedItems[0];
            UpdateTextBoxBySelectedItem(_selectedItem);
        }
    }

    protected override bool IsItemItsOwnContainerOverride(object item) => item is AutoCompleteTextBoxItem;

    protected override DependencyObject GetContainerForItemOverride() => new AutoCompleteTextBoxItem();

    private void SearchTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        _selectedItem = null;
        SelectedIndex = -1;

        if (ignoreTextChanging)
        {
            ignoreTextChanging = false;
            return;
        }

        Text = _searchTextBox.Text;
        if (string.IsNullOrEmpty(Text))
        {
            SetCurrentValue(IsDropDownOpenProperty, ValueBoxes.FalseBox);
            _searchTextBox.Focus();
        }
        else if (_searchTextBox.IsFocused)
        {
            SetCurrentValue(IsDropDownOpenProperty, ValueBoxes.TrueBox);
        }
    }

    private void SearchTextBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Up)
        {
            var index = SelectedIndex - 1;
            if (index < 0)
            {
                index = Items.Count - 1;
            }

            UpdateTextBoxBySelectedIndex(index);
        }
        else if (e.Key == Key.Down)
        {
            var index = SelectedIndex + 1;
            if (index >= Items.Count)
            {
                index = 0;
            }

            UpdateTextBoxBySelectedIndex(index);
        }
        else if (e.Key == Key.Enter)
        {
            SetCurrentValue(IsDropDownOpenProperty, ValueBoxes.FalseBox);
            e.Handled = true;
        }
    }

    private void UpdateTextBoxBySelectedIndex(int selectedIndex)
    {
        if (_searchTextBox == null)
        {
            return;
        }

        if (selectedIndex < 0 || selectedIndex >= Items.Count)
        {
            return;
        }

        ignoreTextChanging = true;

        // 下拉列表启用了虚拟化，屏幕外的项没有容器，文字直接取自数据项
        var content = Items[selectedIndex] is AutoCompleteTextBoxItem boxItem ? boxItem.Content : Items[selectedIndex];
        _searchTextBox.Text = BindingHelper.GetString(content, DisplayMemberPath);
        _searchTextBox.CaretIndex = _searchTextBox.Text.Length;

        SelectedIndex = selectedIndex;
        ScrollIntoView(selectedIndex);
    }

    private void ScrollIntoView(int index)
    {
        if (GetTemplateChild("ItemsPresenter") is ItemsPresenter presenter
            && VisualTreeHelper.GetChildrenCount(presenter) > 0
            && VisualTreeHelper.GetChild(presenter, 0) is VirtualizingPanel panel
            && index < Items.Count)
        {
            panel.BringIndexIntoViewPublic(index);
        }
    }

    private void UpdateTextBoxBySelectedItem(object selectedItem)
    {
        if (_searchTextBox == null)
        {
            return;
        }

        ignoreTextChanging = true;

        _searchTextBox.Text = BindingHelper.GetString(selectedItem, DisplayMemberPath);
        _searchTextBox.CaretIndex = _searchTextBox.Text.Length;

        ignoreTextChanging = true;

        Text = _searchTextBox.Text;

        ignoreTextChanging = false;
    }

    private void SearchTextBoxGotFocus(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Text))
        {
            SetCurrentValue(IsDropDownOpenProperty, ValueBoxes.TrueBox);
        }
    }
}
