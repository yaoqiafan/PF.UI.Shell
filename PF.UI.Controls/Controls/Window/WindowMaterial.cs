using System;
using System.Runtime.InteropServices;
using System.Windows.Media;
using Microsoft.Win32;
using PF.UI.Shared.Tools.Interop;

namespace PF.UI.Controls
{
    /// <summary>
    ///     半透明材质能力检测与系统模糊（Win10 亚克力）设置。
    ///     模糊都由系统合成器完成，不用 WPF 的 BlurEffect，所以对 WPF 渲染线程几乎没有额外开销。
    /// </summary>
    public static class WindowMaterial
    {
        private static readonly Version OsVersion = Environment.OSVersion.Version;

        /// <summary>当前系统的真实版本号（.NET 5 起不需要清单声明，Win10 / Win11 都是 10.0.build）。</summary>
        public static Version OSVersion => OsVersion;

        /// <summary>Win11（build 22000 起）。</summary>
        public static bool IsWindows11 => OsVersion.Major >= 10 && OsVersion.Build >= 22000;

        /// <summary>
        ///     系统说明，供界面或日志显示，例如“Windows 10 IoT Enterprise LTSC 21H2（build 19044）”。
        ///     版本名、显示版本从注册表读，读不到时只给 Windows 10 / 11 和 build 号。
        ///     注册表里 Win11 的 ProductName 仍写着 Windows 10，这里按 build 号改正。
        /// </summary>
        public static string OSDescription
        {
            get
            {
                string product = null, display = null;
                try
                {
                    using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
                    product = key?.GetValue("ProductName") as string;
                    display = key?.GetValue("DisplayVersion") as string ?? key?.GetValue("ReleaseId") as string;
                }
                catch
                {
                    // 读不到就只显示版本号
                }

                var name = IsWindows11 ? "Windows 11" : OsVersion.Major >= 10 ? "Windows 10" : $"Windows {OsVersion.Major}.{OsVersion.Minor}";
                if (!string.IsNullOrWhiteSpace(product))
                {
                    name = IsWindows11 ? product.Replace("Windows 10", "Windows 11") : product;
                }

                return string.IsNullOrWhiteSpace(display)
                    ? $"{name}（build {OsVersion.Build}）"
                    : $"{name} {display}（build {OsVersion.Build}）";
            }
        }

        /// <summary>Win11 22H2（build 22621）起：系统背景材质 Mica / Acrylic，带系统圆角和阴影。</summary>
        public static bool SupportsSystemBackdrop => OsVersion.Major >= 10 && OsVersion.Build >= 22621;

        /// <summary>Win10 1809（build 17763）起：窗口合成属性的亚克力模糊（方角）。</summary>
        public static bool SupportsAccentAcrylic => OsVersion.Major >= 10 && OsVersion.Build >= 17763;

        /// <summary>Windows 设置里“透明效果”是否打开（读不到时按打开处理）。</summary>
        public static bool IsTransparencyEffectsEnabled
        {
            get
            {
                try
                {
                    using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                    return key?.GetValue("EnableTransparency") is not int value || value != 0;
                }
                catch
                {
                    return true;
                }
            }
        }

        /// <summary>是否在远程桌面会话中（远程桌面下系统不做模糊）。</summary>
        public static bool IsRemoteSession => InteropMethods.GetSystemMetrics(InteropValues.SM.REMOTESESSION) != 0;

        /// <summary>WPF 是否在用显卡渲染（软件渲染时不开材质）。</summary>
        public static bool IsHardwareRendering => RenderCapability.Tier >> 16 >= 1;

        /// <summary>
        ///     当前能否用半透明材质：系统支持、透明效果打开、不是远程桌面、显卡渲染。
        ///     不满足时 pf:Window 和启动屏自动回到实底。
        /// </summary>
        public static bool IsTranslucencyAvailable =>
            (SupportsSystemBackdrop || SupportsAccentAcrylic)
            && IsTransparencyEffectsEnabled
            && !IsRemoteSession
            && IsHardwareRendering;

        /// <summary>按透明度生成材质的着色（主题背景色 + 透明度），保证上面的文字看得清。</summary>
        public static Color GetTintColor(Color background, double opacity)
        {
            opacity = Math.Max(0, Math.Min(1, opacity));
            return Color.FromArgb((byte) Math.Round(opacity * 255), background.R, background.G, background.B);
        }

        /// <summary>
        ///     设置 Win10 系统模糊。state 为 ACCENT_ENABLE_ACRYLICBLURBEHIND / ACCENT_ENABLE_BLURBEHIND / ACCENT_DISABLED。
        ///     tint 为着色，透明度即着色强度。
        /// </summary>
        internal static void SetAccent(IntPtr hwnd, InteropValues.ACCENTSTATE state, Color tint)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            // 亚克力着色透明度过低时系统会画成近乎全透明，留一点底色
            var alpha = state == InteropValues.ACCENTSTATE.ACCENT_ENABLE_ACRYLICBLURBEHIND ? Math.Max(tint.A, (byte) 0x10) : tint.A;

            var policy = new InteropValues.ACCENTPOLICY
            {
                AccentState = state,
                AccentFlags = 2,
                // AABBGGRR
                GradientColor = ((uint) alpha << 24) | ((uint) tint.B << 16) | ((uint) tint.G << 8) | tint.R
            };

            var size = Marshal.SizeOf(policy);
            var ptr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(policy, ptr, false);
                var data = new InteropValues.WINCOMPATTRDATA
                {
                    Attribute = InteropValues.WINDOWCOMPOSITIONATTRIB.WCA_ACCENT_POLICY,
                    DataSize = size,
                    Data = ptr
                };
                InteropMethods.Gdip.SetWindowCompositionAttribute(hwnd, ref data);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }
    }
}
