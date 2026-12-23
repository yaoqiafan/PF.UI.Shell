using System.Windows.Controls;

namespace PF.UI.Views.Demos
{
    /// <summary>演示页（3.0 起每个控件一页），ViewModel 为 SelectorsDemoViewModel。</summary>
    public partial class ComboBoxDemoView : UserControl
    {
        public ComboBoxDemoView()
        {
            InitializeComponent();
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not PF.UI.ViewModels.Demos.SelectorsDemoViewModel vm) return;
            if (sender is ComboBox cb && cb.SelectedItem is string selected)
                vm.LogCommand.Execute($"ComboBox 选中: {selected}");
        }
    }
}
