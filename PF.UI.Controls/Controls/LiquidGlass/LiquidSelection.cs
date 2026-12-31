using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

// 库里另有一个派生的 ComboBox，直接写 ComboBox 认不到 WPF 的基类
using WpfComboBox = System.Windows.Controls.ComboBox;

/// <summary>
///     树、表格、下拉列表的液态玻璃选中：单选时选中块像水滴一样从旧的一项流到新的一项，停下后选中项带一圈玻璃高光；
///     可以多选的表格，从一行换到另一行时也流动，同时选中几行时只有高光；按单元格选择时不流动。
///     <para>
///         用 <c>pf:LiquidSelection.IsEnabled="True"</c> 打开，设在 TreeView、DataGrid 上，各管各的。
///         <b>默认关闭</b>：数据页要看得清、滚得快，由使用者决定哪张表用。下拉列表在样式里默认打开。
///         控件质感是标准，或者当前环境画不了玻璃时，打开了也没有任何变化。
///     </para>
/// </summary>
/// <remarks>
///     水滴只在流动的那三分之一秒里存在，画在滚动区自带的装饰层上，停下后就拿掉，由选中项自己画选中，
///     所以滚动、编辑、虚拟化回收都和没打开时一样，表格再大也不增加滚动的开销。
/// </remarks>
public static class LiquidSelection
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(LiquidSelection), new PropertyMetadata(ValueBoxes.FalseBox, OnIsEnabledChanged));

    /// <summary>是否使用液态玻璃选中，设在 TreeView、DataGrid、ComboBox 上，默认 False（ComboBox 的样式里是 True）。</summary>
    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsEnabled(DependencyObject element) => (bool) element.GetValue(IsEnabledProperty);

    /// <summary>
    ///     正在使用液态玻璃选中（由程序设在控件上，沿可视树继承给各项），各项的样式据此加玻璃高光。
    ///     TreeView、DataGrid、ComboBox 的样式里都显式写了 False，嵌套在里面的同类控件不会继承到外层的值。
    /// </summary>
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.RegisterAttached(
        "IsActive", typeof(bool), typeof(LiquidSelection),
        new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetIsActive(DependencyObject element, bool value) => element.SetValue(IsActiveProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsActive(DependencyObject element) => (bool) element.GetValue(IsActiveProperty);

    internal static readonly DependencyPropertyKey IsFlowingPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "IsFlowing", typeof(bool), typeof(LiquidSelection), new PropertyMetadata(ValueBoxes.FalseBox));

    /// <summary>水滴正流向这一项（由程序设在新选中的那一项上），这期间它先不画自己的选中底色。</summary>
    public static readonly DependencyProperty IsFlowingProperty = IsFlowingPropertyKey.DependencyProperty;

    public static bool GetIsFlowing(DependencyObject element) => (bool) element.GetValue(IsFlowingProperty);

    private static readonly DependencyProperty TrackerProperty = DependencyProperty.RegisterAttached(
        "Tracker", typeof(Tracker), typeof(LiquidSelection));

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ItemsControl host)
        {
            return;
        }

        (host.GetValue(TrackerProperty) as Tracker)?.Dispose();
        host.SetValue(TrackerProperty, (bool) e.NewValue ? new Tracker(host) : null);
    }

    /// <summary>跟踪一个控件的选中变化，决定水滴从哪里流到哪里。</summary>
    private sealed class Tracker
    {
        private readonly ItemsControl _host;
        private readonly RoutedEventHandler _treeItemSelected;
        private readonly RoutedEventHandler _treeItemUnselected;
        private bool _started;
        private bool _active;

        // 上一次的选中项。容器会被回收给别的数据用，所以连同数据一起记，用之前核对
        private FrameworkElement? _current;
        private object? _currentItem;

        // 树没有“由序号取容器”的办法，靠节点自己的事件记下新旧两个
        private FrameworkElement? _treeItem;
        private FrameworkElement? _treeOldItem;
        private FrameworkElement? _flowing;
        private LiquidSelectionLayer? _layer;
        private Func<FrameworkElement?>? _resolve;
        private bool _queued;

        // 下拉列表等水滴到位再收起
        private bool _closing;

        public Tracker(ItemsControl host)
        {
            _host = host;
            _treeItemSelected = (_, e) => _treeItem = e.OriginalSource as FrameworkElement;
            _treeItemUnselected = (_, e) => _treeOldItem = e.OriginalSource as FrameworkElement;
            host.Loaded += OnLoaded;
            host.Unloaded += OnUnloaded;
            if (host.IsLoaded)
            {
                Start();
            }
        }

        public void Dispose()
        {
            _host.Loaded -= OnLoaded;
            _host.Unloaded -= OnUnloaded;
            Stop();
        }

        private void OnLoaded(object sender, RoutedEventArgs e) => Start();

        private void OnUnloaded(object sender, RoutedEventArgs e) => Stop();

        private void Start()
        {
            if (_started)
            {
                return;
            }

            _started = true;
            LiquidGlassSupport.Changed += OnSupportChanged;
            UpdateActive();
        }

        private void Stop()
        {
            if (!_started)
            {
                return;
            }

            _started = false;
            LiquidGlassSupport.Changed -= OnSupportChanged;
            UpdateActive();
        }

        private void OnSupportChanged(object? sender, EventArgs e) => UpdateActive();

        private void UpdateActive()
        {
            var active = _started && LiquidGlassSupport.IsActive;
            if (_active == active)
            {
                return;
            }

            // 标准质感下不挂任何选中事件
            _active = active;
            if (active)
            {
                SetIsActive(_host, true);
                switch (_host)
                {
                    case TreeView tree:
                        tree.AddHandler(TreeViewItem.SelectedEvent, _treeItemSelected);
                        tree.AddHandler(TreeViewItem.UnselectedEvent, _treeItemUnselected);
                        tree.SelectedItemChanged += OnTreeSelectionChanged;
                        break;
                    case WpfComboBox combo:
                        combo.PreviewMouseLeftButtonUp += OnItemMouseUp;
                        combo.SelectionChanged += OnSelectionChanged;
                        combo.DropDownClosed += OnDropDownClosed;
                        break;
                    case Selector selector:
                        selector.SelectionChanged += OnSelectionChanged;
                        break;
                }
            }
            else
            {
                switch (_host)
                {
                    case TreeView tree:
                        tree.RemoveHandler(TreeViewItem.SelectedEvent, _treeItemSelected);
                        tree.RemoveHandler(TreeViewItem.UnselectedEvent, _treeItemUnselected);
                        tree.SelectedItemChanged -= OnTreeSelectionChanged;
                        break;
                    case WpfComboBox combo:
                        combo.PreviewMouseLeftButtonUp -= OnItemMouseUp;
                        combo.SelectionChanged -= OnSelectionChanged;
                        combo.DropDownClosed -= OnDropDownClosed;
                        break;
                    case Selector selector:
                        selector.SelectionChanged -= OnSelectionChanged;
                        break;
                }

                End();
                _resolve = null;
                _layer = null;
                _treeItem = _treeOldItem = null;
                Remember(null);
                _host.ClearValue(IsActiveProperty);
            }
        }

        // ─── 选中变化 ─────────────────────────────────────────────────

        private void OnTreeSelectionChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            var item = e.NewValue == null ? null : _treeItem;
            var old = GetCurrent() ?? _treeOldItem;
            _treeOldItem = null;
            Request(old, () => item);
        }

        private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // 单元格里的下拉框也会把 SelectionChanged 冒泡上来
            if (!ReferenceEquals(e.OriginalSource, _host))
            {
                return;
            }

            var selector = (Selector) _host;
            if (selector is WpfComboBox { IsDropDownOpen: false } || selector is DataGrid grid && !IsRowToRow(grid, e))
            {
                End();
                Remember(null);
                return;
            }

            var old = GetCurrent() ?? (e.RemovedItems.Count > 0
                ? selector.ItemContainerGenerator.ContainerFromItem(e.RemovedItems[0]) as FrameworkElement
                : null);
            Request(old, () => selector.SelectedIndex < 0
                ? null
                : selector.ItemContainerGenerator.ContainerFromIndex(selector.SelectedIndex) as FrameworkElement);
        }

        /// <summary>可以多选的表格，变化前后都只选中一整行时也算单选；加选、框选时选中的不止一块，不流动。</summary>
        private static bool IsRowToRow(DataGrid grid, SelectionChangedEventArgs e)
        {
            if (grid.SelectionUnit != DataGridSelectionUnit.FullRow)
            {
                return false;
            }

            if (grid.SelectionMode == DataGridSelectionMode.Single)
            {
                return true;
            }

            var count = grid.SelectedItems.Count;
            return count == 1 && count - e.AddedItems.Count + e.RemovedItems.Count == 1;
        }

        /// <summary>
        ///     下拉列表点一项就收起，看不到选中块流过去。所以点了另一项时先选中，等它流到位再收起（约 0.3 秒，期间可以改点别的）。
        ///     值立刻就变，只有列表晚一点收；键盘选择、点当前项、旧的一项不在画面里时照旧马上收起。
        /// </summary>
        private void OnItemMouseUp(object sender, MouseButtonEventArgs e)
        {
            var combo = (WpfComboBox) _host;
            if (!combo.IsDropDownOpen || e.OriginalSource is not DependencyObject source
                                      || ItemsControl.ContainerFromElement(combo, source) is not ComboBoxItem { IsEnabled: true } item)
            {
                return;
            }

            var index = combo.ItemContainerGenerator.IndexFromContainer(item);
            if (index < 0 || index == combo.SelectedIndex
                          || combo.ItemContainerGenerator.ContainerFromIndex(combo.SelectedIndex) is not FrameworkElement { IsVisible: true })
            {
                return;
            }

            e.Handled = true;
            _closing = true;
            combo.SetCurrentValue(Selector.SelectedIndexProperty, index);
            if (!_queued)
            {
                CloseDropDown();
            }
        }

        private void CloseDropDown()
        {
            if (_closing)
            {
                _closing = false;
                _host.SetCurrentValue(WpfComboBox.IsDropDownOpenProperty, ValueBoxes.FalseBox);
            }
        }

        private void OnDropDownClosed(object? sender, EventArgs e)
        {
            // 收起后选中项的容器可能被回收，下次打开时重新取
            _closing = false;
            End();
            _resolve = null;
            Remember(null);
        }

        // ─── 流动 ─────────────────────────────────────────────────────

        /// <summary>
        ///     先把水滴按在旧位置上，等这一轮布局完（新的一行可能要先滚进来）再取新位置流过去。
        ///     旧的一项已经不在画面里就不画水滴，选中直接出现在新的一项上。
        /// </summary>
        private void Request(FrameworkElement? old, Func<FrameworkElement?> resolve)
        {
            _resolve = resolve;
            if (_layer is { IsFlowing: true })
            {
                SetFlowing(resolve());
            }
            else if (old != null && resolve() is { } target && !ReferenceEquals(old, target) && Prepare(old) && _layer!.Hold(old))
            {
                SetFlowing(target);
            }

            if (_queued)
            {
                return;
            }

            _queued = true;
            _host.Dispatcher.BeginInvoke(new Action(() =>
            {
                _queued = false;
                var target = _resolve?.Invoke();
                var previous = GetCurrent() ?? old;
                _resolve = null;
                Remember(target);
                if (!_active || target == null)
                {
                    End();
                    return;
                }

                // 布局之后旧的一项可能换了位置，或者已经出了画面、被折叠收起
                if (_layer is not { IsFlowing: true, IsHeld: false })
                {
                    if (previous == null || ReferenceEquals(previous, target) || !Prepare(previous) || !_layer!.Hold(previous))
                    {
                        End();
                        return;
                    }
                }

                SetFlowing(target);
                if (!_layer!.FlowTo(target))
                {
                    End();
                }
            }), DispatcherPriority.Loaded);
        }

        /// <summary>找到滚动区自带的装饰层：会随滚动区一起裁剪，不用改模板。</summary>
        private bool Prepare(FrameworkElement item)
        {
            if (_layer != null && _layer.IsAttachedTo(item))
            {
                return true;
            }

            _layer?.Hide();
            _layer = LiquidSelectionLayer.Create(item, OnFlowSettling);
            return _layer != null;
        }

        /// <summary>水滴快停下时先把选中项自己的样子亮出来，水滴在它上面淡出。</summary>
        private void OnFlowSettling()
        {
            SetFlowing(null);
            CloseDropDown();
        }

        private void End()
        {
            _layer?.Hide();
            SetFlowing(null);
            CloseDropDown();
        }

        private void SetFlowing(FrameworkElement? item)
        {
            if (ReferenceEquals(_flowing, item))
            {
                return;
            }

            _flowing?.ClearValue(IsFlowingPropertyKey);
            _flowing = item;
            _flowing?.SetValue(IsFlowingPropertyKey, ValueBoxes.TrueBox);
        }

        private void Remember(FrameworkElement? item)
        {
            _current = item;
            _currentItem = item == null ? null : LiquidSelectionLayer.GetItem(item);
        }

        private FrameworkElement? GetCurrent() =>
            _current != null && Equals(LiquidSelectionLayer.GetItem(_current), _currentItem) ? _current : null;
    }
}
