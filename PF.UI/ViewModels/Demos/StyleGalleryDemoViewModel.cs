using System;
using System.Collections.ObjectModel;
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
    }

    public class StyleGalleryRow
    {
        public string 工位 { get; set; } = "";
        public string 状态 { get; set; } = "";
        public double 节拍 { get; set; }
        public double 良率 { get; set; }
    }
}
