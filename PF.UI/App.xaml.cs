using System;
using System.Threading.Tasks;
using System.Windows;
using PF.UI.Views;
using PF.UI.Views.Demos;
using PF.UI.Views.Dialogs;
using PF.UI.ViewModels.Dialogs;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;
using System.Windows.Controls;
using PF.UI.ViewModels.Demos;
using Prism.Ioc;
using Prism.Mvvm;

namespace PF.UI
{
    public partial class App
    {
        /// <summary>
        ///     注册本应用自己的语言包。
        /// </summary>
        /// <remarks>
        ///     放在 base.OnStartup 之前：Prism 在那之后才开始建主窗体，而 syncCulture 影响的
        ///     日期控件只在创建时读一次 CurrentCulture，注册晚了首屏就赶不上。
        ///     <para>
        ///     控件库自带的 en-US 由 LanguageManager 自己注册；这里注册的是 App.* 那批键。
        ///     同一语言允许注册多份字典，切换时按注册顺序合并，所以两者会一起生效。
        ///     </para>
        /// </remarks>
        protected override void OnStartup(StartupEventArgs e)
        {
            LanguageManager.Register("en-US",
                new Uri("pack://application:,,,/PF.UI;component/Languages/en-US.xaml"));

            // 刻意只翻译了一部分，用于演示「缺键回落到地板」而不是显示空白
            LanguageManager.Register("ja-JP",
                new Uri("pack://application:,,,/PF.UI;component/Languages/ja-JP.xaml"));

            // 卡顿诊断：只在环境变量 PFUI_PERF=1 时开启（日志 %TEMP%\PF.UI-perf.log）
            PF.UI.Diagnostics.PerfLog.Start();

            base.OnStartup(e);
        }

        /// <summary>
        /// 切换深浅主题：只替换色板字典（ThemeManager），不再重载整个 Themes/Default.xaml。
        /// </summary>
        internal void UpdateSkin(string str = "Default")
        {
            // theme.txt 是外部文件，内容可能被改坏：无法识别时退回浅色主题，而不是什么都不做
            var mode = str switch
            {
                // .NET 9 起 Application 自带 ThemeMode 属性，类内必须写全名
                "Dark" => PF.UI.Shared.Data.ThemeMode.Dark,
                "System" => PF.UI.Shared.Data.ThemeMode.System,
                _ => PF.UI.Shared.Data.ThemeMode.Light
            };

            ThemeManager.ApplyTheme(mode);
        }

        protected override Window CreateShell()
        {
            var window = Container.Resolve<MainWindow>();
            if (PF.UI.Diagnostics.PerfLog.IsEnabled)
            {
                window.ContentRendered += (_, _) => PF.UI.Diagnostics.PerfLog.OnWindowShown(window);
                window.LocationChanged += (_, _) => PF.UI.Diagnostics.PerfLog.SetPhase("拖动 / 移动窗口");
            }

            return window;
        }

        /// <summary>
        ///     3.0 起演示程序按“每个控件一页”拆分，同一组的几个页面共用原来那一页的 ViewModel
        ///     （交互日志、示例数据、命令都在里面），不按命名约定去找各自的 ViewModel。
        ///     有自己 ViewModel 的页面（例如 ValidationDemoView）仍按约定自动匹配。
        /// </summary>
        protected override void ConfigureViewModelLocator()
        {
            base.ConfigureViewModelLocator();

            var shared = new (Type ViewModel, Type[] Views)[]
            {
                (typeof(ButtonsDemoViewModel), new[]
                {
                    typeof(ButtonDemoView), typeof(ToggleButtonDemoView), typeof(RadioButtonDemoView),
                    typeof(RepeatButtonDemoView), typeof(ProgressButtonDemoView), typeof(SplitButtonDemoView)
                }),
                (typeof(TextInputDemoViewModel), new[]
                {
                    typeof(TextBoxDemoView), typeof(PasswordBoxDemoView), typeof(SearchBarDemoView)
                }),
                (typeof(SelectorsDemoViewModel), new[]
                {
                    typeof(ComboBoxDemoView), typeof(CheckComboBoxDemoView), typeof(SearchComboBoxDemoView),
                    typeof(NumericUpDownDemoView), typeof(ImageSelectorDemoView)
                }),
                (typeof(TimeDemoViewModel), new[]
                {
                    typeof(DateTimeSelectorDemoView), typeof(DateTimePickerDemoView), typeof(ClockDemoView)
                }),
                (typeof(DataDemoViewModel), new[]
                {
                    typeof(DataGridDemoView), typeof(ListDemoView), typeof(TreeViewDemoView),
                    typeof(PropertyGridDemoView), typeof(PaginationDemoView)
                }),
                (typeof(PanelsDemoViewModel), new[]
                {
                    typeof(FlexPanelDemoView), typeof(SpacingPanelDemoView), typeof(WaterfallPanelDemoView),
                    typeof(ShapePanelDemoView), typeof(ContainerDemoView)
                }),
                (typeof(NavigationDemoViewModel), new[]
                {
                    typeof(SideMenuDemoView), typeof(TabControlDemoView), typeof(RibbonDemoView),
                    typeof(StepBarDemoView), typeof(DrawerDemoView)
                }),
                (typeof(GrowlNotificationViewModel), new[] { typeof(GrowlDemoView), typeof(NotificationDemoView) }),
                (typeof(StatusIndicatorViewModel), new[] { typeof(StatusMarkDemoView), typeof(CardDividerDemoView) }),
                (typeof(ProgressLoadingViewModel), new[] { typeof(LoadingDemoView), typeof(ProgressBarDemoView) }),
                (typeof(TagsRateDemoViewModel), new[] { typeof(TagDemoView), typeof(RateDemoView) }),
                (typeof(SlidersDemoViewModel), new[] { typeof(SliderDemoView), typeof(RangeSliderDemoView) }),
                (typeof(WindowsDemoViewModel), new[] { typeof(WindowDemoView), typeof(WindowMaterialDemoView) }),
                (typeof(MiscDemoViewModel), new[] { typeof(WatermarkDemoView), typeof(BlendEffectDemoView), typeof(GotoTopDemoView) }),
            };

            foreach (var (viewModel, views) in shared)
                foreach (var view in views)
                    ViewModelLocationProvider.Register(view.ToString(), viewModel);
        }

        protected override void RegisterTypes(IContainerRegistry containerRegistry)
        {
            // 不再在启动时预热全部图标数据：图标在第一次使用时载入（PackIcon.Prewarm 仍保留给确有需要的程序）
            // Prism 对话框：IDialogWindow 实现 + 具体对话框
            containerRegistry.RegisterDialogWindow<PFDialogWindow>();
            containerRegistry.RegisterDialog<ConfirmDialogView, ConfirmDialogViewModel>("ConfirmDialog");

            // 演示页：PF.UI.Views.Demos 命名空间下以 View 结尾的 UserControl 全部注册，名字就是类名。
            // 3.0 起演示程序按“每个控件一页”组织，页数变多，加页时不必再回来这里加一行。
            foreach (var type in typeof(App).Assembly.GetTypes())
            {
                if (type.Namespace == "PF.UI.Views.Demos"
                    && type.Name.EndsWith("View", StringComparison.Ordinal)
                    && typeof(UserControl).IsAssignableFrom(type)
                    && !type.IsAbstract)
                {
                    containerRegistry.RegisterForNavigation(type, type.Name);
                }
            }
        }
    }
}
