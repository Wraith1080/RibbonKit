# WPF ribbon API quick reference

[First button](WPF.md) · [Detailed examples](WPF-ADVANCED.md) · [All shipped signatures](../src/RibbonKit/PublicAPI.Shipped.txt)

[Buttons](#buttons-and-commands) · [Inputs](#text-lists-and-galleries) · [Tabs](#tabs-and-groups) · [Appearance](#appearance-and-layout) · [Quick Access](#quick-access-and-customization) · [File](#file-and-backstage) · [Documents](#document-commands)

Use `xmlns:rk="urn:ribbonkit"` in XAML. The tables cover common application code, including familiar WPF members inherited by ribbon controls. A property holds a value, an event runs your handler, and a method with `()` performs an action.

## Buttons and commands

Use `RibbonButton` for a single action. Choose a toggle for a setting, a drop-down for a list of actions, or a split button for a default action with alternatives.

| Member | What it does |
| --- | --- |
| `Header` | Sets the label users see. Use `x:Name` to refer to the control in C#. |
| `Click` | Calls a method such as `Clear_Click` when the user activates the button. |
| `Command` | Runs an `ICommand` from your view model. Its `CanExecute` controls availability. |
| `CommandParameter` | Passes a value to the command, useful when several buttons share one command. |
| `IsEnabled` / `Visibility` | Disable a command or use `Collapsed` to remove its space. |
| `Icon` / `LargeIcon` | Supply small and large images. The large button falls back to `Icon`. |
| `Size` / `SizeDefinition` | Set a fixed size or list the sizes to use as the group shrinks, e.g. `Large, Medium, Small`. Small shows only the icon. |
| `ScreenTipTitle` / `ScreenTipText` | Set the heading and explanation shown on hover. |
| `rk:KeyTip.Keys` | Assign the keyboard letters shown in KeyTip mode. |
| `RibbonToggleButton.IsChecked` | Stores the on/off state. Bind it to a Boolean or handle `Checked` and `Unchecked`. |
| `RibbonCheckBox.IsChecked` / `RibbonRadioButton.GroupName` | Store an independent choice or group radio buttons so only one is selected. |
| `RibbonDropDownButton.Items` | Holds menu entries. Add `RibbonMenuItem` children with their own `Header` and `Command`. |
| `RibbonDropDownButton.IsDropDownOpen` | Open or close the list. `DropDownHeader` labels the popup. |
| `RibbonSplitButton.Click` / `Command` | Run the main action. The arrow opens the menu. |
| `RibbonSplitButton.CheckOnClick` | Toggle `IsChecked` on the main action. Listen for `IsCheckedChanged`. |

For example, two buttons can use the same command with different arguments.

```xml
<rk:RibbonButton Header="PDF" Command="{Binding ExportCommand}" CommandParameter="pdf" />
<rk:RibbonButton Header="CSV" Command="{Binding ExportCommand}" CommandParameter="csv" />
```

## Text, lists and galleries

| Member | What it does |
| --- | --- |
| `RibbonTextBox.Text` | Reads or writes the entered text. Use `UpdateSourceTrigger=PropertyChanged` to update a binding while typing. |
| `RibbonTextBox.InputWidth` / `RibbonComboBox.InputWidth` | Set the width of the editing area. |
| `RibbonComboBox.ItemsSource` | Supplies choices from a collection. Use `DisplayMemberPath` to show one property of each object. |
| `RibbonComboBox.SelectedItem` | Gets or sets the chosen object. Handle `SelectionChanged` to react to a change. |
| `RibbonComboBox.IsEditable` / `Text` | Allow typing and read the entered text. |
| `RibbonGallery.ItemsSource` / `SelectedItem` | Display visual choices and bind the current selection. |
| `RibbonGallery.ItemPreview` / `ItemPreviewCancelled` | Temporarily show a result and undo the preview when cancelled. |

## Tabs and groups

| Member | What it does |
| --- | --- |
| `Ribbon.Tabs` → `RibbonTab.Groups` → `RibbonGroup.Items` | Build the same hierarchy in C# as in XAML. |
| `Ribbon.SelectedTab` / `SelectedIndex` | Activate a tab by reference or zero-based index. `PresentedTabs` reports the displayed order. |
| `RibbonTab.IsContextual` | Marks a tools tab for a specific selection. Your app controls its `Visibility`. |
| `RibbonTab.ContextualColor` / `ContextualPlacement` | Choose the tools tab's accent and where it appears. |
| `RibbonGroup.CanResize` / `ReductionPriority` | Allow a group to shrink. Higher explicit priorities shrink first, followed by groups without a priority. |
| `RibbonGroup.ShowDialogLauncher` | Show the small button in the group caption. Use `DialogLauncherClick` or `DialogLauncherCommand` to open your dialog. |

## Appearance and layout

| Member on `Ribbon` | What it does |
| --- | --- |
| `LayoutMode` | Choose `Classic` or `Simplified`. `IsSimplifiedRibbonEnabled` controls availability. |
| `Density` | Choose `Compact` for mouse use or `Touch` for larger targets. |
| `IsMinimized` | Hide the body until a tab is opened. Set to `false` to restore it. |
| `TabContentAnimation` | Choose `SlideDown` or `Fade` when switching tabs. |
| `AccentColor` / `IsTitleBarAccented` | Choose an accent and whether to use it on the integrated title bar. |
| `CanUserMinimizeRibbon` / `CanUserChangeLayoutMode` / `CanUserChangeDensity` | Allow or block each user action independently. Your app can still set the properties. |

For application-wide appearance, import `RibbonKit.Theming`, `System.Windows` and `System.Windows.Media`.

```csharp
var app = Application.Current;
ThemeManager.Apply(app, RibbonTheme.WindowsXpLunaBlue);
ThemeManager.SetAccent(app, Colors.SeaGreen);
ThemeManager.ClearAccent(app); // Restore the theme's own accent.
```

`ThemeManager.SupportsDarkMode(theme)` checks support. `ThemeManager.SetDarkMode(app, true)` requests the dark palette for a supported theme.

## Quick Access and customization

| Member on `Ribbon` | What it does |
| --- | --- |
| `AddToQuickAccess(button)` | Add a shortcut to an existing command. For example, name your button `SaveButton` and call `MainRibbon.AddToQuickAccess(SaveButton);` after initialization. |
| `IsInQuickAccess(button)` | Check whether that command already has a shortcut. |
| `QuickAccessItems` | Declare toolbar-only controls here. An existing WPF control can have only one parent. |
| `IsQuickAccessVisible` / `QuickAccessPosition` | Show the toolbar and place it at `TabRow`, `BelowRibbon` or `TitleBar`. Use `RibbonWindow` for title-bar hosting. |
| `QuickAccessIconAppearance` | Choose how toolbar icons look on a colored surface. |
| `rk:Ribbon.CommandId` | Give a command a stable identity, e.g. `file.save`, so saved customizations can find it after a label changes. |
| `PinToSimplifiedRibbon(button)` / `RemoveFromSimplifiedRibbon(button)` | Add or remove a supported command in the simplified layout. |
| `CanUserCustomizeRibbon` / `CanUserCustomizeQuickAccess` | Allow users to edit ribbon and toolbar contents independently. |
| `CanUserRepositionQuickAccess` / `CanUserToggleQuickAccessVisibility` | Allow users to move or hide the toolbar. |

## File and Backstage

| Member | What it does |
| --- | --- |
| `Ribbon.ApplicationButtonHeader` / `ApplicationButtonShape` | Set the File button label and shape. |
| `Ribbon.ApplicationMenu` | Supply a `RibbonApplicationMenu` for commands such as Open and Save. It takes priority over `Backstage` when both are set. |
| `Ribbon.IsApplicationMenuOpen` | Reports whether the menu is open. |
| `Ribbon.Backstage` | Supply a `Backstage` containing `BackstageTabItem` pages. Put the Print or Settings UI inside its page. |
| `Ribbon.IsBackstageOpen` | Open the configured Backstage view or return to the document. |
| `Backstage.NavigationWidth` / `NavigationItemLayout` | Set navigation pane width and how labels and icons are arranged. |
| `Ribbon.MessageBar` / `HasOpenMessages` | Host a `RibbonMessageBar` and check whether any message is open. |

## Document commands

| Method on `Ribbon` | What it does |
| --- | --- |
| `Merge(source)` / `Unmerge(source)` | Add or withdraw document-specific tabs or groups from a `RibbonMergeSource`. |
| `EnterModal(tab)` / `ExitModal()` | Use a tab marked `IsModal="True"` for a task such as Print Preview, then return to normal tabs. Check the Boolean result for success. |
