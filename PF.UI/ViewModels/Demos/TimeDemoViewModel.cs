using System;
using System.Collections.ObjectModel;
using Prism.Mvvm;

namespace PF.UI.ViewModels.Demos
{
    public class TimeDemoViewModel : DemoViewModelBase
    {
        public ObservableCollection<DemoTocItem> TocItems { get; } = new()
        {
            new DemoTocItem { Anchor = "FlipClock",     Title = "FlipClock",     Sub = "翻转数字时钟" },
            new DemoTocItem { Anchor = "Clock",         Title = "Clock",         Sub = "圆形 / 列表时钟" },
            new DemoTocItem { Anchor = "Pickers",       Title = "Pickers",       Sub = "TimePicker · DateTimePicker" },
            new DemoTocItem { Anchor = "DateTimeRange", Title = "范围选择",      Sub = "DateTimeSelector" },
            new DemoTocItem { Anchor = "CalendarWithClock", Title = "CalendarWithClock", Sub = "日历 + 圆形时钟" },
            new DemoTocItem { Anchor = "ListClock",     Title = "CalendarWithListClock", Sub = "日历 + 列表时钟" },
        };

        private string _lastResult = "与下方控件交互查看效果...";
        public string LastResult
        {
            get => _lastResult;
            set => SetProperty(ref _lastResult, value);
        }

        // ===== TimePicker =====
        private DateTime? _pickerTime;
        public DateTime? PickerTime
        {
            get => _pickerTime;
            set
            {
                if (SetProperty(ref _pickerTime, value) && value.HasValue)
                    LastResult = $"TimePicker: {value:HH:mm:ss}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        // ===== DateTimePicker =====
        private DateTime? _pickerDateTime;
        public DateTime? PickerDateTime
        {
            get => _pickerDateTime;
            set
            {
                if (SetProperty(ref _pickerDateTime, value) && value.HasValue)
                    LastResult = $"DateTimePicker: {value:yyyy-MM-dd HH:mm}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        // ===== DateTimeSelector =====
        private DateTime _startTime = DateTime.Today;
        public DateTime StartTime
        {
            get => _startTime;
            set
            {
                if (SetProperty(ref _startTime, value))
                    LastResult = $"Range: {value:MM-dd HH:mm} → {_endTime:MM-dd HH:mm}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        private DateTime _endTime = DateTime.Today.AddDays(7);
        public DateTime EndTime
        {
            get => _endTime;
            set
            {
                if (SetProperty(ref _endTime, value))
                    LastResult = $"Range: {_startTime:MM-dd HH:mm} → {value:MM-dd HH:mm}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        // ===== DateTimeSelector 3.0 的 Range / Compact 外观 =====
        private DateTime _rangeStart = DateTime.Today;
        public DateTime RangeStart
        {
            get => _rangeStart;
            set
            {
                if (SetProperty(ref _rangeStart, value))
                    LastResult = $"Range 模式: {value:MM-dd HH:mm:ss} → {_rangeEnd:MM-dd HH:mm:ss}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        private DateTime _rangeEnd = DateTime.Today.AddDays(1).AddSeconds(-1);
        public DateTime RangeEnd
        {
            get => _rangeEnd;
            set
            {
                if (SetProperty(ref _rangeEnd, value))
                    LastResult = $"Range 模式: {_rangeStart:MM-dd HH:mm:ss} → {value:MM-dd HH:mm:ss}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        private DateTime _shiftStart = DateTime.Today;
        public DateTime ShiftStart
        {
            get => _shiftStart;
            set
            {
                if (SetProperty(ref _shiftStart, value))
                    LastResult = $"Shift 模式: {value:MM-dd HH:mm} → {_shiftEnd:MM-dd HH:mm}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        private DateTime _shiftEnd = DateTime.Today.AddDays(1).AddSeconds(-1);
        public DateTime ShiftEnd
        {
            get => _shiftEnd;
            set
            {
                if (SetProperty(ref _shiftEnd, value))
                    LastResult = $"Shift 模式: {_shiftStart:MM-dd HH:mm} → {value:MM-dd HH:mm}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        private DateTime _touchStart = DateTime.Today;
        public DateTime TouchStart
        {
            get => _touchStart;
            set
            {
                if (SetProperty(ref _touchStart, value))
                    LastResult = $"Touch 模式: {value:MM-dd HH:mm} → {_touchEnd:MM-dd HH:mm}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        private DateTime _touchEnd = DateTime.Today.AddDays(1).AddSeconds(-1);
        public DateTime TouchEnd
        {
            get => _touchEnd;
            set
            {
                if (SetProperty(ref _touchEnd, value))
                    LastResult = $"Touch 模式: {_touchStart:MM-dd HH:mm} → {value:MM-dd HH:mm}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        private bool _limitRangeSpan;
        /// <summary>演示 MaxSpan：勾选后 Range 模式最长 7 天，超过时提示并且不生效。</summary>
        public bool LimitRangeSpan
        {
            get => _limitRangeSpan;
            set
            {
                if (SetProperty(ref _limitRangeSpan, value))
                    RaisePropertyChanged(nameof(RangeMaxSpan));
            }
        }

        public TimeSpan? RangeMaxSpan => _limitRangeSpan ? TimeSpan.FromDays(7) : null;

        private DateTime _compactStart = DateTime.Today;
        public DateTime CompactStart
        {
            get => _compactStart;
            set
            {
                if (SetProperty(ref _compactStart, value))
                    LastResult = $"Compact 模式: {value:MM-dd HH:mm} → {_compactEnd:MM-dd HH:mm}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        private DateTime _compactEnd = DateTime.Today.AddDays(1).AddSeconds(-1);
        public DateTime CompactEnd
        {
            get => _compactEnd;
            set
            {
                if (SetProperty(ref _compactEnd, value))
                    LastResult = $"Compact 模式: {_compactStart:MM-dd HH:mm} → {value:MM-dd HH:mm}  ({DateTime.Now:HH:mm:ss})";
            }
        }

        public const string XamlDateTimeSelectorModes = @"<!-- 3.0：同一个控件，Mode 换外观；起止、快捷区间、校验逻辑完全一样 -->

<!-- 方案 A：一体化区间框。框里直接逐段键入；弹层里选好点“确定”才生效 -->
<pf:DateTimeSelector Mode=""Range""
    StartTime=""{Binding StartTime, Mode=TwoWay}""
    EndTime=""{Binding EndTime, Mode=TwoWay}""
    MaxSpan=""93.00:00:00"" />          <!-- 最长 93 天，超过时提示并且不生效；默认不限 -->

<!-- 方案 D：紧凑胶囊，适合筛选工具栏 -->
<pf:DateTimeSelector Mode=""Compact"" ShowSeconds=""False"" />

<!-- 方案 C：班次时间轴（班次也可以在程序启动时设 DateTimeSelector.DefaultShifts，所有页面共用） -->
<pf:DateTimeSelector Mode=""Shift"">
    <pf:DateTimeSelector.Shifts>
        <pf:ShiftDefinition Key=""A"" Name=""早班"" Start=""08:00:00"" End=""20:00:00"" />
        <pf:ShiftDefinition Key=""N"" Name=""夜班"" Start=""20:00:00"" End=""08:00:00"" />
    </pf:DateTimeSelector.Shifts>
</pf:DateTimeSelector>

<!-- 方案 E：触摸滚轮；Split 也可以 UseWheelPopup=""True"" 改用滚轮弹层 -->
<pf:DateTimeSelector Mode=""Touch"" />

// 后台代码：查询前让“近 7 天”这类快捷区间跟上当前时间
selector.RefreshPreset();

// 后台代码：班次（本班、上一班）在程序启动时配一次，跨午夜的夜班算在开始那天
DateTimeSelector.DefaultShifts.Add(new ShiftDefinition(""A"", ""早班"", TimeSpan.FromHours(8), TimeSpan.FromHours(20)));
DateTimeSelector.DefaultShifts.Add(new ShiftDefinition(""N"", ""夜班"", TimeSpan.FromHours(20), TimeSpan.FromHours(8)));";

        public const string XamlFlipClock = @"<!-- FlipClock — 内置 DispatcherTimer 每 200ms 自动刷新 DateTime.Now -->
<pf:FlipClock />

<!-- 也可手动设置 DisplayTime -->
<pf:FlipClock DisplayTime=""{Binding SomeDateTime}"" />";

        public const string XamlClock = @"<!-- Clock — 圆形表盘，点击/拖转选时间 -->
<pf:Clock Width=""240"" ShowConfirmButton=""True""
          SelectedTime=""{Binding SelectedTime, Mode=TwoWay}"" />

<!-- ListClock — 三列滚动列表选时/分/秒 -->
<pf:ListClock Width=""220"" ShowConfirmButton=""True""
              SelectedTime=""{Binding SelectedTime, Mode=TwoWay}"" />

<!-- ClockBase 公共属性 -->
<!-- TimeFormat=""HH:mm:ss""（默认） -->
<!-- ShowConfirmButton=""True/False""  SelectedTime=""DateTime?"" -->
<!-- DisplayTime=""DateTime""（当前显示时间） -->";

        public const string XamlPickers = @"<!-- TimePicker — 文本框 + 弹出 Clock 选时间 -->
<pf:TimePicker Width=""220""
               SelectedTime=""{Binding PickerTime, Mode=TwoWay}"" />

<!-- DateTimePicker — 文本框 + 弹出 CalendarWithClock -->
<pf:DateTimePicker Width=""220""
                   SelectedDateTime=""{Binding PickerDateTime, Mode=TwoWay}"" />

<!-- 原生 WPF DatePicker（自动应用 PF 主题） -->
<DatePicker Width=""220"" />";

        public const string XamlDateTimeRange = @"<!-- DateTimeSelector — 起止时间范围选择器（默认 Mode=Split）-->
<!-- 卡片：Style=""{StaticResource DateTimeSelectorCardStyle}""；和 2.x 完全一样：Style=""{StaticResource DateTimeSelectorLegacyStyle}"" -->
<pf:DateTimeSelector
    StartTime=""{Binding StartTime, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}""
    EndTime=""{Binding EndTime, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}"" />";

        public const string XamlCalendarWithClock = @"<!-- CalendarWithClock — 日历 + 圆形时钟组合面板 -->
<pf:CalendarWithClock ShowConfirmButton=""True""
                      SelectedDateTime=""{Binding PickerDateTime, Mode=TwoWay}"" />

<!-- 不需要确认步骤时关掉按钮，选中即生效 -->
<pf:CalendarWithClock ShowConfirmButton=""False"" />

<!-- 3.0 起 ClockMode 选时钟样式：Dial（表盘，默认）/ List（三列列表）。
     日历和时钟在第一次显示时才创建；CalendarWithListClock 等同于 ClockMode=""List"" -->
<pf:CalendarWithClock ClockMode=""List"" ShowConfirmButton=""True"" />

<!-- 表头的年月与星期名取自当前区域性，切换语言时会一起变；
     控件内部不写死 Language / FirstDayOfWeek，交由 CultureInfo 决定 -->";

        public const string XamlListClock = @"<!-- CalendarWithListClock — 日历 + 列表式时钟（更紧凑，适合小屏）-->
<pf:CalendarWithListClock ShowConfirmButton=""True""
                          SelectedDateTime=""{Binding PickerDateTime, Mode=TwoWay}"" />

<!-- 与 CalendarWithClock 的区别：
     CalendarWithClock    → 圆形表盘（Clock），视觉直观但占用空间较大
     CalendarWithListClock → 列表滚动（ListClock），紧凑，适合窄面板
     两者均支持 ShowConfirmButton、SelectedDateTime、DateTimeFormat 属性 -->";
    }
}
