using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace PF.UI.Views.Controls
{
    /// <summary>
    ///     液态玻璃着色器（Shaders/LiquidGlass.fx，ps_3_0）的包装：把套用元素的画面当作“玻璃背后”，
    ///     画出边缘折射、色散、高光和投影。一般不直接用，由 <see cref="LiquidGlass" /> 设置。
    /// </summary>
    /// <remarks>寄存器编号要与 LiquidGlass.fx 一致。</remarks>
    public sealed class LiquidGlassEffect : ShaderEffect
    {
        private static readonly PixelShader Shader = CreateShader();

        private static PixelShader CreateShader()
        {
            var shader = new PixelShader
            {
                UriSource = new Uri("pack://application:,,,/PF.UI;component/Shaders/LiquidGlass.ps"),
                // ps_3_0 没有软件渲染版本，软件渲染时由 LiquidGlass 退回半透明
                ShaderRenderMode = ShaderRenderMode.HardwareOnly
            };
            shader.Freeze();
            return shader;
        }

        public LiquidGlassEffect()
        {
            PixelShader = Shader;
            DdxUvDdyUvRegisterIndex = 9;

            UpdateShaderValue(BackdropProperty);
            UpdateShaderValue(ElementSizeProperty);
            UpdateShaderValue(PadProperty);
            UpdateShaderValue(RadiusProperty);
            UpdateShaderValue(BezelProperty);
            UpdateShaderValue(RefractionProperty);
            UpdateShaderValue(DispersionProperty);
            UpdateShaderValue(HighlightProperty);
            UpdateShaderValue(ShadowProperty);
            UpdateShaderValue(TintProperty);
        }

        public static readonly DependencyProperty BackdropProperty =
            RegisterPixelShaderSamplerProperty(nameof(Backdrop), typeof(LiquidGlassEffect), 0, SamplingMode.Bilinear);

        /// <summary>玻璃背后的画面，默认就是套用元素自己的画面。</summary>
        public Brush Backdrop
        {
            get => (Brush) GetValue(BackdropProperty);
            set => SetValue(BackdropProperty, value);
        }

        public static readonly DependencyProperty ElementSizeProperty = DependencyProperty.Register(
            nameof(ElementSize), typeof(Size), typeof(LiquidGlassEffect),
            new UIPropertyMetadata(new Size(1, 1), PixelShaderConstantCallback(0)));

        /// <summary>套用元素的大小，包括四周的 <see cref="Pad" />。</summary>
        public Size ElementSize
        {
            get => (Size) GetValue(ElementSizeProperty);
            set => SetValue(ElementSizeProperty, value);
        }

        public static readonly DependencyProperty PadProperty = RegisterConstant(nameof(Pad), 1, 0d);

        /// <summary>玻璃四周多取的宽度。</summary>
        public double Pad
        {
            get => (double) GetValue(PadProperty);
            set => SetValue(PadProperty, value);
        }

        public static readonly DependencyProperty RadiusProperty = RegisterConstant(nameof(Radius), 2, 0d);

        /// <summary>圆角。</summary>
        public double Radius
        {
            get => (double) GetValue(RadiusProperty);
            set => SetValue(RadiusProperty, value);
        }

        public static readonly DependencyProperty BezelProperty = RegisterConstant(nameof(Bezel), 3, 0d);

        /// <summary>边缘弧面的宽度。</summary>
        public double Bezel
        {
            get => (double) GetValue(BezelProperty);
            set => SetValue(BezelProperty, value);
        }

        public static readonly DependencyProperty RefractionProperty = RegisterConstant(nameof(Refraction), 4, 0d);

        /// <summary>最外沿的折射位移。</summary>
        public double Refraction
        {
            get => (double) GetValue(RefractionProperty);
            set => SetValue(RefractionProperty, value);
        }

        public static readonly DependencyProperty DispersionProperty = RegisterConstant(nameof(Dispersion), 5, 0d);

        /// <summary>色散比例。</summary>
        public double Dispersion
        {
            get => (double) GetValue(DispersionProperty);
            set => SetValue(DispersionProperty, value);
        }

        public static readonly DependencyProperty HighlightProperty = RegisterConstant(nameof(Highlight), 6, 0d);

        /// <summary>边缘高光强度。</summary>
        public double Highlight
        {
            get => (double) GetValue(HighlightProperty);
            set => SetValue(HighlightProperty, value);
        }

        public static readonly DependencyProperty ShadowProperty = RegisterConstant(nameof(Shadow), 7, 0d);

        /// <summary>投影强度。</summary>
        public double Shadow
        {
            get => (double) GetValue(ShadowProperty);
            set => SetValue(ShadowProperty, value);
        }

        public static readonly DependencyProperty TintProperty = DependencyProperty.Register(
            nameof(Tint), typeof(Color), typeof(LiquidGlassEffect),
            new UIPropertyMetadata(Colors.Transparent, PixelShaderConstantCallback(8)));

        /// <summary>着色，透明度是着色浓度。</summary>
        public Color Tint
        {
            get => (Color) GetValue(TintProperty);
            set => SetValue(TintProperty, value);
        }

        private static DependencyProperty RegisterConstant(string name, int register, double defaultValue) =>
            DependencyProperty.Register(name, typeof(double), typeof(LiquidGlassEffect),
                new UIPropertyMetadata(defaultValue, PixelShaderConstantCallback(register)));
    }
}
