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

- Offer an opt-in helper that a custom page or popup can call from
  `OnRibbonAppearanceChanged`. Walk descendants through nested containers,
  including table and flow layouts. Let the caller exclude a control or
  subtree to preserve authored colors and artwork.
- Start with background and foreground roles for labels, TextBoxes,
  ComboBoxes, buttons, checkboxes, radio buttons and group boxes. Keep
  layout containers responsible for their existing layout and leave
  scrollbar painting to Windows.
- Make custom border and other chrome painting opt-in. A native TextBox
  can use an inset, borderless editor with a separate painted frame.
  A fully themed ComboBox needs paint for its arrow and choice rows.
  [TextBox frame example](DROPDOWN-CONTENT-PLAN.md#themed-textbox-borders-in-custom-popups)
- Verify nested and excluded controls, Light/Dark and tinted-palette changes,
  hidden pages, popup animation handoff, native control identity, selection,
  and keyboard input. Exercise the helper in the Info, Print and Paste
  options samples. This helper is a separate follow-up to the palette work.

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
3. Keep Solid, Mica and Acrylic independent of the palette. Start with Solid
   and check effective material composition and fallback in Windows light and
   dark settings. Review caption/QAT readability and Backstage transitions.
   The documented DWM dark-frame setting follows Windows as a per-window opt-in.
   WinForms `Application.SetColorMode` sets the application's startup preference.
   Keep those settings separate from RibbonKit's live per-ribbon selection.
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
  applicable. Localization and RTL follow the dark palette phase.
