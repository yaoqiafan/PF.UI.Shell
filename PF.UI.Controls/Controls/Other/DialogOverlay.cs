using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>DialogOverlay 遮罩背景（3.0）。</summary>
public enum DialogBackdropMode
{
    /// <summary>原来的行为：半透明暗色（OverlayBackground）；弹出层材质开启时浅色雾面。</summary>
    Default,

    /// <summary>总是浅色雾面（FloatingScrimBrush）。</summary>
    Frosted,

    /// <summary>下面页面的模糊快照（打开时拍一次，1/4 分辨率）。</summary>
    Blur
}

/// <summary>
/// 页内模态对话框。代码构建遮罩层（Border + 居中卡片），不依赖 ControlTemplate。
/// 静态 API：DialogOverlay.Show(content, token) / DialogOverlay.Close(result, token)
/// </summary>
public class DialogOverlay : ContentControl
{
    private static readonly Dictionary<string, DialogOverlay> _registry = new();

    private TaskCompletionSource<object?>? _tcs;

    // 遮罩层
    private readonly Border _overlayBorder;
    // 对话卡片容器
    private readonly ContentControl _cardHost;
    private readonly ScaleTransform _cardScale;
    // 根 Grid（存放 ContentPresenter + 遮罩 + 卡片）
    private Grid? _rootGrid;

    // ── 静态 API ────────────────────────────────────────────────────
    public static readonly RoutedCommand CloseDialogCommand = new("CloseDialogCommand", typeof(DialogOverlay));

    static DialogOverlay()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DialogOverlay),
            new FrameworkPropertyMetadata(typeof(DialogOverlay)));
    }

    public DialogOverlay()
    {
        // 构建遮罩
        _overlayBorder = new Border
        {
            Visibility = Visibility.Collapsed,
            Opacity = 0,
            IsHitTestVisible = true,
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        // 绑定 OverlayBackground
        var bgBinding = new System.Windows.Data.Binding(nameof(OverlayBackground)) { Source = this };
        _overlayBorder.SetBinding(Border.BackgroundProperty, bgBinding);
        _overlayBorder.MouseLeftButtonDown += OnOverlayClick;

        // 构建卡片
        _cardScale = new ScaleTransform(0.7, 0.7);
        _cardHost = new ContentControl
        {
            Visibility = Visibility.Collapsed,
            Opacity = 0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = _cardScale,
            Focusable = false,
        };
        BindContent(_cardHost);

        // 路由命令（按钮关闭）
        CommandBindings.Add(new CommandBinding(CloseDialogCommand, (_, e) =>
        {
            DialogResult = e.Parameter;
            IsOpen = false;
        }));

        Loaded += RegisterMe;
        Unloaded += UnregisterMe;
    }

    private void BindContent(ContentControl host) =>
        host.SetBinding(ContentControl.ContentProperty, new System.Windows.Data.Binding(nameof(DialogContent)) { Source = this });

    private void RegisterMe(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Token))
            _registry[Token] = this;
    }

    private void UnregisterMe(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Token) && _registry.TryGetValue(Token, out var v) && v == this)
            _registry.Remove(Token);
    }

    private void OnOverlayClick(object sender, MouseButtonEventArgs e)
    {
        if (CloseOnClickAway && e.OriginalSource == _overlayBorder)
        {
            DialogResult = null;
            IsOpen = false;
        }
    }

    // ── 重写：把自己的遮罩和卡片插入到 Grid 中 ────────────────────────
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // 找到模板根 Grid，把遮罩和卡片加进去
        if (VisualTreeHelper.GetChildrenCount(this) > 0
            && VisualTreeHelper.GetChild(this, 0) is Grid grid)
        {
            // 重套模板时先从旧的根 Grid 取下，否则加进新 Grid 会抛异常
            _rootGrid?.Children.Remove(_overlayBorder);
            _rootGrid?.Children.Remove(_cardHost);
            _rootGrid = grid;
            _rootGrid.Children.Add(_overlayBorder);
            _rootGrid.Children.Add(_cardHost);
        }
    }

    // ── Token ──────────────────────────────────────────────────────
    public static readonly DependencyProperty TokenProperty =
        DependencyProperty.Register(nameof(Token), typeof(string), typeof(DialogOverlay),
            new PropertyMetadata(string.Empty, OnTokenChanged));

    public string Token { get => (string)GetValue(TokenProperty); set => SetValue(TokenProperty, value); }

    private static void OnTokenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ov = (DialogOverlay)d;
        if (e.OldValue is string old && _registry.TryGetValue(old, out var s) && s == ov)
            _registry.Remove(old);
        if (e.NewValue is string tok && !string.IsNullOrEmpty(tok))
            _registry[tok] = ov;
    }

    // ── IsOpen ─────────────────────────────────────────────────────
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(DialogOverlay),
            new PropertyMetadata(false, OnIsOpenChanged));

    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ov = (DialogOverlay)d;
        if ((bool)e.NewValue) ov.PlayOpen(); else ov.PlayClose();
    }

    // ── 其余 DP ────────────────────────────────────────────────────
    public static readonly DependencyProperty DialogContentProperty =
        DependencyProperty.Register(nameof(DialogContent), typeof(object), typeof(DialogOverlay));
    public object? DialogContent { get => GetValue(DialogContentProperty); set => SetValue(DialogContentProperty, value); }

    public static readonly DependencyProperty DialogResultProperty =
        DependencyProperty.Register(nameof(DialogResult), typeof(object), typeof(DialogOverlay));
    public object? DialogResult { get => GetValue(DialogResultProperty); set => SetValue(DialogResultProperty, value); }

    public static readonly DependencyProperty OverlayBackgroundProperty =
        DependencyProperty.Register(nameof(OverlayBackground), typeof(Brush), typeof(DialogOverlay),
            new PropertyMetadata(new SolidColorBrush(Color.FromArgb(0x8F, 0, 0, 0))));
    public Brush OverlayBackground { get => (Brush)GetValue(OverlayBackgroundProperty); set => SetValue(OverlayBackgroundProperty, value); }

    /// <summary>
    ///     遮罩背景（3.0）：Default = 原来的行为（OverlayBackground 半透明暗色，弹出层材质开启时浅色雾面）；
    ///     Frosted = 总是浅色雾面；Blur = 打开时把下面的页面按 1/4 分辨率拍一张、模糊一次当背景（静止，不跟着实时数据变，关闭时释放）。
    ///     Blur 拍不到 HwndHost 里的内容（WinForms 控件、相机画面、部分视频控件），这些区域会是底色。
    /// </summary>
    public static readonly DependencyProperty BackdropModeProperty =
        DependencyProperty.Register(nameof(BackdropMode), typeof(DialogBackdropMode), typeof(DialogOverlay),
            new PropertyMetadata(DialogBackdropMode.Default));
    public DialogBackdropMode BackdropMode { get => (DialogBackdropMode)GetValue(BackdropModeProperty); set => SetValue(BackdropModeProperty, value); }

    /// <summary>Blur 模式的模糊半径（按页面原尺寸计），默认 24。</summary>
    public static readonly DependencyProperty BlurRadiusProperty =
        DependencyProperty.Register(nameof(BlurRadius), typeof(double), typeof(DialogOverlay), new PropertyMetadata(24.0));
    public double BlurRadius { get => (double)GetValue(BlurRadiusProperty); set => SetValue(BlurRadiusProperty, value); }

    public static readonly DependencyProperty CloseOnClickAwayProperty =
        DependencyProperty.Register(nameof(CloseOnClickAway), typeof(bool), typeof(DialogOverlay), new PropertyMetadata(false));
    public bool CloseOnClickAway { get => (bool)GetValue(CloseOnClickAwayProperty); set => SetValue(CloseOnClickAwayProperty, value); }

    /// <summary>
    ///     对话卡片用液态玻璃做底（默认 False），透出下面的页面。打开时控件质感是液态玻璃才有玻璃，其余情况是主题的浮层实底，所以内容自己不要再设背景。
    /// </summary>
    public static readonly DependencyProperty IsLiquidGlassProperty =
        DependencyProperty.Register(nameof(IsLiquidGlass), typeof(bool), typeof(DialogOverlay),
            new PropertyMetadata(false, (d, _) => ((DialogOverlay)d).OnIsLiquidGlassChanged()));
    public bool IsLiquidGlass { get => (bool)GetValue(IsLiquidGlassProperty); set => SetValue(IsLiquidGlassProperty, value); }

    // 玻璃底，没打开 IsLiquidGlass 时是 null
    private LiquidGlass? _glass;

    private void OnIsLiquidGlassChanged()
    {
        // 内容只能有一个父元素，先从旧的容器里拿出来
        System.Windows.Data.BindingOperations.ClearBinding(_cardHost, ContentControl.ContentProperty);
        _cardHost.Content = null;
        if (_glass != null)
        {
            var old = (ContentControl)_glass.Child;
            System.Windows.Data.BindingOperations.ClearBinding(old, ContentControl.ContentProperty);
            old.Content = null;
            _glass.Backdrop = null;
            _glass = null;
        }

        if (!IsLiquidGlass)
        {
            BindContent(_cardHost);
            return;
        }

        var content = new ContentControl { Focusable = false };
        BindContent(content);
        _glass = new LiquidGlass
        {
            CornerRadius = 20,
            BezelWidth = 20,
            Refraction = 36,
            BlurRadius = 8,
            TintOpacity = 0.75,
            Child = content
        };
        _glass.SetResourceReference(LiquidGlass.FallbackBackgroundProperty, "FloatingSurfaceBrush");
        UpdateGlassBackdrop();
        _cardHost.Content = _glass;
    }

    /// <summary>玻璃背后是模板里的页面内容，不含遮罩和卡片。</summary>
    private void UpdateGlassBackdrop()
    {
        if (_glass != null)
        {
            _glass.Backdrop = IsOpen && LiquidGlassSupport.IsActive
                ? _rootGrid?.Children.OfType<ContentPresenter>().FirstOrDefault()
                : null;
        }
    }

    // ── 静态 API ────────────────────────────────────────────────────
    public static Task<object?> Show(object content, string token = "")
    {
        var ov = Resolve(token)
            ?? throw new InvalidOperationException("未找到 DialogOverlay 实例。请在 XAML 中声明并确保页面已加载。");
        return ov.Dispatcher.CheckAccess() ? ov.OpenInternal(content)
            : ov.Dispatcher.Invoke(() => ov.OpenInternal(content));
    }

    public static void Close(object? result = null, string token = "")
    {
        var ov = Resolve(token);
        if (ov == null) return;
        if (ov.Dispatcher.CheckAccess())
        {
            ov.DialogResult = result;
            ov.IsOpen = false;
        }
        else
        {
            ov.Dispatcher.Invoke(() => { ov.DialogResult = result; ov.IsOpen = false; });
        }
    }

    private static DialogOverlay? Resolve(string token)
    {
        if (!string.IsNullOrEmpty(token) && _registry.TryGetValue(token, out var n)) return n;
        return _registry.Count > 0 ? _registry.Values.First() : null;
    }

    private Task<object?> OpenInternal(object content)
    {
        // 还开着就再次 Show：前一次等待以空结果结束，不能让它一直等下去（正在关闭的那次由 PlayClose 结束）
        var previous = IsOpen ? _tcs : null;
        _tcs = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        previous?.TrySetResult(null);
        var task = _tcs.Task;
        DialogContent = content;
        DialogResult = null;
        IsOpen = true;
        return task;
    }

    // ── 动画 ────────────────────────────────────────────────────────
    // 每次开合加一：关闭动画播完时已经重新打开的话，不能再把遮罩和卡片收起来
    private int _playVersion;

    private void PlayOpen()
    {
        _playVersion++;
        // 确保 Grid 已就绪
        if (_rootGrid == null && VisualTreeHelper.GetChildrenCount(this) > 0
            && VisualTreeHelper.GetChild(this, 0) is Grid g)
        {
            _rootGrid = g;
            _rootGrid.Children.Add(_overlayBorder);
            _rootGrid.Children.Add(_cardHost);
        }

        // 重置
        _overlayBorder.BeginAnimation(OpacityProperty, null);
        _cardHost.BeginAnimation(OpacityProperty, null);
        _cardScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        _cardScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

        _overlayBorder.Opacity = 0;
        _overlayBorder.Visibility = Visibility.Visible;
        _cardHost.Opacity = 0;
        _cardHost.Visibility = Visibility.Visible;
        _cardScale.ScaleX = _cardScale.ScaleY = 0.7;

        var dur = new Duration(TimeSpan.FromMilliseconds(AnimationHelper.AdjustDuration(280)));
        var ease = new SineEase { EasingMode = EasingMode.EaseOut };

        // Blur：遮罩换成下面页面的模糊快照（再叠一层淡淡的暗色，让卡片跳出来）
        // 其余：弹出层材质开启（或 Frosted）时遮罩换成浅色雾面，否则用 OverlayBackground
        ReleaseBackdrop();
        var blurred = BackdropMode == DialogBackdropMode.Blur ? CaptureBlurredBackdrop() : null;
        var scrim = blurred == null && (BackdropMode == DialogBackdropMode.Frosted || PopupMaterial.ShouldUse(this))
            ? TryFindResource("FloatingScrimBrush") as Brush
            : null;
        var frosted = scrim != null;
        if (blurred != null)
        {
            _overlayBorder.SetCurrentValue(Border.BackgroundProperty, new ImageBrush(blurred) { Stretch = Stretch.Fill });
            _overlayBorder.Child = new Border { Background = new SolidColorBrush(Color.FromArgb(0x26, 0, 0, 0)), IsHitTestVisible = false };
        }
        else if (frosted)
        {
            _overlayBorder.SetCurrentValue(Border.BackgroundProperty, scrim);
        }
        else
        {
            _overlayBorder.InvalidateProperty(Border.BackgroundProperty);
        }
        PopupMaterial.SetIsActive(this, frosted);
        UpdateGlassBackdrop();
        _glass?.FollowMotion(dur.TimeSpan + TimeSpan.FromMilliseconds(150));

        _overlayBorder.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, frosted || blurred != null ? 1 : 0.56, dur) { EasingFunction = ease });
        _cardHost.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, dur) { EasingFunction = ease });
        _cardScale.BeginAnimation(ScaleTransform.ScaleXProperty,
            new DoubleAnimation(0.7, 1, dur) { EasingFunction = ease });
        _cardScale.BeginAnimation(ScaleTransform.ScaleYProperty,
            new DoubleAnimation(0.7, 1, dur) { EasingFunction = ease });
    }

    /// <summary>关闭后释放快照图片，遮罩回到绑定的 OverlayBackground。</summary>
    private void ReleaseBackdrop()
    {
        if (_overlayBorder.Child == null) return;
        _overlayBorder.Child = null;
        _overlayBorder.InvalidateProperty(Border.BackgroundProperty);
    }

    /// <summary>
    ///     把遮罩下面的页面（模板根 Grid 里除遮罩、卡片以外的内容）按 1/4 分辨率拍一张，模糊一次。
    ///     透明的部分（窗口半透明 / 仿 Mica 时）先补 Surface0 底色，免得显示成黑色。失败时返回 null，退回普通遮罩。
    /// </summary>
    private BitmapSource? CaptureBlurredBackdrop()
    {
        if (_rootGrid == null || _rootGrid.ActualWidth < 1 || _rootGrid.ActualHeight < 1) return null;

        try
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            var width = _rootGrid.ActualWidth;
            var height = _rootGrid.ActualHeight;
            var pixelWidth = Math.Max(1, (int) Math.Round(width * dpi.DpiScaleX / 4));
            var pixelHeight = Math.Max(1, (int) Math.Round(height * dpi.DpiScaleY / 4));

            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                var rect = new Rect(0, 0, pixelWidth, pixelHeight);
                dc.DrawRectangle(TryFindResource("Surface0Brush") as Brush ?? Brushes.White, null, rect);
                foreach (UIElement child in _rootGrid.Children)
                {
                    if (ReferenceEquals(child, _overlayBorder) || ReferenceEquals(child, _cardHost) || child.Visibility != Visibility.Visible)
                        continue;
                    var offset = child.TranslatePoint(new Point(0, 0), _rootGrid);
                    var size = child.RenderSize;
                    var brush = new VisualBrush(child) { Stretch = Stretch.Fill, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top };
                    dc.DrawRectangle(brush, null, new Rect(offset.X / width * pixelWidth, offset.Y / height * pixelHeight,
                        size.Width / width * pixelWidth, size.Height / height * pixelHeight));
                }
            }

            var snapshot = new RenderTargetBitmap(pixelWidth, pixelHeight, 96, 96, PixelFormats.Pbgra32);
            snapshot.Render(visual);
            return BitmapBlur.Blur(snapshot, Math.Max(1, BlurRadius / 4));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void PlayClose()
    {
        var version = ++_playVersion;
        var closing = _tcs;
        var result = DialogResult;
        _tcs = null;
        _overlayBorder.BeginAnimation(OpacityProperty, null);
        _cardHost.BeginAnimation(OpacityProperty, null);

        var dur = new Duration(TimeSpan.FromMilliseconds(AnimationHelper.AdjustDuration(200)));
        var ease = new SineEase { EasingMode = EasingMode.EaseIn };

        var anim = new DoubleAnimation(0, dur) { EasingFunction = ease };
        anim.Completed += (_, _) =>
        {
            if (version == _playVersion)
            {
                _overlayBorder.Visibility = Visibility.Collapsed;
                _cardHost.Visibility = Visibility.Collapsed;
                ReleaseBackdrop();
                UpdateGlassBackdrop();
            }

            closing?.TrySetResult(result);
        };
        _overlayBorder.BeginAnimation(OpacityProperty, anim);

        _cardHost.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, dur) { EasingFunction = ease });
        _cardScale.BeginAnimation(ScaleTransform.ScaleXProperty,
            new DoubleAnimation(0.85, dur) { EasingFunction = ease });
        _cardScale.BeginAnimation(ScaleTransform.ScaleYProperty,
            new DoubleAnimation(0.85, dur) { EasingFunction = ease });
        _glass?.FollowMotion(dur.TimeSpan);
    }
}
