# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

PF.UI is a WPF UI component library and application shell repository. It houses a custom control library (`PF.UI.Controls`), a theme resource dictionary (`PF.UI.Resources`), shared WPF utilities (`PF.UI.Shared`), and a minimal Prism application entry point (`PF.UI`).

**Solution file**: `PF.UI.slnx` (requires Visual Studio 2022 or JetBrains Rider)

## Build & Run

```powershell
cd source\repos\PF.UI
dotnet restore
dotnet build
# Run the shell app
dotnet run --project PF.UI
```

## Project Structure & Dependency Chain

Dependencies flow downward — no cycles:

```
PF.UI                → App entry point (Prism bootstrapper + MainWindow with ContentRegion)
PF.UI.Resources      → Theme dictionaries, fonts, colors; depends on PF.UI.Controls
PF.UI.Controls       → Custom controls (Button, Drawer, Growl, StepBar, etc.); depends on PF.UI.Shared
PF.UI.Shared         → Converters, helpers, drawing, media, interop utilities (no UI.Controls dep)
```

## Key Architectural Details

### PF.UI.Controls
Custom WPF control library. Controls are grouped in `Controls/` by category: `Attach/` (attached properties), `Base/`, `Block/`, `Button/`, `Drawer/`, `Growl/`, `Input/` (AutoCompleteTextBox, CheckComboBox, SearchComboBox), `Loading/`, `Panel/`, `PropertyGrid/`, `Ribbon/`, `SideMenu/`, `Slider/` (RangeSlider, CompareSlider), `StepBar/`, `TabControl/`, `Time/` (Clock, FlipClock, TimeBar), `Window/` (GlowWindow), and more.

`Interactivity/` contains ported Expression.Interactions and Windows.Interactivity behaviors, plus `EventToCommand` and built-in commands (`CloseWindowCommand`, `ShutdownAppCommand`, etc.).

### PF.UI.Resources
Theme resource library. Key behavior:
- `XAMLTools.MSBuild` merges all `Themes/**/**/*.xaml` → `Themes/Default.xaml` at build time. Edit individual XAML files under `Themes/`, not `Default.xaml` directly.
- `Themes/Basic/` defines numbered primitives: `01_Brushes`, `02_Converters`, `03_Effects`, `04_Fonts`, `05_Geometries`, `07_Paths`, `09_Sizes`, `10_Behaviors`, `11_ControlBaseStyle`.
- `Colors/Default.xaml` and `Colors/Dark.xaml` define the light/dark color schemes of the default `UIStyle.Emboss` look; `Colors/FlatDefault.xaml` and `Colors/FlatDark.xaml` are the same keys for `UIStyle.Flat`. All four are generated from `Colors/Color/Color*.xaml` by `tools/generate-palette.py`; keep the keys identical.
- Ships Source Han Sans SC in 7 weights as embedded `Resource` items (required for NuGet packaging).
- Packaged as NuGet on Release.

### PF.UI.Shared
Pure utility layer (no dependency on `PF.UI.Controls`). Key namespaces:
- `Tools/Converter/` — 30+ `IValueConverter` implementations
- `Tools/Extension/` — extension methods for `DependencyObject`, `FrameworkElement`, `UIElement`, `Color`, geometry
- `Tools/Helper/` — `AnimationHelper`, `ColorHelper`, `DpiHelper`, `VisualHelper`, `WindowHelper`, etc.
- `Tools/Hook/` — global `KeyboardHook`, `MouseHook`, `ClipboardHook`
- `Tools/Interop/` — `InteropMethods`, `InteropValues`, safe handle wrappers
- `Drawing/` — geometry flattening, path helpers, Bezier utilities
- `Media/` — `GeometryEffect`, `GeometrySource<T>`, Arc geometry

## Build Properties

| File | Purpose |
|------|---------|
| `Directory.Build.props` | `PFDotNet` picks the target frameworks: `net8.0-windows`, `net10.0-windows`, or `all` for both |
| `Common.Desktop.props` | Applies those target frameworks, WPF enabled — for all UI projects |
| `Directory.Packages.props` | Central NuGet version management (Prism 9, DryIoc 6, EF Core 9, log4net 3, etc.) |

## NuGet Packaging

`PF.UI.Controls`, `PF.UI.Resources`, and `PF.UI.Shared` are all `<IsPackable>true</IsPackable>` and generate NuGet packages on Release builds. When modifying public APIs in these projects, ensure backwards compatibility with consuming projects in `PF.AutoFramework`.
