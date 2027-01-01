using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;
using PF.UI.Shared.Drawing;
using PF.UI.Shared.Tools;


namespace PF.UI.Controls;

[TemplatePart(Name = ElementContent, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ElementPanel, Type = typeof(Panel))]
public class RunningBlock : ContentControl
{
    private const string ElementContent = "PART_ContentElement";

    private const string ElementPanel = "PART_Panel";

    protected Storyboard _storyboard;

    public RunningBlock()
    {
        // 看不见时暂停跑马灯，重新可见再恢复，避免无限动画在后台空转
        IsVisibleChanged += (s, e) => UpdateRunState();
        // 系统动画开关（含远程桌面）变化时立即停 / 恢复
        Loaded += (_, _) =>
        {
            // Loaded 可能连续触发两次而中间没有 Unloaded：先退订，不会重复订阅静态事件
            AnimationAssist.Changed -= OnAnimationAssistChanged;
            AnimationAssist.Changed += OnAnimationAssistChanged;
        };
        Unloaded += (_, _) => AnimationAssist.Changed -= OnAnimationAssistChanged;
    }

    private void OnAnimationAssistChanged(object? sender, EventArgs e) => UpdateRunState();

    private bool _running;

    /// <summary>停下时动画走到的时间，恢复时从这里接着走。</summary>
    private TimeSpan _position;

    /// <summary>单程时间；0 表示没有确定的时间（Duration 为 Automatic / Forever）。</summary>
    private TimeSpan _length;

    private bool _reversing;

    /// <summary>内容的位移。用自己创建的变换：模板里声明的是冻结的，停下时写不进去。</summary>
    private TranslateTransform _move = new();

    /// <summary>
    ///     只有 IsRunning 为 true、控件可见且系统允许动画（AnimationAssist.IsEnabled）时才运行，否则停在原处；
    ///     系统关闭动画时内容停在起始边，保证看得见。
    /// </summary>
    /// <remarks>不能用 Storyboard.Pause：WPF 里暂停的时钟仍然每帧要求刷新，看不见的控件会让界面线程一直空转。</remarks>
    private void UpdateRunState()
    {
        if (_storyboard != null)
        {
            if (IsRunning && IsVisible && AnimationAssist.IsEnabled)
            {
                if (_running) return;

                _running = true;
                _storyboard.Begin();
                if (_position > TimeSpan.Zero)
                {
                    _storyboard.Seek(_position);
                }

                return;
            }

            if (_running)
            {
                _running = false;
                _position = _storyboard.GetCurrentTime();
                _move.X = _move.X;
                _move.Y = _move.Y;
                _storyboard.Stop();
            }
        }

        if (!AnimationAssist.IsEnabled)
        {
            _move.X = 0;
            _move.Y = 0;
        }
    }

    private FrameworkElement _elementContent;

    private FrameworkElement _elementPanel;

    public override void OnApplyTemplate()
    {
        if (_elementPanel != null)
        {
            _elementPanel.SizeChanged -= ElementPanel_SizeChanged;
        }

        base.OnApplyTemplate();

        _elementContent = GetTemplateChild(ElementContent) as FrameworkElement;
        _elementPanel = GetTemplateChild(ElementPanel) as Panel;

        if (_elementPanel != null)
        {
            _elementPanel.SizeChanged += ElementPanel_SizeChanged;
        }

        if (_elementContent != null)
        {
            _move = new TranslateTransform();
            _elementContent.RenderTransform = new TransformGroup { Children = { _move } };
        }

        UpdateContent(false);
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        UpdateContent(true);
    }

    private void ElementPanel_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateContent(true);

    // 速度、时长改变时从当前位置接着走；方向改变时从头开始
    private static void OnSpeedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RunningBlock) d).UpdateContent(true);

    private static void OnPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RunningBlock) d).UpdateContent(false);

    public static readonly DependencyProperty RunawayProperty = DependencyProperty.Register(
        nameof(Runaway), typeof(bool), typeof(RunningBlock), new FrameworkPropertyMetadata(ValueBoxes.TrueBox, FrameworkPropertyMetadataOptions.AffectsRender, OnPathChanged));

    public bool Runaway
    {
        get => (bool) GetValue(RunawayProperty);
        set => SetValue(RunawayProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty AutoRunProperty = DependencyProperty.Register(
        nameof(AutoRun), typeof(bool), typeof(RunningBlock), new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.AffectsRender, OnSpeedChanged));

    public bool AutoRun
    {
        get => (bool) GetValue(AutoRunProperty);
        set => SetValue(AutoRunProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation), typeof(Orientation), typeof(RunningBlock), new FrameworkPropertyMetadata(default(Orientation), FrameworkPropertyMetadataOptions.AffectsRender, OnPathChanged));

    public Orientation Orientation
    {
        get => (Orientation) GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public static readonly DependencyProperty DurationProperty = DependencyProperty.Register(
        nameof(Duration), typeof(Duration), typeof(RunningBlock), new FrameworkPropertyMetadata(new Duration(TimeSpan.FromSeconds(5)), FrameworkPropertyMetadataOptions.AffectsRender, OnSpeedChanged));

    public Duration Duration
    {
        get => (Duration) GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    public static readonly DependencyProperty SpeedProperty = DependencyProperty.Register(
        nameof(Speed), typeof(double), typeof(RunningBlock), new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender, OnSpeedChanged));

    public double Speed
    {
        get => (double) GetValue(SpeedProperty);
        set => SetValue(SpeedProperty, value);
    }

    public static readonly DependencyProperty IsRunningProperty = DependencyProperty.Register(
        nameof(IsRunning), typeof(bool), typeof(RunningBlock), new PropertyMetadata(ValueBoxes.TrueBox, (o, args) =>
        {
            var ctl = (RunningBlock) o;
            ctl.UpdateRunState();
        }));

    public bool IsRunning
    {
        get => (bool) GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty AutoReverseProperty = DependencyProperty.Register(
        nameof(AutoReverse), typeof(bool), typeof(RunningBlock), new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.AffectsRender, OnPathChanged));

    public bool AutoReverse
    {
        get => (bool) GetValue(AutoReverseProperty);
        set => SetValue(AutoReverseProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty RunningDirectionProperty = DependencyProperty.Register(
        nameof(RunningDirection), typeof(RunningDirection), typeof(RunningBlock), new PropertyMetadata(RunningDirection.EndToStart, OnPathChanged));

    public RunningDirection RunningDirection
    {
        get => (RunningDirection) GetValue(RunningDirectionProperty);
        set => SetValue(RunningDirectionProperty, value);
    }

    private void UpdateContent(bool keepPosition)
    {
        if (_elementContent == null || _elementPanel == null) return;
        if (MathHelper.IsZero(_elementPanel.ActualWidth) || MathHelper.IsZero(_elementPanel.ActualHeight)) return;

        // 文字宽度、控件大小变化时不从头开始：内容常常每秒刷新一次（温度、时间），否则永远滚不到头
        double? current = null;
        var backwards = false;
        if (_storyboard != null)
        {
            var elapsed = _running ? _storyboard.GetCurrentTime() : _position;
            if (keepPosition && elapsed > TimeSpan.FromMilliseconds(100) && _length > TimeSpan.Zero)
            {
                current = Orientation == Orientation.Horizontal ? _move.X : _move.Y;
                backwards = _reversing && elapsed.Ticks / _length.Ticks % 2 == 1;
            }

            _storyboard.Stop();
            _storyboard = null;
        }

        _running = false;
        _position = TimeSpan.Zero;
        _move.X = 0;
        _move.Y = 0;

        double from;
        double to;
        PropertyPath propertyPath;
        // 不跑出边界时只能来回走
        var reversing = AutoReverse;

        if (Orientation == Orientation.Horizontal)
        {
            if (AutoRun && _elementPanel.ActualWidth < ActualWidth)
            {
                return;
            }

            if (Runaway)
            {
                from = -_elementPanel.ActualWidth;
                to = ActualWidth;
            }
            else
            {
                from = 0;
                to = ActualWidth - _elementPanel.ActualWidth;
                reversing = true;
            }
            propertyPath = new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[0].(TranslateTransform.X)");
        }
        else
        {
            if (AutoRun && _elementPanel.ActualHeight < ActualHeight)
            {
                return;
            }

            if (Runaway)
            {
                from = -_elementPanel.ActualHeight;
                to = ActualHeight;
            }
            else
            {
                from = 0;
                to = ActualHeight - _elementPanel.ActualHeight;
                reversing = true;
            }
            propertyPath = new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[0].(TranslateTransform.Y)");
        }

        Duration duration = double.IsNaN(Speed)
            ? Duration
            : !MathHelper.IsVerySmall(Speed)
                ? TimeSpan.FromSeconds(Math.Abs(to - from) / Speed)
                : Duration;

        var animation = RunningDirection is RunningDirection.EndToStart
            ? new DoubleAnimation(to, from, duration)
            : new DoubleAnimation(from, to, duration);
        animation.RepeatBehavior = RepeatBehavior.Forever;
        animation.AutoReverse = reversing;

        Storyboard.SetTargetProperty(animation, propertyPath);
        Storyboard.SetTarget(animation, _elementContent);

        _storyboard = new Storyboard();
        _storyboard.Children.Add(animation);

        _reversing = reversing;
        _length = duration.HasTimeSpan ? duration.TimeSpan : TimeSpan.Zero;
        var distance = animation.To!.Value - animation.From!.Value;
        if (current is { } offset && !MathHelper.IsVerySmall(distance))
        {
            var progress = Math.Clamp((offset - animation.From.Value) / distance, 0, 1);
            _position = _length * (backwards ? 2 - progress : progress);
            if (Orientation == Orientation.Horizontal)
            {
                _move.X = offset;
            }
            else
            {
                _move.Y = offset;
            }
        }

        // 按当前状态决定是否运行（原先 IsRunning=false 时尺寸一变动画又会自己跑起来）
        UpdateRunState();
    }
}
