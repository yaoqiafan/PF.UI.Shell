using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace PF.UI.Controls
{
    /// <summary>DateTimeSelector 的外观模式（3.0 新增）。</summary>
    public enum DateTimeSelectorMode
    {
        /// <summary>方案 B：开始、结束两行输入框（默认；3.0 第 1 步仍是旧模板，第 2 步换新外观）。</summary>
        Split,

        /// <summary>方案 A：一个区间框 + 双月区间日历。</summary>
        Range,

        /// <summary>方案 D：工具栏里的紧凑胶囊，点开选快捷区间或自定义。</summary>
        Compact,

        /// <summary>方案 C：日期条 + 班次 + 时间轴（后续版本提供模板，暂按 Split 显示）。</summary>
        Shift,

        /// <summary>方案 E：触摸滚轮（后续版本提供模板，暂按 Split 显示）。</summary>
        Touch
    }

    /// <summary>修改何时生效。</summary>
    public enum TimeRangeCommitMode
    {
        /// <summary>按模式：Split、Shift 立即生效，Range、Compact、Touch 在弹层里点“确定”才生效。</summary>
        Auto,

        /// <summary>改完立即生效。</summary>
        Immediate,

        /// <summary>弹层里改动点“确定”才生效；弹层外（输入框里直接键入）仍立即生效。</summary>
        OnConfirm
    }

    /// <summary>区间变化的来源。</summary>
    public enum TimeRangeChangeSource
    {
        /// <summary>代码或绑定直接设置 StartTime / EndTime。</summary>
        Code,

        /// <summary>点了快捷区间。</summary>
        Preset,

        /// <summary>在日历或弹层里选的。</summary>
        Calendar,

        /// <summary>在输入框里键入的。</summary>
        Typed,

        /// <summary>按班次选的。</summary>
        Shift
    }

    /// <summary>一段时间。</summary>
    public readonly struct TimeRange : IEquatable<TimeRange>
    {
        public TimeRange(DateTime start, DateTime end)
        {
            Start = start;
            End = end;
        }

        public DateTime Start { get; }

        public DateTime End { get; }

        public TimeSpan Duration => End - Start;

        /// <summary>从某天 00:00:00 到另一天 23:59:59。</summary>
        public static TimeRange Days(DateTime firstDay, DateTime lastDay) =>
            new(firstDay.Date, lastDay.Date.AddDays(1).AddSeconds(-1));

        public bool Equals(TimeRange other) => Start == other.Start && End == other.End;

        public override bool Equals(object obj) => obj is TimeRange other && Equals(other);

        public override int GetHashCode() => (Start.GetHashCode() * 397) ^ End.GetHashCode();

        public override string ToString() => $"{Start:yyyy-MM-dd HH:mm:ss} ~ {End:yyyy-MM-dd HH:mm:ss}";
    }

    /// <summary>
    ///     班次。<see cref="End" /> 小于或等于 <see cref="Start" /> 表示跨午夜（例如夜班 20:00～次日 08:00），
    ///     跨午夜的班算在开始那天。
    /// </summary>
    public class ShiftDefinition
    {
        public ShiftDefinition()
        {
        }

        public ShiftDefinition(string key, string name, TimeSpan start, TimeSpan end)
        {
            Key = key;
            Name = name;
            Start = start;
            End = end;
        }

        public string Key { get; set; }

        public string Name { get; set; }

        /// <summary>开始时刻（当天 0 点起）。</summary>
        public TimeSpan Start { get; set; }

        /// <summary>结束时刻；小于或等于开始时刻表示到次日。</summary>
        public TimeSpan End { get; set; }

        public bool CrossesMidnight => End <= Start;

        /// <summary>这个班在某天（班次的归属日）的起止。结束取上一秒（例如 08:00 结束的班到 07:59:59）。</summary>
        public TimeRange GetRange(DateTime day)
        {
            var start = day.Date + Start;
            var end = (CrossesMidnight ? day.Date.AddDays(1) : day.Date) + End;
            return new TimeRange(start, end.AddSeconds(-1));
        }

        /// <summary>某一时刻所在的这个班（按归属日），不在班内返回 null。</summary>
        public TimeRange? Find(DateTime moment)
        {
            foreach (var day in new[] { moment.Date, moment.Date.AddDays(-1) })
            {
                var range = GetRange(day);
                if (moment >= range.Start && moment <= range.End)
                {
                    return range;
                }
            }

            return null;
        }

        public override string ToString() => Name ?? Key;
    }

    /// <summary>计算快捷区间时可用的信息。</summary>
    public class TimeRangePresetContext
    {
        public TimeRangePresetContext(DateTime now, IReadOnlyList<ShiftDefinition> shifts, DayOfWeek firstDayOfWeek)
        {
            Now = now;
            Shifts = shifts ?? Array.Empty<ShiftDefinition>();
            FirstDayOfWeek = firstDayOfWeek;
        }

        public DateTime Now { get; }

        public IReadOnlyList<ShiftDefinition> Shifts { get; }

        public DayOfWeek FirstDayOfWeek { get; }
    }

    /// <summary>
    ///     快捷区间。点了以后按当前时间算出具体起止并记下（不会随时间自动变化，需要时调用 DateTimeSelector.RefreshPreset）。
    ///     显示的名字：<see cref="Name" />；没设时按 <see cref="NameKey" /> 取语言资源。
    /// </summary>
    public class TimeRangePreset : INotifyPropertyChanged
    {
        private readonly Func<TimeRangePresetContext, TimeRange?> _calculate;
        private string _name;
        private bool _showInBar = true;

        public TimeRangePreset(string key, Func<TimeRangePresetContext, TimeRange?> calculate)
        {
            Key = key ?? throw new ArgumentNullException(nameof(key));
            _calculate = calculate ?? throw new ArgumentNullException(nameof(calculate));
        }

        public string Key { get; }

        /// <summary>语言资源键（内置区间用，如 Lang.Today）。</summary>
        public string NameKey { get; set; }

        /// <summary>显示的名字，设了就不再按 NameKey 取资源。</summary>
        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        }

        /// <summary>是否显示在输入框旁边的快捷按钮条里（弹层里的列表总是全部显示）。</summary>
        public bool ShowInBar
        {
            get => _showInBar;
            set
            {
                if (_showInBar == value) return;
                _showInBar = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowInBar)));
            }
        }

        /// <summary>是否需要班次配置（本班、上一班）；没配班次时不显示。</summary>
        public bool RequiresShifts { get; set; }

        /// <summary>按当前时间算出起止；算不出（例如没配班次）返回 null。</summary>
        public virtual TimeRange? Calculate(TimeRangePresetContext context) => _calculate(context);

        public event PropertyChangedEventHandler PropertyChanged;

        public override string ToString() => Name ?? Key;

        #region 内置区间

        public const string TodayKey = "Today";
        public const string YesterdayKey = "Yesterday";
        public const string Last7DaysKey = "Last7Days";
        public const string Last30DaysKey = "Last30Days";
        public const string Last3MonthsKey = "Last3Months";
        public const string ThisMonthKey = "ThisMonth";
        public const string PreviousMonthKey = "PreviousMonth";
        public const string CurrentShiftKey = "CurrentShift";
        public const string PreviousShiftKey = "PreviousShift";

        private static DateTime EndOfToday(DateTime now) => now.Date.AddDays(1).AddSeconds(-1);

        /// <summary>今天 00:00:00～23:59:59（旧版“当天”）。</summary>
        public static TimeRangePreset Today() =>
            new(TodayKey, c => TimeRange.Days(c.Now, c.Now)) { NameKey = "Lang.Today" };

        public static TimeRangePreset Yesterday() =>
            new(YesterdayKey, c => TimeRange.Days(c.Now.AddDays(-1), c.Now.AddDays(-1))) { NameKey = "Lang.Yesterday", ShowInBar = false };

        /// <summary>今天 23:59:59 往前 7 天（旧版“近一周”，算法不变）。</summary>
        public static TimeRangePreset Last7Days() =>
            new(Last7DaysKey, c =>
            {
                var end = EndOfToday(c.Now);
                return new TimeRange(end.AddDays(-7).AddSeconds(1), end);
            }) { NameKey = "Lang.LastWeek" };

        /// <summary>今天 23:59:59 往前 30 天（旧版“近一月”，算法不变）。</summary>
        public static TimeRangePreset Last30Days() =>
            new(Last30DaysKey, c =>
            {
                var end = EndOfToday(c.Now);
                return new TimeRange(end.AddDays(-30).AddSeconds(1), end);
            }) { NameKey = "Lang.LastMonth" };

        public static TimeRangePreset Last3Months() =>
            new(Last3MonthsKey, c =>
            {
                var end = EndOfToday(c.Now);
                return new TimeRange(end.AddMonths(-3).AddSeconds(1), end);
            }) { NameKey = "Lang.Last3Months" };

        /// <summary>本月 1 日到今天结束。</summary>
        public static TimeRangePreset ThisMonth() =>
            new(ThisMonthKey, c => TimeRange.Days(new DateTime(c.Now.Year, c.Now.Month, 1), c.Now)) { NameKey = "Lang.ThisMonth", ShowInBar = false };

        /// <summary>上个自然月整月。</summary>
        public static TimeRangePreset PreviousMonth() =>
            new(PreviousMonthKey, c =>
            {
                var first = new DateTime(c.Now.Year, c.Now.Month, 1).AddMonths(-1);
                return TimeRange.Days(first, first.AddMonths(1).AddDays(-1));
            }) { NameKey = "Lang.PreviousMonth", ShowInBar = false };

        /// <summary>现在所在的班。</summary>
        public static TimeRangePreset CurrentShift() =>
            new(CurrentShiftKey, c => FindShift(c, c.Now)) { NameKey = "Lang.CurrentShift", ShowInBar = false, RequiresShifts = true };

        /// <summary>现在所在班的上一个班。</summary>
        public static TimeRangePreset PreviousShift() =>
            new(PreviousShiftKey, c =>
            {
                var current = FindShift(c, c.Now);
                return current == null ? null : FindShift(c, current.Value.Start.AddSeconds(-1));
            }) { NameKey = "Lang.PreviousShift", ShowInBar = false, RequiresShifts = true };

        private static TimeRange? FindShift(TimeRangePresetContext context, DateTime moment) =>
            context.Shifts.Select(s => s.Find(moment)).FirstOrDefault(r => r != null);

        /// <summary>默认的快捷区间：今天、昨天、近 7 天、近 30 天、近 3 个月、本月、上月、本班、上一班。</summary>
        public static IEnumerable<TimeRangePreset> CreateDefaults() => new[]
        {
            Today(), Yesterday(), Last7Days(), Last30Days(), Last3Months(), ThisMonth(), PreviousMonth(), CurrentShift(), PreviousShift()
        };

        #endregion
    }

    /// <summary>区间变化事件参数。3.0 起增加了旧值、来源和快捷区间，原有的 StartTime / EndTime 不变。</summary>
    public class TimeRangeChangedEventArgs : EventArgs
    {
        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public DateTime OldStartTime { get; set; }

        public DateTime OldEndTime { get; set; }

        /// <summary>点快捷区间时为该区间，否则为 null。</summary>
        public TimeRangePreset Preset { get; set; }

        public TimeRangeChangeSource Source { get; set; }
    }
}
