# PF.UI.Shared

PF.UI 组件库依赖链最底层的纯工具库，不依赖 `PF.UI.Controls`，可独立引用（例如只需要转换器或
帮助类，不需要完整控件库时）。

## 安装

```powershell
dotnet add package PF.UI.Shared
```

## 目录结构

| 目录 | 内容 |
|---|---|
| `Tools/Converter/` | 30+ `IValueConverter` 实现 |
| `Tools/Extension/` | `DependencyObject`、`FrameworkElement`、`UIElement`、`Color`、几何图形的扩展方法 |
| `Tools/Helper/` | `AnimationHelper`、`ColorHelper`、`DpiHelper`、`VisualHelper`、`WindowHelper`、`ResourceHelper` 等 |
| `Tools/Hook/` | 全局 `KeyboardHook`、`MouseHook`、`ClipboardHook` |
| `Tools/Interop/` | `InteropMethods`、`InteropValues`、安全句柄封装 |
| `Tools/Generator/` | 代码生成相关工具 |
| `Tools/ValidationRule/` | WPF 校验规则 |
| `Drawing/` | 几何图形展平、路径辅助、贝塞尔曲线工具 |
| `Media/` | `GeometryEffect`、`GeometrySource<T>`、Arc 几何 |
| `Data/Enum/` | 共享枚举（如 `SkinType`） |

## 常用入口

`ResourceHelper`（`Tools/Helper/ResourceHelper.cs`）提供跨程序集资源字典加载，是皮肤/主题/
字体切换机制的通用基础：

```csharp
// 按 SkinType 加载配色方案
ResourceHelper.GetSkin(SkinType.Dark);

// 加载任意程序集下指定路径的皮肤资源（带回退）
ResourceHelper.GetSkin(assembly, "Themes", SkinType.Dark);
```
