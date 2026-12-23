using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

/// <summary>日历时钟里时间部分的样式。</summary>
public enum CalendarClockMode
{
    /// <summary>表盘时钟（Clock）。</summary>
    Dial,

    /// <summary>时 / 分 / 秒三列列表（ListClock）。</summary>
    List
}

/// <summary>
///     日历 + 时钟。3.0 起与 CalendarWithListClock 合并为一个类：用 <see cref="ClockMode"/> 选表盘或列表；
///     CalendarWithListClock 保留为薄壳（ClockMode 默认 List、使用原来的列表样式），旧代码不用改。
///     日历和时钟在第一次用到时才创建。
/// </summary>
[TemplatePart(Name = ElementButtonConfirm, Type = typeof(Button))]
[TemplatePart(Name = ElementClockPresenter, Type = typeof(ContentPresenter))]
[TemplatePart(Name = ElementCalendarPresenter, Type = typeof(ContentPresenter))]
public class CalendarWithClock : Control
{
    #region Constants

    private const string ElementButtonConfirm = "PART_ButtonConfirm";

    private const string ElementClockPresenter = "PART_ClockPresenter";

    private const string ElementCalendarPresenter = "PART_CalendarPresenter";

    #endregion Constants

    #region Data

    private ContentPresenter _clockPresenter;

    private ContentPresenter _calendarPresenter;

    private ClockBase _clock;

    private Calendar _calendar;

    private Button _buttonConfirm;

    private bool _isLoaded;

    /// <summary>正在把 DisplayDateTime 同步给日历和时钟（列表模式）。</summary>
    private bool _syncingParts;

    private IDictionary<DependencyProperty, bool> _isHandlerSuspended;

    #endregion Data

    #region Public Events

    public static readonly RoutedEvent SelectedDateTimeChangedEvent =
        EventManager.RegisterRoutedEvent("SelectedDateTimeChanged", RoutingStrategy.Direct,
            typeof(EventHandler<FunctionEventArgs<DateTime?>>), typeof(CalendarWithClock));

    public event EventHandler<FunctionEventArgs<DateTime?>> SelectedDateTimeChanged
    {
        add => AddHandler(SelectedDateTimeChangedEvent, value);
        remove => RemoveHandler(SelectedDateTimeChangedEvent, value);
    }

    public event EventHandler<FunctionEventArgs<DateTime>> DisplayDateTimeChanged;

    public event Action Confirmed;

    #endregion Public Events

    public CalendarWithClock()
    {
        Loaded += (s, e) =>
        {
            if (_isLoaded) return;
            _isLoaded = true;

            // DisplayDateTime 由外面绑定且已经有值（DateTimeSelector 的弹层）：以它为准，不能改成当前时间再写回去
            if (SelectedDateTime == null && DisplayDateTime != DateTime.MinValue &&
                BindingOperations.IsDataBound(this, DisplayDateTimeProperty)) return;

            DisplayDateTime = SelectedDateTime ?? DateTime.Now;
        };
    }

    #region Public Properties

    public static readonly DependencyProperty ClockModeProperty = DependencyProperty.Register(
        nameof(ClockMode), typeof(CalendarClockMode), typeof(CalendarWithClock),
        new PropertyMetadata(CalendarClockMode.Dial, OnClockModeChanged));

    /// <summary>时间部分用表盘还是列表，默认表盘。</summary>
    public CalendarClockMode ClockMode
    {
        get => (CalendarClockMode) GetValue(ClockModeProperty);
        set => SetValue(ClockModeProperty, value);
    }

    private static void OnClockModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctl = (CalendarWithClock) d;
        if (ctl._clock == null) return;

        // 已经创建过时钟：换成另一种，并保留当前时间
        var time = ctl._clock.DisplayTime;
        ctl._clock.DisplayTimeChanged -= ctl.Clock_DisplayTimeChanged;
        ctl._clock = null;
        ctl.EnsureParts();
        ctl._clock!.SelectedTime = time;
        if (ctl._clockPresenter != null)
        {
            ctl._clockPresenter.Content = ctl._clock;
        }
    }

    public static readonly DependencyProperty DateTimeFormatProperty = DependencyProperty.Register(
        nameof(DateTimeFormat), typeof(string), typeof(CalendarWithClock), new PropertyMetadata("yyyy-MM-dd HH:mm:ss"));

    public string DateTimeFormat
    {
        get => (string) GetValue(DateTimeFormatProperty);
        set => SetValue(DateTimeFormatProperty, value);
    }

    public static readonly DependencyProperty ShowConfirmButtonProperty = DependencyProperty.Register(
        nameof(ShowConfirmButton), typeof(bool), typeof(CalendarWithClock), new PropertyMetadata(ValueBoxes.FalseBox));

    public bool ShowConfirmButton
    {
        get => (bool) GetValue(ShowConfirmButtonProperty);
        set => SetValue(ShowConfirmButtonProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty SelectedDateTimeProperty = DependencyProperty.Register(
        nameof(SelectedDateTime), typeof(DateTime?), typeof(CalendarWithClock), new PropertyMetadata(default(DateTime?), OnSelectedDateTimeChanged));

    private static void OnSelectedDateTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctl = (CalendarWithClock) d;
        var v = (DateTime?) e.NewValue;
        ctl.OnSelectedDateTimeChanged(new FunctionEventArgs<DateTime?>(SelectedDateTimeChangedEvent, ctl)
        {
            Info = v
        });
    }

    public DateTime? SelectedDateTime
    {
        get => (DateTime?) GetValue(SelectedDateTimeProperty);
        set => SetValue(SelectedDateTimeProperty, value);
    }

    public static readonly DependencyProperty DisplayDateTimeProperty = DependencyProperty.Register(
        nameof(DisplayDateTime), typeof(DateTime), typeof(CalendarWithClock), new FrameworkPropertyMetadata(DateTime.MinValue, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDisplayDateTimeChanged));

    private static void OnDisplayDateTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctl = (CalendarWithClock) d;
        var v = (DateTime) e.NewValue;
        ctl.EnsureParts();

        if (ctl.ClockMode == CalendarClockMode.List)
        {
            // 列表模式沿用原 CalendarWithListClock 的行为：用户在日历或列表上改动时也触发 DisplayDateTimeChanged
            // 日历的选中日期也要跟上：否则打开时没有高亮日期，只改时分秒也不生效。
            // 同步期间日历、时钟的变化不回写（逐个设置时中间值是旧日期 + 新时间）
            var syncing = ctl._syncingParts;
            ctl._syncingParts = true;
            try
            {
                ctl._clock.SelectedTime = v;
                ctl._calendar.SelectedDate = v == DateTime.MinValue ? null : v.Date;
                ctl._calendar.DisplayDate = v;
            }
            finally
            {
                ctl._syncingParts = syncing;
            }

            ctl.OnDisplayDateTimeChanged(new FunctionEventArgs<DateTime>(v));
            return;
        }

        if (ctl.IsHandlerSuspended(DisplayDateTimeProperty)) return;
        ctl._clock.SelectedTime = v;
        ctl._calendar.SelectedDate = v;
        ctl._calendar.DisplayDate = v;
        ctl.OnDisplayDateTimeChanged(new FunctionEventArgs<DateTime>(v));
    }

    public DateTime DisplayDateTime
    {
        get => (DateTime) GetValue(DisplayDateTimeProperty);
        set => SetValue(DisplayDateTimeProperty, value);
    }

    #endregion

    #region Public Methods

    public override void OnApplyTemplate()
    {
        if (_buttonConfirm != null)
        {
            _buttonConfirm.Click -= ButtonConfirm_OnClick;
        }

        base.OnApplyTemplate();

        _buttonConfirm = GetTemplateChild(ElementButtonConfirm) as Button;
        _clockPresenter = GetTemplateChild(ElementClockPresenter) as ContentPresenter;
        _calendarPresenter = GetTemplateChild(ElementCalendarPresenter) as ContentPresenter;

        CheckNull();
        EnsureParts();

        _clockPresenter!.Content = _clock;
        _calendarPresenter!.Content = _calendar;

        // 列表样式的模板没有确认按钮
        if (_buttonConfirm != null)
        {
            _buttonConfirm.Click += ButtonConfirm_OnClick;
        }
    }

    /// <summary>同时设置日历选中日期和时钟时间（原 CalendarWithListClock 的方法，名称保持不变以兼容）。</summary>
    public void UPadtaSelectedDate(DateTime dateTime)
    {
        EnsureParts();
        _calendar.SelectedDate = dateTime;
        _clock.SelectedTime = dateTime;
    }

    #endregion

    #region Protected Methods

    protected virtual void OnSelectedDateTimeChanged(FunctionEventArgs<DateTime?> e) => RaiseEvent(e);

    protected virtual void OnDisplayDateTimeChanged(FunctionEventArgs<DateTime> e)
    {
        var handler = DisplayDateTimeChanged;
        handler?.Invoke(this, e);
    }

    #endregion Protected Methods

    #region Private Methods

    private void SetIsHandlerSuspended(DependencyProperty property, bool value)
    {
        if (value)
        {
            _isHandlerSuspended ??= new Dictionary<DependencyProperty, bool>(2);
            _isHandlerSuspended[property] = true;
        }
        else
        {
            _isHandlerSuspended?.Remove(property);
        }
    }

    private void SetValueNoCallback(DependencyProperty property, object value)
    {
        SetIsHandlerSuspended(property, true);
        try
        {
            SetCurrentValue(property, value);
        }
        finally
        {
            SetIsHandlerSuspended(property, false);
        }
    }

    private bool IsHandlerSuspended(DependencyProperty property)
    {
        return _isHandlerSuspended != null && _isHandlerSuspended.ContainsKey(property);
    }

    private void CheckNull()
    {
        if (_clockPresenter == null || _calendarPresenter == null) throw new Exception();
    }

    private void ButtonConfirm_OnClick(object sender, RoutedEventArgs e)
    {
        SelectedDateTime = DisplayDateTime;
        Confirmed?.Invoke();
    }

    /// <summary>第一次用到时创建日历和时钟（种类由 ClockMode 决定）。</summary>
    private void EnsureParts()
    {
        var isList = ClockMode == CalendarClockMode.List;

        if (_clock == null)
        {
            _clock = isList ? new ListClock() : new Clock();
            _clock.BorderThickness = new Thickness();
            _clock.Background = Brushes.Transparent;
            TitleElement.SetBackground(_clock, Brushes.Transparent);
            _clock.DisplayTimeChanged += Clock_DisplayTimeChanged;
        }

        if (_calendar == null)
        {
            // 不要在这里写死 Language 与 FirstDayOfWeek：Calendar 一旦被显式赋过 Language，
            // 切换语言时表头的年月与星期名就不再跟随当前区域性。
            _calendar = new Calendar
            {
                BorderThickness = new Thickness(),
                Background = Brushes.Transparent,
                Focusable = false
            };
            if (isList)
            {
                _calendar.DisplayMode = CalendarMode.Month;
                _calendar.VerticalAlignment = VerticalAlignment.Bottom;
                _calendar.SelectionMode = CalendarSelectionMode.SingleDate;
            }

            TitleElement.SetBackground(_calendar, Brushes.Transparent);
            _calendar.SelectedDatesChanged += Calendar_SelectedDatesChanged;
        }
    }

    private void Calendar_SelectedDatesChanged(object sender, SelectionChangedEventArgs e)
    {
        // 程序同步时不能释放鼠标捕获，否则 StaysOpen=False 的弹层会立即关闭
        if (_syncingParts) return;
        Mouse.Capture(null);
        UpdateDisplayTime();
    }

    private void Clock_DisplayTimeChanged(object sender, FunctionEventArgs<DateTime> e) => UpdateDisplayTime();

    private void UpdateDisplayTime()
    {
        if (!_syncingParts && _calendar?.SelectedDate != null && _clock != null)
        {
            var date = _calendar.SelectedDate.Value;
            var time = _clock.DisplayTime;

            var result = new DateTime(date.Year, date.Month, date.Day, time.Hour, time.Minute, time.Second);

            // 只差不到一秒的零头（例如“现在”带毫秒）不算改动，打开弹层时不回写
            var current = DisplayDateTime;
            if (ClockMode == CalendarClockMode.List && result == current.AddTicks(-(current.Ticks % TimeSpan.TicksPerSecond))) return;
            SetValueNoCallback(DisplayDateTimeProperty, result);
        }
    }

    #endregion
}
