using PF.UI.Controls;
using PF.UI.Models;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;
using PF.UI.ViewModels;
using PF.UI.Views.Controls;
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

        private static readonly string StyleFilePath =
            Path.Combine(Path.GetDirectoryName(ThemeFilePath)!, "style.txt");

        private static readonly string AccentFilePath =
            Path.Combine(Path.GetDirectoryName(ThemeFilePath)!, "accent.txt");

        private static readonly string MaterialFilePath =
            Path.Combine(Path.GetDirectoryName(ThemeFilePath)!, "material.txt");

        private static readonly string LiquidGlassFilePath =
            Path.Combine(Path.GetDirectoryName(ThemeFilePath)!, "liquid-glass.json");

        private static readonly string DensityFilePath =
            Path.Combine(Path.GetDirectoryName(ThemeFilePath)!, "density.txt");

        public MainWindow()
        {
            // 在 InitializeComponent 之前加载持久化的主题
            if (ReadSaved(StyleFilePath) == nameof(UIStyle.Flat))
                ThemeManager.ApplyStyle(UIStyle.Flat);
            var saved = ReadSaved(ThemeFilePath);
            _isDarkTheme = saved == "Dark";
            ((App)Application.Current).UpdateSkin(saved ?? "Default");
            ThemeManager.ApplyAccent(ParseColor(ReadSaved(AccentFilePath)));
            if (Enum.TryParse<UIDensity>(ReadSaved(DensityFilePath), out var density) && Enum.IsDefined(density))
                ThemeManager.ApplyDensity(density);

            if (Enum.TryParse<UIMaterial>(ReadSaved(MaterialFilePath), out var material) && Enum.IsDefined(material))
                ThemeManager.ApplyMaterial(material);
            LiquidGlassSettings.Attach(LiquidGlassFilePath);

            InitializeComponent();
            ThemeIcon.Kind = _isDarkTheme ? PackIconKind.WeatherSunny : PackIconKind.WeatherNight;
            UpdateStyleButton();
            UpdateMaterialButton();
            LiquidGlassSupport.Changed += (_, _) => UpdateMaterialButton();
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
            Save(ThemeFilePath, name);
        }

        // ─── 界面风格切换 ─────────────────────────────────────────────────

        private void ToggleStyleBtn_Click(object sender, RoutedEventArgs e)
        {
            PF.UI.Diagnostics.PerfLog.SetPhase("切换界面风格");
            var style = ThemeManager.Style == UIStyle.Flat ? UIStyle.Emboss : UIStyle.Flat;

            // 与切换主题同一个扩散动画，圆心在这个按钮
            ThemeTransition.Run(StyleBtn, () =>
            {
                ThemeManager.ApplyStyle(style);
                UpdateStyleButton();
            });
            Save(StyleFilePath, style.ToString());
        }

        private void UpdateStyleButton()
        {
            var flat = ThemeManager.Style == UIStyle.Flat;
            StyleIcon.Kind = flat ? PackIconKind.LayersOutline : PackIconKind.Layers;
            StyleBtn.ToolTip = flat ? "当前：扁平，点击切换到微浮雕" : "当前：微浮雕，点击切换到扁平";
        }

        // ─── 控件质感切换 ─────────────────────────────────────────────────

        private void ToggleMaterialBtn_Click(object sender, RoutedEventArgs e)
        {
            PF.UI.Diagnostics.PerfLog.SetPhase("切换控件质感");
            var material = ThemeManager.Material == UIMaterial.LiquidGlass ? UIMaterial.Standard : UIMaterial.LiquidGlass;

            // 与切换主题同一个扩散动画，圆心在这个按钮
            ThemeTransition.Run(MaterialBtn, () => ThemeManager.ApplyMaterial(material));
            Save(MaterialFilePath, material.ToString());
        }

        private void UpdateMaterialButton()
        {
            var liquid = ThemeManager.Material == UIMaterial.LiquidGlass;
            MaterialIcon.Kind = liquid ? PackIconKind.Water : PackIconKind.WaterOutline;
            MaterialBtn.ToolTip = !liquid
                ? "控件质感：标准，点击切换到液态玻璃"
                : LiquidGlassSupport.FallbackReason is { } reason
                    ? $"控件质感：液态玻璃，但{reason}，暂时按标准显示。点击切换到标准"
                    : "控件质感：液态玻璃，点击切换到标准";
        }

        // ─── 品牌主色、界面密度与聚合动效 ───────────────────────────────────────────

        private static readonly (string Name, string? Color)[] Accents =
        {
            ("默认（绿）", null), ("蓝", "#1D6FD8"), ("靛蓝", "#4F5BD5"), ("紫", "#7A4FC9"),
            ("青", "#0E8BA8"), ("橙", "#D9660A"), ("石墨", "#4A5563")
        };

        private static readonly (string Name, UIDensity Density)[] Densities =
        {
            ("紧凑（控件高 28）", UIDensity.Compact), ("标准（控件高 30）", UIDensity.Standard), ("触摸（控件高 44）", UIDensity.Touch)
        };

        private static readonly (string Name, LiquidMotion Motion)[] Motions =
        {
            ("随机", LiquidMotion.Random), ("拉断", LiquidMotion.Split), ("果冻", LiquidMotion.Stretch),
            ("水珠", LiquidMotion.Beads), ("凝珠", LiquidMotion.Condense), ("搭桥", LiquidMotion.Bridge)
        };

        private void LookBtn_Click(object sender, RoutedEventArgs e)
        {
            var menu = new ContextMenu { PlacementTarget = LookBtn, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };

            foreach (var (name, text) in Accents)
            {
                var color = ParseColor(text);
                var item = new MenuItem
                {
                    Header = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Children =
                        {
                            new Border
                            {
                                Width = 14, Height = 14, CornerRadius = new CornerRadius(7), Margin = new Thickness(0, 0, 8, 0),
                                Background = new SolidColorBrush(color ?? Color.FromRgb(0x02, 0xAD, 0x8B))
                            },
                            new TextBlock { Text = "主色：" + name, VerticalAlignment = VerticalAlignment.Center }
                        }
                    },
                    IsChecked = ThemeManager.Accent == color
                };
                item.Click += (_, _) =>
                {
                    ThemeTransition.Apply(color, LookBtn);
                    Save(AccentFilePath, text ?? string.Empty);
                };
                menu.Items.Add(item);
            }

            menu.Items.Add(new Separator());

            foreach (var (name, density) in Densities)
            {
                var item = new MenuItem { Header = "密度：" + name, IsChecked = ThemeManager.Density == density };
                item.Click += (_, _) =>
                {
                    ThemeManager.ApplyDensity(density);
                    Save(DensityFilePath, density.ToString());
                };
                menu.Items.Add(item);
            }

            // 只在液态玻璃质感下有用，标准质感时变灰
            menu.Items.Add(new Separator());

            foreach (var (name, motion) in Motions)
            {
                var item = new MenuItem
                {
                    Header = "聚合动效：" + name,
                    IsChecked = LiquidGlassOptions.Motion == motion,
                    IsEnabled = ThemeManager.Material == UIMaterial.LiquidGlass
                };
                item.Click += (_, _) => LiquidGlassOptions.Motion = motion;
                menu.Items.Add(item);
            }

            menu.IsOpen = true;
        }

        /// <summary>空或写坏的颜色返回 null，也就是默认主色。</summary>
        private static Color? ParseColor(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;
            try
            {
                return (Color)ColorConverter.ConvertFromString(text)!;
            }
            catch (FormatException)
            {
                return null;
            }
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

        private static string? ReadSaved(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
            }
            catch { return null; }
        }

        private static void Save(string path, string value)
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (dir != null && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(path, value);
            }
            catch { }
        }

        // ─── 侧边栏 ───────────────────────────────────────────────────────

        private void HamburgerBtn_Click(object sender, RoutedEventArgs e)
        {
            var show = NavPanel.Visibility != Visibility.Visible;
            NavPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            HamburgerIcon.Kind = show ? PackIconKind.MenuOpen : PackIconKind.Menu;
            if (show)
                NavSearchBar.Focus();
            else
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
                // 字号、图标大小、分组间距与 PF.AutoFramework 主窗口一致
                var header = new SideMenuItem
                {
                    Header = group.Title,
                    DataContext = group,
                    FontSize = 15,
                    Margin = new Thickness(0, 0, 0, 4),
                    Icon = NavMenuIcon.CreateGroup(group.Icon)
                };
                // 组展开状态与模型双向同步（VM 导航时自动展开所在组）
                BindingOperations.SetBinding(header, SideMenuItem.IsExpandedProperty,
                    new Binding(nameof(NavGroup.IsExpanded)) { Source = group, Mode = BindingMode.TwoWay });

                var children = new List<(SideMenuItem, NavItem)>();
                foreach (var nav in group.Children)
                {
                    var item = new SideMenuItem
                    {
                        Header = nav.Title,
                        DataContext = nav,
                        FontSize = 14,
                        ToolTip = nav.Description
                    };
                    NavMenuIcon.AttachPage(item, nav.Icon);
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
