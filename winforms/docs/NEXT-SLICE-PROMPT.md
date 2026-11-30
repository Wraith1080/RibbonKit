# M4H starting prompt for WinForms localization and RTL

Implement [M4H localization and right-to-left support](M4-STATUS.md#remaining-slices)
in native RibbonKit.WinForms. Start in the Windows checkout of **Professional
Ribbon Custom Control for WPF**, on `codex/Ribbonkit-Winform`. At handoff the
working tree was clean at `4ba936e` (`Winform + WPF Add net 11 Target`). Verify the
current branch, HEAD, and `git status --short` before editing. Preserve user
changes and leave commits and pushes to the user. This slice is under `winforms/`.

Read the [native plan](../../docs/21-NATIVE-WINFORMS-PLAN.md), the
[theme review ledger](THEMES-PLAN.md#current-status-and-review-ledger), and the
[hosted-control theming plan](DARK-THEMES-PLAN.md#planned-theming-helper-for-hosted-winforms-controls).
Use WPF's [localization provider](../../src/RibbonKit/Localization/RibbonLocalization.cs),
[strings](../../src/RibbonKit/Resources/Strings.resx), and
[RTL Backstage tests](../../tests/RibbonKit.Tests/RtlBackstageWindowTests.cs) as
read-only references for behavior and translations. Start from the native
implementation and its existing tests.

1. Inventory the built-in strings and the geometry that assumes left-to-right.
   Establish a small baseline for the ribbon, an owned popup, and a native
   editor. Implement localization and geometry in reviewable increments.
2. Move library-owned text into resources with an English fallback and a
   host override. Cover File and Backstage chrome, More/overflow, Quick Access,
   ScreenTips, Options and Customize, and library-provided accessible names.
   Refresh live surfaces when the effective language changes, including text
   measurement. Applications retain ownership of their authored text and IDs.
3. Resolve direction through WinForms conventions and use one layout geometry
   for painting, hit testing, focus, and automation. Mirror tabs and scroll
   controls, Classic and Simplified command placement, Quick Access, Application
   Menu and Backstage, and directional popup and submenu placement. Flip
   directional indicators and left/right navigation where their meaning follows
   the layout. Verify placement against working-area edges and preserve native
   caption, resize, and hosted popup behavior.
4. Keep native editor direction independent of ribbon mirroring. Exercise an
   inherited RTL field and an explicit LTR field inside the same RTL host. Keep
   native handles, values, selection, bindings, and popup ownership through
   language and direction changes. Reuse the accepted **Control Samples → Themed
   Controls** window when checking hosted content and avoid the mirrored paint
   buffer artifacts already fixed there.
5. Provide a simple way to change language and layout direction in both native
   samples. Verify LTR and RTL separately from culture, including English in RTL,
   a translated RTL culture such as Arabic, and fallback for missing strings.
   Check long labels, mixed-direction editor text, keyboard and KeyTips, opening
   and closing popups, and retained content across runtime changes. Start with
   representative modern and legacy palettes, then check all seven built-in
   families in light and dark before closing M4H. Keep wider common-control
   theming and Crystal Light outside this slice.

Use focused native tests and the existing package-only Designer Sample host.
Keep the authored Designer Sample in place and its diagnostics in the test host.
Run the same relevant checks on .NET 10 and the opt-in .NET 11 target. Build with
`dotnet build winforms/RibbonKit.WinForms.sln -p:RibbonKitIncludeNet11=true` and
refresh the sample with `./winforms/eng/Update-DesignerSample.ps1 -IncludeNet11 -NoBuild`.
Choose the Designer Sample check target with `-Framework net10.0-windows` or
`-Framework net11.0-windows`. The preceding 120 DPI WinForms checks passed on
both runtimes. Record new automated results and live review separately, including
any pending Visual Studio, physical IME, or mixed-monitor DPI coverage. Update
the M4H roadmap entry and document the host integration as it is implemented.

## Archived Office 2007 Blue G8 handoff

The section below records the earlier Office 2007 task. Use the M4H section
above when starting localization and RTL.

Workspace:
`C:\Users\LENOVO\Claude\Projects\Professional Ribbon Custom Control for WPF`

Updated **2026-11-27**. Last verified checkout was `codex/Ribbonkit-Winform` at
`7597b0c` (`Office 2007 G7 Check and Fixes`). Start with `git status --short`,
verify the live branch and HEAD, and preserve user edits and commits.

## G8 implementation and review

Read the repository instructions, the [G7 review ledger](THEMES-PLAN.md#current-status-and-review-ledger),
the [Office 2007 Aero contract](OFFICE2007-BLUE-PLAN.md#future-palette-on-the-shared-aero-frame)
and the [Office 2010 F8 native frame record](OFFICE2010-BLUE-PLAN.md#f8-required-aero-inspired-frame-experiment).
Follow the required design-index links into the bounded Office 2007 frame and
Backstage history. Use the WPF frame tokens as read-only design references.

- Add the Office 2007 Blue preset's own palette through `RibbonTheme.AeroFrameAppearance`
  and the existing `RibbonAeroFrameAppearanceSettings`. Use `#9BBBE3` for the
  active material contrast reference, `#BCC8D6` for the inactive reference and
  `#1A78A5` for tint. Solid Office 2007 uses the native title-bar fill across
  the caption and restored edges, with the opaque tab band inside the frame.
  Matching colored caption and Backstage header fills share a gradient that
  runs down the restored edges even with Backstage closed.
  Its inner outline uses the Backstage workspace ink, rebased with the title
  accent when applied. Mica/Acrylic use the same separation and a white outline.
  Both outlines stay visible around Backstage.
- Use the shared `RibbonForm` frame and its existing `Office2010Aero` enum value.
  Keep the restored left, right and bottom thickness adjustable with a 2007
  default of six logical pixels. Preserve zero restored insets when maximized,
  native resize and caption actions, Form tint overrides, Reset, and high-contrast
  and unsupported-platform fallbacks. Keep reflection and grain deferred.
- Use the existing **Aero frame** and backdrop controls in Showcase and Designer
  Sample. Verify standard opaque Office 2007 Blue and host frame, File route and
  Solid/Mica/Acrylic preferences across theme changes. Preserve the accepted Orb,
  message animation, Backstage and Options startup behavior.
- Run focused checks for restored edges, all four corners, edge resizing,
  maximize/restore, activation, DPI, overrides and fallback. Verify both samples
  and a consumer using only the public package. Refresh Designer Sample in its
  existing location with normal Debug output. Record native checks and live
  review separately. Include Backstage under background load in the live review.

Use one agent. Keep edits under `winforms/`, diagnostic tabs retired, and builds
in normal Debug/Release output folders. Avoid computer-use tools, desktop capture,
WPF builds and unrelated matrices. Leave the branch, index and remotes to the
user. Update the Office 2007 plan and ledger with results, then stop for G8 review.

## Current state and next boundary

Read the [current themes review ledger](THEMES-PLAN.md#current-status-and-review-ledger)
and [Office 2007 contract/slice order](OFFICE2007-BLUE-PLAN.md). The ledger owns
user acceptance separately from automated, native-print and sampled evidence.

- G2 exact hard transitions and measured group panels/label bands are shared
  library foundations. Preserve immutable copied stop data, the unchanged strict
  constructor, exact duplicate-offset transitions, all-stop mapping and full-surface
  sampling/clipping.
- G3 Orb/menu composition and G4 normal opaque Blue preset are committed. Preserve
  append-only identity 4, designer mapping, both permanent View gallery tiles,
  explicit rectangular File overrides, native hit testing and host-owned routing.
- G5 Application Menu palette and the
  [caption-clearance correction](OFFICE2007-BLUE-PLAN.md#g5-caption-clearance-correction--2026-11-21)
  are committed. Floor below-opening frame origin at the caption bottom before
  measuring Orb/content clearance. Retain the Orb cutout, stable command positions
  and working-area/above-caption fallback.
- [G6 Options and companion surfaces](OFFICE2007-BLUE-PLAN.md#g6-options-and-companion-surfaces--2026-11-21)
  is complete with the corrections below. Preserve independent ordinary/primary action rims,
  exact blue primary creases and washes, gold selections, white native text wells,
  scoped ScreenTip fill/rim and additive public API entries. The subsequent
  [gradient/thin-outline correction](OFFICE2007-BLUE-PLAN.md#g6-gradient-and-button-outline-correction--2026-11-21)
  replaces the flat backing with the full-height reference valley in ordinary
  popups, the Options body and native list/tree/icon wells. BackgroundFill and
  ListBackgroundFill retain Color-setter authority and null resets. Default
  action outlines are one device pixel; explicit logical widths and focus cues win.

The Designer Sample was refreshed **in place**, normal Debug/default output,
with package `0.1.0-designer.local20261127T150913815Z`. Authored Forms/resources
were preserved. Select **View > Themes > Office 2007 Blue**, then the existing
Options/customization commands. ScreenTips retain their near-white role and native
text editor wells stay white; list/tree/icon wells use the reference gradient.

G6 evidence under `artifacts/office2007-g6/` records 275/275 affected xUnit cases,
40 byte-exact old-family package image pairs, an independent public-only consumer
and both actual samples. Use the G6 record for final log paths, commands, native
background checks and limits; keep earlier attempts. This is focused evidence,
not a full-suite or physical-input result.

**G7 live acceptance is recorded in the review ledger.**
The [Options follow-up](OFFICE2007-BLUE-PLAN.md#options-first-paint-follow-up---2026-11-27)
places the final dialog during Load, holds the first reveal for gradient bodies,
and restores the startup wait cursor after painting and before raising `Shown`.
Native child composition begins on the first visible page switch. The focused
Release run passes 62 cases, including first placement and paint in Office 2007
and Office 2024 and early cleanup. The
[composed G7 record](OFFICE2007-BLUE-PLAN.md#g7-composed-normal-theme-review---2026-11-27)
retains the prior coverage across both samples and an independent package
consumer.

The [pre-G7 Backstage record](OFFICE2007-BLUE-PLAN.md#framed-backstage-workspace-before-g7--2026-11-21)
covers the shared two-pane frame, divider, blue header and equal row/separator
padding. Preserve the **4 logical pixels** of clearance and 8-pixel frame gutter.

## Latest G6 command and Simplified correction

Read the [split/QAT/group/overflow record](OFFICE2007-BLUE-PLAN.md#g6-split-qat-simplified-groups-and-overflow-correction--2026-11-21).
The user added vertical split-arrow gel, gold QAT hover, separator-only Simplified
groups and gold/orange overflow feedback to G6. These are delivered through six
additive appearance members, with existing layout, callbacks and input retained.
Current review belongs in the ledger. That correction's selected run passes 117/117,
including 19 new cases; two initial legacy checked-hover assertions are recorded
separately and must not be represented as passing. Read the record for final
package/sample comparisons and fixture limits; preserve earlier evidence.

## Final G6 caption correction

Read the [caption hover-outline completion](OFFICE2007-BLUE-PLAN.md#g6-caption-hover-outlines-and-slice-completion--2026-11-21).
The clarified request is hover-only borders: blue for minimize/maximize/restore,
red for Close, with corresponding pressed rims; idle stays borderless. This uses
existing StateChrome/CloseStateChrome roles without renderer/input/API changes.
The latest selected run passes **55/55**, including nine new cases at four DPIs.
Independent package and both actual samples pass native caption and prior G6
checks; 40 existing-family image pairs remain exact. Three old caption-backdrop
assertions fail identically with the retained G5 runtime, separate from the earlier
two checked-hover split limits. Preserve their logs and the clean selected runs.
Current user acceptance belongs in the ledger.

## Framed Backstage addition

The [new Backstage record](OFFICE2007-BLUE-PLAN.md#framed-backstage-workspace-before-g7--2026-11-21)
owns this separate pre-G7 implementation. Appended BackstageStyle.Office2007=3 and
BackstageAppearance.Workspace provide the blue header, one shared frame/divider,
gold navigation and equal four-pixel row/separator top/side spacing. The virtual
header hook preserves existing Back/File/glyph/text hooks. Native Info/Print
controls and application content remain; the mockup's illustrative document
operations are not injected. Default frame strokes are one device pixel; explicit
logical strokes and independent null/Empty/Transparent/zero resets remain.

Initial addition evidence under `artifacts/office2007-backstage/`: **133/133** selected xUnit
cases, 17 new; independent package and both actual samples pass four Backstage
scopes each at 120 DPI, and **32 byte-exact** G6/current old-family image pairs match.
Use `*-delivery` logs and corrected visible-HWND native prints. `public-final/`
whole-Form DrawToBitmap images are explicitly rejected. No full-suite, actual VS,
physical-input/IME, mixed-monitor or new motion/material acceptance is claimed.
The ledger records the design approval and later runtime review.

## Latest Backstage paint correction

Read the [Orb-only animated-paint correction](OFFICE2007-BLUE-PLAN.md#orb-only-return-and-animated-paint-correction--2026-11-21).
Office2007 now uses the Orb as return without a separate Back button by default.
Explicit BackButtonVisible=true remains an opt-in. Header Orb paint stays in
settled pane coordinates while the retained native drawing moves. One effective
paint-mode decision makes the opaque workspace use Solid preparation before
movement, including on Mica hosts, without changing their material preference.
The five reproduced failures and earlier attempts are retained. Final focused
evidence is **152/152**, including four new None/Mica x Subtle/Expressive animation
cases; independent package and both samples pass Orb return and prior contracts,
with 32 byte-exact old-family image pairs. Use `artifacts/office2007-backstage-paint/`
for that correction's evidence. The ledger records the subsequent animation review.

## Latest Backstage accent, Orb KeyTips and caption join

Read the [accent/KeyTip/caption-join record](OFFICE2007-BLUE-PLAN.md#backstage-accent-orb-keytips-and-a-joined-standard-caption--2026-11-21).
The header now follows Accent through the existing File recipe, retaining exact
default blue. Explicit header/File fills, null resets and zero strength keep their
authority. The active Orb shares the navigation/footer KeyTip resolver; its File
KeyTip closes through native page validation. A matching colored standard caption
and header share one full gradient canvas, retaining the caption crease once.
Neutral captions, actual Aero and explicit Form/header overrides stay independent.
JoinColoredCaption=false opts out; BackstageHeaderBackgroundBounds exposes the
shared paint canvas without changing content geometry. Four additive getter/init
entries are recorded in Unshipped; the shipped baseline is unchanged.

Latest evidence under `artifacts/office2007-backstage-accent-keytips/`:
**184/184** focused cases pass, including 15 new; independent package and both
actual sample paths pass four Compact/Touch x Classic/Simplified scopes each at
120 DPI. All **32** retained-G6/current old-family paint pairs remain byte-exact.
Use `*-delivery` logs/directories and the final in-place package identity above.
The background native verifier uses the public control's PreProcessMessage route;
the global shortcut filter correctly rejects an unfocused host. Physical Alt/F10,
actual VS, mixed-monitor and live motion/appearance review remain separate.
Current user review belongs in the ledger.

## Stationary Orb and message panel foundation

Read the [stationary-Orb/message-panel follow-up](OFFICE2007-BLUE-PLAN.md#stationary-orb-and-office-2007-message-panel--2026-11-21)
before further implementation. The supplied clips showed a moving lower Orb
fragment and overlapping glyphs. A small passive plane now owns the whole Orb
through opening/closing, at fixed native File bounds/full opacity; original
File/Back input, measured header hooks, live pages, fade and Solid preparation
remain. Native paint is ready before handback; cancellation/cleanup releases it.
Explicit rectangular File and other Backstage styles retain existing behavior.

Office 2007 messages now restart the WPF pale-gold ramp per measured row, with
amber frame/separators, blue shield/exclamation, white action buttons and themed
active rims. Additive MessageAppearance adjusts this independently; null retains
legacy paint, and existing MessageBackground/MessageBorder/padding/height roles
keep authority. Alpha is composited once; frame clipping, regular title
measurement/paint, actions and dismissal use shared library paths. There are
39 additive Unshipped entries, including generated record members; shipped stays
unchanged. No Showcase resources, new diagnostic tabs or fabricated app content.

That follow-up's focused evidence is **156/156**, including 16 new cases; this is a new
selection for motion/message dependencies, not a cumulative count with the prior
184. Use `artifacts/office2007-orb-message/*-delivery` logs/directories.
Independent package and both actual sample paths pass four native scopes each at
120 DPI, including message ramps/action/dismissal, and 32 old-family combined
Backstage/message paint sheets remain byte-exact against the pre-follow-up package.
That record includes sampled frames from the user-supplied video and native message prints.

## Orb flicker correction

Read the [Orb flicker correction](OFFICE2007-BLUE-PLAN.md#orb-layer-handoff-and-flicker-correction--2026-11-21)
before continuing. The user subsequently reported flicker during both transitions.
Native paint was suppressed before the replacement plane had been shown; the
retained repro fails on None/Mica opening. The plane is now fully published before
ownership changes, and identical stationary pixels skip repeated native uploads
and positioning. Renderer/icon callbacks still run, changed pixels update the
same HWND, and reentrant cancellation cannot leave an orphan plane. No new public
API or message-panel change. Latest **94/94** focused cases pass, including six
new handoff/publication/cancellation cases. Use `artifacts/office2007-orb-flicker/`
for package/sample evidence and fixture limits. The user confirmed the Orb flicker
fix in live review on 2026-11-27.
Independent package and both actual sample paths pass their four retained native
scopes plus opening/closing Orb timer checks under hidden owners; all 32 old-family
Backstage/message paint pairs remain byte-exact against the pre-flicker package.

## Backstage frame corner correction

Read the [frame corner correction](OFFICE2007-BLUE-PLAN.md#backstage-frame-corner-correction---2026-11-27)
for the shared blue outer stroke and white inner highlight. Both strokes now
use one raster with disjoint coverage at all four corners. The divider meets
the highlight at its inside edge, as designed. Current verification and user
review are tracked in the themes ledger.

## Latest Backstage document context bar

The user approved the [document context bar](OFFICE2007-BLUE-PLAN.md#backstage-document-context-bar---2026-11-27).
Bindable Backstage document name and status populate the header. Clearing both
uses the compact File fallback. DPI-scaled measurement reserves the Orb, status
yields at narrow widths, and the Orb shows its return ScreenTip. Focused
evidence passes 91 cases. Both samples and the independent consumer pass at
120 DPI. The composed G7 run above verifies those consumers again.

## Preserve accepted work and verification boundaries

- Keep the accepted Backstage black-bar fix under Zoom, ribbon repaint performance,
  backdrop group-title alignment and Showcase frame/File-route persistence. Read
  [the motion/preparation record](BACKSTAGE-PAGE-MOTION.md#full-solid-pane-preparation-under-zoom)
  only for a concrete regression. Do not repeat desktop capture or reopen those
  investigations speculatively.
- Keep all edits under `winforms/`. Use **one agent**, normal Debug/Release
  configurations and default output folders. No computer-use tools or WPF builds.
  WPF tokens/shared templates are read-only design references.
- Follow repository instructions, the relevant design-index link and bounded
  subsystem history. Reuse the [architecture map](THEME-ARCHITECTURE-PLAN.md) and
  [adjustability audit](THEME-EFFECT-ADJUSTABILITY-AUDIT.md). Do not replace layout,
  input, rendering or native editor ownership to implement a palette.
- New public effects must be additive and independently adjustable, with XML docs,
  Unshipped baseline entries, null/Empty/alpha/zero/reset and atomic validation.
  Preserve the shipped baseline and existing renderer hooks.
- Native HWNDs, parents, values, selection, focus, scrollbars, validation,
  source/draft identity and popup ownership retain their existing owners.
  App-authored pages, content, icons, persistence and platform participation remain
  application-owned. Portable effects belong in the library, without Showcase
  resources or helpers.
- Keep diagnostic tabs retired. The ordinary Designer Sample has authored
  Home/Edit/Gallery/View only and no test code. Use
  `eng/Test-DesignerSample.ps1 -List` and its dedicated package-only test host;
  do not move checks back into the sample. Refresh with
  `eng/Update-DesignerSample.ps1` only when required by changed runtime/package code.
- Record focused xUnit, package/native print, actual VS, physical input/IME,
  mixed-monitor DPI, desktop material/continuous motion and live user review
  separately. Do not rerun unrelated matrices or call sampled evidence acceptance.

Previous family context remains in the themes ledger and bounded
[Office 2010 records](OFFICE2010-BLUE-PLAN.md) /
[Office 2013 records](OFFICE2013-LIGHT-PLAN.md). Preserve their accepted contracts
and use the focused G8 scope above for new evidence.
