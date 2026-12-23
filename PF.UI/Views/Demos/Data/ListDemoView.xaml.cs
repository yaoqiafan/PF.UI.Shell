using System.Windows;
using System.Windows.Controls;
using PF.UI.ViewModels.Demos;

namespace PF.UI.Views.Demos
{
    /// <summary>演示页（3.0 起每个控件一页），ViewModel 为 DataDemoViewModel。</summary>
    public partial class ListDemoView : UserControl
    {
        public ListDemoView()
        {
            InitializeComponent();
        }

        private void ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not DataDemoViewModel vm) return;
            if (sender is ListBox lb && lb.SelectedItem is string s)
                vm.LogCommand.Execute($"ListBox 选中: {s}");
        }

        private void ListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not DataDemoViewModel vm) return;
            if (sender is ListView lv && lv.SelectedItem is ProductItem p)
                vm.LogCommand.Execute($"ListView 选中: {p.Name}");
        }

        private void ListView_Plain_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not DataDemoViewModel vm) return;
            if (sender is ListView lv && lv.SelectedItem is string s)
                vm.LogCommand.Execute($"ListView (纯列表) 选中: {s}");
        }
    }
}
