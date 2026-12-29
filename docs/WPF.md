# RibbonKit for WPF

Put a ribbon above your existing window content. A **tab** such as Home contains **groups** such as Editing. Each group holds buttons, menus or input fields.

[Properties, events and methods](WPF-API.md) · [Advanced examples and project history](WPF-ADVANCED.md) · [All packages](../README.md)

## Install in Visual Studio

1. Create a C# **WPF Application** named `RibbonDemo` targeting .NET 8 or 9. Download `RibbonKit.1.2.0.nupkg` from [GitHub Releases](https://github.com/Wraith1080/RibbonKit/releases/tag/v1.2.0).
2. In Visual Studio, open **Tools → Options → NuGet Package Manager → Package Sources**. Add the download folder. In **Manage NuGet Packages** for your project, select that source and install **RibbonKit**.

## Load the theme and stock icons

Download [Icons.xaml](quickstart/Icons.xaml) and add it beside `App.xaml` using **Project → Add Existing Item**. Leave its **Build Action** set to **Page**. This sample dictionary contains nine Fluent icons, including the Delete icon for Clear.

In **App.xaml**, replace the empty `Application.Resources` block with the following. Keep `StartupUri="MainWindow.xaml"` on `Application`. RibbonKit supplies the control templates. These dictionaries supply the Office 2024 colors and sizes, then the icons.

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="/RibbonKit;component/Themes/Tokens.Office2024.xaml" />
            <ResourceDictionary Source="Icons.xaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

## Set up RibbonWindow and a Clear button

`RibbonWindow` gives the window a themed title bar. Set it in **both** XAML and C#. In an existing project, keep your original `x:Class` and matching C# namespace.

**MainWindow.xaml** — Replace the empty window in the new project. The window is the root element. The ribbon goes inside it.

```xml
<rk:RibbonWindow x:Class="RibbonDemo.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:rk="urn:ribbonkit" Title="Ribbon Demo" Width="800" Height="450"
    Background="{DynamicResource RibbonKit.Brushes.Window.Background}">
    <DockPanel>
        <rk:Ribbon x:Name="MainRibbon" DockPanel.Dock="Top">
            <rk:RibbonTab Header="Home">
                <rk:RibbonGroup Header="Editing">
                    <rk:RibbonButton Header="Clear" Size="Large"
                        Icon="{StaticResource Icon.Delete}" Click="Clear_Click" />
                </rk:RibbonGroup>
            </rk:RibbonTab>
        </rk:Ribbon>
        <TextBox x:Name="Editor" Text="Try the Clear button." AcceptsReturn="True" />
    </DockPanel>
</rk:RibbonWindow>
```

**MainWindow.xaml.cs** — Change the base class from `Window` to `RibbonWindow`, keep the constructor and add the click handler.

```csharp
using System.Windows;
using RibbonKit.Controls;

namespace RibbonDemo;

public partial class MainWindow : RibbonWindow
{
    public MainWindow() => InitializeComponent();

    private void Clear_Click(object sender, RoutedEventArgs e) => Editor.Clear();
}
```

Press **F5**. You should see the Office 2024 ribbon with a bin icon above **Clear**. Choose **Home → Clear** to erase the sample text. To keep the standard title bar, use `Window` in both XAML tags and the C# base class.

## Edit the ribbon visually

Build the project and open `MainWindow.xaml` in **Split** view. You should see the same **Home → Editing → Clear** structure in the designer and XAML. Select any screenshot to view it at full size.

[![Visual Studio showing the Clear button beside its RibbonWindow XAML](quickstart/wpf-split-view.png)](quickstart/wpf-split-view.png)

| 1. Right-click the ribbon and choose **Edit Ribbon…** | 2. Select **Home → Editing → Clear** in the tree |
| --- | --- |
| [![The ribbon context menu with Edit Ribbon highlighted](quickstart/wpf-context-menu.png)](quickstart/wpf-context-menu.png) | [![Clear selected in Ribbon Editor with Size set to Large and Icon set to Icon.Delete](quickstart/wpf-ribbon-editor.png)](quickstart/wpf-ribbon-editor.png) |

Under **Properties**, click **…** beside **Icon (resource key)** and choose `Icon.Delete`. Large buttons reuse **Icon** unless you assign a separate **Large icon**. Changes update XAML immediately. Use **Ctrl+Z** to undo.

<details>
<summary>See the nine icons in the WPF picker</summary>

If the list is empty, choose **Load Icons.xaml…** and open the dictionary you added earlier.

[![Choose Icon with all nine keys loaded from Icons.xaml, including Icon.Delete](quickstart/wpf-icon-picker.png)](quickstart/wpf-icon-picker.png)

</details>

To put shortcuts beside the window title, set `QuickAccessPosition="TitleBar"` on `<rk:Ribbon>` and [add a Quick Access command](WPF-API.md#quick-access-and-customization).

## Already using bindings?

Replace `Click="Clear_Click"` with `Command="{Binding ClearCommand}"`. The window's `DataContext` must expose a public `ICommand` named `ClearCommand`. Bind the text box to the same view model with `Text="{Binding DocumentText, UpdateSourceTrigger=PropertyChanged}"` and have the command clear `DocumentText` and notify the view.

## What else can I add?

| I want to… | Try this |
| --- | --- |
| Switch bold formatting on and off | Bind `RibbonToggleButton.IsChecked` to a Boolean property. |
| Pick a font or style | Use a `RibbonComboBox` for names or a `RibbonGallery` for visual choices. |
| Keep Save visible across tabs | [Add the button to Quick Access](WPF-API.md#quick-access-and-customization). |
| Show File, Open and Print | [Add an application menu or Backstage pages](WPF-API.md#file-and-backstage). |
| Change colors or spacing | [Choose a theme, accent or touch layout](WPF-API.md#appearance-and-layout). |

Explore the [Showcase XAML](../samples/RibbonKit.Showcase/MainWindow.xaml) or the [Visual Studio designer guide](../src/RibbonKit.Design/SETUP-DESIGNTOOLS.md).
