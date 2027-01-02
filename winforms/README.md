# RibbonKit for WinForms

Drag one **RibbonControl** onto a form, then use its editor to add tabs, groups and commands. Handle a button's **Click** event just as you would for a standard WinForms button.

[Properties, events and methods](docs/API.md) · [Advanced examples and project history](docs/ADVANCED.md) · [Designer sample](samples/RibbonKit.WinForms.DesignerSample/README.md)

## Install in Visual Studio

1. Create a **Windows Forms App** targeting .NET 10. Download `RibbonKit.WinForms.1.0.0.nupkg` from [GitHub Releases](https://github.com/Wraith1080/RibbonKit/releases/tag/v1.2.0).
2. Open **Tools → Options → NuGet Package Manager → Package Sources**. Add the download folder and keep NuGet.org enabled for Svg and its dependencies.
3. In **Manage NuGet Packages** for your project, select the local source and install **RibbonKit.WinForms**. Build the project, then open **Form1.cs → View Designer**.

## Make a Clear button work

1. Drag a standard **TextBox** onto the form. Leave its name as `textBox1` and set **Text** to `Try the Clear button.`.
2. Drag **RibbonControl** from the Toolbox onto the form. It docks at the top. Move the text box below it.
3. Select the ribbon and click its smart-tag arrow. Under **RibbonControl Tasks**, choose **Edit Ribbon…**. You can also use **Properties → Tabs → …**.

The screenshot shows the finished form with the menu open. Select any screenshot to view it at full size.

[![RibbonControl Tasks with Edit Ribbon beside the completed Clear button demo](../docs/quickstart/winforms-smart-tag.png)](../docs/quickstart/winforms-smart-tag.png)

### Add the button and stock icon

1. Choose **Add → Tab** and set **Text** to `Home`. Select Home and add a **Group** named `Editing`. Select Editing and add a **Button**.
2. Set **Text** to `Clear`, **(Name)** to `clearButton` and **Id** to `edit.clear`. These are the label, the C# field name and the identifier used in saved layouts.
3. Click **Choose icon…** and search for `Delete`. Select **Stock · Delete** and leave **Use ribbon color** checked. Click **OK** in the picker and again in the editor.

| Clear button properties | Stock icon picker |
| --- | --- |
| [![Edit Ribbon with the Clear button selected and its Text, Name and Id visible](../docs/quickstart/winforms-ribbon-editor.png)](../docs/quickstart/winforms-ribbon-editor.png) | [![Stock Delete selected with Use ribbon color checked](../docs/quickstart/winforms-icon-picker.png)](../docs/quickstart/winforms-icon-picker.png) |

If you prefer to assign the icon in code, use `clearButton.Icon = RibbonKit.WinForms.RibbonStockIcons.Create("delete");` after `InitializeComponent();`.

### Connect the Click event

Click **Clear** on the design surface. In **Properties**, check that `clearButton` is selected. Choose **Events** (⚡) and double-click **Click**. Visual Studio creates `clearButton_Click` and fills in the event row.

[![The Click event of clearButton points to clearButton_Click](../docs/quickstart/winforms-click-event.png)](../docs/quickstart/winforms-click-event.png)

Add `textBox1.Clear();` inside the generated method.

```csharp
private void clearButton_Click(object sender, EventArgs e)
{
    textBox1.Clear();
}
```

Press **F5** and choose **Home → Clear**. The text disappears. If you see **SelectedTabChanged** in Properties, you selected the ribbon. Select the Clear button itself.

## Give the form a ribbon title bar

A regular `Form` works for a docked ribbon. To integrate the title bar and Quick Access Toolbar, use `RibbonForm`.

1. Close the designer. In **Form1.cs**, change just the class declaration. Keep the constructor and your event handlers. Visual Studio manages `Form1.Designer.cs` for you.

   ```csharp
   public partial class Form1 : RibbonKit.WinForms.RibbonForm
   ```

2. Rebuild and reopen **View Designer**. Put the ribbon directly on the form with **Dock = Top**. Keep the form's **Padding** at zero and the ribbon as the only top-docked control.
3. Select **Form1** in the Properties dropdown. Set **Ribbon** to `ribbonControl1` (under **Behavior** in categorized view). The designer saves the assignment. If you prefer code, put `Ribbon = ribbonControl1;` after `InitializeComponent();` in `Form1.cs` instead.

   [![Form1 inherits RibbonForm and its Ribbon property points to ribbonControl1](../docs/quickstart/winforms-form-ribbon.png)](../docs/quickstart/winforms-form-ribbon.png)

4. Select the **ribbon**, set **QuickAccessPosition** to **TitleBar** and add a shortcut in **Edit Ribbon → Quick Access Toolbar**. Press **F5** to see it beside the window title.

## Use Windows XP Luna Blue

In a build that includes Luna, select the ribbon in **Properties** and set
**BuiltInTheme** to **WindowsXpLunaBlue**. You can also select the Ribbon
root in **Edit Ribbon…** to preview it. The theme works on a regular Form.
For a blue frame on a `RibbonForm`, set **Frame Appearance** to **Luna**.
Enable **IsTitleBarAccented** on the ribbon for a blue caption.

Luna stays light and retains the dark mode preference for other themes.
See [Luna options and reset](docs/API.md#windows-xp-luna-blue) for code and File settings.
The original 1.0.0 release linked above predates Luna.

## What else can I add?

| I want to… | Where to start |
| --- | --- |
| Turn a setting on and off | Add a toggle and handle `CheckedChanged`. Read its `Checked` value. |
| Offer a font or zoom list | Add a combo box and [set its items](docs/API.md#text-lists-and-galleries). |
| Keep Save visible across tabs | In **Edit Ribbon → Quick Access Toolbar**, choose **Add → Add existing command**. |
| Show File, Open and Print | In the smart tag, enable **Show File button**, then choose **File opens** and [configure the menu or pages](docs/API.md#file-and-backstage). |
| Customize the window further | [Choose a backdrop or merge child ribbons](docs/API.md#forms-and-multiple-documents). |

[MIT license](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.md) · [Project overview](../README.md)
