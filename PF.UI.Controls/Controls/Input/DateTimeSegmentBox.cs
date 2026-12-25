using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PF.UI.Controls
{
    /// <summary>
    ///     能逐段键入的日期时间框。点一下选中一段（年、月、日、时、分、秒），直接打数字，打满自动跳到下一段；
    ///     ← → 换段，↑ ↓ 加减，Tab / Shift+Tab 在段之间移动（到头再离开），Backspace 清空当前段，
    ///     Enter 或离开时生效，Esc 恢复原值。也可以整段粘贴，例如 2026-10-05 08:00。
    ///     <para>只编辑时分秒时（Format 为 HH:mm:ss），日期部分保持不变。</para>
    /// </summary>
    public class DateTimeSegmentBox : System.Windows.Controls.TextBox
    {
        private readonly List<Segment> _segments = new();
        private DateTime _working;
        private int _current;
        private string _buffer = string.Empty;
        private bool _updatingText;

        static DateTimeSegmentBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(DateTimeSegmentBox), new FrameworkPropertyMetadata(typeof(DateTimeSegmentBox)));
            IsUndoEnabledProperty.OverrideMetadata(typeof(DateTimeSegmentBox), new FrameworkPropertyMetadata(false));
            InputMethod.IsInputMethodEnabledProperty.OverrideMetadata(typeof(DateTimeSegmentBox), new FrameworkPropertyMetadata(false));
        }

        public DateTimeSegmentBox()
        {
            DataObject.AddPastingHandler(this, OnPaste);
            CommandManager.AddPreviewExecutedHandler(this, OnPreviewCommand);
            ParseFormat();
        }

        #region 属性

        /// <summary>显示格式，只支持 yyyy、MM、dd、HH、mm、ss 和分隔符，默认 yyyy-MM-dd HH:mm:ss。</summary>
        public static readonly DependencyProperty FormatProperty = DependencyProperty.Register(
            nameof(Format), typeof(string), typeof(DateTimeSegmentBox), new PropertyMetadata("yyyy-MM-dd HH:mm:ss", OnFormatChanged));

        public string Format
        {
            get => (string) GetValue(FormatProperty);
            set => SetValue(FormatProperty, value);
        }

        private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var box = (DateTimeSegmentBox) d;
            box.ParseFormat();
            box.Revert();
        }

        /// <summary>当前值。键入的修改在 Enter、↑ ↓ 或离开输入框时写入。</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value), typeof(DateTime?), typeof(DateTimeSegmentBox),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

        public DateTime? Value
        {
            get => (DateTime?) GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DateTimeSegmentBox) d).Revert();

        /// <summary>值为空时开始键入用的初始值，默认今天 00:00:00。</summary>
        public static readonly DependencyProperty DefaultValueProperty = DependencyProperty.Register(
            nameof(DefaultValue), typeof(DateTime?), typeof(DateTimeSegmentBox), new PropertyMetadata(null));

        public DateTime? DefaultValue
        {
            get => (DateTime?) GetValue(DefaultValueProperty);
            set => SetValue(DefaultValueProperty, value);
        }

        #endregion

        #region 段

        private enum Part { Year, Month, Day, Hour, Minute, Second }

        private sealed class Segment
        {
            public Part Part;
            public int Start;
            public int Length;
        }

        private void ParseFormat()
        {
            _segments.Clear();
            var format = string.IsNullOrEmpty(Format) ? "yyyy-MM-dd HH:mm:ss" : Format;
            var pos = 0;
            var i = 0;
            while (i < format.Length)
            {
                var c = format[i];
                var run = 1;
                while (i + run < format.Length && format[i + run] == c) run++;
                Part? part = c switch
                {
                    'y' => Part.Year,
                    'M' => Part.Month,
                    'd' => Part.Day,
                    'H' => Part.Hour,
                    'm' => Part.Minute,
                    's' => Part.Second,
                    _ => null
                };
                if (part != null)
                {
                    // 统一按补零的定宽显示（年 4 位，其余 2 位），段的位置固定
                    var length = part == Part.Year ? 4 : 2;
                    _segments.Add(new Segment { Part = part.Value, Start = pos, Length = length });
                    pos += length;
                }
                else
                {
                    pos += run;
                }

                i += run;
            }

            _current = Math.Min(_current, Math.Max(0, _segments.Count - 1));
        }

        private static int Max(Part part, DateTime value) => part switch
        {
            Part.Year => 9999,
            Part.Month => 12,
            Part.Day => DateTime.DaysInMonth(value.Year, value.Month),
            Part.Hour => 23,
            _ => 59
        };

        private static int Min(Part part) => part is Part.Year or Part.Month or Part.Day ? 1 : 0;

        private static int Get(Part part, DateTime value) => part switch
        {
            Part.Year => value.Year,
            Part.Month => value.Month,
            Part.Day => value.Day,
            Part.Hour => value.Hour,
            Part.Minute => value.Minute,
            _ => value.Second
        };

        private static DateTime With(DateTime value, Part part, int number)
        {
            int y = value.Year, mo = value.Month, d = value.Day, h = value.Hour, mi = value.Minute, s = value.Second;
            switch (part)
            {
                case Part.Year: y = Math.Max(1, Math.Min(9999, number)); break;
                case Part.Month: mo = Math.Max(1, Math.Min(12, number)); break;
                case Part.Day: d = number; break;
                case Part.Hour: h = Math.Max(0, Math.Min(23, number)); break;
                case Part.Minute: mi = Math.Max(0, Math.Min(59, number)); break;
                default: s = Math.Max(0, Math.Min(59, number)); break;
            }

            d = Math.Max(1, Math.Min(DateTime.DaysInMonth(y, mo), d));
            return new DateTime(y, mo, d, h, mi, s, value.Kind);
        }

        #endregion

        #region 显示

        private string Render()
        {
            var format = string.IsNullOrEmpty(Format) ? "yyyy-MM-dd HH:mm:ss" : Format;
            var chars = new System.Text.StringBuilder();
            var i = 0;
            while (i < format.Length)
            {
                var c = format[i];
                var run = 1;
                while (i + run < format.Length && format[i + run] == c) run++;
                switch (c)
                {
                    case 'y': chars.Append(_working.Year.ToString("0000", CultureInfo.InvariantCulture)); break;
                    case 'M': chars.Append(_working.Month.ToString("00", CultureInfo.InvariantCulture)); break;
                    case 'd': chars.Append(_working.Day.ToString("00", CultureInfo.InvariantCulture)); break;
                    case 'H': chars.Append(_working.Hour.ToString("00", CultureInfo.InvariantCulture)); break;
                    case 'm': chars.Append(_working.Minute.ToString("00", CultureInfo.InvariantCulture)); break;
                    case 's': chars.Append(_working.Second.ToString("00", CultureInfo.InvariantCulture)); break;
                    default: chars.Append(c, run); break;
                }

                i += run;
            }

            var text = chars.ToString();

            // 年份打到一半时显示已打的数字
            if (_buffer.Length > 0 && _current < _segments.Count && _segments[_current].Part == Part.Year && _buffer.Length < 4)
            {
                var seg = _segments[_current];
                text = text.Substring(0, seg.Start) + _buffer.PadLeft(4, '0') + text.Substring(seg.Start + seg.Length);
            }

            return text;
        }

        private void Refresh(bool select = true)
        {
            _updatingText = true;
            try
            {
                SetCurrentValue(TextProperty, Value == null && _buffer.Length == 0 && !_dirty && !_showingDefault ? string.Empty : Render());
            }
            finally
            {
                _updatingText = false;
            }

            if (select && IsKeyboardFocusWithin) SelectCurrent();
        }

        private void SelectCurrent()
        {
            if (_segments.Count == 0 || string.IsNullOrEmpty(Text)) return;
            var seg = _segments[_current];
            if (seg.Start + seg.Length <= Text.Length) Select(seg.Start, seg.Length);
        }

        // 键入过、还没写入 Value
        private bool _dirty;

        // 值为空时进入输入框，先显示初始值供键入；没有键入就离开不写入
        private bool _showingDefault;

        /// <summary>丢掉未写入的键入，显示当前值。</summary>
        public void Revert()
        {
            _working = Value ?? DefaultValue ?? DateTime.Today;
            _buffer = string.Empty;
            _dirty = false;
            if (Value != null || !IsKeyboardFocusWithin) _showingDefault = false;
            Refresh();
        }

        /// <summary>把键入的内容写进 Value。</summary>
        public void Commit()
        {
            _buffer = string.Empty;
            if (!_dirty) return;
            _dirty = false;
            SetCurrentValue(ValueProperty, _working);
            GetBindingExpression(ValueProperty)?.UpdateSource();
            Refresh();
        }

        #endregion

        #region 输入

        protected override void OnTextChanged(TextChangedEventArgs e)
        {
            base.OnTextChanged(e);
            if (_updatingText) return;

            // 别的途径改了文字（例如剪切）：按原值恢复
            Refresh();
        }

        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            if (string.IsNullOrEmpty(Text) && !IsReadOnly)
            {
                _working = Value ?? DefaultValue ?? DateTime.Today;
                _showingDefault = Value == null;
                Refresh(false);
            }

            // Shift+Tab 进来时从最后一段开始
            if (e.KeyboardDevice.Modifiers == ModifierKeys.Shift && Mouse.LeftButton != MouseButtonState.Pressed)
            {
                _current = Math.Max(0, _segments.Count - 1);
            }
            else if (Mouse.LeftButton != MouseButtonState.Pressed)
            {
                _current = 0;
            }

            _buffer = string.Empty;
            Dispatcher.BeginInvoke(new Action(SelectCurrent), System.Windows.Threading.DispatcherPriority.Input);
        }

        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnLostKeyboardFocus(e);
            Commit();
            _showingDefault = false;
            if (Value == null) Refresh(false);
        }

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (IsReadOnly || !IsEnabled) return;
            if (!IsKeyboardFocusWithin) Focus();

            var index = GetCharacterIndexFromPoint(e.GetPosition(this), true);
            if (index >= 0)
            {
                for (var i = 0; i < _segments.Count; i++)
                {
                    var seg = _segments[i];
                    if (index <= seg.Start + seg.Length || i == _segments.Count - 1)
                    {
                        MoveTo(i);
                        break;
                    }
                }
            }

            SelectCurrent();
            e.Handled = true;
        }

        private void MoveTo(int index)
        {
            if (index == _current) return;
            _buffer = string.Empty;
            _current = Math.Max(0, Math.Min(_segments.Count - 1, index));
            Refresh();
        }

        protected override void OnPreviewTextInput(TextCompositionEventArgs e)
        {
            e.Handled = true;
            if (IsReadOnly || _segments.Count == 0 || string.IsNullOrEmpty(e.Text)) return;

            foreach (var ch in e.Text)
            {
                if (ch is >= '0' and <= '9')
                {
                    TypeDigit(ch);
                }
                else if (_buffer.Length > 0 || !char.IsWhiteSpace(ch))
                {
                    // 打分隔符（- : 空格 / .）跳到下一段
                    MoveTo(_current + 1);
                }
            }
        }

        private void TypeDigit(char digit)
        {
            var seg = _segments[_current];
            _buffer += digit;
            var number = int.Parse(_buffer, CultureInfo.InvariantCulture);
            var max = Max(seg.Part, _working);

            if (seg.Part == Part.Year)
            {
                _dirty = true;
                if (_buffer.Length < 4)
                {
                    Refresh();
                    return;
                }

                _working = With(_working, seg.Part, number);
                _buffer = string.Empty;
                Advance();
                return;
            }

            if (number > max)
            {
                // 超出范围：这一位作为新的开始
                _buffer = digit.ToString();
                number = digit - '0';
            }

            if (number >= Min(seg.Part))
            {
                _working = With(_working, seg.Part, number);
                _dirty = true;
            }

            if (_buffer.Length >= seg.Length || number * 10 > max)
            {
                _buffer = string.Empty;
                Advance();
            }
            else
            {
                Refresh();
            }
        }

        /// <summary>当前段打满：跳到下一段；已是最后一段时停在原处。</summary>
        private void Advance()
        {
            if (_current < _segments.Count - 1) _current++;
            Refresh();
        }

        private void Step(int delta)
        {
            var seg = _segments[_current];
            _buffer = string.Empty;
            var max = Max(seg.Part, _working);
            var min = Min(seg.Part);
            var value = Get(seg.Part, _working) + delta;
            if (value > max) value = min;
            if (value < min) value = max;
            _working = With(_working, seg.Part, value);
            _dirty = true;
            Commit();
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (IsReadOnly || _segments.Count == 0)
            {
                base.OnPreviewKeyDown(e);
                return;
            }

            var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
            switch (e.Key)
            {
                case Key.Left:
                    MoveTo(_current - 1);
                    SelectCurrent();
                    e.Handled = true;
                    break;
                case Key.Right:
                    MoveTo(_current + 1);
                    SelectCurrent();
                    e.Handled = true;
                    break;
                case Key.Home:
                    MoveTo(0);
                    SelectCurrent();
                    e.Handled = true;
                    break;
                case Key.End:
                    MoveTo(_segments.Count - 1);
                    SelectCurrent();
                    e.Handled = true;
                    break;
                case Key.Up:
                    Step(1);
                    e.Handled = true;
                    break;
                case Key.Down:
                    Step(-1);
                    e.Handled = true;
                    break;
                case Key.Tab when !shift && _current < _segments.Count - 1:
                    MoveTo(_current + 1);
                    SelectCurrent();
                    e.Handled = true;
                    break;
                case Key.Tab when shift && _current > 0:
                    MoveTo(_current - 1);
                    SelectCurrent();
                    e.Handled = true;
                    break;
                case Key.Back:
                case Key.Delete:
                    _buffer = string.Empty;
                    Refresh();
                    e.Handled = true;
                    break;
                case Key.Enter:
                    Commit();
                    // 不吞掉 Enter：外面的弹层可以用它来确定
                    break;
                case Key.Escape:
                    if (_dirty || _buffer.Length > 0)
                    {
                        Revert();
                        e.Handled = true;
                    }

                    break;
                case Key.Space:
                    // 空格当作分隔符
                    MoveTo(_current + 1);
                    SelectCurrent();
                    e.Handled = true;
                    break;
            }

            if (!e.Handled) base.OnPreviewKeyDown(e);
        }

        private void OnPreviewCommand(object sender, ExecutedRoutedEventArgs e)
        {
            // 剪切、撤销等会打乱段的位置：只留复制和粘贴
            if (e.Command == ApplicationCommands.Cut || e.Command == ApplicationCommands.Undo || e.Command == ApplicationCommands.Redo
                || e.Command == System.Windows.Documents.EditingCommands.Backspace || e.Command == System.Windows.Documents.EditingCommands.Delete)
            {
                e.Handled = true;
            }
        }

        private void OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            e.CancelCommand();
            if (IsReadOnly || e.SourceDataObject.GetData(DataFormats.UnicodeText) is not string text) return;
            text = text.Trim();

            var format = string.IsNullOrEmpty(Format) ? "yyyy-MM-dd HH:mm:ss" : Format;
            if (DateTime.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact))
            {
                Apply(exact, format);
            }
            else if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var loose)
                     || DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out loose))
            {
                Apply(loose, format);
            }
        }

        private void Apply(DateTime parsed, string format)
        {
            // 只编辑时分秒时保留日期
            var hasDate = format.IndexOfAny(new[] { 'y', 'M', 'd' }) >= 0;
            var baseValue = Value ?? DefaultValue ?? DateTime.Today;
            _working = hasDate
                ? parsed
                : new DateTime(baseValue.Year, baseValue.Month, baseValue.Day, parsed.Hour, parsed.Minute, parsed.Second, baseValue.Kind);
            _dirty = true;
            Commit();
        }

        #endregion
    }
}
