using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using PF.UI.Shared.Data;
using PF.UI.Shared.Drawing;
using PF.UI.Shared.Tools;
using PF.UI.Shared.Tools.Extension;

namespace PF.UI.Controls;

public class AnimationPath : Shape
{
    private Storyboard _storyboard;

    private double _pathLength;

    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(nameof(Data),
        typeof(Geometry), typeof(AnimationPath), new FrameworkPropertyMetadata(null,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnPropertiesChanged));

    private static void OnPropertiesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AnimationPath path)
        {
            path.UpdatePath();
        }
    }

    public Geometry Data
    {
        get => (Geometry) GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    protected override Geometry DefiningGeometry => Data ?? Geometry.Empty;

    public static readonly DependencyProperty PathLengthProperty = DependencyProperty.Register(
        nameof(PathLength), typeof(double), typeof(AnimationPath), new FrameworkPropertyMetadata(ValueBoxes.Double0Box, OnPropertiesChanged));

    public double PathLength
    {
        get => (double) GetValue(PathLengthProperty);
        set => SetValue(PathLengthProperty, value);
    }

    public static readonly DependencyProperty DurationProperty = DependencyProperty.Register(
        nameof(Duration), typeof(Duration), typeof(AnimationPath), new FrameworkPropertyMetadata(new Duration(TimeSpan.FromSeconds(2)),
            OnPropertiesChanged));

    public Duration Duration
    {
        get => (Duration) GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    public static readonly DependencyProperty IsPlayingProperty = DependencyProperty.Register(
        nameof(IsPlaying), typeof(bool), typeof(AnimationPath), new FrameworkPropertyMetadata(ValueBoxes.TrueBox, (o, args) =>
        {
            var ctl = (AnimationPath) o;
            var v = (bool) args.NewValue;
            if (v)
            {
                ctl.UpdatePath();
            }
            else
            {
                ctl.UpdateRunState();
            }
        }));

    public bool IsPlaying
    {
        get => (bool) GetValue(IsPlayingProperty);
        set => SetValue(IsPlayingProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty RepeatBehaviorProperty =
        Timeline.RepeatBehaviorProperty.AddOwner(typeof(AnimationPath),
            new PropertyMetadata(RepeatBehavior.Forever));

    public RepeatBehavior RepeatBehavior
    {
        get => (RepeatBehavior) GetValue(RepeatBehaviorProperty);
        set => SetValue(RepeatBehaviorProperty, value);
    }

    public static readonly DependencyProperty FillBehaviorProperty =
        Timeline.FillBehaviorProperty.AddOwner(typeof(AnimationPath), new PropertyMetadata(FillBehavior.Stop));

    public FillBehavior FillBehavior
    {
        get { return (FillBehavior) GetValue(FillBehaviorProperty); }
        set { SetValue(FillBehaviorProperty, value); }
    }

    static AnimationPath()
    {
        StretchProperty.AddOwner(typeof(AnimationPath), new FrameworkPropertyMetadata(Stretch.Uniform,
            OnPropertiesChanged));

        StrokeThicknessProperty.AddOwner(typeof(AnimationPath), new FrameworkPropertyMetadata(ValueBoxes.Double1Box,
            OnPropertiesChanged));
    }

    public AnimationPath()
    {
        Loaded += (s, e) =>
        {
            // Loaded 可能连续触发两次而中间没有 Unloaded：先退订，不会重复订阅静态事件
            AnimationAssist.Changed -= OnAnimationAssistChanged;
            AnimationAssist.Changed += OnAnimationAssistChanged;
            UpdatePath();
        };
        Unloaded += (s, e) => AnimationAssist.Changed -= OnAnimationAssistChanged;

        // 默认 RepeatBehavior=Forever：看不见时停下，重新可见再恢复，避免后台空转
        IsVisibleChanged += (s, e) => UpdateRunState();
    }

    private bool _running;

    // 已经播完（RepeatBehavior 有限次），重新可见时不再播
    private bool _finished;

    private TimeSpan _position;

    /// <summary>
    ///     可见、IsPlaying 且系统允许动画时运行，否则停在当前样子。
    /// </summary>
    /// <remarks>不能用 Storyboard.Pause：WPF 里暂停的时钟（包括播完以后再暂停的）仍然每帧要求刷新，看不见的图标会让界面线程一直空转。</remarks>
    private void UpdateRunState()
    {
        if (_storyboard == null || _finished) return;

        if (IsVisible && IsPlaying && AnimationAssist.IsEnabled)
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
            StrokeDashOffset = StrokeDashOffset;
            _storyboard.Stop();
        }

        if (!AnimationAssist.IsEnabled)
        {
            ShowDrawnFrame();
        }
    }

    /// <summary>路径按大小缩放，描边长度跟着变；首次布局晚于 Data 赋值时也从这里开始播放。</summary>
    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        if (IsLoaded && PathLength <= 0)
        {
            UpdatePath();
        }
    }

    public static readonly RoutedEvent CompletedEvent =
        EventManager.RegisterRoutedEvent("Completed", RoutingStrategy.Bubble,
            typeof(EventHandler), typeof(AnimationPath));

    public event EventHandler Completed
    {
        add => AddHandler(CompletedEvent, value);
        remove => RemoveHandler(CompletedEvent, value);
    }

    private void UpdatePath()
    {
        if (!Duration.HasTimeSpan || !IsPlaying) return;

        _pathLength = PathLength > 0 ? PathLength : Data.GetTotalLength(new Size(ActualWidth, ActualHeight), StrokeThickness);

        if (MathHelper.IsVerySmall(_pathLength)) return;

        StrokeDashOffset = _pathLength;
        StrokeDashArray = new DoubleCollection(new List<double>
        {
            _pathLength,
            _pathLength
        });

        if (_storyboard != null)
        {
            _storyboard.Stop();
            _storyboard.Completed -= Storyboard_Completed;
        }

        _running = false;
        _finished = false;
        _position = TimeSpan.Zero;
        _storyboard = new Storyboard
        {
            RepeatBehavior = RepeatBehavior,
            FillBehavior = FillBehavior
        };
        _storyboard.Completed += Storyboard_Completed;

        var frames = new DoubleAnimationUsingKeyFrames();

        var frameIn = new LinearDoubleKeyFrame
        {
            Value = _pathLength,
            KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero)
        };
        frames.KeyFrames.Add(frameIn);

        var frameOut = new LinearDoubleKeyFrame
        {
            Value = FillBehavior == FillBehavior.Stop ? -_pathLength : 0,
            KeyTime = KeyTime.FromTimeSpan(Duration.TimeSpan)
        };
        frames.KeyFrames.Add(frameOut);

        Storyboard.SetTarget(frames, this);
        Storyboard.SetTargetProperty(frames, new PropertyPath(StrokeDashOffsetProperty));
        _storyboard.Children.Add(frames);

        UpdateRunState();
    }

    /// <summary>系统关闭动画（含远程桌面）时停在路径完整画出的那一帧，而不是什么都不显示的起始帧。</summary>
    private void ShowDrawnFrame()
    {
        if (_storyboard == null || !Duration.HasTimeSpan) return;

        // FillBehavior=Stop 时偏移从 L 走到 -L，0（完整画出）在一半处；否则在结尾
        _position = FillBehavior == FillBehavior.Stop ? TimeSpan.FromTicks(Duration.TimeSpan.Ticks / 2) : Duration.TimeSpan;
        StrokeDashOffset = 0;
    }

    private void OnAnimationAssistChanged(object? sender, EventArgs e) => UpdateRunState();

    private void Storyboard_Completed(object sender, EventArgs e)
    {
        _running = false;
        _finished = true;
        // 中途停下过时基础值是当时的位置，播完要回到起点（看不见）
        if (FillBehavior == FillBehavior.Stop)
        {
            StrokeDashOffset = _pathLength;
        }

        RaiseEvent(new RoutedEventArgs(CompletedEvent));
    }
}
