using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using PF.UI.Controls;
using PF.UI.Models;
using PF.UI.Views.Demos;
using Prism.Mvvm;
using Prism.Navigation.Regions;

namespace PF.UI.ViewModels
{
    public class MainWindowViewModel : BindableBase
    {
        private readonly IRegionManager _regionManager;

        public ObservableCollection<NavGroup> NavGroups { get; } = new();

        private NavItem? _selectedItem;
        public NavItem? SelectedItem
        {
            get => _selectedItem;
            set
            {
                if (SetProperty(ref _selectedItem, value) && value != null)
                {
                    // 自动展开包含选中项的组
                    foreach (var g in NavGroups)
                    {
                        if (g.Children.Contains(value))
                            g.IsExpanded = true;
                    }
                    PF.UI.Diagnostics.PerfLog.Navigate(value.ViewName,
                        () => _regionManager.RequestNavigate("DemoRegion", value.ViewName));
                }
            }
        }

        public MainWindowViewModel(IRegionManager regionManager)
        {
            _regionManager = regionManager;

            BuildNavGroups();

            // 延迟到窗口 Loaded 后导航首页
            Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                () => SelectedItem = NavGroups[0].Children[0]);

            // 卡顿诊断的自动巡检（只在 PFUI_PERF=1 且 PFUI_PERF_AUTO=1 时）：按菜单顺序把每个页面切一遍
            var all = NavGroups.SelectMany(g => g.Children).ToList();
            PF.UI.Diagnostics.PerfLog.StartTour(i =>
            {
                if (i >= all.Count) return false;
                SelectedItem = all[i];
                return true;
            });
        }

        private void BuildNavGroups()
        {
            // ===== 1. 概览 =====
            NavGroups.Add(new NavGroup
            {
                Title = "概览",
                Icon = PackIconKind.HomeOutline,
                IsExpanded = true,
                Children =
                {
                    new NavItem
                    {
                        Title = "快速开始",
                        Description = "PF.UI 简介与安装",
                        ViewName = nameof(OverviewDemoView),
                        Icon = PackIconKind.InformationOutline
                    },
                    new NavItem
                    {
                        Title = "回归点检",
                        Description = "发版前逐项点检清单 + 本批改动的现场样例",
                        ViewName = nameof(RegressionCheckView),
                        Icon = PackIconKind.ClipboardCheckOutline
                    },
                    new NavItem
                    {
                        Title = "样式变体",
                        Description = "其他页没出现过的样式变体（含全部 .Small）和属性",
                        ViewName = nameof(StyleGalleryDemoView),
                        Icon = PackIconKind.Palette
                    },
                    new NavItem
                    {
                        Title = "动效与质感",
                        Description = "动画开关 AnimationAssist 与各项动效（按实施计划分批加入）",
                        ViewName = nameof(MotionDemoView),
                        Icon = PackIconKind.MotionPlayOutline
                    }
                }
            });

            // ===== 2. 按钮 =====
            NavGroups.Add(new NavGroup
            {
                Title = "按钮",
                Icon = PackIconKind.GestureTapButton,
                Children =
                {
                    new NavItem
                    {
                        Title = "按钮",
                        Description = "Button / ButtonIcon / Dashed / ContextMenuButton / Shield，含 .Small",
                        ViewName = nameof(ButtonDemoView),
                        Icon = PackIconKind.GestureTapButton
                    },
                    new NavItem
                    {
                        Title = "切换按钮",
                        Description = "ToggleButton / Switch / Flip / Loading / ContextMenuToggleButton，含 .Small",
                        ViewName = nameof(ToggleButtonDemoView),
                        Icon = PackIconKind.ToggleSwitchOutline
                    },
                    new NavItem
                    {
                        Title = "单选按钮与按钮组",
                        Description = "RadioButton / ButtonGroup / ButtonGroupSolid，含 .Small",
                        ViewName = nameof(RadioButtonDemoView),
                        Icon = PackIconKind.RadioboxMarked
                    },
                    new NavItem
                    {
                        Title = "长按按钮",
                        Description = "RepeatButton / RepeatButtonIcon，含 .Small",
                        ViewName = nameof(RepeatButtonDemoView),
                        Icon = PackIconKind.GestureTapHold
                    },
                    new NavItem
                    {
                        Title = "进度按钮",
                        Description = "ProgressButton 状态色",
                        ViewName = nameof(ProgressButtonDemoView),
                        Icon = PackIconKind.ProgressUpload
                    },
                    new NavItem
                    {
                        Title = "分裂按钮",
                        Description = "SplitButton，含 .Small",
                        ViewName = nameof(SplitButtonDemoView),
                        Icon = PackIconKind.ChevronDownBoxOutline
                    },
                    // R1 对比用：拆分前的整页，用 PerfLog 比较前后；R5 删除
                    new NavItem
                    {
                        Title = "按钮演示（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(ButtonsDemoView),
                        Icon = PackIconKind.History
                    }
                }
            });

            // ===== 3. 输入 =====
            NavGroups.Add(new NavGroup
            {
                Title = "输入",
                Icon = PackIconKind.FormTextbox,
                Children =
                {
                    new NavItem
                    {
                        Title = "文本框",
                        Description = "TextBox / TextBoxExtend / TextBoxPlus / 多行，含 .Small",
                        ViewName = nameof(TextBoxDemoView),
                        Icon = PackIconKind.TextBoxOutline
                    },
                    new NavItem
                    {
                        Title = "密码框与 PinBox",
                        Description = "PasswordBox / PasswordBoxPlus / PinBox，含 .Small",
                        ViewName = nameof(PasswordBoxDemoView),
                        Icon = PackIconKind.FormTextboxPassword
                    },
                    new NavItem
                    {
                        Title = "搜索框",
                        Description = "SearchBar / SearchBarExtend / SearchBarPlus，含 .Small",
                        ViewName = nameof(SearchBarDemoView),
                        Icon = PackIconKind.Magnify
                    },
                    new NavItem
                    {
                        Title = "数字框",
                        Description = "NumericUpDown / Extend / Plus，长按连调，含 .Small",
                        ViewName = nameof(NumericUpDownDemoView),
                        Icon = PackIconKind.Numeric
                    },
                    new NavItem
                    {
                        Title = "下拉框",
                        Description = "ComboBox / Extend / Plus / Capsule / EnumDataProvider，含 .Small",
                        ViewName = nameof(ComboBoxDemoView),
                        Icon = PackIconKind.ChevronDownBoxOutline
                    },
                    new NavItem
                    {
                        Title = "多选下拉框",
                        Description = "CheckComboBox / Extend / Plus，含 .Small",
                        ViewName = nameof(CheckComboBoxDemoView),
                        Icon = PackIconKind.CheckboxMultipleMarkedOutline
                    },
                    new NavItem
                    {
                        Title = "搜索下拉框与自动完成",
                        Description = "SearchComboBox / AutoCompleteTextBox，含 .Small",
                        ViewName = nameof(SearchComboBoxDemoView),
                        Icon = PackIconKind.TextSearch
                    },
                    new NavItem
                    {
                        Title = "图片选择器",
                        Description = "ImageSelector",
                        ViewName = nameof(ImageSelectorDemoView),
                        Icon = PackIconKind.ImageOutline
                    },
                    new NavItem
                    {
                        Title = "校验",
                        Description = "RegexRule / NoBlankTextRule / RegexJudgment",
                        ViewName = nameof(ValidationDemoView),
                        Icon = PackIconKind.CheckDecagramOutline
                    },
                    // 拆分前的整页，R5 删除
                    new NavItem
                    {
                        Title = "文本输入（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(TextInputDemoView),
                        Icon = PackIconKind.History
                    },
                    new NavItem
                    {
                        Title = "选择器（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(SelectorsDemoView),
                        Icon = PackIconKind.History
                    }
                }
            });

            // ===== 4. 数据展示 =====
            NavGroups.Add(new NavGroup
            {
                Title = "数据展示",
                Icon = PackIconKind.TableLarge,
                Children =
                {
                    new NavItem
                    {
                        Title = "表格",
                        Description = "DataGrid：行涟漪、可编辑、三态排序、.Small",
                        ViewName = nameof(DataGridDemoView),
                        Icon = PackIconKind.GridLarge
                    },
                    new NavItem
                    {
                        Title = "列表",
                        Description = "ListBox / ListView，含自定义模板和排列方式",
                        ViewName = nameof(ListDemoView),
                        Icon = PackIconKind.FormatListBulleted
                    },
                    new NavItem
                    {
                        Title = "树",
                        Description = "TreeView，含 .Small",
                        ViewName = nameof(TreeViewDemoView),
                        Icon = PackIconKind.FileTree
                    },
                    new NavItem
                    {
                        Title = "属性表",
                        Description = "PropertyGrid，含日期、时间编辑器",
                        ViewName = nameof(PropertyGridDemoView),
                        Icon = PackIconKind.FormatListChecks
                    },
                    new NavItem
                    {
                        Title = "分页",
                        Description = "Pagination：AutoHiding、页码间隔",
                        ViewName = nameof(PaginationDemoView),
                        Icon = PackIconKind.PageNext
                    },
                    new NavItem
                    {
                        Title = "封面展示",
                        Description = "CoverView / CoverFlow / 图片画廊",
                        ViewName = nameof(MediaDemoView),
                        Icon = PackIconKind.ImageAlbum
                    },
                    // 拆分前的整页，R5 删除
                    new NavItem
                    {
                        Title = "数据控件（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(DataDemoView),
                        Icon = PackIconKind.History
                    }
                }
            });

            // ===== 5. 布局 =====
            NavGroups.Add(new NavGroup
            {
                Title = "布局",
                Icon = PackIconKind.ViewDashboardOutline,
                Children =
                {
                    new NavItem
                    {
                        Title = "弹性面板",
                        Description = "FlexPanel：方向、换行、对齐、Order、FlexBasis",
                        ViewName = nameof(FlexPanelDemoView),
                        Icon = PackIconKind.ViewColumn
                    },
                    new NavItem
                    {
                        Title = "间距与栅格",
                        Description = "UniformSpacingPanel / SimpleStackPanel / Row / Col",
                        ViewName = nameof(SpacingPanelDemoView),
                        Icon = PackIconKind.ViewGrid
                    },
                    new NavItem
                    {
                        Title = "瀑布流与相对面板",
                        Description = "WaterfallPanel / RelativePanel",
                        ViewName = nameof(WaterfallPanelDemoView),
                        Icon = PackIconKind.ViewQuilt
                    },
                    new NavItem
                    {
                        Title = "环形、蜂窝与坐标面板",
                        Description = "CirclePanel / HoneycombPanel / AxleCanvas",
                        ViewName = nameof(ShapePanelDemoView),
                        Icon = PackIconKind.Hexagon
                    },
                    new NavItem
                    {
                        Title = "容器",
                        Description = "GroupBox / Expander / ElementGroup",
                        ViewName = nameof(ContainerDemoView),
                        Icon = PackIconKind.CardOutline
                    },
                    // 拆分前的整页，R5 删除
                    new NavItem
                    {
                        Title = "面板演示（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(PanelsDemoView),
                        Icon = PackIconKind.History
                    }
                }
            });

            // ===== 6. 导航 =====
            NavGroups.Add(new NavGroup
            {
                Title = "导航",
                Icon = PackIconKind.MenuOpen,
                Children =
                {
                    new NavItem
                    {
                        Title = "侧边菜单",
                        Description = "SideMenu：ShowOne / Freedom / 手风琴样式",
                        ViewName = nameof(SideMenuDemoView),
                        Icon = PackIconKind.DockLeft
                    },
                    new NavItem
                    {
                        Title = "选项卡",
                        Description = "TabControl 各样式与 pf:TabControl 增强标签页",
                        ViewName = nameof(TabControlDemoView),
                        Icon = PackIconKind.Tab
                    },
                    new NavItem
                    {
                        Title = "菜单与 Ribbon",
                        Description = "Ribbon / Menu / ContextMenu",
                        ViewName = nameof(RibbonDemoView),
                        Icon = PackIconKind.DockTop
                    },
                    new NavItem
                    {
                        Title = "步骤条",
                        Description = "StepBar 水平与垂直",
                        ViewName = nameof(StepBarDemoView),
                        Icon = PackIconKind.StepForward
                    },
                    new NavItem
                    {
                        Title = "抽屉",
                        Description = "Drawer：四个方向、Cover / Push / Press",
                        ViewName = nameof(DrawerDemoView),
                        Icon = PackIconKind.DockRight
                    },
                    // 拆分前的整页，R5 删除
                    new NavItem
                    {
                        Title = "导航控件（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(NavigationDemoView),
                        Icon = PackIconKind.History
                    }
                }
            });

            // ===== 7. 反馈 =====
            NavGroups.Add(new NavGroup
            {
                Title = "反馈",
                Icon = PackIconKind.BellOutline,
                Children =
                {
                    new NavItem
                    {
                        Title = "Growl 消息",
                        Description = "Growl：成功、信息、警告、错误、询问",
                        ViewName = nameof(GrowlDemoView),
                        Icon = PackIconKind.MessageAlertOutline
                    },
                    new NavItem
                    {
                        Title = "通知与气泡提示",
                        Description = "Notification / Poptip",
                        ViewName = nameof(NotificationDemoView),
                        Icon = PackIconKind.BellOutline
                    },
                    new NavItem
                    {
                        Title = "状态标记",
                        Description = "Badge / StatusCapsule / BorderTip / Label",
                        ViewName = nameof(StatusMarkDemoView),
                        Icon = PackIconKind.CheckboxBlankCircle
                    },
                    new NavItem
                    {
                        Title = "卡片、分割线与空状态",
                        Description = "Card / Divider / Empty",
                        ViewName = nameof(CardDividerDemoView),
                        Icon = PackIconKind.CardTextOutline
                    },
                    new NavItem
                    {
                        Title = "加载动画",
                        Description = "LoadingCircle / LoadingLine / ConfettiCannon",
                        ViewName = nameof(LoadingDemoView),
                        Icon = PackIconKind.Loading
                    },
                    new NavItem
                    {
                        Title = "进度条",
                        Description = "ProgressBar / CircleProgressBar / WaveProgressBar",
                        ViewName = nameof(ProgressBarDemoView),
                        Icon = PackIconKind.ProgressCheck
                    },
                    // 拆分前的整页，R5 删除
                    new NavItem
                    {
                        Title = "消息通知（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(GrowlNotificationView),
                        Icon = PackIconKind.History
                    },
                    new NavItem
                    {
                        Title = "状态标记（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(StatusIndicatorView),
                        Icon = PackIconKind.History
                    },
                    new NavItem
                    {
                        Title = "加载与进度（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(ProgressLoadingView),
                        Icon = PackIconKind.History
                    }
                }
            });

            // ===== 8. 对话框 =====
            NavGroups.Add(new NavGroup
            {
                Title = "对话框",
                Icon = PackIconKind.MessageTextOutline,
                Children =
                {
                    new NavItem
                    {
                        Title = "模态对话框",
                        Description = "DialogOverlay 页内模态对话框",
                        ViewName = nameof(DialogDemoView),
                        Icon = PackIconKind.WindowMaximize
                    }
                }
            });

            // ===== 9. 图标与动画 =====
            NavGroups.Add(new NavGroup
            {
                Title = "图标与动画",
                Icon = PackIconKind.AutoFix,
                Children =
                {
                    new NavItem
                    {
                        Title = "PackIcon",
                        Description = "700+ Material 图标库",
                        ViewName = nameof(PackIconDemoView),
                        Icon = PackIconKind.StarOutline
                    },
                    new NavItem
                    {
                        Title = "Ripple",
                        Description = "涟漪点击效果",
                        ViewName = nameof(RippleDemoView),
                        Icon = PackIconKind.Waves
                    },
                    new NavItem
                    {
                        Title = "过渡动画",
                        Description = "TransitioningContentControl / RunningBlock ...",
                        ViewName = nameof(AnimationDemoView),
                        Icon = PackIconKind.Transition
                    },
                    new NavItem
                    {
                        Title = "文字效果",
                        Description = "HighlightTextBlock / OutlineText / SimpleText",
                        ViewName = nameof(TextEffectsDemoView),
                        Icon = PackIconKind.FormatText
                    }
                }
            });

            // ===== 10. 标签与评分 =====
            NavGroups.Add(new NavGroup
            {
                Title = "标签与评分",
                Icon = PackIconKind.LabelOutline,
                Children =
                {
                    new NavItem
                    {
                        Title = "标签",
                        Description = "Tag / TagContainer",
                        ViewName = nameof(TagDemoView),
                        Icon = PackIconKind.TagOutline
                    },
                    new NavItem
                    {
                        Title = "评分",
                        Description = "Rate：半星、只读、自定义图标",
                        ViewName = nameof(RateDemoView),
                        Icon = PackIconKind.StarOutline
                    },
                    // 拆分前的整页，R5 删除
                    new NavItem
                    {
                        Title = "Tag & Rate（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(TagsRateDemoView),
                        Icon = PackIconKind.History
                    }
                }
            });

            // ===== 11. 滑块 =====
            NavGroups.Add(new NavGroup
            {
                Title = "滑块",
                Icon = PackIconKind.TuneVariant,
                Children =
                {
                    new NavItem
                    {
                        Title = "滑块",
                        Description = "原生 Slider / PreviewSlider / CompareSlider",
                        ViewName = nameof(SliderDemoView),
                        Icon = PackIconKind.TuneVariant
                    },
                    new NavItem
                    {
                        Title = "区间滑块",
                        Description = "RangeSlider：区间选择、数值提示",
                        ViewName = nameof(RangeSliderDemoView),
                        Icon = PackIconKind.ArrowExpandHorizontal
                    },
                    // 拆分前的整页，R5 删除
                    new NavItem
                    {
                        Title = "滑块演示（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(SlidersDemoView),
                        Icon = PackIconKind.History
                    }
                }
            });

            // ===== 12. 时间 =====
            NavGroups.Add(new NavGroup
            {
                Title = "时间",
                Icon = PackIconKind.ClockOutline,
                Children =
                {
                    new NavItem
                    {
                        Title = "时间区间",
                        Description = "DateTimeSelector：Split / Range / Compact / Shift / Touch，卡片样式与 Legacy",
                        ViewName = nameof(DateTimeSelectorDemoView),
                        Icon = PackIconKind.CalendarRange
                    },
                    new NavItem
                    {
                        Title = "日期与时间选择器",
                        Description = "DatePicker / DateTimePicker / TimePicker，含 .Small、Extend、Plus",
                        ViewName = nameof(DateTimePickerDemoView),
                        Icon = PackIconKind.CalendarMonthOutline
                    },
                    new NavItem
                    {
                        Title = "日历与时钟",
                        Description = "FlipClock / Clock / ListClock / CalendarWithClock",
                        ViewName = nameof(ClockDemoView),
                        Icon = PackIconKind.ClockOutline
                    },
                    // 拆分前的整页，R5 删除
                    new NavItem
                    {
                        Title = "时间日历（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(TimeDemoView),
                        Icon = PackIconKind.History
                    }
                }
            });

            // ===== 13. 颜色与文字 =====
            NavGroups.Add(new NavGroup
            {
                Title = "颜色与文字",
                Icon = PackIconKind.PaletteOutline,
                Children =
                {
                    new NavItem
                    {
                        Title = "颜色系统",
                        Description = "主题色系 · ColorPicker · HSB 工具 · Material 调色板",
                        ViewName = nameof(ColorDemoView),
                        Icon = PackIconKind.PaletteOutline
                    },
                    new NavItem
                    {
                        Title = "文字排版",
                        Description = "TextBlock 各级字号、颜色和用途样式",
                        ViewName = nameof(TypographyDemoView),
                        Icon = PackIconKind.FormatFont
                    }
                }
            });

            // ===== 14. 附加属性 =====
            NavGroups.Add(new NavGroup
            {
                Title = "附加属性",
                Icon = PackIconKind.Paperclip,
                Children =
                {
                    new NavItem
                    {
                        Title = "附加属性一览",
                        Description = "WindowAttach / RippleAssist / DataGridAttach / Element 类 ...",
                        ViewName = nameof(AttachedDemoView),
                        Icon = PackIconKind.PuzzleOutline
                    }
                }
            });

            // ===== 15. 转换器 =====
            NavGroups.Add(new NavGroup
            {
                Title = "转换器",
                Icon = PackIconKind.SwapHorizontal,
                Children =
                {
                    new NavItem
                    {
                        Title = "转换器一览",
                        Description = "33 个 IValueConverter / IMultiValueConverter",
                        ViewName = nameof(ConvertersDemoView),
                        Icon = PackIconKind.CodeJson
                    }
                }
            });

            // ===== 16. 交互 =====
            NavGroups.Add(new NavGroup
            {
                Title = "交互",
                Icon = PackIconKind.MouseOutline,
                Children =
                {
                    new NavItem
                    {
                        Title = "行为与命令",
                        Description = "EventToCommand / FluidMoveBehavior / 内置命令 ...",
                        ViewName = nameof(InteractivityDemoView),
                        Icon = PackIconKind.CursorDefault
                    }
                }
            });

            // ===== 17. 窗口 =====
            NavGroups.Add(new NavGroup
            {
                Title = "窗口",
                Icon = PackIconKind.MonitorScreenshot,
                Children =
                {
                    new NavItem
                    {
                        Title = "窗口",
                        Description = "pf:Window 自定义标题栏 / Screenshot 框选截图",
                        ViewName = nameof(WindowDemoView),
                        Icon = PackIconKind.ApplicationOutline
                    },
                    new NavItem
                    {
                        Title = "窗口材质",
                        Description = "BlurWindow / GlowWindow / 弹出层材质新旧对比",
                        ViewName = nameof(WindowMaterialDemoView),
                        Icon = PackIconKind.BlurLinear
                    },
                    new NavItem
                    {
                        Title = "启动屏",
                        Description = "Splash — 分步初始化消息 / 失败处理 / App 集成",
                        ViewName = nameof(SplashDemoView),
                        Icon = PackIconKind.PlayCircleOutline
                    },
                    // 拆分前的整页，R5 删除
                    new NavItem
                    {
                        Title = "窗口演示（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(WindowsDemoView),
                        Icon = PackIconKind.History
                    }
                }
            });

            // ===== 18. 图像 =====
            NavGroups.Add(new NavGroup
            {
                Title = "图像",
                Icon = PackIconKind.ImageOutline,
                Children =
                {
                    new NavItem
                    {
                        Title = "图片浏览器",
                        Description = "ImageViewer — 缩放 / 旋转 / 拖拽 / 缩略图导航",
                        ViewName = nameof(ImageViewerDemoView),
                        Icon = PackIconKind.Magnify
                    }
                }
            });

            // ===== 19. 杂项 =====
            NavGroups.Add(new NavGroup
            {
                Title = "杂项",
                Icon = PackIconKind.ViewGridOutline,
                Children =
                {
                    new NavItem
                    {
                        Title = "水印与虚线边框",
                        Description = "Watermark / DashedBorder / 边框和滚动辅助样式",
                        ViewName = nameof(WatermarkDemoView),
                        Icon = PackIconKind.Texture
                    },
                    new NavItem
                    {
                        Title = "混合效果与放大镜",
                        Description = "BlendEffectBox / Magnifier",
                        ViewName = nameof(BlendEffectDemoView),
                        Icon = PackIconKind.MagnifyPlusOutline
                    },
                    new NavItem
                    {
                        Title = "返回顶部与聊天气泡",
                        Description = "GotoTop / ChatBubble",
                        ViewName = nameof(GotoTopDemoView),
                        Icon = PackIconKind.ChatOutline
                    },
                    // 拆分前的整页，R5 删除
                    new NavItem
                    {
                        Title = "杂项控件（旧）",
                        Description = "拆分前的整页，仅供对比，R5 删除",
                        ViewName = nameof(MiscDemoView),
                        Icon = PackIconKind.History
                    }
                }
            });

            // ===== 20. 多语言 =====
            NavGroups.Add(new NavGroup
            {
                Title = "多语言",
                Icon = PackIconKind.Translate,
                Children =
                {
                    new NavItem
                    {
                        Title = "语言切换",
                        Description = "LanguageManager — 运行时热切换 / 下游接入示例 / 缺键回落",
                        ViewName = nameof(I18nDemoView),
                        Icon = PackIconKind.Translate
                    }
                }
            });
        }
    }
}
