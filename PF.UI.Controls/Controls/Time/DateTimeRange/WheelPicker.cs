using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using PF.UI.Shared.Data;

namespace PF.UI.Controls
{
    /// <summary>
    ///     一列滚轮：从 Minimum 到 Maximum 的整数，中间那一行是选中值。手指或鼠标拖动有惯性，松手吸附到整行；
    ///     鼠标滚轮、↑ ↓ 一次一行，点某一行直接选它。每行默认 44 px（触摸也好点）。
    /// </summary>
    [TemplatePart(Name = ElementScrollViewer, Type = typeof(System.Windows.Controls.ScrollViewer))]
    public class WheelPicker : Control
    {
        private const string ElementScrollViewer = "PART_ScrollViewer";

        public static readonly RoutedCommand SelectItemCommand = new(nameof(SelectItemCommand), typeof(WheelPicker));

        // 写全名：同一命名空间里还有库自己的 ScrollViewer，模板里用的是 WPF 的，写简称会取不到
        private System.Windows.Controls.ScrollViewer _scrollViewer;
        private readonly DispatcherTimer _snapTimer;
        private bool _scrollingByCode;

        static WheelPicker()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(WheelPicker), new FrameworkPropertyMetadata(typeof(WheelPicker)));
            FocusableProperty.OverrideMetadata(typeof(WheelPicker), new FrameworkPropertyMetadata(ValueBoxes.TrueBox));
        }

        public WheelPicker()
        {
            SetValue(ItemsPropertyKey, new ObservableCollection<WheelPickerItem>());
            _snapTimer = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(140) };
            _snapTimer.Tick += (_, _) =>
            {
                _snapTimer.Stop();
                SnapToNearest();
            };
            CommandBindings.Add(new CommandBinding(SelectItemCommand, (_, e) =>
            {
                if (e.Parameter is WheelPickerItem item) SetCurrentValue(ValueProperty, item.Value);
            }));
            Unloaded += (_, _) => _snapTimer.Stop();
            RebuildItems();
        }

        #region 属性

        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
            nameof(Minimum), typeof(int), typeof(WheelPicker), new PropertyMetadata(0, OnRangeChanged));

        public int Minimum
        {
            get => (int) GetValue(MinimumProperty);
            set => SetValue(MinimumProperty, value);
        }

        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            nameof(Maximum), typeof(int), typeof(WheelPicker), new PropertyMetadata(59, OnRangeChanged));

        public int Maximum
        {
            get => (int) GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var w = (WheelPicker) d;
            w.RebuildItems();
            w.CoerceValue(ValueProperty);
            w.ScrollToValue();
        }

        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value), typeof(int), typeof(WheelPicker),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged, CoerceValueCallback));

        /// <summary>选中的值，自动限制在 Minimum～Maximum。</summary>
        public int Value
        {
            get => (int) GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        private static object CoerceValueCallback(DependencyObject d, object baseValue)
        {
            var w = (WheelPicker) d;
            var v = (int) baseValue;
            return Math.Max(w.Minimum, Math.Min(Math.Max(w.Minimum, w.Maximum), v));
        }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var w = (WheelPicker) d;
            w.UpdateSelection();
            w.ScrollToValue();
        }

        public static readonly DependencyProperty ItemFormatProperty = DependencyProperty.Register(
            nameof(ItemFormat), typeof(string), typeof(WheelPicker), new PropertyMetadata("00", (d, _) => ((WheelPicker) d).RebuildItems()));

        /// <summary>每行文字的格式，默认 00（补零到两位）。</summary>
        public string ItemFormat
        {
            get => (string) GetValue(ItemFormatProperty);
            set => SetValue(ItemFormatProperty, value);
        }

        public static readonly DependencyProperty ItemHeightProperty = DependencyProperty.Register(
            nameof(ItemHeight), typeof(double), typeof(WheelPicker), new PropertyMetadata(44.0, (d, _) =>
            {
                ((WheelPicker) d).UpdateLayoutParts();
                ((WheelPicker) d).ScrollToValue();
            }));

        /// <summary>每行高度，默认 44。</summary>
        public double ItemHeight
        {
            get => (double) GetValue(ItemHeightProperty);
            set => SetValue(ItemHeightProperty, value);
        }

        public static readonly DependencyProperty VisibleCountProperty = DependencyProperty.Register(
            nameof(VisibleCount), typeof(int), typeof(WheelPicker), new PropertyMetadata(5, (d, _) => ((WheelPicker) d).UpdateLayoutParts()));

        private static readonly DependencyPropertyKey ViewportHeightPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(ViewportHeight), typeof(double), typeof(WheelPicker), new PropertyMetadata(220.0));

        /// <summary>可见区域高度 = VisibleCount × ItemHeight（模板用）。</summary>
        public static readonly DependencyProperty ViewportHeightProperty = ViewportHeightPropertyKey.DependencyProperty;

        public double ViewportHeight => (double) GetValue(ViewportHeightProperty);

        private static readonly DependencyPropertyKey EdgePaddingPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(EdgePadding), typeof(Thickness), typeof(WheelPicker), new PropertyMetadata(new Thickness(0, 88, 0, 88)));

        /// <summary>上下留白，让第一行和最后一行也能滚到中间（模板用）。</summary>
        public static readonly DependencyProperty EdgePaddingProperty = EdgePaddingPropertyKey.DependencyProperty;

        public Thickness EdgePadding => (Thickness) GetValue(EdgePaddingProperty);

        private void UpdateLayoutParts()
        {
            var count = Math.Max(1, VisibleCount | 1);
            SetValue(ViewportHeightPropertyKey, count * ItemHeight);
            var edge = count / 2 * ItemHeight;
            SetValue(EdgePaddingPropertyKey, new Thickness(0, edge, 0, edge));
        }

        /// <summary>同时显示几行（奇数），默认 5。</summary>
        public int VisibleCount
        {
            get => (int) GetValue(VisibleCountProperty);
            set => SetValue(VisibleCountProperty, value);
        }

        private static readonly DependencyPropertyKey ItemsPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(Items), typeof(ObservableCollection<WheelPickerItem>), typeof(WheelPicker), new PropertyMetadata(null));

        public static readonly DependencyProperty ItemsProperty = ItemsPropertyKey.DependencyProperty;

        /// <summary>各行（模板绑定用）。</summary>
        public ObservableCollection<WheelPickerItem> Items => (ObservableCollection<WheelPickerItem>) GetValue(ItemsProperty);

        #endregion

        private void RebuildItems()
        {
            var items = Items;
            if (items == null) return;
            items.Clear();
            var format = string.IsNullOrEmpty(ItemFormat) ? "00" : ItemFormat;
            for (var v = Minimum; v <= Maximum; v++)
            {
                items.Add(new WheelPickerItem(v, v.ToString(format, CultureInfo.CurrentCulture)) { IsSelected = v == Value });
            }
        }

        private void UpdateSelection()
        {
            foreach (var item in Items) item.IsSelected = item.Value == Value;
        }

        public override void OnApplyTemplate()
        {
            if (_scrollViewer != null) _scrollViewer.ScrollChanged -= ScrollViewer_ScrollChanged;
            base.OnApplyTemplate();
            _scrollViewer = GetTemplateChild(ElementScrollViewer) as System.Windows.Controls.ScrollViewer;
            if (_scrollViewer != null)
            {
                _scrollViewer.ScrollChanged += ScrollViewer_ScrollChanged;
                // 触摸拖到头时不让整个窗口跟着弹
                _scrollViewer.ManipulationBoundaryFeedback += (_, e) => e.Handled = true;
                _scrollViewer.Loaded += (_, _) => ScrollToValue();
            }
        }

        private void ScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (e.ExtentHeightChange != 0 || e.ViewportHeightChange != 0)
            {
                // 各行刚排好（弹层第一次打开时，Loaded 那次滚动早于各行生成）或行数变了：重新对到选中值，不当成拖动
                ScrollToValue();
                return;
            }

            if (_scrollingByCode || e.VerticalChange == 0) return;

            // 拖动、惯性滚动停下后吸附到最近的一行
            _snapTimer.Stop();
            _snapTimer.Start();
        }

        private void SnapToNearest()
        {
            if (_scrollViewer == null || ItemHeight <= 0) return;
            if (Mouse.LeftButton == MouseButtonState.Pressed || TouchesCaptured != null && System.Linq.Enumerable.Any(TouchesCaptured))
            {
                // 还按着：等松手
                _snapTimer.Start();
                return;
            }

            var index = (int) Math.Round(_scrollViewer.VerticalOffset / ItemHeight);
            var value = Math.Max(Minimum, Math.Min(Maximum, Minimum + index));
            if (value != Value) SetCurrentValue(ValueProperty, value);
            else ScrollToValue();
        }

        private void ScrollToValue()
        {
            if (_scrollViewer == null) return;
            _scrollingByCode = true;
            try
            {
                _scrollViewer.ScrollToVerticalOffset((Value - Minimum) * ItemHeight);
            }
            finally
            {
                // 偏移变化的 ScrollChanged 在布局后才来，延后清掉标记
                Dispatcher.BeginInvoke(new Action(() => _scrollingByCode = false), DispatcherPriority.Background);
            }
        }

        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
        {
            base.OnPreviewMouseWheel(e);
            Step(e.Delta > 0 ? -1 : 1);
            e.Handled = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.Key)
            {
                case Key.Up:
                    Step(-1);
                    e.Handled = true;
                    break;
                case Key.Down:
                    Step(1);
                    e.Handled = true;
                    break;
                case Key.PageUp:
                    Step(-5);
                    e.Handled = true;
                    break;
                case Key.PageDown:
                    Step(5);
                    e.Handled = true;
                    break;
            }
        }

        private void Step(int delta) => SetCurrentValue(ValueProperty, Math.Max(Minimum, Math.Min(Maximum, Value + delta)));
    }

    /// <summary>滚轮里的一行。</summary>
    public class WheelPickerItem : System.ComponentModel.INotifyPropertyChanged
    {
        private bool _isSelected;

        public WheelPickerItem(int value, string text)
        {
            Value = value;
            Text = text;
        }

        public int Value { get; }

        public string Text { get; }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }

        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
    }

    /// <summary>
    ///     年、月、日、时、分（秒）几列滚轮组成的日期时间选择，给触摸屏用。Value 改动立即写回；
    ///     换月份时“日”的范围跟着变。ShowSeconds=False 时不显示秒（秒保持原值）。
    /// </summary>
    public class DateTimeWheel : Control
    {
        private bool _syncing;

        static DateTimeWheel()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(DateTimeWheel), new FrameworkPropertyMetadata(typeof(DateTimeWheel)));
        }

        public DateTimeWheel()
        {
            // 默认值在程序启动时定死，跨年后新打开的要能选到明年
            SetCurrentValue(MaxYearProperty, DateTime.Today.Year + 1);
            SyncParts(DateTime.Today);
        }

        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value), typeof(DateTime), typeof(DateTimeWheel),
            new FrameworkPropertyMetadata(default(DateTime), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, e) => ((DateTimeWheel) d).SyncParts((DateTime) e.NewValue)));

        public DateTime Value
        {
            get => (DateTime) GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public static readonly DependencyProperty ShowSecondsProperty = DependencyProperty.Register(
            nameof(ShowSeconds), typeof(bool), typeof(DateTimeWheel), new PropertyMetadata(ValueBoxes.TrueBox));

        public bool ShowSeconds
        {
            get => (bool) GetValue(ShowSecondsProperty);
            set => SetValue(ShowSecondsProperty, ValueBoxes.BooleanBox(value));
        }

        public static readonly DependencyProperty MinYearProperty = DependencyProperty.Register(
            nameof(MinYear), typeof(int), typeof(DateTimeWheel), new PropertyMetadata(DateTime.Today.Year - 10));

        /// <summary>年份滚轮的最小值，默认今年往前 10 年。</summary>
        public int MinYear
        {
            get => (int) GetValue(MinYearProperty);
            set => SetValue(MinYearProperty, value);
        }

        public static readonly DependencyProperty MaxYearProperty = DependencyProperty.Register(
            nameof(MaxYear), typeof(int), typeof(DateTimeWheel), new PropertyMetadata(DateTime.Today.Year + 1));

        /// <summary>年份滚轮的最大值，默认明年。</summary>
        public int MaxYear
        {
            get => (int) GetValue(MaxYearProperty);
            set => SetValue(MaxYearProperty, value);
        }

        private static DependencyProperty Part(string name, int defaultValue) => DependencyProperty.Register(
            name, typeof(int), typeof(DateTimeWheel),
            new FrameworkPropertyMetadata(defaultValue, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, _) => ((DateTimeWheel) d).OnPartChanged()));

        public static readonly DependencyProperty YearProperty = Part(nameof(Year), DateTime.Today.Year);
        public static readonly DependencyProperty MonthProperty = Part(nameof(Month), 1);
        public static readonly DependencyProperty DayProperty = Part(nameof(Day), 1);
        public static readonly DependencyProperty HourProperty = Part(nameof(Hour), 0);
        public static readonly DependencyProperty MinuteProperty = Part(nameof(Minute), 0);
        public static readonly DependencyProperty SecondProperty = Part(nameof(Second), 0);

        public int Year { get => (int) GetValue(YearProperty); set => SetValue(YearProperty, value); }
        public int Month { get => (int) GetValue(MonthProperty); set => SetValue(MonthProperty, value); }
        public int Day { get => (int) GetValue(DayProperty); set => SetValue(DayProperty, value); }
        public int Hour { get => (int) GetValue(HourProperty); set => SetValue(HourProperty, value); }
        public int Minute { get => (int) GetValue(MinuteProperty); set => SetValue(MinuteProperty, value); }
        public int Second { get => (int) GetValue(SecondProperty); set => SetValue(SecondProperty, value); }

        private static readonly DependencyPropertyKey DaysInMonthPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(DaysInMonth), typeof(int), typeof(DateTimeWheel), new PropertyMetadata(31));

        /// <summary>当前月份的天数（“日”滚轮的最大值）。</summary>
        public static readonly DependencyProperty DaysInMonthProperty = DaysInMonthPropertyKey.DependencyProperty;

        public int DaysInMonth => (int) GetValue(DaysInMonthProperty);

        private void SyncParts(DateTime value)
        {
            if (_syncing) return;
            if (value == default) value = DateTime.Today;
            _syncing = true;
            try
            {
                if (value.Year < MinYear) SetCurrentValue(MinYearProperty, value.Year);
                if (value.Year > MaxYear) SetCurrentValue(MaxYearProperty, value.Year);
                SetValue(DaysInMonthPropertyKey, DateTime.DaysInMonth(value.Year, value.Month));
                SetCurrentValue(YearProperty, value.Year);
                SetCurrentValue(MonthProperty, value.Month);
                SetCurrentValue(DayProperty, value.Day);
                SetCurrentValue(HourProperty, value.Hour);
                SetCurrentValue(MinuteProperty, value.Minute);
                SetCurrentValue(SecondProperty, value.Second);
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnPartChanged()
        {
            if (_syncing) return;
            var year = Math.Max(1, Math.Min(9999, Year));
            var month = Math.Max(1, Math.Min(12, Month));
            var days = DateTime.DaysInMonth(year, month);
            SetValue(DaysInMonthPropertyKey, days);
            var day = Math.Max(1, Math.Min(days, Day));
            var value = new DateTime(year, month, day, Math.Max(0, Math.Min(23, Hour)), Math.Max(0, Math.Min(59, Minute)), Math.Max(0, Math.Min(59, Second)), Value.Kind);
            _syncing = true;
            try
            {
                if (Day != day) SetCurrentValue(DayProperty, day);
                SetCurrentValue(ValueProperty, value);
            }
            finally
            {
                _syncing = false;
            }
        }
    }
}
