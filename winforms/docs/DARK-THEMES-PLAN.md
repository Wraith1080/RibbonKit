# WinForms dark themes

Planning opened on 2026-11-29. Office 2024 is the first theme with a supported
dark palette. [Native theme sequence and review ledger](THEMES-PLAN.md)

## Palette and selection

- Start each dark preset from its native light counterpart. Use the matching
  WPF dark dictionary for color and state references. Keep native layout,
  geometry, popups and animation policy. Add shared appearance roles where the
  first preset exposes a missing role. [WPF dark palette decisions](../../docs/history/library/05-application-menu-localization-and-snapshots.md#349-darkblack-variants-for-every-generation--2026-08-0102)
- `RibbonControl.DarkMode` is a per-ribbon preference independent of the
  `BuiltInTheme` value. Supported families select either palette through the
  same theme identity. All seven built-in families and the default application
  palette support the toggle.
  A custom application palette retains its authored colors. Applications
  composing their own accent can use `RibbonThemes.GetPalette`. Windows Forms
  serializes the mode as a separate boolean property.
- Give each sample a Dark Mode toggle beside its existing theme and caption
  choices. Keep the selected family, explicit accent, caption coloring, QAT
  recolor mode and requested material when toggling the palette. Enable the
  toggle for families with a dark counterpart. Showcase saves the mode with
  its existing preferences. Older settings default to light.
- Keep Backstage pages and documents under host control. The samples can
  coordinate their own window surroundings and status bars with the palette.
  Use the shared theme for library-owned Backstage, Options, popups and KeyTips.
  Use the generation's neutral Backstage rail in dark mode and retain accent on
  intended markers and state feedback.
- Custom Backstage pages, dropdown bodies, gallery presenters, Options dialogs
  and custom pages in the shared Customize dialog can opt into appearance
  updates and use the effective background for their particular host.
  [Hosted control contract](../README.md#theme-notifications-for-hosted-controls)

### Planned theming helper for hosted WinForms controls

The first pass precedes M4H localization and RTL. Broader control support is
scheduled after M4H.

1. **Apply native control colors.** Use `RibbonContentTheming.Apply(root, appearance)`
   entry point in the library for use from `OnRibbonAppearanceChanged`. Use the
   supplied `RibbonContentAppearance` for the host surface and its theme roles
   for fields and buttons. A dark palette can still host a silver or light
   page, as in Office 2007 and 2010 Black. Start with `Label`, `TextBox`,
   `ComboBox`, `NumericUpDown`, `Button`, `CheckBox`, `RadioButton` and
   `GroupBox`. Apply basic colors to `ListBox`, `CheckedListBox`, `ListView`,
   `TreeView` and `TabPage`. Walk existing descendants through panels, table and flow
   layouts. The optional exclusion predicate skips a whole subtree, including
   self-theming controls and custom artwork. Exclusions skip direct writes.
   Inherited WinForms colors still resolve through the parent, so an excluded
   control owns any colors it needs to keep independent. Preserve transparent
   containers, allow repeated calls before handle creation and preserve layout,
   value, bindings and input. The opt-in tab-page fill replaces the visual-style
   page backing. Header rendering and owner-draw modes retain their current
   settings. The caller can reapply the current appearance after adding children.
2. **Keep border painting opt-in.** Use the existing inset TextBox frame in the
   Paste options presenter as the first example. Apply independent editor fill,
   text and border roles, and use the same panel paint for the opening snapshot
   and settled popup. The application authors the frame and editor inset. The
   helper can use flat button chrome when the app has already opted into it.
   Keep native ComboBox arrows, choice lists and scrollbars under Windows and
   let custom ComboBoxes continue to own their painted chrome.
   [TextBox frame example](DROPDOWN-CONTENT-PLAN.md#themed-textbox-borders-in-custom-popups)
3. **Verify direction and host integration.** Leave `RightToLeft`, mirroring,
   text alignment, anchoring, tab order and arrow or scrollbar placement with
   WinForms and the host. Any shared frame paint uses symmetric, DPI-scaled
   insets. Check LTR and RTL parents, an inherited RTL field, and an explicit
   LTR editor inside an RTL page using mixed-direction content. Use Designer
   Sample Info, Print and Paste options and a Showcase custom Customize page to
   exercise the helper. Verify nested and excluded children, pre-handle calls,
   Light/Dark and accent changes including a light legacy surface on a dark
   palette, hidden Backstage pages, and popup opening versus settled paint at
   normal and scaled DPI. Check handle identity, binding, value, selection and
   keyboard focus through a palette change.

The first pass is implemented and wired into Designer Sample Info, Print and
Paste options, plus Showcase Backstage and the custom Customize page. The 43
focused tests passed, including RTL inheritance, an explicit LTR editor, native
list handles and scroll position, and retained bindings. At 120 DPI the packaged
Designer Sample verified palette changes and the Paste options border during
active opening and after handoff. The offscreen Showcase verified the Info and
Print callbacks. Both samples built in Debug and Release.

#### Common WinForms control inventory

Use the first-pass controls to cover the existing sample pages. The other entries
identify candidates and the WinForms painting boundaries to check before adding
support. [WinForms controls by function](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/windows-forms-controls-by-function)

| Controls | Appearance RibbonKit can provide | Proposed support |
| --- | --- | --- |
| `UserControl`, custom Options `Form` | Host background and default text color in the client area. | First pass |
| `Panel`, `FlowLayoutPanel`, `TableLayoutPanel`, `GroupBox` | Surface and text colors. A custom group or panel outline uses an explicit paint hook. Preserve transparent containers. | First pass |
| `Label` | Text and optional opaque background. | First pass |
| `TextBox` | Editor surface and text. An authored panel can paint a themed frame around the native field. | First pass with an opt-in frame example |
| `ComboBox`, `NumericUpDown` | Editor surface and text. Custom arrow, spin button, frame and ComboBox list row styling have distinct paint paths. | First pass for field colors |
| `Button`, `CheckBox`, `RadioButton` | Caption and background where the configured style allows it. An already flat control exposes border and mouse or checked-state colors. | First pass |
| `ListBox`, `CheckedListBox`, `ListView`, `TreeView` | Basic list surface and text. Full selection, glyph, item or header styling depends on the control. `ListBox`, `ListView`, and `TreeView` have owner-draw options. `CheckedListBox` keeps its built-in item drawing. | First pass for basic colors. Owner draw after RTL. |
| `TabPage`, `TabControl` | Page surface and text through the page. Tab headers have a separate owner-draw path. | First pass for page colors. Custom headers after RTL. |
| `LinkLabel` | Label surface plus normal, active, visited and disabled link colors. | After RTL |
| `MaskedTextBox`, `DomainUpDown` | Editor surface and text. Native mask and spin behavior stay in place. | After RTL |
| `SplitContainer` and its `SplitterPanel`s, `Splitter`, `PictureBox`, `PrintPreviewControl` | Client or surrounding surface where supported. Keep application image and document colors. | After RTL |
| `RichTextBox` | Editor background on opt-in. The application controls the document's rich-text colors and formatting. | After RTL |
| `DataGridView` | Grid lines, empty area and default cell, row, alternating-row, header and selection styles. Respect explicit application styles. Native visual styles can override header colors. | After RTL |
| `PropertyGrid` | Property view, help and command colors, plus category and separator colors. Nested editors and the toolbar have their own paint paths. | After RTL |
| `ToolStrip`, `MenuStrip`, `ContextMenuStrip`, `StatusStrip` | Strip and item backgrounds, text, borders, separators and interaction states through a per-control renderer. Embedded editors can use the normal field colors. | After RTL |
| `ToolTip` | Text, background and border with owner draw. | After RTL |
| `DateTimePicker`, `MonthCalendar`, `TrackBar`, `ProgressBar` | Calendar color settings and surrounding surfaces where Windows honors them. Theme-specific slider and progress chrome would need separate rendering. | Assess after RTL with visual styles enabled |

Keep native scrollbars, common system dialogs and embedded web content under
their current owners. Use the app's own appearance callback for custom renderers
and application artwork. [Owner drawing](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/controls-with-built-in-owner-drawing-support) ·
[DataGridView styles](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/cell-styles-in-the-windows-forms-datagridview-control) ·
[ToolStrip renderers](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/how-to-customize-colors-in-toolstrip-applications)

#### Themed vertical scrollbar prototype

The ListBox uses a window scrollbar. `WM_CTLCOLORSCROLLBAR` only applies to
separate child scrollbar controls, and the legacy flat-scrollbar APIs are
unavailable in version 6 of the Windows common controls. WinForms' startup
color mode is application-wide. [Scrollbar color message](https://learn.microsoft.com/en-us/windows/win32/controls/wm-ctlcolorscrollbar) ·
[Flat scrollbar support](https://learn.microsoft.com/en-us/windows/win32/api/commctrl/nf-commctrl-flatsb_setscrollprop) ·
[WinForms color mode](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.application.setcolormode)

In an offscreen .NET 10 WinForms probe, changing `TopIndex` brought back the
bar after `ShowScrollBar` hid it. A clipping viewport kept the native bar
outside the visible list on the right in LTR and on the left in RTL. The
native range, `TopIndex` and window handle remained available.

`RibbonThemedScrollHost` uses that viewport with a `ListBox`, `CheckedListBox`,
`TreeView`, ungrouped Details-view `ListView` or multiline `TextBox` configured
for vertical scrolling. The painted track and thumb use the current palette.
Dragging or clicking the track moves the native viewport. The stock control
continues to own selection, binding, native wheel and keyboard input. High
contrast and horizontal scrolling use the system bars. The companion is mouse
operable and adds no tab stop. Dedicated scrollbar UI Automation and mixed-DPI
desktop review remain open.

`ScrollButtonVisibility` lets a host follow its theme or explicitly show or
hide the vertical arrows. Office 2007 and 2010 show both buttons by default.
Each button sends one native line-scroll action on press and repeats while held
over its target. Track clicks and thumb travel use the space between the end
buttons. The Control Samples toolbar lets reviewers switch all three modes.
On 2026-12-03, the user confirmed that the scrollbar arrows and visibility
selector worked as expected in Control Samples.

[ShowScrollBar](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-showscrollbar) ·
[GetScrollInfo](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getscrollinfo) ·
[ListBox.TopIndex](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.listbox.topindex)

Both native samples open the window via **Control Samples → Themed Controls**.
Its two side-by-side groups cover the list, tree, and field variants plus the first-pass
containers, labels and buttons. The window subscribes to `RibbonControl.ThemeChanged`
and reapplies the effective palette while it stays open. Switch direction and
change the list size in the window to review layout and thumb behavior.

Hosted lists and trees use the palette's list-well background. The helper samples
the midpoint when a native control needs a solid color. The opt-in
`RibbonContentFrame` draws editor and list outlines, and the sample groups, tabs,
buttons and scrollbar thumbs follow the theme's corner radius. The selected tab
shares its outline with the page. The field row uses consistent insets, larger
spin buttons and antialiased radio indicators through the helper.

All 60 focused tests passed. They include coalesced palette updates, page clicks,
thumb drag, range changes, native handles and retained selection. Both samples
passed the offscreen check at 120 DPI for live palette changes, retained editor
values, field alignment, spin clicks, tab joins and scrollbar removal. The
`--verify-control-samples-desktop` check also verifies the actual Windows repaint
at 120 DPI. It checks for stray pixels around the radio labels and numeric value
and verifies the tab frame edges in both directions. Debug and Release builds
passed. On 2026-11-30, the user confirmed that Themed Controls worked in live
review after the numeric, radio and RTL tab paint fixes. Manual review in Visual
Studio remains open.

The December 2 follow-up buffers the selection paint that Windows sends while
opening a combo list, keeps that list clear of the field outline when it fits,
and limits focus repaints to the outline. The sample paints the spinner child
once per update and buffers mirrored tab painting in physical coordinates.
TreeView and ListView opt into native mirroring for nodes and columns. The
scroll host continues to position its themed rail from the native scrollbar.
The .NET 10 Debug build, 19 focused assertions, and packaged Control Samples
checks passed at 120 DPI. Repeated combo opening and closing matched the
settled field in all 216 sampled desktop frames across both directions.

`RibbonContentTheming.ApplyChrome` now exposes the sample chrome to applications.
Both samples apply it to their existing controls. It paints standard buttons,
radio indicators, group outlines, standard top-aligned tabs, selection-only
combo boxes and numeric spinners. `Apply` remains the palette-only entry point.
`RibbonContentFrame` and `RibbonThemedScrollHost` provide opt-in field outlines
and vertical scrollbars. The packaged Control Samples passed offscreen and on
the desktop at 120 DPI on .NET 10. The checks cover repainting, native input,
retained values, tab joins and mirrored list and tree content.

On 2026-12-02, the user approved the appearance of the Designer Sample's
updated Info and Print Backstage pages, including their themed fields and
scrollable layouts.

### Hover states for themed controls

The first slice covers the editor and tab surfaces in Control Samples. An
inset editor's frame highlights when the pointer crosses the frame or its
native field. Focus takes precedence. Selection-only combo boxes use the
palette's hover fill for the arrow and its pressed fill while the list is
open. Unselected tab headers use the theme's header hover fill and keep
native hit testing. The selected tab stays connected to the page. The
spinner's existing upper and lower button states participate in the same
review.

On 2026-12-03, Showcase and the packaged Designer Sample passed the .NET 10
Control Samples checks at 120 DPI. Native mouse messages verified hover entry
and exit, focus precedence, open and disabled combo states, spinner halves,
and tab paint in LTR and RTL. The checks preserved native values and the
selected tab's connection to the page. Manual pointer and high-contrast
review remain open.

The combo arrow and spinner buttons use small rounded corners in Office 2024,
2024 Flat, 2010 and 2007. The Flat and legacy presets outline each button, and
the legacy presets reuse their Options button gradients at rest. Showcase's
single-line Backstage frames grow to fit the native editor height and padding.

The Control Samples toolbar and fields tab use the same hosted checkbox paint.
The neutral checkbox plate has rounded corners in Office 2024, 2024 Flat, 2010
and 2007, and square corners in 2021, 2019 and 2013. The toolbar's language
chooser uses a compact version of the same combo frame. In Office 2007 and
2010, hovering a radio button fills its circle with the theme's hover gradient.

The next slice covers list and tree rows and Details-view column headers.
Keep native selection and input behavior. Include scrolling under a
stationary pointer when reviewing those surfaces.

Review Office 2007 Blue and Office 2010 Blue with their gradient chrome, Office
2013, 2019 and 2021 with their square chrome, and Office 2024 Light and Office
2024 Flat with their own border and corner treatments. Check each family's
light and dark palettes, accent colors, and both directions. Include mouse
entry and exit, open combo lists, and high contrast in the review.

## Implementation order

| Slice | Review focus |
| --- | --- |
| 1. Office 2024 Dark | Establish dark color roles across the ribbon, QAT, messages, floating menus and Modern Backstage. Cover built-in dialogs, editor states and Solid/material behavior here so later palettes reuse the same paths. [WPF 2024 Dark tokens](../../src/RibbonKit/Themes/Tokens.Office2024.Dark.xaml) |
| 2. Office 2024 Flat Dark | Preserve stronger outlines, softer body shadow and shadowless floating popups. Calibrate state borders on dark fills. [WPF Flat Dark tokens](../../src/RibbonKit/Themes/Tokens.Office2024Flat.Dark.xaml) |
| 3. Office 2019 Dark and Office 2021 Dark | Square chrome and Classic Backstage. Check the filled 2019 selection and the 2021 underlines, lower-edge shadow, below-ribbon QAT and attached message panel separately. [2019 tokens](../../src/RibbonKit/Themes/Tokens.Office2019.Dark.xaml), [2021 tokens](../../src/RibbonKit/Themes/Tokens.Office2021.Dark.xaml) |
| 4. Office 2013 Dark Gray | Keep the connected selected tab and square frame. Check the accent-colored File button and neutral Classic rail. [WPF 2013 Dark tokens](../../src/RibbonKit/Themes/Tokens.Office2013.Dark.xaml) |
| 5. Office 2010 Black and Office 2007 Black | Keep the silver-gray command wells and dark text under black chrome. Preserve the distinct amber states, rectangular File button or Orb, family-specific File surfaces and optional Aero frame. Review each family separately. [2010 tokens](../../src/RibbonKit/Themes/Tokens.Office2010.Dark.xaml), [2007 tokens](../../src/RibbonKit/Themes/Tokens.Office2007.Dark.xaml) |

## Office 2024 Dark first slice

1. Inventory hard-coded light colors in the live WinForms paint paths. Cover
   caption and tabs, Classic/Simplified body, all QAT placements, message actions,
   Backstage, editors, and command/group/gallery/choice popups. Include Options
   navigation, tree, fields, lists and buttons, plus the icon picker. Check
   disabled, hover, pressed, checked, open, selected and keyboard-focus states
   against their rendered surfaces. [Appearance role inventory](M4I2-APPEARANCE-INVENTORY.md)
2. Reproduce native TextBox and editable ComboBox states on actual HWNDs.
   Windows supplies the disabled EDIT foreground. If native gray has poor
   contrast, choose a readable disabled-field background. Check read-only and
   enabled colors, focus, selection, caret and IME. Preserve the editor HWND,
   value and selection through palette changes. [Microsoft EDIT color behavior](https://learn.microsoft.com/en-us/windows/win32/controls/wm-ctlcolorstatic)
3. Keep the Solid, Mica and Acrylic preference independent of palette selection.
   Check effective material composition and fallback in Windows light and dark
   settings, including caption/QAT readability and Backstage transitions.
   RibbonForm uses a per-window DWM setting for its active material. WinForms
   `Application.SetColorMode` controls the application's startup preference.
   [DWM window attributes](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute), [WinForms color mode](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.application.setcolormode?view=windowsdesktop-10.0)
4. Connect both permanent samples and the designer after the preset works in
   an independent consumer. Verify designer preview and generated code use the
   new palette. Check switching, Reset and startup restore against authored state.

### Office 2024 implementation and evidence

Dark Mode is available in **View > Colors** in both native samples. The theme
gallery uses a single Office 2024 tile, and Showcase restores the toggle with
its saved appearance. The library adds dark roles for command surfaces, menus,
Backstage, Options, native EDIT backing, messages and keyboard badges. A
translucent header tint keeps ink readable over the requested material. The
library-owned Options dialogs use the native caption and text color attributes
on Windows 11. [DWM caption and text color attributes](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute)

Normal Debug builds passed. The focused in-process xUnit selection passed
239 of 242 cases. The three integrated caption-button alpha failures also
reproduced on `3fdb5e2` before the toggle changes. The Office 2021 Backstage
caption regressions passed. New coverage includes independent ribbon instances,
96/120/144/192 DPI paint, existing editor handles and selection across palette
switches, and native designer boolean serialization and preview.

The offscreen Showcase check restored the dark toggle, accent and caption
preference on startup. The package-only Designer Sample passed the dark toggle,
light restore, and native content retention checks at 120 DPI. The permanent
sample was refreshed in place with `0.1.0-designer.local20261129T083343907Z`.
The two sample captures and result logs are under
`artifacts/office2024-dark/20261129-153537-491/`.

Live review remains open for desktop material composition, native editor input,
high contrast, actual Visual Studio and mixed-monitor DPI.

The focused hosted-content and Options run passed 261 of 262 cases. The
customization context-menu test reproduced its combined-run failure on
`3fdb5e2` and passed in isolation on both builds. New tests cover hidden
controls, legacy gradient fills, and live dialog changes that retain the
selection and pending edits. The packaged Designer Sample verified the initial
palette and both Dark Mode transitions for custom Backstage and Options pages.

## Office 2024 Flat Dark

The Office 2024 Flat tile uses the existing **View > Colors > Dark Mode**
toggle. The Flat palette reuses Office 2024 Dark's fills and text colors.
It applies stronger outer and active-state outlines, a softer body shadow,
and shadowless popups. Modern Backstage keeps Flat's page frame and selected
row outline. Both Showcase pages, Info and Print, apply the hosted appearance
to their own controls. Their native scrollbar and spinner chrome retain
Windows styling.

The normal Debug builds and 120 focused cases passed, including outline and
surface paint at 96, 120, 144 and 192 DPI, native editor retention, designer
preview, serialization and theme Undo/Redo. The package-only Designer Sample checked the
Flat tile, light restore, retained native content and the Paste options palette.
The offscreen Showcase check restored the Flat Dark preference with its accent
and caption settings and verified that both Backstage pages received the palette
and retained their editor handles, notes and print selection. Captures and logs
are under `artifacts/office2024-flat-dark/20261129T134841817Z/`.
The Designer Sample Dark Mode toggle passed live review after refreshing its
local package and launch output.
Live desktop, Visual Studio and mixed-monitor review remain open.

## Office 2019 Dark and Office 2021 Dark

Both themes use the existing **View > Colors > Dark Mode** toggle. Office 2019
keeps its filled selected tab and square frame. Office 2021 keeps its selected
tab underline, lower-edge shadow, and the seams of the below-ribbon Quick
Access Toolbar and attached message panel. Both Classic Backstage presets use
a neutral dark navigation rail and page, including with an explicit accent.

Normal Debug builds and all 170 focused cases passed. The cases include
96/120/144/192 DPI paint, Classic and Simplified ribbon layouts, native editor
handles and selection, and WinForms designer preview and serialization. The
offscreen Showcase check verified saved appearance. The packaged Designer
Sample verified toolbar toggles and hosted Backstage colors and values at
120 DPI. Both its Debug and Release launch outputs passed toggle checks with
`0.1.0-designer.local20261129T142523190Z`. Captures and logs are under
`artifacts/classic-office-dark/20261129T142553441Z/`.

Live desktop, Visual Studio and mixed-monitor review remain open.

## Office 2013 Dark Gray

The existing Office 2013 tile uses **View > Colors > Dark Mode**. The gray
selected tab connects to the square ribbon frame. File stays accent-filled and
chooses readable ink for its active fills. Classic Backstage uses a neutral
gray rail and page with the default or a custom accent.

All 194 focused xUnit cases passed. Coverage includes the tab-to-body opening
at 96/120/144/192 DPI, File states and contrast, retained native editor
handles and selection, and designer previews and serialization. The offscreen
Showcase check verified startup restore. The package-only Designer Sample
verified the Backstage rail and hosted editor colors and values at 120 DPI.
The permanent Designer Sample was refreshed with
`0.1.0-designer.local20261129T144242897Z`, and both Debug and Release launch
outputs passed the toggle check. NuGet could not retrieve audit data during
the Designer Sample restore. Captures and logs are under
`artifacts/office2013-dark/20261129T144118511Z/`.

Live desktop, Visual Studio and mixed-monitor review remain open.

## Office 2010 Black and Office 2007 Black

Select either Blue theme tile and turn on **View > Colors > Dark Mode**. Both
Black palettes pair dark chrome with silver command wells and dark command
ink. Their amber states, File shape, Quick Access geometry and Aero options
follow their respective families. Office 2010 keeps its rectangular File
button and below-tabs Backstage. Office 2007 keeps its Orb, framed groups and
framed Backstage with a creased header. Both File Application Menus use dark
columns and light ink, with dark ink on amber highlights. Hosted controls
receive the foreground for their actual surface and can distinguish the dark
File pane from a light Backstage page or command popup.

All 208 focused xUnit cases passed. They cover File menu states and surface
ink, Aero band paint at 96/120/144/192 DPI, native editors, hosted appearance
notifications and designer preview and serialization. The offscreen Showcase
check verified startup restore of the palette, frame and File preferences.
The packaged Designer Sample verified both Backstage routes with Aero at 120
DPI, and the Debug and Release builds both opened each Black Application Menu.
The local package is `0.1.0-designer.local20261129T145511693Z`. NuGet could not
retrieve audit data during the Designer Sample restore. Captures and logs are
under `artifacts/legacy-office-black/20261129T145430192Z/`.

Live desktop, Visual Studio and mixed-monitor review remain open.

## Native material palette and Office 2007 opening

RibbonForm applies the effective ribbon palette to its active Mica or Acrylic
backdrop through a per-window DWM attribute. Changing the palette keeps the same
window, material and open Backstage page. Office 2007 prepares the first pane
position before publishing it over native material and presents the captured
document as an opaque child during the opening fade.

On December 2, the .NET 10 desktop check observed light, dark and restored
light material in an already-open Backstage for both Mica and Acrylic. Twenty-four
Office 2007 Acrylic plus Aero openings immediately following a Home tab change
ran across the light and dark palettes. No white frame was sampled in that run.
The intermittent flash was also absent in the initial reproduction attempt,
so its original cause remains unconfirmed.

All 57 focused .NET 10 tests passed, along with the packaged localization/RTL
and Office 2007 Backstage checks. The broader appearance-color and Designer
Sample Aero checks reproduced their QAT-contrast and theme-tile failures on
the starting commit, `b703c74`.

## Verification for each slice

- Run focused palette, state paint and layout checks at 96, 120, 144 and 192 DPI.
  Compare with the corresponding light preset for layout and command behavior.
  Check that switching palettes retains native controls and preferences.
- Build the affected native projects in normal Debug. Check an independent
  package consumer, both sample entry points, and the designer serialization
  and Undo/Redo paths for each added preset.
- Record offscreen paint, actual HWND and live reviews separately. Live review
  covers caption and backdrop composition, native editor input, high contrast,
  Backstage and popup motion, plus Visual Studio and mixed-monitor DPI where
  applicable. The hosted-control theming helper precedes localization and RTL.
