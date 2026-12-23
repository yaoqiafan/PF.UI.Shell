using PF.UI.Controls;
using PF.UI.Models;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;
using PF.UI.ViewModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace PF.UI.Views
{
    public partial class MainWindow : PF.UI.Controls.Window
    {
        private bool _isDarkTheme;

        private static readonly string ThemeFilePath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PF.UI", "theme.txt");

        public MainWindow()
        {
            // 在 InitializeComponent 之前加载持久化的主题
            var saved = ReadSavedTheme();
            _isDarkTheme = saved == "Dark";
            ((App)Application.Current).UpdateSkin(saved ?? "Default");

            InitializeComponent();
            ThemeIcon.Kind = _isDarkTheme ? PackIconKind.WeatherSunny : PackIconKind.WeatherNight;
            VersionText.Text = GetVersionText();

            // Prism 自动装配的 DataContext 在 InitializeComponent 期间已设置
            if (DataContext is MainWindowViewModel vm)
                BuildNavMenu(vm);
            DataContextChanged += (_, e) =>
            {
                if (e.NewValue is MainWindowViewModel newVm)
                    BuildNavMenu(newVm);
            };
        }

        /// <summary>控件库版本和当前运行的 .NET 版本，例如“v3.0.0 — .NET 8.0.22”。</summary>
        private static string GetVersionText()
        {
            var assembly = typeof(PF.UI.Controls.Window).Assembly;
            var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                          ?? assembly.GetName().Version?.ToString(3);
            // 去掉编译时附加的“+提交号”
            return $"v{version?.Split('+')[0]} — {RuntimeInformation.FrameworkDescription}";
        }

        // ─── 主题切换 ─────────────────────────────────────────────────────

        private void ToggleThemeBtn_Click(object sender, RoutedEventArgs e)
        {
            PF.UI.Diagnostics.PerfLog.SetPhase("切换主题");
            _isDarkTheme = !_isDarkTheme;
            var name = _isDarkTheme ? "Dark" : "Default";

            // 新主题从按钮处以圆形扩散到整个窗口；关闭动画时直接切换
            ThemeTransition.Run(ThemeBtn, () =>
            {
                ((App)Application.Current).UpdateSkin(name);
                ThemeIcon.Kind = _isDarkTheme ? PackIconKind.WeatherSunny : PackIconKind.WeatherNight;
            });
            SaveTheme(name);
        }

        // ─── 语言切换 ─────────────────────────────────────────────────────

        private void ToggleLanguageBtn_Click(object sender, RoutedEventArgs e)
        {
            var next = LanguageManager.CurrentLanguage == LanguageManager.BaseLanguage
                ? "en-US"
                : LanguageManager.BaseLanguage;

            // syncCulture: 连日期控件的年月/星期名一起切（那些文案来自 .NET CultureInfo，
            // 不在资源字典里，只换语言字典是切不动的）
            LanguageManager.Apply(next, syncCulture: true);
            LangText.Text = next == LanguageManager.BaseLanguage ? "中" : "EN";
        }

        // ─── 主题持久化 ──────────────────────────────────────────────────

        private static string? ReadSavedTheme()
        {
            try
            {
                return File.Exists(ThemeFilePath) ? File.ReadAllText(ThemeFilePath).Trim() : null;
            }
            catch { return null; }
        }

        private static void SaveTheme(string name)
        {
            try
            {
                var dir = Path.GetDirectoryName(ThemeFilePath);
                if (dir != null && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(ThemeFilePath, name);
            }
            catch { }
        }

        // ─── 侧边栏 ───────────────────────────────────────────────────────

        private void HamburgerBtn_Click(object sender, RoutedEventArgs e)
        {
            NavDrawer.IsOpen = !NavDrawer.IsOpen;
        }

        private void NavDrawer_Opened(object sender, RoutedEventArgs e)
        {
            HamburgerIcon.Kind = PackIconKind.MenuOpen;
            NavSearchBar.Focus();
        }

        private void NavDrawer_Closed(object sender, RoutedEventArgs e)
        {
            HamburgerIcon.Kind = PackIconKind.Menu;
            NavSearchBar.Text = string.Empty;
        }

        // ─── 导航菜单构建与搜索过滤 ──────────────────────────────────────

        private sealed record NavMenuEntry(SideMenuItem Header, NavGroup Group,
            List<(SideMenuItem Item, NavItem Nav)> Children);

        private readonly List<NavMenuEntry> _navIndex = new();

        private void BuildNavMenu(MainWindowViewModel vm)
        {
            NavMenu.Items.Clear();
            _navIndex.Clear();

            foreach (var group in vm.NavGroups)
            {
                // 组标题：标准字号 + 半粗体，与子项形成层级对比
                var header = new SideMenuItem
                {
                    Header = group.Title,
                    DataContext = group,
                    Icon = CreateIcon(group.Icon, 18),
                    FontWeight = FontWeights.SemiBold
                };
                header.SetResourceReference(FontSizeProperty, "FontSize.Body.Standard");
                // 组展开状态与模型双向同步（VM 导航时自动展开所在组）
                BindingOperations.SetBinding(header, SideMenuItem.IsExpandedProperty,
                    new Binding(nameof(NavGroup.IsExpanded)) { Source = group, Mode = BindingMode.TwoWay });

                var children = new List<(SideMenuItem, NavItem)>();
                foreach (var nav in group.Children)
                {
                    // 子项：小字号 + 左缩进，区别于组标题
                    var item = new SideMenuItem
                    {
                        Header = nav.Title,
                        DataContext = nav,
                        Icon = CreateIcon(nav.Icon, 16),
                        ToolTip = nav.Description,
                        FontWeight = FontWeights.Normal,
                        Padding = new Thickness(24, 0, 0, 0)
                    };
                    item.SetResourceReference(FontSizeProperty, "FontSize.Body.Small");
                    header.Items.Add(item);
                    children.Add((item, nav));
                }

                NavMenu.Items.Add(header);
                _navIndex.Add(new NavMenuEntry(header, group, children));
            }

            // 模板应用完成后按模型状态还原各组初始展开
            Dispatcher.InvokeAsync(() =>
            {
                foreach (var entry in _navIndex)
                    entry.Header.SwitchPanelArea(entry.Group.IsExpanded);
            }, DispatcherPriority.Loaded);
        }

        private static PackIcon CreateIcon(PackIconKind kind, double size) => new()
        {
            Kind = kind,
            Width = size,
            Height = size,
            VerticalAlignment = VerticalAlignment.Center
        };

        private void NavSearchBar_TextChanged(object sender, TextChangedEventArgs e)
            => ApplyNavFilter(NavSearchBar.Text);

        private void ApplyNavFilter(string? text)
        {
            var keyword = text?.Trim() ?? string.Empty;
            var searching = keyword.Length > 0;

            foreach (var (header, group, children) in _navIndex)
            {
                var headerMatch = searching && Match(group.Title, keyword);
                var anyChildVisible = false;

                foreach (var (item, nav) in children)
                {
                    // 组标题命中时显示组内全部子项，否则按子项标题/描述过滤
                    var visible = !searching || headerMatch ||
                                  Match(nav.Title, keyword) || Match(nav.Description, keyword);
                    item.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                    anyChildVisible |= visible;
                }

                var headerVisible = !searching || headerMatch || anyChildVisible;
                header.Visibility = headerVisible ? Visibility.Visible : Visibility.Collapsed;

                // 搜索时自动展开命中的组；清空时还原为仅展开选中项所在组
                header.SwitchPanelArea(searching ? headerVisible : ContainsSelected(group));
            }

            static bool Match(string source, string keyword) =>
                source.Contains(keyword, StringComparison.OrdinalIgnoreCase);
        }

        private bool ContainsSelected(NavGroup group) =>
            DataContext is MainWindowViewModel { SelectedItem: { } selected } &&
            group.Children.Contains(selected);
    }
}
