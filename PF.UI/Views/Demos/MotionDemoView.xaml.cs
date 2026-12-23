using System.Windows;
using System.Windows.Controls;
using PF.UI.Controls;

namespace PF.UI.Views.Demos
{
    public partial class MotionDemoView : UserControl
    {
        public MotionDemoView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 同一个面板只自动播一次；重播用 EntranceAnimation.Replay。
        /// 第 3 节在 DeferredContent 的模板里，模板里的 x:Name 不生成字段，用按钮所在的名称范围查找。
        /// </summary>
        private void OnReplayEntranceClick(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.FindName("EntrancePanel") is Panel panel)
            {
                EntranceAnimation.Replay(panel);
            }
        }
    }
}
