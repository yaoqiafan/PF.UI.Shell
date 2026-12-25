using PF.UI.Controls;
using PF.UI.Shared.Data;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection.Metadata;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace PF.UI.Resources
{
    /// <summary>
    /// Splash.xaml 的交互逻辑
    /// </summary>
    public partial class Splash : PF.UI.Controls.Window
    {
       
        /// <summary>
        /// 初始化实例
        /// </summary>
        public Splash()
        {
            InitializeComponent();
            ApplyChromeMode();
            UpdateLogo();
            PF.UI.Shared.Tools.ThemeManager.ThemeChanged += OnThemeChanged;
            Closed += (_, _) => PF.UI.Shared.Tools.ThemeManager.ThemeChanged -= OnThemeChanged;
        }

        private void OnThemeChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(new Action(() =>
        {
            UpdateLogo();
            UpdateTints();
        }));

        /// <summary>
        /// 暗色主题下，自带 LOGO（深绿色）在深色底上看不清，换成同形状的亮绿色版本；亮色主题、
        /// 以及消费项目自己设置的 LogoSource 原样显示。
        /// </summary>
        private void UpdateLogo()
        {
            if (LogoImage == null)
            {
                return;
            }

            var source = LogoSource;
            LogoImage.Source = PF.UI.Shared.Tools.ThemeManager.IsDark && ReferenceEquals(source, DefaultLogo.Value)
                ? DarkDefaultLogo.Value
                : source;
            UpdateLogoShineMask();
        }

        /// <summary>暗色主题下自带 LOGO 的颜色（亮绿）。</summary>
        private static readonly Color DarkLogoColor = Color.FromRgb(0x3B, 0xD9, 0xB6);

        private static readonly Lazy<ImageSource> DefaultLogo = new(CreateDefaultLogoSource);

        private static readonly Lazy<ImageSource> DarkDefaultLogo = new(() => Recolor((BitmapSource)DefaultLogo.Value, DarkLogoColor));

        /// <summary>保留每个像素的透明度，颜色统一换成 color（LOGO 是单色图，抗锯齿边缘不受影响）。</summary>
        private static BitmapSource Recolor(BitmapSource source, Color color)
        {
            var bgra = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
            var stride = bgra.PixelWidth * 4;
            var pixels = new byte[stride * bgra.PixelHeight];
            bgra.CopyPixels(pixels, stride, 0);
            for (var i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = color.B;
                pixels[i + 1] = color.G;
                pixels[i + 2] = color.R;
            }

            var result = BitmapSource.Create(bgra.PixelWidth, bgra.PixelHeight, source.DpiX, source.DpiY,
                PixelFormats.Bgra32, null, pixels, stride);
            result.Freeze();
            return result;
        }

        #region 3.0 窗口模式

        /// <summary>卡片内容区的宽高（各模式下卡片大小一致）。</summary>
        private const double CardWidth = 788;
        private const double CardHeight = 448;

        /// <summary>透明卡片模式下留给投影的外边距。</summary>
        private const double ShadowMargin = 16;

        private static readonly Version OsVersion = Environment.OSVersion.Version;

        private static bool IsWindows11 => OsVersion.Major >= 10 && OsVersion.Build >= 22000;

        static Splash()
        {
            // 启动屏上的文字比主窗口少，材质可以更通透一些
            MaterialOpacityProperty.OverrideMetadata(typeof(Splash), new PropertyMetadata(0.1));
        }

        /// <summary>
        /// WindowModeProperty
        /// </summary>
        public static readonly DependencyProperty WindowModeProperty = DependencyProperty.Register(
            nameof(WindowMode), typeof(SplashWindowMode), typeof(Splash),
            new PropertyMetadata(SplashWindowMode.Auto, OnWindowModeChanged));

        /// <summary>
        /// 窗口模式，默认 Auto。必须在 Show / ShowDialog 之前设置，显示后再改无效。见 <see cref="SplashWindowMode"/>。
        /// </summary>
        public SplashWindowMode WindowMode
        {
            get => (SplashWindowMode)GetValue(WindowModeProperty);
            set => SetValue(WindowModeProperty, value);
        }

        private static readonly DependencyPropertyKey ActualWindowModePropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(ActualWindowMode), typeof(SplashWindowMode), typeof(Splash), new PropertyMetadata(SplashWindowMode.Auto));

        /// <summary>
        /// ActualWindowModeProperty
        /// </summary>
        public static readonly DependencyProperty ActualWindowModeProperty = ActualWindowModePropertyKey.DependencyProperty;

        /// <summary>
        /// 实际使用的模式（只读）。Auto 或系统不支持半透明时，这里给出最终落到的模式。
        /// </summary>
        public SplashWindowMode ActualWindowMode => (SplashWindowMode)GetValue(ActualWindowModeProperty);

        private static void OnWindowModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
            => ((Splash)d).ApplyChromeMode();

        private static readonly Lazy<Brush> NoiseBrush = new(CreateNoiseBrush);

        /// <summary>64×64 的细噪点平铺画刷，只生成一次，冻结后共享。</summary>
        private static Brush CreateNoiseBrush()
        {
            const int size = 64;
            var pixels = new byte[size * size * 4];
            var random = new Random(20261221);
            for (var i = 0; i < size * size; i++)
            {
                var light = random.Next(2) == 0;
                var v = (byte)(light ? 255 : 0);
                pixels[i * 4] = v;
                pixels[i * 4 + 1] = v;
                pixels[i * 4 + 2] = v;
                pixels[i * 4 + 3] = (byte)random.Next(0, 12);
            }

            var bitmap = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
            bitmap.Freeze();
            var brush = new ImageBrush(bitmap)
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, size, size),
                ViewportUnits = BrushMappingMode.Absolute,
                Stretch = Stretch.None
            };
            brush.Freeze();
            return brush;
        }

        private SplashWindowMode ResolveWindowMode()
        {
            var mode = WindowMode;
            if (mode == SplashWindowMode.Auto)
            {
                // 按系统版本选（窗口创建前就能确定）：
                // Win10 一律仿 Mica——工控机上系统模糊常常不出（LTSC / IoT、透明效果关闭、驱动旧、远程维护），
                // 而且“开关开着却不出模糊”程序检测不到，系统模糊失败时 Win10 上是一块发黑的底；
                // 仿 Mica 读桌面壁纸自己画，不依赖系统模糊，任何电脑都一样。
                // Win11 22H2 起能用半透明才用系统材质；不能用（含 Win11 21H2、远程桌面、关闭透明效果）也用仿 Mica。
                if (IsWindows11 && WindowMaterial.SupportsSystemBackdrop && WindowMaterial.IsTranslucencyAvailable)
                {
                    return SplashWindowMode.Translucent;
                }

                return SplashWindowMode.Wallpaper;
            }

            // 指定了半透明但当前不支持（远程桌面、关闭透明效果、软件渲染、旧系统）：回到系统实底窗口
            if (mode == SplashWindowMode.Translucent && !WindowMaterial.IsTranslucencyAvailable)
            {
                return SplashWindowMode.SystemSolid;
            }

            return mode;
        }

        private WallpaperBackdrop? _wallpaperBackdrop;

        /// <summary>仿 Mica 的主题色浓度：壁纸本身没有底色，按 0.6 + 0.4 × MaterialOpacity（默认 0.1 时约 0.64）。</summary>
        private double WallpaperTintOpacity => 0.6 + 0.4 * MaterialOpacity;

        /// <summary>MaterialOpacity 常在构造之后才设：显示前按最终值更新仿 Mica 的浓度。</summary>
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            if (_wallpaperBackdrop != null)
            {
                _wallpaperBackdrop.TintOpacity = WallpaperTintOpacity;
            }
        }

        private Brush ThemeTint(string colorKey, double opacity)
        {
            var color = TryFindResource(colorKey) is Color c ? c : Colors.Gray;
            var brush = new SolidColorBrush(WindowMaterial.GetTintColor(color, opacity));
            brush.Freeze();
            return brush;
        }

        /// <summary>半透明的几块底色是按当时主题算出来的，换主题时要重算。</summary>
        private void UpdateTints()
        {
            switch (ActualWindowMode)
            {
                case SplashWindowMode.MaterialCard:
                    ContentBackground.Background = ThemeTint("RegionColor", 0.85);
                    StatusBar.Background = ThemeTint("SecondaryRegionColor", 0.92);
                    break;
                case SplashWindowMode.Translucent:
                case SplashWindowMode.Wallpaper:
                    StatusBar.Background = ThemeTint("SecondaryRegionColor", 0.3);
                    break;
            }
        }

        private void ApplyChromeMode()
        {
            // 窗口句柄创建后不能再改 AllowsTransparency
            if (new WindowInteropHelper(this).Handle != IntPtr.Zero)
            {
                return;
            }

            var mode = ResolveWindowMode();
            SetValue(ActualWindowModePropertyKey, mode);

            // 从仿 Mica 换成别的模式：不再跟着窗口和壁纸更新
            if (mode != SplashWindowMode.Wallpaper)
            {
                _wallpaperBackdrop?.Detach();
                _wallpaperBackdrop = null;
            }

            var layered = mode == SplashWindowMode.MaterialCard;

            // 分层窗口必须是无边框窗口（WindowStyle=None）。
            // 系统窗口模式要带系统边框样式：系统只在有窗口边框（WS_CAPTION）的窗口上画 Acrylic / Mica 和系统阴影，
            // WindowStyle=None 是无边框弹出窗口，设了材质也不画。标题栏由 WindowChrome 去掉（ShowNonClientArea=False），
            // 材质生效时 pf:Window 还会去掉 WS_SYSMENU，系统不会画自己的标题栏按钮。
            WindowStyle = layered ? WindowStyle.None : WindowStyle.SingleBorderWindow;
            ShowNonClientArea = false;
            AllowsTransparency = layered;
            BackdropType = mode == SplashWindowMode.Translucent ? WindowBackdropType.Acrylic : WindowBackdropType.None;

            MaterialLayer.Visibility = layered ? Visibility.Visible : Visibility.Collapsed;
            HighlightBorder.Visibility = layered ? Visibility.Visible : Visibility.Collapsed;
            ShadowLayer.Visibility = layered ? Visibility.Visible : Visibility.Collapsed;

            if (layered)
            {
                // 自绘卡片：柔和投影 + 细噪点 + 主色微光 + 内高光描边；内容底色略透一点让材质层透出来
                Background = Brushes.Transparent;
                Width = CardWidth + ShadowMargin * 2;
                Height = CardHeight + ShadowMargin * 2;
                RootLayer.Margin = new Thickness(ShadowMargin);

                // 软件渲染时去掉投影，避免低端机器卡顿
                if (!WindowMaterial.IsHardwareRendering)
                {
                    ShadowLayer.Effect = null;
                }

                NoiseLayer.Background = NoiseBrush.Value;
                Card.SetResourceReference(Border.BackgroundProperty, "BackgroundBrush");
                Card.CornerRadius = new CornerRadius(10);
                Card.BorderThickness = new Thickness(1);
                Card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                ContentBackground.CornerRadius = new CornerRadius(10, 10, 0, 0);
                StatusBar.CornerRadius = new CornerRadius(0, 0, 10, 10);
                UpdateTints();
                return;
            }

            // 系统窗口（实底或半透明）：圆角、阴影和边框由系统画
            SetResourceReference(BackgroundProperty, "BackgroundBrush");
            Width = CardWidth;
            Height = CardHeight;
            RootLayer.Margin = new Thickness(0);

            Card.CornerRadius = new CornerRadius(0);
            ContentBackground.CornerRadius = new CornerRadius(0);
            StatusBar.CornerRadius = new CornerRadius(0);

            // Win10 系统不画圆角和边框，补一圈 1 px 边框
            Card.BorderThickness = new Thickness(IsWindows11 ? 0 : 1);
            Card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");

            if (mode == SplashWindowMode.Wallpaper)
            {
                // 仿 Mica：窗口背景换成壁纸 + 主题色（只在第一次用到时读壁纸），其余同半透明
                _wallpaperBackdrop ??= WallpaperBackdrop.Attach(this, WallpaperTintOpacity);
                Background = _wallpaperBackdrop.Brush;
            }

            if (mode is SplashWindowMode.Translucent or SplashWindowMode.Wallpaper)
            {
                // 半透明：窗口背景由 pf:Window 换成材质 + MaterialOpacity 着色；卡片透明，状态栏叠一层浅底和内容区分开
                Card.Background = Brushes.Transparent;
                ContentBackground.Background = Brushes.Transparent;
                UpdateTints();
            }
            else
            {
                Card.SetResourceReference(Border.BackgroundProperty, "BackgroundBrush");
                ContentBackground.SetResourceReference(Border.BackgroundProperty, "RegionBrush");
                StatusBar.SetResourceReference(Border.BackgroundProperty, "SecondaryRegionBrush");
            }
        }

        #endregion

        /// <summary>
        /// WelcomeTextProperty
        /// </summary>
        public static readonly DependencyProperty WelcomeTextProperty = DependencyProperty.Register(
           nameof(WelcomeText), typeof(string), typeof(Splash), new PropertyMetadata(String.Empty));

        /// <summary>
        /// WelcomeText
        /// </summary>
        public string WelcomeText
        {
            get => (string)GetValue(WelcomeTextProperty);
            set => SetValue(WelcomeTextProperty, value);
        }

        /// <summary>
        /// VersionNumberProperty
        /// </summary>
        public static readonly DependencyProperty VersionNumberProperty = DependencyProperty.Register(
           nameof(VersionNumber), typeof(string), typeof(Splash), new PropertyMetadata(String.Empty));

        /// <summary>
        /// VersionNumber
        /// </summary>
        public string VersionNumber
        {
            get => (string)GetValue(VersionNumberProperty);
            set => SetValue(VersionNumberProperty, value);
        }

        /// <summary>
        /// WelcomeText_smallProperty
        /// </summary>
        public static readonly DependencyProperty WelcomeText_smallProperty = DependencyProperty.Register(
          nameof(WelcomeText_small), typeof(string), typeof(Splash), new PropertyMetadata(String.Empty));
        /// <summary>
        /// WelcomeText_small
        /// </summary>
        public string WelcomeText_small
        {
            get => (string)GetValue(WelcomeText_smallProperty);
            set => SetValue(WelcomeText_smallProperty, value);
        }

        /// <summary>
        /// LogoSourceProperty。默认沿用框架自带 LOGO，消费项目可在 CreateShell 中
        /// 通过 splash.LogoSource = ... 覆盖为自己的品牌图标/LOGO（用法与 WelcomeText 一致）。
        /// </summary>
        public static readonly DependencyProperty LogoSourceProperty = DependencyProperty.Register(
            nameof(LogoSource), typeof(ImageSource), typeof(Splash),
            new PropertyMetadata(DefaultLogo.Value, (d, _) => ((Splash)d).UpdateLogo()));

        /// <summary>
        /// LOGO/图标来源。展示时使用 Stretch="Uniform"，不会因为外部图片的长宽比例与默认图不同而变形。
        /// </summary>
        public ImageSource LogoSource
        {
            get => (ImageSource)GetValue(LogoSourceProperty);
            set => SetValue(LogoSourceProperty, value);
        }

        private static ImageSource CreateDefaultLogoSource()
        {//D:\VSprojects\Work\PF\PF.AutoFramework\Standard Library\PF.UI.Shell\PF.UI.Resources\Images\PNG\聚力LOGOico.png
            var image = new BitmapImage(new Uri("pack://application:,,,/PF.UI.Resources;component/Images/PNG/聚力LOGOico.png"));
            image.Freeze();
            return image;
        }


        /// <summary>
        /// ProgressProperty。对应 pf:WaveProgressBar 的 Value（0~100），
        /// 消费项目可在 LoadingAction 执行过程中通过 splash.Progress = xx 驱动波浪进度显示。
        /// </summary>
        public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
            nameof(Progress), typeof(double), typeof(Splash),
            new PropertyMetadata(50d, (d, e) => ((Splash)d).OnProgressChanged((double)e.NewValue)));

        /// <summary>
        /// 加载进度（0~100），绑定到 WaveProgressBar.Value。
        /// </summary>
        public double Progress
        {
            get => (double)GetValue(ProgressProperty);
            set => SetValue(ProgressProperty, value);
        }

        /// <summary>
        /// MessageinfoProperty
        /// </summary>
        public static readonly DependencyProperty MessageinfoProperty = DependencyProperty.Register(
         nameof(Messageinfo), typeof(string), typeof(Splash),
         new PropertyMetadata("Loading...", (d, e) => ((Splash)d).OnMessageinfoChanged(e.OldValue as string)));
        /// <summary>
        /// Messageinfo
        /// </summary>
        public string Messageinfo
        {
            get => (string)GetValue(MessageinfoProperty);
            set => SetValue(MessageinfoProperty, value);
        }


      
        /// <summary>
        /// MessageTypeProperty
        /// </summary>
        public static readonly DependencyProperty MessageTypeProperty = DependencyProperty.Register(
            nameof(MessageType), typeof(MsgType), typeof(Splash), new PropertyMetadata(MsgType.Info));

        /// <summary>
        /// MessageType
        /// </summary>
        public MsgType MessageType
        {
            get => (MsgType)GetValue(MessageTypeProperty);
            set => SetValue(MessageTypeProperty, value);
        }



        /// <summary>
        /// 加载ingAction
        /// </summary>
        public Func<Task<bool>> LoadingAction { get; set; } = () => Task.FromResult(true);

        /// <summary>
        /// 初始化实例
        /// </summary>
        public async void SplashLoaded()
        {
            bool res = true;

            // async void 里没接住的异常会直接结束程序，启动屏也不会关：按加载失败处理，原因放在 LoadingException
            try
            {
                if (LoadingAction != null)
                {
                    res = await LoadingAction();
                }
            }
            catch (Exception ex)
            {
                LoadingException = ex;
                System.Diagnostics.Trace.TraceError("Splash.LoadingAction: " + ex);
                res = false;
            }

            // 启动屏可以在自己的线程上：一律用它自己的 Dispatcher
            await Dispatcher.InvokeAsync(() => FinishAsync(res)).Task.Unwrap();
        }

        /// <summary>
        /// LoadingAction 抛出的异常；没有出错时为 null。出错时 ShowDialog 返回 false。
        /// </summary>
        public Exception? LoadingException { get; private set; }

        private async Task FinishAsync(bool result)
        {
            try
            {
                // 退场动画（EnableExitAnimation），播完再关
                await PlayExitAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Splash exit animation: " + ex);
            }

            try
            {
                DialogResult = result;
            }
            catch (InvalidOperationException)
            {
                // 用 Show() 打开（不是模态）时不能设 DialogResult，直接关
                Close();
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            StartEffects();
            SplashLoaded();
        }



        /// <summary>
        /// 更新Message
        /// </summary>
        public void UpdateMessage(string status, MsgType msgType = MsgType.Info)
        {
            Messageinfo = status;
            MessageType = msgType;
        }
    }


    /// <summary>
    /// 启动屏窗口模式。
    /// </summary>
    public enum SplashWindowMode
    {
        /// <summary>
        /// 自动（默认），按系统版本选：Win10 一律 Wallpaper（仿 Mica，不依赖系统模糊）；
        /// Win11 22H2 起能用半透明材质就用 Translucent，否则也用 Wallpaper（含 Win11 21H2、远程桌面、关闭透明效果）。
        /// </summary>
        Auto,

        /// <summary>
        /// 半透明材质：Win11 22H2+ 用系统亚克力（系统圆角和阴影），Win10 1809+ 用系统模糊（方角）。
        /// 远程桌面、关闭透明效果、软件渲染时自动退回 SystemSolid。模糊由系统合成器完成。
        /// 系统透明开关开着却不出模糊时程序检测不到：Win11 上是实色底，Win10 上底色发黑，Win10 工控机不建议指定。
        /// </summary>
        Translucent,

        /// <summary>
        /// 系统窗口 + 实底：圆角、阴影和边框由系统画（Win10 方角），最省资源。
        /// </summary>
        SystemSolid,

        /// <summary>
        /// 自绘圆角卡片：柔和投影 + 细噪点 + 主色微光 + 内高光描边，任何系统都有圆角。
        /// </summary>
        MaterialCard,

        /// <summary>
        /// 仿 Mica：系统窗口（Win11 圆角，系统阴影），背景读桌面壁纸自己画（缩小、模糊一次，按窗口位置取对应一块，
        /// 叠主题色，见 <see cref="WallpaperBackdrop"/>）。不用系统模糊，任何电脑都一样，不会发黑；
        /// 壁纸是纯色或没有壁纸时就是一层主题色。
        /// </summary>
        Wallpaper
    }

    /// <summary>
    /// 日志级别到颜色转换器
    /// </summary>
    public class MessageTypeToBrushConverter : IValueConverter
    {
        /// <summary>
        /// 转换值
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is MsgType level)
            {
                // 3.0：改取主题色（旧版 Info 写死白色，浅色主题下看不见）；取不到时退回旧颜色
                return level switch
                {
                    MsgType.Success => ThemeBrush("SuccessBrush", Color.FromRgb(76, 175, 80)),
                    MsgType.Warning => ThemeBrush("WarningBrush", Color.FromRgb(255, 152, 0)),
                    MsgType.Error => ThemeBrush("DangerBrush", Color.FromRgb(244, 67, 54)),
                    MsgType.Fatal => ThemeBrush("DarkDangerBrush", Color.FromRgb(183, 28, 28)),
                    _ => ThemeBrush("PrimaryTextBrush", Colors.Gray)
                };
            }
            return ThemeBrush("PrimaryTextBrush", Colors.Gray);
        }

        /// <summary>
        /// 按资源键取当前主题画刷
        /// </summary>
        private static Brush ThemeBrush(string key, Color fallback)
            => Application.Current?.TryFindResource(key) as Brush ?? new SolidColorBrush(fallback);

        /// <summary>
        /// 转换值
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

}
