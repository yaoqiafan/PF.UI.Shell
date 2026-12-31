using PF.UI.Shared.Data;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;


namespace PF.UI.Controls;

[TemplatePart(Name = ElementPanel, Type = typeof(Panel))]
[TemplatePart(Name = ElementSearchBox, Type = typeof(System.Windows.Controls.TextBox))]
public class SearchComboBox : ListBox
{
    private const string ElementPanel = "PART_Panel";
    private const string ElementSearchBox = "PART_SearchBox";
   

    private Panel _panel;
   
    private System.Windows.Controls.TextBox _searchBox;

    private bool _isInternalAction;

    // 鼠标在选中项标签上按下、还没松开
    private bool _isTagPressed;

    // 本次按下开始时下拉是否已打开
    private bool _wasOpenOnPress;

    // 过滤只作用于本控件私有的视图，不改 ItemsSource 的共享默认视图
    // （同一集合绑在别的列表上时，那边不会被一起过滤）
    private IEnumerable _userItemsSource;
    private ICollectionView _privateView;
    private bool _isSwappingItemsSource;

    // 输入防抖：停止输入 300 ms 后才过滤
    private DispatcherTimer _filterTimer;
    private const int FilterDelayMilliseconds = 300;

    // DisplayMemberPath 反射结果缓存
    private Type _displayPropertyOwner;
    private string _displayPropertyPath;
    private PropertyInfo _displayProperty;

    public static readonly DependencyProperty MaxDropDownHeightProperty =
        System.Windows.Controls.ComboBox.MaxDropDownHeightProperty.AddOwner(typeof(SearchComboBox),
            new FrameworkPropertyMetadata(SystemParameters.PrimaryScreenHeight / 3));

    [Bindable(true), Category("Layout")]
    [TypeConverter(typeof(LengthConverter))]
    public double MaxDropDownHeight
    {
        get => (double) GetValue(MaxDropDownHeightProperty);
        set => SetValue(MaxDropDownHeightProperty, value);
    }

    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen), typeof(bool), typeof(SearchComboBox),
        new PropertyMetadata(false, OnIsDropDownOpenChanged));

    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctl = (SearchComboBox)d;

        if (!(bool)e.NewValue)
        {
            LiquidSelection.NotifyDropDownClosed(ctl);

            // 等本次鼠标事件处理完再释放捕获
            ctl.Dispatcher.BeginInvoke(new Action(() => MouseCaptureHelper.Release(ctl)), DispatcherPriority.Input);

            // 关闭下拉时一并清空搜索框和过滤，避免防抖计时器在关闭后才触发。
            // 必须等本次鼠标事件处理完再清：点选某一项时 ListBox 先抢走鼠标捕获（弹层随即关闭、走到这里），
            // 然后才选中这一项；在这里立即刷新列表会让被点的那一项脱离列表，选中丢失
            ctl._filterTimer?.Stop();
            ctl.Dispatcher.BeginInvoke(new Action(ctl.ClearSearch), DispatcherPriority.Input);
        }
        else
        {
            ctl.Dispatcher.BeginInvoke(new Action(() =>
            {
                ctl._searchBox?.Focus();
            }), DispatcherPriority.Input);
        }

    }

    public bool IsDropDownOpen
    {
        get => (bool) GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    public static readonly DependencyProperty TagStyleProperty = DependencyProperty.Register(
       nameof(TagStyle), typeof(Style), typeof(SearchComboBox), new PropertyMetadata(default(Style)));

    public Style TagStyle
    {
        get => (Style)GetValue(TagStyleProperty);
        set => SetValue(TagStyleProperty, value);
    }

    public static readonly DependencyProperty TagSpacingProperty = DependencyProperty.Register(
        nameof(TagSpacing), typeof(double), typeof(SearchComboBox), new PropertyMetadata(ValueBoxes.Double0Box));

    public double TagSpacing
    {
        get => (double)GetValue(TagSpacingProperty);
        set => SetValue(TagSpacingProperty, value);
    }



    public static readonly DependencyProperty SearchTextProperty = DependencyProperty.Register(
        nameof(SearchText), typeof(string), typeof(SearchComboBox),
        new PropertyMetadata(default(string), OnSearchTextChanged));

    private static void OnSearchTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctl = (SearchComboBox) d;
        if (!ctl._isInternalAction)
        {
            ctl.RefreshFilter();
        }
    }

    public string SearchText
    {
        get => (string) GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    public static readonly DependencyProperty SelectedDisplayTextProperty = DependencyProperty.Register(
        nameof(SelectedDisplayText), typeof(string), typeof(SearchComboBox),
        new PropertyMetadata(default(string)));

    public string SelectedDisplayText
    {
        get => (string) GetValue(SelectedDisplayTextProperty);
        private set => SetValue(SelectedDisplayTextProperty, value);
    }

    /// <summary>
    ///     自定义搜索委托，接受当前项集合和关键词，返回匹配的项
    /// </summary>
    public Func<IEnumerable<object>, string, IEnumerable<object>> SearchFunc { get; set; }

    static SearchComboBox()
    {
        // ItemsSource 会被包成私有视图，而 Selector 默认会跟随这类视图的当前项（第一项）：
        // 绑定的值不在列表里时，一显示就会选中第一项并写回数据源。这里默认关闭，需要跟随的可以显式设 True
        IsSynchronizedWithCurrentItemProperty.OverrideMetadata(typeof(SearchComboBox), new FrameworkPropertyMetadata(false));
    }

    public SearchComboBox()
    {
        AddHandler(PF.UI.Controls.Tag.ClosedEvent, new RoutedEventHandler(Tags_OnClosed));

        CommandBindings.Add(new CommandBinding(ControlCommands.Clear, (s, e) =>
        {
            SetCurrentValue(SelectedValueProperty, null);
            SetCurrentValue(SelectedItemProperty, null);
            SetCurrentValue(SelectedIndexProperty, -1);
            SelectedDisplayText = null;
        }));
    }

    private void Tags_OnClosed(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is Tag tag)
        {
            _panel.Children.Remove(tag);
            SelectedItem = null;
        }
    }

    public override void OnApplyTemplate()
    {
        if (_searchBox != null)
        {
            _searchBox.TextChanged -= SearchBox_TextChanged;
        }
       
        if (_panel != null)
        {
            _panel.MouseLeftButtonDown -= Panel_MouseLeftButtonDown;
            _panel.MouseLeftButtonUp -= Panel_MouseLeftButtonUp;
            _panel.MouseLeave -= Panel_MouseLeave;
        }

        _panel = GetTemplateChild(ElementPanel) as Panel;
        _searchBox = GetTemplateChild(ElementSearchBox) as System.Windows.Controls.TextBox;

        if (_searchBox != null)
        {
            _searchBox.TextChanged += SearchBox_TextChanged;
        }
        if (_panel != null)
        {
            _panel.MouseLeftButtonDown += Panel_MouseLeftButtonDown;
            _panel.MouseLeftButtonUp += Panel_MouseLeftButtonUp;
            _panel.MouseLeave += Panel_MouseLeave;
            UpdateTags();
        }
       
        base.OnApplyTemplate();
    }

    
    
    // 选中项标签盖在展开按钮上面，点在文字上时由这里打开下拉。
    // 要求按下和松开都在标签上；点标签的关闭按钮时事件已被按钮处理，不会走到这里。
    // 下拉已打开时，弹层在按下的隧道阶段就关闭了，等事件到标签时已看不出原来开着，
    // 所以在隧道阶段先记下来，否则松开时会又把它打开
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        _wasOpenOnPress = IsDropDownOpen;
        base.OnPreviewMouseLeftButtonDown(e);
    }

    private void Panel_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => _isTagPressed = !_wasOpenOnPress;

    private void Panel_MouseLeave(object sender, MouseEventArgs e) => _isTagPressed = false;

    private void Panel_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isTagPressed) return;

        _isTagPressed = false;
        SetCurrentValue(IsDropDownOpenProperty, ValueBoxes.TrueBox);
        e.Handled = true;
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        UpdateSelectedDisplay();

        if (SelectedItem != null)
        {
            SetCurrentValue(IsDropDownOpenProperty, ValueBoxes.FalseBox);
        }
        base.OnSelectionChanged(e);
    }

    protected override bool IsItemItsOwnContainerOverride(object item) => item is SearchComboBoxItem;

    protected override DependencyObject GetContainerForItemOverride() => new SearchComboBoxItem();

    protected override void OnDisplayMemberPathChanged(string oldDisplayMemberPath, string newDisplayMemberPath)
    {
        base.OnDisplayMemberPathChanged(oldDisplayMemberPath, newDisplayMemberPath);
        UpdateSelectedDisplay();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var text = _searchBox?.Text ?? string.Empty;
        _isInternalAction = true;
        SetCurrentValue(SearchTextProperty, text);
        _isInternalAction = false;
        e.Handled = true;

        if (string.IsNullOrEmpty(text))
        {
            // 清空时立即恢复全部项
            _filterTimer?.Stop();
            RefreshFilter();
            return;
        }

        if (_filterTimer == null)
        {
            _filterTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(FilterDelayMilliseconds)
            };
            _filterTimer.Tick += FilterTimer_Tick;
        }

        _filterTimer.Stop();
        _filterTimer.Start();
    }

    private void FilterTimer_Tick(object sender, EventArgs e)
    {
        _filterTimer.Stop();
        RefreshFilter();
    }

    protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
        if (_isSwappingItemsSource || (newValue != null && ReferenceEquals(newValue, _privateView)))
        {
            base.OnItemsSourceChanged(oldValue, newValue);
            return;
        }

        _userItemsSource = newValue;
        _privateView = CreatePrivateView(newValue);
        base.OnItemsSourceChanged(oldValue, newValue);

        if (_privateView != null)
        {
            // 用 SetCurrentValue 保留外部对 ItemsSource 的绑定；绑定源更新时会再次走到这里重新包装
            _isSwappingItemsSource = true;
            try
            {
                SetCurrentValue(ItemsSourceProperty, _privateView);
            }
            finally
            {
                _isSwappingItemsSource = false;
            }

            if (!string.IsNullOrEmpty(SearchText))
            {
                RefreshFilter();
            }
        }
    }

    private static ICollectionView CreatePrivateView(IEnumerable source)
    {
        switch (source)
        {
            case null:
                return null;
            case ICollectionView:
                // 调用方自己传入的视图，视为调用方有意共享，直接使用
                return null;
            case IList list:
                return new ListCollectionView(list);
            default:
                return new CollectionView(source);
        }
    }

    /// <summary>
    ///     清空搜索文字并恢复全部项；没有搜索内容时不刷新列表
    /// </summary>
    private void ClearSearch()
    {
        _filterTimer?.Stop();

        if (string.IsNullOrEmpty(_searchBox?.Text) && string.IsNullOrEmpty(SearchText)) return;

        _isInternalAction = true;
        SetCurrentValue(SearchTextProperty, string.Empty);
        _isInternalAction = false;

        if (_searchBox != null && !string.IsNullOrEmpty(_searchBox.Text))
        {
            _searchBox.Text = string.Empty; // 由 TextChanged 恢复全部项
        }
        else
        {
            RefreshFilter();
        }
    }

    private void RefreshFilter()
    {
        var searchText = SearchText;

        Predicate<object> filter = null;

        if (!string.IsNullOrEmpty(searchText))
        {
            if (SearchFunc != null)
            {
                // SearchFunc 每次过滤只调用一次，结果放进 HashSet 做 O(1) 判断
                var matched = new HashSet<object>(SearchFunc(GetAllItemsForSearch(), searchText) ?? Array.Empty<object>());
                filter = item => item != null && matched.Contains(item);
            }
            else
            {
                filter = item =>
                {
                    var displayText = GetItemDisplayText(item);
                    return displayText != null &&
                           displayText.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0;
                };
            }
        }

        if (filter != null && SelectedItems.Count > 0)
        {
            // 选中项被过滤掉时 Selector 会取消选择并把空值写回数据源；只是搜索不该改数据，所以选中项始终留在列表里
            var match = filter;
            var selected = new HashSet<object>(SelectedItems.Cast<object>());
            filter = item => selected.Contains(item) || match(item);
        }

        if (ItemsSource is ICollectionView view)
        {
            view.Filter = filter;
        }
        else if (ItemsSource == null)
        {
            Items.Filter = filter;
        }
    }

    /// <summary>
    ///     取未过滤的全部项（不能遍历已过滤的视图，否则 SearchFunc 只能看到上一次的结果）
    /// </summary>
    private List<object> GetAllItemsForSearch()
    {
        var all = new List<object>();

        if (_userItemsSource != null)
        {
            var source = _userItemsSource is ICollectionView userView ? userView.SourceCollection : _userItemsSource;
            foreach (var item in source)
            {
                all.Add(item);
            }

            return all;
        }

        if (ItemsSource == null)
        {
            var oldFilter = Items.Filter;
            Items.Filter = null;
            foreach (var item in Items)
            {
                all.Add(item);
            }

            Items.Filter = oldFilter;
        }

        return all;
    }

    private string GetItemDisplayText(object item)
    {
        if (item == null) return null;

        var path = DisplayMemberPath;
        if (!string.IsNullOrEmpty(path))
        {
            // 嵌套路径（例如 Dept.Name）逐级取
            if (path.IndexOf('.') >= 0)
            {
                var value = item;
                foreach (var name in path.Split('.'))
                {
                    value = value?.GetType().GetProperty(name)?.GetValue(value);
                }

                return value?.ToString();
            }

            var type = item.GetType();
            if (!ReferenceEquals(type, _displayPropertyOwner) || !string.Equals(path, _displayPropertyPath, StringComparison.Ordinal))
            {
                _displayPropertyOwner = type;
                _displayPropertyPath = path;
                _displayProperty = type.GetProperty(path);
            }

            return _displayProperty?.GetValue(item)?.ToString();
        }

        return item is SearchComboBoxItem scbItem ? scbItem.Content?.ToString() : item.ToString();
    }

    private void UpdateSelectedDisplay()
    {
        SelectedDisplayText = GetItemDisplayText(SelectedItem);
        UpdateTags();
    }




    private void UpdateTags()
    {
        if (_panel == null || _isInternalAction) return;

        //if (_selectAllItem != null)
        //{
        //    _isInternalAction = true;
        //    _selectAllItem.SetCurrentValue(IsSelectedProperty, Items.Count > 0 && SelectedItems.Count == Items.Count);
        //    _isInternalAction = false;
        //}

        _panel.Children.Clear();

        foreach (var item in SelectedItems)
        {
            var tag = new Tag
            {
                Style = TagStyle,
                Tag = item
            };

            if (ItemsSource != null)
            {
                tag.SetBinding(ContentControl.ContentProperty, new Binding(DisplayMemberPath) { Source = item });
            }
            else
            {
                tag.Content = IsItemItsOwnContainerOverride(item) ? ((SearchComboBoxItem)item).Content : item;
            }

            _panel.Children.Add(tag);
        }
    }
}
