# RibbonKit for WPF

Put a ribbon above your existing window content. A **tab** such as Home contains **groups** such as Editing. Each group holds buttons, menus or input fields.

[Properties, events and methods](WPF-API.md) · [Advanced examples and project history](WPF-ADVANCED.md) · [All packages](../README.md)

## Add your first button

1. Create a **WPF Application** targeting .NET 8 or 9. Download `RibbonKit.1.2.0.nupkg` from [GitHub Releases](https://github.com/Wraith1080/RibbonKit/releases/tag/v1.2.0).
2. In Visual Studio, open **Tools → Options → NuGet Package Manager → Package Sources**. Add the download folder. In **Manage NuGet Packages** for your project, select that source and install **RibbonKit**.
3. In `MainWindow.xaml`, add `xmlns:rk="urn:ribbonkit"` to the opening `<Window>` tag. Replace the empty `Grid` inside the window with this layout.

```xml
<DockPanel>
    <rk:Ribbon x:Name="MainRibbon" DockPanel.Dock="Top">
        <rk:RibbonTab Header="Home">
            <rk:RibbonGroup Header="Editing">
                <rk:RibbonButton Header="Clear" Size="Large" Click="Clear_Click" />
            </rk:RibbonGroup>
        </rk:RibbonTab>
    </rk:Ribbon>
    <TextBox x:Name="Editor" Text="Try the Clear button." AcceptsReturn="True" />
</DockPanel>
```

Add this method inside the `MainWindow` class in `MainWindow.xaml.cs`.

```csharp
private void Clear_Click(object sender, RoutedEventArgs e)
{
    Editor.Clear();
}
```

Press **F5**, then choose **Home → Clear**. The text disappears. The ribbon works in a standard `Window`. Use [`RibbonWindow`](WPF-ADVANCED.md#getting-started) if you also want the ribbon to share the title bar.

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

Explore the [Showcase XAML](../samples/RibbonKit.Showcase/MainWindow.xaml) or [open the Visual Studio Ribbon Editor](../src/RibbonKit.Design/SETUP-DESIGNTOOLS.md).
