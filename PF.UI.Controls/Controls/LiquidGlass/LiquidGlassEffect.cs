using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;

namespace PF.UI.Controls;

/// <summary>
///     液态玻璃着色器（Shaders/LiquidGlass.fx，ps_3_0）的包装：把套用元素的画面当作“玻璃背后”，
///     画出三块圆角矩形平滑合并成的玻璃，带边缘折射、色散、高光和投影。
///     一般不直接用，由 <see cref="LiquidGlass" />、<see cref="LiquidDrop" /> 设置。
/// </summary>
/// <remarks>寄存器编号、每个分量的含义以 LiquidGlass.fx 为准。</remarks>
internal sealed class LiquidGlassEffect : ShaderEffect
{
    private static readonly PixelShader Shader = CreateShader();

    private static PixelShader CreateShader()
    {
        var shader = new PixelShader
        {
            UriSource = new Uri("pack://application:,,,/PF.UI.Controls;component/Shaders/LiquidGlass.ps"),
            // ps_3_0 没有软件渲染版本，软件渲染时由使用方退回普通外观
            ShaderRenderMode = ShaderRenderMode.HardwareOnly
        };
        shader.Freeze();
        return shader;
    }

    /// <summary>
    ///     接上着色器。共享的 PixelShader 是静态的，会强引用每个用着它的效果，进而留住整个页面，
    ///     所以显示时才接上，不显示时必须 <see cref="Detach" />。
    /// </summary>
    public void Attach() => PixelShader = Shader;

    public void Detach() => PixelShader = null;

    public LiquidGlassEffect()
    {
        DdxUvDdyUvRegisterIndex = 9;

        UpdateShaderValue(BackdropProperty);
        UpdateShaderValue(ElementSizeProperty);
        UpdateShaderValue(BoxAProperty);
        UpdateShaderValue(BoxBProperty);
        UpdateShaderValue(BoxCProperty);
        UpdateShaderValue(ShapeProperty);
        UpdateShaderValue(OpticsProperty);
        UpdateShaderValue(FinishProperty);
        UpdateShaderValue(TintProperty);
        UpdateShaderValue(FillTopProperty);
        UpdateShaderValue(FillBottomProperty);
        UpdateShaderValue(InkProperty);
        UpdateShaderValue(InkSourceProperty);
        UpdateShaderValue(BlocksProperty);
    }

    public static readonly DependencyProperty BackdropProperty =
        RegisterPixelShaderSamplerProperty("Backdrop", typeof(LiquidGlassEffect), 0, SamplingMode.Bilinear);

    public static readonly DependencyProperty ElementSizeProperty = Register(nameof(ElementSize), 0, new Size(1, 1));

    /// <summary>套用元素的大小。</summary>
    public Size ElementSize
    {
        get => (Size) GetValue(ElementSizeProperty);
        set => SetValue(ElementSizeProperty, value);
    }

    public static readonly DependencyProperty BoxAProperty = Register(nameof(BoxA), 1, new Point4D());

    /// <summary>圆角矩形 A：中心 X、Y，半宽，半高。</summary>
    public Point4D BoxA
    {
        get => (Point4D) GetValue(BoxAProperty);
        set => SetValue(BoxAProperty, value);
    }

    public static readonly DependencyProperty BoxBProperty = Register(nameof(BoxB), 2, new Point4D());

    /// <summary>圆角矩形 B。只要一块玻璃时与 A 相同。</summary>
    public Point4D BoxB
    {
        get => (Point4D) GetValue(BoxBProperty);
        set => SetValue(BoxBProperty, value);
    }

    public static readonly DependencyProperty BoxCProperty = Register(nameof(BoxC), 10, new Point4D());

    /// <summary>连着 A、B 的脖子，两头总是半圆。没有脖子时放进 A 里面，或缩到 0。</summary>
    public Point4D BoxC
    {
        get => (Point4D) GetValue(BoxCProperty);
        set => SetValue(BoxCProperty, value);
    }

    public static readonly DependencyProperty ShapeProperty = Register(nameof(Shape), 3, new Point4D());

    /// <summary>A 的圆角，B 的圆角，合并范围，边缘弧面宽度。</summary>
    public Point4D Shape
    {
        get => (Point4D) GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    public static readonly DependencyProperty OpticsProperty = Register(nameof(Optics), 4, new Point4D());

    /// <summary>折射位移，色散比例，高光强度，投影强度。</summary>
    public Point4D Optics
    {
        get => (Point4D) GetValue(OpticsProperty);
        set => SetValue(OpticsProperty, value);
    }

    public static readonly DependencyProperty FinishProperty = Register(nameof(Finish), 5, new Point4D(20, 4, 1, 0));

    /// <summary>投影淡出范围，投影下移，饱和度，外沿描暗强度。</summary>
    public Point4D Finish
    {
        get => (Point4D) GetValue(FinishProperty);
        set => SetValue(FinishProperty, value);
    }

    public static readonly DependencyProperty TintProperty = Register(nameof(Tint), 6, Colors.Transparent);

    /// <summary>盖在背景上的着色，透明度是浓度。</summary>
    public Color Tint
    {
        get => (Color) GetValue(TintProperty);
        set => SetValue(TintProperty, value);
    }

    public static readonly DependencyProperty FillTopProperty = Register(nameof(FillTop), 7, Colors.White);

    /// <summary>垫在背景下面的底色，上缘；背景透明的地方露出来。</summary>
    public Color FillTop
    {
        get => (Color) GetValue(FillTopProperty);
        set => SetValue(FillTopProperty, value);
    }

    public static readonly DependencyProperty FillBottomProperty = Register(nameof(FillBottom), 8, Colors.White);

    /// <summary>垫在背景下面的底色，下缘。</summary>
    public Color FillBottom
    {
        get => (Color) GetValue(FillBottomProperty);
        set => SetValue(FillBottomProperty, value);
    }

    public static readonly DependencyProperty InkProperty = Register(nameof(Ink), 11, Colors.Transparent);

    /// <summary>玻璃里的文字换成这个颜色，透明度是程度，0 不换。</summary>
    public Color Ink
    {
        get => (Color) GetValue(InkProperty);
        set => SetValue(InkProperty, value);
    }

    public static readonly DependencyProperty InkSourceProperty = Register(nameof(InkSource), 12, Colors.Black);

    /// <summary>文字原来的颜色，只换和它接近的像素。</summary>
    public Color InkSource
    {
        get => (Color) GetValue(InkSourceProperty);
        set => SetValue(InkSourceProperty, value);
    }

    public static readonly DependencyProperty BlocksProperty = Register(nameof(Blocks), 13, 1.0);

    /// <summary>1 = 只有 A 一块，不算 B、C；3 = 三块合并。</summary>
    public double Blocks
    {
        get => (double) GetValue(BlocksProperty);
        set => SetValue(BlocksProperty, value);
    }

    private static DependencyProperty Register<T>(string name, int register, T defaultValue) =>
        DependencyProperty.Register(name, typeof(T), typeof(LiquidGlassEffect),
            new UIPropertyMetadata(defaultValue, PixelShaderConstantCallback(register)));
}
