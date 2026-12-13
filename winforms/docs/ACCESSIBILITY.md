# WinForms accessibility parity

The Windows UI Automation provider belongs to RibbonKit.WinForms. WPF is the
behavioral reference. The native runtime has no dependency on WPF, the test
client, Showcase or a designer host. See [F7](M1-STATUS.md#f7-accessibility-review)
for the dated evidence and acceptance limits.

## Gap analysis and implementation order

| Stage | Reference and gap at c421f4d | Native implementation and focused check |
| --- | --- | --- |
| 1. Commands | WPF offers distinct checkbox, radio and split peers. The original WinForms bridge treated both options as buttons and only expanded splits. | Map roles, patterns, state and authored help together. Use the current measured target and existing activation path. Check three-state cycling, radio exclusivity, split primary versus menu, disabled ancestors and inactive tabs. |
| 2. Presentations | WPF traverses the active content, QAT and Simplified row. WinForms exposed Classic groups even when the body was replaced, omitted QAT and only enumerated the File orb. | Enumerate the live tab, group, QAT, File, modal close and Simplified targets. Expose minimized headers as expanders. Check policy changes, overflow and cached actions. |
| 3. Input and scrolling | Native editors, strips and scrollers had input paths without equivalent patterns on the ribbon fragment. | Internal COM Value and Scroll interfaces use the existing editor and scroll paths. Check read-only, length, disabled, independent header/body offsets and end stops. |
| 4. Galleries | A custom inline accessible object existed but tile selection was absent from the custom UIA tree. | Each visible inline or popup list owns its own tile providers and Selection. Check shared selection, focus, commit count, closure and stale popup rejection. |
| 5. Windows and events | The bridge invalidated structure on ordinary refreshes. Focus could be attributed to another surface. Native File and Backstage paths had separate naming and state gaps. | Track identity/order, compare property values, raise selection and focus events and disconnect providers on teardown. Check popup focus return, application menu activation and active page content in another process. |

The read-only reference is [WPF automation](../../src/RibbonKit/Automation/)
and its [behavioral history](../../docs/history/library/19-accessibility.md).
The focused implementation tests are [AccessibilityParityTests](../tests/RibbonKit.WinForms.Tests/AccessibilityParityTests.cs).
The [external client](../tests/RibbonKit.WinForms.NativeTests/AccessibilityChecks.cs)
uses a separate public-API fixture and the Windows automation client.

## Client contract

- Author a stable `Id` per model for cross-run automation. An unspecified ID is
  generated per instance. Item `AccessibleName` overrides the displayed label.
  `AccessibleDescription` supplies help independently of screen tips. The ribbon
  uses the control's `Name` and `AccessibleName`. Supply labels for icon-only commands.
- The tab selector (`ribbon.tabs`) supports Selection. Tabs support SelectionItem.
  Only the selected expanded body contributes docked commands. A collapsed group
  is an ExpandCollapse opener. The minimized chevron (`ribbon.minimize`) supports
  Toggle. A minimized tab can expose a temporary body without changing the
  persisted minimized preference.
- Buttons use Invoke. Checkboxes and toggles use Toggle, including the checkbox
  indeterminate state. Radio buttons use SelectionItem and keep their original
  grouping. A named group can span tabs, so a radio does not report the tab
  selector as its selection container. Split buttons support Invoke and
  ExpandCollapse, plus Toggle when `CheckOnClick` is enabled.
- `ribbon.qat` and `ribbon.simplified` are toolbars. Their overflow openers are
  `ribbon.qat.more` and `ribbon.simplified.more`. References retain their own IDs
  while forwarding command state. Popup roots have separate HWNDs. Search by
  owning process and scope subsequent queries to the active popup. Reacquire
  elements after closing a popup or replacing a presentation.
- Editable Value writes enter the existing native edit transaction. Validation
  and Escape still belong to the editor. Selection-only, compact and QAT
  choosers report a read-only Value and expose ExpandCollapse. The native choice
  list supplies its own navigation and selection.
- Scroll is available on an overflowing ribbon body, tab selector, temporary
  body, vertically scrollable menu or built-in gallery strip. Use the other
  axis's NoScroll or NoAmount sentinel. Header/body arrows expose named Invoke
  actions and disable at the limits. Custom gallery presenters own their
  viewport and reveal behavior. RibbonKit does not infer percentages from
  arbitrary presenter content.
- An inline or popup gallery exposes Selection and tile SelectionItem. Selection
  uses the gallery commit path. A popup and its source have separate runtime IDs.
  A selected, hidden tile stays in the model and is omitted from visible selection.
- A disabled command remains discoverable with IsEnabled false. A hidden,
  inactive or policy-removed command cannot execute through a retained provider.
  Disabling user customization does not disable existing QAT commands. Layout,
  density, QAT placement/visibility and customization permissions still use the
  existing context menu and Options page filters. Disabling Simplified returns
  the tree to Classic. Disabling user minimization removes the chevron.
- The application menu retains its native accessible-object bridge so hosted
  controls and scrollbars retain their HWND providers. Find measured menu rows
  by accessible name and role. Backstage uses native navigation buttons with
  Invoke, a selected description and selection notification. The named navigation
  group (`ribbon.backstage.navigation`) and current page pane
  (`ribbon.backstage.page`) expose the active content without replacing native
  editors. This differs from WPF's navigation Selection/SelectionItem pair.

## Reproduction

From the WinForms directory, run the normal Debug build, the focused cases and
the external client on a Windows desktop.

```powershell
dotnet build RibbonKit.WinForms.sln -c Debug -p:RibbonKitIncludeNet11=true
foreach ($tfm in 'net10.0-windows', 'net11.0-windows') {
    dotnet test tests/RibbonKit.WinForms.Tests -c Debug --no-build -f $tfm -p:RibbonKitIncludeNet11=true --filter 'FullyQualifiedName~AccessibilityParityTests|FullyQualifiedName~NativeProviderBoundaryTests|FullyQualifiedName~HiddenAutomationLifetimeTests|FullyQualifiedName~FeaturePermissionsTests|FullyQualifiedName~RibbonScrollInputTests'
    & "tests/RibbonKit.WinForms.NativeTests/bin/Debug/$tfm/RibbonKit.WinForms.NativeTests.exe" --accessibility
}
```
