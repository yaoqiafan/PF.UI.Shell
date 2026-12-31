using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

// 时间控件弹层里的液态玻璃选中块。标准质感下都隐藏，由各项自己画选中，外观与没有它们时一样

/// <summary>日历（DatePicker、DateTimePicker 的弹层）里选中的那一天，放在 CalendarItem 的模板里。只支持单选。</summary>
public class CalendarDayIndicator : SlidingIndicator
{
    private Calendar? _calendar;

    protected override bool IsLiquidOnly => true;

    protected override bool SupportsLiquid(FrameworkElement host) => _calendar?.SelectionMode == CalendarSelectionMode.SingleDate;

    protected override void Attach(FrameworkElement host)
    {
        _calendar = VisualHelper.GetParent<Calendar>(host);
        if (_calendar != null)
        {
            _calendar.SelectedDatesChanged += OnSelectedDatesChanged;
            _calendar.DisplayDateChanged += OnDisplayDateChanged;
            _calendar.DisplayModeChanged += OnDisplayModeChanged;
        }
    }

    protected override void Detach(FrameworkElement host)
    {
        if (_calendar != null)
        {
            _calendar.SelectedDatesChanged -= OnSelectedDatesChanged;
            _calendar.DisplayDateChanged -= OnDisplayDateChanged;
            _calendar.DisplayModeChanged -= OnDisplayModeChanged;
            _calendar = null;
        }
    }

    private void OnSelectedDatesChanged(object? sender, SelectionChangedEventArgs e) => RequestUpdate();

    // 翻月时格子不变、里面的日期全换了，直接对齐
    private void OnDisplayDateChanged(object? sender, CalendarDateChangedEventArgs e) => RequestUpdate(false);

    private void OnDisplayModeChanged(object? sender, CalendarModeChangedEventArgs e) => RequestUpdate(false);

    protected override FrameworkElement? FindSelected(FrameworkElement host) =>
        (Backdrop as Panel)?.Children.OfType<CalendarDayButton>().FirstOrDefault(day => day is { IsSelected: true, IsVisible: true });

    protected override Rect GetShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        radius = new CornerRadius(Math.Min(b.Width, b.Height) / 2);
        return b;
    }

    private protected override LiquidLook GetLiquidLook(double motion) => GetCapsuleLook();

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius)
    {
    }
}

/// <summary>指针时钟里选中的小时，或者下面的上午 / 下午，放在 Clock 的模板里：<see cref="SlidingIndicator.Backdrop" /> 里哪个按钮选中就停在哪个上。</summary>
public class ClockIndicator : SlidingIndicator
{
    protected override bool IsLiquidOnly => true;

    protected override bool SupportsLiquid(FrameworkElement host) => true;

    protected override void Attach(FrameworkElement host) => host.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnChecked));

    protected override void Detach(FrameworkElement host) => host.RemoveHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnChecked));

    private void OnChecked(object sender, RoutedEventArgs e)
    {
        if (Backdrop is Panel panel && e.OriginalSource is UIElement button && panel.Children.Contains(button))
        {
            RequestUpdate();
        }
    }

    protected override FrameworkElement? FindSelected(FrameworkElement host) =>
        (Backdrop as Panel)?.Children.OfType<RadioButton>().FirstOrDefault(button => button.IsChecked == true);

    protected override Rect GetShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        radius = new CornerRadius(Math.Min(b.Width, b.Height) / 2);
        return b;
    }

    private protected override LiquidLook GetLiquidLook(double motion) => GetCapsuleLook();

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius)
    {
    }
}

/// <summary>
///     区间日历的一端，放在 RangeCalendar 的模板里，开始、结束各一个。
///     点了开始日后两个叠在一起，点结束日时从开始日里分出来一个。
/// </summary>
public class RangeCalendarIndicator : SlidingIndicator
{
    /// <summary>结束那一端；默认 False，是开始那一端。</summary>
    public bool IsEnd { get; set; }

    protected override bool IsLiquidOnly => true;

    protected override bool SupportsLiquid(FrameworkElement host) => host is RangeCalendar;

    protected override void Attach(FrameworkElement host)
    {
        if (host is RangeCalendar calendar)
        {
            calendar.EndsChanged += OnEndsChanged;
        }
    }

    protected override void Detach(FrameworkElement host)
    {
        if (host is RangeCalendar calendar)
        {
            calendar.EndsChanged -= OnEndsChanged;
        }
    }

    private void OnEndsChanged(object? sender, bool animate) => RequestUpdate(animate);

    protected override FrameworkElement? FindSelected(FrameworkElement host)
    {
        var (start, end) = ((RangeCalendar) host).Ends;
        return (IsEnd ? end : start) is { } date && Backdrop != null ? Find(Backdrop, date) : null;
    }

    private static Button? Find(DependencyObject parent, DateTime date)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is Button button)
            {
                // 补在前后的邻月日子不算，否则同一天会找到两个
                if (button.DataContext is RangeCalendarDay { IsInMonth: true } day && day.Date == date)
                {
                    return button;
                }
            }
            else if (Find(child, date) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    protected override Rect GetShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        radius = new CornerRadius(9);
        b.Inflate(-2, -1);
        return b;
    }

    private protected override LiquidLook GetLiquidLook(double motion)
    {
        var look = GetCapsuleLook();
        if (IsEnd && motion <= 0 && Host is RangeCalendar { Ends: var (start, end) } && start == end)
        {
            // 两个叠在一起时只留一份投影
            look.Shadow = 0;
        }

        return look;
    }

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius)
    {
    }
}

/// <summary>两个并排按钮之间的切换（触摸时间选择里的“开始 / 结束”）。</summary>
public class PairIndicator : SlidingIndicator
{
    public static readonly DependencyProperty FirstProperty = DependencyProperty.Register(
        nameof(First), typeof(FrameworkElement), typeof(PairIndicator));

    public FrameworkElement? First
    {
        get => (FrameworkElement?) GetValue(FirstProperty);
        set => SetValue(FirstProperty, value);
    }

    public static readonly DependencyProperty SecondProperty = DependencyProperty.Register(
        nameof(Second), typeof(FrameworkElement), typeof(PairIndicator));

    public FrameworkElement? Second
    {
        get => (FrameworkElement?) GetValue(SecondProperty);
        set => SetValue(SecondProperty, value);
    }

    public static readonly DependencyProperty IsSecondProperty = DependencyProperty.Register(
        nameof(IsSecond), typeof(bool), typeof(PairIndicator),
        new PropertyMetadata(ValueBoxes.FalseBox, (d, _) => ((PairIndicator) d).RequestUpdate()));

    /// <summary>停在第二个上。</summary>
    public bool IsSecond
    {
        get => (bool) GetValue(IsSecondProperty);
        set => SetValue(IsSecondProperty, ValueBoxes.BooleanBox(value));
    }

    protected override bool IsLiquidOnly => true;

    protected override bool SupportsLiquid(FrameworkElement host) => true;

    protected override void Attach(FrameworkElement host)
    {
    }

    protected override void Detach(FrameworkElement host)
    {
    }

    protected override FrameworkElement? FindSelected(FrameworkElement host) => IsSecond ? Second : First;

    protected override Rect GetShape(FrameworkElement item, Rect b, out CornerRadius radius)
    {
        radius = new CornerRadius(8);
        return b;
    }

    private protected override LiquidLook GetLiquidLook(double motion) => GetCapsuleLook();

    protected override void Draw(DrawingContext drawingContext, Rect shape, CornerRadius radius)
    {
    }
}
