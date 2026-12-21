using System.Windows;

namespace PF.UI.Controls;

/// <summary>
///     日历 + 列表时钟。3.0 起是 <see cref="CalendarWithClock"/> 的薄壳：ClockMode 默认 List，
///     使用原来的 CalendarWithListClock 样式。新代码可直接用 CalendarWithClock 并设 ClockMode="List"。
/// </summary>
public class CalendarWithListClock : CalendarWithClock
{
    static CalendarWithListClock()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(CalendarWithListClock), new FrameworkPropertyMetadata(typeof(CalendarWithListClock)));
        ClockModeProperty.OverrideMetadata(typeof(CalendarWithListClock), new PropertyMetadata(CalendarClockMode.List));
    }
}
