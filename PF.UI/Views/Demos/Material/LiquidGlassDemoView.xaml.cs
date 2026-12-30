using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PF.UI.Controls;
using PF.UI.Views.Controls;

namespace PF.UI.Views.Demos
{
    /// <summary>
    ///     液态玻璃样板页：只看效果和帧率，没有业务数据，所以没有 ViewModel。
    ///     玻璃在 PF.UI.Controls 的 Controls/LiquidGlass，着色器在它的 Shaders。
    /// </summary>
    public partial class LiquidGlassDemoView : UserControl
    {
        private const double ScrollSpeed = 120;

        private const string Usage = """
            <Grid>
                <!-- 背景：玻璃透出来的内容 -->
                <ScrollViewer x:Name="Page"> … </ScrollViewer>

                <!-- 玻璃：放在背景后面声明，叠在上面 -->
                <pf:LiquidGlass Backdrop="{Binding ElementName=Page}"
                                      CornerRadius="32" Refraction="45" BlurRadius="5"
                                      Dispersion="0.12" BezelWidth="26" TintOpacity="0.72"
                                      HorizontalAlignment="Center" VerticalAlignment="Bottom">
                    … 按钮、文字 …
                </pf:LiquidGlass>
            </Grid>
            """;

        private Point _grab;
        private TimeSpan _lastScroll;
        private double _direction = 1;

        public LiquidGlassDemoView()
        {
            InitializeComponent();
            UsageCode.Code = Usage;
            DeviceList.ItemsSource = CreateDevices();

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            OnUnloaded(sender, e);
            LiquidGlassSupport.Changed += OnSupportChanged;
            if (AutoScrollBox.IsChecked == true)
                CompositionTarget.Rendering += OnAutoScroll;
            LiquidGlassSupport.ForceFallback = FallbackBox.IsChecked == true;
            LiquidGlassSupport.Motion = _motion;
            UpdateStatus();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            LiquidGlassSupport.Changed -= OnSupportChanged;
            CompositionTarget.Rendering -= OnAutoScroll;
            // 强制退回和固定动效只用来在这一页预览，离开后恢复
            LiquidGlassSupport.ForceFallback = false;
            LiquidGlassSupport.Motion = LiquidMotion.Random;
        }

        private LiquidMotion _motion = LiquidMotion.Random;

        private void OnMotionChecked(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is RadioButton { Tag: LiquidMotion motion })
                LiquidGlassSupport.Motion = _motion = motion;
        }

        private void OnSupportChanged(object? sender, EventArgs e) => UpdateStatus();

        private void UpdateStatus()
        {
            var reason = LiquidGlassSupport.GetFallbackReason(this);
            StatusText.Text = (reason == null ? "正在画液态玻璃" : $"已退回半透明：{reason}")
                              + $" · 渲染层级 {RenderCapability.Tier >> 16}";
        }

        private void OnForceFallbackChanged(object sender, RoutedEventArgs e) =>
            LiquidGlassSupport.ForceFallback = FallbackBox.IsChecked == true;

        // ─── 拖动玻璃 ─────────────────────────────────────────────────────

        private void OnGlassMouseDown(object sender, MouseButtonEventArgs e)
        {
            var glass = (LiquidGlass) sender;
            _grab = e.GetPosition(glass);
            glass.CaptureMouse();
            e.Handled = true;
        }

        private void OnGlassMouseMove(object sender, MouseEventArgs e)
        {
            var glass = (LiquidGlass) sender;
            if (!glass.IsMouseCaptured)
                return;

            var position = e.GetPosition(DragStage);
            Canvas.SetLeft(glass, Math.Clamp(position.X - _grab.X, 0, Math.Max(0, DragStage.ActualWidth - glass.ActualWidth)));
            Canvas.SetTop(glass, Math.Clamp(position.Y - _grab.Y, 0, Math.Max(0, DragStage.ActualHeight - glass.ActualHeight)));
        }

        private void OnGlassMouseUp(object sender, MouseButtonEventArgs e) => ((LiquidGlass) sender).ReleaseMouseCapture();

        // ─── 背景滚动 ─────────────────────────────────────────────────────

        /// <summary>样板里的滚动区到头后把滚轮交还给页面，否则鼠标停在上面时整页滚不动。</summary>
        private void OnStageMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var scroll = (System.Windows.Controls.ScrollViewer) sender;
            var atEnd = e.Delta > 0 ? scroll.VerticalOffset <= 0 : scroll.VerticalOffset >= scroll.ScrollableHeight;
            if (!atEnd)
                return;

            e.Handled = true;
            (VisualTreeHelper.GetParent(scroll) as UIElement)?.RaiseEvent(
                new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = scroll });
        }

        private void OnAutoScrollChanged(object sender, RoutedEventArgs e)
        {
            CompositionTarget.Rendering -= OnAutoScroll;
            _lastScroll = TimeSpan.Zero;
            if (AutoScrollBox.IsChecked == true)
                CompositionTarget.Rendering += OnAutoScroll;
        }

        private void OnAutoScroll(object? sender, EventArgs e)
        {
            var now = ((RenderingEventArgs) e).RenderingTime;
            if (now == _lastScroll)
                return;

            var step = _lastScroll == TimeSpan.Zero ? 0 : Math.Min((now - _lastScroll).TotalSeconds, 0.1) * ScrollSpeed;
            _lastScroll = now;

            // 以第一块背景为准来回滚，列表按同样的方向走，到头就停着等
            var target = ArtScroll.VerticalOffset + step * _direction;
            if (target >= ArtScroll.ScrollableHeight)
                _direction = -1;
            else if (target <= 0)
                _direction = 1;
            ArtScroll.ScrollToVerticalOffset(target);
            ListScroll.ScrollToVerticalOffset(ListScroll.VerticalOffset + step * _direction);
        }

        // ─── 示例数据 ─────────────────────────────────────────────────────

        private sealed record Device(PackIconKind Icon, string Name, string Detail, string State, Brush Color);

        private static Device[] CreateDevices()
        {
            (PackIconKind, string, string, string, string)[] rows =
            {
                (PackIconKind.CameraOutline, "上视相机", "曝光 1200 μs，增益 2.0", "运行", "#1B7FBD"),
                (PackIconKind.WaterOpacity, "点胶阀", "累计 18,240 点，胶量余 62%", "运行", "#2E9E5B"),
                (PackIconKind.ChartLine, "加热平台", "设定 185.0 ℃，实际 184.7 ℃", "升温", "#E07A1F"),
                (PackIconKind.Ruler, "Z 轴测高", "上次标定 12 月 28 日", "待机", "#6A3FB5"),
                (PackIconKind.Bell, "真空吸附", "压力 -42 kPa，低于下限", "报警", "#D7263D"),
                (PackIconKind.CropFree, "治具识别", "二维码 JIG-0317", "运行", "#0F9D8A"),
                (PackIconKind.CogOutline, "X 轴伺服", "位置 128.402 mm，负载 31%", "运行", "#1B7FBD"),
                (PackIconKind.FormatListBulleted, "生产批次", "LOT-20261230-02，完成 412 / 800", "生产中", "#2E9E5B"),
                (PackIconKind.ShareVariant, "数据上传", "队列 0 条，最近一次 07:16", "正常", "#6A3FB5"),
                (PackIconKind.HandBackRightOutline, "安全门", "4 扇全部关闭", "正常", "#E07A1F")
            };

            return Array.ConvertAll(rows, r =>
            {
                var brush = new SolidColorBrush((Color) ColorConverter.ConvertFromString(r.Item5));
                brush.Freeze();
                return new Device(r.Item1, r.Item2, r.Item3, r.Item4, brush);
            });
        }
    }
}
