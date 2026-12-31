using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PF.UI.Controls;
using PF.UI.Views.Controls;

namespace PF.UI.Views.Demos
{
    /// <summary>
    ///     液态玻璃演示页：只看效果和帧率，没有业务数据，所以没有 ViewModel。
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

            <!-- 浮在内容上的搜索框 -->
            <pf:SearchBar Style="{StaticResource SearchBarGlass}"
                          pf:LiquidGlass.Backdrop="{Binding ElementName=Page}" />

            <!-- 表格、树：默认关闭，要用时各自打开 -->
            <DataGrid SelectionMode="Single" pf:LiquidSelection.IsEnabled="True" />
            <TreeView pf:LiquidSelection.IsEnabled="True" />
            <ListBox pf:LiquidSelection.IsEnabled="True" />

            <!-- 抽屉、页内对话框：默认关闭；内容自己不要再设背景 -->
            <pf:Drawer IsLiquidGlass="True"> … </pf:Drawer>
            <pf:DialogOverlay IsLiquidGlass="True"> … </pf:DialogOverlay>

            <!-- 全局参数：代码里 LiquidGlassOptions.Refraction = 1.5，或者在设置页直接绑定 -->
            <Slider Maximum="3" Value="{Binding Path=(pf:LiquidGlassOptions.Refraction), Mode=TwoWay}" />
            """;

        private Point _grab;
        private TimeSpan _lastScroll;
        private double _direction = 1;

        public LiquidGlassDemoView()
        {
            InitializeComponent();
            UsageCode.Code = Usage;
            DeviceList.ItemsSource = TagList.ItemsSource = CreateDevices();
            RecipeBox.ItemsSource = SearchRecipeBox.ItemsSource = AutoRecipeBox.ItemsSource = RecipeList.ItemsSource = new[] { "配方 01 标准件", "配方 02 薄板", "配方 03 厚铜", "配方 04 软板", "配方 05 试产", "配方 06 返修" };
            SingleGrid.ItemsSource = CreateJoints(5000);
            MultiGrid.ItemsSource = CreateJoints(40);
            JointList.ItemsSource = CreateJoints(40);
            Viewer.ImageSource = CreateBoardImage();
            CompareBefore.Source = Viewer.ImageSource;
            CompareAfter.Source = new FormatConvertedBitmap((BitmapSource) Viewer.ImageSource, PixelFormats.Gray8, null, 0);

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnPrevStep(object sender, RoutedEventArgs e) => Steps.Prev();

        private void OnNextStep(object sender, RoutedEventArgs e) => Steps.Next();

        private void OnShowGrowl(object sender, RoutedEventArgs e) => Growl.Info("配方 02 薄板已下发，设备准备就绪");

        private void OnShowDrawer(object sender, RoutedEventArgs e) => GlassDrawer.IsOpen = true;

        private async void OnShowDialog(object sender, RoutedEventArgs e)
        {
            var close = new Button { Content = "知道了", Width = 110, Margin = new Thickness(0, 16, 0, 0) };
            close.Click += (_, _) => DialogOverlay.Close(null, GlassDialog.Token);
            var text = new TextBlock { Text = "真空压力低于设定值，请检查吸嘴。", TextWrapping = TextWrapping.Wrap };
            text.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryTextBrush");
            await DialogOverlay.Show(new StackPanel { Width = 220, Margin = new Thickness(24), Children = { text, close } }, GlassDialog.Token);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            OnUnloaded(sender, e);
            LiquidGlassSupport.Changed += OnSupportChanged;
            if (AutoScrollBox.IsChecked == true)
                CompositionTarget.Rendering += OnAutoScroll;
            LiquidGlassSupport.ForceFallback = FallbackBox.IsChecked == true;
            LiquidGlassOptions.StaticPropertyChanged += OnOptionsChanged;
            UpdateMotion();
            UpdateStatus();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            LiquidGlassSupport.Changed -= OnSupportChanged;
            CompositionTarget.Rendering -= OnAutoScroll;
            LiquidGlassOptions.StaticPropertyChanged -= OnOptionsChanged;
            // 强制退回只用来在这一页预览，离开后恢复
            LiquidGlassSupport.ForceFallback = false;
        }

        private void OnMotionChecked(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is RadioButton { Tag: LiquidMotion motion })
                LiquidGlassOptions.Motion = motion;
        }

        private void OnOptionsChanged(object? sender, PropertyChangedEventArgs e) => UpdateMotion();

        private void OnResetOptions(object sender, RoutedEventArgs e) => LiquidGlassOptions.Reset();

        /// <summary>动效是全局参数，别处（窗口右上角的菜单）改了这里跟着变。</summary>
        private void UpdateMotion()
        {
            foreach (var item in MotionGroup.Items)
            {
                if (item is RadioButton { Tag: LiquidMotion motion } button && motion == LiquidGlassOptions.Motion)
                    button.IsChecked = true;
            }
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

        /// <summary>演示里的滚动区到头后把滚轮交还给页面，否则鼠标停在上面时整页滚不动。</summary>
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

        private sealed record Joint(int Id, string Name, double Offset);

        private static Joint[] CreateJoints(int count)
        {
            // 固定种子，每次打开内容一样
            var random = new Random(7);
            var joints = new Joint[count];
            for (var i = 0; i < count; i++)
                joints[i] = new Joint(i + 1, $"{"RCUQ"[i % 4]}{i / 4 + 1:000}", random.NextDouble() * 0.05);
            return joints;
        }

        /// <summary>画一张电路板图给图片查看器用，免得往仓库里放图片文件。</summary>
        private static BitmapFrame CreateBoardImage()
        {
            const int width = 1200, height = 800;
            var random = new Random(3);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x0E, 0x6B, 0x4A)), null, new Rect(0, 0, width, height));
                var trace = new Pen(new SolidColorBrush(Color.FromRgb(0x3F, 0xB9, 0x86)), 6);
                for (var i = 0; i < 26; i++)
                {
                    var y = 20 + i * 30;
                    var x = random.Next(200, 900);
                    dc.DrawLine(trace, new Point(0, y), new Point(x, y));
                    dc.DrawLine(trace, new Point(x, y), new Point(x + 60, y + 60));
                    dc.DrawEllipse(Brushes.Gold, null, new Point(x + 60, y + 60), 11, 11);
                }

                Color[] parts = { Color.FromRgb(0x20, 0x24, 0x28), Color.FromRgb(0xC9, 0xCF, 0xD4), Color.FromRgb(0xD9, 0x8E, 0x32), Color.FromRgb(0x2B, 0x6C, 0xC4) };
                for (var i = 0; i < 46; i++)
                {
                    var body = new Rect(random.Next(20, width - 150), random.Next(20, height - 90), random.Next(40, 130), random.Next(26, 70));
                    dc.DrawRoundedRectangle(new SolidColorBrush(parts[i % parts.Length]), new Pen(Brushes.White, 2), body, 4, 4);
                }
            }

            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var frame = BitmapFrame.Create(bitmap);
            frame.Freeze();
            return frame;
        }
    }
}
