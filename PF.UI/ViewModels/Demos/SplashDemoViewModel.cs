using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using Prism.Commands;
using Prism.Mvvm;
using PF.UI.Shared.Data;

namespace PF.UI.ViewModels.Demos
{
    /// <summary>图标的一个尺寸帧（演示页陈列用）。</summary>
    public sealed record IconFrameItem(string Label, BitmapSource? Image, int Width, int Height);

    public class SplashDemoViewModel : DemoViewModelBase
    {
        public ObservableCollection<DemoTocItem> TocItems { get; } = new()
        {
            new DemoTocItem { Anchor = "Basic",     Title = "基础用法",    Sub = "LoadingAction 回调，2.5 秒后自动关闭" },
            new DemoTocItem { Anchor = "Steps",     Title = "分步初始化",  Sub = "UpdateMessage 逐步更新状态文字与颜色" },
            new DemoTocItem { Anchor = "Integrate", Title = "集成说明",    Sub = "在 App.xaml.cs 中替换启动流程" },
            new DemoTocItem { Anchor = "Icon",      Title = "任务栏图标",  Sub = "图标各尺寸帧 + 启动屏任务栏显示测试" },
            new DemoTocItem { Anchor = "Chrome",    Title = "窗口模式",    Sub = "半透明材质 / 系统实底 / 自绘卡片对比" },
            new DemoTocItem { Anchor = "Effects",   Title = "动效",        Sub = "入场 / LOGO 扫光 / 背景流光 / 状态过渡 / 退场" },
        };

        #region 动效开关（对本页所有启动屏生效）

        private bool _effectEntrance = true;
        public bool EffectEntrance { get => _effectEntrance; set => SetProperty(ref _effectEntrance, value); }

        private bool _effectLogoShine = true;
        public bool EffectLogoShine { get => _effectLogoShine; set => SetProperty(ref _effectLogoShine, value); }

        private bool _effectAmbientGlow = true;
        public bool EffectAmbientGlow { get => _effectAmbientGlow; set => SetProperty(ref _effectAmbientGlow, value); }

        private bool _effectStatusTransition = true;
        public bool EffectStatusTransition { get => _effectStatusTransition; set => SetProperty(ref _effectStatusTransition, value); }

        private bool _effectExit = true;
        public bool EffectExit { get => _effectExit; set => SetProperty(ref _effectExit, value); }

        /// <summary>按本页开关设置启动屏动效，各“打开”按钮在 ShowDialog 前调用。</summary>
        private PF.UI.Resources.Splash WithEffects(PF.UI.Resources.Splash splash)
        {
            splash.EnableEntranceAnimation = EffectEntrance;
            splash.EnableLogoShine         = EffectLogoShine;
            splash.EnableAmbientGlow       = EffectAmbientGlow;
            splash.EnableStatusTransition  = EffectStatusTransition;
            splash.EnableExitAnimation     = EffectExit;
            return splash;
        }

        /// <summary>分步加载 + 进度，看入场、扫光、流光、状态过渡和退场。参数为窗口模式名称，留空为 Auto。</summary>
        public DelegateCommand<string> OpenEffectsSplashCommand => new(mode =>
        {
            var windowMode = Enum.TryParse<PF.UI.Resources.SplashWindowMode>(mode, out var m) ? m : PF.UI.Resources.SplashWindowMode.Auto;
            PF.UI.Resources.Splash? splash = null;
            splash = new PF.UI.Resources.Splash
            {
                WindowMode        = windowMode,
                WelcomeText       = "PF.UI 工业自动化平台",
                VersionNumber     = "v3.0.0",
                WelcomeText_small = "PF AutoFramework — Industrial Control System",
                Progress          = 0,
                LoadingAction     = async () =>
                {
                    var steps = new (string Msg, MsgType Type, double Progress)[]
                    {
                        ("正在连接数据库...",           MsgType.Info,    15),
                        ("正在加载系统参数...",         MsgType.Info,    32),
                        ("正在初始化运动控制卡...",     MsgType.Info,    50),
                        ("正在连接 IO 设备...",         MsgType.Info,    66),
                        ("IO 模块响应较慢，正在重试...", MsgType.Warning, 74),
                        ("正在启动 SECS/GEM 服务...",   MsgType.Info,    88),
                        ("初始化完成",                  MsgType.Success, 100),
                    };
                    await Task.Delay(1200);
                    foreach (var (msg, type, progress) in steps)
                    {
                        splash!.UpdateMessage(msg, type);
                        splash.Progress = progress;
                        await Task.Delay(1100);
                    }
                    return true;
                }
            };
            WithEffects(splash).ShowDialog();
            LastResult = $"动效启动屏（{splash.ActualWindowMode}）已关闭  ({DateTime.Now:HH:mm:ss})";
        });

        public const string CsEffects = @"// 3.0：启动屏动效，五项各有开关，默认全开（Windows 关闭“动画效果”时全部不播放）
var splash = new Splash
{
    EnableEntranceAnimation = true,   // 入场：窗口画出后卡片放大淡入，LOGO / 标题 / 副标题 / 版本号依次上浮
    EnableLogoShine         = true,   // LOGO 扫光：每 3.5 秒一道高光扫过 LOGO（只落在 LOGO 形状上）
    EnableAmbientGlow       = true,   // 背景流光：两团很淡的主色光斑缓慢漂移，软件渲染时不显示
    EnableStatusTransition  = true,   // 状态过渡：状态文字交叉淡入淡出，Progress 变化时波浪进度平滑过渡
    EnableExitAnimation     = true,   // 退场：加载完成后淡出并略微缩小再关闭（约 0.3 秒）
    LoadingAction = async () =>
    {
        splash!.UpdateMessage(""正在初始化运动控制卡..."");
        splash.Progress = 50;
        // ...
        return true;
    }
};
splash.ShowDialog();
// 入场只在显示时读取；扫光和流光显示后也可以切换";

        #endregion

        /// <summary>启动屏/主窗口图标（-pfico.ico）里的各尺寸帧，按实际像素大小陈列，供目视检查。</summary>
        public ObservableCollection<IconFrameItem> IconFrames { get; } = LoadIconFrames();

        private static ObservableCollection<IconFrameItem> LoadIconFrames()
        {
            var list = new ObservableCollection<IconFrameItem>();
            try
            {
                var uri = new Uri("pack://application:,,,/PF.UI.Resources;component/Images/ICO/-pfico.ico");
                var info = Application.GetResourceStream(uri);
                if (info == null) return list;
                using var stream = info.Stream;
                var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                foreach (var frame in decoder.Frames)
                    list.Add(new IconFrameItem($"{frame.PixelWidth}×{frame.PixelHeight}", frame, frame.PixelWidth, frame.PixelHeight));
            }
            catch (Exception ex)
            {
                list.Add(new IconFrameItem($"读取失败：{ex.Message}", null, 0, 0));
            }
            return list;
        }

        /// <summary>
        /// 启动屏停留 10 秒，期间观察任务栏按钮图标（不同 DPI/任务栏大小取不同尺寸帧）。
        /// <paramref name="busyUiThread"/> 为 true 时模拟真实启动：UI 线程被同步初始化反复占住，验证图标与界面在这种情况下的表现。
        /// </summary>
        private void OpenIconSplash(bool busyUiThread)
        {
            PF.UI.Resources.Splash? splash = null;
            splash = new PF.UI.Resources.Splash
            {
                WelcomeText       = "任务栏图标测试",
                VersionNumber     = "v3.0.0",
                WelcomeText_small = busyUiThread ? "模拟启动时 UI 线程被同步初始化占用" : "请观察任务栏上的程序图标",
                LoadingAction     = async () =>
                {
                    for (int i = 10; i > 0; i--)
                    {
                        splash!.UpdateMessage($"请观察任务栏图标是否清晰、是否为本程序图标……{i}s", MsgType.Info);
                        if (busyUiThread)
                        {
                            System.Threading.Thread.Sleep(700);   // 故意在 UI 线程上阻塞
                            await Task.Delay(300);
                        }
                        else
                        {
                            await Task.Delay(1000);
                        }
                    }
                    return true;
                }
            };
            WithEffects(splash).ShowDialog();
            LastResult = $"任务栏图标测试结束  ({DateTime.Now:HH:mm:ss})";
        }

        public DelegateCommand OpenIconSplashCommand => new(() => OpenIconSplash(false));
        public DelegateCommand OpenIconSplashBusyCommand => new(() => OpenIconSplash(true));

        private string _lastResult = "点击按钮打开启动屏...";
        public string LastResult
        {
            get => _lastResult;
            set => SetProperty(ref _lastResult, value);
        }

        private double _splashMaterialOpacity = 0.1;

        /// <summary>半透明模式下材质上叠的主题背景色浓度，演示用。</summary>
        public double SplashMaterialOpacity
        {
            get => _splashMaterialOpacity;
            set => SetProperty(ref _splashMaterialOpacity, value);
        }

        /// <summary>当前电脑能否用半透明材质，以及原因。</summary>
        public string MaterialStatus
        {
            get
            {
                if (PF.UI.Controls.WindowMaterial.IsTranslucencyAvailable)
                {
                    return PF.UI.Controls.WindowMaterial.SupportsSystemBackdrop
                        ? "这台电脑支持半透明：系统亚克力（Win11 22H2 起）。"
                        : "这台电脑支持半透明：系统模糊（Win10，方角）。";
                }

                var reasons = new System.Collections.Generic.List<string>();
                if (!PF.UI.Controls.WindowMaterial.SupportsSystemBackdrop && !PF.UI.Controls.WindowMaterial.SupportsAccentAcrylic) reasons.Add("系统版本低于 Win10 1809");
                if (!PF.UI.Controls.WindowMaterial.IsTransparencyEffectsEnabled) reasons.Add("Windows 设置里关了透明效果");
                if (PF.UI.Controls.WindowMaterial.IsRemoteSession) reasons.Add("远程桌面");
                if (!PF.UI.Controls.WindowMaterial.IsHardwareRendering) reasons.Add("软件渲染");
                return $"这台电脑现在不能用半透明（{string.Join("、", reasons)}），半透明模式会自动回到系统实底。";
            }
        }

        /// <summary>强制以某种窗口模式打开启动屏，用于对比（参数为 SplashWindowMode 名称）。</summary>
        public DelegateCommand<string> OpenChromeSplashCommand => new(mode =>
        {
            var windowMode = Enum.TryParse<PF.UI.Resources.SplashWindowMode>(mode, out var m) ? m : PF.UI.Resources.SplashWindowMode.Auto;
            PF.UI.Resources.Splash? splash = null;
            splash = new PF.UI.Resources.Splash
            {
                WindowMode        = windowMode,
                WelcomeText       = "PF.UI 工业自动化平台",
                VersionNumber     = "v3.0.0",
                LoadingAction     = async () =>
                {
                    splash!.UpdateMessage($"实际模式：{splash.ActualWindowMode}", MsgType.Info);
                    await Task.Delay(3500);
                    return true;
                }
            };
            splash.MaterialOpacity = SplashMaterialOpacity;
            splash.WelcomeText_small = windowMode switch
            {
                PF.UI.Resources.SplashWindowMode.Translucent  => "半透明：系统材质或系统模糊",
                PF.UI.Resources.SplashWindowMode.SystemSolid  => "系统窗口 + 实底",
                PF.UI.Resources.SplashWindowMode.MaterialCard => "自绘圆角卡片",
                PF.UI.Resources.SplashWindowMode.Wallpaper    => "仿 Mica：读桌面壁纸自己画",
                _                                             => "自动选择"
            };
            WithEffects(splash).ShowDialog();
            LastResult = $"启动屏（{windowMode} → {splash.ActualWindowMode}）已关闭  ({DateTime.Now:HH:mm:ss})";
        });

        public DelegateCommand OpenBasicSplashCommand => new(() =>
        {
            var splash = new PF.UI.Resources.Splash
            {
                WelcomeText       = "PF.UI 工业自动化平台",
                VersionNumber     = "v3.0.0",
                WelcomeText_small = "PF AutoFramework — Industrial Control System",
                LoadingAction     = async () =>
                {
                    await Task.Delay(2500);
                    return true;
                }
            };
            WithEffects(splash).ShowDialog();
            LastResult = $"基础启动屏已关闭  ({DateTime.Now:HH:mm:ss})";
        });

        public DelegateCommand OpenStepsSplashCommand => new(() =>
        {
            PF.UI.Resources.Splash? splash = null;
            splash = new PF.UI.Resources.Splash
            {
                WelcomeText       = "PF.UI 工业自动化平台",
                VersionNumber     = "v3.0.0",
                WelcomeText_small = "正在初始化系统，请稍候...",
                LoadingAction     = async () =>
                {
                    var steps = new (string Msg, MsgType Type, int DelayMs)[]
                    {
                        ("正在连接数据库...",           MsgType.Info,    600),
                        ("正在加载系统参数...",         MsgType.Info,    700),
                        ("正在初始化运动控制卡...",     MsgType.Info,    800),
                        ("正在连接 IO 设备...",         MsgType.Info,    600),
                        ("正在启动 SECS/GEM 服务...",   MsgType.Info,    700),
                        ("初始化完成",                  MsgType.Success, 600),
                    };
                    foreach (var (msg, type, delay) in steps)
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                            splash!.UpdateMessage(msg, type));
                        await Task.Delay(delay);
                    }
                    return true;
                }
            };
            WithEffects(splash).ShowDialog();
            LastResult = $"分步启动屏已关闭  ({DateTime.Now:HH:mm:ss})";
        });

        public DelegateCommand OpenFailSplashCommand => new(() =>
        {
            PF.UI.Resources.Splash? splash = null;
            splash = new PF.UI.Resources.Splash
            {
                WelcomeText       = "PF.UI 工业自动化平台",
                VersionNumber     = "v3.0.0",
                WelcomeText_small = "正在初始化系统，请稍候...",
                LoadingAction     = async () =>
                {
                    Application.Current.Dispatcher.Invoke(() =>
                        splash!.UpdateMessage("正在连接数据库...", MsgType.Info));
                    await Task.Delay(700);
                    Application.Current.Dispatcher.Invoke(() =>
                        splash!.UpdateMessage("连接运动控制卡失败！", MsgType.Error));
                    await Task.Delay(1200);
                    return false;
                }
            };
            var ok = WithEffects(splash).ShowDialog();
            LastResult = ok == true
                ? $"启动成功  ({DateTime.Now:HH:mm:ss})"
                : $"启动失败（DialogResult=false），可在此处中止启动  ({DateTime.Now:HH:mm:ss})";
        });

        public const string CsChrome = @"// 3.0：窗口模式与半透明材质，必须在 ShowDialog 之前设置
var splash = new Splash
{
    // Auto（默认）    能用半透明就用 Translucent；否则 Win11 用 SystemSolid，Win10 用 MaterialCard
    // Translucent    半透明：Win11 22H2+ 系统亚克力（系统圆角、阴影），Win10 1809+ 系统模糊（方角）
    //                远程桌面、关闭透明效果、软件渲染时自动退回 SystemSolid
    // SystemSolid    系统窗口 + 实底，最省资源
    // MaterialCard   自绘圆角卡片（柔和投影 + 噪点 + 主色微光 + 内高光）
    WindowMode      = SplashWindowMode.Translucent,
    MaterialOpacity = 0.1,    // 材质上叠的主题背景色浓度 0～1，越大文字越清楚
    WelcomeText     = ""PF.UI 工业自动化平台"",
};
splash.ShowDialog();
// splash.ActualWindowMode：最终用的是哪种模式

// 主窗口同理：pf:Window 的 BackdropType 设为 Acrylic 或 Mica 即为半透明，MaterialOpacity 调浓度
// <pf:Window BackdropType=""Acrylic"" MaterialOpacity=""0.3"" ...>";

        public const string CsBasic = @"// 最简用法：传入 LoadingAction，完成后自动关闭
var splash = new Splash
{
    WelcomeText       = ""PF.UI 工业自动化平台"",
    VersionNumber     = ""v3.0.0"",
    WelcomeText_small = ""PF AutoFramework — Industrial Control System"",
    LoadingAction = async () =>
    {
        // 执行真实初始化（如 DI 容器构建、硬件连接等）
        await Task.Delay(2000);
        return true; // false = 初始化失败，可据此中止主窗口启动
    }
};
bool? ok = splash.ShowDialog();";

        public const string CsSteps = @"// 分步初始化：调用 UpdateMessage 更新状态文字与颜色
Splash? splash = null;
splash = new Splash
{
    WelcomeText   = ""PF.UI 工业自动化平台"",
    VersionNumber = ""v3.0.0"",
    LoadingAction = async () =>
    {
        splash!.UpdateMessage(""正在连接数据库..."",         MsgType.Info);
        await ConnectDatabaseAsync();

        splash!.UpdateMessage(""正在加载系统参数..."",       MsgType.Info);
        await LoadParametersAsync();

        splash!.UpdateMessage(""正在初始化运动控制卡..."",   MsgType.Info);
        bool ok = await InitMotionCardAsync();
        if (!ok)
        {
            splash!.UpdateMessage(""运动控制卡初始化失败！"", MsgType.Error);
            await Task.Delay(1500);
            return false; // 返回 false 令 DialogResult = false
        }

        splash!.UpdateMessage(""初始化完成"", MsgType.Success);
        await Task.Delay(500);
        return true;
    }
};
splash.ShowDialog();";

        public const string CsIntegrate = @"// App.xaml.cs — 在 OnStartup 中接入启动屏，替代默认 StartupUri
protected override async void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);

    Splash? splash = null;
    splash = new Splash
    {
        WelcomeText   = ""我的工业系统"",
        VersionNumber = $""v{Assembly.GetEntryAssembly()!.GetName().Version}"",
        LoadingAction = async () =>
        {
            // 1. 构建 DI 容器 / Prism 模块
            splash!.UpdateMessage(""正在加载模块..."", MsgType.Info);
            await Task.Run(BuildContainer);

            // 2. 初始化硬件
            splash!.UpdateMessage(""正在初始化硬件..."", MsgType.Info);
            bool hw = await _hardwareManager.InitAsync();
            if (!hw)
            {
                splash!.UpdateMessage(""硬件初始化失败"", MsgType.Error);
                await Task.Delay(1500);
                return false;
            }

            splash!.UpdateMessage(""就绪"", MsgType.Success);
            await Task.Delay(400);
            return true;
        }
    };

    bool? ok = splash.ShowDialog();
    if (ok != true)
    {
        // 初始化失败 → 退出程序
        Shutdown(1);
        return;
    }

    // 显示主窗口
    var mainWindow = Container.Resolve<MainWindow>();
    mainWindow.Show();
    MainWindow = mainWindow;
}

// App.xaml 中移除 StartupUri，改为在 App.xaml.cs 手动 Show()
// <Application ... >  <!-- 不设置 StartupUri -->
//     <Application.Resources> ... </Application.Resources>
// </Application>";
    }
}
