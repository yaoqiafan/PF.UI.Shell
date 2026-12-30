using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using PF.UI.Shared.Tools;

namespace PF.UI.Views.Controls
{
    /// <summary>判断当前环境能不能画液态玻璃；不能时 <see cref="LiquidGlass" /> 退回半透明底。</summary>
    public static class LiquidGlassSupport
    {
        private static bool _forceFallback;
        private static bool _shaderFailed;

        static LiquidGlassSupport()
        {
            // 程序刚启动时 Tier 可能还是 0，显卡初始化完才变成真实值；换显卡、更新驱动时也会变
            RenderCapability.TierChanged += (_, _) => Changed?.Invoke(null, EventArgs.Empty);
            // 关闭 Windows 动画、连上或断开远程桌面
            AnimationAssist.Changed += (_, _) => Changed?.Invoke(null, EventArgs.Empty);
            // 显卡载入着色器失败时 WPF 默认抛异常结束程序，订阅后改为退回半透明。
            // 这个事件不说明是哪个着色器，程序里别的着色器失败也会让玻璃退回
            PixelShader.InvalidPixelShaderEncountered += (_, _) =>
            {
                _shaderFailed = true;
                Changed?.Invoke(null, EventArgs.Empty);
            };
        }

        /// <summary>能否画玻璃的条件变了（在 UI 线程上）。静态事件，控件卸载时要退订。</summary>
        public static event EventHandler? Changed;

        /// <summary>强制退回半透明，用来预览没有显卡加速时的样子。</summary>
        public static bool ForceFallback
        {
            get => _forceFallback;
            set
            {
                if (_forceFallback == value)
                    return;
                _forceFallback = value;
                Changed?.Invoke(null, EventArgs.Empty);
            }
        }

        /// <summary>不能画玻璃的原因；返回 null 表示可以画。</summary>
        public static string? GetFallbackReason(Visual visual)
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
            if (RenderOptions.ProcessRenderMode == RenderMode.SoftwareOnly
                || (PresentationSource.FromVisual(visual) as HwndSource)?.CompositionTarget?.RenderMode == RenderMode.SoftwareOnly)
                return "程序设置为软件渲染";
            if (!RenderCapability.IsPixelShaderVersionSupported(3, 0))
                return "显卡不支持 ps_3_0";
            return _shaderFailed ? "着色器载入失败" : null;
        }
    }
}
