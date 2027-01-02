# WinForms ribbon API quick reference

[First button](../README.md) · [Detailed examples](ADVANCED.md) · [All shipped signatures](../src/RibbonKit.WinForms/PublicAPI.Shipped.txt)

[Buttons](#buttons-and-menus) · [Inputs](#text-lists-and-galleries) · [Tabs](#tabs-and-groups) · [Appearance](#appearance-and-layout) · [Quick Access](#quick-access-and-customization) · [File](#file-and-backstage) · [Forms](#forms-and-multiple-documents)

Select a component in the designer. Press **F4** to set properties or choose **Events** (⚡) to create handlers. Methods such as `PerformClick()` run from your code. Examples use `using RibbonKit.WinForms;` and a ribbon named `ribbonControl1`.

## Names and labels

| Property | What it does |
| --- | --- |
| **(Name)** | Sets the field you use in code, e.g. `clearButton`. |
| `Text` | Sets the visible label, e.g. Clear. On input controls, use `Value` for the user's text. |
| `Id` | Identifies an item for saved layouts and customization. Keep it unique and stable, e.g. `edit.clear`. |
| `Enabled` / `Visible` | Disable an item temporarily or hide it entirely. |
| `KeyTip` | Sets the keyboard letters shown in KeyTip mode. |
| `ScreenTipTitle` / `ScreenTipDescription` | Set a heading and an explanation for the hover tip. |
| `AccessibleName` / `AccessibleDescription` | Tell assistive technology what the command is and what it does. |
| `Icon` / `Image` / `LargeImage` | Use a ribbon icon or supply small and large bitmap images. In **Edit Ribbon**, try **Choose icon**. |

## Buttons and menus

| Component | Property, event or method | What it does |
| --- | --- | --- |
| `RibbonButtonItem` | `Click` | Run your code when the user activates the command. |
| `RibbonButtonItem` | `PerformClick()` | Request the same action from code. A hidden or disabled button ignores the request. |
| `RibbonToggleItem` | `Checked` / `CheckedChanged` | Read or change the on/off state and react when it changes. |
| `RibbonCheckBoxItem` | `Checked` / `ThreeState` / `CheckState` | Show a yes/no option or allow an indeterminate state. |
| `RibbonRadioButtonItem` | `GroupName` / `Checked` | Give related choices the same group name to make them mutually exclusive. |
| `RibbonDropDownItem` | `Items` / `DropDownHeader` | Add menu commands and set the popup heading. |
| `RibbonDropDownItem` | `DropDownOpening` / `DropDownClosed` | Refresh choices before opening or respond after closing. |
| `RibbonDropDownItem` | `ShowDropDown()` / `CloseDropDown()` | Open or close the menu from code. |
| `RibbonSplitButtonItem` | `Click` / `Items` | The main button runs the default action. The arrow opens alternatives. |
| `RibbonSplitButtonItem` | `CheckOnClick` / `Checked` | Make the main action toggle and read its current state. |

For example, put `clearButton.Enabled = textBox1.TextLength > 0;` in the text box's `TextChanged` handler to disable Clear when there is nothing to clear.

## Text, lists and galleries

| Member | What it does |
| --- | --- |
| `RibbonTextBoxItem.Value` / `RibbonComboBoxItem.Value` | Read or set the current string. `ValueChanged` fires as it changes. |
| `ValueValidating` / `ValueCommitted` | Set `e.Cancel = true` to reject an edit during validation. Handle `ValueCommitted` to act on an accepted change. |
| `InputWidth` / `MaxLength` | Set the field width and the number of characters the user may enter. |
| `RibbonTextBoxItem.ReadOnly` | Allow reading the text while preventing edits. |
| `RibbonComboBoxItem.Items` | Holds the list of strings. Use `Items.AddRange(...)` to add several choices. |
| `RibbonComboBoxItem.SelectedIndex` | Get or set the zero-based choice. `-1` means no matching choice. |
| `RibbonComboBoxItem.IsEditable` | Accept typed text in addition to listed values. |
| `RibbonGalleryItem.Items` / `SelectedItem` | Supply visual choices and access the selected tile. |
| `RibbonGalleryItem.IsInRibbon` | Show tiles directly on the ribbon. `InRibbonColumnCount` sets the column count. |
| `ItemPreview` / `ItemPreviewCancelled` / `SelectionCommitted` | Preview a gallery choice, revert a cancelled preview or apply the chosen result. |

For a combo box named `fontList`, add this after `InitializeComponent()` if the list is empty in the designer.

```csharp
fontList.Items.AddRange("Arial", "Segoe UI", "Tahoma");
fontList.SelectedIndex = 1; // Select Segoe UI.
```

## Tabs and groups

| Member | What it does |
| --- | --- |
| `RibbonControl.Tabs` → `RibbonTab.Groups` → `RibbonGroup.Items` | The collections behind the **Edit Ribbon** tree. |
| `RibbonControl.SelectedTab` / `SelectedTabChanged` | Activate a tab or respond when the active tab changes. |
| `RibbonTab.IsContextual` / `Visible` | Mark a tab as contextual and show it when relevant, e.g. when a picture is selected. |
| `RibbonGroup.Layout` | Use `Columns`, `TwoRows` or `ThreeRows`. Set `Row` for small and medium items. Large items span all rows. |
| `RibbonGroup.CanResize` / `ReductionPriority` | Allow the group to shrink. Higher explicit priorities shrink first, followed by groups without a priority. |
| `RibbonItem.SizePolicy` | Use `RibbonSizePolicy.Fixed(size)` or `Adaptive(largeState, mediumState, smallState)` to choose how an item shrinks. |
| `RibbonGroup.DialogLauncher` | Assign a `RibbonGroupLauncherItem`. Handle its `Click` to open a settings dialog. |
| `RibbonControl.BeginUpdate()` / `EndUpdate()` | Batch several changes. Call `EndUpdate()` in a `finally` block so updates always resume. |

## Appearance and layout

| Member on `RibbonControl` | What it does |
| --- | --- |
| `BuiltInTheme` / `DarkMode` | Pick a theme such as `RibbonBuiltInTheme.Office2024Light` and request its dark appearance. |
| `Theme` / `Renderer` | Supply a custom palette or override how the ribbon draws its controls. See [renderer examples](ADVANCED.md#renderer-customization). |
| `AccentColor` / `IsTitleBarAccented` | Set a highlight color and optionally apply it to the associated `RibbonForm` caption. Use `Color.Empty` to reset the accent. |
| `LayoutMode` / `IsSimplifiedRibbonEnabled` | Choose `Classic` or `Simplified` and control whether Simplified is available. |
| `Density` | Choose `Compact` or increase spacing with `Touch`. |
| `IsMinimized` | Collapse the ribbon body. A tab click can still show its commands temporarily. |
| `AnimationLevel` / `TabContentAnimation` | Choose the amount of motion and select `Fade` or `SlideDown` for transitions. |
| `CanUserMinimizeRibbon` / `CanUserChangeLayoutMode` / `CanUserChangeDensity` | Control each user action independently. Your code can still set the properties. |

### Windows XP Luna Blue

Use a build containing `RibbonBuiltInTheme.WindowsXpLunaBlue`. The built-in
selector works with the standard renderer on a regular Form or a RibbonForm.
On a RibbonForm with an integrated ribbon, you can set these options after `InitializeComponent()`.

```csharp
ribbon.BuiltInTheme = RibbonBuiltInTheme.WindowsXpLunaBlue;
ribbon.IsTitleBarAccented = true;
FrameAppearance = RibbonWindowFrameAppearance.Luna;
ribbon.FileMenu.Visible = true;
ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
```

- **File** keeps the host's choice. Use `CommandMenu` for the two-pane Application Menu or `Backstage` for the full workspace. Configure their [commands and pages](#file-and-backstage) separately. Backstage temporarily joins the blue caption to the banner and restores the previous title and Quick Access Toolbar on close.
- **Colors** use the selection accent for highlights. The colored Luna caption and frame keep their own blue. An explicit `RibbonForm.TitleBarColor` takes precedence outside Backstage. Clear it with `Color.Empty` to follow the theme.
- **DarkMode** remains a preference. Luna stays light. Check `RibbonThemes.SupportsDarkMode(RibbonBuiltInTheme.WindowsXpLunaBlue)` before offering a dark variant.
- **Reset** the selector in Properties or assign `ribbon.BuiltInTheme = null` to return to the application palette. Set `FrameAppearance` to `Standard` and `IsTitleBarAccented` to `false` to clear the separate window choices. Assigning `ribbon.Theme = RibbonThemes.WindowsXpLunaBlue with { Accent = Color.Purple }` makes that copy the application palette and clears the selector.

## Quick Access and customization

| Member on `RibbonControl` | What it does |
| --- | --- |
| `QuickAccessItems` | Contains toolbar entries. Use a `RibbonQuickAccessReference` to reuse an existing command and its handler. |
| `QuickAccessVisible` / `QuickAccessPosition` | Show the toolbar and choose `TabRow`, `BelowRibbon` or `TitleBar`. The last option needs a `RibbonForm`. |
| `QuickAccessIconAppearance` | Choose how toolbar icons look on a colored surface. |
| `CustomizationApplicationId` | Identify the application that owns the customization profile. |
| `ShowRibbonCustomization(this)` / `ShowQuickAccessCustomization(this)` | Open the appropriate options page from a form. Both return a `DialogResult`. |
| `CanUserCustomizeRibbon` / `CanUserCustomizeQuickAccess` | Allow or prevent edits to the ribbon and toolbar independently. |
| `CanUserRepositionQuickAccess` / `CanUserToggleQuickAccessVisibility` | Allow users to move or hide the toolbar. |

To reuse the first example's Clear command, add this once after `InitializeComponent()` if you have not already added it in the designer.

```csharp
ribbonControl1.QuickAccessItems.Add(
    new RibbonQuickAccessReference { Source = clearButton });
```

## File and Backstage

| Member | What it does |
| --- | --- |
| `RibbonControl.FileMenu.Visible` | Show the initially hidden File button. |
| `RibbonControl.FileMenuMode` | Choose `CommandMenu` for an application menu or `Backstage` for full pages. |
| `RibbonControl.FileMenu.Items` | Holds commands such as Open and Save. Handle each command's `Click`. |
| `RibbonControl.Backstage.Items` / `FooterItems` | Add pages or commands to the main navigation or the lower section. |
| `RibbonBackstagePageItem.ContentType` / `Content` | Let the page create a `UserControl` from its type, or supply an existing control yourself. |
| `RibbonControl.IsBackstageOpen` | Open or close Backstage from code. |
| `RibbonControl.MessageBar.Items` | Add a `RibbonMessage` and set its `IsOpen` property to show or hide it. |

## Forms and multiple documents

| Member | What it does |
| --- | --- |
| `RibbonForm.Ribbon` | Assign your `RibbonControl` to integrate the title bar. A regular `Form` works for a docked ribbon. |
| `RibbonForm.FrameAppearance` / `EffectiveFrameAppearance` | Request Standard, Office2010Aero or Luna and read the active choice. Luna needs a compatible integrated caption. Its side and bottom rails appear on a restored window. |
| `RibbonForm.Backdrop` / `EffectiveBackdrop` | Request a background material and check what Windows actually applied. |
| `RibbonForm.SetMdiMergeSource(child, source)` | Associate a child form with its `RibbonMergeSource` so its tools can follow the active document. |
| `RibbonControl.Merge(source)` / `Unmerge(source)` | Explicitly add or remove a source's tabs and groups. |
| `RibbonControl.EnterModal(tab)` / `ExitModal()` | Enter a visible, enabled tab marked `IsModal` for a task such as Print Preview, then return to normal tabs. Check the Boolean result for success. |
