using PF.UI.Controls;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation;
using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PF.UI.ViewModels.Demos
{
    public class WindowsDemoViewModel : DemoViewModelBase, IDestructible
    {
        private readonly Screenshot _screenshot = new();

        public WindowsDemoViewModel()
        {
            // 用实例事件：订阅与 _screenshot 同生命周期，不会像静态 Screenshot.Snapped 那样每次导航泄漏一个 VM
            _screenshot.Captured += OnSnapped;
        }

        /// <summary>Prism 在移除本 VM 时调用。</summary>
        public void Destroy()
        {
            _screenshot.Captured -= OnSnapped;
        }

        public ObservableCollection<DemoTocItem> TocItems { get; } = new()
        {
            new DemoTocItem { Anchor = "PfWindow", Title = "pf:Window",     Sub = "自定义标题栏基础窗口" },
            new DemoTocItem { Anchor = "Effects",  Title = "特效窗口",      Sub = "BlurWindow · GlowWindow" },
            new DemoTocItem { Anchor = "Screenshot", Title = "Screenshot", Sub = "框选截图" },
        };

        private string _lastResult = "点击按钮打开演示窗口...";
        public string LastResult
        {
            get => _lastResult;
            set => SetProperty(ref _lastResult, value);
        }

        // ─── pf:Window ────────────────────────────────────────────────────

        public DelegateCommand OpenPfWindowCommand => new(() =>
        {
            var content = BuildContent(
                "pf:Window — 自定义标题栏",
                "· 非客户区完全自定义：标题、图标、最小化/最大化/关闭按钮\n" +
                "· NonClientAreaContent 可向标题栏注入任意 UI 元素\n" +
                "· Loaded 时自动播放 CubicEase 弹出动画（Opacity + ScaleTransform）\n" +
                "· IsFullScreen 全屏切换不改变 WindowState 语义\n" +
                "· ShowNonClientArea=False 可隐藏整个标题栏（纯内容窗口）");
            var win = new PF.UI.Controls.Window
            {
                Title = "pf:Window 演示",
                Width = 520, Height = 320,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = content
            };
            win.Show();
            LastResult = $"pf:Window 已打开  ({DateTime.Now:HH:mm:ss})";
        });

        // ─── Win11 窗口属性（3.0）──────────────────────────────────────────

        private double _windowMaterialOpacity = 0.3;

        /// <summary>演示窗口与主窗口的材质浓度。</summary>
        public double WindowMaterialOpacity
        {
            get => _windowMaterialOpacity;
            set
            {
                if (SetProperty(ref _windowMaterialOpacity, value) && MainWindowTranslucent
                    && Application.Current?.MainWindow is PF.UI.Controls.Window main)
                {
                    main.MaterialOpacity = value;
                }
            }
        }

        /// <summary>当前电脑能否用半透明材质，以及原因。</summary>
        public string MaterialStatus
        {
            get
            {
                var os = $"当前系统：{WindowMaterial.OSDescription}。";
                if (WindowMaterial.IsTranslucencyAvailable)
                {
                    return os + (WindowMaterial.SupportsSystemBackdrop
                        ? "支持半透明：系统材质（Win11 22H2 起，系统圆角和阴影）。"
                        : "支持半透明：系统模糊（Win10，方角）。") +
                        "系统透明开关开着却不出模糊时程序检测不到，看到的会是实色底（开始菜单也不透明就是这种情况）。";
                }

                var reasons = new System.Collections.Generic.List<string>();
                if (!WindowMaterial.SupportsSystemBackdrop && !WindowMaterial.SupportsAccentAcrylic) reasons.Add("系统版本低于 Win10 1809");
                if (!WindowMaterial.IsTransparencyEffectsEnabled) reasons.Add("Windows 设置里关了透明效果");
                if (WindowMaterial.IsRemoteSession) reasons.Add("远程桌面");
                if (!WindowMaterial.IsHardwareRendering) reasons.Add("软件渲染");
                return os + $"现在不能用半透明（{string.Join("、", reasons)}），开启后会自动用实底。";
            }
        }

        /// <summary>主窗口是否半透明：切换 BackdropType，材质生效时页面底色和顶栏改成透明（侧边菜单保持实底）。</summary>
        public bool MainWindowTranslucent
        {
            get => Application.Current?.MainWindow is PF.UI.Controls.Window w && w.BackdropType != WindowBackdropType.None;
            set
            {
                if (Application.Current?.MainWindow is not PF.UI.Controls.Window main) return;

                main.MaterialOpacity = WindowMaterialOpacity;
                main.BackdropType = value ? WindowBackdropType.Acrylic : WindowBackdropType.None;

                // 材质随时可能被系统收回（关闭透明效果、远程桌面），也可能恢复：
                // 跟着 IsMaterialActive 变，而不是只在点开关时判断一次
                WatchMainWindowMaterial(main);
                ApplyMainWindowLayers(main);

                RaisePropertyChanged();
                LastResult = value
                    ? $"主窗口半透明：{(main.IsMaterialActive ? "材质已生效" : "当前不支持，仍是实底")}  ({DateTime.Now:HH:mm:ss})"
                    : $"主窗口已改回实底  ({DateTime.Now:HH:mm:ss})";
            }
        }

        // 主窗口整个程序期间都在，订阅一次即可；本页的 ViewModel 离开页面会销毁，所以订阅和处理都放在静态方法里
        private static bool _watchingMainWindowMaterial;

        private static void WatchMainWindowMaterial(PF.UI.Controls.Window main)
        {
            if (_watchingMainWindowMaterial) return;
            _watchingMainWindowMaterial = true;

            System.ComponentModel.DependencyPropertyDescriptor
                .FromProperty(PF.UI.Controls.Window.IsMaterialActiveProperty, typeof(PF.UI.Controls.Window))
                .AddValueChanged(main, (_, _) => ApplyMainWindowLayers(main));
        }

        /// <summary>
        ///     材质生效时，画布层让位给材质：主窗口范围内把画布色（Surface0Brush，以及页面里用的 BackgroundBrush）换成透明，
        ///     页面底色透出材质，顶栏也透明；卡片、输入框等用 Surface1Brush / RegionBrush 的控件保持实底，文字看得清。
        ///     侧边菜单是盖在页面上面的抽屉（Cover），必须保持实底，否则下面的页面会透出来和菜单项叠在一起。
        ///     材质没有生效（或被系统收回）时全部恢复实底：窗口底层是透明的，留着透明背景会显示成黑色。
        /// </summary>
        private static void ApplyMainWindowLayers(PF.UI.Controls.Window main)
        {
            if (main.IsMaterialActive)
            {
                main.Resources["BackgroundBrush"] = Brushes.Transparent;
                main.Resources["Surface0Brush"] = Brushes.Transparent;
            }
            else
            {
                main.Resources.Remove("BackgroundBrush");
                main.Resources.Remove("Surface0Brush");
            }

            if (main.FindName("TopBar") is Border topBar)
            {
                if (main.IsMaterialActive)
                {
                    topBar.Background = Brushes.Transparent;
                }
                else
                {
                    topBar.SetResourceReference(Border.BackgroundProperty, "Surface1Brush");
                }
            }
        }

        public DelegateCommand<string> OpenWin11WindowCommand => new(mode =>
        {
            var win = new PF.UI.Controls.Window
            {
                Width = 520, Height = 320,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };

            switch (mode)
            {
                case "Square":
                    win.Title = "CornerPreference = DoNotRound";
                    win.CornerPreference = WindowCornerPreference.DoNotRound;
                    win.Content = BuildContent("直角窗口", "· Win11 默认系统圆角；CornerPreference=DoNotRound 改回直角\n· Win10 上没有圆角，这个属性不起作用");
                    break;
                case "Mica":
                case "Acrylic":
                    win.BackdropType = mode == "Mica" ? WindowBackdropType.Mica : WindowBackdropType.Acrylic;
                    win.MaterialOpacity = WindowMaterialOpacity;
                    win.Title = $"BackdropType = {mode}，MaterialOpacity = {WindowMaterialOpacity:0.00}";
                    win.Content = BuildContent(mode == "Mica" ? "半透明 Mica" : "半透明 Acrylic",
                        "· Win11 22H2 起用系统材质（系统圆角和阴影）；Win10 1809 起用系统模糊（方角），Mica 在 Win10 上也换成模糊\n" +
                        "· 远程桌面、关闭透明效果、软件渲染时自动回到实底\n" +
                        "· MaterialOpacity 是叠在材质上的主题背景色浓度，越大文字越清楚\n" +
                        "· 页面里的实底控件会挡住材质，外层容器要用透明或半透明背景");
                    win.Loaded += (_, _) => LastResult = $"{win.Title}：{(win.IsMaterialActive ? "材质已生效" : "当前不支持，已用实底")}  ({DateTime.Now:HH:mm:ss})";
                    break;
                case "FakeMica":
                {
                    // 仿 Mica（WallpaperBackdrop）：读壁纸自己画，不用系统模糊。浓度按 0.6 + 0.4 × 滑块：
                    // 壁纸本身没有底色，要比系统材质叠得更浓，文字才看得清（滑块 0.3 时约 0.72）
                    var tint = 0.6 + 0.4 * WindowMaterialOpacity;
                    var backdrop = WallpaperBackdrop.Attach(win, tint);
                    win.Title = $"仿 Mica（读壁纸），主题色浓度 {tint:0.00}";
                    var panel = (StackPanel) BuildContent("仿 Mica：读桌面壁纸自己画",
                        "· 不用系统模糊：打开时把壁纸缩小、模糊一次，按窗口位置取对应的一块做背景，再叠一层主题色\n" +
                        "· Win10 / Win11 都一样，不会因为系统模糊失效而发黑；拖动窗口时背景跟着位置变\n" +
                        "· 和系统 Mica 的区别：失去焦点后不变实色；不随系统动态取色\n" +
                        "· 壁纸是纯色或没有壁纸时就是一层主题色，和实底差不多\n" +
                        $"· {backdrop.Description}");
                    var card = new Border
                    {
                        Margin = new Thickness(0, 16, 0, 0), Padding = new Thickness(14, 10, 14, 10),
                        CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1),
                        Child = new TextBlock { Text = "实底卡片（RegionBrush）放在仿 Mica 上的样子", FontSize = 12 }
                    };
                    card.SetResourceReference(Border.BackgroundProperty, "RegionBrush");
                    card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                    ((TextBlock) card.Child).SetResourceReference(TextBlock.ForegroundProperty, "PrimaryTextBrush");
                    panel.Children.Add(card);
                    win.Content = panel;
                    win.Loaded += (_, _) => LastResult = $"{win.Title}：{backdrop.Description}  ({DateTime.Now:HH:mm:ss})";
                    break;
                }
                default:
                    win.Title = "IsSnapLayoutEnabled = True";
                    win.IsSnapLayoutEnabled = true;
                    win.Content = BuildContent("Snap Layout", "· 鼠标停在最大化按钮上会弹出 Win11 的贴靠布局\n· 开启后最大化按钮的点击和悬停改由窗口消息处理，默认关闭\n· 请在 Win11 上确认点击、悬停色、最大化/还原都正常");
                    break;
            }

            win.Show();
            LastResult = $"{win.Title} 已打开  ({DateTime.Now:HH:mm:ss})";
        });

        public DelegateCommand FollowSystemThemeCommand => new(() =>
        {
            ThemeManager.ApplyTheme(PF.UI.Shared.Data.ThemeMode.System);
            LastResult = $"主题已改为跟随 Windows 设置（当前{(ThemeManager.IsDark ? "深色" : "浅色")}）；右上角按钮可切回手动  ({DateTime.Now:HH:mm:ss})";
        });

        // ─── Sprite ───────────────────────────────────────────────────────

        private PF.UI.Controls.Sprite _sprite;

        /// <summary>Sprite.Show(content) 在屏幕工作区右上角弹出无边框浮窗，返回窗口实例，自己负责 Close。</summary>
        public DelegateCommand ShowSpriteCommand => new(() =>
        {
            _sprite?.Close();
            _sprite = PF.UI.Controls.Sprite.Show(new System.Windows.Controls.Border
            {
                Padding = new System.Windows.Thickness(16, 10, 16, 10),
                CornerRadius = new System.Windows.CornerRadius(6),
                Background = (System.Windows.Media.Brush)System.Windows.Application.Current.FindResource("RegionBrush"),
                BorderBrush = (System.Windows.Media.Brush)System.Windows.Application.Current.FindResource("BorderBrush"),
                BorderThickness = new System.Windows.Thickness(1),
                Child = new System.Windows.Controls.TextBlock
                {
                    Text = $"Sprite 浮窗  {DateTime.Now:HH:mm:ss}",
                    Foreground = (System.Windows.Media.Brush)System.Windows.Application.Current.FindResource("PrimaryTextBrush")
                }
            });
            LastResult = $"Sprite 已显示在屏幕右上角  ({DateTime.Now:HH:mm:ss})";
        });

        public DelegateCommand CloseSpriteCommand => new(() =>
        {
            _sprite?.Close();
            _sprite = null;
            LastResult = $"Sprite 已关闭  ({DateTime.Now:HH:mm:ss})";
        });

        // ─── BlurWindow ───────────────────────────────────────────────────

        public DelegateCommand OpenBlurWindowCommand => new(() =>
        {
            var content = BuildContent(
                "BlurWindow — 亚克力磨玻璃",
                "· Win10 1809+ → ACCENT_ENABLE_ACRYLICBLURBEHIND（亚克力）\n" +
                "· Win10 1903+ → 同上但加了 HwndSourceHook 优化\n" +
                "· 移动/缩放窗口时（WM_ENTERSIZEMOVE）自动切为普通模糊\n" +
                "· 需将 Background 设置为半透明才能透出磨玻璃效果\n" +
                "· 继承 pf:Window 所有特性（标题栏、动画等）");
            var win = new BlurWindow
            {
                Title = "BlurWindow — 亚克力磨玻璃",
                Background = new SolidColorBrush(Color.FromArgb(0x28, 0x10, 0x10, 0x10)),
                Width = 520, Height = 320,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = content
            };
            win.Show();
            LastResult = $"BlurWindow 已打开  ({DateTime.Now:HH:mm:ss})";
        });

        // ─── GlowWindow ───────────────────────────────────────────────────

        public DelegateCommand OpenGlowWindowCommand => new(() =>
        {
            var content = BuildContent(
                "GlowWindow — 彩色外发光边框",
                "· ActiveGlowColor：窗口聚焦时四边发光颜色\n" +
                "· InactiveGlowColor：失焦时的发光颜色（通常为灰色）\n" +
                "· 发光通过 4 个独立的 GlowEdge 辅助窗口实现，不影响主窗口渲染\n" +
                "· 继承 pf:Window 所有特性");
            var win = new GlowWindow
            {
                Title = "GlowWindow — 外发光边框",
                ActiveGlowColor   = Color.FromRgb(33, 150, 243),
                InactiveGlowColor = Color.FromRgb(90, 90, 90),
                Width = 520, Height = 320,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = content
            };
            win.Show();
            LastResult = $"GlowWindow 已打开（蓝色激活发光）  ({DateTime.Now:HH:mm:ss})";
        });

        // ─── Screenshot ───────────────────────────────────────────────────

        public DelegateCommand StartScreenshotCommand => new(() =>
        {
            _screenshot.Start();
            LastResult = $"ScreenshotWindow 已打开，框选区域后释放鼠标...";
        });

        private void OnSnapped(object sender, FunctionEventArgs<ImageSource> e)
        {
            Application.Current.Dispatcher.Invoke(() =>
                LastResult = $"截图完成：{(e.Info as BitmapSource)?.PixelWidth ?? 0} × {(e.Info as BitmapSource)?.PixelHeight ?? 0} px  ({DateTime.Now:HH:mm:ss})");
        }

        // ─── 工具方法 ──────────────────────────────────────────────────────

        private static UIElement BuildContent(string title, string desc)
        {
            var panel = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };

            var titleBlock = new TextBlock
            {
                Text = title, FontSize = 15, FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 12)
            };
            titleBlock.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryTextBrush");

            var descBlock = new TextBlock
            {
                Text = desc, FontSize = 12, TextWrapping = TextWrapping.Wrap, LineHeight = 22
            };
            descBlock.SetResourceReference(TextBlock.ForegroundProperty, "SecondaryTextBrush");

            panel.Children.Add(titleBlock);
            panel.Children.Add(descBlock);
            return panel;
        }

        // ─── 代码示例 ──────────────────────────────────────────────────────

        public const string XamlPfWindow = @"<!-- XAML：继承 pf:Window，获得自定义标题栏 + 动画 -->
<pf:Window x:Class=""MyApp.Views.MainWindow""
           xmlns:pf=""clr-namespace:PF.UI.Controls;assembly=PF.UI.Controls""
           Title=""我的窗口"" Width=""800"" Height=""600"">

    <!-- 向标题栏右侧注入自定义内容（如时钟、用户头像） -->
    <pf:Window.NonClientAreaContent>
        <StackPanel Orientation=""Horizontal"">
            <TextBlock Text=""v1.0.0"" FontSize=""11"" VerticalAlignment=""Center"" />
        </StackPanel>
    </pf:Window.NonClientAreaContent>

    <!-- 页面内容 -->
    <Grid />
</pf:Window>

<!-- 关键属性
     NonClientAreaHeight  — 标题栏高度（默认 32）
     ShowNonClientArea    — 是否显示标题栏（False = 纯内容窗口）
     ShowTitle / ShowIcon — 标题文字 / 图标是否显示
     IsFullScreen         — 切换全屏（保存/还原 WindowState）
     UIIcon               — 独立 UI 图标（与 Icon 属性区分）-->";

        public const string XamlBlurGlow = @"<!-- BlurWindow：亚克力磨玻璃效果窗口 -->
<pf:BlurWindow x:Class=""MyApp.Views.BlurDemoWindow""
               xmlns:pf=""clr-namespace:PF.UI.Controls;assembly=PF.UI.Controls""
               Title=""磨玻璃窗口""
               Background=""#28101010"">  <!-- 半透明背景才能透出效果 -->
</pf:BlurWindow>

<!-- 版本适配（自动检测，无需手动处理）
     Win10 1809+ → ACCENT_ENABLE_ACRYLICBLURBEHIND（亚克力）
     Win10 1903+ → 同上 + WM_ENTERSIZEMOVE 拖动时降级优化
     Win7/8      → ACCENT_ENABLE_TRANSPARENTGRADIENT（半透明渐变）-->

<!-- GlowWindow：彩色外发光边框 -->
<pf:GlowWindow x:Class=""MyApp.Views.GlowDemoWindow""
               xmlns:pf=""clr-namespace:PF.UI.Controls;assembly=PF.UI.Controls""
               Title=""发光窗口""
               ActiveGlowColor=""#2196F3""
               InactiveGlowColor=""#505050"">
</pf:GlowWindow>

<!-- C# 代码打开 -->
var win = new GlowWindow
{
    ActiveGlowColor   = Color.FromRgb(33, 150, 243),  // 聚焦时蓝色发光
    InactiveGlowColor = Color.FromRgb(90, 90, 90),    // 失焦时灰色
};
win.Show();";

        public const string XamlTray = @"<!-- Screenshot：框选截图 -->
// 启动截图（打开全屏透明 ScreenshotWindow，框选后触发 Snapped 事件）
// 推荐用实例事件 Captured；静态事件 Screenshot.Snapped 仍可用，但页面级订阅必须在销毁时退订
var ss = new Screenshot();
ss.Captured += (s, e) =>
{
    // e.Info 是 ImageSource（BitmapSource），可保存或展示
    var bmp = e.Info as BitmapSource;
};
ss.Start();

// 或通过内置命令触发（需在 CommandBindings 中注册）
Command=""{x:Static pf:ControlCommands.StartScreenshot}""";

        // ─── 窗口材质页：弹出层材质新旧对比（原样式变体页第 8 节） ───────────
        public ObservableCollection<string> Cities { get; } = new() { "上海", "苏州", "无锡", "常州", "南京", "杭州" };

        public bool PopupMaterialEnabled
        {
            get => PopupMaterial.IsEnabled;
            set
            {
                if (PopupMaterial.IsEnabled == value) return;
                PopupMaterial.IsEnabled = value;
                RaisePropertyChanged();
                LastResult = value ? "已全局开启弹出层材质，打开任意下拉框、右键菜单看效果" : "已关闭弹出层材质";
            }
        }

        public string PopupMaterialStatus
        {
            get
            {
                if (PopupMaterial.IsAvailable) return "这台电脑可以用弹出层模糊。";
                if (WindowMaterial.IsRemoteSession) return "当前是远程桌面，系统不做模糊，开启后弹出层仍是实底。";
                if (!WindowMaterial.IsTransparencyEffectsEnabled) return "Windows 设置里关了“透明效果”，开启后弹出层仍是实底。";
                if (!WindowMaterial.IsHardwareRendering) return "WPF 在用软件渲染，开启后弹出层仍是实底。";
                return "系统版本不支持（需要 Win10 1809 起），开启后弹出层仍是实底。";
            }
        }

        public DelegateCommand ShowGalleryGrowlCommand => new(() =>
        {
            Growl.Success("配方已保存（旧样式）", "gallery-growl-old");
            Growl.Success("配方已保存（新样式）", "gallery-growl-new");
        });
    }
}
