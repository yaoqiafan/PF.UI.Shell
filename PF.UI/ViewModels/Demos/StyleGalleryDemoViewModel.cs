using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using PF.UI.Controls;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;
using Prism.Commands;

namespace PF.UI.ViewModels.Demos
{
    /// <summary>
    ///     样式变体与属性补遗：把库里有、其他演示页没出现过的样式变体和属性集中摆出来，
    ///     方便对照样式名挑选，也方便换主题后一眼检查。
    /// </summary>
    public class StyleGalleryDemoViewModel : DemoViewModelBase
    {
        public ObservableCollection<DemoTocItem> TocItems { get; } = new()
        {
            new DemoTocItem { Anchor = "Status",     Title = "状态色变体",   Sub = "Badge · 提示框 · 进度条 · Label" },
            new DemoTocItem { Anchor = "Compact",    Title = "紧凑尺寸",     Sub = "全部 .Small 样式" },
            new DemoTocItem { Anchor = "Inputs",     Title = "输入框变体",   Sub = "Extend · Plus · 卡片式时间段" },
            new DemoTocItem { Anchor = "Containers", Title = "容器与列表",   Sub = "GroupBox · ListBox · Tab · 手风琴" },
            new DemoTocItem { Anchor = "Text",       Title = "文字样式",     Sub = "TextBlock 字号与颜色" },
            new DemoTocItem { Anchor = "Props",      Title = "补遗属性",     Sub = "Flex · 瀑布流 · 分页 · 滚动" },
            new DemoTocItem { Anchor = "DataRules",  Title = "数据源与校验", Sub = "枚举数据源 · 校验规则 · 日期时间编辑器" },
            new DemoTocItem { Anchor = "PopupMaterial", Title = "弹出层材质", Sub = "下拉 · 右键菜单 · ToolTip · Growl 新旧对比" },
            new DemoTocItem { Anchor = "Design52",   Title = "设计样板",     Sub = "色阶 · 圆角 · 焦点 · 滚动条 · Growl · 空状态" },
        };

        private string _lastResult = "这一页列出其他演示页没出现过的样式和属性";
        public string LastResult
        {
            get => _lastResult;
            set => SetProperty(ref _lastResult, value);
        }

        public ObservableCollection<string> Cities { get; } = new() { "上海", "苏州", "无锡", "常州", "南京", "杭州" };

        public ObservableCollection<StyleGalleryRow> Rows { get; } = new()
        {
            new StyleGalleryRow { 工位 = "OP10", 状态 = "运行", 节拍 = 12.4, 良率 = 99.2 },
            new StyleGalleryRow { 工位 = "OP20", 状态 = "待机", 节拍 = 11.8, 良率 = 98.7 },
            new StyleGalleryRow { 工位 = "OP30", 状态 = "报警", 节拍 = 0, 良率 = 97.1 },
            new StyleGalleryRow { 工位 = "OP40", 状态 = "运行", 节拍 = 12.1, 良率 = 99.6 },
            new StyleGalleryRow { 工位 = "OP50", 状态 = "运行", 节拍 = 12.9, 良率 = 98.9 },
        };

        private int _repeatCount;
        public int RepeatCount
        {
            get => _repeatCount;
            set => SetProperty(ref _repeatCount, value);
        }

        public DelegateCommand RepeatCommand => new(() =>
        {
            RepeatCount++;
            LastResult = $"RepeatButtonCustom 触发第 {RepeatCount} 次  ({DateTime.Now:HH:mm:ss})";
        });

        // ─── 7. 数据源与校验 ───────────────────────────────────────────
        private DemoDeviceMode _deviceMode = DemoDeviceMode.Auto;
        public DemoDeviceMode DeviceMode
        {
            get => _deviceMode;
            set
            {
                if (SetProperty(ref _deviceMode, value))
                    LastResult = $"DeviceMode = {value}";
            }
        }

        public string RequiredText { get; set; } = "OP10";
        public string MailText { get; set; } = "ops@example.com";
        public string NumberText { get; set; } = "120";
        public string CodeText { get; set; } = "AB-1234";

        private string _ipText = "192.168.1.10";
        public string IpText
        {
            get => _ipText;
            set => SetProperty(ref _ipText, value);
        }

        public DelegateCommand CheckIpCommand => new(() =>
        {
            var text = IpText?.Trim() ?? "";
            if (!text.IsIp())
            {
                LastResult = $"“{text}” 不是合法的 IP 地址";
                return;
            }
            foreach (IpType type in Enum.GetValues(typeof(IpType)))
            {
                if (text.IsIp(type))
                {
                    LastResult = $"{text} 属于 {type} 类地址";
                    return;
                }
            }
            LastResult = $"{text} 是合法 IP，但不属于 IpType 列出的类别";
        });

        public DemoTimeObject TimeObject { get; } = new();

        // ─── 8. 弹出层材质 ─────────────────────────────────────────────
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

    public enum DemoDeviceMode
    {
        [Description("自动运行")] Auto,
        [Description("手动单步")] Manual,
        [Description("空跑调试")] DryRun,
        [Browsable(false)] [Description("工厂维护（隐藏）")] Factory,
    }

    [DisplayName("时间编辑器演示")]
    public class DemoTimeObject
    {
        [Category("日期与时间")]
        [DisplayName("上次标定日期")]
        [Description("DatePropertyEditor：只选日期")]
        [Editor(typeof(DatePropertyEditor), typeof(PropertyEditorBase))]
        public DateTime CalibrationDate { get; set; } = DateTime.Today.AddDays(-12);

        [Category("日期与时间")]
        [DisplayName("每日自检时间")]
        [Description("TimePropertyEditor：只选时间")]
        [Editor(typeof(TimePropertyEditor), typeof(PropertyEditorBase))]
        public DateTime SelfTestTime { get; set; } = DateTime.Today.AddHours(7.5);

        [Category("日期与时间")]
        [DisplayName("下次保养")]
        [Description("DateTime 类型不加特性时，默认用日期时间编辑器")]
        public DateTime NextMaintenance { get; set; } = DateTime.Today.AddDays(30).AddHours(9);
    }

    public class StyleGalleryRow
    {
        public string 工位 { get; set; } = "";
        public string 状态 { get; set; } = "";
        public double 节拍 { get; set; }
        public double 良率 { get; set; }
    }
}
