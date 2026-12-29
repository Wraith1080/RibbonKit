# RibbonKit for WinForms

Drag one **RibbonControl** onto a form, then use its editor to add tabs, groups and commands. Handle a button's **Click** event just as you would for a standard WinForms button.

[Properties, events and methods](docs/API.md) · [Advanced examples and project history](docs/ADVANCED.md) · [Designer sample](samples/RibbonKit.WinForms.DesignerSample/README.md)

## Install in Visual Studio

1. Create a **Windows Forms App** targeting .NET 10. Download `RibbonKit.WinForms.1.0.0.nupkg` from [GitHub Releases](https://github.com/Wraith1080/RibbonKit/releases/tag/v1.2.0).
2. Open **Tools → Options → NuGet Package Manager → Package Sources**. Add the download folder and keep NuGet.org enabled for Svg and its dependencies.
3. In **Manage NuGet Packages** for your project, select the local source and install **RibbonKit.WinForms**. Build the project, then open **Form1.cs → View Designer**.

## Make a Clear button work

1. Drag a standard **TextBox** onto the form. Leave its name as `textBox1` and enter some sample text in **Text**.
2. Drag **RibbonControl** from the Toolbox onto the form. It docks at the top. Move the text box below it.
3. Select the ribbon and click its small smart-tag arrow. Choose **Edit Ribbon…**. You can also open **Properties → Tabs → …**.
4. Choose **Add → Tab** and set **Text** to `Home`. Select Home, add a **Group** called `Editing`, then select Editing and add a **Button**. Set its **Text** to `Clear` and **(Name)** to `clearButton`. Click **OK**.
5. Click the **Clear** command on the design surface. In **Properties**, check that `clearButton` is selected. Choose **Events** (⚡) and double-click **Click**. Add the line shown inside the generated method.

```csharp
private void clearButton_Click(object sender, EventArgs e)
{
    textBox1.Clear();
}
```

Press **F5** and choose **Home → Clear**. The text disappears. If you see **SelectedTabChanged** in Properties, you selected the ribbon. Select the Clear button itself.

## What else can I add?

| I want to… | Where to start |
| --- | --- |
| Turn a setting on and off | Add a toggle and handle `CheckedChanged`. Read its `Checked` value. |
| Offer a font or zoom list | Add a combo box and [set its items](docs/API.md#text-lists-and-galleries). |
| Keep Save visible across tabs | In **Edit Ribbon → Quick Access Toolbar**, choose **Add → Add existing command**. |
| Show File, Open and Print | In the smart tag, enable **Show File button**, then choose **File opens** and [configure the menu or pages](docs/API.md#file-and-backstage). |
| Match the title bar to the ribbon | [Use a RibbonForm](docs/API.md#forms-and-multiple-documents) and select a theme in the editor. |

[MIT license](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.md) · [Project overview](../README.md)
