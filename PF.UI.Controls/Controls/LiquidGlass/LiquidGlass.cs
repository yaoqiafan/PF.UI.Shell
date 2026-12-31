using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;

namespace PF.UI.Controls
{
    /// <summary>
    ///     液态玻璃：把 <see cref="Backdrop" /> 在玻璃正后方的那一块画面取过来，先模糊，再由着色器折射。
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         WPF 的着色器只能读到自己元素的画面，拿不到屏幕上背后的内容，所以背景要由使用者指定。
    ///         背景里不能包含玻璃自己，通常把背景和玻璃放成同一个 Grid 的前后两个子元素。
    ///     </para>
    ///     <para>
    ///         背景滚动或有动画时，WPF 渲染线程会自己重画玻璃，这里没有逐帧代码；
    ///         玻璃自己移动时靠 LayoutUpdated 更新取景位置，所以要用布局属性（Canvas.Left、Margin）移动它，
    ///         用 RenderTransform 移动时取景位置不会跟着变。
    ///     </para>
    ///     <para>
    ///         只能透出同一个窗口里的内容，透不出桌面和其他窗口。条件不满足时退回半透明底，见 <see cref="LiquidGlassSupport" />。
    ///     </para>
    /// </remarks>
    public class LiquidGlass : Decorator
    {
        /// <summary>投影的淡出范围（着色器里的 20 + 向下偏移 4）。</summary>
        private const double ShadowExtent = 24;

        private readonly LiquidGlassEffect _effect = new();
        private readonly BlurEffect _blur = new() { KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Performance };

        private readonly VisualBrush _brush = new()
        {
            ViewboxUnits = BrushMappingMode.Absolute,
            Stretch = Stretch.Fill,
            AutoLayoutContent = false
        };

        private readonly Rectangle _view;
        private readonly Border _lens;
        private readonly Border _fallback;
        private double _pad;
        private bool _glass;

        public LiquidGlass()
        {
            // 模糊会把元素的范围撑大，中间夹一层裁剪，保证着色器收到的画面正好是 ElementSize 那么大
            _view = new Rectangle { Fill = _brush };
            _lens = new Border
            {
                Effect = _effect,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                // 透明底保证没有背景画面时，着色器收到的范围仍是这么大
                Child = new Border { ClipToBounds = true, Background = Brushes.Transparent, Child = _view }
            };

            // 与库里 Growl 半透明材质同一组画刷
            _fallback = new Border { IsHitTestVisible = false, BorderThickness = new Thickness(1) };
            _fallback.SetResourceReference(Border.BorderBrushProperty, "FloatingHighlightBrush");
            _fallback.SetResourceReference(Border.BackgroundProperty, "FloatingTintBrush");

            AddVisualChild(_fallback);
            AddVisualChild(_lens);

            SetResourceReference(ThemeTintProperty, "FloatingSurfaceBrush");
            ApplyParameters();

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            IsVisibleChanged += (_, _) => UpdateViewbox();
        }

        #region 属性

        public static readonly DependencyProperty BackdropProperty = DependencyProperty.RegisterAttached(
            nameof(Backdrop), typeof(FrameworkElement), typeof(LiquidGlass),
            new PropertyMetadata(null, (d, _) => (d as LiquidGlass)?.UpdateMode()));

        /// <summary>也能设在模板里含玻璃的控件上（SearchBarGlass 样式的搜索框），由模板转给里面的玻璃。</summary>
        public static void SetBackdrop(DependencyObject element, FrameworkElement? value) => element.SetValue(BackdropProperty, value);

        public static FrameworkElement? GetBackdrop(DependencyObject element) => (FrameworkElement?) element.GetValue(BackdropProperty);

        /// <summary>玻璃背后的元素，不能包含玻璃自己。没有设置时显示半透明底。</summary>
        public FrameworkElement? Backdrop
        {
            get => (FrameworkElement?) GetValue(BackdropProperty);
            set => SetValue(BackdropProperty, value);
        }

        public static readonly DependencyProperty CornerRadiusProperty = Register(nameof(CornerRadius), 24d);

        /// <summary>圆角，超过短边一半时就是胶囊或圆形。</summary>
        public double CornerRadius
        {
            get => (double) GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public static readonly DependencyProperty RefractionProperty = Register(nameof(Refraction), 40d);

        /// <summary>折射：最外沿看到的内容向里偏移多少；0 是平板玻璃。</summary>
        public double Refraction
        {
            get => (double) GetValue(RefractionProperty);
            set => SetValue(RefractionProperty, value);
        }

        public static readonly DependencyProperty BezelWidthProperty = Register(nameof(BezelWidth), 22d);

        /// <summary>边缘弧面的宽度，折射只发生在这一圈；比圆角大时按圆角算。</summary>
        public double BezelWidth
        {
            get => (double) GetValue(BezelWidthProperty);
            set => SetValue(BezelWidthProperty, value);
        }

        public static readonly DependencyProperty BlurRadiusProperty = Register(nameof(BlurRadius), 4d);

        /// <summary>背景的模糊半径；0 不模糊，也不占开销。</summary>
        public double BlurRadius
        {
            get => (double) GetValue(BlurRadiusProperty);
            set => SetValue(BlurRadiusProperty, value);
        }

        public static readonly DependencyProperty DispersionProperty = Register(nameof(Dispersion), 0.12d);

        /// <summary>色散：红、蓝光比绿光少折、多折的比例。</summary>
        public double Dispersion
        {
            get => (double) GetValue(DispersionProperty);
            set => SetValue(DispersionProperty, value);
        }

        public static readonly DependencyProperty HighlightProperty = Register(nameof(Highlight), 0.8d);

        /// <summary>边缘高光强度，0～1。</summary>
        public double Highlight
        {
            get => (double) GetValue(HighlightProperty);
            set => SetValue(HighlightProperty, value);
        }

        public static readonly DependencyProperty ShadowProperty = Register(nameof(Shadow), 0.7d);

        /// <summary>投影强度，0～1。</summary>
        public double Shadow
        {
            get => (double) GetValue(ShadowProperty);
            set => SetValue(ShadowProperty, value);
        }

        public static readonly DependencyProperty TintProperty = DependencyProperty.Register(
            nameof(Tint), typeof(Brush), typeof(LiquidGlass),
            new PropertyMetadata(null, (d, _) => ((LiquidGlass) d).ApplyParameters()));

        /// <summary>着色，只认纯色画刷；不设时跟随主题的浮层底色。</summary>
        public Brush? Tint
        {
            get => (Brush?) GetValue(TintProperty);
            set => SetValue(TintProperty, value);
        }

        /// <summary>主题的浮层底色。单独存放，不直接给 Tint 设资源引用：那是本地值，会压过样式里设的 Tint。</summary>
        private static readonly DependencyProperty ThemeTintProperty = DependencyProperty.Register(
            "ThemeTint", typeof(Brush), typeof(LiquidGlass),
            new PropertyMetadata(null, (d, _) => ((LiquidGlass) d).ApplyParameters()));

        public static readonly DependencyProperty TintOpacityProperty = Register(nameof(TintOpacity), 0.2d);

        /// <summary>着色浓度：0 完全透明，1 看不到背后。上面有文字时不要太低。</summary>
        public double TintOpacity
        {
            get => (double) GetValue(TintOpacityProperty);
            set => SetValue(TintOpacityProperty, value);
        }

        public static readonly DependencyProperty FallbackBackgroundProperty = DependencyProperty.Register(
            nameof(FallbackBackground), typeof(Brush), typeof(LiquidGlass),
            new PropertyMetadata(null, (d, e) => ((LiquidGlass) d).OnFallbackBackgroundChanged((Brush?) e.NewValue)));

        /// <summary>退回时的底色；不设时用主题的半透明浮层底色。</summary>
        public Brush? FallbackBackground
        {
            get => (Brush?) GetValue(FallbackBackgroundProperty);
            set => SetValue(FallbackBackgroundProperty, value);
        }

        private static readonly DependencyPropertyKey FallbackReasonPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(FallbackReason), typeof(string), typeof(LiquidGlass), new PropertyMetadata("尚未显示"));

        public static readonly DependencyProperty FallbackReasonProperty = FallbackReasonPropertyKey.DependencyProperty;

        /// <summary>当前退回半透明的原因；正在画玻璃时是 null。</summary>
        public string? FallbackReason => (string?) GetValue(FallbackReasonProperty);

        private static DependencyProperty Register(string name, double defaultValue) => DependencyProperty.Register(
            name, typeof(double), typeof(LiquidGlass),
            new PropertyMetadata(defaultValue, (d, _) => ((LiquidGlass) d).ApplyParameters()));

        #endregion

        #region 可视树与布局

        protected override int VisualChildrenCount => 2 + base.VisualChildrenCount;

        protected override Visual GetVisualChild(int index) => index switch
        {
            0 => _fallback,
            1 => _lens,
            _ => base.GetVisualChild(index - 2)
        };

        protected override Size MeasureOverride(Size constraint)
        {
            _fallback.Measure(constraint);
            return base.MeasureOverride(constraint);
        }

        protected override Size ArrangeOverride(Size arrangeSize)
        {
            var result = base.ArrangeOverride(arrangeSize);
            _fallback.Arrange(new Rect(arrangeSize));
            ArrangeLens(arrangeSize);
            return result;
        }

        private void ArrangeLens(Size size)
        {
            var rect = new Rect(size);
            rect.Inflate(_pad, _pad);
            _lens.Measure(rect.Size);
            _lens.Arrange(rect);
            _effect.ElementSize = rect.Size;
            var box = new Point4D(rect.Width / 2, rect.Height / 2, size.Width / 2, size.Height / 2);
            _effect.BoxA = box;
            _effect.BoxB = box;
            _effect.BoxC = new Point4D(box.X, box.Y, 0, 0);
            _fallback.CornerRadius = new CornerRadius(Math.Min(CornerRadius, Math.Min(size.Width, size.Height) / 2));
        }

        /// <summary>整块玻璃都能接收鼠标，不只是里面的内容。</summary>
        protected override void OnRender(DrawingContext drawingContext) =>
            drawingContext.DrawRoundedRectangle(Brushes.Transparent, null, new Rect(RenderSize), CornerRadius, CornerRadius);

        #endregion

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // Loaded 可能连续触发两次而中间没有 Unloaded，先退订避免重复
            OnUnloaded(sender, e);
            _effect.Attach();
            LiquidGlassSupport.Changed += OnSupportChanged;
            LiquidGlassOptions.StaticPropertyChanged += OnOptionsChanged;
            ApplyParameters();
            LayoutUpdated += OnLayoutUpdated;
            UpdateMode();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            LiquidGlassSupport.Changed -= OnSupportChanged;
            LiquidGlassOptions.StaticPropertyChanged -= OnOptionsChanged;
            LayoutUpdated -= OnLayoutUpdated;
            // 放开对背景的引用，重新加载时 UpdateMode 会接上
            _brush.Visual = null;
            _effect.Detach();
            if (!IsLoaded)
                StopFollowing();
        }

        private void OnSupportChanged(object? sender, EventArgs e) => UpdateMode();

        private void OnOptionsChanged(object? sender, PropertyChangedEventArgs e) => ApplyParameters();

        private void OnLayoutUpdated(object? sender, EventArgs e) => UpdateViewbox();

        private void OnFallbackBackgroundChanged(Brush? brush)
        {
            if (brush != null)
                _fallback.Background = brush;
            else
                _fallback.SetResourceReference(Border.BackgroundProperty, "FloatingTintBrush");
        }

        /// <summary>决定画玻璃还是半透明底。</summary>
        private void UpdateMode()
        {
            if (!IsLoaded)
                return;

            var reason = LiquidGlassSupport.GetFallbackReason(this);
            if (Backdrop == null)
                reason ??= "没有指定背景";
            else if (Backdrop.IsAncestorOf(this))
                reason ??= "背景包含了玻璃自己";

            var glass = reason == null;
            _glass = glass;
            _lens.Visibility = glass ? Visibility.Visible : Visibility.Collapsed;
            _fallback.Visibility = glass ? Visibility.Collapsed : Visibility.Visible;
            SetValue(FallbackReasonPropertyKey, reason);
            UpdateBackdrop();
        }

        /// <summary>着色完全不透明时背景看不见，断开引用，背景变化就不会带着玻璃重画。</summary>
        private void UpdateBackdrop()
        {
            _brush.Visual = _glass && _effect.Tint.A < 255 ? Backdrop : null;
            UpdateViewbox();
        }

        private void ApplyParameters()
        {
            var blur = Math.Max(BlurRadius, 0) * LiquidGlassOptions.Blur;
            _blur.Radius = blur;
            _view.Effect = blur >= 0.5 ? _blur : null;

            var radius = Math.Max(CornerRadius, 0);
            _effect.Shape = new Point4D(radius, radius, 0, Math.Max(BezelWidth, 0) * LiquidGlassOptions.BezelWidth);
            _effect.Optics = new Point4D(Math.Max(Refraction, 0) * LiquidGlassOptions.Refraction, Dispersion * LiquidGlassOptions.Dispersion,
                Highlight * LiquidGlassOptions.Highlight, Shadow * LiquidGlassOptions.Shadow);
            // 略微提高饱和度，模糊之后颜色不发灰
            _effect.Finish = new Point4D(20, 4, 1.2, 0);

            var color = ((Tint ?? GetValue(ThemeTintProperty)) as SolidColorBrush)?.Color ?? Colors.White;
            _effect.FillTop = color;
            _effect.FillBottom = color;
            // 完全不透明的是实心圆钮之类，不跟随全局不透明度
            color.A = (byte) Math.Round(255 * Math.Clamp(TintOpacity, 0, 1));
            if (color.A < 255)
                color = LiquidGlassOptions.Fade(color);
            var opaque = color.A == 255;
            var changed = opaque != (_effect.Tint.A == 255);
            _effect.Tint = color;
            if (changed && IsLoaded)
                UpdateBackdrop();

            // 模糊后的画面在最外一圈会变淡，多取一个模糊半径，玻璃范围内就不受影响
            var pad = Math.Max(ShadowExtent, Math.Ceiling(blur));
            if (pad != _pad)
            {
                _pad = pad;
                InvalidateArrange();
            }
        }

        private long _motionEnd;
        private bool _isFollowing;

        /// <summary>
        ///     接下来这段时间里玻璃被 RenderTransform 移动（抽屉滑出、通知滑入）：没有布局事件，每帧对一次取景框，到时间自己停。
        /// </summary>
        internal void FollowMotion(TimeSpan duration)
        {
            _motionEnd = Math.Max(_motionEnd, Environment.TickCount64 + (long) duration.TotalMilliseconds);
            if (!_isFollowing)
            {
                _isFollowing = true;
                CompositionTarget.Rendering += OnRendering;
            }
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            UpdateViewbox();
            if (Environment.TickCount64 >= _motionEnd)
                StopFollowing();
        }

        private void StopFollowing()
        {
            if (!_isFollowing)
                return;
            _isFollowing = false;
            CompositionTarget.Rendering -= OnRendering;
        }

        /// <summary>让画刷取景框对准玻璃正后方。</summary>
        private void UpdateViewbox()
        {
            if (_brush.Visual == null || Backdrop is not { } backdrop || !IsVisible || ActualWidth <= 0 || ActualHeight <= 0)
                return;

            // VisualBrush 的绝对坐标包含背景元素自己的偏移，所以换算到它父元素的坐标系
            if (VisualTreeHelper.GetParent(backdrop) is not Visual parent
                || PresentationSource.FromVisual(parent) != PresentationSource.FromVisual(this))
                return;

            var rect = new Rect(RenderSize);
            rect.Inflate(_pad, _pad);
            rect = TransformToVisual(parent).TransformBounds(rect);
            if (rect != _brush.Viewbox)
                _brush.Viewbox = rect;
        }
    }
}
