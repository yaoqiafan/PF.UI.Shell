using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>判断当前环境能不能画液态玻璃，以及控件现在要不要用液态玻璃质感。</summary>
public static class LiquidGlassSupport
{
    private static bool _forceFallback;
    private static bool _shaderFailed;

    static LiquidGlassSupport()
    {
        // 程序刚启动时 Tier 可能还是 0，显卡初始化完才变成真实值；换显卡、更新驱动时也会变
        RenderCapability.TierChanged += (_, _) => Raise();
        // 关闭 Windows 动画、连上或断开远程桌面
        AnimationAssist.Changed += (_, _) => Raise();
        ThemeManager.MaterialChanged += (_, _) => Raise();
        // 显卡载入着色器失败时 WPF 默认抛异常结束程序，订阅后改为退回普通外观。
        // 这个事件不说明是哪个着色器，程序里别的着色器失败也会让玻璃退回
        PixelShader.InvalidPixelShaderEncountered += (_, _) =>
        {
            _shaderFailed = true;
            Raise();
        };
    }

    /// <summary>能否画玻璃的条件或控件质感变了（在 UI 线程上）。静态事件，控件卸载时要退订。</summary>
    public static event EventHandler? Changed;

    /// <summary>控件现在是否按液态玻璃显示：选了 <see cref="UIMaterial.LiquidGlass" />，而且当前环境能画。</summary>
    public static bool IsActive => ThemeManager.Material == UIMaterial.LiquidGlass && FallbackReason == null;

    /// <summary>供 XAML 触发器绑定：<c>{Binding IsActive, Source={x:Static pf:LiquidGlassSupport.State}}</c>。</summary>
    public static LiquidGlassState State { get; } = new();

    /// <summary>
    ///     选中块滑到新一项时用哪种动效，默认每次随机。随时可以改，下一次切换生效；不影响滑块的数值气泡。
    /// </summary>
    public static LiquidMotion Motion { get; set; } = LiquidMotion.Random;

    /// <summary>强制退回，用来预览没有显卡加速时的样子。</summary>
    public static bool ForceFallback
    {
        get => _forceFallback;
        set
        {
            if (_forceFallback == value)
                return;
            _forceFallback = value;
            Raise();
        }
    }

    /// <summary>整个程序不能画玻璃的原因；null 表示可以画。</summary>
    public static string? FallbackReason
    {
        get
        {
            if (_forceFallback)
                return "已手动退回";
            // 远程桌面会让 AnimationAssist.IsEnabled 也变成 false，先判断它才能给出准确原因
            if (AnimationAssist.IsRemoteSession)
                return "正在使用远程桌面";
            if (!AnimationAssist.IsEnabled)
                return "动画已关闭";
            if (RenderCapability.Tier >> 16 < 2)
                return "没有完整的显卡加速";
            if (RenderOptions.ProcessRenderMode == RenderMode.SoftwareOnly)
                return "程序设置为软件渲染";
            if (!RenderCapability.IsPixelShaderVersionSupported(3, 0))
                return "显卡不支持 ps_3_0";
            return _shaderFailed ? "着色器载入失败" : null;
        }
    }

    /// <summary>某个元素上不能画玻璃的原因：除了 <see cref="FallbackReason" />，还看它所在的窗口是不是软件渲染。</summary>
    public static string? GetFallbackReason(Visual visual) =>
        FallbackReason
        ?? ((PresentationSource.FromVisual(visual) as HwndSource)?.CompositionTarget?.RenderMode == RenderMode.SoftwareOnly
            ? "窗口设置为软件渲染"
            : null);

    private static void Raise()
    {
        State.Raise();
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>XAML 绑定用的状态，见 <see cref="State" />。</summary>
    public sealed class LiquidGlassState : INotifyPropertyChanged
    {
        internal LiquidGlassState()
        {
        }

        /// <summary>同 <see cref="LiquidGlassSupport.IsActive" />。</summary>
        public bool IsActive => LiquidGlassSupport.IsActive;

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        internal void Raise() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsActive)));
    }
}
