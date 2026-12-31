using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using PF.UI.Shared.Data;

namespace PF.UI.Controls
{
    /// <summary>
    ///     起止时间范围选择。
    ///     <para>
    ///         3.0 起是“一个内核、多套外观”：<see cref="Mode" /> 选外观（Split 两栏、Range 一体化区间框、Compact 紧凑胶囊……），
    ///         起止时间、快捷区间、班次、校验和提交逻辑都在这里，所有外观行为一致。
    ///     </para>
    ///     <para>旧模板（PART_TextBlockStart / PART_PopStart / PART_RadioDay 等）照常可用。</para>
    /// </summary>
    [TemplatePart(Name = ElementTextBlockStart, Type = typeof(TextBlock))]
    [TemplatePart(Name = ElementTextBlockEnd, Type = typeof(TextBlock))]
    [TemplatePart(Name = ElementPopStart, Type = typeof(Popup))]
    [TemplatePart(Name = ElementPopEnd, Type = typeof(Popup))]
    public class DateTimeSelector : Control
    {
        public event EventHandler<TimeRangeChangedEventArgs> TimeRangeChanged;

        /// <summary>点快捷区间。参数为 TimeRangePreset 或它的 Key。</summary>
        public static readonly RoutedCommand ApplyPresetCommand = new(nameof(ApplyPresetCommand), typeof(DateTimeSelector));

        /// <summary>立即应用快捷区间并关闭弹层（不等“确定”）。参数同 <see cref="ApplyPresetCommand" />。</summary>
        public static readonly RoutedCommand ApplyPresetNowCommand = new(nameof(ApplyPresetNowCommand), typeof(DateTimeSelector));

        /// <summary>弹层里的“确定”。</summary>
        public static readonly RoutedCommand ConfirmCommand = new(nameof(ConfirmCommand), typeof(DateTimeSelector));

        /// <summary>弹层里的“取消”：丢掉未确定的修改并关闭弹层。</summary>
        public static readonly RoutedCommand CancelCommand = new(nameof(CancelCommand), typeof(DateTimeSelector));

        /// <summary>打开弹层。参数 "End" 时从结束时间开始编辑（Touch 模式），否则从开始时间。</summary>
        public static readonly RoutedCommand OpenDropDownCommand = new(nameof(OpenDropDownCommand), typeof(DateTimeSelector));

        /// <summary>弹层里的“下一步”：从编辑开始时间切到编辑结束时间（Touch 模式）。</summary>
        public static readonly RoutedCommand NextFieldCommand = new(nameof(NextFieldCommand), typeof(DateTimeSelector));

        /// <summary>打开或关闭弹层。</summary>
        public static readonly RoutedCommand ToggleDropDownCommand = new(nameof(ToggleDropDownCommand), typeof(DateTimeSelector));

        /// <summary>全程序共用的班次（框架启动时设一次即可）。控件自己的 <see cref="Shifts" /> 为空时用它。</summary>
        public static ObservableCollection<ShiftDefinition> DefaultShifts { get; } = new();

        static DateTimeSelector()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(DateTimeSelector), new FrameworkPropertyMetadata(typeof(DateTimeSelector)));
        }

        public DateTimeSelector()
        {
            Shifts = new ObservableCollection<ShiftDefinition>();
            Shifts.CollectionChanged += (_, _) => UpdateAvailablePresets();
            Presets = new ObservableCollection<TimeRangePreset>(TimeRangePreset.CreateDefaults());

            // 默认今天整天，并标记为“今天”。默认值不能写在依赖属性元数据里：
            // 元数据只在类型第一次加载时算一次，所有实例都会停在程序启动那一刻
            var today = TimeRange.Days(DateTime.Today, DateTime.Today);
            _suppressChanged = true;
            SetCurrentValue(StartTimeProperty, today.Start);
            SetCurrentValue(EndTimeProperty, today.End);
            _suppressChanged = false;
            _lastStart = today.Start;
            _lastEnd = today.End;
            _applyingPreset = true;
            SetCurrentValue(ActivePresetProperty, _presets.FirstOrDefault(p => p.Key == TimeRangePreset.TodayKey));
            _applyingPreset = false;
            SyncEditToCommitted();

            // 只在显示期间挂静态集合的事件，避免页面关掉后控件被静态集合留住
            Loaded += (_, _) =>
            {
                DefaultShifts.CollectionChanged -= DefaultShifts_CollectionChanged;
                DefaultShifts.CollectionChanged += DefaultShifts_CollectionChanged;
                UpdateAvailablePresets();
            };
            Unloaded += (_, _) => DefaultShifts.CollectionChanged -= DefaultShifts_CollectionChanged;

            CommandBindings.Add(new CommandBinding(ApplyPresetCommand, (_, e) => ApplyPresetFromUi(e.Parameter)));
            CommandBindings.Add(new CommandBinding(ApplyPresetNowCommand, (_, e) =>
            {
                if (ApplyPreset(FindPreset(e.Parameter))) SetCurrentValue(IsDropDownOpenProperty, ValueBoxes.FalseBox);
            }));
            CommandBindings.Add(new CommandBinding(ConfirmCommand, (_, _) => Confirm(), (_, e) => e.CanExecute = !HasError));
            CommandBindings.Add(new CommandBinding(CancelCommand, (_, _) => Cancel()));
            CommandBindings.Add(new CommandBinding(OpenDropDownCommand, (_, e) =>
            {
                SetCurrentValue(IsDropDownOpenProperty, ValueBoxes.TrueBox);
                SetCurrentValue(IsEditingEndProperty, ValueBoxes.BooleanBox(e.Parameter as string == "End"));
            }));
            CommandBindings.Add(new CommandBinding(NextFieldCommand, (_, _) => SetCurrentValue(IsEditingEndProperty, ValueBoxes.TrueBox)));
            CommandBindings.Add(new CommandBinding(ToggleDropDownCommand, (_, _) =>
            {
                _openedByCustom = !IsDropDownOpen;
                SetCurrentValue(IsDropDownOpenProperty, ValueBoxes.BooleanBox(!IsDropDownOpen));
            }));
        }

        #region Constants

        private const string ElementTextBlockStart = "PART_TextBlockStart";

        private const string ElementTextBlockEnd = "PART_TextBlockEnd";

        private const string ElementPopStart = "PART_PopStart";

        private const string ElementPopEnd = "PART_PopEnd";

        private const string ElementStartCalendarHost = "PART_StartCalendarHost";

        private const string ElementEndCalendarHost = "PART_EndCalendarHost";

        #endregion Constants

        #region Data

        private TextBlock _TextBlockStart;

        private TextBlock _TextBlockEnd;

        private Popup _PopStart;

        private Popup _PopEnd;

        private CalendarWithListClock _StartCalendar;

        private CalendarWithListClock _EndCalendar;

        private Decorator _StartCalendarHost;

        private Decorator _EndCalendarHost;

        private RadioButton _RadioButton1;
        private RadioButton _RadioButton2;
        private RadioButton _RadioButton3;

        /// <summary>写起止时间时不发事件、不清快捷区间（一次提交只发一次事件）。</summary>
        private bool _suppressChanged;

        /// <summary>同步编辑值时不触发“编辑值变了就提交”。</summary>
        private bool _syncingEdit;

        /// <summary>内部写 ActivePreset 时不再回头应用它。</summary>
        private bool _applyingPreset;

        private bool _syncingRadios;

        private DateTime _lastStart;
        private DateTime _lastEnd;

        /// <summary>弹层里点了快捷区间、还没确定时记下的区间。</summary>
        private TimeRangePreset _pendingPreset;

        #endregion Data

        #region 起止时间（保留）

        public DateTime StartTime
        {
            get => (DateTime) GetValue(StartTimeProperty);
            set => SetValue(StartTimeProperty, value);
        }

        public static readonly DependencyProperty StartTimeProperty = DependencyProperty.Register(
            "StartTime", typeof(DateTime), typeof(DateTimeSelector),
            new PropertyMetadata(default(DateTime), OnTimeRangePropertyChanged));

        public DateTime EndTime
        {
            get => (DateTime) GetValue(EndTimeProperty);
            set => SetValue(EndTimeProperty, value);
        }

        public static readonly DependencyProperty EndTimeProperty = DependencyProperty.Register(
            "EndTime", typeof(DateTime), typeof(DateTimeSelector),
            new PropertyMetadata(default(DateTime), OnTimeRangePropertyChanged));

        private static void OnTimeRangePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (DateTimeSelector) d;
            if (control._suppressChanged) return;

            // 代码或绑定直接改了起止：编辑值跟上；正好等于某个快捷区间时标出它（例如绑定的初值就是“今天”），否则为“自定义”
            control.SyncEditToCommitted();
            var match = control.MatchPreset();
            control._applyingPreset = true;
            control.SetCurrentValue(ActivePresetProperty, match);
            control._applyingPreset = false;
            control.RaiseChanged(TimeRangeChangeSource.Code, match);
        }

        protected virtual void OnTimeRangeChanged(TimeRangeChangedEventArgs e)
        {
            TimeRangeChanged?.Invoke(this, e);
        }

        private void RaiseChanged(TimeRangeChangeSource source, TimeRangePreset preset)
        {
            var e = new TimeRangeChangedEventArgs
            {
                StartTime = StartTime,
                EndTime = EndTime,
                OldStartTime = _lastStart,
                OldEndTime = _lastEnd,
                Preset = preset,
                Source = source
            };
            _lastStart = StartTime;
            _lastEnd = EndTime;
            OnTimeRangeChanged(e);
        }

        #endregion

        #region 保留的属性

        /// <summary>旧模板勾选框的高度。3.0 的新模板用开关，不再使用它。</summary>
        public double CheckBoxHeight
        {
            get => (double) GetValue(CheckBoxHeightProperty);
            set => SetValue(CheckBoxHeightProperty, value);
        }

        public static readonly DependencyProperty CheckBoxHeightProperty = DependencyProperty.Register(
            "CheckBoxHeight", typeof(double), typeof(DateTimeSelector), new PropertyMetadata(50.0));

        /// <summary>是否启用时间筛选（勾选框 / 开关）。</summary>
        public bool IsChecked
        {
            get => (bool) GetValue(IsCheckedProperty);
            set => SetValue(IsCheckedProperty, value);
        }

        public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
            "IsChecked", typeof(bool), typeof(DateTimeSelector), new PropertyMetadata(true));

        public bool ShowCheckBox
        {
            get => (bool) GetValue(ShowCheckBoxProperty);
            set => SetValue(ShowCheckBoxProperty, value);
        }

        public static readonly DependencyProperty ShowCheckBoxProperty = DependencyProperty.Register(
            "ShowCheckBox", typeof(bool), typeof(DateTimeSelector), new PropertyMetadata(true));

        #endregion

        #region 3.0 新增：外观与行为

        /// <summary>外观模式，默认 Split。</summary>
        public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
            nameof(Mode), typeof(DateTimeSelectorMode), typeof(DateTimeSelector),
            new PropertyMetadata(DateTimeSelectorMode.Split, (d, _) => d.CoerceValue(EffectiveCommitModeProperty)));

        public DateTimeSelectorMode Mode
        {
            get => (DateTimeSelectorMode) GetValue(ModeProperty);
            set => SetValue(ModeProperty, value);
        }

        /// <summary>修改何时生效，默认 Auto：Split、Shift 立即生效，Range、Compact、Touch 在弹层里点“确定”才生效。</summary>
        public static readonly DependencyProperty CommitModeProperty = DependencyProperty.Register(
            nameof(CommitMode), typeof(TimeRangeCommitMode), typeof(DateTimeSelector),
            new PropertyMetadata(TimeRangeCommitMode.Auto, (d, _) => d.CoerceValue(EffectiveCommitModeProperty)));

        public TimeRangeCommitMode CommitMode
        {
            get => (TimeRangeCommitMode) GetValue(CommitModeProperty);
            set => SetValue(CommitModeProperty, value);
        }

        private static readonly DependencyPropertyKey EffectiveCommitModePropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(EffectiveCommitMode), typeof(TimeRangeCommitMode), typeof(DateTimeSelector),
            new PropertyMetadata(TimeRangeCommitMode.Immediate, null, CoerceEffectiveCommitMode));

        /// <summary>实际的生效方式：Immediate 或 OnConfirm。</summary>
        public static readonly DependencyProperty EffectiveCommitModeProperty = EffectiveCommitModePropertyKey.DependencyProperty;

        public TimeRangeCommitMode EffectiveCommitMode => (TimeRangeCommitMode) GetValue(EffectiveCommitModeProperty);

        private static object CoerceEffectiveCommitMode(DependencyObject d, object baseValue)
        {
            var c = (DateTimeSelector) d;
            if (c.CommitMode != TimeRangeCommitMode.Auto) return c.CommitMode;
            return c.Mode is DateTimeSelectorMode.Split or DateTimeSelectorMode.Shift
                ? TimeRangeCommitMode.Immediate
                : TimeRangeCommitMode.OnConfirm;
        }

        /// <summary>是否显示秒，默认显示。不显示时开始取 :00、结束取 :59。</summary>
        public static readonly DependencyProperty ShowSecondsProperty = DependencyProperty.Register(
            nameof(ShowSeconds), typeof(bool), typeof(DateTimeSelector), new PropertyMetadata(ValueBoxes.TrueBox, OnShowSecondsChanged));

        public bool ShowSeconds
        {
            get => (bool) GetValue(ShowSecondsProperty);
            set => SetValue(ShowSecondsProperty, ValueBoxes.BooleanBox(value));
        }

        private static void OnShowSecondsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var c = (DateTimeSelector) d;
            var show = (bool) e.NewValue;
            c.SetValue(DateTimeFormatPropertyKey, show ? "yyyy-MM-dd HH:mm:ss" : "yyyy-MM-dd HH:mm");
            c.SetValue(TimeFormatPropertyKey, show ? "HH:mm:ss" : "HH:mm");
        }

        private static readonly DependencyPropertyKey DateTimeFormatPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(DateTimeFormat), typeof(string), typeof(DateTimeSelector), new PropertyMetadata("yyyy-MM-dd HH:mm:ss"));

        /// <summary>模板里输入框用的格式，随 ShowSeconds 变化。</summary>
        public static readonly DependencyProperty DateTimeFormatProperty = DateTimeFormatPropertyKey.DependencyProperty;

        public string DateTimeFormat => (string) GetValue(DateTimeFormatProperty);

        private static readonly DependencyPropertyKey TimeFormatPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(TimeFormat), typeof(string), typeof(DateTimeSelector), new PropertyMetadata("HH:mm:ss"));

        /// <summary>模板里只编辑时分秒的输入框用的格式，随 ShowSeconds 变化。</summary>
        public static readonly DependencyProperty TimeFormatProperty = TimeFormatPropertyKey.DependencyProperty;

        public string TimeFormat => (string) GetValue(TimeFormatProperty);

        /// <summary>弹层是否打开。</summary>
        public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
            nameof(IsDropDownOpen), typeof(bool), typeof(DateTimeSelector),
            new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsDropDownOpenChanged));

        public bool IsDropDownOpen
        {
            get => (bool) GetValue(IsDropDownOpenProperty);
            set => SetValue(IsDropDownOpenProperty, ValueBoxes.BooleanBox(value));
        }

        private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var c = (DateTimeSelector) d;

            // 打开时从已生效的值开始编辑；没点“确定”就关了，丢掉未确定的修改
            c._pendingPreset = (bool) e.NewValue ? c.ActivePreset : null;
            if ((bool) e.NewValue) c.SetCurrentValue(IsEditingEndProperty, ValueBoxes.FalseBox);
            else c._openedByCustom = false;
            c.UpdateIsCustomActive();
            c.SyncEditToCommitted();
        }

        /// <summary>弹层里正在编辑结束时间（Touch 模式的“开始 / 结束”切换）。打开弹层时回到开始。</summary>
        public static readonly DependencyProperty IsEditingEndProperty = DependencyProperty.Register(
            nameof(IsEditingEnd), typeof(bool), typeof(DateTimeSelector),
            new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public bool IsEditingEnd
        {
            get => (bool) GetValue(IsEditingEndProperty);
            set => SetValue(IsEditingEndProperty, ValueBoxes.BooleanBox(value));
        }

        /// <summary>
        ///     Split、Compact 模式的弹层改用年月日时分滚轮（适合触摸屏）。Touch 模式总是滚轮；Range 模式不受影响。默认 False。
        /// </summary>
        public static readonly DependencyProperty UseWheelPopupProperty = DependencyProperty.Register(
            nameof(UseWheelPopup), typeof(bool), typeof(DateTimeSelector), new PropertyMetadata(ValueBoxes.FalseBox));

        public bool UseWheelPopup
        {
            get => (bool) GetValue(UseWheelPopupProperty);
            set => SetValue(UseWheelPopupProperty, ValueBoxes.BooleanBox(value));
        }

        /// <summary>一周从哪天开始，默认周一。</summary>
        public static readonly DependencyProperty FirstDayOfWeekProperty = DependencyProperty.Register(
            nameof(FirstDayOfWeek), typeof(DayOfWeek), typeof(DateTimeSelector), new PropertyMetadata(DayOfWeek.Monday));

        public DayOfWeek FirstDayOfWeek
        {
            get => (DayOfWeek) GetValue(FirstDayOfWeekProperty);
            set => SetValue(FirstDayOfWeekProperty, value);
        }

        /// <summary>开关旁的文字，默认“时间筛选”（样式里按语言设置）。</summary>
        public static readonly DependencyProperty FilterLabelProperty = DependencyProperty.Register(
            nameof(FilterLabel), typeof(object), typeof(DateTimeSelector), new PropertyMetadata(null));

        public object FilterLabel
        {
            get => GetValue(FilterLabelProperty);
            set => SetValue(FilterLabelProperty, value);
        }

        #endregion

        #region 3.0 新增：范围限制与校验

        /// <summary>最早可选时间，默认不限。</summary>
        public static readonly DependencyProperty MinDateProperty = DependencyProperty.Register(
            nameof(MinDate), typeof(DateTime?), typeof(DateTimeSelector), new PropertyMetadata(null, OnLimitChanged));

        public DateTime? MinDate
        {
            get => (DateTime?) GetValue(MinDateProperty);
            set => SetValue(MinDateProperty, value);
        }

        /// <summary>最晚可选时间，默认不限。</summary>
        public static readonly DependencyProperty MaxDateProperty = DependencyProperty.Register(
            nameof(MaxDate), typeof(DateTime?), typeof(DateTimeSelector), new PropertyMetadata(null, OnLimitChanged));

        public DateTime? MaxDate
        {
            get => (DateTime?) GetValue(MaxDateProperty);
            set => SetValue(MaxDateProperty, value);
        }

        /// <summary>最长区间，默认不限。超过时提示并且不生效（防止查询过大）。</summary>
        public static readonly DependencyProperty MaxSpanProperty = DependencyProperty.Register(
            nameof(MaxSpan), typeof(TimeSpan?), typeof(DateTimeSelector), new PropertyMetadata(null, OnLimitChanged));

        public TimeSpan? MaxSpan
        {
            get => (TimeSpan?) GetValue(MaxSpanProperty);
            set => SetValue(MaxSpanProperty, value);
        }

        private static void OnLimitChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var c = (DateTimeSelector) d;
            c.Validate(c.EditStartTime, c.EditEndTime);
        }

        private static readonly DependencyPropertyKey HasErrorPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(HasError), typeof(bool), typeof(DateTimeSelector), new PropertyMetadata(ValueBoxes.FalseBox));

        /// <summary>当前输入是否不合法（结束早于开始、超出范围、超过最长区间）。不合法的输入不会生效。</summary>
        public static readonly DependencyProperty HasErrorProperty = HasErrorPropertyKey.DependencyProperty;

        public bool HasError => (bool) GetValue(HasErrorProperty);

        private static readonly DependencyPropertyKey ErrorTextPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(ErrorText), typeof(string), typeof(DateTimeSelector), new PropertyMetadata(null));

        /// <summary>不合法的原因，合法时为 null。</summary>
        public static readonly DependencyProperty ErrorTextProperty = ErrorTextPropertyKey.DependencyProperty;

        public string ErrorText => (string) GetValue(ErrorTextProperty);

        /// <summary>检查一段区间是否合法，返回原因；合法返回 null。</summary>
        public string GetError(DateTime start, DateTime end)
        {
            if (end < start) return Text("Lang.TimeRangeEndBeforeStart", "结束时间不能早于开始时间");
            if (MinDate is { } min && start < min || MaxDate is { } max && end > max)
                return Text("Lang.TimeRangeOutOfRange", "超出可选范围");
            if (MaxSpan is { } span && end - start > span)
                return string.Format(Text("Lang.TimeRangeTooLong", "区间不能超过 {0}"), FormatSpan(span));
            return null;
        }

        private bool Validate(DateTime start, DateTime end)
        {
            var error = GetError(start, end);
            SetValue(HasErrorPropertyKey, ValueBoxes.BooleanBox(error != null));
            SetValue(ErrorTextPropertyKey, error);
            CommandManager.InvalidateRequerySuggested();
            return error == null;
        }

        private string Text(string key, string fallback) => TryFindResource(key) as string ?? fallback;

        private string FormatSpan(TimeSpan span)
        {
            if (span.TotalDays >= 1 && span.TotalDays % 1 == 0)
                return string.Format(Text("Lang.DaysFormat", "{0} 天"), (int) span.TotalDays);
            if (span.TotalHours >= 1 && span.TotalHours % 1 == 0)
                return string.Format(Text("Lang.HoursFormat", "{0} 小时"), (int) span.TotalHours);
            return span.ToString();
        }

        #endregion

        #region 3.0 新增：编辑中的值（模板绑定用）

        /// <summary>
        ///     正在编辑的开始时间。模板里的输入框、日历绑这个值：
        ///     立即生效时改了就提交；点“确定”才生效时，弹层里只改它，确定后才写进 StartTime。
        /// </summary>
        public static readonly DependencyProperty EditStartTimeProperty = DependencyProperty.Register(
            nameof(EditStartTime), typeof(DateTime), typeof(DateTimeSelector),
            new FrameworkPropertyMetadata(default(DateTime), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnEditChanged));

        public DateTime EditStartTime
        {
            get => (DateTime) GetValue(EditStartTimeProperty);
            set => SetValue(EditStartTimeProperty, value);
        }

        /// <summary>正在编辑的结束时间，见 <see cref="EditStartTime" />。</summary>
        public static readonly DependencyProperty EditEndTimeProperty = DependencyProperty.Register(
            nameof(EditEndTime), typeof(DateTime), typeof(DateTimeSelector),
            new FrameworkPropertyMetadata(default(DateTime), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnEditChanged));

        public DateTime EditEndTime
        {
            get => (DateTime) GetValue(EditEndTimeProperty);
            set => SetValue(EditEndTimeProperty, value);
        }

        private static void OnEditChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var c = (DateTimeSelector) d;
            if (c._syncingEdit) return;

            // 手动改了时间，弹层里记下的快捷区间作废
            c._pendingPreset = null;
            c.UpdateEditDays(c.EditStartTime, c.EditEndTime);
            c._syncingEdit = true;
            c.SetCurrentValue(EditRangeProperty, new TimeRange(c.EditStartTime, c.EditEndTime));
            c._syncingEdit = false;

            var valid = c.Validate(c.EditStartTime, c.EditEndTime);
            var deferred = c.EffectiveCommitMode == TimeRangeCommitMode.OnConfirm && c.IsDropDownOpen;
            if (valid && !deferred)
            {
                c.Commit(c.EditStartTime, c.EditEndTime, TimeRangeChangeSource.Typed, null);
            }
        }

        private static readonly DependencyPropertyKey EditDaysPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(EditDays), typeof(int), typeof(DateTimeSelector), new PropertyMetadata(1));

        /// <summary>编辑中的区间覆盖几天（弹层底部“已选 N 天”用）。</summary>
        public static readonly DependencyProperty EditDaysProperty = EditDaysPropertyKey.DependencyProperty;

        public int EditDays => (int) GetValue(EditDaysProperty);

        /// <summary>
        ///     编辑中的整段区间。一次写入起止（只触发一次提交和一次事件），给 Shift 模式的班次选择用。
        /// </summary>
        public static readonly DependencyProperty EditRangeProperty = DependencyProperty.Register(
            nameof(EditRange), typeof(TimeRange), typeof(DateTimeSelector),
            new FrameworkPropertyMetadata(default(TimeRange), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnEditRangeChanged));

        public TimeRange EditRange
        {
            get => (TimeRange) GetValue(EditRangeProperty);
            set => SetValue(EditRangeProperty, value);
        }

        private static void OnEditRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var c = (DateTimeSelector) d;
            if (c._syncingEdit) return;
            var range = (TimeRange) e.NewValue;
            c._pendingPreset = null;
            c.SetEdit(range);
            var deferred = c.EffectiveCommitMode == TimeRangeCommitMode.OnConfirm && c.IsDropDownOpen;
            if (!c.HasError && !deferred)
            {
                c.Commit(range.Start, range.End, TimeRangeChangeSource.Shift, null);
            }
        }

        private static readonly DependencyPropertyKey EditSummaryPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(EditSummary), typeof(string), typeof(DateTimeSelector), new PropertyMetadata(null));

        /// <summary>“已选 N 天”（按当前语言）。</summary>
        public static readonly DependencyProperty EditSummaryProperty = EditSummaryPropertyKey.DependencyProperty;

        public string EditSummary => (string) GetValue(EditSummaryProperty);

        private void UpdateEditDays(DateTime start, DateTime end)
        {
            var days = DaysOf(start, end);
            SetValue(EditDaysPropertyKey, days);
            SetValue(EditSummaryPropertyKey, string.Format(Text("Lang.SelectedDaysFormat", "已选 {0} 天"), days));
        }

        private static int DaysOf(DateTime start, DateTime end) => end < start ? 0 : (end.Date - start.Date).Days + 1;

        private void SyncEditToCommitted() => SetEdit(new TimeRange(StartTime, EndTime));

        private void SetEdit(TimeRange range)
        {
            _syncingEdit = true;
            try
            {
                SetCurrentValue(EditStartTimeProperty, range.Start);
                SetCurrentValue(EditEndTimeProperty, range.End);
                SetCurrentValue(EditRangeProperty, range);
            }
            finally
            {
                _syncingEdit = false;
            }

            UpdateEditDays(range.Start, range.End);
            Validate(range.Start, range.End);
        }

        #endregion

        #region 3.0 新增：快捷区间与班次

        private ObservableCollection<TimeRangePreset> _presets;

        /// <summary>快捷区间，默认 9 个（今天、昨天、近 7 天、近 30 天、近 3 个月、本月、上月、本班、上一班），可增删、改顺序。</summary>
        public ObservableCollection<TimeRangePreset> Presets
        {
            get => _presets;
            set
            {
                if (_presets != null) _presets.CollectionChanged -= Presets_CollectionChanged;
                _presets = value ?? new ObservableCollection<TimeRangePreset>();
                _presets.CollectionChanged += Presets_CollectionChanged;
                UpdateAvailablePresets();
            }
        }

        private void Presets_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e) => UpdateAvailablePresets();

        /// <summary>本控件的班次。为空时用 <see cref="DefaultShifts" />。</summary>
        public ObservableCollection<ShiftDefinition> Shifts { get; }

        private static readonly DependencyPropertyKey EffectiveShiftsPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(EffectiveShifts), typeof(ObservableCollection<ShiftDefinition>), typeof(DateTimeSelector), new PropertyMetadata(null));

        /// <summary>实际使用的班次：本控件的 Shifts 不为空时用它，否则用 DefaultShifts。</summary>
        public static readonly DependencyProperty EffectiveShiftsProperty = EffectiveShiftsPropertyKey.DependencyProperty;

        public ObservableCollection<ShiftDefinition> EffectiveShifts => Shifts.Count > 0 ? Shifts : DefaultShifts;

        private void DefaultShifts_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e) => UpdateAvailablePresets();

        private static readonly DependencyPropertyKey AvailablePresetsPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(AvailablePresets), typeof(ReadOnlyObservableCollection<TimeRangePreset>), typeof(DateTimeSelector), new PropertyMetadata(null));

        /// <summary>弹层里列出的快捷区间（没配班次时去掉本班、上一班）。</summary>
        public static readonly DependencyProperty AvailablePresetsProperty = AvailablePresetsPropertyKey.DependencyProperty;

        public ReadOnlyObservableCollection<TimeRangePreset> AvailablePresets =>
            (ReadOnlyObservableCollection<TimeRangePreset>) GetValue(AvailablePresetsProperty);

        private static readonly DependencyPropertyKey BarPresetsPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(BarPresets), typeof(ReadOnlyObservableCollection<TimeRangePreset>), typeof(DateTimeSelector), new PropertyMetadata(null));

        /// <summary>输入框旁的快捷按钮条里显示的区间（ShowInBar 为 True 的）。</summary>
        public static readonly DependencyProperty BarPresetsProperty = BarPresetsPropertyKey.DependencyProperty;

        public ReadOnlyObservableCollection<TimeRangePreset> BarPresets =>
            (ReadOnlyObservableCollection<TimeRangePreset>) GetValue(BarPresetsProperty);

        private void UpdateAvailablePresets()
        {
            if (_presets == null || Shifts == null) return;
            if (!ReferenceEquals(GetValue(EffectiveShiftsProperty), EffectiveShifts)) SetValue(EffectiveShiftsPropertyKey, EffectiveShifts);
            var hasShifts = EffectiveShifts.Count > 0;
            var available = _presets.Where(p => p != null && (!p.RequiresShifts || hasShifts)).ToList();
            SetValue(AvailablePresetsPropertyKey, new ReadOnlyObservableCollection<TimeRangePreset>(new ObservableCollection<TimeRangePreset>(available)));
            SetValue(BarPresetsPropertyKey, new ReadOnlyObservableCollection<TimeRangePreset>(new ObservableCollection<TimeRangePreset>(available.Where(p => p.ShowInBar))));
            UpdateIsCustomActive();
        }

        /// <summary>弹层是点快捷按钮条上的“自定义”打开的。</summary>
        private bool _openedByCustom;

        private static readonly DependencyPropertyKey IsCustomActivePropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(IsCustomActive), typeof(bool), typeof(DateTimeSelector), new PropertyMetadata(ValueBoxes.FalseBox));

        /// <summary>
        ///     快捷按钮条上是否该亮“自定义”：没有生效的快捷区间、生效的那个不在按钮条里，或者正在点“自定义”打开的弹层里选。
        ///     取消弹层时回到原来的快捷区间。
        /// </summary>
        public static readonly DependencyProperty IsCustomActiveProperty = IsCustomActivePropertyKey.DependencyProperty;

        public bool IsCustomActive => (bool) GetValue(IsCustomActiveProperty);

        private void UpdateIsCustomActive() => SetValue(IsCustomActivePropertyKey, ValueBoxes.BooleanBox(
            ActivePreset == null || _openedByCustom && IsDropDownOpen || BarPresets?.Contains(ActivePreset) == false));

        /// <summary>
        ///     当前生效的快捷区间。手动改了时间后变为 null（界面显示“自定义”）。
        ///     设置它等于点了这个快捷区间（立即生效）。
        /// </summary>
        public static readonly DependencyProperty ActivePresetProperty = DependencyProperty.Register(
            nameof(ActivePreset), typeof(TimeRangePreset), typeof(DateTimeSelector),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnActivePresetChanged));

        public TimeRangePreset ActivePreset
        {
            get => (TimeRangePreset) GetValue(ActivePresetProperty);
            set => SetValue(ActivePresetProperty, value);
        }

        private static void OnActivePresetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var c = (DateTimeSelector) d;
            c.SyncLegacyRadios();
            c.UpdateIsCustomActive();
            if (c._applyingPreset || e.NewValue is not TimeRangePreset preset) return;
            if (!c.ApplyPreset(preset))
            {
                // 算不出（例如没配班次）：退回原来的
                c._applyingPreset = true;
                c.SetCurrentValue(ActivePresetProperty, e.OldValue);
                c._applyingPreset = false;
            }
        }

        /// <summary>按当前时间应用快捷区间，立即生效。算不出（例如没配班次）或不合法时返回 false。</summary>
        public bool ApplyPreset(TimeRangePreset preset)
        {
            var range = preset?.Calculate(CreateContext());
            return range != null && Commit(range.Value.Start, range.Value.End, TimeRangeChangeSource.Preset, preset);
        }

        /// <summary>按 Key 应用快捷区间（见 TimeRangePreset 里的 *Key 常量）。</summary>
        public bool ApplyPreset(string key) => ApplyPreset(_presets?.FirstOrDefault(p => p.Key == key));

        /// <summary>按当前时间重算生效中的快捷区间（例如查询前调用，让“近 7 天”跟上当前时间）。没有生效的快捷区间时返回 false。</summary>
        public bool RefreshPreset() => ActivePreset != null && ApplyPreset(ActivePreset);

        /// <summary>当前起止正好等于哪个快捷区间（按当前时间算）。</summary>
        private TimeRangePreset MatchPreset()
        {
            if (_presets == null || Shifts == null) return null;
            var context = CreateContext();
            foreach (var preset in _presets)
            {
                if (preset == null || preset.RequiresShifts && EffectiveShifts.Count == 0) continue;
                var range = preset.Calculate(context);
                if (range == null) continue;
                var normalized = Normalize(range.Value);
                if (normalized.Start == StartTime && normalized.End == EndTime) return preset;
            }

            return null;
        }

        private TimeRangePresetContext CreateContext() => new(DateTime.Now, EffectiveShifts, FirstDayOfWeek);

        private TimeRangePreset FindPreset(object parameter) =>
            parameter as TimeRangePreset ?? (parameter is string key ? _presets?.FirstOrDefault(p => p.Key == key) : null);

        private void ApplyPresetFromUi(object parameter)
        {
            var preset = FindPreset(parameter);
            if (preset == null) return;

            if (IsDropDownOpen && EffectiveCommitMode == TimeRangeCommitMode.OnConfirm)
            {
                // 弹层里点的：先填进编辑值，确定后才生效
                var range = preset.Calculate(CreateContext());
                if (range == null) return;
                SetEdit(Normalize(range.Value));
                _pendingPreset = preset;
                return;
            }

            ApplyPreset(preset);
        }

        #endregion

        #region 提交

        private TimeRange Normalize(TimeRange range)
        {
            if (ShowSeconds) return range;
            var start = range.Start;
            var end = range.End;
            return new TimeRange(
                new DateTime(start.Year, start.Month, start.Day, start.Hour, start.Minute, 0, start.Kind),
                new DateTime(end.Year, end.Month, end.Day, end.Hour, end.Minute, 59, end.Kind));
        }

        /// <summary>写入一段区间：校验通过才写，一次只发一次 TimeRangeChanged。</summary>
        private bool Commit(DateTime start, DateTime end, TimeRangeChangeSource source, TimeRangePreset preset)
        {
            var range = Normalize(new TimeRange(start, end));
            if (!Validate(range.Start, range.End))
            {
                return false;
            }

            var changed = range.Start != StartTime || range.End != EndTime;
            var presetChanged = !ReferenceEquals(preset, ActivePreset);
            _suppressChanged = true;
            try
            {
                SetCurrentValue(StartTimeProperty, range.Start);
                SetCurrentValue(EndTimeProperty, range.End);
            }
            finally
            {
                _suppressChanged = false;
            }

            _applyingPreset = true;
            SetCurrentValue(ActivePresetProperty, preset);
            _applyingPreset = false;

            if (!IsDropDownOpen || EffectiveCommitMode == TimeRangeCommitMode.Immediate)
            {
                SyncEditToCommitted();
            }

            if (changed || presetChanged || preset != null)
            {
                RaiseChanged(source, preset);
            }

            // 旧模板的日历跟上
            _StartCalendar?.UPadtaSelectedDate(StartTime);
            _EndCalendar?.UPadtaSelectedDate(EndTime);
            return true;
        }

        /// <summary>弹层里的“确定”：把编辑值写进起止时间并关闭弹层。不合法时不关，返回 false。</summary>
        public bool Confirm()
        {
            var preset = _pendingPreset;
            var source = preset != null ? TimeRangeChangeSource.Preset : TimeRangeChangeSource.Calendar;
            if (!Commit(EditStartTime, EditEndTime, source, preset))
            {
                return false;
            }

            SetCurrentValue(IsDropDownOpenProperty, ValueBoxes.FalseBox);
            return true;
        }

        /// <summary>丢掉未确定的修改并关闭弹层。</summary>
        public void Cancel()
        {
            SetCurrentValue(IsDropDownOpenProperty, ValueBoxes.FalseBox);
            SyncEditToCommitted();
        }

        #endregion

        #region 旧模板

        public override void OnApplyTemplate()
        {
            if (_TextBlockStart != null)
            {
                _TextBlockStart.PreviewMouseLeftButtonUp -= PopStartOpen_PreviewMouseLeftButtonUp;
            }
            if (_TextBlockEnd != null)
            {
                _TextBlockEnd.PreviewMouseLeftButtonUp -= PopEndOpen_PreviewMouseLeftButtonUp;
            }
            if (_StartCalendar != null)
            {
                _StartCalendar.DisplayDateTimeChanged -= _StartCalendar_DisplayDateTimeChanged;
            }
            if (_EndCalendar != null)
            {
                _EndCalendar.DisplayDateTimeChanged -= _EndCalendar_DisplayDateTimeChanged;
            }
            if (_PopStart != null)
            {
                _PopStart.PreviewKeyDown -= _PopStart_PreviewKeyDown;
                _PopStart.Opened -= PopStart_Opened;
            }
            if (_PopEnd != null)
            {
                _PopEnd.PreviewKeyDown -= _PopStart_PreviewKeyDown;
                _PopEnd.Opened -= PopEnd_Opened;
            }
            // 换模板（例如切换 Mode）时丢掉旧日历，新模板里再按需创建
            if (_StartCalendarHost != null) _StartCalendarHost.Child = null;
            if (_EndCalendarHost != null) _EndCalendarHost.Child = null;
            _StartCalendar = null;
            _EndCalendar = null;
            foreach (var radio in new[] { _RadioButton1, _RadioButton2, _RadioButton3 })
            {
                if (radio != null) radio.Checked -= _RadioButton_Checked;
            }

            base.OnApplyTemplate();

            _TextBlockStart = GetTemplateChild(ElementTextBlockStart) as TextBlock;
            if (_TextBlockStart != null)
            {
                _TextBlockStart.PreviewMouseLeftButtonUp += PopStartOpen_PreviewMouseLeftButtonUp;
            }
            _TextBlockEnd = GetTemplateChild(ElementTextBlockEnd) as TextBlock;
            if (_TextBlockEnd != null)
            {
                _TextBlockEnd.PreviewMouseLeftButtonUp += PopEndOpen_PreviewMouseLeftButtonUp;
            }

            _PopStart = GetTemplateChild(ElementPopStart) as Popup;
            if (_PopStart != null)
            {
                _PopStart.PreviewKeyDown += _PopStart_PreviewKeyDown;
                _PopStart.Opened += PopStart_Opened;
            }

            _PopEnd = GetTemplateChild(ElementPopEnd) as Popup;
            if (_PopEnd != null)
            {
                _PopEnd.PreviewKeyDown += _PopStart_PreviewKeyDown;
                _PopEnd.Opened += PopEnd_Opened;
            }

            // 兼容旧模板：模板里直接放了 StartCalendar / EndCalendar 时照旧使用
            _StartCalendar = GetTemplateChild("StartCalendar") as CalendarWithListClock;
            if (_StartCalendar != null)
            {
                _StartCalendar.DisplayDateTimeChanged += _StartCalendar_DisplayDateTimeChanged;
            }

            _EndCalendar = GetTemplateChild("EndCalendar") as CalendarWithListClock;
            if (_EndCalendar != null)
            {
                _EndCalendar.DisplayDateTimeChanged += _EndCalendar_DisplayDateTimeChanged;
            }

            // 只放宿主的模板，日历在第一次打开弹层时才创建（见 EnsureStartCalendar / EnsureEndCalendar）
            _StartCalendarHost = GetTemplateChild(ElementStartCalendarHost) as Decorator;
            _EndCalendarHost = GetTemplateChild(ElementEndCalendarHost) as Decorator;

            _RadioButton1 = GetTemplateChild("PART_RadioDay") as RadioButton;
            _RadioButton2 = GetTemplateChild("PART_RadioWeek") as RadioButton;
            _RadioButton3 = GetTemplateChild("PART_RadioMonth") as RadioButton;
            foreach (var radio in new[] { _RadioButton1, _RadioButton2, _RadioButton3 })
            {
                if (radio != null) radio.Checked += _RadioButton_Checked;
            }

            SyncLegacyRadios();
        }

        private void _PopStart_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key is Key.Enter or Key.Escape)
            {
                if (_PopStart != null) _PopStart.IsOpen = false;
                if (_PopEnd != null) _PopEnd.IsOpen = false;
                e.Handled = true;
            }
        }

        /// <summary>旧模板单选的 Tag（DAY / WEEK / MONTH）对应的快捷区间。</summary>
        private static string LegacyTagToKey(object tag) => tag?.ToString() switch
        {
            "DAY" => TimeRangePreset.TodayKey,
            "WEEK" => TimeRangePreset.Last7DaysKey,
            "MONTH" => TimeRangePreset.Last30DaysKey,
            _ => null
        };

        private void _RadioButton_Checked(object sender, RoutedEventArgs e)
        {
            if (_syncingRadios || sender is not RadioButton radio) return;
            var key = LegacyTagToKey(radio.Tag) ?? TimeRangePreset.TodayKey;
            var preset = _presets?.FirstOrDefault(p => p.Key == key) ?? key switch
            {
                TimeRangePreset.Last7DaysKey => TimeRangePreset.Last7Days(),
                TimeRangePreset.Last30DaysKey => TimeRangePreset.Last30Days(),
                _ => TimeRangePreset.Today()
            };

            // 一次写入起止、只发一次事件（以前先改结束再改开始，会连发两次，第一次可能结束早于开始）
            ApplyPreset(preset);
        }

        /// <summary>旧模板的单选跟着当前快捷区间走，打开弹层或手动改过时间后也看得出用的是哪一段。</summary>
        private void SyncLegacyRadios()
        {
            if (_RadioButton1 == null && _RadioButton2 == null && _RadioButton3 == null) return;
            _syncingRadios = true;
            try
            {
                foreach (var radio in new[] { _RadioButton1, _RadioButton2, _RadioButton3 })
                {
                    if (radio == null) continue;
                    var match = ActivePreset != null && LegacyTagToKey(radio.Tag) == ActivePreset.Key;
                    if (radio.IsChecked != match) radio.SetCurrentValue(ToggleButton.IsCheckedProperty, match);
                }
            }
            finally
            {
                _syncingRadios = false;
            }
        }

        private void _EndCalendar_DisplayDateTimeChanged(object sender, FunctionEventArgs<DateTime> e)
        {
            SetLegacyValue(EndTimeProperty, _EndCalendar.DisplayDateTime);
        }

        private void _StartCalendar_DisplayDateTimeChanged(object sender, FunctionEventArgs<DateTime> e)
        {
            SetLegacyValue(StartTimeProperty, _StartCalendar.DisplayDateTime);
        }

        /// <summary>
        ///     旧模板的日历改了一端：照旧直接写入（旧模板没有地方显示错误，结束早于开始时 HasError 为 True 供页面判断），
        ///     清掉快捷区间，只发一次事件。
        /// </summary>
        private void SetLegacyValue(DependencyProperty property, DateTime value)
        {
            if ((DateTime) GetValue(property) == value) return;
            _suppressChanged = true;
            SetCurrentValue(property, value);
            _suppressChanged = false;
            _applyingPreset = true;
            SetCurrentValue(ActivePresetProperty, null);
            _applyingPreset = false;
            SyncEditToCommitted();
            RaiseChanged(TimeRangeChangeSource.Calendar, null);
        }

        private void PopStart_Opened(object sender, EventArgs e) => EnsureStartCalendar();

        private void PopEnd_Opened(object sender, EventArgs e) => EnsureEndCalendar();

        private void EnsureStartCalendar()
        {
            if (_StartCalendar != null || _StartCalendarHost == null) return;
            _StartCalendar = CreateCalendar(StartTime);
            _StartCalendar.DisplayDateTimeChanged += _StartCalendar_DisplayDateTimeChanged;
            _StartCalendarHost.Child = _StartCalendar;
        }

        private void EnsureEndCalendar()
        {
            if (_EndCalendar != null || _EndCalendarHost == null) return;
            _EndCalendar = CreateCalendar(EndTime);
            _EndCalendar.DisplayDateTimeChanged += _EndCalendar_DisplayDateTimeChanged;
            _EndCalendarHost.Child = _EndCalendar;
        }

        /// <summary>
        ///     创建弹层里的日历 + 列表时钟，外观与原模板一致（背景 BorderBrush、前景跟随本控件），
        ///     并定位到当前时间（在挂事件之前设置，不会反写 StartTime / EndTime）
        /// </summary>
        private CalendarWithListClock CreateCalendar(DateTime value)
        {
            var calendar = new CalendarWithListClock();
            calendar.SetResourceReference(BackgroundProperty, "BorderBrush");
            calendar.SetBinding(ForegroundProperty, new System.Windows.Data.Binding(nameof(Foreground)) { Source = this });
            // 日历第一次显示时会取 SelectedDateTime，没有就用当前时间；不设的话一打开弹层时间就被改成“现在”
            calendar.SelectedDateTime = value;
            calendar.UPadtaSelectedDate(value);
            return calendar;
        }

        private void PopStartOpen_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_PopStart != null && _PopEnd != null)
            {
                EnsureStartCalendar();
                _StartCalendar?.UPadtaSelectedDate(StartTime);
                _PopStart.IsOpen = true;
                _PopEnd.IsOpen = false;
            }
        }

        private void PopEndOpen_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_PopStart != null && _PopEnd != null)
            {
                EnsureEndCalendar();
                _EndCalendar?.UPadtaSelectedDate(EndTime);
                _PopStart.IsOpen = false;
                _PopEnd.IsOpen = true;
            }
        }

        #endregion
    }
}
