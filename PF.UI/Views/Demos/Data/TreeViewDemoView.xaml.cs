using System.Windows;
using System.Windows.Controls;
using PF.UI.ViewModels.Demos;

namespace PF.UI.Views.Demos
{
    /// <summary>演示页（3.0 起每个控件一页），ViewModel 为 DataDemoViewModel。</summary>
    public partial class TreeViewDemoView : UserControl
    {
        public TreeViewDemoView()
        {
            InitializeComponent();
        }

        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (DataContext is not DataDemoViewModel vm) return;
            if (e.NewValue is TreeNodeItem node)
                vm.LogCommand.Execute($"TreeView 选中: {node.Name}");
        }
    }
}
