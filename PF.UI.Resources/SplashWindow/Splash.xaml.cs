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
        }

        #region 3.0 窗口模式

        /// <summary>卡片内容区的宽高（两种模式下卡片大小一致）。</summary>
        private const double CardWidth = 788;
        private const double CardHeight = 448;

        /// <summary>透明卡片模式下留给投影的外边距。</summary>
        private const double ShadowMargin = 16;

        private static readonly Version OsVersion = Environment.OSVersion.Version;

        private static bool IsWindows11 => OsVersion.Major >= 10 && OsVersion.Build >= 22000;

        /// <summary>
        /// UseNativeChromeProperty
        /// </summary>
        public static readonly DependencyProperty UseNativeChromeProperty = DependencyProperty.Register(
            nameof(UseNativeChrome), typeof(bool?), typeof(Splash), new PropertyMetadata(null, OnUseNativeChromeChanged));

        /// <summary>
        /// 窗口模式。null（默认）= 按系统自动选：Win11 用系统窗口（系统圆角、阴影和边框，和 pf:Window 一致），
        /// Win10 用透明圆角卡片（Win10 系统不画圆角）。true / false 强制其中一种。
        /// 必须在 Show / ShowDialog 之前设置，显示后再改无效。
        /// </summary>
        public bool? UseNativeChrome
        {
            get => (bool?)GetValue(UseNativeChromeProperty);
            set => SetValue(UseNativeChromeProperty, value);
        }

        private static readonly DependencyPropertyKey IsNativeChromePropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(IsNativeChrome), typeof(bool), typeof(Splash), new PropertyMetadata(false));

        /// <summary>
        /// IsNativeChromeProperty
        /// </summary>
        public static readonly DependencyProperty IsNativeChromeProperty = IsNativeChromePropertyKey.DependencyProperty;

        /// <summary>
        /// 当前是否为系统窗口模式（只读，由 UseNativeChrome 和系统版本决定）。
        /// </summary>
        public bool IsNativeChrome => (bool)GetValue(IsNativeChromeProperty);

        private static void OnUseNativeChromeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
            => ((Splash)d).ApplyChromeMode();

        private void ApplyChromeMode()
        {
            // 窗口句柄创建后不能再改 AllowsTransparency
            if (new WindowInteropHelper(this).Handle != IntPtr.Zero)
            {
                return;
            }

            var native = UseNativeChrome ?? IsWindows11;
            SetValue(IsNativeChromePropertyKey, native);

            AllowsTransparency = !native;

            if (native)
            {
                // 普通窗口：背景直接用主题背景色，首帧就不会闪白
                SetResourceReference(BackgroundProperty, "BackgroundBrush");
                Width = CardWidth;
                Height = CardHeight;
                RootLayer.Margin = new Thickness(0);
                ShadowLayer.Visibility = Visibility.Collapsed;

                // Win11 由系统画圆角和边框；强制在 Win10 上用系统窗口时，系统不画圆角，补一圈 1 px 边框
                Card.CornerRadius = new CornerRadius(0);
                Card.BorderThickness = new Thickness(IsWindows11 ? 0 : 1);
                Card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                ContentBackground.CornerRadius = new CornerRadius(0);
                StatusBar.CornerRadius = new CornerRadius(0);
            }
            else
            {
                Background = Brushes.Transparent;
                Width = CardWidth + ShadowMargin * 2;
                Height = CardHeight + ShadowMargin * 2;
                RootLayer.Margin = new Thickness(ShadowMargin);
                ShadowLayer.Visibility = Visibility.Visible;

                Card.CornerRadius = new CornerRadius(10);
                Card.BorderThickness = new Thickness(1);
                Card.SetResourceReference(Border.BorderBrushProperty, "PrimaryTranspanBrush");
                ContentBackground.CornerRadius = new CornerRadius(10, 10, 0, 0);
                StatusBar.CornerRadius = new CornerRadius(0, 0, 10, 10);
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
            nameof(LogoSource), typeof(ImageSource), typeof(Splash), new PropertyMetadata(CreateDefaultLogoSource()));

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
            nameof(Progress), typeof(double), typeof(Splash), new PropertyMetadata(50d));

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
         nameof(Messageinfo), typeof(string), typeof(Splash), new PropertyMetadata("Loading..."));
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

            if (LoadingAction != null)
            {
                res = await LoadingAction();
            }

            Application.Current.Dispatcher.Invoke(() =>
            {
                this.DialogResult = res;
            });
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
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
