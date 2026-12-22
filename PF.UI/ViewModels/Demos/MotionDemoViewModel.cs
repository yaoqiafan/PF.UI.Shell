using System;
using System.Windows;
using PF.UI.Shared.Tools;

namespace PF.UI.ViewModels.Demos
{
    /// <summary>
    ///     概览 &gt; 动效与质感：按《动效与页面质感 实施计划》分批加入，每批一节。
    ///     第 1 批：全库统一的动画开关 AnimationAssist（Windows「动画效果」+ 远程桌面 + 程序强制关闭）。
    /// </summary>
    public class MotionDemoViewModel : DemoViewModelBase
    {
        /// <summary>重新读取开关状态（改了 Windows 设置后点“刷新”）。不订阅静态事件，免得页面实例被一直引用。</summary>
        public Prism.Commands.DelegateCommand RefreshCommand => new(RaiseStatus);

        /// <summary>强制关闭全部动画（AnimationAssist.ForceDisabled），对比“关闭后直接显示终点 / 循环停在静止帧”。</summary>
        public bool ForceDisabled
        {
            get => AnimationAssist.ForceDisabled;
            set
            {
                if (AnimationAssist.ForceDisabled == value) return;
                AnimationAssist.ForceDisabled = value;
                RaisePropertyChanged();
                RaiseStatus();
            }
        }

        public string StatusText =>
            $"AnimationAssist.IsEnabled = {AnimationAssist.IsEnabled}    " +
            $"Windows 动画效果 = {(SystemParameters.ClientAreaAnimation ? "开" : "关")}    " +
            $"远程桌面 = {(AnimationAssist.IsRemoteSession ? "是" : "否")}    " +
            $"ForceDisabled = {AnimationAssist.ForceDisabled}";

        private void RaiseStatus() => RaisePropertyChanged(nameof(StatusText));

        public const string CsAssist = @"// 全库统一的动画开关（PF.UI.Shared.Tools）
bool on = AnimationAssist.IsEnabled;     // = Windows 动画效果打开 && 不在远程桌面 && !ForceDisabled
AnimationAssist.ForceDisabled = true;    // 程序自己关闭全部动画（例如“低性能模式”），运行中切换立即生效
AnimationAssist.Changed += (_, _) => { /* 开关变化（UI 线程） */ };

// XAML：循环动画的触发器加一个条件
// <Condition Binding=""{Binding IsEnabled, Source={x:Static tools:AnimationAssist.State}}"" Value=""True"" />

// 另一个省资源的办法：启动时（任何动画创建之前）把全程序动画限制在 30 帧（PF.UI.Shared.Tools.Helper）
ConfigHelper.Instance.SetTimelineFrameRate(30);";
    }
}
