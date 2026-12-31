using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PF.UI.Shared.Data;

namespace PF.UI.Controls
{
    /// <summary>
    ///     区间日历：一次显示几个月（默认 2），点开始日、再点结束日选出一段，可以跨任意多个月。
    ///     <list type="bullet">
    ///         <item>点了开始日后翻页，开始日一直记着；鼠标悬停时从开始日到悬停日整段预览高亮，翻过去的月份也算。</item>
    ///         <item>点月份标题切到 12 个月的格子，一次跳到目标月。</item>
    ///         <item>键盘：方向键移动、PageUp / PageDown 翻月、Ctrl+PageUp / PageDown 翻年、Home / End 到月初月末、Enter 选择、Esc 取消。</item>
    ///     </list>
    ///     只改日期，时分秒保留原来的（没有原值时开始取 00:00:00、结束取 23:59:59）。
    /// </summary>
    public class RangeCalendar : Control
    {
        public static readonly RoutedCommand SelectDayCommand = new(nameof(SelectDayCommand), typeof(RangeCalendar));
        public static readonly RoutedCommand PreviousCommand = new(nameof(PreviousCommand), typeof(RangeCalendar));
        public static readonly RoutedCommand NextCommand = new(nameof(NextCommand), typeof(RangeCalendar));
        public static readonly RoutedCommand ToggleMonthViewCommand = new(nameof(ToggleMonthViewCommand), typeof(RangeCalendar));
        public static readonly RoutedCommand SelectMonthCommand = new(nameof(SelectMonthCommand), typeof(RangeCalendar));

        /// <summary>选完一段（点了结束日）时触发。</summary>
        public event EventHandler RangeSelected;

        private DateTime? _pending;
        private DateTime? _hover;
        private DateTime _focused = DateTime.Today;
        private bool _selecting;

        static RangeCalendar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(RangeCalendar), new FrameworkPropertyMetadata(typeof(RangeCalendar)));
            FocusableProperty.OverrideMetadata(typeof(RangeCalendar), new FrameworkPropertyMetadata(ValueBoxes.TrueBox));
        }

        public RangeCalendar()
        {
            SetValue(MonthsPropertyKey, new ObservableCollection<RangeCalendarMonth>());
            SetValue(MonthCellsPropertyKey, new ObservableCollection<RangeCalendarMonthCell>());
            CommandBindings.Add(new CommandBinding(SelectDayCommand, (_, e) =>
            {
                if (e.Parameter is RangeCalendarDay day) SelectDay(day.Date);
                else if (e.Parameter is DateTime date) SelectDay(date);
            }));
            CommandBindings.Add(new CommandBinding(PreviousCommand, (_, _) => Page(-1)));
            CommandBindings.Add(new CommandBinding(NextCommand, (_, _) => Page(1)));
            CommandBindings.Add(new CommandBinding(ToggleMonthViewCommand, (_, _) => SetCurrentValue(IsMonthViewProperty, ValueBoxes.BooleanBox(!IsMonthView))));
            CommandBindings.Add(new CommandBinding(SelectMonthCommand, (_, e) =>
            {
                if (e.Parameter is RangeCalendarMonthCell cell)
                {
                    SetCurrentValue(DisplayMonthProperty, new DateTime(cell.Year, cell.Month, 1));
                    SetCurrentValue(IsMonthViewProperty, ValueBoxes.FalseBox);
                }
            }));
            SetCurrentValue(DisplayMonthProperty, FirstOfMonth(DateTime.Today));
            Rebuild();
        }

        #region 属性

        public static readonly DependencyProperty SelectedStartProperty = DependencyProperty.Register(
            nameof(SelectedStart), typeof(DateTime?), typeof(RangeCalendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectionChanged));

        /// <summary>开始（含时分秒）。</summary>
        public DateTime? SelectedStart
        {
            get => (DateTime?) GetValue(SelectedStartProperty);
            set => SetValue(SelectedStartProperty, value);
        }

        public static readonly DependencyProperty SelectedEndProperty = DependencyProperty.Register(
            nameof(SelectedEnd), typeof(DateTime?), typeof(RangeCalendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectionChanged));

        /// <summary>结束（含时分秒）。</summary>
        public DateTime? SelectedEnd
        {
            get => (DateTime?) GetValue(SelectedEndProperty);
            set => SetValue(SelectedEndProperty, value);
        }

        private static void OnSelectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var c = (RangeCalendar) d;
            if (c._selecting) return;

            // 外面改了区间：取消进行中的选择，把开始所在月份翻到可见
            c._pending = null;
            if (c.SelectedStart is { } start && !c.IsVisibleMonth(start)) c.SetCurrentValue(DisplayMonthProperty, FirstOfMonth(start));
            c.UpdateFlags();
        }

        public static readonly DependencyProperty DisplayMonthProperty = DependencyProperty.Register(
            nameof(DisplayMonth), typeof(DateTime), typeof(RangeCalendar),
            new PropertyMetadata(default(DateTime), (d, _) => ((RangeCalendar) d).Rebuild(), (_, v) => FirstOfMonth((DateTime) v)));

        /// <summary>显示的第一个月（取当月 1 日）。</summary>
        public DateTime DisplayMonth
        {
            get => (DateTime) GetValue(DisplayMonthProperty);
            set => SetValue(DisplayMonthProperty, value);
        }

        public static readonly DependencyProperty MonthCountProperty = DependencyProperty.Register(
            nameof(MonthCount), typeof(int), typeof(RangeCalendar),
            new PropertyMetadata(2, (d, _) => ((RangeCalendar) d).Rebuild(), (_, v) => Math.Max(1, Math.Min(4, (int) v))));

        /// <summary>一次显示几个月，1～4，默认 2。</summary>
        public int MonthCount
        {
            get => (int) GetValue(MonthCountProperty);
            set => SetValue(MonthCountProperty, value);
        }

        public static readonly DependencyProperty FirstDayOfWeekProperty = DependencyProperty.Register(
            nameof(FirstDayOfWeek), typeof(DayOfWeek), typeof(RangeCalendar),
            new PropertyMetadata(DayOfWeek.Monday, (d, _) => ((RangeCalendar) d).Rebuild()));

        /// <summary>一周从哪天开始，默认周一。</summary>
        public DayOfWeek FirstDayOfWeek
        {
            get => (DayOfWeek) GetValue(FirstDayOfWeekProperty);
            set => SetValue(FirstDayOfWeekProperty, value);
        }

        public static readonly DependencyProperty MinDateProperty = DependencyProperty.Register(
            nameof(MinDate), typeof(DateTime?), typeof(RangeCalendar), new PropertyMetadata(null, (d, _) => ((RangeCalendar) d).UpdateFlags()));

        /// <summary>最早可选日期，默认不限。</summary>
        public DateTime? MinDate
        {
            get => (DateTime?) GetValue(MinDateProperty);
            set => SetValue(MinDateProperty, value);
        }

        public static readonly DependencyProperty MaxDateProperty = DependencyProperty.Register(
            nameof(MaxDate), typeof(DateTime?), typeof(RangeCalendar), new PropertyMetadata(null, (d, _) => ((RangeCalendar) d).UpdateFlags()));

        /// <summary>最晚可选日期，默认不限。</summary>
        public DateTime? MaxDate
        {
            get => (DateTime?) GetValue(MaxDateProperty);
            set => SetValue(MaxDateProperty, value);
        }

        public static readonly DependencyProperty IsMonthViewProperty = DependencyProperty.Register(
            nameof(IsMonthView), typeof(bool), typeof(RangeCalendar),
            new PropertyMetadata(ValueBoxes.FalseBox, (d, _) => ((RangeCalendar) d).UpdateMonthCells()));

        /// <summary>是否显示 12 个月的格子。</summary>
        public bool IsMonthView
        {
            get => (bool) GetValue(IsMonthViewProperty);
            set => SetValue(IsMonthViewProperty, ValueBoxes.BooleanBox(value));
        }

        private static readonly DependencyPropertyKey IsPickingEndPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(IsPickingEnd), typeof(bool), typeof(RangeCalendar), new PropertyMetadata(ValueBoxes.FalseBox));

        /// <summary>已点了开始日、正在等结束日。</summary>
        public static readonly DependencyProperty IsPickingEndProperty = IsPickingEndPropertyKey.DependencyProperty;

        public bool IsPickingEnd => (bool) GetValue(IsPickingEndProperty);

        private static readonly DependencyPropertyKey MonthsPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(Months), typeof(ObservableCollection<RangeCalendarMonth>), typeof(RangeCalendar), new PropertyMetadata(null));

        public static readonly DependencyProperty MonthsProperty = MonthsPropertyKey.DependencyProperty;

        /// <summary>显示中的月份（模板绑定用）。</summary>
        public ObservableCollection<RangeCalendarMonth> Months => (ObservableCollection<RangeCalendarMonth>) GetValue(MonthsProperty);

        private static readonly DependencyPropertyKey MonthCellsPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(MonthCells), typeof(ObservableCollection<RangeCalendarMonthCell>), typeof(RangeCalendar), new PropertyMetadata(null));

        public static readonly DependencyProperty MonthCellsProperty = MonthCellsPropertyKey.DependencyProperty;

        /// <summary>月份格子视图的 12 个月（模板绑定用）。</summary>
        public ObservableCollection<RangeCalendarMonthCell> MonthCells => (ObservableCollection<RangeCalendarMonthCell>) GetValue(MonthCellsProperty);

        private static readonly DependencyPropertyKey YearTitlePropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(YearTitle), typeof(string), typeof(RangeCalendar), new PropertyMetadata(null));

        public static readonly DependencyProperty YearTitleProperty = YearTitlePropertyKey.DependencyProperty;

        /// <summary>月份格子视图的标题（年份）。</summary>
        public string YearTitle => (string) GetValue(YearTitleProperty);

        #endregion

        #region 生成格子

        private static DateTime FirstOfMonth(DateTime value) => value == default ? default : new DateTime(value.Year, value.Month, 1);

        private bool IsVisibleMonth(DateTime date)
        {
            var first = DisplayMonth;
            var last = first.AddMonths(MonthCount);
            return date >= first && date < last;
        }

        private void Rebuild()
        {
            var months = Months;
            if (months == null || DisplayMonth == default) return;
            var culture = CultureInfo.CurrentUICulture;
            var weekdays = Enumerable.Range(0, 7)
                .Select(i => culture.DateTimeFormat.GetShortestDayName((DayOfWeek) (((int) FirstDayOfWeek + i) % 7)))
                .ToList();

            months.Clear();
            for (var m = 0; m < MonthCount; m++)
            {
                var first = DisplayMonth.AddMonths(m);
                var offset = ((int) first.DayOfWeek - (int) FirstDayOfWeek + 7) % 7;
                var start = first.AddDays(-offset);
                var days = new List<RangeCalendarDay>(42);
                for (var i = 0; i < 42; i++)
                {
                    var date = start.AddDays(i);
                    days.Add(new RangeCalendarDay(date, date.Month == first.Month));
                }

                months.Add(new RangeCalendarMonth(first, first.ToString(culture.DateTimeFormat.YearMonthPattern, culture), weekdays, days));
            }

            UpdateFlags();
            UpdateMonthCells();
            EndsChanged?.Invoke(this, false);
        }

        private void UpdateMonthCells()
        {
            var cells = MonthCells;
            if (cells == null || DisplayMonth == default) return;
            var culture = CultureInfo.CurrentUICulture;
            SetValue(YearTitlePropertyKey, DisplayMonth.Year.ToString(culture));
            if (cells.Count == 0)
            {
                for (var i = 1; i <= 12; i++) cells.Add(new RangeCalendarMonthCell());
            }

            for (var i = 0; i < 12; i++)
            {
                var cell = cells[i];
                cell.Year = DisplayMonth.Year;
                cell.Month = i + 1;
                cell.Name = culture.DateTimeFormat.GetAbbreviatedMonthName(i + 1);
                cell.IsCurrent = cell.Month == DisplayMonth.Month;
                var monthStart = new DateTime(cell.Year, cell.Month, 1);
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                cell.IsInRange = SelectedStart is { } s && SelectedEnd is { } e && monthEnd >= s.Date && monthStart <= e.Date;
            }
        }

        private void UpdateFlags()
        {
            var months = Months;
            if (months == null) return;

            DateTime? from, to;
            if (_pending is { } pending)
            {
                var other = _hover ?? pending;
                from = pending <= other ? pending : other;
                to = pending <= other ? other : pending;
            }
            else
            {
                from = SelectedStart?.Date;
                to = SelectedEnd?.Date;
            }

            var preview = _pending != null;
            var today = DateTime.Today;
            foreach (var month in months)
            {
                foreach (var day in month.Days)
                {
                    var d = day.Date;
                    var inRange = from != null && to != null && d >= from && d <= to;
                    day.IsToday = d == today;
                    day.IsDisabled = MinDate is { } min && d < min.Date || MaxDate is { } max && d > max.Date;
                    day.IsStart = !preview && from == d || preview && _pending == d;
                    day.IsEnd = !preview && to == d;
                    day.IsInRange = !preview && inRange;
                    day.IsPreview = preview && inRange;
                    day.IsFocused = d == _focused && IsKeyboardFocusWithin;
                }
            }

            SetValue(IsPickingEndPropertyKey, ValueBoxes.BooleanBox(preview));

            // 等结束日时两端都停在开始日，点了结束日再分开
            var ends = preview ? (_pending, _pending) : (from, to);
            if (_ends != ends)
            {
                _ends = ends;
                EndsChanged?.Invoke(this, true);
            }
        }

        private (DateTime? Start, DateTime? End) _ends;

        /// <summary>当前两端的日期，给 <see cref="RangeCalendarIndicator" /> 用。</summary>
        internal (DateTime? Start, DateTime? End) Ends => _ends;

        /// <summary>两端换了日期（True），或者翻了月、格子全部换掉（False）。</summary>
        internal event EventHandler<bool> EndsChanged;

        #endregion

        #region 选择

        private void SelectDay(DateTime date)
        {
            date = date.Date;
            if (MinDate is { } min && date < min.Date || MaxDate is { } max && date > max.Date) return;
            _focused = date;

            if (_pending == null)
            {
                _pending = date;
                _hover = date;
                UpdateFlags();
                return;
            }

            var a = _pending.Value;
            var from = a <= date ? a : date;
            var to = a <= date ? date : a;
            _pending = null;
            _hover = null;

            var startTime = SelectedStart?.TimeOfDay ?? TimeSpan.Zero;
            var endTime = SelectedEnd?.TimeOfDay ?? new TimeSpan(23, 59, 59);
            _selecting = true;
            try
            {
                SetCurrentValue(SelectedStartProperty, from + startTime);
                SetCurrentValue(SelectedEndProperty, to + endTime);
                GetBindingExpression(SelectedStartProperty)?.UpdateSource();
                GetBindingExpression(SelectedEndProperty)?.UpdateSource();
            }
            finally
            {
                _selecting = false;
            }

            UpdateFlags();
            UpdateMonthCells();
            RangeSelected?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>取消进行中的选择（已点开始、还没点结束）。</summary>
        public void CancelPending()
        {
            _pending = null;
            _hover = null;
            UpdateFlags();
        }

        private void Page(int delta)
        {
            if (IsMonthView)
            {
                SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddYears(delta));
                return;
            }

            SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(delta));
        }

        protected override void OnPreviewMouseMove(MouseEventArgs e)
        {
            base.OnPreviewMouseMove(e);
            if (_pending == null) return;
            if ((e.OriginalSource as FrameworkElement)?.DataContext is RangeCalendarDay day && _hover != day.Date && !day.IsDisabled)
            {
                _hover = day.Date;
                UpdateFlags();
            }
        }

        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            UpdateFlags();
        }

        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnLostKeyboardFocus(e);
            UpdateFlags();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled || IsMonthView) return;

            var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
            var target = _focused;
            switch (e.Key)
            {
                case Key.Left: target = _focused.AddDays(-1); break;
                case Key.Right: target = _focused.AddDays(1); break;
                case Key.Up: target = _focused.AddDays(-7); break;
                case Key.Down: target = _focused.AddDays(7); break;
                case Key.PageUp: target = ctrl ? _focused.AddYears(-1) : _focused.AddMonths(-1); break;
                case Key.PageDown: target = ctrl ? _focused.AddYears(1) : _focused.AddMonths(1); break;
                case Key.Home: target = new DateTime(_focused.Year, _focused.Month, 1); break;
                case Key.End: target = new DateTime(_focused.Year, _focused.Month, DateTime.DaysInMonth(_focused.Year, _focused.Month)); break;
                case Key.Enter:
                case Key.Space:
                    SelectDay(_focused);
                    e.Handled = true;
                    return;
                case Key.Escape when _pending != null:
                    CancelPending();
                    e.Handled = true;
                    return;
                default:
                    return;
            }

            _focused = target;
            if (_pending != null) _hover = target;
            if (!IsVisibleMonth(target))
            {
                // 往前移出可见范围时，让目标月成为第一个月；往后则成为最后一个月
                var first = FirstOfMonth(target);
                SetCurrentValue(DisplayMonthProperty, target < DisplayMonth ? first : first.AddMonths(1 - MonthCount));
            }
            else
            {
                UpdateFlags();
            }

            e.Handled = true;
        }

        #endregion
    }

    /// <summary>区间日历里的一个月。</summary>
    public class RangeCalendarMonth
    {
        public RangeCalendarMonth(DateTime month, string title, IReadOnlyList<string> weekdayNames, IReadOnlyList<RangeCalendarDay> days)
        {
            Month = month;
            Title = title;
            WeekdayNames = weekdayNames;
            Days = days;
        }

        public DateTime Month { get; }

        public string Title { get; }

        public IReadOnlyList<string> WeekdayNames { get; }

        /// <summary>6 行 × 7 列，前后补上相邻月份的日子。</summary>
        public IReadOnlyList<RangeCalendarDay> Days { get; }
    }

    /// <summary>区间日历里的一天。</summary>
    public class RangeCalendarDay : INotifyPropertyChanged
    {
        private bool _isToday, _isDisabled, _isStart, _isEnd, _isInRange, _isPreview, _isFocused;

        public RangeCalendarDay(DateTime date, bool isInMonth)
        {
            Date = date;
            IsInMonth = isInMonth;
        }

        public DateTime Date { get; }

        public int Day => Date.Day;

        /// <summary>是否属于这个月（否则是前后补上的）。</summary>
        public bool IsInMonth { get; }

        public bool IsToday { get => _isToday; set => Set(ref _isToday, value); }

        public bool IsDisabled { get => _isDisabled; set => Set(ref _isDisabled, value); }

        public bool IsStart { get => _isStart; set => Set(ref _isStart, value); }

        public bool IsEnd { get => _isEnd; set => Set(ref _isEnd, value); }

        public bool IsInRange { get => _isInRange; set => Set(ref _isInRange, value); }

        /// <summary>选择过程中的预览区间。</summary>
        public bool IsPreview { get => _isPreview; set => Set(ref _isPreview, value); }

        public bool IsFocused { get => _isFocused; set => Set(ref _isFocused, value); }

        public event PropertyChangedEventHandler PropertyChanged;

        private void Set(ref bool field, bool value, [CallerMemberName] string name = null)
        {
            if (field == value) return;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    /// <summary>月份格子视图里的一个月。</summary>
    public class RangeCalendarMonthCell : INotifyPropertyChanged
    {
        private int _year, _month;
        private string _name;
        private bool _isCurrent, _isInRange;

        public int Year { get => _year; set => Set(ref _year, value); }

        public int Month { get => _month; set => Set(ref _month, value); }

        public string Name { get => _name; set => Set(ref _name, value); }

        public bool IsCurrent { get => _isCurrent; set => Set(ref _isCurrent, value); }

        public bool IsInRange { get => _isInRange; set => Set(ref _isInRange, value); }

        public event PropertyChangedEventHandler PropertyChanged;

        private void Set<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (Equals(field, value)) return;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
