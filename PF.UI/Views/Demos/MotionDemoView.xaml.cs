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

        /// <summary>同一个面板只自动播一次；重播用 EntranceAnimation.Replay。</summary>
        private void OnReplayEntranceClick(object sender, RoutedEventArgs e) => EntranceAnimation.Replay(EntrancePanel);
    }
}
