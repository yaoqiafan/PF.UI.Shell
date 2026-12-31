using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace PF.UI.Controls;

/// <summary>液态玻璃的全局参数：改一处，整个程序里的玻璃一起变，已经显示的立即更新。</summary>
/// <remarks>
///     <para>
///         除 <see cref="Motion" />、<see cref="Duration" /> 和 <see cref="Opacity" /> 外都是倍率：1 是内置样式的效果，0 关闭，2 加倍。
///         各控件大小不同，折射、投影本来就不一样，用倍率能一起调又保持比例；<see cref="LiquidGlass" /> 上单独设的值也会乘上它。
///     </para>
///     <para>
///         可以直接双向绑定：<c>{Binding Path=(pf:LiquidGlassOptions.Refraction)}</c>。
///         不会自己保存，程序启动时按保存的设置赋值一次即可。只在 UI 线程上改。
///     </para>
/// </remarks>
public static class LiquidGlassOptions
{
    private const double MaxScale = 3;

    /// <summary><see cref="Duration" /> 的默认值，各处动画按它折算。</summary>
    private const double DefaultDuration = 320;

    private static LiquidMotion _motion = LiquidMotion.Random;
    private static double _duration = DefaultDuration;
    private static double _opacity = 1;
    private static double _refraction = 1;
    private static double _dispersion = 1;
    private static double _blur = 1;
    private static double _bezelWidth = 1;
    private static double _highlight = 1;
    private static double _shadow = 1;

    /// <summary>某个参数改变后触发，参数名在 PropertyName 里。静态事件，用完要取消订阅；绑定由 WPF 自己处理。</summary>
    public static event EventHandler<PropertyChangedEventArgs>? StaticPropertyChanged;

    /// <summary>选中块滑到新一项的动效，默认每次随机。下一次切换生效；不影响滑块的数值提示。</summary>
    public static LiquidMotion Motion
    {
        get => _motion;
        set => Set(ref _motion, value);
    }

    /// <summary>选中块滑到新一项用多少毫秒，默认 320，范围 0～2000。分页两侧的圆钮和滑块的数值提示按同样的比例变快变慢。</summary>
    public static double Duration
    {
        get => _duration;
        set => Set(ref _duration, Clamp(value, 0, 2000, DefaultDuration));
    }

    /// <summary>
    ///     不透明度，0～1，默认 1：内置样式的效果。越小越透明，水滴的底色和玻璃的着色一起变淡。
    ///     字压在上面时低于 0.6 左右会不好认；水滴里的文字会自动换回看得清的颜色。开关停着时的圆钮始终是实心。
    /// </summary>
    public static double Opacity
    {
        get => _opacity;
        set => Set(ref _opacity, Clamp(value, 0, 1, 1));
    }

    /// <summary>折射强度的倍率，0～3，默认 1。</summary>
    public static double Refraction
    {
        get => _refraction;
        set => Set(ref _refraction, Clamp(value, 0, MaxScale, 1));
    }

    /// <summary>色散（边缘的彩边）的倍率，0～3，默认 1。</summary>
    public static double Dispersion
    {
        get => _dispersion;
        set => Set(ref _dispersion, Clamp(value, 0, MaxScale, 1));
    }

    /// <summary>背景模糊的倍率，0～3，默认 1。只对 <see cref="LiquidGlass" /> 有用，选中块不模糊背后的文字。</summary>
    public static double Blur
    {
        get => _blur;
        set => Set(ref _blur, Clamp(value, 0, MaxScale, 1));
    }

    /// <summary>边缘弧面宽度的倍率，0～3，默认 1；比圆角宽时按圆角算。</summary>
    public static double BezelWidth
    {
        get => _bezelWidth;
        set => Set(ref _bezelWidth, Clamp(value, 0, MaxScale, 1));
    }

    /// <summary>边缘高光的倍率，0～3，默认 1。</summary>
    public static double Highlight
    {
        get => _highlight;
        set => Set(ref _highlight, Clamp(value, 0, MaxScale, 1));
    }

    /// <summary>投影的倍率，0～3，默认 1。</summary>
    public static double Shadow
    {
        get => _shadow;
        set => Set(ref _shadow, Clamp(value, 0, MaxScale, 1));
    }

    /// <summary>全部恢复默认。</summary>
    public static void Reset()
    {
        Motion = LiquidMotion.Random;
        Duration = DefaultDuration;
        Opacity = Refraction = Dispersion = Blur = BezelWidth = Highlight = Shadow = 1;
    }

    /// <summary>把按默认时长设计的动画折算成现在的时长。</summary>
    internal static TimeSpan Scale(double milliseconds) => TimeSpan.FromMilliseconds(milliseconds * _duration / DefaultDuration);

    /// <summary>选中块流动的时长。</summary>
    internal static TimeSpan FlowTime => TimeSpan.FromMilliseconds(_duration);

    /// <summary>按全局不透明度减淡颜色。</summary>
    internal static Color Fade(Color color)
    {
        color.A = (byte) Math.Round(color.A * _opacity);
        return color;
    }

    /// <summary>设置文件可能写坏，NaN 按默认值算。</summary>
    private static double Clamp(double value, double min, double max, double fallback) =>
        double.IsNaN(value) ? fallback : Math.Clamp(value, min, max);

    private static void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (Equals(field, value))
        {
            return;
        }

        field = value;
        StaticPropertyChanged?.Invoke(null, new PropertyChangedEventArgs(name));
    }
}
