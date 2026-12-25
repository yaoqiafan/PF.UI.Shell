#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
生成色板画刷：把 PF.UI.Resources/Colors/Color/Color*.xaml 里的颜色值写死进 PF.UI.Resources/Colors/ 下同名色板的画刷里（可冻结）。
共四份：微浮雕风格 Default（浅）/ Dark（深），扁平风格 FlatDefault（浅）/ FlatDark（深）。

为什么要写死：画刷若用 {DynamicResource XxxColor} 引用颜色，换掉色板字典后画刷不会重新取值，
主题切换只能整体重载 Themes/Default.xaml（慢）。画刷本身放进色板字典、颜色写死后，
切换主题只需替换色板字典（ThemeManager.ApplyTheme），样式里的 {DynamicResource XxxBrush} 原地更新。

用法：改了颜色或下方 BRUSHES 后，在仓库根目录运行
    python tools/generate-palette.py
四份色板的画刷键由同一份 BRUSHES 生成，保证一一对应；缺颜色键会直接报错。
"""
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
COLORS = ROOT / "PF.UI.Resources" / "Colors"

# (画刷键, 类型, 参数)
#   S: 纯色，参数为颜色键
#   G: 线性渐变，参数为 (StartPoint, EndPoint, [(Offset, 颜色键), ...])
#   I: 顶部内阴影，参数为 (顶边颜色键, 其余颜色键)；用绝对坐标，阴影固定 6 px，与控件高度无关
#   E: 单边强调的 1 px 边框，参数为 (Top 或 Bottom, 这条边的颜色键, 其余边的颜色键)；用绝对坐标，与控件高度无关
H = ("0,0", "1,0")   # 水平
V = ("0,1", "0,0")   # 自下而上
BRUSHES = [
    ("LightPrimaryBrush", "S", "LightPrimaryColor"),
    ("DeepDarkPrimaryBrush", "S", "DeepDarkPrimaryColor"),
    # 3.0 起 6 个状态与标题画刷改纯色（键名不变）；渐变只剩 LightLightPrimaryBrush（库里没有引用）
    ("PrimaryBrush", "S", "PrimaryColor"),
    ("LightLightPrimaryBrush", "G", (*H, [("0", "LightPrimaryColor"), ("1", "PrimaryColor")])),
    ("NomalPrimaryBrush", "S", "PrimaryColor"),
    ("DarkPrimaryBrush", "S", "DarkPrimaryColor"),
    ("PrimaryTextBrush", "S", "PrimaryTextColor"),
    ("SecondaryTextBrush", "S", "SecondaryTextColor"),
    ("ThirdlyTextBrush", "S", "ThirdlyTextColor"),
    ("ReverseTextBrush", "S", "ReverseTextColor"),
    ("TextIconBrush", "S", "TextIconColor"),
    ("BorderBrush", "S", "BorderColor"),
    ("SecondaryBorderBrush", "S", "SecondaryBorderColor"),
    ("BackgroundBrush", "S", "BackgroundColor"),
    ("RegionBrush", "S", "RegionColor"),
    ("SecondaryRegionBrush", "S", "SecondaryRegionColor"),
    ("ThirdlyRegionBrush", "S", "ThirdlyRegionColor"),
    # 标题画刷用作分页、按钮组选中底色和日历标题底，上面是白字，所以用深一档的主色
    ("TitleBrush", "S", "DarkPrimaryColor"),
    ("DefaultBrush", "S", "DefaultColor"),
    ("DarkDefaultBrush", "S", "DarkDefaultColor"),
    ("LightDangerBrush", "S", "LightDangerColor"),
    ("DangerBrush", "S", "DangerColor"),
    ("DarkDangerBrush", "S", "DarkDangerColor"),
    ("LightWarningBrush", "S", "LightWarningColor"),
    ("WarningBrush", "S", "WarningColor"),
    ("DarkWarningBrush", "S", "DarkWarningColor"),
    ("LightInfoBrush", "S", "LightInfoColor"),
    ("InfoBrush", "S", "InfoColor"),
    ("DarkInfoBrush", "S", "DarkInfoColor"),
    ("LightSuccessBrush", "S", "LightSuccessColor"),
    ("NomalSuccessBrush", "S", "SuccessColor"),
    ("SuccessBrush", "S", "SuccessColor"),
    ("DarkSuccessBrush", "S", "DarkSuccessColor"),
    ("AccentBrush", "S", "AccentColor"),
    ("DarkAccentBrush", "S", "DarkAccentColor"),
    ("DarkMaskBrush", "S", "DarkMaskColor"),
    ("DarkOpacityBrush", "S", "DarkOpacityColor"),
    # ── 1.3 起新增（不改变现有键的含义）──
    ("Surface0Brush", "S", "Surface0Color"),
    ("Surface1Brush", "S", "Surface1Color"),
    ("Surface2Brush", "S", "Surface2Color"),
    ("Surface3Brush", "S", "Surface3Color"),
    ("OnPrimaryBrush", "S", "OnPrimaryColor"),
    ("OnDangerBrush", "S", "OnDangerColor"),
    ("OnWarningBrush", "S", "OnWarningColor"),
    ("OnInfoBrush", "S", "OnInfoColor"),
    ("OnSuccessBrush", "S", "OnSuccessColor"),
    ("FocusBrush", "S", "FocusColor"),
    # 纯色填充（渐变画刷 PrimaryBrush、DangerBrush 等保持不变，新样式用纯色）
    ("PrimarySolidBrush", "S", "PrimaryColor"),
    ("SuccessSolidBrush", "S", "SuccessColor"),
    ("InfoSolidBrush", "S", "InfoColor"),
    ("WarningSolidBrush", "S", "WarningColor"),
    ("DangerSolidBrush", "S", "DangerColor"),
    # ── 3.0 起新增 ──
    ("BorderStrongBrush", "S", "BorderStrongColor"),
    ("AccentTextBrush", "S", "AccentTextColor"),
    ("WarningTextBrush", "S", "WarningTextColor"),
    ("DangerTextBrush", "S", "DangerTextColor"),
    ("InfoTextBrush", "S", "InfoTextColor"),
    ("SuccessTextBrush", "S", "SuccessTextColor"),
    ("TitleButtonHoverBrush", "S", "TitleButtonHoverColor"),
    ("CloseButtonHoverBrush", "S", "CloseButtonHoverColor"),
    ("FloatingTintBrush", "S", "FloatingTintColor"),
    ("FloatingHighlightBrush", "S", "FloatingHighlightColor"),
    ("FloatingScrimBrush", "S", "FloatingScrimColor"),
    ("FloatingSurfaceBrush", "S", "FloatingSurfaceColor"),
    ("PrimaryTintBrush", "S", "PrimaryTintColor"),
    ("SuccessTintBrush", "S", "SuccessTintColor"),
    ("InfoTintBrush", "S", "InfoTintColor"),
    ("WarningTintBrush", "S", "WarningTintColor"),
    ("DangerTintBrush", "S", "DangerTintColor"),
    ("ControlElevationBorderBrush", "S", "ControlElevationBorderColor"),
    # 输入框边框：三边默认色，底边 1 px 用强边框色；浮层边框：顶边 1 px 提亮
    ("InputBorderBrush", "E", ("Bottom", "BorderStrongColor", "BorderColor")),
    ("FloatingBorderBrush", "E", ("Top", "FloatingBorderTopColor", "FloatingBorderColor")),
    # ── 3.1 起新增：侧边菜单的微立体效果 ──
    ("MenuCardBrush", "G", ("0,0", "0,1", [("0", "MenuCardTopColor"), ("1", "MenuCardBottomColor")])),
    ("MenuActiveBrush", "G", ("0,0", "0,1", [("0", "MenuActiveTopColor"), ("1", "MenuActiveBottomColor")])),
    ("MenuItemActiveBrush", "G", ("0,0", "0,1", [("0", "MenuItemActiveTopColor"), ("1", "MenuItemActiveBottomColor")])),
    ("EmbossHighlightBrush", "S", "EmbossHighlightColor"),
    ("EmbossShadowBrush", "S", "EmbossShadowColor"),
    # 3.3：半透明的影子直接写进颜色，不再用 Opacity / OpacityMask（每个都要多开一个离屏图层）
    ("EmbossShadowSoftBrush", "S", "EmbossShadowSoftColor"),
    ("EmbossShadowFadeBrush", "G", ("0,0", "0,1", [("0", "EmbossShadowFadeColor"), ("1", "~EmbossShadowFadeColor")])),
    # ── 3.2 起新增：表格 ──
    ("TableHeaderBrush", "G", ("0,0", "0,1", [("0", "TableHeaderTopColor"), ("1", "TableHeaderBottomColor")])),
    ("RowBrush", "G", ("0,0", "0,1", [("0", "RowTopColor"), ("1", "RowBottomColor")])),
    ("RowStrokeBrush", "S", "RowStrokeColor"),
    ("RowGridLineBrush", "S", "RowGridLineColor"),
    ("RowHoverBrush", "G", ("0,0", "0,1", [("0", "RowHoverTopColor"), ("1", "RowHoverBottomColor")])),
    ("RowActiveBrush", "G", ("0,0", "0,1", [("0", "RowActiveTopColor"), ("1", "RowActiveBottomColor")])),
    ("RowActiveStrokeBrush", "S", "RowActiveStrokeColor"),
    ("RowBarBrush", "S", "RowBarColor"),
    # 列表、树、下拉项
    ("ItemBrush", "G", ("0,0", "0,1", [("0", "ItemTopColor"), ("1", "ItemBottomColor")])),
    ("ItemHoverBrush", "G", ("0,0", "0,1", [("0", "ItemHoverTopColor"), ("1", "ItemHoverBottomColor")])),
    ("SliderTrackBrush", "G", ("0,0", "0,1", [("0", "SliderTrackTopColor"), ("1", "SliderTrackBottomColor")])),
    ("SliderTrackVerticalBrush", "G", ("0,0", "1,0", [("0", "SliderTrackTopColor"), ("1", "SliderTrackBottomColor")])),
    ("ProgressTrackBrush", "G", ("0,0", "0,1", [("0", "ProgressTrackTopColor"), ("1", "ProgressTrackBottomColor")])),
    ("PopupItemBrush", "G", ("0,0", "0,1", [("0", "PopupItemTopColor"), ("1", "PopupItemBottomColor")])),
    ("PopupItemHoverBrush", "G", ("0,0", "0,1", [("0", "PopupItemHoverTopColor"), ("1", "PopupItemHoverBottomColor")])),
    ("ItemActiveBrush", "G", ("0,0", "0,1", [("0", "ItemActiveTopColor"), ("1", "ItemActiveBottomColor")])),
    ("ItemActiveVividBrush", "G", ("0,0", "0,1", [("0", "ItemActiveVividTopColor"), ("1", "ItemActiveVividBottomColor")])),
    ("ListHeaderBrush", "G", ("0,0", "0,1", [("0", "ListHeaderTopColor"), ("1", "ListHeaderBottomColor")])),
    ("ItemStrokeBrush", "S", "ItemStrokeColor"),
    ("ItemActiveTextBrush", "S", "ItemActiveTextColor"),
    ("ItemActiveStrokeBrush", "S", "ItemActiveStrokeColor"),
    ("ItemBarBrush", "S", "ItemBarColor"),
    ("CardFooterBrush", "S", "CardFooterColor"),
    # 按钮与输入框
    ("ButtonBrush", "G", ("0,0", "0,1", [("0", "ButtonTopColor"), ("1", "ButtonBottomColor")])),
    ("ButtonHoverBrush", "G", ("0,0", "0,1", [("0", "ButtonHoverTopColor"), ("1", "ButtonHoverBottomColor")])),
    # 实心彩色按钮：叠在按钮面上的明暗层、上下边线、按下时的内阴影、下沿投影；"~键" 表示同色全透明
    ("ButtonReliefBrush", "G", ("0,0", "0,1", [("0", "ButtonReliefTopColor"), ("0.5", "~ButtonReliefTopColor"), ("0.5", "~ButtonReliefBottomColor"), ("1", "ButtonReliefBottomColor")])),
    ("ButtonEdgeBrush", "G", ("0,0", "0,1", [("0", "ButtonEdgeTopColor"), ("0.5", "~ButtonEdgeTopColor"), ("0.5", "~ButtonEdgeBottomColor"), ("1", "ButtonEdgeBottomColor")])),
    ("ButtonPressedBrush", "I", ("ButtonPressedShadeColor", "~ButtonPressedShadeColor")),
    ("ButtonShadowBrush", "S", "ButtonShadowColor"),
    # 带关闭按钮的选项卡：选中页底色与顶边主色线
    ("TabActiveBrush", "G", ("0,0", "0,1", [("0", "TabActiveTopColor"), ("1", "TabActiveBottomColor")])),
    ("TabLineBrush", "S", "TabLineColor"),
    ("InputBrush", "I", ("InputShadeColor", "InputColor")),
    ("PrimaryFillTextBrush", "S", "PrimaryFillTextColor"),
]

BEGIN = "<!--#region 画刷（由 tools/generate-palette.py 生成，勿手改）-->"
END = "<!--#endregion 画刷-->"


def read_colors(path):
    text = path.read_text(encoding="utf-8-sig")
    return dict(re.findall(r'<Color x:Key="(\w+)">\s*(#[0-9A-Fa-f]{6,8})\s*</Color>', text))


def render(colors, src):
    out = []
    colors = {**colors, **{"~" + k: "#00" + v[-6:] for k, v in colors.items()}}
    for key, kind, arg in BRUSHES:
        if kind == "S":
            if arg not in colors:
                sys.exit(f"{src.name} 缺少颜色键 {arg}（画刷 {key}）")
            out.append(f'    <SolidColorBrush x:Key="{key}" o:Freeze="True" Color="{colors[arg]}" />')
        elif kind == "E":
            side, edge, rest = arg
            for ckey in (edge, rest):
                if ckey not in colors:
                    sys.exit(f"{src.name} 缺少颜色键 {ckey}（画刷 {key}）")
            out.append(f'    <LinearGradientBrush x:Key="{key}" o:Freeze="True" MappingMode="Absolute" StartPoint="0,0" EndPoint="0,2">')
            if side == "Bottom":
                out.append("        <LinearGradientBrush.RelativeTransform>")
                out.append('            <ScaleTransform CenterY="0.5" ScaleY="-1" />')
                out.append("        </LinearGradientBrush.RelativeTransform>")
            out.append(f'        <GradientStop Offset="0.5" Color="{colors[edge]}" />')
            out.append(f'        <GradientStop Offset="1" Color="{colors[rest]}" />')
            out.append("    </LinearGradientBrush>")
        elif kind == "I":
            for ckey in arg:
                if ckey not in colors:
                    sys.exit(f"{src.name} 缺少颜色键 {ckey}（画刷 {key}）")
            out.append(f'    <LinearGradientBrush x:Key="{key}" o:Freeze="True" MappingMode="Absolute" StartPoint="0,0" EndPoint="0,6">')
            out.append(f'        <GradientStop Offset="0" Color="{colors[arg[0]]}" />')
            out.append(f'        <GradientStop Offset="1" Color="{colors[arg[1]]}" />')
            out.append("    </LinearGradientBrush>")
        else:
            start, end, stops = arg
            out.append(f'    <LinearGradientBrush x:Key="{key}" o:Freeze="True" StartPoint="{start}" EndPoint="{end}">')
            for offset, ckey in stops:
                if ckey not in colors:
                    sys.exit(f"{src.name} 缺少颜色键 {ckey}（画刷 {key}）")
                out.append(f'        <GradientStop Offset="{offset}" Color="{colors[ckey]}" />')
            out.append("    </LinearGradientBrush>")
    return "\n".join(out)


def write(palette, color_file):
    src = COLORS / "Color" / color_file
    colors = read_colors(src)
    body = render(colors, src)
    content = f"""\ufeff<ResourceDictionary
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:o="http://schemas.microsoft.com/winfx/2006/xaml/presentation/options">
    <!--
        色板：颜色键（Color/{color_file}）+ 全部与主题相关的画刷。
        画刷的颜色写死并冻结，切换主题时 ThemeManager 只替换本字典，样式里的 DynamicResource 原地更新。
        四份色板（Default / Dark / FlatDefault / FlatDark）的画刷键一一对应。
        新代码优先用哪些画刷、哪些是别名、哪些只给控件内部用，见 PF.UI.Resources/README.md「画刷怎么选」。
    -->
    <ResourceDictionary.MergedDictionaries>
        <ResourceDictionary Source="/PF.UI.Resources;component/Colors/Color/{color_file}" />
    </ResourceDictionary.MergedDictionaries>

    {BEGIN}
{body}
    {END}
</ResourceDictionary>
"""
    (COLORS / palette).write_text(content.replace("\n", "\r\n"), encoding="utf-8", newline="")
    print(f"{palette}: {len(BRUSHES)} 个画刷")


if __name__ == "__main__":
    palettes = ["Default", "Dark", "FlatDefault", "FlatDark"]
    keys = {p: set(read_colors(COLORS / "Color" / f"Color{p}.xaml")) for p in palettes}
    for p in palettes[1:]:
        if keys[p] != keys["Default"]:
            sys.exit(f"Color{p}.xaml 与 ColorDefault.xaml 的颜色键不一致：缺 {sorted(keys['Default'] - keys[p])}，多 {sorted(keys[p] - keys['Default'])}")
    for p in palettes:
        write(f"{p}.xaml", f"Color{p}.xaml")
