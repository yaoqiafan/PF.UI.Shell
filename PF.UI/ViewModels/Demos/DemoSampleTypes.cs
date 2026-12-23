using System;
using System.ComponentModel;
using PF.UI.Controls;

namespace PF.UI.ViewModels.Demos
{
    // 演示页共用的示例数据类型（原来写在样式变体页的 ViewModel 里，3.0 拆页后多页共用）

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
