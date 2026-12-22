using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     TabControl 的共享选中指示条（3.0）：放在 TabControl 模板里、盖住整个模板（不接收鼠标），
///     画一条 2 px 主色线，切换标签时 0.25 秒滑到新标签并改变长度。
///     <para>
///         活动时在所属 TabControl 上设 <see cref="IsActiveProperty" />，TabItem 样式据此不再画自己的下划线；
///         <see cref="IsAnimatedProperty" /> 设为 False 时指示条隐藏，回到每个标签自己画下划线。
///         跟随 <see cref="AnimationAssist.IsEnabled" />：关闭时直接跳到新位置。
///     </para>
///     <para>
///         只画、不参与布局：位置和长度是只影响绘制的依赖属性，动画时不会重新布局。
///         标签位置因窗口缩放、标签增删变化时（LayoutUpdated）直接对齐，不播动画。
///     </para>
/// </summary>
public class TabIndicator : FrameworkElement
{
    private System.Windows.Controls.TabControl? _tabControl;

    private Rect _target = Rect.Empty;

    private bool _pending;

    public TabIndicator()
    {
        IsHitTestVisible = false;
        Focusable = false;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    #region 附加属性（设在 TabControl 上）

    /// <summary>是否使用滑动指示条，设在 TabControl 上，默认 True。False 时由各 TabItem 画自己的下划线。</summary>
    public static readonly DependencyProperty IsAnimatedProperty = DependencyProperty.RegisterAttached(
        "IsAnimated", typeof(bool), typeof(TabIndicator),
        new FrameworkPropertyMetadata(ValueBoxes.TrueBox, FrameworkPropertyMetadataOptions.Inherits, OnIsAnimatedChanged));

    public static void SetIsAnimated(DependencyObject element, bool value) => element.SetValue(IsAnimatedProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsAnimated(DependencyObject element) => (bool) element.GetValue(IsAnimatedProperty);

    private static void OnIsAnimatedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TabIndicator indicator)
        {
            indicator.UpdateActive();
        }
    }

    /// <summary>
    ///     指示条正在工作（由 TabIndicator 设在所属 TabControl 上）：TabItem 样式按“最近的 TabControl”读取，隐藏自己的下划线。
    ///     不可继承：否则标签页里嵌套的 TabControl 也会继承到 True，它的标签就没有选中线了。
    /// </summary>
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.RegisterAttached(
        "IsActive", typeof(bool), typeof(TabIndicator),
        new PropertyMetadata(ValueBoxes.FalseBox));

    public static void SetIsActive(DependencyObject element, bool value) => element.SetValue(IsActiveProperty, ValueBoxes.BooleanBox(value));

    public static bool GetIsActive(DependencyObject element) => (bool) element.GetValue(IsActiveProperty);

    #endregion

    #region 绘制属性

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(TabIndicator),
        new FrameworkPropertyMetadata(default(Brush), FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>指示条颜色（模板里绑定 TabItem 的下划线色 PrimarySolidBrush）。</summary>
    public Brush Fill
    {
        get => (Brush) GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
        nameof(Thickness), typeof(double), typeof(TabIndicator),
        new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>指示条粗细（px），默认 2。</summary>
    public double Thickness
    {
        get => (double) GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    private static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
        "Offset", typeof(double), typeof(TabIndicator),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly DependencyProperty LengthProperty = DependencyProperty.Register(
        "Length", typeof(double), typeof(TabIndicator),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    #endregion

    private bool IsVerticalStrip =>
        _tabControl?.TabStripPlacement is Dock.Left or Dock.Right;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _tabControl = TemplatedParent as System.Windows.Controls.TabControl;
        if (_tabControl == null)
        {
            return;
        }

        _tabControl.SelectionChanged += OnSelectionChanged;
        LayoutUpdated += OnLayoutUpdated;
        UpdateActive();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_tabControl != null)
        {
            _tabControl.SelectionChanged -= OnSelectionChanged;
            _tabControl.ClearValue(IsActiveProperty);
        }

        LayoutUpdated -= OnLayoutUpdated;
        _tabControl = null;
        _target = Rect.Empty;
    }

    private void UpdateActive()
    {
        if (_tabControl == null)
        {
            return;
        }

        var active = GetIsAnimated(this);
        Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        if (active)
        {
            SetIsActive(_tabControl, true);
            _target = Rect.Empty;
            Update(false);
        }
        else
        {
            _tabControl.ClearValue(IsActiveProperty);
        }
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // SelectionChanged 会从页面里的 ComboBox、ListBox 冒泡上来，只处理 TabControl 自己的
        if (!ReferenceEquals(e.OriginalSource, _tabControl) || _pending)
        {
            return;
        }

        // 新选中的标签可能这时还没布局（刚加入、字体变粗），等这一轮布局完再取位置
        _pending = true;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            _pending = false;
            Update(true);
        }), DispatcherPriority.Loaded);
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (!_pending)
        {
            Update(false);
        }
    }

    private void Update(bool animate)
    {
        if (_tabControl == null || Visibility != Visibility.Visible)
        {
            return;
        }

        var rect = GetSelectedRect();
        if (rect.IsEmpty)
        {
            if (!_target.IsEmpty)
            {
                _target = Rect.Empty;
                SetBar(0, 0, false);
            }

            return;
        }

        if (rect == _target)
        {
            return;
        }

        var hadBar = !_target.IsEmpty;
        _target = rect;
        InvalidateVisual();

        var vertical = IsVerticalStrip;
        SetBar(vertical ? rect.Y : rect.X, vertical ? rect.Height : rect.Width, animate && hadBar);
    }

    private Rect GetSelectedRect()
    {
        if (_tabControl!.SelectedItem == null
            || _tabControl.ItemContainerGenerator.ContainerFromItem(_tabControl.SelectedItem) is not System.Windows.Controls.TabItem item
            || !item.IsVisible
            || item.ActualWidth <= 0
            || !IsAncestorOf(this, item))
        {
            return Rect.Empty;
        }

        try
        {
            return item.TransformToVisual(this).TransformBounds(new Rect(item.RenderSize));
        }
        catch (InvalidOperationException)
        {
            return Rect.Empty;
        }
    }

    /// <summary>两者在同一棵可视树里（TabItem 在 TabControl 模板中、指示条也是）才能换算坐标。</summary>
    private static bool IsAncestorOf(Visual indicator, Visual item) =>
        PresentationSource.FromVisual(indicator) is { } a && ReferenceEquals(a, PresentationSource.FromVisual(item));

    private void SetBar(double offset, double length, bool animate)
    {
        if (!animate || !AnimationAssist.IsEnabled)
        {
            BeginAnimation(OffsetProperty, null);
            BeginAnimation(LengthProperty, null);
            SetValue(OffsetProperty, offset);
            SetValue(LengthProperty, length);
            return;
        }

        var duration = TimeSpan.FromMilliseconds(250);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        // 基础值先写成终点，动画结束后去掉也停在终点
        BeginAnimation(OffsetProperty, new DoubleAnimation(offset, duration) { EasingFunction = ease }, HandoffBehavior.SnapshotAndReplace);
        BeginAnimation(LengthProperty, new DoubleAnimation(length, duration) { EasingFunction = ease }, HandoffBehavior.SnapshotAndReplace);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var length = (double) GetValue(LengthProperty);
        if (Fill == null || length <= 0 || _target.IsEmpty || _tabControl == null)
        {
            return;
        }

        var offset = (double) GetValue(OffsetProperty);
        var t = Thickness;
        var rect = _tabControl.TabStripPlacement switch
        {
            Dock.Left => new Rect(_target.Right - t, offset, t, length),
            Dock.Right => new Rect(_target.Left, offset, t, length),
            Dock.Bottom => new Rect(offset, _target.Top, length, t),
            _ => new Rect(offset, _target.Bottom - t, length, t)
        };
        drawingContext.DrawRectangle(Fill, null, rect);
    }
}
