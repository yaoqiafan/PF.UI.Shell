using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using PF.UI.Controls;
using PF.UI.Shared.Tools;
using Prism.Commands;
using Prism.Navigation;

namespace PF.UI.ViewModels.Demos
{
    /// <summary>
    ///     多语言演示页。本类同时是「下游应用如何接入 LanguageManager」的参考实现。
    /// </summary>
    /// <remarks>
    ///     实现 <see cref="IDestructible" /> 是必须的，不是可选优化：
    ///     LanguageChanged 是静态事件，而本类继承的 <see cref="DemoViewModelBase" /> 设了
    ///     KeepAlive = false，每次导航进来都会新建实例、离开即弃用。若订阅后不退订，
    ///     静态事件会一直握着旧实例的引用，每导航一次泄漏一个 ViewModel。
    /// </remarks>
    public class I18nDemoViewModel : DemoViewModelBase, IDestructible
    {
        /// <summary>语言代码 → 界面上显示的名字。未列出的代码直接显示原始代码。</summary>
        private static readonly Dictionary<string, string> DisplayNames = new(StringComparer.OrdinalIgnoreCase)
        {
            ["zh-CN"] = "简体中文",
            ["en-US"] = "English",
            ["ja-JP"] = "日本語（示例：只翻了一部分）"
        };

        public I18nDemoViewModel()
        {
            Languages = new ObservableCollection<LanguageOption>(
                LanguageManager.AvailableLanguages.Select(code => new LanguageOption(
                    code,
                    DisplayNames.TryGetValue(code, out var name) ? name : code)));

            _selectedLanguage = Languages.FirstOrDefault(l =>
                string.Equals(l.Code, LanguageManager.CurrentLanguage, StringComparison.OrdinalIgnoreCase))
                ?? Languages.FirstOrDefault();

            TocItems = new ObservableCollection<LocalizedTocItem>
            {
                new("Switch",   "App.I18n.Toc.Switch",   "App.I18n.Toc.Switch.Sub"),
                new("Xaml",     "App.I18n.Toc.Xaml",     "App.I18n.Toc.Xaml.Sub"),
                new("Vm",       "App.I18n.Toc.Vm",       "App.I18n.Toc.Vm.Sub"),
                new("Runtime",  "App.I18n.Toc.Runtime",  "App.I18n.Toc.Runtime.Sub"),
                new("Library",  "App.I18n.Toc.Library",  "App.I18n.Toc.Library.Sub"),
                new("Fallback", "App.I18n.Toc.Fallback", "App.I18n.Toc.Fallback.Sub")
            };

            SampleItems = new ObservableCollection<LocalizedTextItem>
            {
                new("App.I18n.S3.Item1"),
                new("App.I18n.S3.Item2"),
                new("App.I18n.S3.Item3")
            };

            ShowSuccessCommand = new DelegateCommand(() =>
                Growl.Success(LanguageManager.GetString("App.I18n.S4.MsgSuccess"), GrowlToken));
            ShowWarningCommand = new DelegateCommand(() =>
                Growl.Warning(LanguageManager.GetString("App.I18n.S4.MsgWarn"), GrowlToken));

            // 只在这里订阅一次，再扇出给集合里的子项——不要让子项各自订阅静态事件
            LanguageManager.LanguageChanged += OnLanguageChanged;
        }

        /// <summary>与 View 里 StackPanel 上的 pf:Growl.Token 一致，用于把通知路由到本页容器。</summary>
        private const string GrowlToken = "i18n-growl";

        public ObservableCollection<LanguageOption> Languages { get; }
        public ObservableCollection<LocalizedTocItem> TocItems { get; }
        public ObservableCollection<LocalizedTextItem> SampleItems { get; }

        public DelegateCommand ShowSuccessCommand { get; }
        public DelegateCommand ShowWarningCommand { get; }

        private LanguageOption? _selectedLanguage;
        public LanguageOption? SelectedLanguage
        {
            get => _selectedLanguage;
            set
            {
                if (!SetProperty(ref _selectedLanguage, value) || value is null)
                {
                    return;
                }

                LanguageManager.Apply(value.Code, SyncCulture);
            }
        }

        private bool _syncCulture = true;
        /// <summary>
        ///     是否连 CultureInfo 一起切。关掉再切换语言，可对比日期控件不跟随的效果。
        /// </summary>
        public bool SyncCulture
        {
            get => _syncCulture;
            set => SetProperty(ref _syncCulture, value);
        }

        /// <summary>当前语言的显示名，供页头展示；语言变更时会被刷新。</summary>
        public string CurrentLanguageDisplay =>
            DisplayNames.TryGetValue(LanguageManager.CurrentLanguage, out var name)
                ? $"{name}（{LanguageManager.CurrentLanguage}）"
                : LanguageManager.CurrentLanguage;

        private string _lastResult = string.Empty;
        public string LastResult
        {
            get => string.IsNullOrEmpty(_lastResult)
                ? LanguageManager.GetString("App.I18n.Status.Idle")
                : _lastResult;
            set => SetProperty(ref _lastResult, value);
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
            // 本 VM 自己的计算属性
            RaisePropertyChanged(nameof(CurrentLanguageDisplay));
            RaisePropertyChanged(nameof(LastResult));

            // 扇出给集合子项：它们绑定的是自己，VM 的通知传不过去
            foreach (var item in TocItems)
            {
                item.RefreshText();
            }

            foreach (var item in SampleItems)
            {
                item.RefreshText();
            }

            // 下拉框里的语言显示名本身也可能需要跟着变（这里的名字是固定的，仅示意）
            foreach (var option in Languages)
            {
                option.RefreshText();
            }
        }

        /// <summary>Prism 在移除本 VM 时调用；必须在此退订，否则每次导航泄漏一个实例。</summary>
        public void Destroy()
        {
            LanguageManager.LanguageChanged -= OnLanguageChanged;
        }

        public const string XamlStatic = @"<!-- ① XAML 静态文案：字面量换成资源键，切换语言时 WPF 自动重新求值 -->
<TextBlock Text=""{DynamicResource App.I18n.S2.Sample1}"" />
<Button Content=""{DynamicResource App.I18n.S2.SampleBtn}"" />";

        public const string XamlRegister = @"// 启动时注册应用自己的语言包，并应用上次保存的选择。
// 放在 base.OnStartup 之前：Prism 随后就开始建主窗体，
// 而 syncCulture 影响的日期控件只在创建时读一次 CurrentCulture。
protected override void OnStartup(StartupEventArgs e)
{
    LanguageManager.Register(""en-US"",
        new Uri(""pack://application:,,,/PF.UI;component/Languages/en-US.xaml""));
    LanguageManager.Register(""ja-JP"",
        new Uri(""pack://application:,,,/PF.UI;component/Languages/ja-JP.xaml""));

    LanguageManager.Apply(LanguageManager.BaseLanguage, syncCulture: true);
    base.OnStartup(e);
}

<!-- App.xaml：把本应用的 zh-CN 地板静态合并进来，永远兜底 -->
<ResourceDictionary Source=""Languages/zh-CN.xaml"" />";

        public const string CsVmCollection = @"// ② 绑定到 C# 对象的文字：模型存「键」，属性算「值」
public class LocalizedTextItem : BindableBase
{
    public string TextKey { get; }
    public string Text => LanguageManager.GetString(TextKey);

    internal void RefreshText() => RaisePropertyChanged(nameof(Text));
}

// 只在长命的 VM 里订阅一次，再扇出给子项
LanguageManager.LanguageChanged += OnLanguageChanged;

private void OnLanguageChanged(object sender, EventArgs e)
{
    RaisePropertyChanged(nameof(CurrentLanguageDisplay));
    foreach (var item in SampleItems) item.RefreshText();
}

// ⚠ LanguageChanged 是静态事件，本页 VM 每次导航都重建 —— 必须退订
public void Destroy() => LanguageManager.LanguageChanged -= OnLanguageChanged;";

        public const string CsRuntime = @"// ③ 运行时消息：调用那一刻才取值，天然是当前语言
Growl.Success(LanguageManager.GetString(""App.I18n.S4.MsgSuccess""), GrowlToken);

// 已经弹出去的通知不会被追溯改写，这个可以接受";
    }

    /// <summary>下拉框里的一个语言选项。</summary>
    public class LanguageOption : Prism.Mvvm.BindableBase
    {
        public LanguageOption(string code, string display)
        {
            Code = code;
            Display = display;
        }

        public string Code { get; }
        public string Display { get; }

        internal void RefreshText() => RaisePropertyChanged(nameof(Display));
    }

    /// <summary>
    ///     一条「文字来自资源键」的条目。这是 ② 类文案的最小实现：
    ///     存键、算值、被动接受刷新——自己不订阅任何事件，所以不会泄漏。
    /// </summary>
    public class LocalizedTextItem : Prism.Mvvm.BindableBase
    {
        public LocalizedTextItem(string textKey) => TextKey = textKey;

        public string TextKey { get; }
        public string Text => LanguageManager.GetString(TextKey);

        internal void RefreshText() => RaisePropertyChanged(nameof(Text));
    }

    /// <summary>目录条目的本地化版本：与 DemoTocItem 等价，但标题来自资源键。</summary>
    public class LocalizedTocItem : Prism.Mvvm.BindableBase
    {
        public LocalizedTocItem(string anchor, string titleKey, string subKey)
        {
            Anchor = anchor;
            TitleKey = titleKey;
            SubKey = subKey;
        }

        public string Anchor { get; }
        public string TitleKey { get; }
        public string SubKey { get; }

        public string Title => LanguageManager.GetString(TitleKey);
        public string Sub => LanguageManager.GetString(SubKey);

        private bool _isActive;
        public bool IsActive
        {
            get => _isActive;
            set => SetProperty(ref _isActive, value);
        }

        internal void RefreshText()
        {
            RaisePropertyChanged(nameof(Title));
            RaisePropertyChanged(nameof(Sub));
        }
    }
}
