# RibbonKit WinForms Designer Sample

This is the persistent, editable Visual Studio sample. Normal startup contains
the authored **Home, Edit, Gallery and View** tabs. Test code, profilers and retired
rewrite/consolidation review tabs are excluded from this application.

Open `RibbonKit.WinForms.DesignerSample.sln` and run normally with F5, or from the
repository root:

```powershell
dotnet run --project winforms/samples/RibbonKit.WinForms.DesignerSample -c Debug
```

View offers Windows XP Luna Blue, Office themes and Application theme, six accents plus
Default, and Color title bar with white title text. Classic has inline tiles;
Simplified offers gallery launchers. Hover previews do not apply preferences.
Default resets only the accent; title-color off restores its previous roles.
Office 2019 has a neutral grey header and white body. Office 2013 uses the
connected grey outline and immediate selected-header feedback while content
continues animating. Office 2024 retains its independent sliding pill.

Choose **View → Themes → Windows XP Luna Blue** beside **Application theme**.
Use **Luna frame** beside **Aero frame** to toggle the restored window's blue
border. **Color title bar** controls the caption independently.
In the form designer, setting **BuiltInTheme** to **WindowsXpLunaBlue** in
Properties or **Edit Ribbon…** selects the same tile. Set the form's
**Frame Appearance** to **Luna** separately for the optional frame.

**File** starts in Backstage on the first run. Choose **Application Menu** in the Backstage
footer to switch immediately. Choose **Backstage** in the Application Menu
footer to switch back.

Normal launches load settings from the folder containing the executable.
Changes save automatically and again on close. Debug and Release builds have
separate settings. To reset either file, close the sample and remove that file.

- `DesignerSample.settings.json` stores the theme, accent, title color, dark mode,
  frame, backdrop, File mode, ribbon layout, input density, minimized ribbon,
  Quick Access icon style, window size and maximized state.
- `DesignerSample.ribbon.json` stores committed ribbon and Quick Access
  customizations. It appears after the first customization.

The sample leaves unreadable files intact and reports the problem in the
status bar. Document fields and notes stay in memory. Opening the form in
the Visual Studio designer does not load or save these files.

The galleries and title toggle are authored fields/collections in
DesignerForm.Designer.cs. SVG constructors supply both source and color-mode
arguments so designer serialization preserves the artwork. Gallery cards remain
ordinary designer-editable UserControls. Backstage Info/Print and popup content
also remain authored controls; their content and event handlers belong to this
sample. Keep editing these files and resources in place.

Open **Appearance → ControlSamplesWindow.cs → View Designer** to edit the
Control Samples layout. Select the tab control, then click **Lists and trees**
or **Fields and buttons** to edit the controls on that page.
Run the sample and choose **Control Samples → Themed Controls** to see
the live palette, editor states and custom scrollbar. See the
[Control Samples theming guide](../../docs/CONTROL-SAMPLES-THEMING.md).

Run **Control Samples → MDI Workspace** to open a Document and a Report.
Switch between them and try **Document → Append Note** or **Report Tools →
Append Report**. The Report also adds **Select Report Tools** to its group on
the **Window** tab. Use **New Document** or **New Report** to open more of
either type. Maximize a child to show its window buttons beside the ribbon tabs.

Open `MdiWorkspaceForm.cs` in View Designer to edit the parent ribbon and its
WinForms `IsMdiContainer` setting. In `MdiDocumentForm.cs` or `MdiReportForm.cs`,
select the child's merge source in the component tray to edit its contributions.
The parent associates the source with each child before calling `Show()`.

Right-click the ribbon for Simplified Ribbon and customization. The Mouse/Touch
selector changes density independently. `--office2019-light` selects Office 2019;
the old selection-only `--office2019-theme-demo` alias still works, and
`--menu-geometry-demo` adds no tabs.

## Refresh the local package

From the repository root:

```powershell
& winforms/eng/Update-DesignerSample.ps1 -Configuration Debug
```

The refresh preserves authored forms, UserControls, project files and resources.
It rebuilds the selected configuration and verifies that its launch output uses
the freshly packed RibbonKit runtime. Close any previously launched sample and
reopen the solution in Visual Studio afterward. Use the ordinary Debug/Release
output folders. The separate test host runs the feature checks below.

## Verification lives under tests

All former sample checks and profiles now live in
[the dedicated test host](../../tests/RibbonKit.WinForms.DesignerSample.Tests/README.md).
It compiles the real authored sample sources/resources against the same selected
public package. The sample application does not compile or reference that host.

```powershell
& winforms/eng/Test-DesignerSample.ps1 -List
& winforms/eng/Test-DesignerSample.ps1 -Check --verify-sample-isolation
& winforms/eng/Test-DesignerSample.ps1 -Check --verify-theme-gallery
& winforms/eng/Test-DesignerSample.ps1 -Check --verify-office2013-composed
& winforms/eng/Test-DesignerSample.ps1 -Check --verify-mdi
```

To review merge-source authoring, open `MdiDocumentForm.cs` in the Visual Studio
designer and choose **Edit Merge Source…** on `documentSource` in the component
tray. You can also open it through the **Tabs** or **Groups** property. The
preview shows the authored **Document** tab and a **Window** tab with **Notes**
and **Review**. Select a command under either group to preview **Window**. The
child stores the friendly caption in `PreviewTabLabel` and targets
`mdi.window` through `TargetTabId`. Run the MDI sample to see those groups
alongside the workspace's **Documents** group.

Select a button in the merge-source tree and choose **Apply and Edit Click
Handler…** to apply your edits and open the handler in the child form's code.
If you choose **OK**, the selected component is available in Visual Studio's
Properties window, where the Events tab lists its other events.

In the editor property pane, use the **Simplified** category to set command
placement, size, and priority. Set **SimplifiedPlacement** to **Inline** and
check **Simplified** beside **Ribbon preview** to see the contributed command
in the compact row. The preview checkbox is local to the editor.

The ordinary application rejects verification/profile/generator/trace commands
with exit code 2. Use the runner so old automation cannot silently open the sample
and report success. Retired review-tab builders and their UI-only smoke checks
have been removed; focused control regressions remain in tests.

Current theme scope and acceptance belong to the
[themes ledger](../../docs/THEMES-PLAN.md#current-status-and-review-ledger).
Generated-code and offscreen checks remain separate from actual Visual Studio
save/reopen, physical input, desktop material pixels and mixed-monitor review.
