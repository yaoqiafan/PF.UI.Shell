using System.Windows;
using System.Windows.Controls;
using PF.UI.ViewModels.Demos;

namespace PF.UI.Views.Demos
{
    /// <summary>演示页（3.0 起每个控件一页），ViewModel 为 DataDemoViewModel。</summary>
    public partial class DataGridDemoView : UserControl
    {
        public DataGridDemoView()
        {
            InitializeComponent();
        }

        private void DataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not DataDemoViewModel vm) return;
            if (sender is DataGrid dg && dg.SelectedItem is ProductItem p)
                vm.LogCommand.Execute($"DataGrid 选中: {p.Name} — ¥{p.Price:N0}");
        }

        private void DataGrid_Editable_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (DataContext is not DataDemoViewModel vm) return;
            if (e.EditAction == DataGridEditAction.Commit && e.Row.Item is EditableDeviceItem item)
                vm.LogCommand.Execute($"编辑: {item.Name} [{e.Column.Header}]");
        }
    }
}
