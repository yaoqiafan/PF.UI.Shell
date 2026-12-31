# PF.UI.Shared

PF.UI 组件库依赖链最底层的纯工具库，不依赖 `PF.UI.Controls`，可独立引用（例如只需要转换器或
帮助类，不需要完整控件库时）。

## 安装

```powershell
dotnet add package PF.UI.Shared
```

> **3.0 起三包版本锁定**：`PF.UI.Shared`、`PF.UI.Controls`、`PF.UI.Resources` 使用同一版本号并精确依赖
> （`[x.y.z]`，与包版本相同），升级时必须一起升。同时提供 `net8.0-windows` 与 `net10.0-windows` 两套程序集。

## 目录结构

| 目录 | 内容 |
|---|---|
| `Tools/Converter/` | 30+ `IValueConverter` 实现 |
| `Tools/Extension/` | `DependencyObject`、`FrameworkElement`、`UIElement`、`Color`、几何图形的扩展方法 |
| `Tools/Helper/` | `ThemeManager`、`LanguageManager`、`AnimationAssist`、`AnimationHelper`、`ColorHelper`、`DpiHelper`、`VisualHelper`、`WindowHelper`、`ResourceHelper` 等 |
| `Tools/Hook/` | 全局鼠标钩子 `MouseHook`（`KeyboardHook`、`ClipboardHook` 已在 3.0 移除） |
| `Tools/Interop/` | `InteropMethods`、`InteropValues`、安全句柄封装 |
| `Tools/ValidationRule/` | WPF 校验规则（`RegexRule`、`NoBlankTextRule`） |
| `Drawing/` | 几何图形展平、路径辅助、贝塞尔曲线工具 |
| `Media/` | `GeometryEffect`、`GeometrySource<T>`、Arc 几何 |
| `Data/Enum/` | 共享枚举（如 `ThemeMode`、`UIStyle`、`UIDensity`、`UIMaterial`、`SkinType`） |

## 常用入口

切换主题和语言（3.0 推荐写法，只替换色板 / 文案字典，不重载样式）：

```csharp
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

ThemeManager.ApplyTheme(ThemeMode.Dark);              // Light / Dark / System（跟随 Windows）
ThemeManager.ApplyStyle(UIStyle.Flat);                // Emboss 微浮雕（默认）/ Flat 扁平，与深浅互相独立
ThemeManager.ApplyAccent(Colors.SteelBlue);           // 品牌主色，null 恢复默认；Colors 在 System.Windows.Media
ThemeManager.ApplyDensity(UIDensity.Touch);           // Compact / Standard（默认）/ Touch 界面密度
ThemeManager.ApplyMaterial(UIMaterial.LiquidGlass);   // Standard 标准（默认）/ LiquidGlass 液态玻璃（3.4）
LanguageManager.Apply("en-US", syncCulture: true);    // syncCulture 让日期控件的月份、星期一起切换
AnimationAssist.ForceDisabled = true;                 // 关闭循环动画、一次性动画和水波纹，悬停变色等短过渡保留（弱显卡工控机）
```

`ResourceHelper`（`Tools/Helper/ResourceHelper.cs`）提供跨程序集资源字典加载，需要自己加载
色板字典时使用：

```csharp
// 按 SkinType 加载配色方案
ResourceHelper.GetSkin(SkinType.Dark);

// 加载任意程序集下指定路径的皮肤资源（带回退）
ResourceHelper.GetSkin(assembly, "Themes", SkinType.Dark);
```
