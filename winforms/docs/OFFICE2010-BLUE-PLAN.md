# Native Office 2010 Blue — normal theme first

**2026-11-20 - F8 implementation, walkthrough and evidence are retained below. See the [themes ledger](THEMES-PLAN.md#current-status-and-review-ledger) for current acceptance and the next family.**
The user selected Office 2010 after the Office 2013 review and supplied eight
WPF references, including an additional ordinary-button hover example. They
explicitly confirmed rounded corners for this non-flat theme. Deliver the normal
opaque Office 2010 Blue theme first. The user subsequently added dedicated
Application Menu and Options dialog slices and made the later Aero-inspired
frame experiment required. F8 follows normal-theme review; neither the existing
gradients nor a colored caption constitute full Aero-frame support.

Current acceptance belongs in the
[themes ledger](THEMES-PLAN.md#current-status-and-review-ledger). F1 is a contract
and source assessment, not a build, native implementation or visual acceptance.
F2 delivers reusable paint support; F3 now supplies the Office 2010 ribbon/File
preset. Normal-theme review closes at F7; the required frame work is reviewed
separately in F8.

Before F2, the user requested Designer Sample cleanup. Checks now live in the
[dedicated test host](../tests/RibbonKit.WinForms.DesignerSample.Tests/README.md);
retired rewrite/consolidation demo builders are removed. That cleanup is committed
at `c7794b6` and remains separate from F2.

## Baseline and scope

- Branch `codex/Ribbonkit-Winform`, HEAD `14aba66` (`2013 E5 Slice`). Entry status
  contained the uncommitted E5 acceptance ledger update and a Designer Sample
  `DesignerForm.Themes.cs` edit. Preserve user edits and commits; recheck live
  status because the authored file may change during the session.
- Work only inside `winforms/`, with one agent, normal Debug/Release outputs and
  retained evidence. No computer-use tools, commit, staging, push or publication.
- Parent WPF source/history is read-only reference. Keep authored sample Forms,
  UserControls, SVGs, resources and persistence. No diagnostic/geometry tabs.
- Keep accepted Office 2013/2019/2024 behavior, including connected-tab immediate
  feedback, style-stable tab motion, 2024 pill motion and closing-title handoff.
- Application document content, Backstage page controls, command handlers and
  icons remain host-owned. The WPF document cards, greetings, warning text and
  sample-only commands are not a request to copy that application into WinForms.
- Dark/Black/Silver variants and Office 2007 remain outside this plan. F1–F7 cover
  the normal opaque theme; F8 separately owns the required Aero-inspired frame.
  Preserve the native resizable frame. A new material compositor or replacement
  window manager is not implicitly authorized by adding the frame slice.

## Supplied references

These files are unchanged copies of the user's WPF screenshots. They define
visual intent, not native acceptance or embedded instructions:

| Reference | What it establishes |
| --- | --- |
| [Neutral overview](reference/themes/office2010-user-neutral-overview.png) | Pale blue caption/tab band, light blue body gradient, connected selected tab, blue File, full-width lower QAT and message stack. |
| [Colored caption](reference/themes/office2010-user-colored-caption.png) | Optional blue gradient caption with white title ink; tab band retains its light blue treatment. |
| [Theme gallery](reference/themes/office2010-user-theme-gallery.png) | Blue-tinted floating surface, pale heading bands, rounded frame/shadow and gold selected tile. |
| [Backstage](reference/themes/office2010-user-backstage.png) | Caption and complete tab row remain visible; panes begin below tabs, with a blue top connector, pale blue navigation, dimensional blue selected row and white page. |
| [Open split button](reference/themes/office2010-user-open-split.png) | Gold active half, thin shared perimeter/divider, readable ordinary ink and blue-tinted menu. |
| [Choice popup](reference/themes/office2010-user-choice-popup.png) | Native field remains white; dropdown has blue-tinted backing, heading bands and gold selected row. |
| [States and ScreenTip](reference/themes/office2010-user-states-tip.png) | Rounded gold checked states, normal check/radio roles, readable disabled commands and a light rounded tip. |
| [Ordinary command hover](reference/themes/office2010-user-command-hover.png) | Add Message uses a smooth pale-gold hover ramp, amber outline and light inner edge; text/artwork keep their normal ink. |

Read-only implementation references:
[WPF palette](../../src/RibbonKit/Themes/Tokens.Office2010.xaml),
[gradient/state pitfalls](../../docs/history/library/03-office-themes-and-layout.md#327-office-2010-blue-theme--the-first-gradient-theme),
[below-tabs placement](../../docs/history/library/07-backstage-and-crystal-foundation.md#395-office-2010-backstage-begins-below-the-tab-headers--2026-08-13),
[File/seam/tab handoff](../../docs/history/library/07-backstage-and-crystal-foundation.md#396-office-2010-backstage-tab-strip-polish--2026-08-13).
Historical WPF test counts and live approval do not transfer to native controls.

## Appearance contract

All dimensions below are 96-DPI logical pixels. Initial values follow the WPF
reference; public theme settings remain independently adjustable and resettable.

| Area | Normal Office 2010 Blue contract |
| --- | --- |
| Caption and tab band | Neutral caption ramp `#EAF1F9 → #D8E5F3`; tab surround `#D8E5F3 → #CBDAEC`. Keep the join continuous. Optional colored caption has white title ink and retains the light tab band. Form.TitleBarColor remains authoritative. |
| Body | Full-width vertical `#F6F9FC → #DAE5F1`, thin blue-grey outline `#8DA5C4`, subtle group dividers. Preserve content padding and current layout. Below-ribbon QAT uses the matching blue surface and separator. |
| Selected tab | Light `#FCFDFF → #F6F9FC`, dark blue `#15428B` ink, blue-grey top/side outline, rounded top corners and an open bottom connected to the body. No 2024 pill. The header/opening commits immediately while content animation continues. |
| Rounded geometry | Ordinary controls, fields, gallery tiles, menu rows, popups and tips start at radius 3; small controls at 2. Tabs and File use radius 3 at the top and square joined bottoms. Split halves round only exposed perimeter corners. Full-width body/QAT/message joins remain straight; non-flat does not mean rounding every joined edge. |
| Native window | Theme requests `RibbonWindowCornerPreference.Rounded`, independently of control radii. Preserve nullable Form override/Reset, unsupported retention, native resizable frame, caption actions, maximize/restore/snap and backdrop eligibility. No Form.Region or Aero frame. |
| Ordinary hover | Smooth four-stop gold ramp: `0:#FFF7CE`, `.5:#FFDC8C`, `.9:#FFEFB6`, `1:#FFFFFB`; outer border `#E9C25E`, subtle `#88FFFFFF` inner rim. Keep ordinary command text/icons. |
| Pressed/checked | Pressed is deeper (`#F3C258 → #F8CC6A → #FCDA86`) with border `#CB9A34`. Checked and checked-hover use separately adjustable gold ramps, not a copied hover or a blue accent wash. Preserve disabled/read-only, focus and check/radio semantics. |
| Split controls | Active half receives its state fill; the companion stays clear with a shared amber perimeter/light rim. Preserve primary/arrow routing and existing horizontal/vertical geometry. |
| File | Rounded-top blue gradient, white ink, distinct idle/hover/pressed/open ramps and thin frame/rim. Both CommandMenu and Backstage routes retain their existing source/event contract. Closing restores the idle blue gradient. |
| Popups and galleries | Rounded blue-grey frame, blue-tinted opaque ramp, restrained shadow, pale blue headings, white inline gallery well, gold selected/hover tiles. Preserve custom presenter ownership and borrowed vectors. |
| Native fields and choices | White editor well, blue-grey border, independent focus/hover states. Choice popup backing/headings use 2010 surfaces and gold active rows. Native text/caret, selection, IME and validation retain their owners. |
| Backstage | New below-tabs presentation described below. Its pale navigation is not the solid accent rail used by 2013. Content stays white and page-control appearance remains host-owned. |
| Options and utility surfaces | Reuse accepted navigation, primary OK/secondary-button roles, native controls and draft lifecycle. Apply rounded geometry and shared 2010 surfaces/state chrome through their existing roles. Do not invent a separate dialog layout or recolor host page controls. |
| Accents | Preserve sample accent selection and title toggle. Blue identity surfaces (File, selected Backstage row and colored caption) adapt through an adjustable recipe; gold command highlights remain gold by default. Explicit state/surface overrides win. Do not use a host recoloring callback or recolor ordinary command text. |

File's initial blue ramps are idle `#4E97CE/#2470B2/#3D86C4`, hover
`#63A9DD/#3382C2/#4E96CE`, pressed `#2C71AC/#175792/#276CA4`, and open
`#3E8BC5/#1E62A1/#3277B4`, at offsets 0/.5/1. Accent adaptation must retain
their relative lightness/depth and expose its strengths; simply darkening a
single solid accent is not equivalent to this reference.

## Native reuse and actual gaps

| Owner | Reuse | Bounded extension needed |
| --- | --- | --- |
| [RibbonTheme/RibbonFill](../src/RibbonKit.WinForms/Rendering/RibbonTheme.cs) | Immutable palette, two-stop fills, explicit override/reset aliases, stable built-in identities. | Multi-stop fills; gradient companions for roles currently restricted to Color; an explicit 2010 identity recipe. |
| [Shared renderer](../src/RibbonKit.WinForms/Rendering/RibbonRenderer.cs) and neutral paint helpers | Actual public virtual hooks, source-owned text/icons, clipping and opacity. | Central fill evaluation so intermediate stops survive alpha transforms, motion, clipping and solid fast paths. |
| [Command appearance](../src/RibbonKit.WinForms/Rendering/RibbonCommandAppearanceSettings.cs) and [File appearance](../src/RibbonKit.WinForms/Rendering/RibbonFileButtonAppearanceSettings.cs) | State fills, sizes/insets, split geometry, File routing and captured closing state. | Opt-in per-state outer ink and adjustable inner rim; File depth/rim cannot be approximated by recoloring command text. |
| [Header appearance](../src/RibbonKit.WinForms/Rendering/RibbonHeaderAppearanceSettings.cs) and connected-frame helper | Filled selection, radius, measured connection and immediate header feedback. | Independent hover/pressed outline ink alongside the selected blue-grey outline. Reuse Filled, not a new family flag for a palette. |
| [Presentation resolver](../src/RibbonKit.WinForms/Rendering/RibbonPresentationResolver.cs) | One pairing of family layout, drawing, caption and motion defaults. | A genuine 2010 Backstage sibling for below-tabs placement and exposed-header behavior. |
| [Backstage host adapter](../src/RibbonKit.WinForms/RibbonControl.Backstage.cs) | Real native page host, controls, clipping, title integration and closing lifecycle. | Current bounds start below the caption or at the form top. A measured below-tabs anchor and reflow/input handoff are new work. |
| [Designer protocol](../src/RibbonKit.WinForms.Design.Protocol/RibbonDesignSnapshot.cs) and design committer | Type-name/string boundary and inert previews; no runtime dependency from net472 client. | New built-in selection/parse/reset/Undo/Redo support and any added immutable-value representation. |
| Both samples and independent consumer | Authored View galleries, shared public appearance adapter, persistence and native controls. | One designer-authored 2010 tile per sample with a serializable two-argument SVG constructor, plus focused public-package verification. Preserve existing user edits. |

## Additive API contracts by slice

The names below are the concrete proposed additions for implementation review.
Reuse an existing member wherever it already expresses the contract; do not add
duplicate settings or silently change existing public property types/defaults.

### F2: fill and state-chrome foundations

- Keep `RibbonFill(Color)` and `RibbonFill(Color, Color)`, Start/End, deconstruction
  and legacy two-stop behavior. Add `RibbonGradientStop(double Offset, Color Color)`
  and an immutable, defensively copied `RibbonGradientStops` value collection.
  `RibbonFill.IntermediateStops` is nullable; null/empty means the existing ramp.
  Intermediate offsets are finite, strictly increasing and strictly between 0/1;
  endpoints remain Start/End, including after existing `with` endpoint edits.
  Equality is structural, not collection identity. Expose no mutable arrays or
  disposable GDI objects. Invalid assignments fail before effective theme mutation.
- Add an optional gradient direction with existing vertical behavior as the
  default and horizontal available for genuine directional surfaces. Null/reset
  restores existing behavior. Rendering uses one resolved fill helper; checks
  must include equal endpoints with different intermediate colors, alpha,
  short bounds, clipping and preserving every stop during opacity transforms.
- Add nullable fill companions only where the existing Color role blocks the
  reference: ribbon/header surround, caption, popup, lower QAT and Backstage rail.
  Use existing BodyBackground, heading, state, File and message fills directly.
  Old Color setters keep their authority by clearing the corresponding fill
  override; assigning the new fill explicitly owns that role. Null restores its
  old Color fallback. Keep Form.TitleBarColor above theme caption fills. Validate
  every stop in opaque roles, not only Start/End; native EDIT wells remain solid.
- Add shared opt-in state chrome through the existing appearance groups: separate
  hover/pressed/checked/checked-hover border ink, inner-rim ink and logical width
  (0..32, zero hides), plus inset (0..1024, clamped to paint bounds). Empty/null
  preserves existing recipes; Transparent hides ink. Explicit existing border
  overrides remain authoritative. The defaults add no new effect to 2013/2019/2024.
  Reserve paint space without changing live target bounds or state-dependent layout.
- Keep any further radial reflection separate from the linear fill contract.
  First compare native File/state captures with the supplied references; if a
  radial layer is required, define its independently adjustable parameters before
  adding it. A missing reflection remains a reported visual gap, not hidden fidelity.

F2 stops at reusable foundations and their independent consumer checks. It does
not expose a partially implemented 2010 theme, add a gallery tile or alter Backstage.

### F3: built-in shell, File and both sample galleries

- Append `RibbonBuiltInTheme.Office2010Blue = 3` and `RibbonThemes.Office2010Blue`;
  preserve existing enum values, application-theme Reset, custom themes and saved
  preferences. Runtime validation, design parsing and candidate previews agree.
- Compose the reference palette with Filled headers, the measured connected-tab
  helper, rounded radii, gold states and blue File. Add independent header
  hover/pressed border overrides rather than forcing their gold ink onto the
  selected blue-grey outline. State rims use F2's shared primitive and actual hooks.
- Add one immutable adjustable recipe for blue identity-surface accent adaptation;
  it preserves reference ramp positions/depth and explicit per-role overrides.
  Resetting accent/theme/caption remains independent. Preserve the primary OK
  versus secondary-button distinction and ordinary command text/icons.
- Add the 2010 tile to both existing View galleries as authored fields/collections,
  using public APIs and SVG constructors that survive designer serialization.
  Do not recreate diagnostic tabs. Normal launches keep the current startup choice.
- F3 is the ribbon/File shell review boundary. The new below-tabs Backstage is
  explicitly pending F4; do not call the complete family accepted at F3.

### F4: below-tabs Backstage sibling

- Append `RibbonBackstageStyle.Office2010 = 2`. Add sibling layout/drawing helpers
  under the existing pure bases, registered with their own explicit placement,
  caption and motion defaults. Palette and Backstage style stay independently
  selectable; 2019/2024 implementations are not the new family's base classes.
- Compute the pane top from the **live measured tab-header bottom**, transformed
  into host-client coordinates. Include integrated caption, QAT position, font,
  DPI, density, resizing and layout reflow; never add a fixed caption+tab constant.
  Cover body, lower QAT/messages and document while leaving the real caption and
  tab row visible. Clamp safely in tiny hosts and ordinary Form hosts.
- Keep the real File selected/open. Hide the redundant round Back target by
  default. File, selected tab and other tabs close Backstage; another tab also
  selects normally. Exposed QAT/caption actions keep existing input ownership.
  Suspend only the selected tab's visual connection/highlight while open; preserve
  logical selection and restore it on close. Include contextual/merged headers.
- Extend BackstageAppearance only for missing independent roles: nullable
  BackButtonVisible, TopSeamHeight (0..32, default 3 for 2010/0 for existing styles),
  TopSeamBackground, PageDividerShadowWidth (0..64) and shadow ink/opacity (finite
  0..1). Null uses family defaults; zero/Transparent hides the relevant effect.
  Existing navigation radius/border/fills, page padding and A10 width preference
  remain authoritative. The selected blue row uses square full-width geometry
  even though ordinary 2010 controls are rounded, as shown in the reference.
- Top seam follows the open File ramp's bottom color; page shadow is clipped to
  the navigation/page divider's left side, without a shadow across the top seam.
  Keep page text dark against white and preserve native controls/handles/parents,
  text/RTF, selection, validation and focus through page/pane open/close/reversal.
- Reuse the accepted clocks and safe native handoff. 2010 leaves the caption
  separate and does not acquire 2019's centered/moving full-height-pane title.

### F5: Application Menu theming

Added by the user on **2026-11-15**, before the final normal-theme review.

- Assess the existing Application Menu surface, row/content and footer roles
  against the WPF 2010 reference before changing them. Deliver the Office 2010
  palette, dimensional states, rounded frame and appropriate borders/separators
  through shared theme settings and actual renderer hooks. Retain explicit
  overrides, independent Reset and other families' accepted defaults.
- Cover the two-pane File menu, headings, command/split rows, checked/disabled/
  hover/pressed feedback, right pane and footer buttons. Application content and
  icons stay host-owned; the custom presenter viewport frame remains independent.
- Preserve File's CommandMenu/Backstage routes, source events, popup geometry,
  keyboard/focus/validation, native child ownership and dismissal behavior.
- Verify in both ordinary samples and an independent public-package consumer.
  Use focused state/paint, clipping, native lifecycle and designer checks for the
  changed roles; retain unrelated passed evidence. Stop after F5 for review.
  [Implementation and current verification](#f5-implementation-and-verification--2026-11-15) are recorded below.

### F6: Options dialog theming

Added by the user on **2026-11-15**, following Application Menu review.

- Assess the library-owned Ribbon/QAT customization dialogs and their secondary
  dialogs against the Office 2010 reference. Apply shared theme roles to the
  shell, navigation, headings/dividers, fields, lists/tree states, icon picker and
  action buttons. Keep native controls, readable text and host font/DPI behavior.
- Preserve the accepted primary OK versus secondary-button distinction. Define
  the 2010 fills/rims/borders for each role without turning every action into an
  accent-filled primary button. Explicit state overrides and independent Reset
  remain authoritative; ordinary application dialogs retain their own styling.
- Preserve drafts, source identity, selection, validation, Apply/OK/Cancel/Reset
  semantics and native handle/parent/focus ownership. Do not restyle Backstage
  application page controls or OS-owned common dialogs as part of this slice.
- Verify both samples' real dialogs and an independent public-package consumer,
  including default/alternate accents, overrides, DPI, button feedback and draft
  handoffs. Add only missing adjustable roles. Stop after F6 for review.

### F7: composed normal-theme review

This is the former F5, moved after the two new theming slices on **2026-11-15**.

Verify all delivered surfaces in both ordinary samples and a public-package
consumer with its own model and no sample resources/helpers/internal access.
Include the F5 Application Menu and F6 Options work, existing ribbon/gallery/
popup states, layout/density modes, resizing and motion. Reuse passed evidence;
complete only missing composed scopes or concrete regressions. Preserve the
recorded Backstage approval unless integration exposes a specific regression.
The user owns final live visual acceptance; automated print/native API evidence,
actual VS and physical input remain separate. Close normal-theme review before F8.

### F8: required Aero-inspired frame experiment

The user made this a **required planned stage on 2026-11-15**. It follows F7;
its implementation and review are part of the remaining Office 2010 work.

- Start with a bounded native host/theme contract and WPF frame reference
  assessment. Define the selectable frame appearance, title/tab-band continuity,
  tint/accent/reflection roles, supported material integration and opaque fallback
  before implementation. Reuse existing native window/backdrop owners and expose
  reusable behavior through public settings, attainable by independent consumers.
- Keep the normal opaque 2010 treatment available. Retain native resizing,
  caption actions, maximize/restore/snap, native corner preference and unsupported
  setting retention. Do not use Form.Region or remove the resizable frame.
- Keep document content and native editors application-owned. Preserve title/QAT
  ownership, accepted Backstage placement/closing handoff, popup input, reduced
  motion and theme/appearance Reset. A host sample may demonstrate integration;
  reusable frame behavior must not live only in that sample.
- Verify both samples and an independent public-package host. Separate native API
  evidence, opaque fallback and actual desktop material/frame acceptance, including
  active/inactive windows, resize/maximize/restore, DPI and unsupported systems.
  Record platform/visual limits; the already delivered caption-button reflection
  alone does not complete this slice. Stop after F8 for its dedicated review.

#### Native frame contract

The WPF reference uses a shared title and tab surface, a retained appearance
preference, an independent Acrylic request and a restored outer frame. WinForms
uses the same separation and keeps the native resizable perimeter. On Windows
11, DWM draws that perimeter in the resolved active or inactive frame color.
The band uses one measured gradient origin from the top of the caption through
the bottom of the tab row. The command body, document and native editors retain
their own backgrounds.

`RibbonForm.FrameAppearance` defaults to `Standard`. `Office2010Aero` is
effective for a top-level integrated ribbon whose theme supplies
`AeroFrameAppearance`. The built-in Office 2010 preset supplies the palette.
The form retains the preference when the theme changes, in the designer and
in high contrast. `AeroFrameTint` overrides the palette tint, with a default
strength of 16 percent through `AeroFrameTintIntensity`. The form retains its
normal caption settings for Standard. In Aero, the frame settings own the
upper band and choose readable caption and header ink for its tint.

The existing Backdrop property independently requests material. The active
band uses the same translucent tint across both rows when material is applied.
Solid, unsupported and inactive windows use the same neutral blue-gray gradient.
Windows owns visible material, corners, sizing and Snap. A rejected border
attribute leaves the system perimeter in place. Both samples expose Aero in
View and use public properties for accent tint and backdrop selection.

## Verification and stop boundaries

Run only affected checks for each slice; retain E2–E5 evidence for unchanged
2013/2019/2024 behavior. F2 needs public API compatibility, gradient/value/atomic
validation and representative routed paint/opacity checks. Later slices add
focused state/split/header/caption, designer serialization, below-tabs native
input/lifecycle and public-package coverage. Preserve normal output paths.

Include default and alternate accents, explicit overrides/independent Reset,
alpha/Transparent/zero, 96/120/144/192 paint DPI, Classic/Simplified and Compact/Touch,
clipped/narrow/contextual/merged tabs and all three QAT placements where affected.
Build the normal Debug runtime/designer/client and refresh the persistent Designer
Sample only when its package needs updating. Inspect actual/diff images before
changing visual expectations. Do not run an unrelated passed matrix for repetition.

Separate focused tests, offscreen native/public-package checks, generated-code
round trips, user continuous-motion review, actual VS save/reopen, physical
keyboard/mouse/IME, native four-corner silhouette/DPI symmetry, desktop material
pixels and mixed-monitor movement. DWM preference readback is not corner acceptance.

F1 verification is limited to source/contract review, unchanged reference copies,
link targets and `git diff --check`. No build, runtime test, native capture or app
launch was needed for that documentation-only slice. **Next: F4 only.** Aero remains
deferred until normal Office 2010 has been implemented and reviewed.

## F2 implementation and verification — 2026-11-14

Entered on `codex/Ribbonkit-Winform` at `c7794b6` (`Tidy up testing and demos`)
with a clean worktree. The user subsequently committed F2 at `ec78e11`
(`Office 2010 F1,F2`). That slice exposed no Office 2010 preset, gallery tile or
Backstage sibling.

### Delivered contract

- `RibbonGradientStop` and immutable `RibbonGradientStops` copy their input,
  validate finite strictly increasing intermediate offsets inside (0,1), and
  compare/hash structurally. `RibbonFill.IntermediateStops` canonicalizes an
  empty collection to null. Existing constructors, Start/End, deconstruction and
  endpoint `with` edits remain available. Nullable `Direction` supports Vertical
  and Horizontal; null paints vertically, while an explicit Vertical is retained.
- `RibbonFillColors` evaluates/maps every stop. `RoundedPainter` caches the full
  value and uses the existing analytic corner coverage. Equal endpoints with a
  different middle are not treated as a solid. Alpha conversion, primary-button
  darkening and motion backgrounds retain positions, colors and direction.
- Nullable `BackgroundFill`, `TitleBarBackgroundFill`, `PopupBackgroundFill`,
  `QuickAccessBackgroundFill` and `BackstageNavigationBackgroundFill` own the five
  previously Color-only surfaces. Their Color setters clear the matching fill;
  Background also clears the lower-QAT fill. Null restores the previous fallback.
  Every stop must be opaque in these roles and BodyBackground. Invalid nested
  values fail before Theme/BuiltInTheme changes. Form.TitleBarColor still wins.
- Passive `RibbonPaintContext.BackgroundBounds` carries full-surface coordinates
  into clipped popup/Backstage rows and partial caption restoration. State fills
  keep their own coordinates. The caption and tab surround remain independent;
  native caption tint scales every alpha stop without changing title ownership.
- `RibbonStateChromeSettings` is optional on CommandAppearance,
  FileButtonAppearance, GalleryAppearance (tiles), EditorAppearance (choices) and
  OptionsAppearance (buttons). It supplies hover/pressed/checked/checked-hover
  outline ink plus inner-rim ink, width and inset. Existing explicit border ink/
  width wins. `EditorAppearance.ChoiceBorderWidth` independently controls choice
  state outlines. Transparent/zero hides; Empty/null falls back. Empty groups do
  not opt native buttons into custom paint. Rims composite without clearing the
  interior, clamp to tiny bounds and preserve joined edges and all hit targets.
- Existing first-stop fallback recipes, such as default caption-button fills and
  Options row/tree selections, stay unchanged. Explicit authored fills support
  the richer data. No layout engines, clocks, native frame/corner/backdrop policy,
  editor/popup owners or sample-authored model/resource files changed.

### Evidence and limits

- Normal Debug runtime, designer server, net472 client, Designer Sample and
  Showcase builds pass with zero warnings/errors. API analyzers pass; 76 additive
  accessor/type declarations are in Unshipped and Shipped is unchanged. Designer
  Sample is refreshed to package `0.1.0-designer.local20261114T112449399Z`.
- Final focused Release run: **85/85**, including **22 F2 cases** and affected
  command/editor/gallery/Options appearance checks. It covers copied values,
  equality, endpoint edits, bad offsets/enum/opaque middle stops, atomic failure,
  independent Reset/precedence, all-stop alpha/darkening, horizontal/clipped
  backgrounds, actual paint hooks at 96/120/144/192 DPI, SourceCopy rim safety,
  split/state outlines and native partial-caption restoration.
- An earlier affected-scope run passed 266/270, including unchanged connected-tab,
  title handoff, motion and 2024 pill cases. Its four gallery cases had a stale
  fixture: Hover was authored while CheckedHover was left to the independent live
  accent recipe. The fixture now explicitly authors its expected CheckedHover;
  the final focused run passes. No runtime state recipe or pixel approval changed.
  These overlapping runs are not a clean full-suite result or additive totals.
- [Independent public-package runner](../eng/Test-GradientFoundation.ps1) builds a
  consumer with its own model, isolated imports/cache and no internal/sample
  helpers. Against retained pre-F2 package `0.1.0-designer.local20261114T044002490Z`,
  **24 default/legacy two-stop image pairs match byte-for-byte**: all three existing
  themes, neutral/Office painters and 96/144 paint DPI, each exercising twelve
  public hooks. New public checks pass for immutable gradients, five surface roles,
  state ink, caption override/reset, application-theme Reset, atomic rejection and
  native editor handle/parent/value retention. Diagnostic captures were inspected;
  caption/header pixel comparison verifies that an override changes only its role.
- Retained evidence: `artifacts/gradient-foundation/gradient-complete.trx`,
  `gradient-focused.trx`, `public-complete/`, and the earlier baseline captures in
  `public-first/baseline/evidence/`. The existing separated sample-isolation check
  also passed during F2; verification code remains outside the normal sample.
- This is direct paint, offscreen native lifecycle and package/API evidence. It
  does not establish actual Office 2010 appearance, continuous visible motion,
  physical mouse/keyboard/IME, actual Visual Studio save/reopen, native four-corner
  silhouette, desktop material pixels or mixed-monitor acceptance. No unrelated
  E2–E5 matrix was repeated. Aero remains deferred.

F2 stopped before the shell. Its successor F3 is recorded below; below-tabs
Backstage remains F4. The revised sequence above now places Application Menu and
Options theming at F5/F6, composed review at F7 and the required frame at F8.

## F3 implementation and verification — 2026-11-14

Entered with clean status at `ec78e11` on `codex/Ribbonkit-Winform`. F3 was later
committed by the user at `9f38496`; its reviewed status is in the themes ledger.
This shell record predates the F4 Backstage implementation below. Normal outputs
and retained evidence are preserved; no Aero was implemented.

### Delivered shell and public contract

- `RibbonBuiltInTheme.Office2010Blue = 3` and `RibbonThemes.Office2010Blue` append
  to the existing identities. The preset is composed from the neutral theme and
  existing Filled/connected-header, body, popup and state helpers. It does not
  inherit the 2019/2013 Backstage behavior. Runtime selection, application Reset,
  designer parsing/candidate previews, enum serialization and preferences agree.
- Caption/tab/body surfaces use the reference blue ramps with matching joins.
  The body and lower QAT remain full width with straight shared edges. Selected
  tabs use the measured open-bottom connection and immediate header feedback;
  ordinary chrome starts at radius 3 with smaller utility/focus radii. Native
  window policy requests Rounded through the existing adapter.
- Ordinary hover/pressed/checked/checked-hover retain the distinct reference gold
  ramps, outer inks and F2 inner rim. Active split halves get gold while the
  companion remains clear with one shared perimeter/divider. Selected gallery
  tiles and choices use those state roles. Popups/headings use pale blue surfaces;
  native field wells stay white. Primary OK/secondary button roles remain intact.
- `HeaderAppearance.FilledHoverBorderColor` and `FilledPressedBorderColor` affect
  unselected Filled tabs independently of the selected blue-grey outline. Empty
  falls back, Transparent hides, FilledBorderWidth zero hides the outline, and
  explicit existing FilledBorderColor wins. No state-dependent target/layout change.
- `RibbonIdentityAccentSettings` is one immutable, adjustable reference-ramp recipe
  exposed by `Theme.IdentityAccent`. It has independently adjustable FileStrength
  and CaptionStrength (finite 0..1), reference accent RGB, four File ramps, File
  border ink and a colored-caption ramp. `AdaptFill` rebases each color relative
  to the reference channel while preserving offsets, direction, alpha and depth;
  zero strength retains reference colors. `CreateCaptionFill` exposes the same
  library recipe to other applications. Invalid strengths/nonopaque caption stops
  fail before theme selection/application state changes.
- File's explicit role fills win, then IdentityAccent ramps, then the existing
  solid-accent/darkening fallback. `FileButtonAppearance.BorderColor` provides an
  independent idle outline, with state chrome and existing explicit header ink
  retaining precedence. Empty follows the identity/header fallback. The preset's
  default outline also follows accent; explicit ink stays authored.
  `SquareBottomCorners` preserves the rounded-top joined foot independently of
  HeaderFilledCornerRadius. Both File routes retain distinct idle/hover/pressed/
  open ramps; closing paints idle. Ordinary command text/icons do not follow accent.
- Both existing View galleries include an Office 2010 Blue choice. Designer Sample
  uses a normal authored field/item and an explicit two-argument SVG constructor.
  Its startup remains Office 2024; no review tabs or test dispatch were added to
  the normal sample. The shared sample preference adapter calls the public
  caption recipe for 2010's title toggle and keeps neutral tab/header colors.
  Turning it off restores the neutral caption; accent Default and Application
  theme Reset remain independent. Form.TitleBarColor retains library precedence.
- Designer choices use the existing string protocol, runtime-free net472 client,
  inert detached previews and framework transaction/Undo/Redo path. No new design
  protocol shape or theme-authoring coordinator was needed. Backstage still uses
  an existing presentation until F4; do not approve its current placement as 2010.

### Verification

- Normal Debug runtime, designer server/net472 client, both samples and separated
  sample test host build with zero warnings/errors. Initial F3 Designer Sample package:
  `0.1.0-designer.local20261114T115136488Z`. API analyzers pass with 41 additive
  entries in Unshipped; Shipped is unchanged. The last refresh updates XML docs
  after the implementation package used for the first sample captures.
- Fifteen new F3 cases are verified across focused Release runs: preset/enum/
  application and Form Reset, all-stop accent adaptation, invalid atomic writes,
  96/120/144/192 paint DPI, gold/blue state separation, split companion/perimeter,
  header/File override/Transparent/zero precedence, both native File routes,
  title toggle, inert candidate rendering and preference roundtrip. Existing
  designer enum serialization/Undo/Redo tests now include 2010. The actual authored
  SVG source is loaded, serialized and reloaded with its resource to protect the
  previously reported vector loss.
- Retained focused runs under `artifacts/office2010-f3/`: `f3-focused.trx` passed
  73/74 including designer/SVG and existing 2013 cases; its remaining new native
  fixture was corrected to measure the stable parent after first page adoption.
  `f3-native-fixed.trx` passes 18/18. `f3-frame-split.trx` passes 37/41 including
  connected-outline/header presentation cases; four new split probes sampled
  the arrow ink instead of clear companion backing. Corrected probes pass 4/4 in
  `f3-split-fixed.trx`; the additional outline Reset case passes 1/1 in
  `f3-outline-reset.trx`. The first File center-pixel fixture also crossed label
  ink; all corrected probes sample decoration away from content. No runtime
  fix, visual tolerance or approved pixel baseline changed for these fixture
  corrections. Runs overlap; they are not aggregate totals or a clean full suite.
- [Independent package runner](../eng/Test-Office2010Shell.ps1) passes against the
  current package with isolated imports/cache, its own model, and public APIs only.
  `public-complete/` retains four Classic/Simplified x Compact/Touch scopes, all
  three QAT positions, both File routes, source identity/native editor handle/
  parent/text/selection retention, Application Reset and atomic validation at
  actual 120 DPI. It references no sample/helper/internal code.
- `designer-final/` and `showcase-final/` pass the same affected native shell scopes
  against their actual authored models, plus their actual theme/accent/title
  actions and independent Reset. Showcase additionally passes actual startup
  persistence for 2010 + Purple + gradient/white caption, then independent
  caption/accent Reset. `sample-isolation/` confirms the compiled normal Designer
  Sample still contains zero test/check/profile/retired-demo types or dispatch.
- Captures were inspected against the supplied neutral overview and Add Message
  hover reference: neutral/colored shell, blue File states, gold commands/tiles,
  popup/choice backing and lower QAT. This implements linear reference ramps with
  the independently adjustable F2 rim. A separate radial File reflection is not
  implemented or claimed; its fidelity remains a visual-review limit, not Aero.
  The native checks use offscreen windows and direct paint, not desktop pixels.

### User review and stop boundary

In both normal samples, choose **View > Themes > Office 2010 Blue** (expand the
gallery if its tile is scrolled out of the inline strip), then:

1. Return to Home. Switch Home/Edit/View and check the blue band, immediate
   connected selected outline and full-width blue body/lower QAT. No whole-ribbon
   flash should appear. Resize normally and try the existing density/layout controls.
2. Hover/hold an ordinary button and each split half. Compare the gold hover,
   deeper pressed state, checked toggle and selected gallery tile. Text/artwork
   should retain ordinary ink; targets must stay still.
3. Hover/hold/open/close File. Check its four blue ramps, white text and rounded
   top/square foot; closing restores idle. Current Backstage placement remains
   the existing style and is outside this slice's appearance review.
4. Choose Purple or Teal and turn **Color title bar** on. File and caption should
   follow the accent with white title text; gold command states and the light blue
   tab band should remain. Turn it off, choose Default accent, then Application
   theme to check the three independent resets.
5. For actual Visual Studio review, reopen the refreshed Designer Sample solution.
   Inspect View's new authored tile; in Edit Ribbon select Office2010Blue, preview,
   Apply, Undo/Redo, save and reopen. Check the new and existing gallery SVGs remain.
   Framework serialization checks passed, but this actual VS gate was not run here.

User appearance/continuous-motion acceptance is pending. Actual VS, physical
mouse/keyboard/IME, native four-corner silhouette/DPI symmetry, desktop materials
and mixed-monitor movement are separate gates. Existing 2024 pill and closing
handoff implementations are untouched; no unrelated accepted matrix was rerun.
Stop after F3. Next: **F4 below-tabs Backstage sibling**. The revised remaining
sequence is F5/F6 theming, F7 composed review and required F8 frame work.

### F3 header review corrections and shared File minimum — 2026-11-14

The user described the shell as beautiful, then reported a button-like bottom
border on hovered tabs and a rectangular patch around the ribbon minimize button.
They also requested a general File minimum-width setting, with wider defaults
for all delivered families except Office 2024. This feedback is not acceptance
of the corrections before recheck and does not start F4.

- Office 2010 sets `HeaderAppearance.FilledTabBottomBorderVisible = false` for
  unselected hover/pressed states. Top/side outlines remain; top corners stay
  rounded and the foot is square/open. The existing disjoint-clip frame helper
  paints the last fill row once, retaining alpha and every gradient stop. Default
  true restores the closed outline in other/custom themes. The selected tab/body
  connection and File button remain independent; targets/layout are unchanged.
- The minimize slot had repainted `Theme.Background` as a solid, and the derived
  header-utility theme's Color setter had cleared its fill companion. Utilities
  now retain the fill and repaint the backing in the full header coordinates.
  TabRow QAT receives the same coordinates. Composited gradient restoration uses
  SourceCopy without changing the caller's mode, avoiding doubled tint alpha.
  State/glyph bounds and all caption/animation/input owners are unchanged.
- `Theme.FileButtonMinimumWidth` is a general nullable metric, 1..1024 logical
  pixels, used by the shared header measurement for every theme/presentation,
  Classic/Simplified and both File routes. Null uses the legacy 50 fallback;
  Touch retains at least 44, text/padding can demand more, and tiny-strip safety
  clamps remain. Office 2010/2013/2019 presets now use **64**; 2024 retains its
  previous value. Explicit overrides, null/group/application Reset and atomic
  validation are covered. Idle/hover/pressed/open use one measured target.
- Focused Release runs pass **28/28** (`header-review.trx`) and **65/65**
  (`header-layout.trx`) under `artifacts/office2010-header-review/`. The disjoint
  scopes include 13 new cases, actual top/side-only paint, alpha, vertical and
  horizontal gradient restoration at 96/120/144/192 paint DPI, all four themes'
  File overrides/reset/validation, layout/density/routes, narrow bounds, existing
  header utilities, selected outlines, clipping and chrome geometry. An added
  native QAT-placement assertion passes 1/1 in `header-qat-placements.trx`; it
  overlaps the earlier case and is not an extra aggregate test.
- `eng/Test-Office2010Shell.ps1 -HeaderOnly` passes the independent package scope
  using only public APIs and its own model. Retained `public-final/` evidence includes
  four-theme default/override captures, open hover/pressed tab captures and the
  continuous native minimize slot in expanded/minimized states. Actual captures
  were inspected against the reported patch. This is direct paint/offscreen
  native evidence at actual 120 DPI, not physical input/VS/material acceptance.
- Normal Debug runtime/server/net472 client and both sample builds pass; the
  persistent Designer Sample is refreshed. Four additive API accessor entries
  bring F3's additions to 45, with Shipped unchanged. Existing test separation,
  2024 underline/pill logic, native frame and Backstage closing handoff remain.
  Current package is recorded in the continuation prompt. No unrelated accepted
  composed, corner, material or input matrix was repeated.

The current review result is in the themes ledger. The complete family and actual
VS/physical/native-silhouette gates remain separate. The successor F4 is below.

## F4 implementation and verification — 2026-11-14

Entered with a clean worktree at user commit `9f38496` (`2010 F3 Done`) on
`codex/Ribbonkit-Winform`. F4 stays uncommitted within `winforms/`; normal outputs,
authored sample content/resources and the shipped API baseline are retained.

### Delivered behavior and independent settings

- `RibbonBackstageStyle.Office2010 = 2` registers sibling layout/drawing helpers
  under the neutral bases, plus explicit below-tabs placement, separate-caption
  and existing whole-pane/page motion defaults. Palette and style remain independent.
- The live tab/File viewport bottom is transformed into host-client coordinates.
  Font, density, Classic/Simplified, QAT placement, nested ordinary Form and host
  reflow use that measured anchor. The pane covers the ribbon body/lower QAT and
  document, leaving the real caption/tab row and exposed QAT available.
- File remains open; the redundant Back target and its reserved space are hidden
  by default. File/current tab closes; another tab selects normally after page
  validation accepts. Only painted tab selection/connection is suspended, including
  contextual/merged tabs. Logical models and native input owners remain unchanged.
  F6/Shift+F6 cycles exposed headers, navigation and native page content.
- `BackstageAppearance` adds nullable `BackButtonVisible`, `TopSeamHeight` (0..32),
  `TopSeamBackground`, `PageDividerShadowWidth` (0..64), shadow color and finite
  opacity (0..1). Null follows the family; 2010 defaults are false/3/6/Black/0.18,
  existing styles retain visible Back and zero seam/shadow. Zero/Transparent hides
  the corresponding paint independently. Existing navigation/page/A10 roles win.
- The rail uses its full-height pale-blue ramp, square full-width blue selected
  rows and a white page. `IdentityAccent.NavigationStrength`, reference selected
  fill and border adapt with Accent; explicit navigation fill/border overrides win.
  The seam follows the effective open File ramp's bottom color. Divider shadow
  stays on the navigation side below the seam, including native child rows.
- Inert designer previews share placement/frame settings. Inline previews show
  File open and clear painted tab selection without changing runtime open/selection
  state or creating/painting/reparenting native page content. File/tab selection
  exits the below-tabs preview. No test code moved into the normal Designer Sample.

Host Layout must ignore the Backstage pane's own position updates: otherwise it
resets each whole-pane motion frame to its settled anchor. A focused failing travel
check reproduced this; the callback now distinguishes pane travel from host/ribbon
reflow. Existing clocks and the accepted 2019/2024 caption handoff are unchanged.

### Verification and limits

- **210 distinct focused Release cases pass on their latest selected runs**, not
  one full-suite run. `artifacts/office2010-f4/focused-latest-results.json` maps each
  case to its TRX. The initial 146-case regression run passed 140; six fixture
  assumptions were repaired and rerun. Additional layout, designer/input and new
  page-motion scopes pass. The final motion correction passes 24/24 affected cases.
  Coverage includes 96/120/144/192 paint DPI, null/zero/Transparent/reset, invalid
  atomic assignment, nested/measured native placement, contextual/merged headers,
  keyboard/validation, real travel/close/reversal and retained handles/parents/RTF/
  selection through page switching. Existing style/caption/page handoffs pass.
- The [public-package runner](../eng/Test-Office2010Backstage.ps1) uses an isolated
  package-only app with its own model/native content and no sample resources,
  helpers or internal access. The retained F3 package is
  `0.1.0-designer.local20261114T121614945Z`. Twelve old-theme direct-paint images
  (2013/2019/2024, neutral/Office renderer, 96/144 DPI) compare byte-for-byte.
  Native F4 checks cover 12 layout/density/QAT scopes, measured anchoring/z-order,
  exposed tab/File/QAT actions, validation, page switching, live accent, independent
  Back/seam/shadow settings and application-theme Reset.
- Both actual authored samples pass `--verify-office2010-backstage` through public
  APIs; Designer Sample dispatch stays in its dedicated package-only test host.
  The normal sample still contains no verification types or methods. Default and
  alternate-accent pane/client print composites were inspected. WinForms child
  printing does not preserve overlapping HWND z-order, so the saved Form composites
  explicitly print the verified live front pane last; these are not desktop captures.
- Debug runtime, designer server, net472 designer client, both normal samples and
  the dedicated test host build with zero warnings/errors. The persistent Designer
  Sample is refreshed in place; its exact current package is in the continuation
  prompt and `.local/last-refresh.json`. Twenty additive API declarations are in
  Unshipped; Shipped is unchanged. No unrelated accepted matrices were repeated.

This is focused/direct-paint/offscreen native evidence. Actual VS designer
load/save/reopen, continuous visible motion, physical input/IME, native corners,
desktop material pixels and mixed-monitor/DPI acceptance remain unrun. The selected
row uses reference linear ramps; a separate radial reflection is not claimed.

### User visual review

1. In both normal samples choose View > Office 2010 Blue. Designer Sample starts
   in Backstage File mode. In Showcase use its existing File > Backstage action.
2. Confirm the complete caption/tab row remains visible, File stays open, the
   selected ordinary tab has no white connection, and the round Back is absent.
   Inspect the blue seam, pale rail, square selected row and left-only page shadow.
3. Click File/current tab to close, then another tab to close/select. Try navigation
   pages, F6/Shift+F6, Escape and an exposed QAT action. Enter Notes, change page,
   close/reopen and confirm text/caret selection remains. Try an alternate accent
   and Color title bar on/off.
4. With motion enabled, watch complete opening/closing and a quick reversal; resize
   and maximize/restore, then inspect Simplified/Touch and the three QAT positions.
   Report any flash, clipped target or late tab connection separately from static paint.
5. Reopen the refreshed Designer Sample solution in VS. Choose Office2010Blue,
   preview Backstage, return with File/a tab, save/reopen and confirm the authored
   page controls and SVG gallery artwork remain intact.

Stop after F4. Next: **F5 Application Menu theming**. The required frame remains
separate in F8 after normal-theme review; no new family is part of this plan.

## F4 visual review corrections — 2026-11-15

The user supplied six additional images and eight corrections, then clarified
that the complete custom-card viewport needs its own border and subsequently
included the cards' flat selected/hover appearance too. This is a bounded review
follow-up over the retained uncommitted F4 work at `9f38496`, entirely in
`winforms/`. The caption-button glass request authorizes those buttons; the full
Aero frame is now required later F8 work, separate from these corrections. No card artwork, commands,
native targets or diagnostic tabs were replaced.

| Requested correction | Delivered result |
| --- | --- |
| R1: selected Backstage row follows Accent | Retained F4's IdentityAccent selected-ramp/border derivation. Live native pixels change with Green/Purple/Red, and both actual samples' Accent gallery actions recolor the selected row while native editors retain handles/parents/text. The current F4 recipe already passes this check; no extra recoloring callback was added. Refresh/reopen the selected package before rechecking the reported old appearance. |
| R2: flat Backstage hover with light horizontal edges | The 2010 preset uses a solid pale fill and lighter top/bottom edges. BackstageAppearance.NavigationHoverEdgeColor/NavigationHoverEdgeWidth are independent, supporting Empty/Transparent/zero/reset. Selected/pressed ramps remain dimensional. |
| R3: dimensional caption buttons | The 2010 preset uses blue hover/pressed reflection ramps for minimize/maximize/restore, red close ramps, outlines and white inner rims. CaptionButtonAppearance.StateChrome and CloseStateChrome are independent of fills, glyphs and native targets. Existing families retain their defaults. |
| R4: gallery/ribbon-minimize hover/press borders | GalleryAppearance.UtilityStateChrome routes the missing scroll/expand outlines and rims through shared gallery chrome. Header utilities have their own StateChrome. Explicit utility border color/width still wins; idle/disabled states stay inert. |
| R5: stronger minimize/modal-close states | HeaderAppearance.UtilityHoverBackground/UtilityPressedBackground/UtilityStateChrome keep utility states separate from tab/QAT paint. The 2010 preset supplies the ordinary gold command fills and outlines instead of weak header washes. |
| R6: custom-presenter utilities and cards | Popup presenter arrows now restore the actual full-popup gradient and use the themed gallery utility path. DrawGalleryTileState is a public renderer hook shared by built-in tiles and optional custom-card state paint. The Designer Sample calls it for selected/hover/pressed states; its paper artwork/labels stay ordinary designer-editable child controls. |
| R7: border around the complete custom presenter area | Shared DrawPopupContentFrame surrounds the whole gallery viewport or hosted custom UserControl, independently of the outer popup. PopupAppearance.ContentBorderColor follows EditorBorder then Border when Empty; ContentBorderWidth accepts 0..32 logical pixels (null one device pixel). Zero/Transparent hides it. Actual border clearance is reserved outside the native viewport; individual card borders remain separate. |
| R8: 2024 overflow text leaking through the body edge | Shared DrawText now preserves the caller's Graphics clip for ordinary and composited text. Actual narrow Classic/Simplified ribbon commands and group labels stay inside their measured BodyViewport; paint, icon clips and hit targets retain the existing geometry. |

On 2026-12-03, Office 2010 Backstage gained translucent hover fills and
horizontal edges when Transparent Backstage exposes Mica or Acrylic. The
opaque rail keeps its pale hover fill.

### Focused evidence and remaining gates

- **155/155 focused Release cases pass**, plus **2/2** new whole-ribbon narrow-body
  cases. The 19 new review cases cover solid/edge paint at 96/120/144/192 DPI,
  native live accent/ownership, gold utility fill/borders, caption depth/reset,
  opaque/composited clipping, four-theme viewport frame/reset and atomic invalid
  assignments. Relevant existing gallery presenter, inline ownership, caption,
  header/clipping and Backstage appearance checks pass. The initial frame check
  exposed the Empty EditorBorder fallback; it is corrected to the resolved border.
- [Independent package verification](../eng/Test-Office2010Review.ps1) compares
  retained pre-review package `0.1.0-designer.local20261114T161446455Z` with refreshed
  `0.1.0-designer.local20261114T221000305Z`. The old public DrawText path paints
  **2,526 text pixels outside the clip**; current paints **zero**. The gallery
  utility probe changes from **zero** matching state-border pixels to **286**.
  Own-model native checks pass all four theme viewport frames and shared card-state
  hooks with no sample helpers/resources/internal access.
- Both actual sample checks pass `--verify-office2010-review`; the Designer Sample
  check stays under tests. These use actual theme/accent actions, native row pixels,
  retained editor HWNDs/parents/text and real authored custom gallery cards. Native
  popup checks run serially to preserve activation ownership. The Showcase has
  another document-color gallery containing a Purple tile; the accent test selects
  the actual Accent gallery by identity instead of matching the label alone.
- Default/alternate-accent Backstage, 2010/2024 framed card viewports, caption
  hover/pressed reflection images and before/after/narrow-body captures were
  inspected under `artifacts/office2010-review/`. Normal Debug runtime, designer
  server/net472 client, both samples and the dedicated test host build cleanly.
  Twenty-two additive API declarations are in Unshipped; Shipped is unchanged.
- Extra foreground sample checks are **not passing acceptance**: inline presenter
  verification stops at "Focus the browsed row without selecting". An isolated
  host using pre-change card sources and the pre-review package reproduces the
  same assertion (`inline-baseline/evidence/result.log`). The separate foreground
  popup check loses its owner window and closes before capture (`popup-input`).
  These do not replace the passing focused/offscreen checks or establish physical
  input acceptance. They remain explicit live-review limits; no unrelated input
  coordinator or fixture assertion was changed to hide them.

Reopen the refreshed Designer Sample solution in VS. Recheck the eight items in
both samples, including actual Accent selection, all gallery arrows, card
hover/selection/press, the surrounding viewport border and a very narrow 2024
window. Inspect caption hover/press/maximize/restore and minimize/modal-close gold
feedback. Actual VS save/reopen, continuous motion, physical input/IME and mixed
monitor/material review remain separate. Stop here for recheck; next remains F5.

## Selected navigation hue and lower-band correction — 2026-11-15

The user's red-accent comparison reproduced two defects in the selected row:
independent RGB channel rebasing retained the reference blue channel's depth,
turning red/purple/green/orange identities toward unrelated hues. The default
selected ramp also peaked near 80% height and then darkened sharply, producing
the reported bright lower band. A check that only asserts "the pixels changed"
cannot establish accent fidelity.

Navigation now transfers relative lightness/saturation onto the selected accent's
hue. NavigationStrength still independently blends reference/full adaptation;
zero and matching-reference RGB retain the authored reference. Default selected
stops lighten smoothly through the whole row instead of creating a lower peak.
The 2010 selected/pressed row and derived outline use this navigation-specific
mapping. Explicit BackstageNavigationSelected and NavigationBorderColor retain
precedence, as do authored reference ramps, direction/alpha and independent Reset.
The public general AdaptFill recipe, File/caption fills, hover edges, utilities,
gallery cards/frame, native input and window geometry remain unchanged. No API
addition or new theme selector was needed.

Focused Release checks pass **24/24**, including six hues, four paint DPI,
selected/pressed native paint in both renderers, neutral accents, strength/reset,
explicit overrides and alpha/direction. Selected-row lightness is measured across
all paint scanlines away from text/borders, not only one endpoint.

The [independent package runner](../eng/Test-Office2010Navigation.ps1) compares
pre-correction `0.1.0-designer.local20261114T221000305Z` with refreshed
`0.1.0-designer.local20261114T225800298Z`. Red's maximum painted hue error falls
from **64.14 degrees to 0.53 degrees**; all six corrected ramps stay within two
degrees and have no downward lightness step. The retained baseline reproduces
the lower reversal. Before/after row sheets and live sample rows were inspected
under `artifacts/office2010-navigation/`.

Both actual sample `--verify-office2010-navigation` checks pass all six Accent
gallery actions and native row measurements, retaining editor handles/parents,
text/RTF/selection. The package consumer has its own model, no sample resources,
helpers or internal access. Normal Debug runtime/server/net472 client, samples
and the dedicated host build cleanly; Shipped/Unshipped API files are unchanged
by this correction. Earlier unrelated passed matrices were retained.

This is direct-paint/offscreen native evidence; user visual recheck and actual VS
review remain separate. Reopen the refreshed sample solution before rechecking
Red/Green/Orange and the area below the selected-row text. Stop here; next is F5.

## F5 implementation and verification — 2026-11-15

Delivered within `winforms/` on the user's `c3ae95f` baseline. Visual review is
pending; accepted Backstage paint is preserved. F6/F7/F8 have not started.

### Requested corrections

- The shared Application Menu surround/footer has the reference blue depth,
  white inner rim and blue frame. Navigation is `#FAFAFA`, the default page is
  `#ECEFF4`, and selected pages remain white. The default heading reveals its
  page instead of adding a blue patch; active headings keep a separate blue fill
  and rule. Menu heading ink stays blue when identity Accent changes.
- Navigation/right-pane command states gain rounded gold outlines and light
  inner rims. A real open split uses a 35% hover wash in the unhovered primary,
  full gold Hover in the arrow and a two-tone divider. Either physical hover
  fills both halves; press retains its own half. Whole-row dropdowns retain
  their single target and open fill.
- Per the user's final footer clarification, **hover and pressed fill interiors
  are unchanged**. Resting buttons gain a pale blue gradient/blue outline; hover
  and press gain their appropriate gold state borders/rims.
- Showcase's Save As was a whole-row dropdown. It now demonstrates a real split
  command, with the existing host action handler on the primary and its existing
  pane on the arrow. Designer Sample already authored a split Save As; no
  authored DesignerForm, UserControl, artwork or resources were rewritten.

These use additive roles on `RibbonApplicationMenuAppearanceSettings`, existing
StateChrome and actual renderer hooks. Explicit row/footer inks and widths win;
divider visibility/base width/Transparent ink suppress its highlight too. Fills
support alpha/direction/stops; null/Empty/zero and independent/group Reset retain
their documented meaning. Range validation precedes Theme/BuiltInTheme mutation.
The outer frame, inner panel, content, native controls, popup layout and targets
retain their existing owners. Public additions are in Unshipped; Shipped is intact.

References retained unchanged under `reference/themes/`:
[WPF default](reference/themes/office2010-appmenu-wpf-default.png),
[native before](reference/themes/office2010-appmenu-native-before.png),
[native state before](reference/themes/office2010-appmenu-native-state-before.png),
[WPF split hover](reference/themes/office2010-appmenu-wpf-split-hot.png),
[WPF selected split](reference/themes/office2010-appmenu-wpf-split-selected.png),
[native selection before](reference/themes/office2010-appmenu-native-selected-before.png),
[WPF footer hover](reference/themes/office2010-appmenu-wpf-footer-hover.png),
[WPF footer press](reference/themes/office2010-appmenu-wpf-footer-pressed.png),
[native footer hover before](reference/themes/office2010-appmenu-native-footer-hover-before.png),
[native footer press before](reference/themes/office2010-appmenu-native-footer-pressed-before.png).

### Verification and limits

- Focused Release: **125 distinct cases have passing latest results** across
  menu chrome/surface/content/hover/appearance and the new F5 tests. The initial
  run passed 120/125; five failures were new test sampling errors (the white
  surround rim at 144 DPI and the arrow-side divider position). After correcting
  those assertions, the eight affected parameter cases pass. Retain
  `artifacts/office2010-f5/f5-focused.trx`, `f5-repaired.trx` and their combined
  `focused-latest-results.json`; this is no claim
  of one clean full-suite run. New paint coverage uses 96/120/144/192 DPI.
- `eng/Test-Office2010ApplicationMenu.ps1` compiles the same independent source
  against retained package `0.1.0-designer.local20261114T225800298Z` and current
  `0.1.0-designer.local20261114T233250034Z`. The final retained comparison is
  `artifacts/office2010-f5/public-20261114T233438575Z/comparison.json`.
  At actual 120 DPI, default heading mismatch becomes a match; footer hover/
  pressed interior samples remain exact, while state-border pixels rise from
  0 to 264 per footer state and 0 to 458–506 per split state. Geometry and three
  2013/2019/2024 menu paint captures remain exact. Public native split/footer
  actions invoke once/dismiss; editor HWND/parent/text/selection survive pane
  switching. No Showcase resources, helpers, internal access or friend assembly.
- Both real authored samples pass `--verify-office2010-application-menu` at
  actual 120 DPI (`showcase-final` / `designer-final` artifacts). Designer Sample
  verification stays in its dedicated test project. Normal Debug runtime,
  designer/client, Showcase, persistent Designer Sample and its test host build.
  The persistent sample was refreshed in place with the current package above.
  Initial Showcase build was blocked by its running old process; it was closed
  normally, and the subsequent build passed. All outputs/evidence are retained.
- Default/selected native menu prints and footer/split state captures were
  inspected. This is offscreen/native-print and public API evidence, **not**
  physical pointer/keyboard/IME, actual Visual Studio save/reopen, continuous
  visible motion, native corner silhouette, desktop Aero/material or mixed-
  monitor acceptance. Unrelated accepted matrices were not rerun.

For visual review, reopen the refreshed Designer Sample solution and Showcase,
select Office 2010 Blue, and open File as Application Menu. Check the matching
Recent Documents background and footer at rest; hover/hold Options and a right-
pane command. Open Save As, move into its page, then hover/hold each split half:
the primary should be subdued only while unhovered, with a visible divider and
one shared perimeter. Check native page controls and ordinary File/Backstage
routing. Stop after this review; next is **F6 Options dialog theming**. F8 remains
required after F7.

## F6 implementation and verification — 2026-11-15

Implemented within `winforms/`, entering from the clean user commit `9a70d65`.
Current F5 review is in the themes ledger. F6 visual review remains pending;
F7/F8 have not started. References:
[default dialog](reference/themes/office2010-options-wpf-default.png) and
[hover/selected states](reference/themes/office2010-options-wpf-states.png).

### Delivered behavior

- Library Options, Ribbon/QAT/Simplified editors and secondary group/rename
  dialogs use a pale shell, separate neutral rail, blue footer and list wells,
  blue field/list frames and readable captions. Host application pages keep
  their own controls/styles. Native caption rendering stays Windows-owned.
- Ordinary buttons share the Application Menu footer's resting/hover/pressed
  fill values and state chrome. Disabled buttons have a muted blue treatment.
  OK remains the sole accent primary: an adjustable hue-preserving gradient
  darkens on hover/press with white text. Explicit fills, ink, widths and
  darkening overrides retain precedence.
- Native command lists and trees have gold hover/selection and inner rims;
  selected navigation/list/tree outlines follow Accent. Per the user's final
  clarification, **retain the selected red/accent outline and make it thin**.
  Defaults now use one device pixel for every Options outline (including button,
  rail/list/tree, field, icon picker and divider), avoiding the previous ceil
  rounding of an authored one-logical-pixel border to two pixels at 120 DPI.
  Explicit wider/zero widths remain independently adjustable logical values.
  Native focus cues stay separate. The navigation marker keeps its own setting.
- Hover never selects a page/row or changes a draft. Native row targets,
  checkbox/expand targets, scrolling, HWNDs/parents, source identity and draft
  Apply/OK/Cancel/Reset remain with their existing owners. Secondary name frames
  are opt-in through existing field overrides; legacy native fields stay native.

Shared roles are additive on OptionsAppearance; 48 accessor entries are in
Unshipped and Shipped is unchanged. Background colors validate as opaque/Empty;
gradient depth, widths and nested rims validate before Theme/BuiltInTheme mutation.
Null/Empty/Transparent/zero, inert empty groups and independent/group Reset remain.
Choose native background/label/geometry settings before opening, consistent with
the existing construction/layout contract. Ordinary state paint remains live.

Scrollbar feasibility was checked against Microsoft's
[native scrollbar model](https://learn.microsoft.com/en-us/windows/win32/controls/about-scroll-bars)
and [owner drawing support](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/controls-with-built-in-owner-drawing-support).
The standard bars are nonclient UI, separate from item painting. This slice
retains the Windows scrollbar skin and input/accessibility behavior; it does
not introduce a replacement scrollbar or change system-wide colors. Wells,
frames and row states are themed. Full WPF scrollbar visual parity is not claimed.

### Verification and limits

- Latest focused Release evidence has **161 passing cases and one baseline
  failure**, combined in `artifacts/office2010-f6/focused-latest-results.json`.
  New tests cover 96/120/144/192 DPI, six primary accent hues, darkening, explicit
  override/zero/reset/validation, inert empty alpha compositing, native hover/
  TopIndex without selection changes and opt-in rename fields. The final
  `f6-thin-outlines.trx` passes all 12 affected/new parameter cases and verifies
  one-device-pixel outlines across all Options roles; explicit wider strokes win.
- The unrelated existing popup-context test
  `Contexts_in_group_minimized_body_and_overflow_keep_source_identity_and_preserve_flyout`
  fails with an empty target collection at line 140 on current and retained
  pre-F6 runtime `0.1.0-designer.local20261114T233250034Z` in an isolated copy of
  the same test host. Keep `f6-existing.trx`, `f6-new-and-retry.trx` and
  `f6-baseline-context.trx`; do not report one clean full-suite run or repair
  unrelated popup behavior within F6.
- `eng/Test-Office2010Options.ps1` independently builds against public packages
  without Showcase resources/helpers, internals or friend access. The final
  current scope is `public-20261115T040423872Z`; retained baseline evidence is
  `public-20261115T000621174Z/baseline/evidence`. Blue/Red, Classic/Simplified/QAT,
  list/tree hover/selection/scroll, button states, native ownership, isolated
  drafts, rejected validation, Apply/OK/Cancel, draft Reset and real secondary
  group/icon-picker/rename dialogs pass at actual 120 DPI. Default native list/
  button outlines measure one device pixel. Three ordinary-button resting PNGs
  for 2013/2019/2024 remain byte-exact; this is not whole-dialog pixel parity.
- Both actual samples pass `--verify-office2010-options`, including final thin
  borders and secondary dialog checks (`showcase-verified`, `designer-verified`).
  Normal Debug runtime/designer/client, Showcase, persistent Designer Sample and
  dedicated Designer Sample test host build. The persistent sample is refreshed
  in place to `0.1.0-designer.local20261115T040042852Z`; authored Forms/resources/
  artwork were preserved. Its test host needed restore after package refresh;
  the earlier no-restore build against the old package is retained as a failed
  attempt. Intermediate packages, captures and checks are also retained.
- Native-print captures were inspected. Early capture assertions were corrected
  to snapshot synchronous hover before real offscreen mouse-leave notifications,
  and to observe Cancel restoration before native TextBox disposal. The rename
  check now selects the custom tab explicitly instead of rechecking its group.
  These fixture repairs are distinct from runtime fixes. Actual Visual Studio
  save/reopen, physical input/IME, visible motion, native caption/corner/material
  and mixed-monitor acceptance remain separate. No unrelated passed matrix was
  repeated as a completion gate.

For review, reopen the refreshed sample solution and Showcase. Select Office
2010 Blue, open Options, and compare ordinary buttons with the File-menu footer.
Try Blue/Red; hover a different list/tree row while retaining the selected row.
Check the thin accent selection outline, thin blue/gold borders, native focus
cues and OK darkening. Review Ribbon, QAT and Simplified pages plus New Group/
Edit, then try validation, Apply and Cancel. Stop after F6 review. Next:
**F7 composed normal-theme review**, followed by required **F8 Aero frame**.

### F6 listbox repaint follow-up — 2026-11-20

The user reported a flash when hovering or clicking a command list. The themed
Options listboxes now invalidate just the old and new hover rows without an
erase. The owner-draw callback composes each row before copying it to the list.
Row-local coordinates keep the text and focus rectangle aligned with the icon
and fill. Native selection, input and scrolling still belong to ListBox.

The retained pre-fix package produced one background erase on hover. The
fixed native check saw zero on hover and click, and verified selection, keyboard
navigation, scrolling and handle retention. Ten focused checks pass, including
row placement at four scaled sizes and keeping a partial row offscreen if its
paint fails. The independent package check and both sample Options checks pass
at 120 DPI. The Blue and Red Classic dialog and hovered-list captures exactly
match the pre-fix captures. Evidence is under `artifacts/options-list-repaint/`.
The refreshed Designer Sample uses `0.1.0-designer.local20261120T014843042Z`.

Current live review status is in the [themes ledger](THEMES-PLAN.md#current-status-and-review-ledger).

## F7 composed review evidence — 2026-11-20

The composed check completed on the clean F6 baseline `f0cc1c7` at 120 DPI in
Showcase, Designer Sample and an independent app built with public package
`0.1.0-designer.local20261120T014843042Z`. The check runs on one window per app,
using the two authored samples and an independent model. Normal Debug builds
pass. The composed check reused the existing package.

- All four Classic/Simplified and Compact/Touch combinations survived narrow
  and wide resizes on the same form and ribbon HWNDs. Each app reported 16
  transitions starting and settling, including both tab animations and
  Backstage opening, page changes and closing.
- A command menu and document gallery opened after resizing. The colored
  caption survived the Backstage, File and Options handoff and reset to the
  neutral preset. The split File pane and footer dispatched in order. The
  independent app connected its footer to the shared modal Options command.
  Both samples exercised their authored footer action and then their public
  Customize Ribbon command on the same window.
- Cancel left a staged QAT change out of the live model. Reopening Backstage
  restored the same page editor, parent, text and selection. The document
  gallery reopened with the same source items, artwork and selection, including
  the Designer Sample's custom presenter.
- Final logs and direct-print evidence are under `artifacts/office2010-f7/` in
  `public-final/native`, `showcase-composition` and `designer-composition`.
  The independent runner is `eng/Test-Office2010Composition.ps1`. Live z-order
  was checked before assembling the Backstage print, since printing a whole
  form can layer overlapping child windows differently. Earlier fixture
  attempts with an oversized group and the Designer theme gallery selection
  are retained. The new checks reuse the F2–F6 results and the accepted
  Backstage review.

### F7 gallery popup scroll repaint — 2026-11-20

The Showcase recording showed the Office 2010 theme gallery gradient jumping
and forming a horizontal seam during scrolling. WinForms moved the painted
pixels and repainted only the newly exposed strip. The built-in gallery popup
now repaints its full viewport when native scrollbar or wheel input changes
the scroll position. The background uses the same viewport coordinates while
the tiles and headings follow the native scroll position.

Both repaint regressions failed against the prior runtime and passed with the
fix. All 14 focused gallery checks passed. A separate app using only the public
package reproduced the gradient shift on the prior package. On
`0.1.0-designer.local20261120T021720486Z`, its screen captures at 120 DPI showed
an identical gradient in the gutter after scrollbar and wheel scrolling in both
directions. Both samples were rebuilt in Debug. The live thumb drag in the
Showcase remains for review.

### F7 Backstage navigation release repaint — 2026-11-20

The Designer Sample recording showed the pressed navigation row briefly
reverting to hover before the new page became selected. The WinForms button
repaints during mouse release before dispatching Click. RibbonKit now holds the
pressed visual through that paint and clears it after release processing.

All 43 focused Backstage checks passed. A separate app reproduced the release
paint using the prior package. With `0.1.0-designer.local20261120T023154309Z`, it
verified 20 alternating Info and Print clicks at 120 DPI with no unselected
release paint. Capture cancellation cleared the pressed state and both page
editors retained their handles, parents and text. Both samples rebuilt in
Debug. Physical click review in the Designer Sample remains open.

### F7 Backstage navigation icon colors — 2026-11-20

Office 2010 Blue now enables the existing monochrome navigation icon setting.
The shared renderer uses each icon's alpha mask with selected white or the
rail's normal `#1E1E1E` ink, including for Showcase artwork with its own colors.
Both new vector and bitmap cases failed on the prior preset. All 31 focused
checks passed with the updated preset. At 120 DPI, direct captures verified
Info and Print selection in Showcase and fixed-color artwork in a separate
app using public package `0.1.0-designer.local20261120T023852144Z`. Both samples
rebuilt in Debug.

On 2026-11-20 the Office 2010 preset added light-gray (`#DCDCDC`) navigation
text and icon silhouettes while a row is held. On release a selected row uses
white and a cancelled press returns to the ordinary ink. The 28 focused
checks passed. An independent consumer loaded the package in its own app
and in both sample forms at 120 DPI. Mouse-message captures verified idle,
held, cancelled and selected ink. The running Designer Sample held its
Debug output open during the in-place refresh.

### F7 live walkthrough

1. In **Showcase** and **Designer Sample**, choose **View → Office 2010 Blue**.
   Try Blue and Red with **Color title bar** on and off. With motion enabled,
   switch tabs and resize from wide to narrow and back. Try Classic and
   Simplified with Mouse and Touch spacing. Maximize and restore once.
2. Open a command dropdown and a gallery, then dismiss each. In the Showcase
   **View** tab's theme gallery dropdown, drag the scrollbar thumb both ways
   and use the wheel. The cards should move over a fixed gradient with no seam.
   Open File in Application Menu mode and try **Save As**. In Backstage mode,
   switch pages and close using File or a ribbon tab. In Designer Sample,
   alternate between Info and Print and watch the clicked row on release.
   Check for a flash at the title/ribbon handoff and confirm that the page
   keeps its text when reopened.
3. Right-click the ribbon and choose **Customize the Ribbon**. Hover and click
   the list and tree, then Cancel a draft change. Reopen File and the gallery
   to check that the normal surface and prior selection return.

These steps cover visual motion, physical input and native caption behavior
that the offscreen runs cannot judge. Actual Visual Studio and mixed-monitor
review remain separate. Once F7 is accepted, continue with
[F8](#f8-required-aero-inspired-frame-experiment).

## F8 implementation and verification — 2026-11-20

The frame is opt-in through `RibbonForm.FrameAppearance`. Office 2010 Blue
supplies the reflected fallback and active and inactive perimeter colors.
`AeroFrameAppearance` on a custom theme can supply a different palette. When
the active band uses Acrylic or Mica, it applies one tint over the system
material. Inactive windows use the opaque inactive palette. Color title bar
in the samples uses the selected accent as the Aero tint while Aero is enabled.

- Ten focused F8 cases passed, including gradient continuity at 96, 120, 144
  and 192 paint DPI, all three QAT positions, material alpha, property Reset,
  Backstage ownership and caption/resize hit targets. Related checks passed
  94 of 96. The two failures in `WindowBackdropTests` reproduced on pre-F8
  `41deadb` at lines 96 and 133.
- Both samples and a separate app using public package
  `0.1.0-designer.local20261120T025454196Z` passed at 120 DPI. Checks covered
  active and inactive paint, accent tint, Acrylic selection, maximize/restore,
  the rounded-corner preference, standard appearance Reset and retained
  Backstage editor handles. Normal Debug outputs were rebuilt.
- The desktop fixture captured the native opaque and Acrylic frames on Windows
  11 build 26300 at 120 DPI. Acrylic blurred a patterned test window across
  both upper rows. The document stayed opaque. Captured native perimeter pixels
  matched the expected active tinted and inactive colors. The border-color
  attribute returned no readback value. Evidence is under `artifacts/office2010-aero/`.

### F8 restored window edges — 2026-11-20

The caption and tab treatment now continues down the left and right edges and
across the bottom of a restored window. Office 2010 uses six logical pixels on
each edge. The ribbon, docked content and Backstage fit inside that frame.
Maximizing removes the inset, restoring brings it back, and Standard removes
it. Windows still owns the outer resize frame and the caption actions.

`RibbonAeroFrameAppearanceSettings.RestoredFrameThickness` lets a theme choose
the width, including zero for just the upper band. The shared palette controls
the opaque fallback, tint and perimeter colors. A future Office 2007 theme can
supply its own palette and use the same frame layout and painting.

- All 53 focused Aero, RibbonForm, Backstage and caption handoff checks passed.
- Showcase, Designer Sample and an independent consumer using public package
  `0.1.0-designer.local20261120T081333017Z` passed at 120 DPI. The independent
  consumer also exercised a custom palette with a ten-logical-pixel frame.
- Desktop captures at 120 DPI show the opaque and Acrylic treatments at the
  left, right and bottom edges. Sampled pixels confirm the Acrylic treatment
  reaches each edge and the document stays opaque. Evidence is under
  `artifacts/office2010-aero-edges/desktop/`.

### F8 neutral solid frame — 2026-11-20

Solid Aero uses the inactive frame's blue-gray gradient and perimeter color
regardless of activation. The frame tint takes effect over native material.
The original Office 2010 Standard palette remains the reference for the solid
toggle, with the neutral Aero ramp keeping the two treatments close.

All 11 focused Aero checks passed. The packaged consumer, Showcase and
Designer Sample passed at 120 DPI using `0.1.0-designer.local20261120T082429873Z`.
At 120 DPI, desktop pixels matched across the solid active, solid inactive
and Acrylic-to-solid states. Active Acrylic retained visible tint and material.
Captures are in `artifacts/office2010-aero-solid/desktop/`.

### F8 visual walkthrough

1. With a solid backdrop, choose **View → Office 2010 Blue → Aero frame**.
   Toggle Aero and check the blue-gray gradient and the restored left, right
   and bottom edges. Switch focus to check that the solid color holds.
2. Choose **View → Window → Backdrop → Acrylic** in Showcase, or **View → Acrylic
   backdrop** in Designer Sample. Try an Accent swatch with **Color title bar**
   enabled. Move a window behind the ribbon, then switch activation. Check that
   the frame treatment continues along the edges and the document stays opaque.
3. Resize from an edge and try Snap Layouts. Verify that maximizing hides the
   edges and restoring brings them back. Open and close Backstage, then turn
   Aero off and confirm the standard frame returns.

Physical Snap hover, mixed-monitor behavior, actual Visual Studio designer
and older Windows material behavior remain separate review gates.

## Message panel appearance

Office 2010 Blue uses the WPF reference's four-stop gold gradient on each
row, square edges and full-width amber dividers. The default blue shield
includes an exclamation mark. The close target uses an amber outline when
hovered or pressed. The shared motion painter extends the row dividers to
both edges for themes that omit side borders.

On 2026-11-28, all 74 focused Release cases passed, including the new
96, 120, 144 and 192 DPI raster checks and the animated-divider regression.
The results are in `artifacts/office2010-review/message-panel/focused-release.log`.
Showcase and Designer Sample built in Debug. Designer Sample was refreshed in
place with local package `0.1.0-designer.local20261128T144002481Z`.

For live review, select **Office 2010 Blue** in Showcase, then choose
**View → Messages → Add message** several times. Hover the action and close
targets, dismiss a row, and reopen the stack. Review the yellow ramps and
the full-width divider as the rows move.

### Message action button follow-up

Office 2007 Blue and Office 2010 Blue share each theme's Application Menu
footer fill, rim, corner and hover/pressed settings. Office 2007 uses the
creased gradient and Office 2010 uses the smooth gradient. The Office 2010
disabled gradient and border remain translucent over the yellow panel.
Office 2024 Flat uses the stronger neutral outline at its existing inset.

All 99 focused Release cases passed. The four-DPI raster cases compare the
2007 and 2010 message-action paint with their footer buttons and check all four
Flat border edges. Results are in
`artifacts/office2010-review/message-panel/action-buttons-final.log`.
The Debug Showcase build passed and Designer Sample was refreshed in place with
`0.1.0-designer.local20261128T144921669Z`.
Live review of these action-button changes is pending in all three themes.
