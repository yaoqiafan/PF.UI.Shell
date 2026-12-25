using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace PF.UI.Shared.Tools;

/// <summary>
///     全库统一的动画开关。<see cref="IsEnabled" /> = Windows「动画效果」打开 且 不在远程桌面 且 程序没有设 <see cref="ForceDisabled" />。
///     <para>
///         关闭时：切页、对话框、通知、焦点效果、启动屏等一次性动画直接显示终点；不确定进度条、加载圈、波浪进度、
///         Badge 扩散、跑马灯、路径动画等循环动画停在静止帧；水波纹不播放，按钮按住时内容变淡。悬停变色这类 0.1～0.2 秒的短过渡不受影响。
///     </para>
///     <para>
///         运行中切换（改 Windows 设置、远程桌面连上 / 断开、改 ForceDisabled）会立即生效，触发 <see cref="Changed" />。
///         XAML 里绑定用 <c>{Binding IsEnabled, Source={x:Static tools:AnimationAssist.State}}</c>。
///     </para>
///     <para>
///         另一个省资源的办法是限制全程序动画帧率：启动时调用 <c>ConfigHelper.Instance.SetTimelineFrameRate(30)</c>，
///         只能在任何动画创建之前调用一次。
///     </para>
/// </summary>
public static class AnimationAssist
{
    private const int SmRemoteSession = 0x1000;

    private static bool _forceDisabled;

    private static bool _lastEnabled;

    static AnimationAssist()
    {
        _lastEnabled = Compute();
        SystemParameters.StaticPropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SystemParameters.ClientAreaAnimation))
            {
                Refresh();
            }
        };

        try
        {
            // 远程桌面连上 / 断开、切回本机控制台
            SystemEvents.SessionSwitch += (_, _) => Refresh();
        }
        catch
        {
            // 没有消息循环的宿主（服务、测试）拿不到会话事件，只是不能自动刷新
        }
    }

    /// <summary>当前是否播放动画。</summary>
    public static bool IsEnabled => _lastEnabled;

    /// <summary>当前是远程桌面会话。</summary>
    public static bool IsRemoteSession => GetSystemMetrics(SmRemoteSession) != 0;

    /// <summary>程序自己关闭动画（例如设置页的“低性能模式”），默认 false。关的是循环动画、一次性动画和水波纹，悬停变色等短过渡保留。</summary>
    public static bool ForceDisabled
    {
        get => _forceDisabled;
        set
        {
            _forceDisabled = value;
            Refresh();
        }
    }

    /// <summary>供 XAML 绑定的实例（INotifyPropertyChanged）。</summary>
    public static AnimationState State { get; } = new();

    /// <summary><see cref="IsEnabled" /> 变化时触发（在 UI 线程上）。</summary>
    public static event EventHandler? Changed;

    /// <summary>重新判断开关；系统设置变化时会自动调用，一般不需要手动调。</summary>
    public static void Refresh()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(new Action(Refresh), DispatcherPriority.Background);
            return;
        }

        var enabled = Compute();
        if (enabled == _lastEnabled)
        {
            return;
        }

        _lastEnabled = enabled;
        State.Raise();
        Changed?.Invoke(null, EventArgs.Empty);
    }

    private static bool Compute() => !_forceDisabled && SystemParameters.ClientAreaAnimation && !IsRemoteSession;

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    /// <summary>XAML 绑定用：<c>{Binding IsEnabled, Source={x:Static tools:AnimationAssist.State}}</c>。</summary>
    public sealed class AnimationState : INotifyPropertyChanged
    {
        internal AnimationState()
        {
        }

        /// <summary>同 <see cref="AnimationAssist.IsEnabled" />。</summary>
        public bool IsEnabled => AnimationAssist.IsEnabled;

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        internal void Raise() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEnabled)));
    }
}
