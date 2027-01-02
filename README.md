# RibbonKit

Build Office-style ribbons for Windows with **WPF** or **WinForms**. Each library runs natively on its own framework and includes a Visual Studio Ribbon Editor.

[Download packages](https://github.com/Wraith1080/RibbonKit/releases/tag/v1.2.0) · [WPF quick start](docs/WPF.md) · [WinForms quick start](winforms/README.md) · [Release notes](RELEASE_NOTES.md)

[![Certified AI Slop Pro Max](https://narusenia.github.io/ai-slop-badge/badges/ai-slop-deluxe.svg)](https://narusenia.github.io/ai-slop-badge/)

**WPF · Windows XP Luna Blue**

![WPF Showcase with the blue Luna title bar, green File button and theme gallery](docs/images/wpf-luna-blue.png)

**WinForms · Office 2024**

![WinForms Showcase with the Home tab, clipboard commands and style gallery](docs/images/winforms-office-2024.png)

## Choose a package

| | WPF | WinForms |
| --- | --- | --- |
| API reference | [WPF properties and methods](docs/WPF-API.md) | [WinForms properties and methods](winforms/docs/API.md) |
| NuGet package | `RibbonKit` 1.2.0 | `RibbonKit.WinForms` 1.0.0 |
| Windows targets | .NET 8 and 9 | .NET 10 |
| Define commands | XAML, bindings and MVVM commands | Designer components, events and data binding |
| Customize the look | Templates, resource dictionaries, Crystal and Luna Blue themes | Custom renderers and themed standard WinForms controls |
| Multiple documents | MDI emulation (preview) | Native MDI with `RibbonMergeSource` and a Merge Source Editor |

Download the matching `.nupkg` from [GitHub Releases](https://github.com/Wraith1080/RibbonKit/releases/tag/v1.2.0) and add its folder as a local NuGet source. For WinForms, keep NuGet.org enabled for Svg and its dependencies.

## Shared features

- Switch between Classic and Simplified ribbons, resize groups automatically and choose mouse or touch spacing.
- Organize commands with contextual tabs, split buttons, galleries, editable fields, application menus and Backstage pages.
- Let users customize the ribbon and Quick Access Toolbar, then save their layouts.
- Choose Office themes from 2007 through 2024, including 2024 Flat, with dark mode and accent colors.
- Support keyboard navigation, KeyTips, UI Automation, localization and right-to-left layouts.

## Visual Studio editors

| WPF Ribbon Editor | WinForms Ribbon Editor |
| --- | --- |
| ![WPF editor with an application menu command selected](docs/images/ribbon-editor.png) | ![WinForms editor showing the Apply command and its properties](docs/images/winforms-ribbon-editor.png) |

## Building from source

On Windows, run either Showcase from the repository root with the matching .NET SDK. Both libraries also support optional .NET 11 builds from source.

```powershell
# WPF
dotnet run --project samples/RibbonKit.Showcase

# WinForms
dotnet run --project winforms/samples/RibbonKit.WinForms.Showcase
```

[Contributing](CONTRIBUTING.md) · [MIT license](LICENSE) · [WinForms third-party notices](winforms/THIRD-PARTY-NOTICES.md)
