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
            new DemoTocItem { Anchor = "Chrome",    Title = "窗口模式",    Sub = "系统窗口 / 透明卡片对比（3.0）" },
        };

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
            splash.ShowDialog();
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

        /// <summary>强制以某种窗口模式打开启动屏，用于对比（参数 Native / Card）。</summary>
        public DelegateCommand<string> OpenChromeSplashCommand => new(mode =>
        {
            var native = mode == "Native";
            var splash = new PF.UI.Resources.Splash
            {
                UseNativeChrome   = native,
                WelcomeText       = "PF.UI 工业自动化平台",
                VersionNumber     = "v3.0.0",
                WelcomeText_small = native ? "系统窗口：系统圆角、阴影和边框" : "透明卡片：自绘圆角卡片和投影",
                LoadingAction     = async () =>
                {
                    await Task.Delay(3000);
                    return true;
                }
            };
            splash.ShowDialog();
            LastResult = $"{(native ? "系统窗口" : "透明卡片")}模式启动屏已关闭  ({DateTime.Now:HH:mm:ss})";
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
            splash.ShowDialog();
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
            splash.ShowDialog();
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
            var ok = splash.ShowDialog();
            LastResult = ok == true
                ? $"启动成功  ({DateTime.Now:HH:mm:ss})"
                : $"启动失败（DialogResult=false），可在此处中止启动  ({DateTime.Now:HH:mm:ss})";
        });

        public const string CsChrome = @"// 3.0：窗口模式，必须在 ShowDialog 之前设置
var splash = new Splash
{
    // null（默认）= 自动：Win11 用系统窗口，Win10 用透明卡片
    // true  = 系统窗口：系统圆角 / 阴影 / 边框，和 pf:Window 一致，启动更省资源
    // false = 透明卡片：旧版自绘圆角卡片和投影
    UseNativeChrome = true,
    WelcomeText     = ""PF.UI 工业自动化平台"",
};
splash.ShowDialog();
// splash.IsNativeChrome 只读，告诉你最终用的是哪种模式";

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
