using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;


namespace PF.UI.Controls;

public abstract class LoadingBase : ContentControl
{
    protected Storyboard Storyboard;

    public static readonly DependencyProperty IsRunningProperty = DependencyProperty.Register(
        nameof(IsRunning), typeof(bool), typeof(LoadingBase), new PropertyMetadata(ValueBoxes.TrueBox, (o, args) =>
        {
            var ctl = (LoadingBase) o;
            ctl.UpdateRunState();
        }));

    public bool IsRunning
    {
        get => (bool) GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty DotCountProperty = DependencyProperty.Register(
        nameof(DotCount), typeof(int), typeof(LoadingBase),
        new FrameworkPropertyMetadata(ValueBoxes.Int5Box, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DotIntervalProperty = DependencyProperty.Register(
        nameof(DotInterval), typeof(double), typeof(LoadingBase),
        new FrameworkPropertyMetadata(ValueBoxes.Double10Box, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DotBorderBrushProperty = DependencyProperty.Register(
        nameof(DotBorderBrush), typeof(Brush), typeof(LoadingBase),
        new FrameworkPropertyMetadata(default(Brush), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DotBorderThicknessProperty = DependencyProperty.Register(
        nameof(DotBorderThickness), typeof(double), typeof(LoadingBase),
        new FrameworkPropertyMetadata(ValueBoxes.Double0Box, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DotDiameterProperty = DependencyProperty.Register(
        nameof(DotDiameter), typeof(double), typeof(LoadingBase),
        new FrameworkPropertyMetadata(6.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DotSpeedProperty = DependencyProperty.Register(
        nameof(DotSpeed), typeof(double), typeof(LoadingBase),
        new FrameworkPropertyMetadata(4.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DotDelayTimeProperty = DependencyProperty.Register(
        nameof(DotDelayTime), typeof(double), typeof(LoadingBase),
        new FrameworkPropertyMetadata(80.0, FrameworkPropertyMetadataOptions.AffectsRender));

    protected readonly Canvas PrivateCanvas = new()
    {
        ClipToBounds = true
    };

    protected LoadingBase()
    {
        Content = PrivateCanvas;
        // 隐藏/折叠时暂停无限循环动画，避免看不见的加载控件让 WPF 一直以 60 帧重绘
        IsVisibleChanged += (_, _) => UpdateRunState();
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

    // 动画已经停掉（圆点的当前位置写成了本地值），恢复时要从 _position 重新开始
    private bool _held;

    private TimeSpan _position;

    /// <summary>
    ///     只在 IsRunning、可见且系统允许动画（<see cref="AnimationAssist.IsEnabled" />）时运行，否则停在当前帧；
    ///     系统关闭动画时停在圆点全部露出的一帧。
    /// </summary>
    /// <remarks>不能用 Storyboard.Pause：WPF 里暂停的时钟仍然每帧要求刷新，看不见的控件会让界面线程一直空转。</remarks>
    protected void UpdateRunState()
    {
        if (Storyboard == null) return;

        if (IsRunning && IsVisible && AnimationAssist.IsEnabled)
        {
            if (_held)
            {
                _held = false;
                ResetDots();
                Storyboard.Begin();
                Storyboard.Seek(_position);
            }
            else
            {
                Storyboard.Resume();
            }

            return;
        }

        if (!_held)
        {
            if (!HoldDots())
            {
                Storyboard.Pause();
                return;
            }

            _held = true;
            _position = Storyboard.GetCurrentTime();
            Storyboard.Stop();
        }

        if (!AnimationAssist.IsEnabled)
        {
            ShowStillFrame();
        }
    }

    /// <summary>把圆点正在显示的位置写成本地值，动画停掉后停在原处。返回 False 表示不支持，改用暂停。</summary>
    private protected virtual bool HoldDots() => false;

    /// <summary>圆点回到动画开始前的位置。</summary>
    private protected virtual void ResetDots()
    {
    }

    /// <summary>系统关闭动画时显示的静止画面。</summary>
    private protected virtual void ShowStillFrame()
    {
    }

    /// <summary>循环动画限制在 60 帧：高刷新率屏幕上看不出差别，开销减半。程序统一设过帧率时以程序为准。</summary>
    private protected static Storyboard CreateLoop()
    {
        var storyboard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };
        LoopAnimation.LimitFrameRate(storyboard, 60);
        return storyboard;
    }

    public int DotCount
    {
        get => (int) GetValue(DotCountProperty);
        set => SetValue(DotCountProperty, value);
    }

    public double DotInterval
    {
        get => (double) GetValue(DotIntervalProperty);
        set => SetValue(DotIntervalProperty, value);
    }

    public Brush DotBorderBrush
    {
        get => (Brush) GetValue(DotBorderBrushProperty);
        set => SetValue(DotBorderBrushProperty, value);
    }

    public double DotBorderThickness
    {
        get => (double) GetValue(DotBorderThicknessProperty);
        set => SetValue(DotBorderThicknessProperty, value);
    }

    public double DotDiameter
    {
        get => (double) GetValue(DotDiameterProperty);
        set => SetValue(DotDiameterProperty, value);
    }

    public double DotSpeed
    {
        get => (double) GetValue(DotSpeedProperty);
        set => SetValue(DotSpeedProperty, value);
    }

    public double DotDelayTime
    {
        get => (double) GetValue(DotDelayTimeProperty);
        set => SetValue(DotDelayTimeProperty, value);
    }

    protected abstract void UpdateDots();

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        // 每次重绘都会重建动画；先停掉旧的 Forever 动画，否则旧时钟会一直累积运行
        Storyboard?.Stop();
        Storyboard = null;
        _held = false;
        UpdateDots();
        UpdateRunState();
    }

    protected virtual Ellipse CreateEllipse(int index)
    {
        var ellipse = new Ellipse();
        ellipse.SetBinding(WidthProperty, new Binding(DotDiameterProperty.Name) { Source = this });
        ellipse.SetBinding(HeightProperty, new Binding(DotDiameterProperty.Name) { Source = this });
        ellipse.SetBinding(Shape.FillProperty, new Binding(ForegroundProperty.Name) { Source = this });
        ellipse.SetBinding(Shape.StrokeThicknessProperty, new Binding(DotBorderThicknessProperty.Name) { Source = this });
        ellipse.SetBinding(Shape.StrokeProperty, new Binding(DotBorderBrushProperty.Name) { Source = this });
        return ellipse;
    }
}
