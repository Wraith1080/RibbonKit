# WinForms dark themes

Planning opened on 2026-11-29. The proposed first implementation slice is
Office 2024 Dark. [Native theme sequence and review ledger](THEMES-PLAN.md)

## Palette and selection

- Start each dark preset from its native light counterpart. Use the matching
  WPF dark dictionary for color and state references. Keep native layout,
  geometry, popups and animation policy. Add shared appearance roles where the
  first preset exposes a missing role. [WPF dark palette decisions](../../docs/history/library/05-application-menu-localization-and-snapshots.md#349-darkblack-variants-for-every-generation--2026-08-0102)
- Append `RibbonBuiltInTheme` values and immutable `RibbonThemes` presets as
  each variant lands. Keep the existing `Theme` / `BuiltInTheme` precedence,
  direct assignment, application Reset and designer serialization. Color choice
  stays per ribbon. Verify two forms can display different palettes in one process.
- Give each sample a Dark Mode toggle beside its existing theme and caption
  choices. Keep the selected family, explicit accent, caption coloring, QAT
  recolor mode and requested material when toggling the palette. Enable the
  toggle for built-ins with a dark counterpart. Application theme uses its own
  palette. Save the preference through each sample's existing persistence path
  where available. Older settings default to light.
- Keep Backstage pages and documents under host control. The samples can
  coordinate their own window surroundings and status bars with the palette.
  Use the shared theme for library-owned Backstage, Options, popups and KeyTips.
  Use the generation's neutral Backstage rail in dark mode and retain accent on
  intended markers and state feedback.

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
