using System;
using System.Threading.Tasks;
using System.Windows;
using PF.UI.Views;
using PF.UI.Views.Demos;
using PF.UI.Views.Dialogs;
using PF.UI.ViewModels.Dialogs;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;
using Prism.Ioc;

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

            base.OnStartup(e);
        }

        /// <summary>
        /// 动态切换皮肤资源字典。
        /// </summary>
        internal void UpdateSkin(string str = "Default")
        {
            // theme.txt 是外部文件，内容可能被改坏：Enum.TryParse 对 "Violet"（没有对应配色文件）
            // 和任意数字（如 "5"）都会返回 true，随后加载不存在的 .xaml，在主窗口构造期间抛异常导致启动崩溃。
            // 无法识别时退回浅色主题，而不是什么都不做
            if (!Enum.TryParse<SkinType>(str, out SkinType skin) ||
                (skin != SkinType.Default && skin != SkinType.Dark))
            {
                skin = SkinType.Default;
            }

            {
                var skins0 = Resources.MergedDictionaries[0];
                skins0.MergedDictionaries.Clear();
                skins0.MergedDictionaries.Add(ResourceHelper.GetSkin(skin));

                var skins1 = Resources.MergedDictionaries[1];
                skins1.MergedDictionaries.Clear();
                skins1.MergedDictionaries.Add(new ResourceDictionary
                {
                    Source = new Uri("pack://application:,,,/PF.UI.Resources;component/Themes/Default.xaml")
                });

                Current.MainWindow?.OnApplyTemplate();
            }
        }
        protected override Window CreateShell()
        {
            return Container.Resolve<MainWindow>();
        }

        protected override void RegisterTypes(IContainerRegistry containerRegistry)
        {
            // 不再在启动时预热全部图标数据：图标在第一次使用时载入（PackIcon.Prewarm 仍保留给确有需要的程序）
            // Prism 对话框：IDialogWindow 实现 + 具体对话框
            containerRegistry.RegisterDialogWindow<PFDialogWindow>();
            containerRegistry.RegisterDialog<ConfirmDialogView, ConfirmDialogViewModel>("ConfirmDialog");

            // 已有演示
            containerRegistry.RegisterForNavigation<PackIconDemoView>();
            containerRegistry.RegisterForNavigation<RippleDemoView>();
            containerRegistry.RegisterForNavigation<ChipDemoView>();
            containerRegistry.RegisterForNavigation<DialogDemoView>();

            // 颜色系统（合并页）
            containerRegistry.RegisterForNavigation<ColorDemoView>();

            // 概览
            containerRegistry.RegisterForNavigation<OverviewDemoView>();

            // 回归点检（发版前逐项人工点检，代替单独的测试项目）
            containerRegistry.RegisterForNavigation<RegressionCheckView>();

            // 按钮
            containerRegistry.RegisterForNavigation<ButtonsDemoView>();

            // 输入
            containerRegistry.RegisterForNavigation<TextInputDemoView>();
            containerRegistry.RegisterForNavigation<SelectorsDemoView>();

            // 数据
            containerRegistry.RegisterForNavigation<DataDemoView>();
            containerRegistry.RegisterForNavigation<MediaDemoView>();

            // 布局
            containerRegistry.RegisterForNavigation<PanelsDemoView>();

            // 导航
            containerRegistry.RegisterForNavigation<NavigationDemoView>();

            // 反馈（拆分为3页）
            containerRegistry.RegisterForNavigation<GrowlNotificationView>();
            containerRegistry.RegisterForNavigation<StatusIndicatorView>();
            containerRegistry.RegisterForNavigation<ProgressLoadingView>();

            // 文字效果
            containerRegistry.RegisterForNavigation<TextEffectsDemoView>();

            // 动画
            containerRegistry.RegisterForNavigation<AnimationDemoView>();

            // 标签 & 评分
            containerRegistry.RegisterForNavigation<TagsRateDemoView>();

            // 滑块
            containerRegistry.RegisterForNavigation<SlidersDemoView>();

            // 时间
            containerRegistry.RegisterForNavigation<TimeDemoView>();

            // 附加属性
            containerRegistry.RegisterForNavigation<AttachedDemoView>();

            // 转换器
            containerRegistry.RegisterForNavigation<ConvertersDemoView>();

            // 交互
            containerRegistry.RegisterForNavigation<InteractivityDemoView>();

            // 窗口
            containerRegistry.RegisterForNavigation<WindowsDemoView>();
            containerRegistry.RegisterForNavigation<SplashDemoView>();

            // 图像
            containerRegistry.RegisterForNavigation<ImageViewerDemoView>();

            // 杂项控件
            containerRegistry.RegisterForNavigation<MiscDemoView>();

            // 多语言
            containerRegistry.RegisterForNavigation<I18nDemoView>();
        }
    }
}
