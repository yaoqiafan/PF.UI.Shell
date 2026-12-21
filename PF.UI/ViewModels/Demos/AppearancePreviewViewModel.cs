using System.Collections.ObjectModel;

namespace PF.UI.ViewModels.Demos
{
    /// <summary>
    ///     第三批“外观样板”页：左边是控件库现在的默认外观，右边是拟采用的新外观（Preview.* 样式）。
    ///     新外观确认后搬进 PF.UI.Resources 的默认样式，本页随之删掉。
    /// </summary>
    public class AppearancePreviewViewModel : DemoViewModelBase
    {
        public ObservableCollection<ProductItem> Products { get; } = new()
        {
            new ProductItem(1, "PLC 控制器", "硬件", 4880m, true),
            new ProductItem(2, "伺服驱动器", "硬件", 3200m, true),
            new ProductItem(3, "触摸屏 HMI", "硬件", 6500m, false),
            new ProductItem(4, "传感器套件", "配件", 980m, true),
            new ProductItem(5, "工业相机", "视觉", 12800m, true),
            new ProductItem(6, "SCADA 软件", "软件", 28000m, false),
            new ProductItem(7, "气动夹爪", "执行", 2100m, true),
            new ProductItem(8, "导轨滑块", "机械", 560m, true),
            new ProductItem(9, "光电开关", "配件", 120m, true),
            new ProductItem(10, "步进电机", "执行", 860m, false),
        };

        public DemoPropertyObject OldObject { get; } = new();

        public DemoPropertyObject NewObject { get; } = new();
    }
}
