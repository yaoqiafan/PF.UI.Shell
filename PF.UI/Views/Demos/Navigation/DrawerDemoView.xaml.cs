using System.Windows;
using System.Windows.Controls;
using PF.UI.ViewModels.Demos;

namespace PF.UI.Views.Demos
{
    /// <summary>演示页（3.0 起每个控件一页），ViewModel 为 NavigationDemoViewModel。</summary>
    public partial class DrawerDemoView : UserControl
    {
        public DrawerDemoView()
        {
            InitializeComponent();
        }

        private void CloseLeftDrawer_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is NavigationDemoViewModel vm)
                vm.DrawerLeftOpen = false;
        }
    }
}
