using System;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;
using PF.UI.Shared.Tools.Extension;

namespace PF.UI.Controls;

public class SideMenuItem : HeaderedSimpleItemsControl, ISelectable, ICommandSource
{


    // =========================================================================
    // 新增：指示当前菜单项的子面板是否处于展开状态
    // =========================================================================
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded), typeof(bool), typeof(SideMenuItem),
        new PropertyMetadata(ValueBoxes.FalseBox, OnIsExpandedChanged)); // 沿用你代码中的 ValueBoxes 习惯

    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, ValueBoxes.BooleanBox(value));
    }

    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var item = (SideMenuItem)d;
        // 可选：如果外部直接修改了 IsExpanded，在这里触发面板切换逻辑
         item.SwitchPanelArea((bool)e.NewValue); 
    }


    private bool _isMouseLeftButtonDown;

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(object), typeof(SideMenuItem), new PropertyMetadata(default(object)));

    public object Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public SideMenuItem()
    {
        // 【核心修复】：彻底删掉这里的 SetBinding 代码！
        // 因为我们采用了 Inherits 继承机制，不再需要强行用 Binding 向上找爹了。
    }

    // 【核心修复】：将 AddOwner 的元数据替换为 FrameworkPropertyMetadata 并加上 Inherits
    public static readonly DependencyProperty ExpandModeProperty =
        SideMenu.ExpandModeProperty.AddOwner(typeof(SideMenuItem),
            new FrameworkPropertyMetadata(default(ExpandMode), FrameworkPropertyMetadataOptions.Inherits));

    public ExpandMode ExpandMode
    {
        get => (ExpandMode)GetValue(ExpandModeProperty);
        set => SetValue(ExpandModeProperty, value);
    }

    protected override void Refresh()
    {
        if (ItemsHost == null) return;

        ItemsHost.Children.Clear();
        foreach (var item in Items)
        {
            DependencyObject container;
            if (IsItemItsOwnContainerOverride(item))
            {
                container = item as DependencyObject;
            }
            else
            {
                container = GetContainerForItemOverride();
                PrepareContainerForItemOverride(container, item);
            }

            if (container is FrameworkElement element)
            {
                element.Style = ItemContainerStyle;
                ItemsHost.Children.Add(element);
            }
        }

        UpdateIsCurrent();

        if (_keepExpanded)
        {
            SwitchPanelArea(IsExpanded);
        }
        else if (IsLoaded)
        {
            SwitchPanelArea(ExpandMode == ExpandMode.ShowAll || IsSelected);
        }
    }

    /// <summary>正在换样式或模板（例如切换界面风格）：保持原来的展开状态，不按选中状态重算。</summary>
    private bool _keepExpanded;

    public override void OnApplyTemplate()
    {
        // 第一次套模板时 ItemsHost 为空，仍按原来的规则决定是否展开
        if (ItemsHost == null)
        {
            base.OnApplyTemplate();
            return;
        }

        StopPanelAnimation(PanelViewport!);
        KeepExpanded(base.OnApplyTemplate);
    }

    protected override void OnItemContainerStyleChanged(DependencyPropertyChangedEventArgs e) =>
        KeepExpanded(() => base.OnItemContainerStyleChanged(e));

    private void KeepExpanded(Action change)
    {
        var suppressed = SuppressPanelAnimation;
        SuppressPanelAnimation = true;
        _keepExpanded = true;
        try
        {
            change();
        }
        finally
        {
            _keepExpanded = false;
            SuppressPanelAnimation = suppressed;
        }
    }

    protected virtual void OnSelected(RoutedEventArgs e)
    {
        RaiseEvent(e);

        switch (Command)
        {
            case null:
                return;
            case RoutedCommand command:
                command.Execute(CommandParameter, CommandTarget);
                break;
            default:
                Command.Execute(CommandParameter);
                break;
        }
    }

    public static readonly RoutedEvent SelectedEvent =
        EventManager.RegisterRoutedEvent("Selected", RoutingStrategy.Bubble,
            typeof(RoutedEventHandler), typeof(SideMenuItem));

    public event RoutedEventHandler Selected
    {
        add => AddHandler(SelectedEvent, value);
        remove => RemoveHandler(SelectedEvent, value);
    }

    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected), typeof(bool), typeof(SideMenuItem), new PropertyMetadata(ValueBoxes.FalseBox, OnIsSelectedChanged));

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var item = (SideMenuItem) d;
        item.UpdateIsCurrent();
        item.FindParentItem()?.UpdateIsCurrent();
    }

    private static readonly DependencyPropertyKey IsCurrentPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsCurrent), typeof(bool), typeof(SideMenuItem), new PropertyMetadata(ValueBoxes.FalseBox));

    public static readonly DependencyProperty IsCurrentProperty = IsCurrentPropertyKey.DependencyProperty;

    /// <summary>
    ///     当前页面在这一项里（3.1）：分组下有子项被选中，或没有子项的分组自己被选中。
    ///     分组收起后仍为 True，样式据此加深分组标题；与 <see cref="IsSelected" />（最近点过的分组）不同。
    /// </summary>
    public bool IsCurrent => (bool) GetValue(IsCurrentProperty);

    private void UpdateIsCurrent()
    {
        var children = ItemsHost?.Children.OfType<SideMenuItem>().ToArray() ?? Array.Empty<SideMenuItem>();
        var current = children.Length == 0 ? IsSelected : children.Any(c => c.IsSelected);
        if (current != IsCurrent)
        {
            SetValue(IsCurrentPropertyKey, ValueBoxes.BooleanBox(current));
        }
    }

    /// <summary>所在的分组（顶级项返回 null）。</summary>
    internal SideMenuItem? FindParentItem()
    {
        for (var p = VisualTreeHelper.GetParent(this); p != null && p is not SideMenu; p = VisualTreeHelper.GetParent(p))
        {
            if (p is SideMenuItem parent)
            {
                return parent;
            }
        }

        return null;
    }

    public bool IsSelected
    {
        get => (bool) GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty RoleProperty = DependencyProperty.Register(
        nameof(Role), typeof(SideMenuItemRole), typeof(SideMenuItem), new PropertyMetadata(default(SideMenuItemRole)));

    public SideMenuItemRole Role
    {
        get => (SideMenuItemRole) GetValue(RoleProperty);
        set => SetValue(RoleProperty, value);
    }

    protected override DependencyObject GetContainerForItemOverride() => new SideMenuItem();

    protected override bool IsItemItsOwnContainerOverride(object item) => item is SideMenuItem;

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);

        _isMouseLeftButtonDown = false;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        _isMouseLeftButtonDown = true;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);

        if (_isMouseLeftButtonDown)
        {
            _isMouseLeftButtonDown = false;

            // 3.0：选中（以及由它引起的导航、建页面）推迟到界面先画出一帧之后。
            // 以前在鼠标抬起里同步执行，新页面构建期间涟漪动画停在原地、整个界面没有任何反馈；
            // UI 繁忙时连点几下，每一下都排队同步导航一次，界面会卡很久。
            // 现在先让涟漪和按下效果画出来，再选中；排队中又点了别的项，只执行最后一次。
            // 鼠标抬起会冒泡：点子项时所在的分组标题也会收到同一次抬起，两者都要执行（先子项后标题，与原来同步时一样）。
            // 所以按“同一次点击”（事件时间戳）归组，新的一次点击才替换掉还没执行的旧点击。
            if (e.Timestamp != PendingTimestamp)
            {
                PendingItems.Clear();
                PendingTimestamp = e.Timestamp;
            }

            PendingItems.Add(this);
            if (!PendingScheduled)
            {
                PendingScheduled = true;
                var delay = PF.UI.Shared.Tools.AnimationAssist.IsEnabled ? SelectionDelay : 0;
                if (delay > 0)
                {
                    // DispatcherTimer 默认 Background 优先级：到点后也要等这一帧画完才执行
                    var timer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromMilliseconds(delay) };
                    timer.Tick += (_, _) =>
                    {
                        timer.Stop();
                        RunPendingSelection();
                    };
                    timer.Start();
                }
                else
                {
                    Dispatcher.BeginInvoke(new Action(RunPendingSelection), DispatcherPriority.Background);
                }
            }
        }
    }

    /// <summary>同 <see cref="SideMenu.SelectionDelay" />（从所属 SideMenu 继承）。</summary>
    public static readonly DependencyProperty SelectionDelayProperty =
        SideMenu.SelectionDelayProperty.AddOwner(typeof(SideMenuItem),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.Inherits));

    public double SelectionDelay
    {
        get => (double)GetValue(SelectionDelayProperty);
        set => SetValue(SelectionDelayProperty, value);
    }

    /// <summary>最近一次点击里、还没执行选中的菜单项（按冒泡顺序；全程序共用）。</summary>
    private static readonly System.Collections.Generic.List<SideMenuItem> PendingItems = new();

    private static int PendingTimestamp;

    private static bool PendingScheduled;

    private static void RunPendingSelection()
    {
        PendingScheduled = false;
        var items = PendingItems.ToArray();
        PendingItems.Clear();
        foreach (var item in items)
        {
            // 等待期间被移出界面的不再执行。不能用 IsLoaded：切换界面风格会把菜单项取下再装回，
            // 已展开分组里的项此后 IsLoaded 一直是 False，点击会被全部丢掉
            if (PresentationSource.FromVisual(item) == null || !item.IsEnabled)
            {
                continue;
            }

            item.IsSelected = true;
            item.OnSelected(new RoutedEventArgs(SelectedEvent, item));
        }
    }

    public void SelectDefaultItem()
    {
        if (Role == SideMenuItemRole.Header && ItemsHost.Children.Count > 0)
        {
            var item = ItemsHost.Children.OfType<SideMenuItem>().FirstOrDefault();
            if (item is { IsSelected: false })
            {
                item.OnSelected(new RoutedEventArgs(SelectedEvent, item));
            }
        }
    }

    public void SwitchPanelArea(bool isShow)
    {
        if (ItemsHost == null) return;
        if (Role == SideMenuItemRole.Header)
        {
            if (IsExpanded != isShow)
            {
                IsExpanded = isShow;
            }
            ShowPanel(isShow);
        }
    }

    #region 展开、收起动画（3.1）

    /// <summary>菜单初始化、重建菜单项时直接显示终点，不播放动画（由 SideMenu 设置）。</summary>
    internal static bool SuppressPanelAnimation;

    /// <summary>正在播放的方向；null = 没有在播放。</summary>
    private bool? _panelTarget;

    private int _panelVersion;

    /// <summary>
    ///     子面板的可视区：一般就是子项面板；手风琴样式的面板外面套了 ScrollViewer，要伸缩的是外面这层。
    /// </summary>
    private FrameworkElement? PanelViewport
    {
        get
        {
            // 用系统的 ScrollViewer（本命名空间里另有同名控件）。折叠时它自己的模板还没展开，从面板往上找不到它，所以从本项的模板往下找
            if (!ReferenceEquals(_viewportOwner, ItemsHost))
            {
                _viewportOwner = ItemsHost;
                _viewport = FindViewer(this);
            }

            if (_viewport != null)
            {
                return _viewport;
            }
            return ItemsHost;
        }
    }

    private Panel? _viewportOwner;

    private System.Windows.Controls.ScrollViewer? _viewport;

    private System.Windows.Controls.ScrollViewer? FindViewer(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is System.Windows.Controls.ScrollViewer viewer && ReferenceEquals(viewer.Content, ItemsHost))
            {
                return viewer;
            }

            if (child is not SideMenuItem && FindViewer(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>子面板当前露出来的范围（<paramref name="relativeTo" /> 坐标系），选中块据此裁剪；取不到时返回 null。</summary>
    internal Rect? GetPanelBounds(Visual relativeTo)
    {
        if (PanelViewport is not { IsVisible: true } panel)
        {
            return null;
        }

        // 高度被限制时面板的 RenderSize 仍是完整内容高度，露出多少要看 Height
        var height = double.IsNaN(panel.Height) ? panel.ActualHeight : Math.Min(panel.Height, panel.ActualHeight);
        return panel.TransformToVisual(relativeTo).TransformBounds(new Rect(0, 0, panel.ActualWidth, height));
    }

    private void ShowPanel(bool isShow)
    {
        // 设 IsExpanded 会再进来一次；目标没变就不重复处理
        if ((_panelTarget ?? ItemsHost.Visibility == Visibility.Visible) == isShow)
        {
            return;
        }

        var panel = PanelViewport!;
        var fromHeight = _panelTarget == null ? (isShow ? 0 : panel.ActualHeight) : panel.Height;
        var fromOpacity = _panelTarget == null ? (isShow ? 0 : 1) : panel.Opacity;
        StopPanelAnimation(panel);

        if (SuppressPanelAnimation || PresentationSource.FromVisual(this) == null || !IsVisible || ActualWidth <= 0
            || !AnimationAssist.IsEnabled || !ExpandAnimation.GetIsEnabled(this))
        {
            ItemsHost.Show(isShow);
            return;
        }

        double toHeight = 0;
        if (isShow)
        {
            ItemsHost.Show(true);
            toHeight = panel.Height;
            if (double.IsNaN(toHeight))
            {
                panel.Measure(new Size(ActualWidth, double.PositiveInfinity));
                toHeight = panel.DesiredSize.Height;
            }
        }

        _panelTarget = isShow;
        var version = ++_panelVersion;
        var duration = TimeSpan.FromMilliseconds(isShow ? 220 : 170);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var height = new DoubleAnimation(fromHeight, toHeight, duration) { EasingFunction = ease };
        height.Completed += (_, _) =>
        {
            if (version != _panelVersion)
            {
                return;
            }

            // 去掉动画后回到模板原来的 Height（自动或 PanelAreaLength），子项增减时能正常变高
            StopPanelAnimation(panel);
            ItemsHost.Show(isShow);
        };
        panel.BeginAnimation(OpacityProperty, new DoubleAnimation(fromOpacity, isShow ? 1 : 0, duration) { EasingFunction = ease });
        panel.BeginAnimation(HeightProperty, height);
    }

    private void StopPanelAnimation(FrameworkElement panel)
    {
        _panelVersion++;
        _panelTarget = null;
        panel.BeginAnimation(HeightProperty, null);
        panel.BeginAnimation(OpacityProperty, null);
    }

    #endregion

    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        nameof(Command), typeof(ICommand), typeof(SideMenuItem), new PropertyMetadata(default(ICommand), OnCommandChanged));

    private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctl = (SideMenuItem) d;
        // 用弱事件订阅：长寿命的 ViewModel 命令强引用处理程序时，直接 += 会让已离开的视图无法回收
        if (e.OldValue is ICommand oldCommand)
        {
            CanExecuteChangedEventManager.RemoveHandler(oldCommand, ctl.CanExecuteChanged);
        }
        if (e.NewValue is ICommand newCommand)
        {
            CanExecuteChangedEventManager.AddHandler(newCommand, ctl.CanExecuteChanged);
        }
    }

    public ICommand Command
    {
        get => (ICommand) GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        nameof(CommandParameter), typeof(object), typeof(SideMenuItem), new PropertyMetadata(default(object)));

    public object CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(
        nameof(CommandTarget), typeof(IInputElement), typeof(SideMenuItem), new PropertyMetadata(default(IInputElement)));

    public IInputElement CommandTarget
    {
        get => (IInputElement) GetValue(CommandTargetProperty);
        set => SetValue(CommandTargetProperty, value);
    }

    private void CanExecuteChanged(object sender, EventArgs e)
    {
        if (Command == null) return;

        IsEnabled = Command is RoutedCommand command
            ? command.CanExecute(CommandParameter, CommandTarget)
            : Command.CanExecute(CommandParameter);
    }
}
