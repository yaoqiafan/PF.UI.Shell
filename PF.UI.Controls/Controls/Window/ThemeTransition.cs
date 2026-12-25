using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;
using PF.UI.Shared.Tools.Interop;
// .NET 9 起 WPF 自带 System.Windows.ThemeMode，与本库同名
using ThemeMode = PF.UI.Shared.Data.ThemeMode;

namespace PF.UI.Controls;

/// <summary>
///     切换主题时的涟漪扩散过渡（3.0）：新主题从点击的按钮处以圆形扩散到整个窗口。
///     <para>
///         用法：<c>ThemeTransition.Apply(ThemeMode.Dark, button);</c>；
///         切换时还要一起改别的内容（换图标等）用 <see cref="Run" />。
///     </para>
///     <para>
///         做法：把窗口当前画面从屏幕上抓下来，盖在窗口内容最上层，下面换好主题并画完一帧，再让画面上的圆孔扩大。
///         换主题的耗时发生在动画开始之前；动画期间只改圆的半径，不重新排版，也不用透明窗口。
///         动画期间窗口照常响应鼠标；没放完又点一次时，从当前画面接着扩散。
///     </para>
///     <para>关闭动画（<see cref="AnimationAssist" />）、窗口不可见、画面抓不到时直接切换。只对 origin 所在的窗口播放。</para>
/// </summary>
public static class ThemeTransition
{
    private const int SrcCopy = 0x00CC0020;

    private static RevealOverlay? _active;

    /// <summary>切换主题并播放扩散动画。</summary>
    /// <param name="mode">目标主题。</param>
    /// <param name="origin">圆心所在的元素，一般是被点击的按钮。</param>
    /// <param name="durationMs">扩散时间（毫秒）。</param>
    public static void Apply(ThemeMode mode, FrameworkElement origin, double durationMs = 500) =>
        Run(origin, () => ThemeManager.ApplyTheme(mode), durationMs);

    /// <summary>切换界面风格（微浮雕 / 扁平）并播放扩散动画，深浅主题不变。</summary>
    /// <param name="style">目标风格。</param>
    /// <param name="origin">圆心所在的元素，一般是被点击的按钮。</param>
    /// <param name="durationMs">扩散时间（毫秒）。</param>
    public static void Apply(UIStyle style, FrameworkElement origin, double durationMs = 500) =>
        Run(origin, () => ThemeManager.ApplyStyle(style), durationMs);

    /// <summary>换品牌主色并播放扩散动画，深浅主题和界面风格不变。</summary>
    /// <param name="accent">品牌主色；null 恢复默认的绿色。</param>
    /// <param name="origin">圆心所在的元素，一般是被点击的按钮。</param>
    /// <param name="durationMs">扩散时间（毫秒）。</param>
    public static void Apply(Color? accent, FrameworkElement origin, double durationMs = 500) =>
        Run(origin, () => ThemeManager.ApplyAccent(accent), durationMs);

    /// <summary>
    ///     执行 <paramref name="change" />（切换主题等会改变外观的操作），并从 <paramref name="origin" /> 处扩散出新外观。
    ///     change 总会同步执行一次。
    /// </summary>
    public static void Run(FrameworkElement origin, Action change, double durationMs = 500)
    {
        if (change == null)
        {
            throw new ArgumentNullException(nameof(change));
        }

        var overlay = AnimationAssist.IsEnabled && durationMs > 0 ? TryCreateOverlay(origin) : null;

        // 新画面已经包含上一次没放完的状态，旧的遮罩可以去掉了
        _active?.Remove();
        if (overlay == null)
        {
            change();
            return;
        }

        _active = overlay;
        overlay.Attach();
        try
        {
            change();
        }
        catch
        {
            overlay.Remove();
            throw;
        }

        overlay.Start(durationMs);
    }

    private static RevealOverlay? TryCreateOverlay(FrameworkElement origin)
    {
        try
        {
            if (origin == null || System.Windows.Window.GetWindow(origin) is not { IsVisible: true } window ||
                window.WindowState == WindowState.Minimized || FindHost(window) is not { } host ||
                PresentationSource.FromVisual(host) is not HwndSource { CompositionTarget: { } target } source)
            {
                return null;
            }

            // 禁止截屏的窗口抓到的是黑屏
            if (GetWindowDisplayAffinity(source.Handle, out var affinity) && affinity != 0)
            {
                return null;
            }

            var scale = target.TransformToDevice;
            var bounds = new Rect(host.PointToScreen(new Point()), new Size(host.ActualWidth * scale.M11, host.ActualHeight * scale.M22));
            var snapshot = CaptureWindowArea(source.Handle, bounds, out var stretched);
            if (snapshot == null)
            {
                return null;
            }

            var center = origin.TranslatePoint(new Point(origin.ActualWidth / 2, origin.ActualHeight / 2), host);
            var size = stretched
                ? new Size(host.ActualWidth, host.ActualHeight)
                : new Size(snapshot.PixelWidth / scale.M11, snapshot.PixelHeight / scale.M22);
            return new RevealOverlay(host, snapshot, size, center, stretched);
        }
        catch (Exception)
        {
            // 过渡只是装饰，任何失败都退回直接切换
            return null;
        }
    }

    /// <summary>从外到内找第一个铺满窗口的 Grid（pf:Window 是模板最外层的 Grid，连标题栏一起盖住）。</summary>
    private static Grid? FindHost(System.Windows.Window window)
    {
        var minArea = window.ActualWidth * window.ActualHeight * 0.8;
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(window);
        for (var visited = 0; queue.Count > 0 && visited < 200; visited++)
        {
            var node = queue.Dequeue();
            if (node is Grid { IsItemsHost: false, IsVisible: true } grid && grid.ActualWidth * grid.ActualHeight >= minArea)
            {
                return grid;
            }

            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                queue.Enqueue(VisualTreeHelper.GetChild(node, i));
            }
        }

        return null;
    }

    /// <summary>
    ///     抓窗口的一块，<paramref name="bounds" /> 是本进程看到的屏幕坐标。
    ///     程序没有声明按显示器感知 DPI 时（WPF 默认），启动后改分辨率 / 缩放、或把窗口移到缩放不同的副屏，
    ///     系统会拉伸窗口，并把虚拟坐标给程序，而屏幕上是真实像素，直接抓会偏移、大小不对。
    ///     所以切到按显示器感知的线程上下文取窗口的真实位置，按比例换算后再抓。
    /// </summary>
    /// <param name="hwnd">窗口句柄。</param>
    /// <param name="bounds">要抓的区域。</param>
    /// <param name="stretched">窗口正被系统拉伸：画面的像素数与窗口自己的像素数不同，显示时要缩放。</param>
    private static BitmapSource? CaptureWindowArea(IntPtr hwnd, Rect bounds, out bool stretched)
    {
        stretched = false;
        if (!InteropMethods.GetWindowRect(hwnd, out var seen))
        {
            return null;
        }

        var previous = IntPtr.Zero;
        try
        {
            // Win10 1703 起；更早的系统没有这个上下文，按原坐标抓
            previous = SetThreadDpiAwarenessContext(PerMonitorAwareV2);
        }
        catch (EntryPointNotFoundException)
        {
        }

        try
        {
            if (previous != IntPtr.Zero && InteropMethods.GetWindowRect(hwnd, out var real) &&
                seen.Right > seen.Left && seen.Bottom > seen.Top)
            {
                var ratioX = (double) (real.Right - real.Left) / (seen.Right - seen.Left);
                var ratioY = (double) (real.Bottom - real.Top) / (seen.Bottom - seen.Top);

                // 取整误差（1 个像素）不算拉伸
                stretched = Math.Abs(ratioX - 1) > 0.01 || Math.Abs(ratioY - 1) > 0.01;
                bounds = stretched
                    ? new Rect(real.Left + (bounds.X - seen.Left) * ratioX, real.Top + (bounds.Y - seen.Top) * ratioY,
                        bounds.Width * ratioX, bounds.Height * ratioY)
                    : new Rect(bounds.X + real.Left - seen.Left, bounds.Y + real.Top - seen.Top, bounds.Width, bounds.Height);
            }

            return CaptureScreen((int) Math.Round(bounds.X), (int) Math.Round(bounds.Y),
                (int) Math.Round(bounds.Width), (int) Math.Round(bounds.Height));
        }
        finally
        {
            if (previous != IntPtr.Zero)
            {
                SetThreadDpiAwarenessContext(previous);
            }
        }
    }

    private static readonly IntPtr PerMonitorAwareV2 = new(-4);

    [DllImport("user32.dll")]
    private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);

    /// <summary>
    ///     抓屏幕上的一块。比 RenderTargetBitmap 快得多（后者在 CPU 上把整个窗口重画一遍，带阴影时尤其慢），
    ///     也能抓到 HwndHost 和窗口半透明材质；窗口在屏幕外的部分本来就看不见，抓不到也没关系。
    /// </summary>
    private static BitmapSource? CaptureScreen(int x, int y, int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            return null;
        }

        var screen = InteropMethods.GetDC(IntPtr.Zero);
        if (screen == IntPtr.Zero)
        {
            return null;
        }

        var memory = IntPtr.Zero;
        var bitmap = IntPtr.Zero;
        try
        {
            memory = InteropMethods.CreateCompatibleDC(screen);
            bitmap = InteropMethods.CreateCompatibleBitmap(screen, width, height);
            if (memory == IntPtr.Zero || bitmap == IntPtr.Zero)
            {
                return null;
            }

            var old = InteropMethods.SelectObject(memory, bitmap);
            var copied = InteropMethods.BitBlt(memory, 0, 0, width, height, screen, x, y, SrcCopy);
            InteropMethods.SelectObject(memory, old);
            if (!copied)
            {
                return null;
            }

            var source = Imaging.CreateBitmapSourceFromHBitmap(bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        finally
        {
            if (bitmap != IntPtr.Zero)
            {
                InteropMethods.DeleteObject(bitmap);
            }

            if (memory != IntPtr.Zero)
            {
                InteropMethods.DeleteDC(memory);
            }

            InteropMethods.ReleaseDC(IntPtr.Zero, screen);
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowDisplayAffinity(IntPtr hwnd, out uint affinity);

    /// <summary>盖在窗口内容最上层的旧画面，中间有一个逐渐变大的圆孔。</summary>
    private sealed class RevealOverlay : FrameworkElement
    {
        private readonly Grid _host;
        private readonly Size _size;
        private readonly ImageBrush _brush;
        private readonly EllipseGeometry _hole;
        private readonly Geometry _shape;
        private double _durationMs;
        private int _frames;
        private bool _removed;

        public RevealOverlay(Grid host, BitmapSource snapshot, Size size, Point center, bool stretched)
        {
            _host = host;
            _size = size;
            _hole = new EllipseGeometry(center, 0, 0);

            // 奇偶填充：矩形减去圆。画刷用绝对坐标，圆变大时图像不会跟着缩放
            _shape = new GeometryGroup
            {
                FillRule = FillRule.EvenOdd,
                Children = { new RectangleGeometry(new Rect(size)), _hole }
            };
            _brush = new ImageBrush(snapshot)
            {
                ViewportUnits = BrushMappingMode.Absolute,
                Viewport = new Rect(size),
                Stretch = Stretch.Fill
            };
            // 像素一一对应时用最近邻，画面不会发虚；被系统拉伸时要缩放，用高质量插值
            RenderOptions.SetBitmapScalingMode(_brush, stretched ? BitmapScalingMode.HighQuality : BitmapScalingMode.NearestNeighbor);

            IsHitTestVisible = false;
            ClipToBounds = true;
            Panel.SetZIndex(this, int.MaxValue);
            Grid.SetRowSpan(this, Math.Max(1, host.RowDefinitions.Count));
            Grid.SetColumnSpan(this, Math.Max(1, host.ColumnDefinitions.Count));
        }

        public void Attach()
        {
            _host.Children.Add(this);
            _host.SizeChanged += OnHostSizeChanged;
            _host.Unloaded += OnHostUnloaded;
        }

        public void Start(double durationMs)
        {
            if (_removed)
            {
                return;
            }

            _durationMs = durationMs;
            CompositionTarget.Rendering += OnRendering;
        }

        /// <summary>第一次回调在新主题排版、绘制之前，第二次说明那一帧已经画完：从这里开始计时，动画不会一开头就跳一大段。</summary>
        private void OnRendering(object? sender, EventArgs e)
        {
            if (++_frames < 2)
            {
                return;
            }

            CompositionTarget.Rendering -= OnRendering;
            var center = _hole.Center;
            var dx = Math.Max(center.X, _size.Width - center.X);
            var dy = Math.Max(center.Y, _size.Height - center.Y);
            var animation = new DoubleAnimation(0, Math.Sqrt(dx * dx + dy * dy) + 1, TimeSpan.FromMilliseconds(_durationMs))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            _hole.BeginAnimation(EllipseGeometry.RadiusYProperty, animation);
            var last = animation.Clone();
            last.Completed += (_, _) => Remove();
            _hole.BeginAnimation(EllipseGeometry.RadiusXProperty, last);
        }

        public void Remove()
        {
            if (_removed)
            {
                return;
            }

            _removed = true;
            CompositionTarget.Rendering -= OnRendering;
            _host.SizeChanged -= OnHostSizeChanged;
            _host.Unloaded -= OnHostUnloaded;
            _hole.BeginAnimation(EllipseGeometry.RadiusXProperty, null);
            _hole.BeginAnimation(EllipseGeometry.RadiusYProperty, null);
            _host.Children.Remove(this);
            if (ReferenceEquals(_active, this))
            {
                _active = null;
            }
        }

        /// <summary>窗口大小变了，旧画面对不上，直接结束。</summary>
        private void OnHostSizeChanged(object sender, SizeChangedEventArgs e) => Remove();

        private void OnHostUnloaded(object sender, RoutedEventArgs e) => Remove();

        /// <summary>不占布局空间，不影响宿主 Grid 的行高列宽。</summary>
        protected override Size MeasureOverride(Size availableSize) => default;

        protected override Size ArrangeOverride(Size finalSize) => finalSize;

        protected override void OnRender(DrawingContext drawingContext) => drawingContext.DrawGeometry(_brush, null, _shape);
    }
}
