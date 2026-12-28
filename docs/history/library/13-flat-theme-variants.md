# Flat theme variants

Historical implementation records. Current acceptance belongs in the linked active plan.

### 3.254 Office 2024 Flat theme — 2026-10-12

The user authorized a separate Office 2024 derivative with stronger borders at the
existing thickness, replacing shadow separation. Normal commands, collapsed groups
and launchers outline only pressed/active states; dropdown/split buttons additionally
outline hover. Combo box input and item-row presentation retain Office 2024 styling.

`Office2024Flat` is appended as enum value 6, preserving existing serialized enum
values and the shipped API baseline. Its XML documentation and Unshipped baseline
record the compatible addition. A separate theme value permits normal application
selection, preference persistence, scoped palettes and designer preview; it does
not introduce another template family or a new host integration API. Accent and
backdrop handling follows the Office 2024 branch.

Light/dark token dictionaries inherit their Office 2024 counterparts. Surface
borders use stronger neutral brushes; the one-DIP state metric is reserved so
native button hover/press does not change measurement. Shared popup effects,
dropdown hover borders, colored QAT state borders, and combo/gallery popup borders
have defaults preserving other themes. Effect resources retain their existing
types with zero opacity/blur/depth in the flat palette. Collapsed/launcher pressed
setters fill earlier gaps; combo item border metrics are separate so the flat
command outlines do not change combo row styling. Real resource entries are used,
avoiding the earlier unusable dictionary-alias markup pitfall (§3.195).

The RibbonKit-only consumer verifies eight light/dark, Compact/Touch and LTR/RTL
combinations, surface contrast, one-DIP geometry, command states, popup effects,
local/scoped resource precedence, accent changes and restoration to Office 2024.
Eighteen new deterministic visual scenes cover standard 100/125/150/200% rendering,
state samples and RTL at 200%, lower QAT and application menus. Each capture was
inspected before adding its new approval. The ordinary-button hover paint fixture
sets its wash explicitly because setting WPF's read-only mouse DP cannot synthesize
its native mouse flags; this is paint evidence, not live mouse-input acceptance.

Normal Debug Showcase and Release solution builds passed with zero warnings/errors.
The final focused Debug runtime slice passed 38 checks; the independent consumer
passed its eight flat-state combinations and scoped/restoration checks. All 23
selected visual comparisons passed: the 18 new flat approvals and five unchanged
Office/Crystal approvals. The shared rounded-menu capture fixture now initializes
native rendering before disconnected layout; inspection of actual/diff images
identified its earlier focused Crystal mismatch as startup geometry/text drift,
and the existing approval passed after this fixture correction.

The initial concurrent full Release attempt was not clean. The new enum exposed
count/inheritance/radius assumptions, corrected in the applicable checks; three
older simple-trigger assertions predate this branch and remain for final-stage
review. The full visual harness timed out and Writer failed a native popup-reopen
check during that concurrent run. The user explicitly deferred further full runs
until appearance review. Do not substitute the focused results for a full pass.

Final full-suite evidence and native acceptance are maintained in the
[flat theme trial](../../09-FUTURE-THEMES-PLAN.md#office-2024-flat-trial).

Light-border refinement, 2026-10-12: user review found the initial light outline
too strong. Surface and dropdown-hover borders moved from `#757575` to
`#A6A6A6`, with pressed/checked outlines from `#616161` to `#8A8A8A`. Dark
paint and one-DIP geometry are retained. The light consumer assertion now checks
stronger separation than regular Office 2024 rather than imposing the prototype's
3:1 surface-border threshold; the dark threshold remains. Inspection of all nine
light actual/diff captures showed border-only paint changes. Nine light approvals
were updated; all 18 flat visual comparisons and the independent consumer passed.
The normal Debug Showcase rebuild passed with zero warnings/errors. Full-suite
validation remains deferred until visual review, by the user's instruction.

Popup hierarchy, 2026-10-12: the user retained stronger popup outlines to distinguish
overlapping surfaces. Light popup and ScreenTip frames use `#757575`; stationary
ribbon/QAT outlines and dropdown-hover borders remain `#A6A6A6`, and pressed/checked
commands `#8A8A8A`. `Popup.Border` separates shared dropdown/split, collapsed-group,
QAT overflow and native context/submenu frames from `ScreenTip.Border`, which is
also consumed by action buttons and customization panels. Defaults in all authored
palettes retain prior popup paint; flat dark reasserts its existing `#929292` border.
Combo/gallery popup and File-menu resources follow the same hierarchy.

The independent consumer checks stronger light-popup separation than the ribbon
surface and verifies the realized native dropdown frame. Actual/diff inspection
showed only the intended File-menu outline change before updating its one light
approval. All 23 selected visual comparisons and the focused consumer passed; the
normal Debug Showcase build passed with zero warnings/errors. Full validation
remains at the user's deferred final stage.

File-surface framing, 2026-10-12: theme-controlled, noninteractive overlays add a
one-DIP perimeter and navigation/page divider to the existing Modern/2024 Rail
Backstage. The shared `Backstage.Modern.Border` and `ModernBorderThickness` keys
have transparent/zero defaults in authored palettes; Flat sets light/dark framing
and reasserts the metric after the inherited dark dictionary. Divider width follows
the perimeter thickness, and WPF mirrors its existing grid/alignment in RTL.
Overlay borders do not inset content, reparent controls or create a new layout/API.

Flat application-menu `InnerOutline`, `PaneBorder` and `Separator` brushes now
frame the content and active-page regions more clearly, retaining the stronger
popup perimeter and existing row/clip/scroll geometry. No menu template copy was
needed. The independent consumer passed eight palette/density/direction cases,
checking passive framing, the divider's page-facing edge, menu resource resolution
and unchanged page size after Office restoration. Local Backstage coordinates
are themselves mirrored in RTL, so geometry checks compare the page-facing edge
rather than assuming local bounds are physical screen coordinates.

All eight new/changed captures were inspected before six new approvals and two
menu approval updates. All 28 selected visual comparisons passed, including the
standard Office 2024/2010 Backstage and Crystal menus without approval changes.
Normal Debug Showcase built with zero warnings/errors. Native appearance and
final full-suite validation remain in the user's review stage.

Navigation outline refinement, 2026-10-12: Flat application-menu row state outlines
now use square corners to match their square fills. The dedicated
`ApplicationMenuItemOutlineCornerRadius` metric preserves the former control
radius in all authored palettes; both Flat variants override it to zero. Normal
button and popup-frame rounding retain their existing metrics. The independent
consumer verifies pressed-row shape agreement in all eight combinations and
restoration to Office 2024's outline radius. Two new pressed-menu captures were
inspected before adding approvals; existing split captures were byte-identical.
All nine selected menu comparisons passed, including unchanged Office 2024 and
Crystal scenes. Normal Debug Showcase built with zero warnings/errors.

Rail/title-bar join, 2026-10-12: the Flat Modern perimeter metric is now
`1,0,1,1`, leaving the navigation rail open at the top. A passive top-edge overlay
in the page column derives its height from the perimeter's side thickness, keeping
the page framed without a new metric, spacing change or layout. Existing authored
zero-thickness defaults keep this overlay hidden. The independent consumer passed
eight palette/density/direction cases, checking the page edge's size, alignment and
restoration. Four actual/diff captures were inspected before updating approvals;
all six selected Backstage comparisons passed, including unchanged Office 2024
and Office 2010 scenes. Normal Debug Showcase built with zero warnings/errors.

Hover-border concept, 2026-10-12: Flat neutral hover borders now match their
hover fills (`#E6E6E6` light, `#333333` dark) at the reserved one-DIP width.
The dedicated launcher-hover brush has transparent defaults in every authored
palette, preserving legacy launcher paint. Split companions use the dropdown
hover border and a transparent fill. Existing companion tags route either half's
hover/open/press state; colored QAT companions resolve the corresponding colored
outline after the neutralizing QAT trigger. No new input handling is needed.

A passive `CheckedHoverRim` above the toggle's hover wash keeps its checked outline
visible when the hover-colored border would otherwise cover it. Its thickness
defaults to zero in authored palettes and is one only in Flat; press paint remains
above it. The consumer passed eight palette/density/direction cases, both hover
halves in horizontal/vertical layouts, colored QAT and unchanged dimensions.
Six existing split-hover runtime cases passed. Four expanded state captures and
two menu-split captures were inspected before approval updates; two new captures
show all four horizontal/vertical primary/arrow hover combinations. All 16 selected
visual comparisons passed, including unchanged Office/Crystal scenes. Normal Debug
Showcase built with zero warnings/errors. Native review and full validation remain
deferred as recorded in the active plan.

Soft body shadow, 2026-10-12: user review retained a faint lift behind the main
ribbon and its connected surfaces. Flat `ContentShadow` and `QatExtenderShadow`
now use a 12-DIP blur, 1-DIP downward depth and 0.10 opacity in both modes, compared
with regular 2024's 12/2/0.16. The existing message-bar effect consumes
`ContentShadow`; lower-QAT clipping and connected geometry are inherited unchanged.
No shadow host, new token or layout was needed. Floating-menu and Backstage effects
retain their previous zero-opacity overrides.

The independent consumer passed eight palette/density/direction combinations,
verifying the realized body, lower-QAT and message shadows are present and weaker
than regular 2024. All 26 changed/new captures and their current diff diagnostics
were inspected before updating 24 approvals and adding two connected-message
approvals. All 34 selected comparisons passed: 30 Flat scenes and four unchanged
Office/Crystal references. Normal Debug Showcase built with zero warnings/errors.
Native appearance review and final full validation remain in the active plan.

Backstage selection refinement, 2026-10-12: by user direction, the trial Modern
perimeter, page-top edge and navigation divider were removed from the shared
template, along with the unused `Modern.Border` and `ModernBorderThickness`
resources. Removing the Flat Backstage shadow overrides restores the inherited
Office 2024 page and historical left-shadow effects.

`Backstage.Modern.ItemSelectedBorder` replaces the perimeter brush, with transparent
defaults in all authored palettes and Flat active-state colors `#8A8A8A` light,
`#B0B0B0` dark. Only the Modern selected-item trigger sets the brush. Existing
Chrome already reserves one DIP and has the fill's four-DIP corner radius, so no
new overlay, inset or sizing change is needed. The independent consumer passed
eight palette/density/direction cases, including selection transfer, unchanged
row sizes, restored page-shadow parameters and neutral Office restoration.
Four actual/diff captures were inspected before approval updates; all six selected
Backstage comparisons passed, including unchanged Office 2024/2010 references.
Normal Debug Showcase built with zero warnings/errors. Native appearance and final
full-suite validation remain in the active plan.

Initial frame interpretation, 2026-10-12: the softer one-DIP Backstage frame was
applied to the whole surface, with four-DIP corners when title-bar coloring is off.
The user's subsequent clarification corrected its target to the content page below.
Flat frame brushes are
`#D1D1D1` light and `#555555` dark. When the existing title-color state is on, the
top edge opens and both upper corners become square; sides/bottom retain framing
and lower rounding. A passive `ModernBorderFrame` uses paired frame profiles from
tokens and the existing internal `QatTitleBarColored` state, requiring no new public
API, input coordinator or Showcase helper. The soft shadow and active-item border
remain; the rail/page boundary has no hard divider.

`BackstageFrameGeometryConverter` reuses the shared rounded-rectangle geometry to
clip the root fill to the frame. It returns null when the frame is collapsed or has
zero thickness, preserving unframed authored layouts and their shadow overflow.
All authored palettes have transparent/zero profile defaults. The independent
consumer passed eight palette/density/direction cases, toggling coloring with
backdrop/translucent states while checking shape changes and unchanged page size.
Classic layout and Office restoration retain a null clip.

Four actual/diff captures and four new captures of the real RibbonWindow caption
with coloring off/on were inspected before approval updates/additions. All ten
selected Backstage comparisons passed, including unchanged Office 2024/2010
references. Normal Debug Showcase built with zero warnings/errors. User appearance,
native mixed-monitor/motion/designer and full-suite gates remain in the active plan.

Content-page frame correction, 2026-10-12: the Task Manager reference identifies
the page beside the navigation rail, with only its top/leading edges framed and
their meeting corner rounded. `ModernPageFrame` now overlays that page with
thickness `1,1,0,0` and radius `4,0,0,0`; WPF mirrors both in RTL. The existing
title-color state switches only the corner to square. Quiet colors remain
`#D1D1D1` light / `#555555` dark. Page-specific tokens have transparent/zero defaults
in all authored palettes; the redundant connected-thickness profile was removed.

`BackstagePageGeometryConverter` clips only the page fill to the rim. The rail
material paints behind its corner, including translucent mode. The soft shadow
lives on the unclipped `ContentAreaHost`, so rounding does not cut off its spill.
Neither the rail nor outer root is framed or clipped; selected-item outlines and
page padding stay unchanged. No new layout, public API or Showcase helper is needed.

The independent consumer passed eight palette/density/direction combinations,
including exact page-frame bounds, live title-color/backdrop/translucent changes,
unchanged page size, unclipped shadow host, Classic layout and Office restoration.
All eight new actual/diff captures were inspected before approval updates. Ten
selected visual comparisons passed, including unchanged Office 2024/2010 references.
Normal Debug Showcase built with zero warnings/errors. Live appearance and the
user-deferred full validation remain open in the active plan.

Title-color border/shadow switch, 2026-10-12: after confirming the content-page
placement, the user requested exclusive treatments. An uncolored title bar uses
the rounded top/leading rim with no page shadow; a colored title bar uses a square
page with the original soft shadow and zero frame thickness. The existing clip
converter returns null for the zero-thickness profile, removing the corner cutout.
`ModernPageShadow` defaults to each authored palette's existing page effect; Flat
overrides it with zero opacity/blur/depth. `ModernConnectedPageFrameThickness`
defaults to zero. The colored Modern trigger restores `Backstage.ContentShadow`.
Other layouts keep their original effects and the selected-nav outline remains.

Everything resides in shared RibbonKit templates and paired palette tokens. Any
consumer can apply `Office2024Flat` and use `ThemeManager.SetAccentedTitleBar`;
there is no Showcase-specific style, helper or new public API. The independent
consumer passed eight palette/density/direction cases, repeated live switching
with backdrop/translucent combinations, unchanged page size and Office restoration.
Eight captures and five fresh diffs were inspected before approval updates; the
three below-tolerance dark shadow changes produced no new diff diagnostics.
Ten selected visual comparisons passed, including unchanged Office 2024/2010
references. Normal Debug Showcase built with zero warnings/errors. Current live
acceptance and the user-deferred full validation remain in the active plan.

Single split separator, 2026-10-12: the user identified both subbutton borders
meeting at the join, creating a two-DIP line in Office 2024 Flat, Office 2010 and
Office 2007. Their primary rims now omit the joining edge (`1,1,0,1` horizontal,
`1,1,1,0` vertical), leaving the dropdown rim to paint the separator. Matching
padding replaces the removed border's layout reservation, preserving native
content and companion-glow positions rather than moving the icon or caption.
WPF mirrors the same logical edge in RTL. Hover, pressed and open state brushes
keep their existing rules. Crystal's existing metrics and paint stay unchanged.

The shared primary template uses `SplitHorizontalPrimaryBorderThickness`,
`SplitHorizontalPrimaryPadding` and `SplitVerticalPrimaryPadding`; all palettes
define matching keys with their previous geometry as defaults. The existing
`SplitVerticalPrimaryBorderThickness` is refined only for the requested themes.
No runtime/public API or Showcase-specific patch is needed; QAT copies use the
same template. The historical legacy vertical-metric expectation was updated.

Seven focused runtime regressions passed. The independent SplitButtonDensity
consumer passed its full named scope across every theme, light/dark, both densities,
LTR/RTL, 125/200% and QAT placements/copies, checking one-DIP joins and preserved
content insets for the three themes. Flat2024's separate consumer scope passed
hover in both halves, press, colored-QAT and unchanged size checks. Sixteen
captures and two fresh diffs were inspected before updating six approvals and
adding ten legacy/RTL split-hover approvals. All 24 selected visual comparisons
passed, including byte-identical Office/Crystal reference captures. Normal Debug
Showcase built with zero warnings/errors; user appearance and deferred full gates
remain in the active plan.

Final validation and test alignment, 2026-10-12: the user approved the split
separator appearance and authorized full validation, then requested retaining
passed checks and rerunning only failures. Release restore and solution builds
passed without warnings/errors. Writer passed 481/481. Runtime reached 668/669;
the remaining keyboard-geometry fixture now keeps keyboard cue mode active
through its asynchronous render checks, drains pending focus work and asserts
focus ownership. All 16 keyboard cases passed, retaining exact geometry checks.
Four older template assertions were aligned with the shared Backstage page host,
colored page-shadow switch, hover-suppression MultiTriggers and QAT visibility
condition; their focused rerun passed, and they passed in the later full run.

The complete visual project passed 5/5 with all 171 scenes rendered twice. Its
30-second aggregate deadline was too short for the measured 45-second matrix;
the deadline is now 60 seconds. No visual approvals or pixel tolerances changed.
The independent consumer exceeded its previous five-minute aggregate budget;
full runs now allow ten minutes and emit per-scope timings. Named focused scopes
retain their five-minute budget. Two continuation scopes in `Test-Focused.ps1`
(`AfterGalleryQuickAccess`, `AfterCrystalTint`) allow remaining coverage to run
without repeating the already-passed prefix.

Consumer assertion repairs reflect existing behavior: gallery reveal is checked
after a new popup selection rather than an unchanged reopen; native title-band
height allows one physical pixel of snapping while retaining the declared
caption-height assertions; groups remain available only in Customize QAT; its
matrix now expects 336 cases including Flat; popup overrides use `Popup.Border`
and dropdown hover assertions use `Control.DropDownHoverBorder`. All consumer
coverage completed through retained passing scopes, the two continuations and
final ColoredQat/QatBackdrop passes. These are assembled coverage and focused
repairs, not a clean single consumer aggregate or full-solution pass.

Normal Release packaging and package validation passed, including archive
metadata/layout and clean net8/net9 WPF consumption. Existing older package
artifacts were preserved by validating the current package pair in a separate
input feed. No runtime, Showcase or public API changes were needed for these
repairs. Physical mixed-monitor, native input/IME and designer acceptance remain
separate; current reported appearance acceptance is recorded only in the plan.

### 3.260 Stable lower QAT and contextual selection geometry — 2026-10-16

Flat's bordered dropdown/split templates made a lower QAT with plain buttons grow
when menu-style commands were added. Flat light/dark now reserve the existing
32-DIP QatExtenderMinHeight, matching Crystal's established approach. The minimum
leaves larger authored content and Touch targets free to grow. Proxy ownership,
bindings, command behavior, panel clips and shadows are unchanged.

A newly merged contextual header animates its render transform without changing
layout size. The shared tab marker could keep the first sampled entrance Y after
the header finished. RibbonTabControl now compares its selected header's geometry
on rendering ticks while loaded; changed geometry refreshes marker and connected
notch. Stable geometry does not replace the ordinary selection-glide clock.
Unloading removes the static rendering subscription. No fixed animation delay,
public API or Showcase-specific positioning is involved.

The independent consumer covers both repairs across three palettes, light/dark,
direction and density, including simulated Touch DPI, menu-style QAT additions/
removals, repeated merge and entrance/rest samples. Actual Showcase Chart Tools
captures verify the three pill themes. During full validation, a sequential
transition regression needed an event-based terminal wait rather than one fixed
single-transition interval; the consumer's old all-non-Crystal-zero minimum-height
assertion also needed Flat's intentional reserve. Full-run results, continuations,
visual approval decisions and native limits belong to
[the active gates](../../18-HOST-LAYOUT-TRANSITION-PLAN.md#post-review-geometry-repairs-and-full-validation--2026-10-17).

The full consumer's measured 20-minute limit expired during the final overflow
matrix; the future bound is 30 minutes. Explicit continuations retain completed
scopes rather than rerunning the large prefix. Sixteen Flat approvals were reviewed
for the intentional lower-row reserve, including state scenes and the message bar
behind File menus. Their menu paint/state and command scale did not change.
The two previously open Crystal QAT comparisons were left untouched.

### 3.265 Office menu, hover and transition polish — 2026-10-18

Office 2024 light/dark now use 6/5-DIP inner rim/outline corners; Flat inherits
those metrics. The existing rounded content clip shapes only the four outer
corners, leaving the navigation/page join square. Office 2007 through 2024 use
zero active-page border and margin, matching Crystal's existing shared-frame
policy while retaining the heading band and navigation separator.

Release acceptance on 2026-10-23 found that the Crystal application-menu consumer
still expected the preceding Office geometry during theme/scoped-token restoration.
Its check now retains Office2024/Flat's four-DIP inner clip and all Office palettes'
zero active-page border, while older square inner surfaces still require no clip.
The old assertions failed both after the viewport checks and at a fresh checkpoint;
the corrected menu scope passed in 6.2s. This was a test-only contract correction;
current aggregate results and limits belong to the
[release campaign](../../20-V1.1-ACCEPTANCE-AND-RELEASE-PLAN.md#a2-release-execution).

Glass preserves a palette's transparent tab hover rather than adding a wash to
2024's underline-only state. QAT and File washes remain independent. Office 2013
colors its reserved hover border with the hover fill, bringing its top edge up
to the selected outline without moving labels. Its dark and Glass edges follow
the same effective fill.

Backdrop-only ThemeManager notifications still refresh resources, QAT state and
selection geometry but skip Ribbon's ThemeSwitch opacity settle. An internal
notification flag is scoped and restored around each synchronous public Changed
event, including nested notifications; actual palette/accent changes keep motion.
No public API or native backdrop ownership changed.

Body snapshots now carry the sibling PART_ConnectNotch alongside opaque chrome.
An adorner otherwise draws the complete top border above the live notch. Keep
the cut outside fading command content, including transition holds and reversals.
The regression renders the body presentation separately so the header's matching
ConnectFoot cannot conceal a missing cut; it samples fractional animation frames.

The two new flicker regressions failed with their fixes temporarily removed.
Focused automated checks passed; current counts and native review limits are in
the [active theme plan](../../09-FUTURE-THEMES-PLAN.md#office-menu-hover-and-transition-polish).
Visual review inspected actual/diff and first/repeated captures before changing
seven existing approvals and adding 24 focused scenes. Tolerances are unchanged.
A fixed hover slot isolates vertical paint from disconnected text auto-sizing.
Include the eight Office 2007/2010 default DPI scenes when comparing the older
2013/2024 fixtures: omitting their font/DPI warm-up produced unrelated geometry
diffs that disappeared with that prefix; their approvals remain unchanged.

The follow-up heading gap was the separator's one-DIP highlight, outside the
page. HeaderBandJoin paints that strip with the header background and bottom
separator without changing HeaderBand's padding or page measurement. It follows
the heading's visibility so a headerless page reserves no extra row. Geometry
checks use the measured divider edges at fractional DPI and the menu's logical
coordinates in both directions; the host reflects the whole surface for RTL.

**Colored-caption fade follow-up — 2026-10-20.** The supplied recording shows
caption-color toggles in both dark and light 2024 Flat. They still entered the
ordinary ThemeSwitch path, dipping the entire RibbonTabControl to 85% opacity.
The internal notification hint now expresses whether to animate the ribbon.
Caption-color and backdrop-only changes opt out of that opacity settle while
retaining public Changed notifications, resource/QAT updates and selection-geometry
refresh. Actual theme, dark-palette and accent changes retain their motion.
No public API, host animation workaround or QAT relocation behavior changed.

Fourteen caption cases cover every theme in light/dark, including repeated on/off
switches. They fail with the old caption notification and pass with the correction;
the existing backdrop/no-fade and real-accent/fade check also passed. Clear the
preceding palette animation's retained WPF clock before checking caption changes:
a completed HoldEnd clock otherwise makes HasAnimatedProperties report an older
animation. The independent `CaptionMotion` scope passed 28 theme/light-dark/
Subtle-Expressive combinations and confirms that real accent changes still start
the fade. Normal Debug runtime net8/net9 and Showcase builds passed. The supplied
clip was sampled and inspected; live input review of the corrected build, native
Mica/Acrylic and mixed-monitor checks were not run. The full suite was not rerun.

### 3.266 Persistent Showcase application-menu choice — 2026-10-18

Showcase's ApplyTheme no longer assigns ApplicationMenuToggle.IsChecked. The
existing `2007 Menu` toggle and saved FileSurface preference alone select between
the application menu and Backstage, including Office 2007 and Crystal. The
existing selector handler still closes the old surface before changing ownership;
the modeless RTL lab follows the same explicit choice through the existing event.
Startup restoration, settings schema and factory Backstage default are unchanged.
This supersedes the conventional theme-driven live surface described in §3.71.
No runtime library or public API changed.

New selector regressions fail with the old automatic assignment and cover both
choices through all seven themes and light/dark mode. Serializer checks cover both
saved choices for every theme. Keep tests from writing real user preferences.
The existing Crystal comparison fixture now expects the accepted 2024 inner
rounding and borderless active page from §3.265 rather than the superseded square,
separately framed page. Current evidence and native review limits are in the
[active theme plan](../../09-FUTURE-THEMES-PLAN.md#persistent-application-menu-choice).

### 3.267 Showcase theme-preferred Backstage layouts — 2026-10-18

Showcase's ApplyTheme selects a preferred Backstage design and refreshes the
existing layout selector label before publishing its application-surface state.
Crystal uses CrystalSidebar; 2024/Flat use Modern; 2013/2019 use Classic;
2010 uses Classic2010; 2007 uses Classic2007. This is host policy rather than
ThemeManager or Backstage runtime behavior. The RTL lab receives the design
through the existing application-surface event.

The application-menu toggle remains independent, including while the preferred
Backstage is inactive behind it. Manual layout selection still works and survives
dark-mode changes until another theme selection. Startup restores the explicit
saved layout after applying the theme, preserving manual choices between runs.
No public API, runtime source, settings schema or new selector was required.

Seven mapping regressions fail before the change and pass afterward. Current
focused evidence and native limits are in the
[active theme plan](../../09-FUTURE-THEMES-PLAN.md#theme-preferred-backstage-layouts).

### 3.283 Office 2021 theme trial - 2026-11-29

`RibbonTheme.Office2021` appends enum value 7. Light and dark token overlays
inherit Office 2019 and keep its compact, square controls. The body override
removes the outer line and command-row inset while retaining a downward shadow.
Tabs and File use the shared underline template. The selected marker follows a
custom accent and uses a lighter mix on dark surfaces.

The existing title-bar option colors the caption row and caption QAT. The tab
row stays neutral. Showcase selects Classic Backstage with the Office 2021
palette, which has a light neutral page and an accent rail. Backstage instances
can still choose their own design. Writer and the XAML designer share the same
palette through their existing theme selectors.

The four Office 2021 snapshots use the disconnected theme fixture so font
rasterization is consistent between selected and full runs. All 199 scenes
passed. A realized RibbonWindow regression covers the actual caption, ribbon
body, selection marker and Classic Backstage rail in both palettes.

#### Ribbon shadow and message panel border

Office 2021 uses the regular Office 2024 shadow parameters. A clipped caster
paints below the tab/body and below-ribbon QAT rows. The same caster follows the
visible ribbon height when the body is minimized. The clip excludes the source
surface and the side and top halo. The Office 2021 body delegates shadow paint to
this layer so the expanded state has one ribbon shadow.

The message stack reserves a one-DIP top edge using the existing message border
brush. Reusing the stack border leaves the individual row borders and dismiss
behavior intact. The top edge also appears when a minimized ribbon has a lower
QAT, and disappears when the last message closes.

The lower QAT matches the ribbon fill in both palettes. It uses the group
separator color for a one-DIP top border in expanded and minimized layouts, with
the ribbon shadow defining its lower edge.

### 3.284 WPF Luna Blue Explorer surfaces and frame - 2026-12-26

The XP screenshots supersede the original gold command palette. The ribbon body
owns the warm horizontal gradient. Popup hosts resolve white content independently.
Separate brush keys share private gradient stops. Top-level StaticResource aliases
lost keys when the compiled dictionary loaded.

The selected tab has a thin orange top edge. Its bottom stop, connecting foot
and body notch still use the same warm color. Align the Luna tab panel to the
bottom of the strip so an optional taller Orb leaves space above the tabs.
The group outline is 1 DIP with 3-DIP corners. The launcher stays centered
beside the caption across scale changes.

The toolbar hover drawing is anchored to the bottom right with no stretch.
The right shadow is 2 DIPs wide and the bottom shadow is 3 DIPs deep.
Relative stops made the Cut command's shadow spread across its right side. Tests
compare edge pixels at 96, 120, 144 and 192 DPI. Pressed and open commands
use white labels on gray.
Checked toggles keep dark labels on white. Drop-down and split command labels
inherit through their content grid, so setting the inner button border's text
color alone misses them. Luna tests sample the rendered center and edges and
check label colors through press, release and popup transitions.

Collapsed groups keep their logical items while moving the presenter. Scope
Luna's white hover and light gray press brushes to the popup and those items
until the presenter returns. This keeps the opener warm and the pressed
labels readable on white. Popup resources alone miss direct items.

A minimized Luna ribbon gives the lower QAT a 1-DIP top border in the
same color as the tab divider. Expanding the ribbon returns that edge to
the body. The shared WPF popup uses the tab header bounds in ribbon
coordinates. The temporary body covers the lower QAT and any messages
without moving the document. Closing it reveals the same rows.

File keeps its green state brushes with 4-DIP top corners, a flat bottom and
inherited label typography. Message rows use a solid pale yellow. Dismissal
shares the window close brushes and compact dimensions while retaining the
message's own click handler and touch target. The larger vector caption glyphs
sit above an inner highlight and a shadow that reverses on press. Scrollbar
arrows and thumbs share a 1-DIP lower-right shadow inside a white outline.
Press or drag reverses the shadow. Transposing the face keeps the gradient
across the thumb and along the arrow axis without swapping the lit edges.
The grip turns with the thumb. The arrow glyph keeps its command direction.
Luna opts native ScrollViewer bars into the same template as RibbonScrollBar.
A 1-DIP gray border frames the white rail within the existing 18-DIP thickness.
The arrows take their square size from the rounded inner width or height.

Checkboxes and radio buttons use green marks inside light inset faces.
The combo arrow shares the scrollbar button's blue face and 1-DIP bevel.
Touch keeps a 44-DIP arrow target and reserves space for short values such
as a font size. ScreenTips and KeyTips use a light yellow background.

The dialog default and ordinary actions share a neutral face and a thin blue
outline. A 2-DIP inner rim uses the scrollbar blues on focus and orange on
hover. Pressing replaces that rim with a reversed 1-DIP bevel on a gray face.
Keep the rim separate from the content so the label stays put. OK retains
its Enter behavior independently of keyboard focus.

Message actions such as Enable Editing share this inset template with
Customize. Keep the message template key stable so a host can replace it
on one notice. The message retains its own padding, access-key handling,
command and touch target. File and Backstage buttons keep their band colors.

Luna keeps its system colors on the Options buttons and MDI captions when
the host changes the accent. The selection fill still follows the requested
accent. Thin focus outlines and contextual labels darken pale colors for
readability. An explicit tab foreground takes precedence. The Options and
customization windows share a blue caption and the same 26-DIP close face
as MDI children. Luna Options uses the Backstage navigation and content brushes
for its two panes and the original rail brush for the full-width button bar.
The host still paints the document.

The application menu banner follows the host title and icon. The menu meets
File with a flat top, rounds only the bottom and limits the banner to the
measured two-pane width. The menu dismisses on resize, so check long titles
after reopening it in the narrower window. Drop-down, split-button and gallery
captions and grouped section headings share the ribbon body's gradient stops
over white popup content. The active File pane overrides the shared header
brush with its pale blue surface. The File header and footer shade their
edges over 12 DIPs. Footer buttons, optional File
actions and the blue caption QAT share hover and pressed gradient stops
and border colors. Open and checked QAT commands keep the recessed blue
face and the chosen icon treatment. The neutral caption and lower QAT
retain Explorer button states. Selection uses the accent.

Luna Backstage shares Classic2010 navigation and overflow but covers the tabs.
The existing docked Back button occupies a square slot over the banner, with
a green File face and a vector arrow. A temporary blue layer covers the
normal caption and bevel, meeting the banner on the active or inactive
frame color. It follows Backstage opacity without changing preferences.
Restore the QAT slot at logical close so the title starts moving immediately.
The QAT and both upper corner tips fade back as the blue layer recedes.
Waiting for adorner removal made them pop in after the ribbon was visible.
A restored Luna frame supplies the lower edge. Showcase wraps its document samples and
scrolls the Home page in short windows. Luna STA tests exercise the surfaces
in a plain host and render Showcase separately.

Solid highlights reuse existing hover, press and selection triggers. The highlight
foreground follows the accent's linear luminance. Gallery labels with authored
colors can derive from `RibbonKit.Styles.GalleryText` to keep their idle colors.
A colored caption normally supplies QAT hover paint. Luna supplies toolbar paint
to the detached QAT instead and uses dark glyphs on its pale command faces.

`RibbonWindowFrameAppearance.Luna` reuses the restored border host and maximize
inset without the Aero layers. A uniform 4-DIP inset keeps all four edges
equal with a neutral title bar and the caption controls stationary when
coloring changes. A colored caption extends its background by the physical
frame inset so one gradient covers the top and both sides.
Its last stop matches the rail color. Only the client width gets the dark
lower bevel. Repainting the reserved rails above content prevents body
shadows from darkening them while keeping the adorner layer unclipped.
Pixel checks cover both caption joins and the full rails at 125% with
Backstage open. Caption faces and the message panel's Close button are
26-DIP squares. The standard 36-DIP caption includes the top frame and
rounds each 5-DIP outside gap separately. The icon, QAT, title and window
buttons share the extended caption bounds so toggling the frame keeps
them in place. Clip hit targets to the client opening to preserve resizing.
Without the frame the outer gap stays clickable through Close.
The buttons mirror in RTL and stay square in taller touch or custom title bars.

Paint the white rim underneath the inset face. A stroked border left a
hairline gap at fractional DPI. Use filled, pixel-aligned straight glyphs
and antialias the diagonal Close. Luna tests sample the rim and Maximize
sides at 100–200% after invalidating the cached layout for each DPI.

Four noninteractive 3-DIP curves round the restored client opening below a
colored caption or around the whole interior for a neutral caption. Maximizing removes both treatments.
The caption color is independent of the list accent. Showcase persists the
frame through its existing enum serializer. Luna-specific STA checks cover
the rendered controls, caption continuity, corner placement and
preference round trip. Native drag, Snap flyouts and real mixed-DPI transitions
remain manual checks.

#### XP-D preferences, designer and consumers

On 2026-12-28 the independent consumer reproduced a pale selection accent
replacing the blue caption in a scoped Luna window over dark Office. The
global and scoped accent builders already used the effective dark setting.
The ribbon's authored overrides still took the theme from the application.
`CreatePalette` now carries a private identity with the theme and effective
dark flag. Dynamic resource lookup refreshes the override dictionary and
native window mode when that palette changes. A palette limited to a ribbon
keeps its overrides inside that ribbon. Direct host resources still win.

Ribbon Editor maps Windows XP Luna Blue to preview value 8. Resetting the
preview restores the project palette while keeping authored accent and
caption properties. Showcase adds a vector thumbnail to the existing Windows
group. Writer suspends dark paint and Glass, retains the requested choices,
and allows its Luna frame, blue caption and host backdrop independently.
Only a new Luna picker selection defaults Writer to Classic 2010. Restoring
preferences honors a compatible saved Backstage layout.

Focused WPF checks cover two-window isolation, palette removal and replacement,
designer preview and reset, detached demos, gallery layout and Writer settings.
Two separate STA processes loaded the Debug Showcase assemblies and exchanged
appearance JSON. The second restored identical settings and switched back to
dark Office. This bypassed the user's settings file and startup I/O. The
deployed net472 designer assembly has no runtime reference. Interactive Visual
Studio and native backdrop acceptance remain separate checks.

#### XP-E1 and XP-E2 resource and layout checks

On 2026-12-28 the palette test checked the 487 distinct RibbonKit dynamic
resource keys used by shared XAML directly against the compiled Luna
dictionary. An explicit null is valid for the optional edge shadow. Two
open windows exercised every application theme with dark mode requested.
The scoped window retained Luna, its accent and a host focus brush. The
editor mapping check covers every runtime theme value and picker entry.

The Showcase Home test narrows the window from 1540 to 360 DIPs, scrolls
the tabs and groups, opens simplified overflow, then expands and restores
the classic layout. It checks both densities and reading directions.
Related cases cover merged contextual tabs, open group flyouts, QAT
placement, minimized content and gallery geometry.

Three shared WPF fixes came from these checks.

- Tab labels could show through the outside margin of a scroll arrow.
  The tab strip clips painting and hit testing to the area between active
  arrows without changing the measured viewport. The selected-tab notch
  follows the clip when an arrow finishes measuring.
- Layout animation lost the notch when the docked body acquired a wrapper
  for minimized mode. The vector snapshot now finds the visible notch in
  the tab control template during layout and density transitions.
- The Luna bevel shifted ordinary scrollbar glyphs by one pixel through
  layout rounding. Only beveled buttons now inset the glyph slot. Both
  Luna scrollbar previews were byte-identical before and after this change.
  Sixteen focused Office and Crystal scenes passed against existing approvals.

#### XP-E3 and XP-E4 accessibility and validation

On 2026-12-28 the File button failed the 3:1 keyboard outline check on
three of its six green stops in both reading directions. Luna File and
Back now measure the inset ring against the visible face. When the usual
focus brush falls below 3:1, the ring uses the light or dark focus brush
with the stronger minimum contrast across the opaque stops. Office
gradients keep their existing focus brush. The Back button still owns
the full hit area, tooltip, keyboard command and automation peer.

The shared scrollbar, bevel, message and Customize action styles now
follow WPF's dynamic high-contrast resource. A window-scoped test changes
the resource while the controls are open, then restores it. It checks
both scrollbar axes and the action templates without changing Windows
settings. Luna also runs the tab and Backstage automation cases in both
directions. The no-motion KeyTip case checks F10, the visible letter,
contrast and Escape. Selected controls and KeyTips require at least
4.5:1 text contrast in the tested palettes.

Two findings came from comparing the Office and Crystal captures with
the pre-Luna tree at `aae048e`.

- Nesting a grid inside the message button border shifted Office and
  Crystal labels and close glyphs by a pixel. The content and bevel now
  share the same outer bounds in separate layers. Six Luna captures,
  including all five action states, remained byte-identical.
- The 170-DIP Backstage fixture already showed only More on the earlier
  revision. Shell tests now capture the same top section of a 350-DIP
  host so they cover selection again. The four 2007 and 2010 light and
  dark references reflect the full-height gradients and visible second
  row. The runtime overflow behavior is unchanged.

**Focused checks.** Set `RIBBONKIT_PORTABILITY_SCOPE=Luna` for the
independent consumer's Office 2024 to Luna transition. It shares the
full suite's menu, input, option, gallery and File assertions. Run the
WPF runtime tests filtered to `Luna` for theme-specific iterations.
Clear the scope for normal release validation.

**Automated evidence.** The Release solution and Debug Showcase built
without warnings or errors. The focused Release rerun passed 202 tests,
including designer, automation, focus, popup and scrollbar cases. The
full visual suite and all 25 Writer appearance cases passed. The clean
package built for .NET 8 and 9. Its smoke test loaded Luna from the
package after collecting the existing resize measurements.
The focused independent consumer passed in Debug and Release. The
broader consumer run was stopped after keyboard navigation and all 144
simplified customization combinations passed, including Luna.

**Live checks.** Debug Showcase switched from dark Office 2024 to Luna,
reopened in Luna and restored dark Office 2024 on switch-back. The
Windows gallery entry, title color toggle, F10, File, Escape, maximize,
restore, Close and message dismissal worked. The original light Office
settings were restored. In Visual Studio 2026 the packaged Ribbon Editor
previewed Luna and restored the project default without editing XAML.

**Remaining validation.** Windows denied WPF clipboard access in three
native text-menu tests and aborted Writer twice after 323 passes.
The full runs are not recorded as passing. Synthetic DPI, window-local
high contrast and disabled animations do not establish physical monitor
transitions or acceptance with Windows accessibility settings enabled.
User acceptance remains separate.
