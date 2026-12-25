using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

public class DataGridAttach
{
    /// <summary>
    ///     新增行淡入（3.0，默认 False）：只对集合“新增”通知里的行淡入（0.2 秒），滚动时虚拟化重用的行不会闪。
    ///     每秒插入很多行（日志类表格）时会同时播很多动画，这类表格不要开。跟随 AnimationAssist。
    /// </summary>
    public static readonly DependencyProperty FadeInNewRowsProperty = DependencyProperty.RegisterAttached(
        "FadeInNewRows", typeof(bool), typeof(DataGridAttach),
        new PropertyMetadata(ValueBoxes.FalseBox, (d, e) => { if (d is DataGrid grid) NewItemFade.Attach(grid, (bool) e.NewValue); }));

    public static void SetFadeInNewRows(DependencyObject element, bool value) => element.SetValue(FadeInNewRowsProperty, ValueBoxes.BooleanBox(value));

    public static bool GetFadeInNewRows(DependencyObject element) => (bool) element.GetValue(FadeInNewRowsProperty);

    /// <summary>让自动生成和手写的文本、下拉、勾选列使用下面几个 *ColumnStyle 指定的样式。控件库的 DataGrid 样式已打开。</summary>
    public static readonly DependencyProperty ApplyDefaultStyleProperty = DependencyProperty.RegisterAttached(
        "ApplyDefaultStyle", typeof(bool), typeof(DataGridAttach), new PropertyMetadata(ValueBoxes.FalseBox, OnApplyDefaultStyleChanged));

    private static void OnApplyDefaultStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var grid = (DataGrid) d;

        // 处理函数要记下来，取消订阅时用同一个委托才摘得掉
        if (grid.GetValue(ColumnsChangedHandlerProperty) is NotifyCollectionChangedEventHandler oldHandler)
        {
            grid.Columns.CollectionChanged -= oldHandler;
            grid.ClearValue(ColumnsChangedHandlerProperty);
        }

        if ((bool) e.NewValue)
        {
            NotifyCollectionChangedEventHandler handler = OnDataGridColumnsCollectionChanged;
            grid.SetValue(ColumnsChangedHandlerProperty, handler);
            grid.Columns.CollectionChanged += handler;
        }

        void OnDataGridColumnsCollectionChanged(object sender, NotifyCollectionChangedEventArgs args)
        {
            switch (args.Action)
            {
                case NotifyCollectionChangedAction.Remove:
                case NotifyCollectionChangedAction.Move:
                    return;
                case NotifyCollectionChangedAction.Add:
                case NotifyCollectionChangedAction.Replace:
                    // 只处理新加的列，已有的列不动
                    ApplyColumnStyles(grid, args.NewItems!.OfType<DataGridColumn>());
                    return;
                default:
                    ApplyColumnStyles(grid, grid.Columns);
                    return;
            }
        }
    }

    private static readonly DependencyProperty ColumnsChangedHandlerProperty = DependencyProperty.RegisterAttached(
        "ColumnsChangedHandler", typeof(NotifyCollectionChangedEventHandler), typeof(DataGridAttach));

    #region 列样式

    // 每列记下“列自己的样式”和“包上表格默认样式后的结果”，重复处理时不会一层层套下去
    private static readonly DependencyProperty ElementStyleRecordProperty = DependencyProperty.RegisterAttached(
        "ElementStyleRecord", typeof(ColumnStyleRecord), typeof(DataGridAttach));

    private static readonly DependencyProperty EditingElementStyleRecordProperty = DependencyProperty.RegisterAttached(
        "EditingElementStyleRecord", typeof(ColumnStyleRecord), typeof(DataGridAttach));

    private sealed record ColumnStyleRecord(Style Original, Style Default, Style Wrapped);

    private static void ApplyColumnStyles(DataGrid grid, IEnumerable<DataGridColumn> columns)
    {
        foreach (var column in columns.ToArray())
        {
            switch (column)
            {
                case DataGridTextColumn:
                    ApplyColumnStyle(column, GetTextColumnStyle(grid), GetEditingTextColumnStyle(grid));
                    break;
                case DataGridComboBoxColumn:
                    ApplyColumnStyle(column, GetComboBoxColumnStyle(grid), GetEditingComboBoxColumnStyle(grid));
                    break;
                case DataGridCheckBoxColumn:
                    ApplyColumnStyle(column, GetCheckBoxColumnStyle(grid), GetEditingCheckBoxColumnStyle(grid));
                    break;
            }
        }
    }

    private static void ApplyColumnStyle(DataGridColumn column, Style elementStyle, Style editingElementStyle)
    {
        switch (column)
        {
            case DataGridBoundColumn bound:
                bound.ElementStyle = WrapStyle(column, ElementStyleRecordProperty, bound.ElementStyle, elementStyle);
                bound.EditingElementStyle = WrapStyle(column, EditingElementStyleRecordProperty, bound.EditingElementStyle, editingElementStyle);
                break;
            case DataGridComboBoxColumn comboBox:
                comboBox.ElementStyle = WrapStyle(column, ElementStyleRecordProperty, comboBox.ElementStyle, elementStyle);
                comboBox.EditingElementStyle = WrapStyle(column, EditingElementStyleRecordProperty, comboBox.EditingElementStyle, editingElementStyle);
                break;
        }
    }

    /// <summary>
    ///     在列当前的样式上叠加表格的默认样式。已经叠加过同一份的直接返回；
    ///     默认样式换了就从列自己的样式重新叠加；列样式在运行时被程序换掉的，按新样式重新叠加。
    /// </summary>
    private static Style WrapStyle(DataGridColumn column, DependencyProperty recordProperty, Style current, Style defaultStyle)
    {
        if (defaultStyle == null)
        {
            return current;
        }

        var record = (ColumnStyleRecord) column.GetValue(recordProperty);
        var own = record != null && ReferenceEquals(record.Wrapped, current) ? record : null;
        if (own != null && ReferenceEquals(own.Default, defaultStyle))
        {
            return current;
        }

        var original = own != null ? own.Original : current;
        var wrapped = new Style
        {
            BasedOn = original,
            TargetType = defaultStyle.TargetType
        };

        // 沿 BasedOn 从最底层往上复制，触发器也要带上（小尺寸样式的模板、边框都在它的基样式里）
        var chain = new Stack<Style>();
        for (var style = defaultStyle; style != null; style = style.BasedOn)
        {
            chain.Push(style);
        }

        // 列自己写过的属性，不让基样式里的值盖掉；WPF 自带的默认列样式不算
        var custom = new HashSet<DependencyProperty>();
        if (!IsBuiltInColumnStyle(original))
        {
            for (var style = original; style != null; style = style.BasedOn)
            {
                custom.UnionWith(style.Setters.OfType<Setter>().Select(item => item.Property));
            }
        }

        foreach (var style in chain)
        {
            var isBase = !ReferenceEquals(style, defaultStyle);
            foreach (var setter in style.Setters.OfType<Setter>())
            {
                if (!isBase || !custom.Contains(setter.Property))
                {
                    wrapped.Setters.Add(setter);
                }
            }

            foreach (var trigger in style.Triggers)
            {
                wrapped.Triggers.Add(trigger);
            }
        }

        column.SetValue(recordProperty, new ColumnStyleRecord(original, defaultStyle, wrapped));
        return wrapped;
    }

    private static bool IsBuiltInColumnStyle(Style style) =>
        ReferenceEquals(style, DataGridTextColumn.DefaultElementStyle) ||
        ReferenceEquals(style, DataGridTextColumn.DefaultEditingElementStyle) ||
        ReferenceEquals(style, DataGridComboBoxColumn.DefaultElementStyle) ||
        ReferenceEquals(style, DataGridComboBoxColumn.DefaultEditingElementStyle) ||
        ReferenceEquals(style, DataGridCheckBoxColumn.DefaultElementStyle) ||
        ReferenceEquals(style, DataGridCheckBoxColumn.DefaultEditingElementStyle) ||
        ReferenceEquals(style, DataGridHyperlinkColumn.DefaultElementStyle) ||
        ReferenceEquals(style, DataGridHyperlinkColumn.DefaultEditingElementStyle);

    #endregion
    public static void SetApplyDefaultStyle(DependencyObject element, bool value)
        => element.SetValue(ApplyDefaultStyleProperty, ValueBoxes.BooleanBox(value));

    public static bool GetApplyDefaultStyle(DependencyObject element)
        => (bool) element.GetValue(ApplyDefaultStyleProperty);

    /// <summary>文本列显示时的样式（TargetType 为 TextBlock）。</summary>
    public static readonly DependencyProperty TextColumnStyleProperty = DependencyProperty.RegisterAttached(
        "TextColumnStyle", typeof(Style), typeof(DataGridAttach), new PropertyMetadata(default(Style), OnTextColumnStyleChanged));

    private static void OnTextColumnStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue != null)
        {
            var grid = (DataGrid) d;
            ApplyColumnStyles(grid, grid.Columns.OfType<DataGridTextColumn>());
        }
    }
    public static void SetTextColumnStyle(DependencyObject element, Style value) => element.SetValue(TextColumnStyleProperty, value);

    public static Style GetTextColumnStyle(DependencyObject element) => (Style) element.GetValue(TextColumnStyleProperty);

    /// <summary>文本列编辑时的样式（TargetType 为 TextBox）。</summary>
    public static readonly DependencyProperty EditingTextColumnStyleProperty = DependencyProperty.RegisterAttached(
        "EditingTextColumnStyle", typeof(Style), typeof(DataGridAttach), new PropertyMetadata(default(Style), OnTextColumnStyleChanged));

    public static void SetEditingTextColumnStyle(DependencyObject element, Style value) => element.SetValue(EditingTextColumnStyleProperty, value);

    public static Style GetEditingTextColumnStyle(DependencyObject element) => (Style) element.GetValue(EditingTextColumnStyleProperty);

    /// <summary>下拉列显示时的样式（TargetType 为 ComboBox）。</summary>
    public static readonly DependencyProperty ComboBoxColumnStyleProperty = DependencyProperty.RegisterAttached(
        "ComboBoxColumnStyle", typeof(Style), typeof(DataGridAttach), new PropertyMetadata(default(Style), OnComboBoxColumnStyleChanged));

    private static void OnComboBoxColumnStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue != null)
        {
            var grid = (DataGrid) d;
            ApplyColumnStyles(grid, grid.Columns.OfType<DataGridComboBoxColumn>());
        }
    }
    public static void SetComboBoxColumnStyle(DependencyObject element, Style value) => element.SetValue(ComboBoxColumnStyleProperty, value);

    public static Style GetComboBoxColumnStyle(DependencyObject element) => (Style) element.GetValue(ComboBoxColumnStyleProperty);

    /// <summary>下拉列编辑时的样式（TargetType 为 ComboBox）。</summary>
    public static readonly DependencyProperty EditingComboBoxColumnStyleProperty = DependencyProperty.RegisterAttached(
        "EditingComboBoxColumnStyle", typeof(Style), typeof(DataGridAttach), new PropertyMetadata(default(Style), OnComboBoxColumnStyleChanged));

    public static void SetEditingComboBoxColumnStyle(DependencyObject element, Style value) => element.SetValue(EditingComboBoxColumnStyleProperty, value);

    public static Style GetEditingComboBoxColumnStyle(DependencyObject element) => (Style) element.GetValue(EditingComboBoxColumnStyleProperty);

    /// <summary>勾选列显示时的样式（TargetType 为 CheckBox）。</summary>
    public static readonly DependencyProperty CheckBoxColumnStyleProperty = DependencyProperty.RegisterAttached(
        "CheckBoxColumnStyle", typeof(Style), typeof(DataGridAttach), new PropertyMetadata(default(Style), OnCheckBoxColumnStyleChanged));

    private static void OnCheckBoxColumnStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue != null)
        {
            var grid = (DataGrid) d;
            ApplyColumnStyles(grid, grid.Columns.OfType<DataGridCheckBoxColumn>());
        }
    }
    public static void SetCheckBoxColumnStyle(DependencyObject element, Style value) => element.SetValue(CheckBoxColumnStyleProperty, value);

    public static Style GetCheckBoxColumnStyle(DependencyObject element) => (Style) element.GetValue(CheckBoxColumnStyleProperty);

    /// <summary>勾选列编辑时的样式（TargetType 为 CheckBox）。</summary>
    public static readonly DependencyProperty EditingCheckBoxColumnStyleProperty = DependencyProperty.RegisterAttached(
        "EditingCheckBoxColumnStyle", typeof(Style), typeof(DataGridAttach), new PropertyMetadata(default(Style), OnCheckBoxColumnStyleChanged));

    public static void SetEditingCheckBoxColumnStyle(DependencyObject element, Style value) => element.SetValue(EditingCheckBoxColumnStyleProperty, value);

    public static Style GetEditingCheckBoxColumnStyle(DependencyObject element) => (Style) element.GetValue(EditingCheckBoxColumnStyleProperty);

    /// <summary>在行头显示行号，默认 False。</summary>
    public static DependencyProperty ShowRowNumberProperty = DependencyProperty.RegisterAttached("ShowRowNumber",
        typeof(bool), typeof(DataGridAttach),
        new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.Inherits, OnShowRowNumberChanged));

    public static bool GetShowRowNumber(DependencyObject target) => (bool) target.GetValue(ShowRowNumberProperty);

    public static void SetShowRowNumber(DependencyObject target, bool value) => target.SetValue(ShowRowNumberProperty, ValueBoxes.BooleanBox(value));

    private static void OnShowRowNumberChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        if (target is not DataGrid dataGrid) return;

        if ((bool) e.NewValue)
        {
            dataGrid.SetValue(RowNumbererProperty, new RowNumberer(dataGrid));
        }
        else if (dataGrid.GetValue(RowNumbererProperty) is RowNumberer numberer)
        {
            numberer.Detach();
            dataGrid.ClearValue(RowNumbererProperty);
        }
    }

    private static readonly DependencyProperty RowNumbererProperty = DependencyProperty.RegisterAttached(
        "RowNumberer", typeof(RowNumberer), typeof(DataGridAttach));

    /// <summary>
    ///     给一个表格写行号。只记录已生成的行，数据增删时只更新这些行，不按数据总数遍历。
    /// </summary>
    private sealed class RowNumberer
    {
        private readonly DataGrid _grid;

        private readonly HashSet<DataGridRow> _rows = new();

        public RowNumberer(DataGrid grid)
        {
            _grid = grid;
            grid.LoadingRow += OnLoadingRow;
            grid.UnloadingRow += OnUnloadingRow;
            grid.ItemContainerGenerator.ItemsChanged += OnItemsChanged;

            // 运行中才打开行号：已经生成的行补上
            for (var i = 0; i < grid.Items.Count; i++)
            {
                if (grid.ItemContainerGenerator.ContainerFromIndex(i) is DataGridRow row)
                {
                    _rows.Add(row);
                    row.Header = (i + 1).ToString();
                }
            }
        }

        public void Detach()
        {
            _grid.LoadingRow -= OnLoadingRow;
            _grid.UnloadingRow -= OnUnloadingRow;
            _grid.ItemContainerGenerator.ItemsChanged -= OnItemsChanged;

            foreach (var row in _rows)
            {
                row.Header = null;
            }

            _rows.Clear();
        }

        private void OnLoadingRow(object sender, DataGridRowEventArgs e)
        {
            _rows.Add(e.Row);
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        private void OnUnloadingRow(object sender, DataGridRowEventArgs e) => _rows.Remove(e.Row);

        private void OnItemsChanged(object sender, ItemsChangedEventArgs e)
        {
            foreach (var row in _rows)
            {
                var index = row.GetIndex();
                if (index >= 0)
                {
                    row.Header = (index + 1).ToString();
                }
            }
        }
    }
    /// <summary>点击表格空白处时取消全部选中，默认 False。</summary>
    public static readonly DependencyProperty CanUnselectAllWithBlankAreaProperty = DependencyProperty.RegisterAttached(
        "CanUnselectAllWithBlankArea", typeof(bool), typeof(DataGridAttach), new PropertyMetadata(ValueBoxes.FalseBox, OnCanUnselectAllWithBlankAreaChanged));

    private static void OnCanUnselectAllWithBlankAreaChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DataGrid dataGrid)
        {
            if ((bool) e.NewValue)
            {
                dataGrid.PreviewMouseDown += DataGrid_PreviewMouseDown;
            }
            else
            {
                dataGrid.PreviewMouseDown -= DataGrid_PreviewMouseDown;
            }
        }
    }

    private static void DataGrid_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is DataGrid dataGrid && e.OriginalSource is System.Windows.Controls.ScrollViewer)
        {
            dataGrid.CommitEdit();
            dataGrid.UnselectAll();
        }
    }

    public static void SetCanUnselectAllWithBlankArea(DependencyObject element, bool value)
        => element.SetValue(CanUnselectAllWithBlankAreaProperty, ValueBoxes.BooleanBox(value));

    public static bool GetCanUnselectAllWithBlankArea(DependencyObject element)
        => (bool) element.GetValue(CanUnselectAllWithBlankAreaProperty);

    /// <summary>是否显示左上角的全选按钮，默认 True。</summary>
    public static readonly DependencyProperty ShowSelectAllButtonProperty = DependencyProperty.RegisterAttached(
        "ShowSelectAllButton", typeof(bool), typeof(DataGridAttach), new PropertyMetadata(ValueBoxes.TrueBox));

    public static void SetShowSelectAllButton(DependencyObject element, bool value)
        => element.SetValue(ShowSelectAllButtonProperty, ValueBoxes.BooleanBox(value));

    public static bool GetShowSelectAllButton(DependencyObject element)
        => (bool) element.GetValue(ShowSelectAllButtonProperty);

    /// <summary>点列头按“升序、降序、不排序”三态循环，默认 False（只有升序和降序）。</summary>
    public static readonly DependencyProperty IsTristateSortingEnabledProperty = DependencyProperty.RegisterAttached(
        "IsTristateSortingEnabled", typeof(bool), typeof(DataGridAttach), new PropertyMetadata(
            ValueBoxes.FalseBox, OnIsTristateSortingEnabledChanged));

    private static void OnIsTristateSortingEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid dataGrid)
        {
            return;
        }

        if ((bool) e.NewValue)
        {
            dataGrid.Sorting += DataGridOnSorting;
        }
        else
        {
            dataGrid.Sorting -= DataGridOnSorting;
        }
    }

    private static void DataGridOnSorting(object sender, DataGridSortingEventArgs e)
    {
        if (sender is not DataGrid dataGrid ||
            string.IsNullOrEmpty(e.Column.SortMemberPath) ||
            e.Column.SortDirection is not ListSortDirection.Descending)
        {
            return;
        }

        var description = dataGrid.Items
            .SortDescriptions
            .FirstOrDefault(item => string.Equals(item.PropertyName, e.Column.SortMemberPath));
        var index = dataGrid.Items.SortDescriptions.IndexOf(description);
        if (index == -1)
        {
            return;
        }

        e.Column.SortDirection = null;
        dataGrid.Items.SortDescriptions.RemoveAt(index);

        if ((Keyboard.Modifiers & ModifierKeys.Shift) != ModifierKeys.Shift)
        {
            dataGrid.Items.SortDescriptions.Clear();
        }

        e.Handled = true;
    }

    public static void SetIsTristateSortingEnabled(DependencyObject element, bool value)
        => element.SetValue(IsTristateSortingEnabledProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsTristateSortingEnabled(DependencyObject element)
        => (bool) element.GetValue(IsTristateSortingEnabledProperty);

    #region 性能：供单元格/行样式用的可继承状态（替代逐单元格的祖先查找绑定）

    /// <summary>
    ///     DataGrid 的 SelectionUnit，由 DataGrid 样式写入，沿可视树继承给行和单元格。
    ///     单元格样式用普通属性触发器读取它，不必每个单元格都向上查找 DataGrid。
    /// </summary>
    public static readonly DependencyProperty SelectionUnitProperty = DependencyProperty.RegisterAttached(
        "SelectionUnit", typeof(DataGridSelectionUnit), typeof(DataGridAttach),
        new FrameworkPropertyMetadata(DataGridSelectionUnit.FullRow, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetSelectionUnit(DependencyObject element, DataGridSelectionUnit value)
        => element.SetValue(SelectionUnitProperty, value);

    public static DataGridSelectionUnit GetSelectionUnit(DependencyObject element)
        => (DataGridSelectionUnit) element.GetValue(SelectionUnitProperty);

    /// <summary>
    ///     所在行是否选中，由行样式写入，沿可视树继承给该行的单元格。
    /// </summary>
    public static readonly DependencyProperty IsRowSelectedProperty = DependencyProperty.RegisterAttached(
        "IsRowSelected", typeof(bool), typeof(DataGridAttach),
        new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetIsRowSelected(DependencyObject element, bool value)
        => element.SetValue(IsRowSelectedProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsRowSelected(DependencyObject element)
        => (bool) element.GetValue(IsRowSelectedProperty);

    /// <summary>
    ///     是否启用行点击涟漪（选中行时的水波纹）。3.0 起默认开启；行数很多、对性能敏感的表格可设为 False，
    ///     每行省掉一个 Ripple（约 6 个元素和一套动画对象）。设在 DataGrid 上即对整个表格生效（可继承）。
    /// </summary>
    public static readonly DependencyProperty IsRowRippleEnabledProperty = DependencyProperty.RegisterAttached(
        "IsRowRippleEnabled", typeof(bool), typeof(DataGridAttach),
        new FrameworkPropertyMetadata(ValueBoxes.TrueBox, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetIsRowRippleEnabled(DependencyObject element, bool value)
        => element.SetValue(IsRowRippleEnabledProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsRowRippleEnabled(DependencyObject element)
        => (bool) element.GetValue(IsRowRippleEnabledProperty);

    #endregion
}
