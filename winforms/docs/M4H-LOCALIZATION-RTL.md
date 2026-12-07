# M4H localization and right-to-left layout

RibbonKit resolves built-in text from English and Arabic resources. The
application continues to own its tab and command labels, KeyTips, accessible
names, page controls and stable IDs. Localize those as ordinary WinForms content.

## Host integration

Set the UI culture on the owning UI thread and ask RibbonKit to refresh its
current surfaces. Set the ribbon's layout direction independently.

```csharp
using System.Globalization;
using RibbonKit.WinForms;

CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar-SA");
ribbon.RightToLeft = RightToLeft.Yes;
RibbonLocalization.Refresh();
```

Leave `RightToLeft` at `Inherit` to follow the ribbon's WinForms parent.
Use `Yes` or `No` to override the direction locally. The ribbon uses measured
physical bounds for both directions, including split targets, scroll controls,
Quick Access, File surfaces, galleries, customization pages and popup placement.
The integrated RibbonForm caption places Close, Maximize and Minimize on the
left in RTL while the Office 2007 Orb sits at the right. The caption and native
hit test use the same button bounds. Built-in ribbon fields and choice lists
follow the ribbon's direction. A hosted editor can follow its own container or
explicitly set `RightToLeft.No` inside an RTL page.

To supply different built-in text, assign `RibbonLocalization.Provider` an
`IRibbonLocalizationProvider`. The provider receives a resource key and the
current UI culture. Return null for keys that should use the embedded resources.
Resources resolve through the requested culture, its parent and neutral English.
The [English resource table](../src/RibbonKit.WinForms/Localization/Strings.resx)
lists the keys and format arguments. Replacing the provider refreshes surfaces
on the calling UI thread. Call `RibbonLocalization.Refresh()` on any other UI
thread that presents a ribbon, or after changing the provider's values in place.

The default `FileMenu.Text` follows the current culture. An explicitly assigned
value is application text and serializes even if it equals the neutral default.
Reset the property in the designer to restore the localized default. For custom
renderers, `RibbonPaintContext.RightToLeft` supplies reading order; the bounds
already reflect the physical positions.

## Application-owned surfaces

Implement `IRibbonLocalizationAware.OnRibbonLocalizationChanged` in a custom
Backstage page, Options page, dropdown control or gallery presenter to receive
the effective `UICulture`, `RightToLeft` and `Surface`. The method runs on the
ribbon's UI thread on first presentation and on live changes. Retained controls
can receive it while hidden or before parent or handle creation. Apply it to
the application's labels and layout, preserving any individual direction or
text overrides the application needs. `IRibbonAppearanceAware` still receives
palette changes through its existing callback.

Gallery presenters also receive the current culture and direction on
`RibbonGalleryPresenterContext` during `Synchronize`. Mirror the presenter's own
tile bounds and interpret Left and Right as physical directions in `Navigate`.
RibbonKit mirrors the surrounding utility controls and uses the presenter
bounds for input and accessibility.

## Review

Open **Control Samples → Themed Controls** in either native sample. **RTL ribbon**
changes ribbon placement. The language selector changes the built-in ribbon
text. **Right-to-left** changes the direction of the native control examples.
**Fields and buttons** includes an inherited text field and an explicit LTR
field for mixed-direction text.

The package-only check is `--verify-localization-rtl` in
`eng/Test-DesignerSample.ps1`. Run it once per framework after refreshing the
Designer Sample with `-IncludeNet11`.

## Verification on 2026-11-30

- The native Debug solution built with both target frameworks enabled. The
  in-place Designer Sample refresh verified that each launch output references
  its matching package.
- The package-only Designer Sample passed the localization and Control Samples
  checks at 120 DPI on .NET 10.0.15 and .NET 11.0.0. The localization check
  exercised all seven theme families in light and dark with English and Arabic,
  and retained the mixed-direction fields' handles, binding, text and selection.
- VSTest timed out connecting to its test host. Direct execution of the focused
  test assertions passed 117 of 118 cases on each runtime. The remaining group
  flyout customization-context assertion also failed on an isolated build of
  handoff commit 4ba936e on both runtimes. The new assertions passed, including
  keyboard and KeyTips, live Application Menu and Backstage mirroring,
  submenu edge placement, provider fallback and native editor retention.
- Interactive visual acceptance across the palettes, Visual Studio designer
  review, physical IME input and movement across mixed-DPI monitors remain open.

## Follow-up verification on 2026-12-01

- The native Debug solution and package refresh passed with .NET 10 and
  .NET 11 enabled. On both runtimes the package-only localization and gallery /
  Backstage geometry checks passed at 120 DPI. The localization check also
  verified the sample Backstage editor's mirrored table, the gallery's card
  order and retention of its HWND during a live direction change.
- Direct STA execution passed 97 focused assertions on each runtime. The
  checks cover notification of hidden and visible hosted content, native editor
  reading order and retained state, mirrored caption hit targets around the
  Office 2007 Orb, and the Classic, Quick Access and Simplified customization
  layouts.
- The separate package Options Tree check still reports `Reset replaced native
  tree ownership` on both runtimes. The same failure reproduced with the
  pre-follow-up package. Physical focus and IME input, interactive theme review,
  mixed-monitor DPI and Visual Studio designer review remain open.

## Combo boxes and material opening on 2026-12-02

An editable combo follows RibbonKit's measured text slot. The outer combo
keeps its physical client coordinates while its native EDIT handles reading
order and alignment. This avoids reserving a second button gutter on an RTL
flip. The ribbon retains the editor subtree through its native handle rebuild.
Simplified More Commands takes its arrow color from the body palette when the
caption is colored. [Material Backstage preparation](BACKSTAGE-PAGE-MOTION.md#office-2010-aero-with-a-material-backdrop---2026-11-27)
now uses the same directional offset as the first animated frame.

The dual-target Debug build and 53 focused STA assertions per runtime passed.
The 120 DPI package-only Designer Sample passed localization and combo layout
on .NET 10 and .NET 11. Native EDIT renders showed `Aptos` and `10` aligned to
the right in RTL and restored to the left in Compact and Touch with stable
handles. The Backstage checks verified positions and paint timing at frame zero.
Continuous desktop compositor capture remains separate.

The authored Designer Sample Home font and size fields are read-only. A check
that switched them to editable missed a separate direction-change regression.
Read-only fields now set the native button and reading direction directly. This
keeps the client origin and width stable instead of adding a native scrollbar
gutter beside the painted ribbon gutter. The package check now verifies the
rendered authored read-only fields first, then exercises editable mode.
Follow-up verification used .NET 10 only. The Debug build, 37 direct STA
assertions, and packaged localization and combo layout checks at 120 DPI passed.
VSTest timed out connecting to its test host.

## Visual review follow-up on 2026-12-03

The user reviewed localization, RTL and dark mode in both native samples.
Illustrated Mouse/Touch titles now mirror with their description and icon.
The Designer Sample's Paste popup uses the existing localization callback
with table and flow layout. Showcase Backstage uses the shared themed editor
frames and scroll host. The Application Menu's inner frame follows the
leading edge, and the default heading in modern dark palettes uses the
pane's fill.

The Edit Ribbon theme preview, Edit Application Menu and Edit Backstage
have a **Preview right-to-left** checkbox. This only affects the detached
preview. Ribbon and Backstage preview text uses a display-compatible drawing
surface for glyph smoothing. Edit Application Menu has a larger framed layout
and corrected labels. Edit Backstage starts with a wider tree pane.

The .NET 10 Debug build and 245 focused checks passed. The refreshed Designer
Sample passed its package localization and Application Menu checks at 120 DPI.
The captures show the Mouse/Touch title beside its icon and the Paste layout
mirrored in RTL. The custom-dropdown QAT keyboard check failed at the same
inactive-tab assertion on the baseline and the refreshed package. The older
input-mode check's typed SVG resource assertion predates the sample's string
resources.

**Accepted and complete on 2026-12-03.** The user confirmed the updated visuals
and keyboard focus in the Designer Sample and Showcase, then accepted the
Backstage navigation follow-up and closed M4H.
