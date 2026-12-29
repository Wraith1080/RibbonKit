# Future theme candidates

Aurora, Warm Sand and Graphite Copper remain design candidates. The Office 2021
trial is available as a `RibbonTheme` value for review.
Crystal Light has begun staged promotion into RibbonKit. Current support is in
[WPF theming and rendering](WPF-ADVANCED.md#theming--rendering).
The remaining intended order is Aurora → Warm Sand → Graphite Copper;
Evergreen, Aubergine and Polar Slate remain exploratory.

## Architecture and intake

Keep one shared template family, complete token-key parity, dynamic resources,
opaque backdrop fallback and application-owned icons. Add narrowly scoped tokenized
geometry only when existing metrics cannot express the approved reference. Public
new-theme enum/API additions require review and XML documentation.

### High priority: audit Crystal duplicates before further integration (recorded)

Before the next Crystal feature slice, inventory its Showcase styles, copied
templates, presentation helpers and runtime Crystal templates against the
existing shared RibbonKit controls, tokens and behavior. For each override,
record the visual or behavioral difference it actually needs. Remove copies
that only repeat shared layout, RTL mirroring, localization, state handling or
cleanup; express genuine control styling through shared templates and theme
tokens, and keep host-owned presentation in Showcase. In particular, verify
physical RTL placement before adding direction-specific column or dock logic:
inherited WPF `FlowDirection` already mirrors many layouts.

Check each retained override against the Office themes and dark variants,
including localization and theme-switch restoration. Use focused realized-control
checks for any changed behavior and leave live appearance to screenshot review.
Report proposed runtime or public API changes before implementing them. This
audit is a prerequisite for further Crystal integration, not a request to change
all theme presentation at once.

First pass before Print Preview (2026-09-28): `Crystal.ControlStyles.xaml` uses
shared templates for menu rows, combo/text inputs and galleries through scoped
resources. Its check box, radio button and ScreenTip templates retain distinct
focus, selected-lens and reflection visuals; they inherit shared RTL behavior.
`Crystal.Customize.xaml` changes Options paint and tree appearance while using
the built-in customization pages and actions. The keyed Crystal Backstage
templates change layout and paint while using shared Backstage state, navigation
and localization. Showcase presentation helpers provide host backdrop, shadow,
QAT, scrollbar, message and contextual effects; Print Preview needs none of
these helpers. Two candidates for later simplification are the structural copy
in `Crystal.OptionTemplates.xaml` and the thin `Crystal.Backstage.xaml` resource
wrapper. Preserve their accepted visuals and resource scope until a focused
replacement proves equivalence. The option-template copy and the control-style,
input and option resources were promoted in slice 4, customization resources in
slice 5, and the Backstage wrapper was simplified in the duplicate audit.

### High priority: portable theme presentation (revised 2026-09-30)

The [Crystal portability and Office 2007 orb integration plan](13-CRYSTAL-PORTABILITY-AND-ORB-PLAN.md)
now defines the bounded promotion slices. Slices 1–5 implement the Office 2007
default orb, theme-owned header inset, public orb glyph template and portable
Crystal control resources and built-in customization pages. Slice 6's first QAT
pass now supplies the shared light/dark drawer, body coordination and shadow;
the message-bar pass now promotes action chrome and message-only body rounding.
Its library-only consumer, 100 focused/417 eligible runtime tests and all 85
snapshots pass; the existing 77 captures are unchanged. Fresh light/dark screenshots
verify the expanded TabRow QAT/two-notice appearance. The user confirmed independent
action/close dismissal and reopening in both themes. Minimized below-ribbon QAT
screenshots also verify four rounded corners, notice spacing and unclipped actions
in light/dark. The user confirmed independent minimized action dismissal and
restoration of both notices after expanding, adding and minimizing, without
leftover shadows. The bounded message-bar live review is complete; broader
motion/keyboard/DPI checks remain pending. The application-menu pass now promotes
frame/pane paint, rounded content and split rows, responsive width and an
outside-only shadow into shared templates/tokens. The Release solution build,
116 focused/417 eligible runtime tests, RibbonKit-only consumer and all 99
snapshots pass; the previous 85 captures are unchanged and 14 new menu images
were inspected before approval. Fresh light/dark screenshots now verify the
default Recent Documents page, Save As split pane, Publish dropdown, rounded frame/footer,
readable content and host backdrop. The user confirmed Esc closing, Save As
primary/pane and Publish pane command handling, and default-page restoration
on reopening in both themes. Narrow default and Save As pages fit in both themes,
including all four wrapped descriptions and visible footer actions. The user
reported normal width restoration after widening. Save As also fits above two
notices with the ribbon minimized; Esc closing and default-page restoration are
confirmed in both themes in that state. RTL default and Save As screenshots
verify mirroring, mixed text and the lab's full bilingual label on two lines.
Its host-owned wrapping correction passes focused tests and fresh appearance
review (§3.201). The user confirmed RTL Esc closing, default restoration on
reopening and return to LTR in both themes. The bounded RTL review is complete;
fresh 200% light/dark captures show the corrected footer fully visible (§3.202).
Alignment and Esc closing after returning to 125% are confirmed in both themes.
The bounded footer appearance/return check is complete. Scrollbar-arrow clicks
then exposed command-click dismissal; the shared handler now exempts ScrollBar
descendants (§3.203). The user confirmed scrollbar buttons scroll without closing
File in both themes. The user also confirmed Tab navigation and Esc closing
after tabbing. Repeated File open/Esc/quick-reopen motion passed in both themes.
Thumb/wheel/track scrolling and reverse keyboard traversal, including footer
reachability and focus cycling, are now confirmed. The bounded slice 6 live
review is complete. Reduced motion, broader DPI transitions and deferred layout
issues remain open. Utility chrome and scrollbar promotion is next in slice 7.
The bounded QAT live review is complete: light/dark drawer states and corrected
minimized/message corners, TabRow/title-bar placement, mixed-command overflow,
direct/nested Paste and Select menus, Esc closing and reopening with all commands.
Real 200% screenshots and a live 125% → 200% → 125% change/return passed with
Showcase open and Select reopened after the return. The user confirmed cleanup
and restoration of the original five-command below-ribbon QAT at 125%.
Other popup states, broader DPI and slice 5's customization acceptance remain
open; this QAT checkpoint does not complete all of slice 6. After the promotion slices,
migrate important preview-only demonstrations to the main Showcase and remove
the separate Crystal preview window (slice 10).

The earlier Showcase-only adapter registration proposal is superseded. It could
organize Showcase's code but would not make the Crystal appearance available to
another RibbonKit consumer through `ThemeManager.Apply`.

The Showcase presentation audit found these Crystal portability gaps:

- The formerly sample-only control styles, input/option resources and ScreenTip
  materials moved into shared templates and tokens in slice 4.
  Built-in Options page appearance, including rounded list/tree frames, moved
  into shared resources in slice 5. `CrystalCustomization` now only scopes
  preview scrollbar tint; that remaining helper belongs to slice 7.
- `CrystalQuickAccess` and its callers were removed in slice 6's QAT pass;
  a RibbonKit-only consumer obtains its paint and geometry through shared
  templates/tokens. The preview's document underlay remains host-owned and
  lacks a reusable optional bounds/fade contract (slice 9).
- `CrystalMessagePresentation` and its callers were removed after the shared
  message action template/theme style and body-corner token passed the
  RibbonKit-only consumer. Message content, action policy and comparisons stay
  with the host. Expanded stacked screenshots and independent action/close/reopen
  behavior are verified in light/dark, as is minimized below-ribbon QAT/two-notice
  appearance and independent minimized dismissal/restoration without leftover
  shadows. The bounded message-bar live review is complete (§3.199).
- `CrystalApplicationMenuPresentation` and `CrystalMenuShadow` were removed
  after the shared menu passed consumer verification (§3.200). The remaining
  `CrystalApplicationMenuBackdrop` attaches only captured host blur; its optional
  integration contract remains slice 9 work. The default page, Save As split and
  Publish dropdown have fresh light/dark appearance evidence. Esc closing,
  split-primary/pane command invocation and default restoration are confirmed
  in both themes. Narrow default/Save As appearance, description wrapping and
  reported width restoration are recorded. Save As above two notices with the
  ribbon minimized, Esc closing and default-page restoration are verified in
  both themes in that state. RTL default/Save As appearance and the corrected
  bilingual lab label are verified in light/dark (§3.201). RTL Esc closing,
  default restoration on reopening and return to LTR are confirmed in both
  themes. The shared menu now bounds its height and scrolls content independently
  of the footer; host-captured blur no longer affects measurement (§3.202).
  Fresh 200% light/dark screenshots show the complete footer; alignment/Esc
  closing after returning to 125% are confirmed in both themes. Scrollbar-arrow
  dismissal is corrected in the shared click handler (§3.203), and the user
  confirmed scrollbar buttons now keep File open in both themes. Tab navigation
  and Esc closing after tabbing are also confirmed by the user. Normal repeated
  opening/Esc/quick-reopen motion passed in both themes. Thumb/wheel/track
  scrolling and reverse keyboard traversal, including footer reachability and
  focus cycling, are now confirmed, completing the bounded live review.
  Reduced motion, broader DPI transitions and deferred layout issues remain
  open. The [live review checkpoint](13-CRYSTAL-PORTABILITY-AND-ORB-PLAN.md#remaining-slice-6-live-review)
  separates that acceptance from broader gaps.
- `CrystalUtilityChrome` and `CrystalScrollBars` still modify built-in control
  chrome or template parts after theme selection. Promote their generic geometry
  and paint into RibbonKit in slice 7.
- `CrystalContextualTab` is a Showcase-only subclass. Ordinary `RibbonTab`
  consumers cannot obtain its contextual material; integrate it with the
  shared tab/template contract. `CrystalPalette` supplies full material tint
  beyond the library's current accent behavior and needs an explicit shared
  policy if that tint is part of the Crystal theme promise.
- Menu and popup snapshot blur depend on a host visual and update lifecycle.
  Keep them explicitly optional until a reusable host integration is designed;
  do not make the core Crystal controls depend on Showcase capture code.

`AcrylicGlassPresentation` is the only other named presentation adapter in
Showcase. It implements the optional Glass look over Mica or Acrylic, not the ordinary
Office theme palettes. If that look is offered as a RibbonKit feature, give it
a reusable opt-in path. Showcase's preview comparison, document edge fade,
MDI editor content, Print Preview paint, icons and saved preferences remain
application-owned. The shared MDI and Crystal Backstage templates are already
in RibbonKit.

Do not confuse a sample theme choice with a sample-only control implementation.
The shared Ribbon style selects `RibbonApplicationButtonShape.Orb` by default
for Office 2007 and `Tab` for other themes; Showcase also initially selects the
application menu for Office 2007 and Crystal. Showcase separately exposes the
2007/2010 Aero frame, Backstage design/translucency and Mica/Acrylic switches,
then mirrors File-surface settings into its Localization/RTL lab. These are
host policies using public RibbonKit options. The orb chrome, two-pane menu,
Backstage layouts, Aero frame and their behavior are implemented in RibbonKit.
`ThemeManager.Apply(Office2007)` now selects the orb on a ribbon with no local
shape override. It does not select a File surface for another app; that remains
an independent host decision.

The shared orb accepts a host `ApplicationOrbGlyphTemplate`; `null` retains
the built-in glyph. Writer migrated its W mark to that hook on 2026-10-02;
the active portability plan owns current acceptance. Showcase uses the built-in glyph.

Promote one bounded control family at a time with Office light/dark parity,
theme-switch cleanup, RTL/localization checks and a separate consumer test.
Report any runtime or public API proposal before implementing it. Live material
and popup appearance still need user screenshot review.

Before implementation, establish name/provenance, representative ribbon/title/File/
menu/control images, palette variants, accent/material policy and geometry differences.
## Office 2021 reference direction

The 2026-11-29 trial uses Office 2019 command geometry, 2024-style tab and File
indicators, and a square, full-width ribbon body. The Office 2024 shadow profile
follows the lower ribbon edge in expanded and minimized layouts. The message
panel uses its bottom-border brush for the line across its top edge. The existing
Colored Title Bar option confines the accent to the caption row.
Showcase starts with Classic Backstage and its light neutral page. Writer retains
its independently configurable Backstage setting.

Live visual acceptance against the supplied references is pending. See the
[implementation record](history/library/13-flat-theme-variants.md#3283-office-2021-theme-trial--2026-11-29).

## Original palettes

### Crystal light study — 2026-09-16

An experimental Office 2024 derivative is available in Showcase under View → Theme →
Crystal preview, or by launching Showcase with `--crystal`. It opens a separate window
with window-scoped Office 2024 tokens and `Themes/Crystal.Light.xaml` overrides.
The shared base palette is also selectable in the main Showcase window as Crystal Light.
Compare 2024 removes/reinstates the overlay without changing saved preferences.
The first slice covers title/ribbon surfaces, selected/hover/disabled controls and an
Arrange dropdown. It uses opaque gradients, bright edges and rounded geometry;
it does not implement live blur/refraction or add a public theme enum.

Live inspection found that dropdown templates also consume `Ribbon.ContentBackground`.
Its initial translucency exposed underlying text through menus, so this study keeps
that brush opaque. Separate popup/material tokens need consideration before real
translucency. Dark mode, system materials, whole-surface coverage and DPI/RTL acceptance
remain later slices. The initial Showcase Release build passed with zero warnings/errors.

The 2026-09-21 interaction pass replaces the bright white hover cap/rim with a faint
blue tint and a low-contrast outline. Pressed/open controls use an opaque radial
highlight near the lower center, with a shaded top edge and light lower rim; checked
controls use a quieter version of the same shading. The extra white inner outline is
removed. These are palette-only changes in the preview, using the existing shared
templates and animation policy; no new motion or runtime APIs are introduced.
Showcase Release build: zero warnings/errors. Live checks covered dropdown hover/open,
Escape dismissal and Office 2024 comparison in both directions on the current display.
No full-suite or new DPI/RTL acceptance is claimed; visual acceptance remains with the user.

Follow-up feedback requests the content card's mixed white/dark outline on hover.
The hover rim now grades from white at the top to blue-gray at the bottom, retaining
the quiet fill and the pressed/open shading. Visual checking of this revision is
delegated to the user at their request to conserve usage; the prior live checks above
apply to the earlier revision.

The user's clarified preference is the localized-reflection version: a vector drawing
brush with steady blue-gray sides, a white top-center glint and darker bottom-center
shading. Its slight inset impression is preferred to the full-height gradient's apparent
taper. This version is restored with the original reflection radii (0.48, 0.10).
Geometry, fill and pressed state are unchanged. Visual checking remains with the user.

The next tab study adds a pale-blue radial selected fill and reuses the chosen button
rim, with a 60%-opacity rim and faint blue wash on hover. After feedback, the ordinary
selection underline uses an icy gradient (white upper edge, pale blue center, blue-gray
lower edge) instead of solid blue; the gray hover underline is hidden. The existing
marker geometry and motion are retained. Contextual tab markers retain their own tint.
The 55%-opacity revision proved too subtle in user review. The current marker instead
explores an air bubble inside glass: a pale luminous center bounded by blue-gray upper
and lower edges, plus a localized white glint, at 90% brush opacity. It retains the
existing pill geometry and motion; this is brush shading, not optical refraction.
All tabs reserve the same top/side border thickness to avoid label movement on state
changes. The shared rim drawing leaves the accepted button appearance unchanged.
This remains a Showcase-only token overlay. The initial tab Release build passed with
zero warnings/errors; the marker follow-up also passed, with two transient copy-retry
warnings from the running preview. Tab switching, hover and visual acceptance are left
to the user as requested.

**Contextual tab study and button refinements — implemented for review:**
Showcase now includes teal Picture Format and purple Table Design tabs. Each has a
Change tint command. `CrystalContextualTab` derives selected/hover surfaces, rims,
darkened header text and the bubble marker from its effective solid contextual brush;
ordinary tabs remain neutral. The adapter updates on color changes and clears its
overrides for Compare 2024. Non-solid contextual brushes retain standard rendering.
The existing shared template is reused; the adapter binds its scoped text token to
the `ContextualHeaderText` part and therefore needs review if that part changes.

`RibbonTab.ContextualSelectionBrush` is an optional marker-only override, with null
falling back to the existing contextual tint. This additive API is needed to preserve
glass marker shading without applying that same brush to the header text. The marker
binding follows override replacement/removal and live context color changes.
Compact Clipboard/Text preview controls now use 3-DIP corners (large buttons retain
8-DIP corners); pressed fills are slightly deeper with a blue-gray lower border.
These compact metrics remain scoped to this preview's control stacks.
The popup follow-up reduces the shell radius from 12 to 8 DIP and scopes a 4-DIP
radius to menu rows through a resource-only style. Shared templates, padding and
shadows are unchanged; visual acceptance remains with the user.
The pressed/checked follow-up adds a soft reflection inside the lower part of the
fill, fading horizontally before the corners. Pressed/open controls use a deeper
lens fill; checked controls use a lighter fill with a quieter reflection. Both keep
a blue-gray outer edge. Hover, geometry and animation are unchanged; this is still
gradient/drawing-brush shading, with visual acceptance left to the user.

**Input study:** the Home tab now includes a font combo, size combo and title text
field, plus a Disable inputs toggle. Font/size update the sample paragraph; title text
updates its heading. Input-only style resources provide a softly inset pale surface,
4-DIP corners, a stronger hover border and blue focus edge, keeping the existing
native input templates and disabled treatment. Compare 2024 restores the baseline
styles without clearing values. Showcase Release build passed with zero warnings/errors;
nine focused Crystal/contextual/input tests passed, including palette isolation and
value preservation during comparison. Visual checking remains with the user.

The next input lighting iteration replaces the broad vertical fill with a pale radial
lens, a narrow upper inset shade and a localized white lower reflection. The resting
rim transitions from a darker top to a light bottom; dimensions, corners and native
editing behavior stay unchanged. This is simulated glass lighting, without background
blur or refraction. Visual acceptance of this iteration remains with the user.

2026-09-22 refinement: reduced the top shade and resting rim contrast after the
first lens appeared too heavily inset. Hover uses a localized white upper glint
and blue-gray lower edge. The input-scoped secondary brush also lights the native
combo chevron; focus retains its distinct accent edge. Showcase Release build
passed with zero warnings/errors and the nine focused Crystal/input tests passed.
The user will check the revised resting and hover appearance.

**Accent study (2026-09-22):** Appearance > Glass tint offers original Blue, Green,
Purple and Amber. The sample-only CrystalPalette builds each variant from the accepted
XAML palette, rotating hue while retaining saturation, lightness, alpha and reflection
geometry. Neutral text, shadows and pure-white highlights remain unchanged. Input
styles receive their own matching palette; focus/selected text use a darker accent.
Blue reloads the exact original brushes, with no cumulative color drift. Each preview
owns its dictionary; application theme preferences and contextual colors are independent.
Compare 2024 temporarily disables the selector and restores the chosen tint on return.
This is a preset prototype, not yet an application-wide accent setting or color picker.

Showcase Release build passed with zero warnings/errors. Eleven focused Crystal/input
tests cover palette replacement, input value preservation, original palette restoration,
contextual tint independence and preset selected-tab text contrast. Visual review of the
new presets remains with the user.

**File panel study (2026-09-22):** the preview explicitly uses Modern Backstage,
with Home, Appearance and a bottom About page. A pale opaque page surface and a softly
tinted rail reuse the accepted glass selection/hover materials; File-button states
follow the same palette. Appearance provides a tint selector for checking changes
while Backstage is open. Compare 2024 disables both tint selectors and restores the
baseline brushes. Native templates, navigation, keyboard behavior and animations remain
in use; no shared runtime changes or real file commands were introduced.

Showcase Release build and twelve focused Crystal/input tests passed, including
realized Backstage palette replacement and baseline restoration without losing the
selected page. Visual review remains with the user.

**Floating workspace redesign (2026-09-22, supersedes the File-panel layout above):**
the user found the rail-and-sheet version too similar to Office. Crystal now has an
original sample-only Backstage template in `Themes/Crystal.Backstage.xaml`: a return
capsule, a horizontal glass navigation island, and independent rounded content cards
over the tinted window surface. Overview includes a document preview and a working
Continue editing action. Appearance and About use the same open canvas. This is an
intentional layout experiment, not a copied Office template or a new runtime theme.
The shared Backstage control still handles selection, back requests and its existing
motion; comparison removes the sample style and restores the stock layout.

The detached adorner does not reliably inherit the preview window's palette/namescope.
`CrystalBackstagePresentation` supplies its own baseline/layout/current palette scope
and binds the document title directly to the live input, fixing the blank title and
fallback colors. Tint replacement updates both window and overlay. Showcase Release
build passed, and thirteen focused tests passed, including detached title updates,
horizontal navigation at 680 DIP, the back request, and comparison restoration.
The user owns visual acceptance; no live keyboard, DPI or RTL acceptance is claimed.

**Layout options (2026-09-22, current default):** preserve the traditional Backstage
structure in a Glass sidebar variant: full-height vertical navigation, a bottom About
entry, and a large page area on the right. Softly rounded boundaries, reflective
selection and tint-aware surfaces carry Crystal's appearance. The floating workspace
above remains available as an alternative. File > Appearance > Choose layout switches
between them without losing the current page, document title or tint. The selection
survives Compare 2024 and is scoped to this preview session. No enlarged-control
mode is implied; the user's clarification was to retain the traditional overall layout.
Showcase Release build passed with no warnings/errors and eight focused Crystal tests
passed, including vertical/footer and horizontal navigation at 680 DIP and restoration
through comparison. Visual review remains with the user.

File hover follow-up: the stronger lens/extra reflections were rejected as too different
from tab headers. File now uses the same subtle tab wash and top-rounded shape.
The sample-only CrystalFileHover adapter puts the existing Tab.HoverBorder brush on the
native InnerRim overlay, visible only while hovered and neither pressed nor checked.
It follows live tint changes, adds no label padding, and restores original resources
for Compare 2024. The adapter depends on TabControlHost, PART_ApplicationButton and
InnerRim template parts; the shared template is unchanged. Release build via the test
run and eight focused Crystal tests passed. Visual acceptance remains with the user.

**Gallery study (2026-09-22):** Design > Document style provides six typography tiles
and a Disable gallery toggle. Picking a tile updates the sample document heading.
Gallery items use 5-DIP corners, the existing reflective tab hover rim and the accepted
checked glass fill; the native selected accent outline stays visible. The expanded
popup keeps its opaque glass surface and gains the same reflective edge. Scoped
gallery resources follow all tint presets without changing ribbon group separators
or unrelated popup borders. Shared gallery templates, viewport ownership, placement
and scrolling behavior remain unchanged. Showcase Release build passed with zero
warnings/errors; nine focused Crystal tests passed, including a realized popup,
scoped resources, live tint replacement and baseline restoration without losing
selection. The user owns visual review and live pointer/DPI acceptance.

**Deferred 200% gallery selection clipping (2026-09-27):** In the View tab's Theme
gallery, the selected icon-bearing tile appears clipped behind the gallery's outer
border at 200% scaling. Reproduce with and without an icon at 100% and 200%, then
inspect item bounds, viewport clipping and DPI rounding in the shared gallery before
changing its layout. Preserve the accepted Crystal tile and gallery border visuals.

On 2026-09-30 the user also reported that gallery items have a different layout
at 200% and requested later investigation alongside the existing RTL
option-indicator test failure. On 2026-10-01 the user clarified that only the
View-tab Theme gallery was affected: its selected tile was clipped at the
edges at 200%; other galleries did not show the difference. The subsequent
Showcase content-height correction and RTL fixture correction are recorded in
[§3.214](history/library/10-host-effects-and-keyboard-focus.md#3214-theme-gallery-clipping-and-deferred-test-corrections--2026-10-01).
Current review scope is maintained in the
[deferred layout list](13-CRYSTAL-PORTABILITY-AND-ORB-PLAN.md#deferred-layout-observations-at-200).

Gallery boundary refinement: the hover-style white rim disappeared into the pale
surfaces inside and outside the strip. Its persistent border now uses an opaque
blue-gray base and a restrained tinted top glint, shared by strip and expanded popup.
Tile hover and selection retain their accepted treatment. The dedicated gallery rim
follows tint changes. Showcase Release build and nine focused Crystal tests passed;
the user will check the revised boundary visually.

Gallery surface refinement: both the strip and popup now use an opaque radial lens
with a broad upper reflection and a narrow inner lower reflection. Their persistent
blue-gray border remains intact, separating the material from the outer ribbon. The
gallery-only surface resources follow the accent palette without affecting the ribbon
body or other controls. Showcase Release build and nine focused Crystal tests passed;
realized strip/popup checks confirm both surfaces and tint replacement, with no resource
leakage. Visual acceptance remains with the user.

**Screen-tip study (2026-09-22):** rich tips reuse the gallery's opaque lens and
restrained border, retaining the shared title/description template and 8-DIP corners.
Arrange, Glass tint, the font/size/title inputs, Document style and the disabled command
provide examples alongside Compare 2024. CrystalScreenTipPalette explicitly scopes
the baseline/current palette to each detached tooltip. Its border override sits above
the merged general popup border because ToolTip.Resources precedes Style.Resources.
No shared template or popup timing changes were made. Showcase Release build passed;
sixteen focused Crystal/input tests passed, including tint changes while a real tip
is open and restoration of baseline brushes. Visual review remains with the user.

Screen-tip rim refinement: a dedicated rim retains the gallery-like upper and side
definition, then lightens toward a muted blue-gray bottom (#BECFDE in the original
palette). It echoes the input's lower edge without approaching white. Gallery borders
are unchanged. Showcase Release build and ten focused Crystal tests passed; visual
acceptance remains with the user.

Screen-tip curvature study: a dedicated tint-aware background adds a broad upper
highlight, a pale central reading area and a shaded lower roll ending in a narrow
reflection. The intended impression is gently convex, with the existing distinct rim
retained. Input/gallery surfaces are unchanged. Showcase Release build and ten focused
Crystal tests passed; curvature and strength remain for the user's visual review.

The convex treatment was rejected as too inflated. The next screen-tip iteration uses
a flatter diagonal wash and a broad off-center reflection, with depth concentrated in
the crisp blue-gray rim. An upper-left rim glint and a smaller lower-right reflection
replace the symmetric top/bottom bands. Geometry and readable text remain unchanged.
Showcase Release build and ten focused Crystal tests passed; visual review is pending.

The following screen-tip iteration keeps that flatter background and separates the
edge into a continuous muted blue-gray outer line and a faint inner white reflection.
A soft shadow provides separation from pale surroundings, with margin to avoid
clipping. A sample-only screen-tip template provides these independent layers and
retains the title/description visibility behavior. Its dedicated border resource
replaces the earlier scoped general-border override; accent changes still apply to
open tips, and comparison restores the baseline template. Showcase Release build
and ten focused Crystal tests passed. Visual acceptance remains with the user.

The user accepted the separate outer rim, inner reflection and soft shadow for
screen tips. The next gallery study leaves that treatment intact and gives both
the ribbon gallery and its popup a shallow recessed surface: a narrow inward top
shadow, softer side shading, a clear opaque center and a restrained lower reflection.
The distinct gallery border, tile states and accent recoloring remain in place.
Showcase Release build and ten focused Crystal tests passed. The user accepted the
recessed gallery treatment. A follow-up adds a narrow, off-center white specular
glint along the inner lower edge of both surfaces, fading before the corners and
leaving the outer border intact. Release build and ten focused Crystal tests passed
again; visual acceptance of the added glint remains with the user.

The lower glint alone did not give the gallery enough glass character. The next
iteration pairs a thin bright upper lip with the inward shadow immediately below,
adds a soft off-center face reflection and concentrates the rim reflection over that
area. Both the strip and popup use this raised-edge/recessed-center study. Screen
tips are unchanged. Showcase Release build and ten focused Crystal tests passed;
visual acceptance remains with the user.

The user accepted the gallery's raised-edge/recessed-center treatment. The File
button now uses 8-DIP rounding on all four corners, including its complete hover
rim. Minimized ribbon tab headers (ordinary and contextual) use the same complete
rounding; expanded headers retain their connected bottom corners. A sample-only
binding scopes the tab metrics to the preview ribbon and removes them for baseline
comparison. Showcase Release build and eleven focused Crystal tests passed,
including minimize/expand, tint replacement and comparison restoration. Visual
acceptance of these header shapes remains with the user.

Input edge follow-up: the idle combo/text-box rim now ends in muted blue-gray
instead of near-white, separating the bottom edge from the pale ribbon. The white
reflection remains inside the existing lens surface, and the local accent palette
continues to recolor the outline. Showcase Release build and seventeen focused
Crystal/input tests passed; visual acceptance remains with the user.

The user accepted the input bottom outline. The next study covers RibbonCheckBox
and RibbonRadioButton through sample-scoped resources, retaining the native shared
templates and interaction. Idle indicators reuse the clear input lens with a muted
outline; selected/mixed indicators use a deeper tinted glass fill with a narrow
reflection and white marks. Checkbox corners and row hover washes use 3-DIP rounding;
radio indicators remain circular. Design exposes unchecked, checked, mixed and
grouped examples plus an Enable options toggle for disabled-state review. Tint
replacement recolors both the merged idle lens and selected fill. Showcase Release
build and nineteen focused Crystal/option-control tests passed, including state,
grouping, tint, disabled and baseline-restoration coverage. Visual review remains
with the user.

The first option-control study was too solid in appearance, and its Enable options
ElementName bindings failed after group-content reparenting. The preview now binds
both panels directly to the toggle instance. A test of the actual preview window
reproduced the failure and passes with the fix; local icon resources let that window
load independently of Showcase application resources. Selected indicators now use
pale tinted lenses, shaded rims, dark marks and localized upper/lower reflections.
Showcase Release build and twenty focused Crystal/option-control tests passed.
Visual acceptance of the revised indicators remains with the user.

The user found the indicator treatment too flashy and identified the broad shading
as the main issue. The next pass keeps the center nearly even, concentrates the
shade transition near the perimeter, and reduces the size/intensity of the white
reflections. Indicator dimensions and marks are unchanged. Release build and twenty
focused Crystal/option-control tests passed; visual review remains with the user.

The radial checkbox shading still looked uneven, and sharing the selected fill with
the outline/focus brush constrained further refinement. Crystal now uses sample-only
option templates with independent selected-surface, selected-border and focus keys.
The checkbox face has a quiet vertical wash instead of circular inner shading; the
radio has a continuous muted tinted outline. Focus uses a compact ring around the
indicator instead of a full-row box. Native hover/press wash parts, check/mixed marks,
radio grouping and disabled behavior remain. Comparison restores the shared template.
Showcase Release build and twenty focused tests passed, including focus transfer,
transparent row borders, tint replacement and baseline template restoration. The user
retains visual acceptance.

Customization preview: Home / Appearance / Customize and both native right-click
customization requests now open the standard RibbonOptionsDialog with Ribbon and
Quick Access pages targeting this preview. Reset uses its captured initial layout;
changes remain session-local. Owned dialogs explicitly receive the current palette.
Crystal adds sample-scoped list/tree row templates for hover, selection and focus,
while preserving the tree's selection/expansion bindings and header part. The native
scrollbar templates use tinted glass thumbs, a visible outline and 14-DIP rails;
action buttons and the navigation background follow the same palette. Baseline
comparison opens the unmodified standard presentation. Release Showcase build and
thirteen focused Crystal tests passed, including opening both pages, selected rows,
tree expansion and realized scrollbar resources. Visual review remains with the user.

Customization navigation/actions follow-up: selected navigation entries now reuse
the active tab surface, rim and crystal underline, with rounded standalone corners.
An accent outline replaces the platform dotted navigation focus box. All page actions,
including compact reorder/import/export buttons and OK/Cancel, reuse the Backstage
action template with dialog-sized padding; OK has a semibold accent label. Shared
commands, default/cancel behavior and page switching remain in place. Release build
and thirteen focused Crystal tests passed, including active-marker transfer and
realized OK/Cancel glass surfaces. Visual acceptance remains with the user.

OK now uses a darker version of the effective accent with white text, a narrow
internal reflection and separate hover/pressed depths. These overrides are local
to OK, leaving other action buttons pale. Resolve the accent through dialog resources:
the default blue overlay inherits that key from Office 2024 rather than defining it
itself. Scrollbar rails are transparent while thumbs and arrow buttons remain visible.
Release build and thirteen focused Crystal tests passed, including the realized
transparent rail and isolated primary-button surface. Visual review remains with
the user.

Customization material follow-up: OK's dark fill was too subdued, so its face now
mixes light into the effective accent, with a localized upper glint and stronger
lower reflection. The vertical scrollbar thumb uses dedicated shading across its
width and an internal lengthwise reflection instead of a stretched button surface;
hover and drag deepen its tint. Rails remain transparent. Release Showcase build
and thirteen focused Crystal tests passed; visual review remains with the user.

The stronger thumb/OK effects were rejected. The thumb now reuses the scrollbar
arrow-button surface and border with a 3.5% dark wash (5% hover, 8% drag), retaining
the transparent rail. OK reuses each ordinary Backstage button state with only a
4% accent wash and the normal dark label. The bespoke lighting helpers were removed.
Release Showcase build and thirteen focused Crystal tests passed; visual acceptance
remains with the user.

Tint-strength follow-up: OK's wash is increased to 12% to distinguish it from Cancel
at a glance. The thumb's neutral dark wash is replaced by a faint 6% effective-accent
wash, increasing to 8% on hover and 11% during dragging. Accepted base surfaces and
transparent rails are retained. Release build and thirteen focused Crystal tests
passed; the user will review the resulting tint strength.

The user accepted customization tint strength for now. The next study detaches the
below-ribbon QAT into a content-sized glass panel with a 7-DIP gap, 10-DIP corners,
a stronger version of the tab-hover wash and the existing reflective control rim.
The ribbon body's lower corners remain rounded. A sample adapter changes the existing
host without reparenting commands or replacing the runtime template; comparison clears
the overrides. The preview starts with Paste, Copy and Select below the ribbon for
inspection. Release Showcase build and fourteen focused Crystal tests passed, covering
the measured gap, compact width, tint changes, minimization, position switching and
baseline restoration. The user now owns both launching and visual review; no preview
was launched by the agent for this pass.

QAT refinement (2026-09-23): the panel now spans the ribbon body's width, uses a
3-DIP gap and 2-DIP vertical padding. The stronger material was rejected; its fill
and border now reference the original tab-hover brushes directly, without the
panel shadow or separate reflection layers. Baseline comparison restores the original
effect and host geometry. Release build and fourteen focused Crystal tests passed;
launching and visual review remain with the user.

The quieter QAT surface was accepted but felt flat. A depth-only follow-up adds a
soft 1-DIP downward shadow (5-DIP blur, 16% opacity), retaining the tab-hover fill,
outline and compact full-width geometry. Release build and fourteen focused Crystal
tests passed; launching and visual acceptance remain with the user.

QAT drawer study: remove the gap and inset each end by 16 DIP relative to the body.
The QAT now shares the ribbon's fill/rim, with no top border and rounding only at
its lower corners while expanded. Native minimized-state triggers restore a complete
rounded outline and a small gap when the body is hidden. The shallow shadow remains.
Release build and fourteen focused Crystal tests passed, including measured drawer
alignment, minimized geometry and baseline restoration. The user will launch and
review the new composition.

Drawer correction: use the original tab-hover fill/rim with square upper corners,
not the ribbon-body fill. Raise the tab/body host above the QAT in drawing order so
its shadow falls onto the drawer seam; direct the QAT's own shallow shadow upward.
Comparison restores the original stacking. Build passed after closing the preview
to resolve executable-lock warnings; fourteen focused Crystal tests passed. The user
will relaunch and assess the seam visually.

Release solution build passed with zero warnings/errors; the library suite passed
400/400 and existing visual snapshots 1/1. The full Writer run passed 465/472, with
seven failures including WindowChrome cross-thread initialization. Isolated reruns
also failed on an expected menu missing Settings and a table-selection count (2 vs 1).
No Writer code was changed. New Crystal visual review and DPI/RTL acceptance remain
with the user; existing snapshot success does not establish Crystal visual acceptance.

The separate-panel comparison temporarily returned the QAT to a
separate full-width panel using the ribbon body's fill and rim, with a 3-DIP gap,
10-DIP rounded corners, compact padding and a shallow downward shadow. Removed the
drawer's inset, open top edge and stacking override. Release Showcase build passed
without warnings; fourteen focused Crystal tests passed, including panel alignment,
palette replacement, minimized geometry and baseline restoration. Launching and
visual acceptance remain with the user.

After comparing the separate panel in the preview, the user preferred the drawer.
Restored the previous tab-hover surface, 16-DIP side insets, square upper corners,
open top edge and upward seam shadow. The separate panel remains a recorded study;
the drawer is the current direction.

The current material trial reuses the ordinary selected-tab fill and rim directly,
without its pill marker. QAT color follows only the global Crystal accent; selecting
or recoloring a contextual tab must not recolor it. The original gradient geometry,
ribbon shadow and drawer shadow are preserved. The contextual-color binding and
shadow-reduction experiment was reverted by the user. Release Showcase build and
fourteen focused Crystal tests passed; the QAT regression now compares actual
brushes with a long selected tab and verifies contextual isolation, global accent
updates, original body shadow, minimized layout and baseline restoration. User
visual review remains pending.

QAT depth follow-up: move its own shadow downward (2 DIP, 8-DIP blur, 18% opacity)
so the lower edge and sides separate from the window background. The ribbon body's
original shadow, drawer geometry and active-tab material are unchanged. Release
Showcase build and fourteen focused Crystal tests passed; user visual review pending.

The added QAT shadow was rejected and removed. Following clarification, the latest
trial uses the inactive tab's hover background and hover rim. Global accent changes
still apply; contextual colors do not.
The ribbon body's shadow is preserved. Release Showcase build and fourteen focused
Crystal tests passed; visual review remains with the user.

QAT rim experiment: vertically mirror a dedicated copy of the hover border brush,
placing its white reflection along the bottom. The shared tab rim, QAT fill and
shadow settings are unchanged. Global tint replacement preserves the mirror.
Release Showcase build and fourteen focused Crystal tests passed; visual review
remains with the user.

The bottom-lit QAT rim was accepted. A small separation shadow now sits below it:
1-DIP depth, 4-DIP blur and 10% opacity. This is lighter and tighter than the earlier
rejected shadow; the fill, bottom reflection and ribbon shadow remain unchanged.
Release Showcase build and fourteen focused Crystal tests passed; user review of
the new shadow remains pending.

The first separation shadow was too subtle. The next trial increases downward
depth to 2 DIP, blur to 6 DIP and opacity to 16%. Release Showcase build and fourteen
focused Crystal tests passed; visual review remains with the user.

Shadow alignment: QAT now uses 315 degrees, matching the ribbon body's rendered
down-and-right direction, while retaining 2-DIP depth, 6-DIP blur and 16% opacity.
Release Showcase build and the focused QAT regression passed. The regression now
initializes the ribbon before loading its resource dictionary so it also runs in
isolation, and verifies shadow-direction parity. Visual review remains pending.

The directional QAT shadow was changed to surrounding depth: centered (zero offset),
10-DIP blur and the existing 16% opacity. Its spread extends around the panel instead
of favoring the lower-right edge. The accepted fill, bottom-lit rim and ribbon-body
shadow remain unchanged. Release Showcase build and the focused QAT regression
passed; user visual review remains pending.

Opacity trial: increase the centered QAT shadow to 50%, keeping its 10-DIP blur
and zero offset. Release Showcase build and the focused QAT regression passed;
the user will assess the stronger shadow.

The user settled the centered QAT shadow at 30% opacity because 50% darkened the
translucent panel fill. That value is preserved.

Next slice: Crystal KeyTips reuse the existing badge geometry with an opaque pale
glass fill, a small lower reflection, a defined tinted rim and stable dark text.
Three window-scoped brush overrides keep the shared adorner and keyboard behavior
unchanged. The preview status line points to Alt for discovery. Release Showcase
build passed without warnings; all 48 selected Crystal/KeyTip tests passed, including
a new realized-badge test for live palette replacement, dimming, unchanged sizing
and baseline restoration, plus existing animated LTR/RTL placement checks. The user
will launch and inspect Alt/F10 labels; no new live UI or DPI acceptance is claimed.

Utility-button pass: collapse/expand, pin, scroll arrows and QAT overflow now use
the accepted command glass shading through their existing shared TabStrip tokens.
Hover uses the checked-button surface at 80% strength; press uses the deeper pressed
surface. Idle tab-scroll buttons borrow the opaque ribbon-body surface. The shared
templates also carry this styling to merged child-caption buttons. Geometry and
interaction behavior are unchanged. Release Showcase build and 54 selected Crystal,
RibbonScrollBar and QAT overflow checks passed. The user will inspect the small
controls' hover/pressed appearance in the preview; no live visual acceptance claimed.

Utility-rim and preview-access follow-up: `CrystalUtilityChrome` adds a 1-DIP,
non-hit-testable overlay to the shared utility Chrome parts. Hover/open states use
the existing glass rim; pressing uses the pressed border. Disabling Crystal removes
the wrapper and restores the original content. No runtime templates were copied.
The window minimum width is now 420 DIP. Home → Appearance → Preview controls can
add temporary navigation tabs to expose scroll arrows, or move QAT to the tab row
with extra sample commands and a 100-DIP cap to expose overflow. Both actions toggle
back and remove only their own sample items; QAT restores its prior width and position.
After adding/removing tabs, the preview realizes headers and calls the public scroll
host Refresh method to invalidate its cached extent. Release Showcase build passed;
all 54 selected Crystal, RibbonScrollBar and QAT overflow tests passed. Integration
coverage checks narrow sizing, both realized arrow rims, overflow opening, cleanup
and comparison restoration. User launching and hover/pressed visual review remain pending.

Body-scroll preview follow-up: Home → Appearance → Preview controls → Keep Home
groups expanded temporarily sets every Home group's CanResize to false. Toggling
back restores each saved value. Narrowing the window now exposes the body arrows
without group reduction; these use the same Crystal translucent-idle/opaque-hover
surface wiring as tab arrows. Release Showcase build and all 15 Crystal tests passed,
including both realized body arrows and resizing restoration. Live hover appearance
remains for the user's preview check. After visual review, body arrows use a 32-DIP
width and 10-DIP corner radius: copying the body's 14-DIP radius onto a 22-DIP
button made its ends look pinched. Tab arrows retain their original dimensions.
The 15 Crystal checks also cover body-arrow insets, rim geometry and restoring
the original width/radius for comparison; Release Showcase build passed.

Message-panel trial: Home → Appearance → Preview controls can show two sample
notices one at a time or dismiss both. Each notice uses a rounded amber glass strip
and the existing Backstage action-button style. Amber remains semantic rather than
following the selected glass accent. The original message templates retain action,
close, wrapping, live-region and animation behavior; a sample-only presentation
adapter rounds each row and restores the baseline on comparison. Notices sit below
the below-ribbon QAT with a small gap, preserving the drawer's corners and shadow;
they also work with QAT in the tab row. Release Showcase build and 21 Crystal/message
checks passed, covering both placements, separate dismissal/reopen, actions, empty
bar spacing and comparison. Animation was disabled for the layout assertions;
live appearance and motion remain for the user's preview review.

The user accepted the softer message gradient with background brush opacity 0.75
and border brush opacity 0.85. These brush-level settings preserve fully opaque
text, icons and actions; the semantic amber palette remains excluded from accent
rotation. Keep this treatment as the current message-panel study.

Document/Backstage scrollbar follow-up: the main document and all three Backstage
pages now connect their native ScrollViewer bars to the existing shared
RibbonKit.ScrollBarStyle. CrystalScrollBars centralizes the accepted customization
palette (transparent track, 14-DIP thickness, lightly tinted thumb, 4-DIP corners),
also used by CrystalCustomization. Local scopes survive Backstage reparenting,
refresh on accent changes, and are removed for Office 2024 comparison. No shared
runtime templates were copied or changed. Release Showcase build and 39 focused
Crystal/scrollbar checks passed, including realized bars, scrolling and comparison
restoration on all four viewers. Live appearance remains for user review.

Application-menu study: Preview controls can switch File between Backstage and a
sample RibbonApplicationMenu. The sample includes direct commands, a split Save as
row, a pane-only Print row, recent documents, disabled commands and footer actions.
CrystalApplicationMenuPresentation maps existing Crystal materials onto the shared
application-menu tokens, rounds the combined split-row silhouette, and sizes the
right pane to fit the narrow preview window. Tint changes refresh the materials;
comparison removes the local overrides and restores Office 2024. All sample commands
only report status. The menu footer can restore Backstage or close the menu.
Release Showcase build and 26 focused Crystal/application-menu/KeyTip tests passed,
including pane switching, sample action dismissal, narrow width, live tint refresh
and comparison restoration. Real hover/keyboard appearance remains for user review.

Application-menu material refinement: the navigation separator now has 12-DIP side
insets and 4-DIP vertical breathing room. The top/footer bands are transparent over
one continuous frame material, avoiding the white gradient restart caused by painting
the ribbon brush separately in each band. The frame adds a soft lower reflection and
the glass rim; the navigation uses the selected-tab lens and the right pane uses the
screen-tip surface. The active page stays transparent over that pane. Accent updates
and comparison restoration remain covered. Release Showcase build and 19 focused
Crystal/menu checks passed; the new material strength remains for visual review.

Menu frame follow-up: the user requested the standard glass outer rim again and
the same background as the below-ribbon QAT (`Tab.HoverBackground`). Transparent
top/footer bands preserve one continuous fill, while the inset content retains its
steady outline. The dedicated centered shadow remains (16-DIP blur, zero offset,
0.24 opacity). Removed the superseded frame-reflection brush. Release Showcase
build and the focused preview integration check passed; visual review remains pending.

Translucent-menu shadow correction: applying DropShadowEffect to the whole menu
made its almost-clear outer frame cast little shadow while its opaque inner panes
and buttons cast visibly inside the frame. CrystalMenuShadow now supplies an opaque
rounded caster in a separate non-hit-testable layer, then clips that layer after
the effect to keep only the outside halo. The interior remains transparent and the
original frame effect returns in comparison mode. The layer is installed before
opening motion chooses its content surface, so frame and shadow move together.
Release Showcase build and the focused preview test passed; a rendered pixel check
detects shadow on all four outer edges and zero alpha at the shadow layer's center.
Live opening motion and final shadow strength remain for user inspection.

Menu transparency trial: the outer frame now uses a dedicated cool gradient at
0.88 brush opacity to reduce readable content showing through. Its slight bottom
reflection, glass border and outside-only shadow remain. This is tint/opacity,
not live backdrop blur; the QAT surface is unchanged. Release Showcase build and
the focused preview/shadow rendering check passed; visual acceptance is pending.

Menu backdrop blur: the translucent frame now overlays a cropped WPF snapshot
of the content behind it, with a 6-DIP Gaussian blur and 24-DIP sampling allowance.
The entire menu and its shadow are excluded during synchronous capture, then restored
before returning to the dispatcher. The blurred layer is clipped after its effect;
foreground text, buttons, rims and the outside-only shadow stay sharp. Captures refresh
on opening, geometry/DPI changes, document scrolling and palette changes, and are
released on hiding or comparison restoration. This is an event-refreshed backdrop,
not continuous live refraction or an OS compositor material. A rendered black/white
edge test checks smoothing, foreground exclusion, rounded clipping, scrolling,
resizing and reopening; the preview integration checks the actual menu wiring.
Release Showcase build and 20 focused Crystal/application-menu checks passed.
The user accepted the 6-DIP blur after live visual review. Opening motion and
mixed-monitor DPI remain unverified.

Dropdown and collapsed-group popup frost trial: Crystal now samples the preview
window beneath each open ribbon dropdown or collapsed-group flyout, applies the
same 6-DIP Gaussian blur with 24-DIP sampling padding, then overlays the accepted
cool application-menu frame tint. The shared popup border, corner radius, shadow,
items and opening behavior stay in place; only the popup background changes.
An opaque base covers any part of a popup that extends beyond the preview window.
Snapshots refresh for opening geometry, owner resizing, scrolling and tint changes.
Compare 2024 restores the original background resource. The Showcase Release build
and two focused popup/rendering checks passed; mixed-monitor DPI remains unverified.

Popup-opacity follow-up: the dropdown menu and collapsed-group flyout now share a
slightly clearer 0.84 tint over the same 6-DIP blur. The accepted application-menu
frame stays at 0.88. The user accepted both popup surfaces after live visual review.

Shared frost follow-up: the application menu's translucent outer frame now uses the
same `Crystal.Brushes.FrostedFrame` resource as both popup backdrops, at 0.84 opacity.
The popup adapter no longer clones or overrides the tint. Its blur, the menu blur,
sharp foregrounds and separate shadows are unchanged. The two popup surfaces retain
their visual acceptance; the user accepted the application-menu frame at 0.84 after
live review with document text behind it.
The Release test build and both focused popup checks passed. The combined run hit
the recorded WPF WindowChrome cross-thread cache failure in the broader preview
check; that check passed when rerun alone in a fresh process.

Document-edge follow-up: the preview keeps the ribbon fixed above the document.
When the document scrolls, Crystal fades only the top 24 DIP of its viewport so
text disappears gradually beneath the ribbon. Home → Appearance → Preview
controls toggles this fade for comparison; Compare 2024 removes it. Changing the
ribbon's opacity alone would not reveal document text because the scroll viewport
begins below the ribbon. The Showcase Release test build and focused scroll,
toggle and comparison check passed. Live appearance awaits user review.

Below-ribbon QAT underlay trial: Crystal can now extend the scrolling document
behind the translucent QAT drawer. The document remains subdued there; its fade
to full opacity starts just below the QAT. A second Preview controls action
switches between this overlap and the original layout.
The scrollbar still begins below the QAT. Tab-row QAT placement, open messages
and Compare 2024 restore the normal document boundary. This remains sample-only;
the live appearance awaits user review.

Crystal promotion requirement: when this theme moves to the main RibbonKit control,
provide an opt-in host integration for the same below-ribbon QAT underlay and
document-edge fade. The control must expose the drawer's current bounds and
placement so a consumer can extend its scrolling content behind the translucent
drawer, start the fade below it, and keep the scrollbar accessible below it.
Position, message-bar, resize and DPI changes must restore or update that geometry;
the ordinary content-below-ribbon layout remains available. Validate the contract
in a real consumer before treating this Showcase behavior as theme support.

Promotion slice 1 packages the accepted brushes and metrics as
`RibbonKit/Themes/Tokens.Crystal.Light.xaml`. It merges the Office 2024 token set for
unchanged keys and can be merged at application or window scope to style the shared
RibbonKit templates. The Showcase overlay now holds only its local control styles and
merges that same packaged palette; tint variants recolor the Crystal overrides without
mutating the Office fallback. At this stage it was an opt-in resource dictionary,
before adding a `RibbonTheme` value. Snapshot blur, the QAT document underlay, and
the remaining preview presentation adapters stay host-owned.

Promotion slice 2 adds `RibbonTheme.CrystalLight` and a main-Showcase theme choice.
`ThemeManager.Apply` loads the shared Crystal tokens, and the choice persists in
Showcase appearance preferences. The designer's palette preview can select the same
tokens. At this stage Crystal Light had no dark palette. A custom accent
updates semantic accent and selected-tab text while leaving its reflective marker,
checked wash and open File surface intact; the preview's separate Glass tint control
still recolors the whole material. Crystal snapshots and live main-window acceptance
remain open before calling this a complete shipped theme.

The first main-window visual check showed that tokens alone left the QAT drawer and
message panels looking like Office. Showcase now applies the existing Crystal
presentation adapters and local control styles only while Crystal Light is selected.
The saved `2007 Menu` toggle selects the File surface independently of the theme;
switching themes keeps its on/off choice. Switching back removes the local styles
and restores the Office template parts. The document-under-QAT layout remains a
separate host option.

The next first-phase screenshot review found seven gaps in the main Showcase:
contextual and merged contextual tabs, scrollbars, customization, split-button
hover states, Backstage, and full material tint from the accent picker. The main
Showcase now reuses the preview's local adapters for these surfaces. The selected
accent rotates the Crystal palette in the Showcase window while contextual tabs
retain their own colors. This remains sample-scoped presentation; `ThemeManager`
still supplies the shared base palette. Live review of these seven surfaces is open.
Every new shared `RibbonKit.*` token needs a neutral counterpart in each Office base
palette, inherited by its dark variant; Crystal-only presentation helpers must be
inactive and remove their local overrides when another theme is selected.

The Crystal Backstage sidebar and floating workspace are now explicit
`Backstage.Design` choices in the shared control, alongside the Office designs.
Selecting 2024 Rail retains its original layout. The split button also uses a
dedicated shared active-hover token: Crystal gives the hovered half a stronger wash,
while each Office palette supplies its existing ordinary hover appearance. No
Showcase split-button override is needed.

**Office glass iteration:** The user narrowed this work to Office 2013, 2019 and
2024 on 2026-10-11; Office 2007 and 2010 already have their own Aero options.
The [current glass iteration status](#office-glass-iteration) tracks the first
shared-paint slice and the remaining live review. Glass remains opt-in for Office;
the accepted Crystal treatment and Glass look-off paint remain the reference.

**Deferred View-tab overflow after leaving Crystal Light (user screenshots, 2026-09-27):**
At the shown window width, Crystal Light hid the then-unsupported Dark Mode button.
Selecting Office 2024 made that button visible again, but the View groups extended
past the ribbon's right edge without enabling the right scroll chevron. Crystal now
supports dark mode, so the visibility change in the original reproduction no longer
applies. The overflow investigation remains deferred.

Plan for the later fix:

1. Reproduce Crystal Light → Office 2024 on View at the same width, then check a
   fresh Office 2024 start, the reverse switch, repeated switches, and narrower
   widths. Record whether adaptive reduction should fit the row or scrolling is
   required. Check the other Office generations before changing shared layout.
2. During the theme switch, inspect `RibbonGroupsPanel`'s cached state
   widths and reported content width alongside `PART_ContentScroll`'s extent,
   viewport, and `CanScrollRight`. Determine whether the group measurement, scroll
   report, or refresh timing is stale. The existing tab-switch refresh is a useful
   comparison, but the cause of this theme-switch case is not established yet.
3. Fix the responsible layer once identified. Preserve reduce-then-scroll behavior
   and avoid a Showcase-only width adjustment or repeated layout invalidation.
4. Add a focused visibility/theme-switch regression: every View group remains
   within the ribbon or becomes reachable through an enabled right chevron, and
   switching back to Crystal restores the intended overflow state. Follow with
   live screenshot review at the reported width and
   relevant DPI scales.

Phase two has started with MDI Demo. Its shared MDI child/container templates now
read Crystal overrides for their existing caption, border, client and button tokens;
the detached Showcase window scopes its tint, editor paint and contextual document
tabs, including theme/tint changes while open. This adds no MDI API or token key.
Two focused MDI checks cover realized chrome, Office restoration, tint changes and
key availability in every Office light/dark palette. Live screenshot acceptance is
still open.

The detached Localization/RTL lab now reuses the main window's Crystal presentation
adapter for its menu, Backstage, message bar, popups and QAT, and its two Options
pages use the existing Crystal customization styling. The lab updates while open
when the main theme or tint changes, and returns to Office styling on exit from
Crystal. The shared Crystal Backstage templates now use live localized Back/File
labels and a direction-aware Back arrow. Inherited `FlowDirection` already
mirrors both Backstage layouts, the Crystal option indicators and the
customization tree without manual column swaps. Focused physical-coordinate
coverage checks these layouts, provider changes, tint replacement,
options styling and Office restoration. Live RTL visual acceptance remains with
the user.

Print Preview now paints its Showcase-owned canvas, page border and page text
from host resources. Crystal supplies cool-tinted values through the existing
window palette; the printed page stays white. The same modal tab and shared
ribbon behavior remain in use. A focused check covers modal entry/exit, tint
changes and the original paint in every Office light/dark palette. Live visual
acceptance remains open.

Chart Tools already uses Crystal contextual tabs and the main-window merge adapter;
the main Options dialog has Crystal customization styling, while its app-owned
Editor page remains plain. The user considers both sufficiently integrated for this
phase. Modal-tab state uses the shared ribbon template. Crystal's dark palette now
loads through `ThemeManager.SetDarkMode`; Showcase refreshes its window-scoped
materials and open detached demos when dark mode changes. The reviewed surfaces
and remaining visual limits are recorded below.

The user accepted dark-mode screenshots of the main Showcase, MDI Demo,
Localization/RTL lab and Print Preview. This does not cover popup states or DPI
scales. The duplicate audit kept the Showcase option templates because their
selected glass lens and focus ring differ from the shared check/radio visuals.
The redundant Showcase Backstage dictionary wrapper was removed; customization
and message actions now merge the existing shared Crystal Backstage resources
directly. The later portability audit above supersedes the proposed
Showcase-only registration slice. Move generic Crystal control appearance into
RibbonKit before organizing any remaining host-owned effects. Keep MDI editor
content, preview comparison and application-owned Options pages with their hosts.

Customization follow-up: the two built-in Options pages now receive rounded
outer frames on their command lists and tree only while Showcase applies
Crystal presentation. This follows the user's dialog screenshot; visual
acceptance of the new corners and DPI states remains open.

The MDI and Print Preview screenshots exposed a shared first-tab seam when File
is hidden: a connected tab can meet the body's rounded leading corner. The
common ribbon template now insets the first visible header-row item when neither
File nor a merged caption icon occupies the leading slot. With a tab-row QAT,
the QAT receives the inset and tabs keep their normal gap after it; with the QAT
elsewhere, the tab panel receives the inset. Theme metrics set both insets in
LTR and RTL; Crystal uses a larger inset for its 14-DIP body radius. The body
keeps its rounded corners. Office 2024 retains its pill-tab spacing. Live
screenshot acceptance remains open.

The preview's Add scrolling text action reveals a longer sample document so the
QAT underlay can be inspected by scrolling. The same action removes the added
paragraphs and restores the short document; this is a Showcase aid only.

The first long-document review showed the clear QAT drawer still looks good, but
large document headings compete with its icons when they pass underneath. Keep
the accepted QAT surface and reduce only the document's underlay visibility from
44% to 25%; its fade still reaches full opacity below the drawer. This smaller
adjustment was accepted after the user's live screenshot review.

Values are starting anchors, not approved final colors. Columns list base, raised
surface, border, primary text, secondary text and accent respectively.

| Candidate | Palette anchors | Geometry/material direction |
| --- | --- | --- |
| Aurora | `#111525`, `#1A2135`, `#34415D`, `#F2F5FA`, `#AAB6CA`, `#63A8FF` | Matte indigo, restrained blue/violet title gradient, ~6-DIP corners, thin underline, optional material with opaque fallback |
| Warm Sand | `#E8DDC7`, `#F1E8D7`, `#B8A98F`, `#3D352B`, `#6F6252`, `#2F7D76` | Parchment/sand light surfaces, restrained teal; no texture or ornamental chrome |
| Graphite Copper | `#181818`, `#242321`, `#3A3733`, `#F2EEE7`, `#B8AEA1`, `#D48A3A` | Compact 2–4 DIP charcoal geometry, warm ivory/copper, thin outlines and little shadow |

Aurora group/hover/pressed/checked anchors: `#171D30`, `#26FFFFFF`, `#3DFFFFFF`,
`#344E78`. Warm Sand state anchors: `#DED0B7`, `#CCB995`, `#C5DDD6`.
Graphite Copper state anchors: `#34302B`, `#493B2C`, `#5A4229`.
Keep live accent overrides. Evergreen explores forest/sage/cream; Aubergine plum/lavender
with restrained saturation; Polar Slate blue-gray/cyan and subtle translucency, only
if distinct from Aurora/2024.

Windows contrast themes are separate accessibility work based on system colors,
not an aesthetic preset. Current gallery/scrollbar fallbacks do not establish
whole-ribbon contrast-theme support.

## Office glass iteration

Scope: Office 2013, 2019 and 2024, including dark variants. Showcase disables and
unchecks Glass look in Office 2007/2010 while preserving the saved choice for
supported themes. Native Mica/Acrylic activation and Aero remain host choices.

| Review item | Current status |
| --- | --- |
| Selector and restoration | Implemented 2026-10-11. Legacy themes cannot activate the overlay; returning to a supported theme restores the saved on/off choice. Focused Release selector, preference and Crystal presentation checks passed 35/35. |
| Ribbon continuation material | Passed user review, 2026-10-24: user accepted the implemented Glass continuation behavior and requested resuming Writer acceptance. The change covers collapsed groups, QAT overflow and Simplified overflow in Office 2013/2019/2024/Flat. Standard menus, combo lists and galleries retain their normal material. Office 2007/2010 remain excluded; Crystal retains its existing path. [Implementation and bounded evidence](#ribbon-continuation-material--2026-10-24). |
| Mica combination | Implemented 2026-10-11. Glass look applies after either Mica or Acrylic activation, through the same shared overlay. Eleven focused cases passed for modern Office light/dark, Crystal's default, on/off and Mica/Acrylic/None switching, and legacy Aero suspension/restoration. Repeated refresh keeps one overlay without compounding opacity. The independent `GlassOverlay` scope passed, and normal Debug Showcase built cleanly. Derived backdrop state was injected for selector coverage. User approved the Mica and Glass look combination on 2026-10-11; this records the reported review scope. [Implementation record](history/library/12-keytips-layout-and-validation.md#3248-glass-look-over-mica-and-acrylic--2026-10-11). |
| Colored caption over a 2024 backdrop | Corrected 2026-10-19. Office 2024/Flat keep the ribbon-wide underlay transparent when the caption is colored, including dark mode and Glass look on/off. Eight targeted host cases passed after reproducing the four dark failures; the independent `Office2024Backdrop` scope passed 16 rendered underlay combinations, removal and scoped precedence checks. Dark captures were inspected; normal Debug runtime net8/net9 and Showcase builds passed. Native Mica/Acrylic and mixed-monitor review remain pending; no full suite ran. [Correction and focused evidence](history/library/12-keytips-layout-and-validation.md#3272-colored-office-2024-captions-preserve-the-ribbon-backdrop--2026-10-19). |
| Shared ribbon paint | Implemented 2026-10-11. A neutral shared tab-strip token separates the native band from the translucent body. Office 2013/2019 use the title bar's 0.48 glass-opacity multiplier in both light and dark modes. After the user's Office 2019 dark screenshot showed the surfaces blending, its body now uses 0.64 through a scoped theme metric; other bodies retain 0.44. Office 2013's white File label keeps its colored hover. Independent consumer checks passed across 12 palettes, scoped Office 2013 light/2019 dark inside Crystal, and rendered gray-backdrop separation. |
| Deterministic visual evidence | Latest body adjustment passed 35 selected scenes on 2026-10-11: 14 glass light/dark scenes at 100% and narrow RTL at 200%, including two new Office 2019 dark gray-backdrop cases, plus 21 existing Office and Crystal comparisons. The two affected dark captures and diffs and two new gray captures were inspected before refreshing/creating baselines; existing non-glass approvals, other glass baselines and tolerances were retained. These fixtures use authored WPF paint. |
| Native appearance acceptance | Office 2019 dark header/body separation confirmed by the user on 2026-10-11 after the body-opacity adjustment. Other review remains open: on the normal Debug Showcase build, compare Mica and Acrylic with Glass look on/off in each supported Office theme and dark variant. Review title/status bars, ribbon body, tab markers, command and split-button states, and Backstage at normal/narrow widths; check repeated switches through legacy Aero and Crystal. Open-surface DPI/mixed-monitor and broader motion acceptance are separate gates. |

The normal Debug Showcase build and both normal Release runtime targets passed
with zero warnings/errors. The full solution suite and package gate were not rerun
for this bounded appearance slice. [Implementation and rendering pitfalls](history/library/12-keytips-layout-and-validation.md#3240-modern-office-glass-surfaces-and-legacy-aero-choices--2026-10-11).

### Ribbon continuation material — 2026-10-24

The user approved Glass for ribbon continuations, with solid ordinary selection
menus/lists/galleries, and explicitly retained the Office 2007/2010 exclusion.
Showcase and Writer reuse the existing host-supplied CapturedBackdrop integration
with a Ribbon target. No new public member, per-control user switch or preference
schema is added. Implementation and lifecycle details are in
[the continuation record](history/library/17-glass-continuations.md#modern-office-ribbon-continuations--2026-10-24).

Focused evidence: 14 new runtime cases pass across all seven themes in light/dark;
the eight modern cases additionally pass queued-disposal and live-background
restoration checks. Eleven retained capture/Crystal/Showcase Glass checks and 12
Writer material/settings/legacy-choice cases pass. The independent GlassOverlay
scope passes 14 theme/palette combinations, each checking group, detached
title-bar QAT and Simplified overflow plus overlay removal, alongside its retained
palette/scoped-precedence checks. Its first draft expected a blue command in a
group-only Simplified overflow entry; the corrected fixture puts the marker
commands inline so they genuinely overflow. The failed fixture log is retained.

Four additional visible-window Office 2024/Flat light/dark cases pass and produce
12 inspected popup renders. Offscreen HWND placement exercises opaque fallback;
the visible captures show source colors through the frost with sharp command ink.
Direct RTL frame bitmaps omit their ancestor transform context, so native RTL text
appearance is not accepted from them. All 22 selected Glass visual comparisons
pass at 100/200%, including RTL scenes, without approval or tolerance changes.
Logs and renders are under `TestResults/v1.1-glass-flyouts-20261024/`.
Normal Release solution and Debug Showcase/Writer builds pass with zero warnings
or errors. This is focused test coverage, not a new full candidate run.

The current user-review result is recorded in the Ribbon continuation material
row above. It does not establish an exhaustive theme, native RTL or mixed-monitor
acceptance matrix. Native Mica/Acrylic appearance and physical input remain
separate from the programmatic consumer renders above. Existing W5 motion
acceptance is retained.

## Colored QAT split and dropdown states

Implemented 2026-10-11. On an accent-colored caption or Office 2019 tab strip,
Office 2013/2019/2024 split companions now use a pale accent wash instead of a
neutral grey fill. Colored QAT split/dropdown buttons have transparent outlines
and no companion glow, including Office 2007/2010 Aero frames. Legacy companion
fills remain transparent. Active hover, press and open brushes keep their existing
band coloring, and moving off the colored band restores normal theme styling.
Ribbon-local companion overrides follow detached title-bar QAT hosts.

The Office 2024 neutral/material follow-up on 2026-10-11 strengthens the light
companion from `#F2F2F2` to `#ECECEC`; its existing dark contrast is retained.
With a non-colored title bar and the host's Mica/Acrylic backdrop setting enabled,
title/tab-row QAT commands use the caption's alpha hover/press washes. Companion
alpha is half the active hover. Normal icon colors remain, while local resources
take precedence and moving below the ribbon restores ordinary opaque paint.
This policy is scoped and enabled only by the Office 2024 backdrop branch.

Latest follow-up evidence: focused `QatBackdrop` and `ColoredQat` independent
consumer scopes passed, plus three existing Office 2024 light/dark and Office 2010
visual scenes with unchanged approvals. The new scope checks neutral contrast,
alpha composition over two underlays, plain/toggle resources, checked paint,
local/scoped precedence and palette cleanup. Authored QAT captures were inspected.
Normal Release runtime targets and Debug Showcase built cleanly. Full-suite/package
checks were not rerun. [Follow-up implementation](history/library/12-keytips-layout-and-validation.md#3245-office-2024-neutral-and-backdrop-qat-washes--2026-10-11).

Verification: the focused RibbonKit-only `ColoredQat` scope passed for five Office
themes in light/dark, including 14 default/Aero frame combinations, both hovered
halves, primary press, open-state precedence, two accents, scoped paint and
placement/off restoration. Realized modern companion pixels and legacy outlines
are checked; RTL and simulated 125%/200% are included. Caption-strip captures were
inspected. Three existing default Office 2024/2010/2007 visual scenes passed with
unchanged approvals. Both normal Release runtime targets and Debug Showcase built
with zero warnings/errors. Full-suite/package checks were not rerun.

Native visual acceptance remains open: review the actual QAT arrow/primary hover
and dropdown open states in the normal Debug Showcase, including both legacy Aero
frames with title-bar coloring enabled. Authored WPF captures do not establish
native DWM appearance or mixed-monitor DPI acceptance. Also compare Office 2024
neutral, Mica and Acrylic highlights in light/dark, including plain-button hover
fade timing; native material acceptance remains open.
[Implementation record](history/library/12-keytips-layout-and-validation.md#3244-colored-qat-split-companion-and-legacy-borders--2026-10-11).

Dropdown opener flicker follow-up accepted for now on 2026-10-16. The user confirmed
the replacement works and accepted opening on mouse press, including the inability
to hold and move away to cancel the click. They reported the same behavior in
Microsoft Office. This accepts the interaction in the reviewed build.
In a further comparison on 2026-10-16, the user reported that the older implementation
also felt slower than the flickery build and chose to retain the current fix.
The user identified `fd9c326` (`office 2024 flat and bordered`) as the regression's
origin on 2026-10-16; no further commit investigation is needed.
Future revisit noted at the user's request on 2026-10-16: reassess the press-to-open
tradeoff, especially preserving hold-and-cancel without reintroducing flicker or
opening lag. Keep the current behavior accepted for now.
Assembled focused evidence covers 81 runtime cases, the independent consumer's
`QatCommandInteraction` and `ColoredQat` scopes, and four unchanged Office 2024/Flat
visual scenes. Native input reproduced the original state gap and the new pressed
state through popup creation. No measured latency improvement or separate
Visual Studio-specific acceptance is claimed.
The broader material/DPI checks above remain open.
[Correction and comparison evidence](history/library/04-office2007-and-popup-motion.md#3258-dropdown-opener-paint-precedes-native-popup-creation--2026-10-15).

Overflow review on 2026-10-16 found no matching state gap in either QAT overflow or
Simplified More Commands. The user subsequently reported slow opening and requested
the same press-to-open behavior without testing for now. Both shared overflow
toggles now use `ClickMode.Press`, starting opening on mouse-down and giving up
hold-and-cancel. Their direct checked-state popup bindings remain in place.
Build, automated and live checks were deferred for this change at the user's
request; perceived opening speed remains pending review.
The subsequent authorized host-layout implementation on 2026-10-16 built the
current templates and passed the affected dropdown/overflow runtime and independent
consumer checks as part of its assembled validation. This does not establish native
press/hold behavior, perceived speed, measured latency or Visual Studio acceptance;
see [host-layout evidence](18-HOST-LAYOUT-TRANSITION-PLAN.md#h3--verification-and-acceptance-2026-10-16).

Collapsed-group follow-up implemented 2026-10-19: the shared collapsed group button
also opens on mouse-down, with the same hold-and-cancel tradeoff. The independent
`CollapsedGroupPress` scope failed before the fix and passed afterwards across all
seven themes and both densities; three related group interaction regressions also
passed. Normal Debug runtime net8 and Showcase builds passed. Physical input and
perceived speed remain pending user review; no full suite was run.
[Implementation and focused evidence](history/library/04-office2007-and-popup-motion.md#3258-dropdown-opener-paint-precedes-native-popup-creation--2026-10-15).

## Gallery header and section layout

Implemented 2026-10-11 after the user's legacy dark gallery screenshots. Shared
gallery and dropdown headings now pair `ApplicationMenu.HeaderBackground` with
`ApplicationMenu.Foreground`; Office 2007/2010 dark headings use light text while
their pale tiles retain dark text. The dropdown change also covers gallery QAT
captions. No public API symbols or Showcase presentation helpers were added.

`RibbonKit.Metrics.GallerySectionPadding` supplies four DIP above and below each
section's tiles, and around the tile viewport under a single caption. Section
headings and tiles share one native scroll viewport and scrollbar. The optional
overall caption remains fixed above that viewport. Grouped strips suppress both
section headings and the new gaps while collapsed; custom GroupStyle precedence
and the existing presenter/selection ownership are retained.

Verification: 54 focused Release gallery/QAT/row/popup tests, 27 selected visual
scenes and three independent consumer scopes passed. Grouped and single-caption
gallery consumers each cover 96 theme/light-dark/density/LTR-RTL/simulated
125%-200% combinations; dropdown/split headings cover 48 combinations plus QAT.
The grouped overflow checks verify one rail, scrolling headings and last-item
reachability. Targeted popup captures were inspected; snapshot approvals and
tolerances were retained. Normal Debug Showcase and both Release runtime targets
built with zero warnings/errors. Full-suite/package checks were not rerun.

The user accepted the updated Theme/Accent gallery appearance on 2026-10-11,
including the legacy dark heading contrast and balanced section spacing. This
confirmation does not establish physical touch, multiple-section overflow input,
or native mixed-monitor DPI acceptance. [Implementation record](history/library/12-keytips-layout-and-validation.md#3241-gallery-header-contrast-and-balanced-section-spacing--2026-10-11).

Copy popup follow-up implemented 2026-10-19: QAT/custom-group galleries now follow
the native popup's height budget, section spacing and scrollbar style. The focused
RibbonKit-only `GalleryPopupViewport` reproduction failed before the fix and passed
afterwards across all seven themes in Compact/LTR and Touch/RTL, including fitting
Theme and overflowing Accent-like content, custom-group/QAT copies and dark palette
refresh. Thirteen relevant gallery runtime cases passed; Office 2010/Crystal popup
captures were inspected. Normal Debug runtime net8/net9 and Showcase builds passed.
User live review and native mixed-monitor DPI remain pending; no full suite ran.
[Sizing, style lookup and focused evidence](history/library/11-touch-density-and-gallery-projections.md#3271-gallery-copy-popup-sizing-and-scrollbar-parity--2026-10-19).

2026-10-23 release follow-up: gallery copies also inherit the native header margin,
removing an extra generic dropdown-header gap that reduced the scrolling viewport.
The existing independent viewport check failed before the correction and passed
all seven themes in Compact/LTR and Touch/RTL afterward; 19 gallery runtime cases
and the normal Release solution build passed. Office2010/Crystal captures were
inspected; tolerances and approvals are unchanged. Overall full-run reconciliation
remains in the [1.1 campaign](20-V1.1-ACCEPTANCE-AND-RELEASE-PLAN.md#a2-release-execution).

## Classic Backstage caption continuation

Implemented 2026-10-11. Classic (Office 2013) Backstage continues its live rail
and page brushes through `RibbonWindow`'s caption, follows the realized rail
width and direction, and hides the caption icon while open. The caption paint
shares Backstage's live opacity and slide transform; its text and controls fade
to the page foreground using that same progress. The source stays attached until
the closing animation completes, including when an interrupted close reopens.
Changing design or finishing the close restores normal chrome without changing
`Window.Icon`. Shared private template plumbing needs no new public API or
Showcase presentation helper and follows the existing motion settings.

The 2026-10-11 icon follow-up tracks actual caption-image visibility, including
template triggers and orb suppression, so title movement includes the icon's
width. A paint-only copy fades out with opening while its slot collapses; the
real slot returns with the QAT at the start of closing and its image fades in
with Backstage's exit. Absent or already suppressed icons stay hidden. Interrupted
title movement releases its previous clock before seeding the next first frame.

The shared caption/content row edge rounds at fractional DPI to prevent a bright
join. Adorner cleanup releases its own direction binding after removal so reused
Backstage follows RTL on reopening; authored values survive. The Chart Tools demo
also limits its deferred tool-tab selection to activation. Unchecking preserves
a surviving host tab, including Home with its contributed Refresh group; a removed
selected tool tab uses the existing shared fallback.

Current icon/title follow-up verification: four focused Release regressions, two
unchanged Office 2013 visual scenes and the RibbonKit-only caption scope passed.
The consumer retains the 16 palette/density/direction/DPI combinations and samples
Subtle/Expressive LTR/RTL opening, closing and reopening, including icon opacity
and unchanged physical image bounds. Null icons and orb suppression are covered.
Title checks include the first frame, an interrupted glide, Hidden-to-Collapsed
width changes, coalesced QAT/icon changes, disabled motion and template replacement.
Transition captures were inspected. Both Release library targets and normal Debug
Showcase built with zero warnings/errors. Approvals and public API baselines were
retained; full solution/package gates were not rerun. The preceding caption and
merge evidence is in the original implementation record below.

Native Showcase appearance acceptance for the new caption remains open, including
transition timing, live RTL, OS reduced motion and real monitor DPI changes.
[Implementation record](history/library/12-keytips-layout-and-validation.md#3242-classic-backstage-caption-and-chart-tools-selection--2026-10-11).
[Icon/title follow-up](history/library/12-keytips-layout-and-validation.md#3243-classic-caption-icon-fade-and-title-continuity--2026-10-11).

Chart Tools marker correction, 2026-10-16: the shared selected-tab marker now
refreshes when its selected header's rendered geometry changes. This follows
contextual entrance motion through its final position in Office 2024, Flat and
Crystal, including remerge; the existing connected-tab notch refreshes with it.
Stable target geometry leaves ordinary selection-glide clocks alone. Focused
consumer/Showcase evidence and the requested full validation are recorded in
[the current geometry gates](18-HOST-LAYOUT-TRANSITION-PLAN.md#post-review-geometry-repairs-and-full-validation--2026-10-17).

## QAT-only commands after customization

Implemented 2026-10-11: retained QAT-only commands now explicitly receive caption
hit testing from the shared toolbar when added or restored. Their original objects,
command bindings and handlers remain intact. Ribbon-group command copies remain
interactive. [Implementation record](history/library/12-keytips-layout-and-validation.md#3246-restored-qat-only-commands-retain-caption-interaction--2026-10-11).

Focused evidence: `QatCommandInteraction` passed in a RibbonKit-only consumer,
covering the actual customization page, serializer restore, title/tab/below
placements, LTR/RTL, native caption hit-test messages and command/menu actions.
All five `DeclaredQuickAccessCommandTests` passed. Normal Release runtime targets
and Debug Showcase built cleanly. User confirmed the QAT-only remove/re-add
interaction works on 2026-10-11. This records the reported live interaction scope;
full-suite/visual/package checks were not rerun for this interaction-only fix.

## QAT visibility and options layout

Implemented 2026-10-11: Hide Quick Access Toolbar is available in its context
menu; ribbon tab/background and command menus offer Show Quick Access Toolbar
when hidden. Commands, order and placement persist, and adding a command reveals
the toolbar. `Ribbon.IsQuickAccessVisible` supports binding and customization JSON;
older layouts preserve the current preference. Showcase saves visibility changes.
The Customize QAT page retains its layout, with no additional checkbox.

The actual Showcase Customize Ribbon page reproduced a 0.6-DIP clipping overrun
at 125%. Shared dialog viewport rounding now matches the rounded page and keeps
Up/Down/Edit inside the clip. Dialog width remains unchanged.
[Implementation record](history/library/12-keytips-layout-and-validation.md#3247-qat-visibility-and-customization-viewport-rounding--2026-10-11).

Focused evidence: 26 runtime tests passed, including persistence, older/malformed
layouts, binding retention, localization and actual Showcase clipping. Independent
`QatVisibility` passed 36 placement/theme/direction/minimization cycles, including
overflow closure, borrowed dropdown recovery, caption/body/message restoration
and hidden KeyTips. `CustomizationLayout` passed eight Office 2024/Crystal,
LTR/RTL and simulated 125%/200% cases; captures were inspected. Four selected
Office 2024 default/RTL QAT, Office 2010 default and Crystal below-QAT visual
scenes passed without approval changes. Both Release runtime targets and normal
Debug Showcase built cleanly.

User approved the QAT hide/show behavior and Customize Ribbon clipping fix on
2026-10-11. This records the reported review scope; restart persistence and
mixed-monitor acceptance were not separately reported. Full-suite and package
gates were not rerun for this bounded change.

## Acceptance

Cover window/caption/QAT/contextual tabs; all command sizes and states; collapsed
flyouts, galleries, menus, ScreenTips/KeyTips; Backstage/application menu; inputs,
options/customization, message bars, MDI and consumer tokens. Check token parity,
deterministic 100/125/150/200% snapshots, live 175% where needed, open-surface theme
switching, LTR/RTL, normal/maximized edges, reduced motion and backdrop fallback.
Showcase must expose the selected variants before documentation claims they ship.

## Office 2024 Flat trial

Implemented for review on 2026-10-12 as `RibbonTheme.Office2024Flat`, with light
and dark tokens inheriting Office 2024 and a separate **2024 Flat** Showcase choice.
The trial keeps existing surface border thickness and rounding, strengthens border
contrast, and uses a soft shadow behind the ribbon body, lower QAT and connected
message bars. Popup and application-menu shadows remain suppressed. Backstage
outlines the selected navigation item. With title-bar coloring off, its content
page has a quiet one-DIP border along the top and leading edge, with a four-DIP
corner beside the rail and no shadow. Coloring on uses a square page with its
Office 2024 soft shadow and no page border. The switch follows the existing
`ThemeManager.SetAccentedTitleBar` setting in any RibbonKit consumer.
Normal commands, collapsed groups and launchers use hover borders matching their
fill and distinct pressed/active outlines. Dropdowns also outline hover; both split
halves outline when either half is hovered. Combo box input
and item-row styling is retained; its popup frame follows the flat surface treatment.
Colored QAT commands use corresponding light state outlines.

| Review item | Status |
| --- | --- |
| Shared implementation | Complete for this trial; no duplicated control templates or Showcase presentation helpers. Designer theme preview includes the additive enum value. |
| Automated evidence | Normal Debug Showcase and Release solution builds passed with zero warnings/errors. Focused Debug runtime checks passed 38/38; the independent consumer passed eight light/dark, density and direction combinations, plus scoped/local precedence, accent and Office restoration. All 23 selected visual comparisons passed, including 18 inspected new flat scenes and five unchanged Office/Crystal approvals. |
| Final full-suite validation | Authorized 2026-10-12 after appearance review. Release restore and solution builds passed with zero warnings/errors. Retained full-project results: Writer 481/481; visual 5/5 covering all 171 scenes, without approval/tolerance changes; runtime 668/669, followed by all 16 keyboard-focus cases passing after fixture repair (four stale template contracts also passed their focused rerun). Independent-consumer coverage completed using retained successful scopes, continuations from the two failure points, and final ColoredQat/QatBackdrop passes. Stale group-case counts and popup/dropdown token expectations were corrected. Package contents and clean net8/net9 WPF consumption passed. At the user's request, already-passed gates were retained; this is full-run coverage plus targeted repairs, not a clean single full-solution or consumer-aggregate rerun. Physical mixed-monitor/IME and designer acceptance remain separate. |
| Light border refinement | Updated 2026-10-12 after the user found light outlines too strong. Surface/dropdown-hover borders changed from `#757575` to `#A6A6A6`; pressed/checked borders from `#616161` to `#8A8A8A`. Thickness, state rules and dark paint are retained. All nine light actual/diff captures were inspected before updating approvals; all 18 flat visual scenes and the independent consumer passed. Normal Debug Showcase rebuild passed with zero warnings/errors. |
| Popup border hierarchy | Updated 2026-10-12 by user direction. Light popup frames and ScreenTips use `#757575`, with ribbon/QAT and dropdown-hover outlines retaining `#A6A6A6` and pressed/checked outlines `#8A8A8A`. Dedicated `Popup.Border` defaults preserve other themes and keep action/customization frames soft. Dropdown/split menus, collapsed-group flyouts, QAT overflow, context/submenus, combo/gallery popups and File menus follow the popup treatment. All 23 selected visual comparisons and the independent consumer passed; normal Debug Showcase rebuilt with zero warnings/errors. Dark paint and one-DIP thickness are retained. |
| Backstage navigation and application-menu framing | Refined 2026-10-12 by user direction after the content-page border placement looked good. Uncolored title bars use the quiet one-DIP top/leading page border (`#D1D1D1` light / `#555555` dark), its four-DIP corner and no shadow. Colored title bars use the square page with the inherited soft shadow and no page border. Selected-item outlines and page sizing remain. Shared templates/tokens follow `ThemeManager.SetAccentedTitleBar`, with unchanged authored-palette defaults. Eight independent palette/density/direction cases passed without Showcase resources, including repeated live coloring changes with backdrop/translucent combinations, border/shadow exclusivity, unchanged page size, selection transfer and Office restoration. All eight captures and five fresh diff diagnostics were inspected before updating approvals. Ten selected Backstage comparisons passed, including unchanged Office 2024/2010 surfaces. Normal Debug Showcase rebuilt with zero warnings/errors. Application-menu content and pane borders are retained. |
| Application-menu row corners | Refined 2026-10-12 by user direction: the Flat light/dark navigation state outline is square to match the fill. Other palettes and ordinary button rounding retain their existing radii. The independent consumer passed its eight combinations and Office restoration; two pressed-menu captures were inspected before new approvals. All nine selected menu comparisons passed. Normal Debug Showcase rebuilt with zero warnings/errors. |
| Hover-border concept and split companion | Refined 2026-10-12 by user direction. Neutral ordinary hover borders match their fills; resting state chrome remains invisible. Collapsed groups and launchers follow the same rule. Split-button companions use the same distinct outline as the hovered half, with fill only on the hovered half, including colored QAT surfaces. Checked toggles retain a distinct outline above the hover paint. The independent consumer passed eight palette/density/direction cases plus horizontal/vertical hover in both halves, colored QAT and unchanged size checks. Six existing split-hover runtime cases passed. Four state and two menu-split approvals were updated after inspection; two new horizontal/vertical hover captures were inspected and approved. All 16 selected visual comparisons passed, including unchanged Office/Crystal scenes. Normal Debug Showcase rebuilt with zero warnings/errors. |
| Soft body shadow | Restored 2026-10-12 by user direction behind the ribbon body, lower QAT and attached message bars, in light/dark modes. Both shared effects use a 12-DIP blur, 1-DIP downward depth and 10% opacity, shallower and fainter than regular 2024. Existing borders, layout and lower-QAT clipping are retained. Eight independent palette/density/direction cases passed, checking the realized body, QAT and message effects. All 26 changed/new captures and current diff diagnostics were inspected before 24 approval updates and two new connected-message approvals. All 34 selected visual comparisons passed: 30 Flat scenes and four unchanged Office/Crystal scenes. Normal Debug Showcase rebuilt with zero warnings/errors. |
| Split-button separator | Refined 2026-10-12 by user direction for Office 2024 Flat, Office 2010 and Office 2007, both orientations and light/dark. The dropdown half alone paints the shared edge; primary padding preserves the original content inset and outer outline. Crystal retains its existing geometry. Seven focused runtime regressions and both independent consumer scopes (Flat2024 and SplitButtonDensity) passed, including all theme/density/direction combinations at 125/200%, QAT copies, state changes and unchanged sizes. Sixteen captures and two fresh diff diagnostics were inspected before six approval updates and ten new approvals. All 24 selected comparisons passed, including unchanged Office/Crystal references. Normal Debug Showcase built with zero warnings/errors. The user approved the separator appearance on 2026-10-12; final automated evidence is recorded above. |
| Stable lower-QAT height | Corrected 2026-10-16: Flat light/dark reserve the existing 32-DIP minimum row metric, as Crystal does, so bordered dropdown/split/gallery/group proxies do not enlarge a row initially containing plain buttons. It remains a minimum; Touch targets and larger authored content can grow naturally. Current evidence is in the [geometry gates](18-HOST-LAYOUT-TRANSITION-PLAN.md#post-review-geometry-repairs-and-full-validation--2026-10-17) |
| Native appearance acceptance | The user confirmed the Backstage content-page border placement and approved the single split separators on 2026-10-12, then authorized full automated validation. This records the reported appearance scope. Exhaustive light/dark, QAT placements, combo boxes, title-color transitions, native DPI/mixed-monitor, reduced-motion, OS IME and Visual Studio designer acceptance remain separate from automated coverage. |

Implementation rationale and verification limits are recorded in
[§3.254](history/library/13-flat-theme-variants.md#3254-office-2024-flat-theme--2026-10-12).

## Office menu, hover and transition polish

Implemented 2026-10-18 from the supplied screenshots and backdrop recording:
2024/Flat inner menu corners are rounded around the combined content surface;
Office menu pages share that frame; Glass retains 2024's transparent tab hover;
2013 hover reaches the selected header's top edge; connected-tab cuts travel with
body chrome; backdrop-only changes skip the ribbon theme fade.
[Implementation and regression pitfalls](history/library/13-flat-theme-variants.md#3265-office-menu-hover-and-transition-polish--2026-10-18).

| Gate | Current evidence |
| --- | --- |
| Build | Normal Debug runtime builds for net8.0-windows and net9.0-windows and normal Debug Showcase build passed with zero warnings/errors. |
| Focused runtime | 78/78 passed: host/layout transitions, application-menu visual states/dark palettes and Showcase backdrop/Glass preferences. Six notch cases exercise both mode and density directions in 2007/2010/2013, LTR/RTL, with 72 paused rendered samples. Both new flicker regressions failed against the old behavior. |
| Caption toggle fade, 2026-10-20 | Corrected: caption-color toggles skip the ribbon theme fade while keeping resource/QAT updates. Fourteen caption regressions and the existing backdrop/accent-motion check passed; the separate `CaptionMotion` consumer passed 28 theme/light-dark/Subtle-Expressive combinations. Actual accent changes still animate. Normal Debug runtime net8/net9 and Showcase builds passed. The supplied recording was inspected; live review of the corrected build remains pending. No full suite ran. |
| Independent consumer | ThemePolish passed 28 theme/light-dark/direction combinations without Showcase; GlassOverlay passed all 14 light/dark palettes plus scoped resource precedence checks. |
| Selected visuals | 43 Release scenes passed repeated rendering and approval comparison after actual/diff review: 24 new scenes, seven updated menu approvals and 12 retained references, including the required theme/DPI warm-up prefix. Covers 100/150/200%, RTL, both palettes, 2013 hover, 2024/Flat Glass hover and Office menu pages. |
| Native review | Pending user review of all six reported fixes in Showcase, especially real Mica/Acrylic toggles and the live connected notch during Simplified/Touch transitions. Native pointer input, mixed-monitor DPI and reduced-motion review were not run. |
| Broader validation | Full solution suite and release/package gates were not run for this bounded fix. |
| Heading join follow-up | Corrected 2026-10-18: the heading background covers the divider's one-DIP highlight strip, preserving text inset and page layout. The independent ThemePolish consumer passed all 28 palette/direction combinations plus a headerless-page check; 16 selected Release menu scenes passed after actual/diff inspection and approval updates. Normal Debug runtime/Showcase builds passed. Native review of this seam remains open. Earlier runtime/motion evidence above was retained. |
| Crystal/Office restoration check, 2026-10-23 | Corrected stale consumer assertions to retain the already implemented Office2024/Flat rounded inner clip and zero Office active-page border through theme/scoped-token restoration. The old check failed from a fresh checkpoint; the repaired menu scope passed in 6.2s with no runtime/template/token change. Its normal Release test-project rebuild had zero warnings/errors. The [release campaign](20-V1.1-ACCEPTANCE-AND-RELEASE-PLAN.md#a2-release-execution) retains the failed full run and current continuation limits. |

## Persistent application-menu choice

Implemented 2026-10-18: the existing `2007 Menu` toggle retains its on/off state
through every theme and dark-mode change, including Office 2007 and Crystal.
The File-surface choice continues to save and restore with appearance preferences;
the RTL lab follows the same explicit choice. No new toggle, settings schema or
runtime API was added.

Focused automated evidence: 46 selector/preferences checks and two menu-comparison/
RTL checks passed in separate runs. New cases cover both on/off choices through
all 14 theme/palette combinations and saved choices for all seven themes. Normal
Debug Showcase built with zero warnings/errors. The older Crystal comparison
assertions were updated for the already accepted menu geometry from the preceding
slice. Native click/relaunch review and the full solution suite were not run.
[Implementation record](history/library/13-flat-theme-variants.md#3266-persistent-showcase-application-menu-choice--2026-10-18).

## Theme-preferred Backstage layouts

Implemented 2026-10-18 in Showcase only. Selecting a theme updates the existing
Backstage layout selector and RTL lab using this mapping:

| Theme | Preferred Backstage layout |
| --- | --- |
| Crystal | Crystal Sidebar |
| Office 2024 / Office 2024 Flat | 2024 Rail |
| Office 2013 / Office 2019 | 2013 Rail |
| Office 2010 | 2010 Glass |
| Office 2007 | 2007 Classic |

The `2007 Menu` on/off choice stays independent. A manual Backstage layout can
replace the preferred choice until the next theme selection, and its saved value
still restores at startup. The runtime library owns no theme-to-layout policy.

All 28 focused Showcase selector checks passed, including seven mapping cases,
manual overrides through dark-mode changes, RTL lab synchronization and both
application-menu toggle states across every theme/palette. Normal Debug Showcase
built with zero warnings/errors. Live selection/relaunch review and the full
solution suite were not run.
[Implementation record](history/library/13-flat-theme-variants.md#3267-showcase-theme-preferred-backstage-layouts--2026-10-18).

## QAT icon appearance choice

Implemented 2026-10-19. **View → Accent** offers **White Overlay** (the existing
default) and **Color with Glow**. Glow keeps the original icon colors with a tight
white halo behind the icon on colored title bars and the colored Office 2019 tab
strip. The foreground image remains sharp. Neutral placements and overflow menus
use their normal icon treatment. Theme changes and title-bar toggles preserve the
choice; Showcase restores it from appearance preferences at startup.

The reusable `Ribbon.QuickAccessIconAppearance` property and
`RibbonQuickAccessIconAppearance` enum belong to RibbonKit. Their six documented
symbols are compatible Unshipped additions; the shipped API is unchanged. Hosts
own the selector and persistence. The glow effect is a shared theme token and
also follows ribbon-scoped resource overrides into the detached title-bar QAT.

Final focused Release consumer verification passed 336 theme/palette/density/
placement/simulated-DPI combinations, each with Glow/Overlay/Glow round trips,
plus overflow neutrality, ribbon-scoped effects and the existing colored split/
dropdown-state matrix. Office2007/2024 overlay/glow renders were inspected at
100/125/150/200%. Normal Debug Showcase and Release solution builds passed with
zero warnings/errors. Appearance schema 4 round trips, legacy defaults, invalid
values and both real selector choices passed in the runtime suite.

The full runtime run passed 1024 of 1027 cases. Its stale Glass brush-identity
and dark transparent-hover expectations were corrected, and that case passed
its focused recheck. On 2026-10-19, at the user's request, the two deferred focus
cases each passed in a separate fresh Release process: native gallery restoration
(native popup, browsed row, LTR) and title-bar QAT overflow navigation (RTL).
Combined evidence now covers all 1027 runtime cases; this is assembled coverage,
not a new clean full-suite run. No focus runtime change was required. All 483
Writer tests passed.

The full consumer initially stopped at the Touch fixture's old lower-QAT menu
host lookup. After aligning that fixture with the existing runtime wrapper, the
Touch recheck passed that point but stopped at the adaptive body's scroll-arrow
visibility assertion. The 2026-10-19 visual investigation confirmed that arrows
were visible and functional; that assertion also searched the paint-only layer.
Its live-foreground lookup and focused reproduction now pass; the
[Touch acceptance record](14-TOUCH-DENSITY-PLAN.md#verification-and-acceptance)
owns the measurements and visual evidence. Full consumer continuation remains
unverified; no adaptive behavior or focus runtime was changed.
The full visual aggregate hit its 60-second timeout, then all 195 unique approved
scenes passed in four smaller batches with unchanged references and tolerances.
Repeated Office2007/2010 default-DPI scenes supplied the established WPF warmup;
the four non-rendering visual tests had passed in the full attempt.

Evidence is in `TestResults/qat-glow-full`, `qat-glow-colored-final.log`,
`qat-glow-glass-recheck.log`, `qat-glow-touch-recheck.log` and the four
`qat-glow-visual-*.log` files. The isolated focus results are in
`TestResults/qat-glow-focus-retry/{gallery,overflow}.trx`. The full-suite gate
remains open for the uncompleted full consumer continuation. The user's
2026-10-19 visual review rejected the glow's appearance; it remains an available
comparison while Adaptive Color is tried below. Real monitor/DPI transitions
remain pending.
[Implementation record](history/library/01-core-controls.md#3269-optional-color-preserving-qat-icon-glow--2026-10-19).

## Adaptive QAT icon colors

Implemented 2026-10-19 as a third **View → Accent → QAT icon appearance** choice,
**Adaptive Color**. It adjusts solid vector fills/strokes for contrast against
the colored band and earlier icon layers. Original geometry and internal details
are retained; colored accents keep their hue where possible. Newly generated
black parts instead use the source color at 25% of its original alpha, with true
openings through earlier icon layers. Authored black details stay unchanged.
The neutral/overflow treatment and White Overlay default remain unchanged.
Bitmaps, unsupported/complex drawings and gradient icon fills keep their original
appearance. This is a heuristic; it does not infer which white shapes are holes.

The reusable library enum adds one compatible Unshipped member. Shared templates
and a bounded weak palette cache own rendering; Showcase owns the selector and
existing schema-4 preference. A mutable icon refreshes on drawing changes, and a
different accent or scoped surface selects another cached palette. No glow or
toolbar background is added by this choice.

Initial implementation verification passed: Debug Showcase and Release solution builds
have zero warnings/errors; all 12 final Release vector/binding/render checks pass,
including mutable-source invalidation, freezing a live source, geometry/alpha
retention and unsupported-artwork fallback. Showcase selector/theme round trips
and schema-4 preference checks pass. The RibbonKit-only consumer passed 336 theme/
palette/density/placement/simulated-DPI contexts with Glow/Overlay/Adaptive/Glow
round trips, plus scoped palettes, live icon replacement, overflow neutrality and
the existing colored-button matrix.

Authored Save/Undo/Redo/Mouse/Touch/Copy/Paste/Bold/Find captures cover Office2024
and Office2007 with blue, purple and yellow accents at simulated 100/125/150/200%
DPI. Selected flat/gradient and fractional-DPI strips were inspected. The initial
capture aggregate exceeded the 30-second STA limit; the sweep passes split by
palette. Captures are in `TestResults/qat-adaptive`, focused results in
`qat-adaptive-final-vectors.log` and `qat-adaptive-consumer.log`. Native visual
acceptance and real monitor/DPI transitions remain pending.

The partial-transparency refinement passed all 16 focused renderer checks in
Debug, including pixel-alpha assertions through earlier layers and a stroke's
own fill, transformed geometry, later accents and authored-black preservation.
The affected Debug Showcase built successfully. The dedicated Release
`QatIconAppearance` consumer scope passed all 336 contexts and a live replacement
with partial stroke coverage. Captures in `TestResults/qat-adaptive-alpha` were
reviewed on blue, purple and yellow flat/gradient bands. Results are in
`qat-adaptive-alpha-final.log` and `qat-adaptive-alpha-consumer-final.log`.
Only icon-specific checks ran for this refinement; live visual acceptance remains
pending.

A broader attempt preceded the user's instruction to test only this change:
runtime passed 1042/1043 (the failed focus case passed a fresh isolated retry),
Writer passed 482/483 (the lifecycle timeout also reproduces on starting commit
`144fe110`), and full consumer/visual aggregates stopped at Touch fixtures/the
60-second visual limit. Further broad checks were stopped at the user's request;
an incidental Touch fixture edit was removed. These results are not a clean full
suite pass. No approvals, Writer code or unrelated runtime behavior were changed.
[Implementation record](history/library/01-core-controls.md#3270-adaptive-qat-vector-colors--2026-10-19).

## Text-editor context menus

Implemented 2026-10-20 for editable `RibbonComboBox` and `RibbonTextBox`. The
native edit menu uses shared menu chrome, row styling and shortcut labels.
Authored menus and explicit null overrides retain precedence.

Five focused runtime checks passed, including native command targets, selection,
read-only enabled states, custom menus and ordinary-text-box isolation. The
RibbonKit-only `TextEditMenus` consumer passed 56 theme/palette/density/control
combinations: all seven themes, light/dark, Compact LTR and Touch RTL, both input
types. Open-popup palette changes and scoped brush precedence also passed.
All 28 captured native menu appearances were reviewed. Normal Debug runtime
net8/net9, Showcase and consumer builds passed; the final builds have zero
warnings/errors. Only menu-related tests ran; no full suite or visual approval
updates were needed. Captures are in `TestResults/text-edit-menus`.

Live pointer/Shift+F10 acceptance, OS spelling/IME behavior and mixed-monitor DPI
remain unverified. Automated opening raises the real WPF routed event without
physical input. WPF's native menu entrance remains in place.
[Implementation record](history/library/02-designer-and-context-menus.md#3273-themed-native-text-editor-context-menus--2026-10-20).
