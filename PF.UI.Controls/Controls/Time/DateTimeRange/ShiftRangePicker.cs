using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using PF.UI.Shared.Data;

namespace PF.UI.Controls
{
    /// <summary>
    ///     按日期和班次选时间区间（DateTimeSelector 的 Shift 模式用）：
    ///     上面 7 天日期条（可翻页），点一天选一天，再点另一天选出连续几天；中间是班次按钮（含“全天”），
    ///     点一个班选一个，再点相邻的班连成一段；下面是时间轴，两端拖动微调，5 分钟一档，松手时生效。
    ///     结果一次写进 <see cref="Range" />。
    /// </summary>
    [TemplatePart(Name = ElementTimeline, Type = typeof(RangeSlider))]
    public class ShiftRangePicker : Control
    {
        private const string ElementTimeline = "PART_Timeline";

        public static readonly RoutedCommand SelectDayCommand = new(nameof(SelectDayCommand), typeof(ShiftRangePicker));
        public static readonly RoutedCommand SelectShiftCommand = new(nameof(SelectShiftCommand), typeof(ShiftRangePicker));
        public static readonly RoutedCommand PreviousWeekCommand = new(nameof(PreviousWeekCommand), typeof(ShiftRangePicker));
        public static readonly RoutedCommand NextWeekCommand = new(nameof(NextWeekCommand), typeof(ShiftRangePicker));
        public static readonly RoutedCommand TodayCommand = new(nameof(TodayCommand), typeof(ShiftRangePicker));

        private RangeSlider _timeline;
        private DateTime _firstDay = DateTime.Today, _lastDay = DateTime.Today;
        private DateTime? _dayAnchor;
        private int _firstShift = -1, _lastShift = -1; // -1：全天
        private int? _shiftAnchor;
        private bool _updating;
        private bool _dragging;
        private INotifyCollectionChanged _observedShifts;

        static ShiftRangePicker()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ShiftRangePicker), new FrameworkPropertyMetadata(typeof(ShiftRangePicker)));
        }

        public ShiftRangePicker()
        {
            SetValue(DaysPropertyKey, new ObservableCollection<ShiftPickerDay>());
            SetValue(ShiftItemsPropertyKey, new ObservableCollection<ShiftPickerShift>());
            CommandBindings.Add(new CommandBinding(SelectDayCommand, (_, e) =>
            {
                if (e.Parameter is ShiftPickerDay day) SelectDay(day.Date);
            }));
            CommandBindings.Add(new CommandBinding(SelectShiftCommand, (_, e) =>
            {
                if (e.Parameter is ShiftPickerShift shift) SelectShift(shift.Index);
            }));
            CommandBindings.Add(new CommandBinding(PreviousWeekCommand, (_, _) => SetCurrentValue(StripEndProperty, StripEnd.AddDays(-7))));
            CommandBindings.Add(new CommandBinding(NextWeekCommand, (_, _) => SetCurrentValue(StripEndProperty, StripEnd.AddDays(7))));
            CommandBindings.Add(new CommandBinding(TodayCommand, (_, _) => SetCurrentValue(StripEndProperty, DateTime.Today)));

            AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler((_, _) => _dragging = true));
            AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((_, _) =>
            {
                _dragging = false;
                ApplyTimeline();
            }));
            Unloaded += (_, _) => ObserveShifts(null);
            Loaded += (_, _) => ObserveShifts(Shifts as INotifyCollectionChanged);

        // 属性默认值在程序启动时就定死了，跨零点后新打开的要用当天
        SetCurrentValue(StripEndProperty, DateTime.Today);

            RebuildDays();
            RebuildShifts();
        }

        #region 属性

        /// <summary>选出的区间（一次写入起止）。</summary>
        public static readonly DependencyProperty RangeProperty = DependencyProperty.Register(
            nameof(Range), typeof(TimeRange), typeof(ShiftRangePicker),
            new FrameworkPropertyMetadata(default(TimeRange), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnRangeChanged));

        public TimeRange Range
        {
            get => (TimeRange) GetValue(RangeProperty);
            set => SetValue(RangeProperty, value);
        }

        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var p = (ShiftRangePicker) d;
            if (p._updating) return;

            // 外面改了区间：按它推回日期和班次
            var range = (TimeRange) e.NewValue;
            if (range.Start == default) return;
            p._dayAnchor = null;
            p._shiftAnchor = null;
            p.MatchRange(range);
            if (p._lastDay > p.StripEnd || p._lastDay <= p.StripEnd.AddDays(-7)) p.SetCurrentValue(StripEndProperty, p._lastDay < DateTime.Today ? p._lastDay : DateTime.Today);
            p.UpdateFlags();
            p.UpdateTimeline(range);
        }

        /// <summary>班次（一般绑 DateTimeSelector.EffectiveShifts）。</summary>
        public static readonly DependencyProperty ShiftsProperty = DependencyProperty.Register(
            nameof(Shifts), typeof(IEnumerable), typeof(ShiftRangePicker), new PropertyMetadata(null, (d, e) =>
            {
                var p = (ShiftRangePicker) d;
                if (p.IsLoaded) p.ObserveShifts(e.NewValue as INotifyCollectionChanged);
                p.RebuildShifts();
            }));

        public IEnumerable Shifts
        {
            get => (IEnumerable) GetValue(ShiftsProperty);
            set => SetValue(ShiftsProperty, value);
        }

        private void ObserveShifts(INotifyCollectionChanged source)
        {
            if (_observedShifts != null) _observedShifts.CollectionChanged -= Shifts_CollectionChanged;
            _observedShifts = source;
            if (_observedShifts != null) _observedShifts.CollectionChanged += Shifts_CollectionChanged;
        }

        private void Shifts_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e) => RebuildShifts();

        /// <summary>日期条的最后一天，默认今天。</summary>
        public static readonly DependencyProperty StripEndProperty = DependencyProperty.Register(
            nameof(StripEnd), typeof(DateTime), typeof(ShiftRangePicker),
            new PropertyMetadata(DateTime.Today, (d, _) => ((ShiftRangePicker) d).RebuildDays(), (_, v) => ((DateTime) v).Date));

        public DateTime StripEnd
        {
            get => (DateTime) GetValue(StripEndProperty);
            set => SetValue(StripEndProperty, value);
        }

        /// <summary>时间轴一档多少分钟，默认 5。</summary>
        public static readonly DependencyProperty StepMinutesProperty = DependencyProperty.Register(
            nameof(StepMinutes), typeof(int), typeof(ShiftRangePicker), new PropertyMetadata(5));

        public int StepMinutes
        {
            get => (int) GetValue(StepMinutesProperty);
            set => SetValue(StepMinutesProperty, value);
        }

        private static readonly DependencyPropertyKey DaysPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(Days), typeof(ObservableCollection<ShiftPickerDay>), typeof(ShiftRangePicker), new PropertyMetadata(null));

        public static readonly DependencyProperty DaysProperty = DaysPropertyKey.DependencyProperty;

        /// <summary>日期条的 7 天（模板绑定用）。</summary>
        public ObservableCollection<ShiftPickerDay> Days => (ObservableCollection<ShiftPickerDay>) GetValue(DaysProperty);

        private static readonly DependencyPropertyKey ShiftItemsPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(ShiftItems), typeof(ObservableCollection<ShiftPickerShift>), typeof(ShiftRangePicker), new PropertyMetadata(null));

        public static readonly DependencyProperty ShiftItemsProperty = ShiftItemsPropertyKey.DependencyProperty;

        /// <summary>班次按钮（第一个是“全天”，模板绑定用）。</summary>
        public ObservableCollection<ShiftPickerShift> ShiftItems => (ObservableCollection<ShiftPickerShift>) GetValue(ShiftItemsProperty);

        private static readonly DependencyPropertyKey HasShiftsPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(HasShifts), typeof(bool), typeof(ShiftRangePicker), new PropertyMetadata(ValueBoxes.FalseBox));

        /// <summary>是否配了班次；没配时只有“全天”，模板显示配置提示。</summary>
        public static readonly DependencyProperty HasShiftsProperty = HasShiftsPropertyKey.DependencyProperty;

        public bool HasShifts => (bool) GetValue(HasShiftsProperty);

        private static readonly DependencyPropertyKey AxisStartPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(AxisStart), typeof(DateTime), typeof(ShiftRangePicker), new PropertyMetadata(DateTime.Today));

        /// <summary>时间轴的起点。</summary>
        public static readonly DependencyProperty AxisStartProperty = AxisStartPropertyKey.DependencyProperty;

        public DateTime AxisStart => (DateTime) GetValue(AxisStartProperty);

        private static readonly DependencyPropertyKey AxisMinutesPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(AxisMinutes), typeof(double), typeof(ShiftRangePicker), new PropertyMetadata(1440.0));

        /// <summary>时间轴一共多少分钟（模板里时间轴的 Maximum）。</summary>
        public static readonly DependencyProperty AxisMinutesProperty = AxisMinutesPropertyKey.DependencyProperty;

        public double AxisMinutes => (double) GetValue(AxisMinutesProperty);

        private static readonly DependencyPropertyKey AxisEndTextPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(AxisEndText), typeof(string), typeof(ShiftRangePicker), new PropertyMetadata(null));

        /// <summary>时间轴两端的文字（例如 12-21 00:00、12-22 08:00），模板显示在轴下面。</summary>
        public static readonly DependencyProperty AxisEndTextProperty = AxisEndTextPropertyKey.DependencyProperty;

        public string AxisEndText => (string) GetValue(AxisEndTextProperty);

        private static readonly DependencyPropertyKey AxisStartTextPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(AxisStartText), typeof(string), typeof(ShiftRangePicker), new PropertyMetadata(null));

        public static readonly DependencyProperty AxisStartTextProperty = AxisStartTextPropertyKey.DependencyProperty;

        public string AxisStartText => (string) GetValue(AxisStartTextProperty);

        private static readonly DependencyPropertyKey SummaryPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(Summary), typeof(string), typeof(ShiftRangePicker), new PropertyMetadata(null));

        /// <summary>当前选择的文字（例如 12-21 20:00 → 12-22 07:59）。</summary>
        public static readonly DependencyProperty SummaryProperty = SummaryPropertyKey.DependencyProperty;

        public string Summary => (string) GetValue(SummaryProperty);

        #endregion

        #region 生成

        private List<ShiftDefinition> SortedShifts() =>
            (Shifts?.OfType<ShiftDefinition>() ?? Enumerable.Empty<ShiftDefinition>()).OrderBy(s => s.Start).ToList();

        private void RebuildDays()
        {
            var days = Days;
            if (days == null) return;
            days.Clear();
            var culture = CultureInfo.CurrentUICulture;
            for (var i = 6; i >= 0; i--)
            {
                var date = StripEnd.AddDays(-i);
                days.Add(new ShiftPickerDay(date, date.ToString("MM-dd", culture), culture.DateTimeFormat.GetShortestDayName(date.DayOfWeek)));
            }

            UpdateFlags();
        }

        private void RebuildShifts()
        {
            var items = ShiftItems;
            if (items == null) return;
            items.Clear();
            items.Add(new ShiftPickerShift(-1, null));
            var shifts = SortedShifts();
            for (var i = 0; i < shifts.Count; i++) items.Add(new ShiftPickerShift(i, shifts[i]));
            SetValue(HasShiftsPropertyKey, ValueBoxes.BooleanBox(shifts.Count > 0));
            if (_firstShift >= shifts.Count || _lastShift >= shifts.Count) _firstShift = _lastShift = -1;
            UpdateFlags();
        }

        private void UpdateFlags()
        {
            if (Days != null)
            {
                foreach (var day in Days)
                {
                    day.IsSelected = day.Date >= _firstDay && day.Date <= _lastDay;
                    day.IsAnchor = _dayAnchor == day.Date;
                    day.IsToday = day.Date == DateTime.Today;
                }
            }

            if (ShiftItems != null)
            {
                foreach (var item in ShiftItems)
                {
                    item.IsSelected = item.Index == -1 ? _firstShift == -1 : _firstShift >= 0 && item.Index >= _firstShift && item.Index <= _lastShift;
                }
            }
        }

        #endregion

        #region 选择

        private void SelectDay(DateTime date)
        {
            date = date.Date;
            if (_dayAnchor is { } anchor && anchor != date)
            {
                _firstDay = anchor < date ? anchor : date;
                _lastDay = anchor < date ? date : anchor;
                _dayAnchor = null;
            }
            else
            {
                _firstDay = _lastDay = date;
                _dayAnchor = date;
            }

            Push();
        }

        private void SelectShift(int index)
        {
            if (index < 0)
            {
                _firstShift = _lastShift = -1;
                _shiftAnchor = null;
            }
            else if (_shiftAnchor is { } anchor && anchor != index && Math.Abs(anchor - index) >= 1)
            {
                _firstShift = Math.Min(anchor, index);
                _lastShift = Math.Max(anchor, index);
                _shiftAnchor = null;
            }
            else
            {
                _firstShift = _lastShift = index;
                _shiftAnchor = index;
            }

            Push();
        }

        private TimeRange Compute()
        {
            var shifts = SortedShifts();
            if (_firstShift < 0 || _firstShift >= shifts.Count)
            {
                return TimeRange.Days(_firstDay, _lastDay);
            }

            var start = shifts[_firstShift].GetRange(_firstDay).Start;
            var end = shifts[_lastShift].GetRange(_lastDay).End;
            return new TimeRange(start, end);
        }

        private void Push()
        {
            UpdateFlags();
            var range = Compute();
            UpdateTimeline(range);
            SetRange(range);
        }

        private void SetRange(TimeRange range)
        {
            _updating = true;
            try
            {
                SetCurrentValue(RangeProperty, range);
            }
            finally
            {
                _updating = false;
            }

            UpdateSummary(range);
        }

        /// <summary>外面给的区间：找出对应的日期和班次（对不上班次时算“全天”，时间轴显示实际起止）。</summary>
        private void MatchRange(TimeRange range)
        {
            var shifts = SortedShifts();
            for (var a = 0; a < shifts.Count; a++)
            {
                for (var b = a; b < shifts.Count; b++)
                {
                    foreach (var startDay in new[] { range.Start.Date, range.Start.Date.AddDays(-1) })
                    {
                        if (shifts[a].GetRange(startDay).Start != range.Start) continue;
                        foreach (var endDay in new[] { range.End.Date, range.End.Date.AddDays(-1) })
                        {
                            if (endDay < startDay || shifts[b].GetRange(endDay).End != range.End) continue;
                            _firstDay = startDay;
                            _lastDay = endDay;
                            _firstShift = a;
                            _lastShift = b;
                            UpdateSummary(range);
                            return;
                        }
                    }
                }
            }

            _firstDay = range.Start.Date;
            _lastDay = range.End.Date < range.Start.Date ? range.Start.Date : range.End.Date;
            _firstShift = _lastShift = -1;
            UpdateSummary(range);
        }

        private void UpdateSummary(TimeRange range)
        {
            SetValue(SummaryPropertyKey, $"{range.Start:MM-dd HH:mm} → {range.End:MM-dd HH:mm}");
        }

        #endregion

        #region 时间轴

        public override void OnApplyTemplate()
        {
            if (_timeline != null) _timeline.ValueChanged -= Timeline_ValueChanged;
            base.OnApplyTemplate();
            _timeline = GetTemplateChild(ElementTimeline) as RangeSlider;
            if (_timeline != null) _timeline.ValueChanged += Timeline_ValueChanged;
            UpdateTimeline(Range.Start == default ? Compute() : Range);
        }

        private void UpdateTimeline(TimeRange range)
        {
            // 轴从第一天 0 点到最后一天结束（跨午夜的班多出来的部分也算进去），按整点取整
            var axisStart = _firstDay;
            var axisEnd = _lastDay.AddDays(1);
            if (range.End.AddSeconds(1) > axisEnd) axisEnd = new DateTime(range.End.Year, range.End.Month, range.End.Day, range.End.Hour, 0, 0).AddHours(1);
            if (range.Start < axisStart) axisStart = range.Start.Date;
            var minutes = (axisEnd - axisStart).TotalMinutes;
            SetValue(AxisStartPropertyKey, axisStart);
            SetValue(AxisMinutesPropertyKey, minutes);
            SetValue(AxisStartTextPropertyKey, axisStart.ToString("MM-dd HH:mm", CultureInfo.CurrentCulture));
            SetValue(AxisEndTextPropertyKey, axisEnd.ToString("MM-dd HH:mm", CultureInfo.CurrentCulture));

            if (_timeline == null) return;
            _updating = true;
            try
            {
                _timeline.SetCurrentValue(TwoWayRangeBase.MinimumProperty, 0.0);
                _timeline.SetCurrentValue(TwoWayRangeBase.MaximumProperty, minutes);
                _timeline.SetCurrentValue(TwoWayRangeBase.ValueStartProperty, Math.Max(0, (range.Start - axisStart).TotalMinutes));
                _timeline.SetCurrentValue(TwoWayRangeBase.ValueEndProperty, Math.Min(minutes, (range.End.AddSeconds(1) - axisStart).TotalMinutes));
            }
            finally
            {
                _updating = false;
            }
        }

        private void Timeline_ValueChanged(object sender, RoutedPropertyChangedEventArgs<DoubleRange> e)
        {
            if (_updating) return;
            var preview = TimelineRange();
            UpdateSummary(preview);

            // 拖动中只更新文字，松手时才生效；键盘调整直接生效
            if (!_dragging) ApplyTimeline();
        }

        private TimeRange TimelineRange()
        {
            var step = Math.Max(1, StepMinutes);
            double Snap(double v) => Math.Round(v / step) * step;
            var start = AxisStart.AddMinutes(Snap(_timeline.ValueStart));
            var end = AxisStart.AddMinutes(Snap(_timeline.ValueEnd)).AddSeconds(-1);
            if (end < start) end = start;
            return new TimeRange(start, end);
        }

        private void ApplyTimeline()
        {
            if (_timeline == null) return;
            var range = TimelineRange();
            if (range.Equals(Range)) return;
            SetRange(range);
        }

        #endregion
    }

    /// <summary>日期条里的一天。</summary>
    public class ShiftPickerDay : ShiftPickerItemBase
    {
        private bool _isAnchor, _isToday;

        public ShiftPickerDay(DateTime date, string label, string weekday)
        {
            Date = date;
            Label = label;
            Weekday = weekday;
        }

        public DateTime Date { get; }

        public string Label { get; }

        public string Weekday { get; }

        /// <summary>点了第一天、等第二天。</summary>
        public bool IsAnchor { get => _isAnchor; set => Set(ref _isAnchor, value); }

        public bool IsToday { get => _isToday; set => Set(ref _isToday, value); }
    }

    /// <summary>班次按钮。Definition 为 null 时是“全天”。</summary>
    public class ShiftPickerShift : ShiftPickerItemBase
    {
        public ShiftPickerShift(int index, ShiftDefinition definition)
        {
            Index = index;
            Definition = definition;
        }

        public int Index { get; }

        public ShiftDefinition Definition { get; }

        public bool IsAllDay => Definition == null;

        public string Name => Definition?.Name ?? Definition?.Key;

        public string TimeText => Definition == null ? "00:00 – 24:00" : $"{Definition.Start:hh\\:mm} – {Definition.End:hh\\:mm}";
    }

    public abstract class ShiftPickerItemBase : INotifyPropertyChanged
    {
        private bool _isSelected;

        public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value); }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void Set(ref bool field, bool value, [CallerMemberName] string name = null)
        {
            if (field == value) return;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
