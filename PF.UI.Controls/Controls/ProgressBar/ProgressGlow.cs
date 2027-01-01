using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     进度条填充部分上扫过的光带：每秒 200 px，到头停 1 秒再来。看不见或系统关闭动画时停止。
/// </summary>
/// <remarks>
///     代替 WPF 自带的 PART_GlowRect：后者每帧改 Margin（每帧重新布局），不跟随系统的动画开关，隐藏后时钟还会继续走。
/// </remarks>
public class ProgressGlow : FrameworkElement
{
    private const double BandWidth = 100;

    private const double Speed = 200;

    private const double Pause = 1;

    private readonly TranslateTransform _move = new(-BandWidth, 0);

    private AnimationClock? _clock;

    private double _rest;

    public ProgressGlow()
    {
        IsHitTestVisible = false;
        IsVisibleChanged += (_, _) => Update();
        Loaded += (_, _) =>
        {
            AnimationAssist.Changed -= OnAnimationAssistChanged;
            AnimationAssist.Changed += OnAnimationAssistChanged;
            Update();
        };
        Unloaded += (_, _) => AnimationAssist.Changed -= OnAnimationAssistChanged;
    }

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(ProgressGlow),
        new FrameworkPropertyMetadata(default(Brush), FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>光带的画刷。</summary>
    public Brush Fill
    {
        get => (Brush) GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>动画走过的秒数，只用来得到每帧的间隔。</summary>
    private static readonly DependencyProperty TimeProperty = DependencyProperty.Register(
        "Time", typeof(double), typeof(ProgressGlow),
        new PropertyMetadata(0.0, (d, e) => ((ProgressGlow) d).Step((double) e.NewValue - (double) e.OldValue)));

    private void OnAnimationAssistChanged(object? sender, EventArgs e) => Update();

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        Update();
    }

    private void Update()
    {
        var on = IsVisible && ActualWidth > 0 && AnimationAssist.IsEnabled;
        if (on == (_clock != null))
        {
            return;
        }

        if (on)
        {
            var animation = new DoubleAnimation(0, 3600, TimeSpan.FromHours(1)) { RepeatBehavior = RepeatBehavior.Forever };
            LoopAnimation.LimitFrameRate(animation, 60);
            _clock = animation.CreateClock();
            ApplyAnimationClock(TimeProperty, _clock);
            return;
        }

        // 只摘掉动画不够：循环的时钟在被垃圾回收之前还会一直走
        ApplyAnimationClock(TimeProperty, null);
        _clock?.Controller?.Stop();
        _clock = null;
        _rest = 0;
        _move.X = -BandWidth;
    }

    private void Step(double seconds)
    {
        // 负数：循环回到开头，或动画刚被摘掉
        if (_clock == null || seconds <= 0)
        {
            return;
        }

        if (_rest > 0)
        {
            _rest -= seconds;
            return;
        }

        // 界面卡住后不一下子跳过去
        _move.X += Speed * Math.Min(seconds, 0.1);
        if (_move.X >= ActualWidth)
        {
            _move.X = -BandWidth;
            _rest = Pause;
        }
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Fill == null)
        {
            return;
        }

        drawingContext.PushTransform(_move);
        drawingContext.DrawRectangle(Fill, null, new Rect(0, 0, BandWidth, ActualHeight));
        drawingContext.Pop();
    }
}
