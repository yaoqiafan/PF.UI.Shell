using System;
using System.Windows;
using System.Windows.Media;

namespace PF.UI.Shared.Tools;

/// <summary>
///     换品牌主色时叠在色板后面的一份字典，只含与主色有关的颜色和画刷，由当前色板算出来。
///     <para>
///         浅底、悬停、选中这些颜色换成新主色的色相，但亮度与原来相同，所以上面文字的对比度不变；
///         压文字的主色底另外保证文字看得清。
///     </para>
/// </summary>
internal sealed class AccentPalette : ResourceDictionary
{
    private static readonly Color DarkText = Color.FromRgb(0x16, 0x1A, 0x18);

    private static readonly string[] ColorKeys =
    {
        "LightPrimaryColor", "PrimaryColor", "DarkPrimaryColor", "DeepDarkPrimaryColor", "SecondaryTitleColor",
        "AccentColor", "DarkAccentColor", "FocusColor", "AccentTextColor", "PrimaryTintColor", "OnPrimaryColor", "PrimaryFillTextColor",
        "MenuActiveTopColor", "MenuActiveBottomColor", "MenuItemActiveTopColor", "MenuItemActiveBottomColor",
        "RowActiveTopColor", "RowActiveBottomColor", "RowActiveStrokeColor", "RowBarColor",
        "ItemActiveTopColor", "ItemActiveBottomColor", "ItemActiveVividTopColor", "ItemActiveVividBottomColor",
        "ItemActiveTextColor", "ItemActiveStrokeColor", "ItemBarColor", "TabLineColor"
    };

    // 画刷里的颜色全部来自上面的键；四份色板的键相同（tools/generate-palette.py 保证）
    private static readonly string[] BrushKeys =
    {
        "LightPrimaryBrush", "DeepDarkPrimaryBrush", "PrimaryBrush", "LightLightPrimaryBrush", "NomalPrimaryBrush",
        "DarkPrimaryBrush", "TitleBrush", "AccentBrush", "DarkAccentBrush", "FocusBrush", "PrimarySolidBrush",
        "AccentTextBrush", "PrimaryTintBrush", "OnPrimaryBrush", "PrimaryFillTextBrush",
        "MenuActiveBrush", "MenuItemActiveBrush", "RowActiveBrush", "RowActiveStrokeBrush", "RowBarBrush",
        "ItemActiveBrush", "ItemActiveVividBrush", "ItemActiveTextBrush", "ItemActiveStrokeBrush", "ItemBarBrush", "TabLineBrush"
    };

    private readonly Color _oldPrimary;
    private readonly Color _oldFill;
    private readonly Color _primary;
    private readonly Color _fill;
    private readonly Color _onFill;
    private readonly double _hue;
    private readonly double _saturation;

    public AccentPalette(ResourceDictionary palette, Color accent, bool dark)
    {
        Accent = accent;
        _oldPrimary = (Color) palette["PrimaryColor"];
        _oldFill = (Color) palette["DarkPrimaryColor"];
        var oldOnFill = (Color) palette["OnPrimaryColor"];
        var surface = (Color) palette["Surface1Color"];

        // 线条、图标、勾选用的主色：太接近底色时调到看得出来
        _primary = EnsureContrast(accent, surface, dark ? 3 : 2, dark);
        (_hue, _saturation, _) = ToHsl(accent);

        if (Contrast(Colors.White, accent) < 2.2)
        {
            // 黄、浅青这类很亮的主色加深到能压白字会变成土黄，改用深色字
            _fill = _primary;
            _onFill = DarkText;
        }
        else
        {
            _fill = EnsureContrast(accent, Colors.White, 4.5, false);
            // 深色主题下的藏青等：按钮底不能与背景混在一起，提亮后白字仍够清楚
            if (dark)
            {
                _fill = EnsureContrast(_fill, surface, 2, true);
            }

            _onFill = Colors.White;
        }

        foreach (var key in ColorKeys)
        {
            if (palette[key] is Color color)
            {
                this[key] = Map(key, color, oldOnFill, palette);
            }
        }

        foreach (var key in BrushKeys)
        {
            if (palette[key] is not Brush brush)
            {
                continue;
            }

            var copy = brush.Clone();
            if (copy is SolidColorBrush solid)
            {
                solid.Color = Map(key, solid.Color, oldOnFill, palette);
            }
            else if (copy is GradientBrush gradient)
            {
                foreach (var stop in gradient.GradientStops)
                {
                    stop.Color = Map(key, stop.Color, oldOnFill, palette);
                }
            }

            copy.Freeze();
            this[key] = copy;
        }
    }

    public Color Accent { get; }

    private Color Map(string key, Color color, Color oldOnFill, ResourceDictionary palette)
    {
        if (key.StartsWith("OnPrimary", StringComparison.Ordinal))
        {
            return _onFill;
        }

        if (key.StartsWith("PrimaryFillText", StringComparison.Ordinal))
        {
            return Contrast(color, _primary) >= 4.5 || Contrast(color, _primary) >= Contrast(color, _oldPrimary)
                ? color
                : Contrast(Colors.White, _primary) >= 4.5 ? Colors.White : Colors.Black;     // 两者总有一个够 4.5
        }

        if (key.StartsWith("ItemActiveText", StringComparison.Ordinal))
        {
            // 选中底就是主色底时（扁平）才跟着变，浅底上的正文色不动
            return color == oldOnFill && palette["ItemActiveBottomColor"] is Color bottom && bottom == _oldFill ? _onFill : color;
        }

        // 焦点框、强调文字要在底色上看得清，按原来的亮度换色相，不直接用主色
        if (!key.StartsWith("Focus", StringComparison.Ordinal) && !key.StartsWith("AccentText", StringComparison.Ordinal))
        {
            if (SameRgb(color, _oldPrimary))
            {
                return Color.FromArgb(color.A, _primary.R, _primary.G, _primary.B);
            }

            if (SameRgb(color, _oldFill))
            {
                return Color.FromArgb(color.A, _fill.R, _fill.G, _fill.B);
            }
        }

        var (hue, saturation, _) = ToHsl(color);
        if (color.A == 0 || hue is < 140 or > 185 || saturation < 0.08)
        {
            return color;       // 这一格在这份色板里是中性色或透明，与主色无关
        }

        return WithLuminance(_hue, Math.Min(1, saturation * _saturation), Luminance(color), color.A);
    }

    private static bool SameRgb(Color a, Color b) => a.R == b.R && a.G == b.G && a.B == b.B;

    /// <summary>对比度不够时逐步加深或提亮，色相不变。</summary>
    private static Color EnsureContrast(Color color, Color against, double ratio, bool lighten)
    {
        var (hue, saturation, lightness) = ToHsl(color);
        while (Contrast(color, against) < ratio && (lighten ? lightness < 1 : lightness > 0))
        {
            lightness = Math.Max(0, Math.Min(1, lightness + (lighten ? 0.005 : -0.005)));
            color = FromHsl(hue, saturation, lightness, color.A);
        }

        return color;
    }

    private static Color WithLuminance(double hue, double saturation, double luminance, byte alpha)
    {
        double low = 0, high = 1;
        for (var i = 0; i < 20; i++)
        {
            var middle = (low + high) / 2;
            if (Luminance(FromHsl(hue, saturation, middle, alpha)) < luminance)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return FromHsl(hue, saturation, high, alpha);
    }

    private static double Contrast(Color a, Color b)
    {
        double x = Luminance(a), y = Luminance(b);
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    /// <summary>WCAG 相对亮度。</summary>
    private static double Luminance(Color color)
    {
        static double Linear(byte value)
        {
            var c = value / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
    }

    private static (double hue, double saturation, double lightness) ToHsl(Color color)
    {
        double r = color.R / 255.0, g = color.G / 255.0, b = color.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), delta = max - min;
        var lightness = (max + min) / 2;
        if (delta < 1e-6)
        {
            return (0, 0, lightness);
        }

        var hue = max == r ? (g - b) / delta : max == g ? (b - r) / delta + 2 : (r - g) / delta + 4;
        return ((hue * 60 + 360) % 360, delta / (1 - Math.Abs(2 * lightness - 1)), lightness);
    }

    private static Color FromHsl(double hue, double saturation, double lightness, byte alpha)
    {
        var a = saturation * Math.Min(lightness, 1 - lightness);

        byte Channel(double n)
        {
            var k = (n + hue / 30) % 12;
            return (byte) Math.Round(255 * (lightness - a * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1))));
        }

        return Color.FromArgb(alpha, Channel(0), Channel(8), Channel(4));
    }
}