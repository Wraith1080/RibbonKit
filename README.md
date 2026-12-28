# RibbonKit

An MIT-licensed, Office Fluent UI-style **WPF ribbon library** for
`net8.0-windows` and `net9.0-windows`.

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Version](https://img.shields.io/badge/version-v1.2.0-blue)](RELEASE_NOTES.md)

[Getting started](#getting-started) · [Features](#feature-status) ·
[Theming](#theming--rendering) · [Design tools](#developer-experience) ·
[Documentation](#documentation) · [Roadmap](#post-v1-roadmap)

![Showcase in Office 2024 with adaptive groups, gallery and QAT overflow](docs/images/theme-2024.png)

RibbonKit uses lookless controls, WPF commands/binding and one shared template set
for the Office, Crystal and Luna palettes. Vector chrome remains sharp when the host enables
per-monitor DPI awareness. Applications own their command icons and document model.

## Release packages

The [v1.2.0 GitHub release](https://github.com/Wraith1080/RibbonKit/releases/tag/v1.2.0) groups two independently versioned packages.

| UI framework | NuGet package | Windows targets | Visual Studio support |
| --- | --- | --- | --- |
| WPF | `RibbonKit.1.2.0.nupkg` | .NET 8 and 9 | XAML designer and Ribbon Editor |
| [WinForms](winforms/README.md) | `RibbonKit.WinForms.1.0.0.nupkg` | .NET 10 | Native designer, Ribbon Editor and Merge Source Editor |

Choose the package for your application. Each has a matching `.snupkg` for debugging.
Windows XP Luna Blue is a WPF theme. Both projects support optional .NET 11 source builds.

NuGet.org publication is not planned. See the [1.2 release notes](RELEASE_NOTES.md), [1.1 history](RELEASE_NOTES.md#ribbonkit-v110) and
the preserved [1.0 release record](RELEASE_NOTES.md#ribbonkit-v100), plus
[current progress](04-DESIGN-NOTES.md#5-current-state--next-steps) for dated acceptance limits.

## Feature status

### Structure & layout

- Ribbon, tabs, groups, dialog launchers and adaptive large → medium → small → collapsed sizing.
- A single click on a minimized tab opens its temporary body. Double-click,
  the chevron or Ctrl+F1 changes the persistent minimized state.
- Set `RibbonTab.ContextualPlacement` to Original, First, Last or Custom.
  Custom uses `ContextualIndex` to position the tab in the presented order.
- Tab/group horizontal scrolling and optional `RibbonWindow` title/QAT/contextual integration.
- Arbitrary WPF group content, with optional `IRibbonSizeAware` participation.
- Opt-in Compact/Touch density, shared by ribbon controls, menus, galleries, QAT and File navigation.
- Opt-in simplified single-row ribbon with application-selected commands, priority-based overflow and native group flyouts.

### Controls

- `RibbonButton`, toggle, split and dropdown commands in adaptive sizes; button stacks.
- `RibbonMenu`/`RibbonMenuItem`, editable/read-only `RibbonComboBox` and `RibbonTextBox`,
  `RibbonCheckBox`, `RibbonRadioButton` and `RibbonGroupSeparator`.
- `InRibbonGallery`, resizable gallery popups, grouping/filtering and live-preview events.
- Checkboxes and radio buttons accept `Icon` and `LargeIcon`. Set
  `RibbonSplitButton.CheckOnClick` to toggle `IsChecked` from the primary
  button while keeping the dropdown action independent.
- ScreenTips with title/body/image/F1 help and chained KeyTips.
- `RibbonScrollBar` preserves native range behavior. Its button, thumb and rail corner
  properties also style native scrollbars created by a `ScrollViewer`.

### Application-level

- File tab or Office 2007 orb, two-pane application menu, and Backstage with Modern,
  Classic, Classic2010, Glass2007, Classic2007, CrystalSidebar and CrystalFloating designs.
- Backstage rails support `NavigationWidth="Auto"` or an explicit width in DIPs.
  `NavigationItemLayout="IconAboveText"` opts into square tiles and
  `BackstageTabItem.NavigationLayout` overrides the presentation for one entry.
  The rail returns to rows when space is tight and puts additional pages and
  commands under **More…**. Crystal Floating uses its horizontal navigation.
- Repeatable message bars with actions/dismissal; Backstage page/footer/recent patterns.
- Three QAT placements, overflow and source-linked button, toggle, checkbox, radio, split, dropdown, combo, gallery and group commands.
- Colored-surface QAT icons support original artwork, foreground or white tint, color with glow, and adaptive vector colors.
- Contextual tabs, tab/group merging and modal-tab lifetimes.
- Ribbon/QAT customization with JSON Import/Export/Reset and application-controlled storage.

![Backstage with Windows material](docs/images/backstage-mica.png)

The QAT below the ribbon uses the full available row width, with extra commands in
its overflow menu. `Ribbon.QuickAccessMaxWidth` caps only the title-bar and tab-row placements.

For colored QAT surfaces, `Ribbon.QuickAccessIconAppearance` defaults to
`RibbonQuickAccessIconAppearance.WhiteOverlay`. Select `Original` to display the
supplied artwork as authored, `ForegroundTint` to tint its silhouette with the
toolbar foreground, `ColorWithGlow` to add a small white halo to the supplied
artwork, or `AdaptiveColor` to adjust
solid vector fills/strokes for contrast while retaining internal details and
colored accents where possible. Adaptive drawings are cached, preserve geometry
and existing transparency, and leave unsupported artwork (including bitmaps and
gradient fills) unchanged. Parts that would be recolored black instead become
partially transparent openings at 25% of their original opacity. This is a color
heuristic, not semantic icon recognition.
Neutral surfaces and overflow menus keep their normal icons. The glow effect is
customizable through `RibbonKit.Effects.Qat.IconGlow`; applications own selection
and persistence. Showcase demonstrates all five choices under **View → Accent**.

### Input & accessibility

Keyboard arrows/Tab/F6, Alt chains, UIA peers, localized built-in strings and RTL
surfaces have recorded verification. Showcase's Localization/RTL lab exercises
provider refresh, mirroring, popup edges and customization. Application-authored
labels remain the application's responsibility. A complete Windows contrast-theme
mode is **not supported**; gallery/scrollbar system-color fallbacks are narrower.

QAT commands and overflow rows expose their controls' UI Automation patterns and
live names/enabled state. UI Automation Toggle actions on ribbon toggle buttons,
checkboxes and their copies use the established state/Click/Command path, retaining
source bindings, command parameters and targets.

The selected tab exposes Simplified mode's visible command toolbar to UI Automation,
using the existing command providers. Switching back to Classic restores its group tree.
Collapsed-group openers take their accessible names from group headers. The minimize
chevron exposes a named Toggle action that follows the existing click/policy path.

Backstage exposes a named navigation Group and an active-page Pane containing the
page's native WPF controls and automation patterns. The pane takes the selected
page's accessible name; page selection, content bindings and layout are preserved.
`RibbonString.BackstageNavigation` localizes the navigation group's name.

Ribbon actions use a solid theme-colored keyboard-focus outline. The ribbon container
is excluded from the tab order. Application-menu commands and dropdown rows have one
Tab stop; split rows expose their command and arrow separately. Enter or Space invokes
the focused action, and keyboard navigation updates the corresponding menu pane.
The Tab sequence follows ribbon headers and commands before a QAT placed below the
ribbon. Dropdown and split menus focus their items on opening, support cyclic Tab
and arrow navigation, and return focus to their opener on keyboard dismissal.
Application-menu arrows move between navigation rows, split targets and pane
commands, mirrored in RTL. Backstage cycles through navigation, page commands and
the return button; action entries such as Options and Exit accept focus without
changing the selected page.
Entering the ribbon from document content starts at File when present. QAT commands
that have moved into overflow are excluded from keyboard navigation until they
return to the strip. Opening Backstage focuses its active navigation item, falling
back to the first available item when needed. Its navigation and return actions
use one shared focus outline.
The outline follows animated surfaces during movement. Collapsed-group flyouts
focus their commands on opening, cycle through Tab and arrow navigation, and
return focus to their opener on keyboard dismissal.
Focus outlines follow the visible template border's position and corner shape,
including inset margins, RTL and render transforms. Circular Back buttons and
application orbs use rings that follow their visible discs.
Accent-filled Backstage rails and ribbon headers use a contrasting light or dark
outline when the usual accent outline would blend into the surface. The outline
refreshes when the palette or title-bar coloring changes while focus is retained.

### Touch density

Set `Density="Touch"` on a `Ribbon`, or switch it at runtime:

```csharp
ribbon.Density = RibbonDensity.Touch;
// Return to the standard geometry.
ribbon.Density = RibbonDensity.Compact;
```

Compact is the default. Touch enlarges command targets, vector icons and spacing,
fits the body to its command stacks, and gives galleries a single popup opener
beside tiles that fill the strip. File navigation uses larger targets while keeping
its normal text size. Theme selection stays
independent of density. Detached QAT hosts, popups and Backstage follow the owning
ribbon; changing density refreshes adaptive group measurements. Menu and gallery
scroll viewers support native vertical touch panning.

Live density changes use a vector accordion presentation after the final adaptive layout; ribbon height
and window caption geometry update immediately. `RibbonAnimationAction.DensityChange`
follows the global None/Subtle/Expressive level and reduced-motion policy, and can
be overridden with `RibbonAnimation.SetActionLevel`. Subtle uses 130 ms; Expressive
uses 182 ms, matching the group-expansion cadence and easing. The card edge reveals/contracts, columns move between their committed
slots, and the lower QAT follows the height change. Text and icons keep their natural
scale. A persistent anchored popup settles immediately. Initial density, including preferences restored during
`Loaded` before the first render, appears immediately.

In **Edit Ribbon**, select the ribbon root and choose **Accent color** or
**Auto**. Enable **Color title bar** to follow that accent in a `RibbonWindow`.
The same settings can be authored in XAML.

```xml
<rk:Ribbon AccentColor="#007070" IsTitleBarAccented="True" />
```

These overrides apply to the containing `RibbonWindow` or just the ribbon
when hosted elsewhere. The application theme remains available to other
windows. Clearing `AccentColor` follows the theme or application accent.
With `IsTitleBarAccented` off, the application title-bar setting applies.

The ribbon root also offers **Tab content animation**
(`SlideDown` by default, or `Fade`), **QAT icon appearance** and feature
permissions. On supported items, **Accessible name** and **Accessible description**
edit WPF's `AutomationProperties.Name` and `AutomationProperties.HelpText`.
See the [designer guide](src/RibbonKit.Design/SETUP-DESIGNTOOLS.md) for the
editing and verification steps.

Classic/Simplified changes use the same presentation through
`RibbonAnimationAction.LayoutModeChange`. With the default SlideDown setting,
Simplified tab content settles downward
over 120 ms in Subtle (160 ms Expressive), with a short 6/8-DIP slide using the existing `TabSwitch` override;
classic tabs retain their 130 ms timing. Keyboard/mouse input settles an active
layout presentation immediately. Mode changes close ribbon-owned group, command
and QAT flyouts after the current click finishes; ordinary toggles retain their
stay-open behavior. Simplified commands are prepared during the incoming row's
first measure, so an animation-free switch can show the commands in its first
render. For motion details and acceptance, see the
[simplified-ribbon plan](docs/15-SIMPLIFIED-RIBBON-PLAN.md#s5-motion-trial--2026-10-13).

### Synchronizing application content

`Ribbon.LayoutTransitionPreparing`, `LayoutTransitionStarting` and
`LayoutTransitionEnded` let an application animate its own content alongside
Classic/Simplified, Compact/Touch and QAT placement changes. RibbonKit animates
the QAT in both directions between TitleBar/BelowRibbon and TabRow/BelowRibbon
without application handlers. Real layout and command ownership commit once;
temporary inert drawings move while text/icons keep their natural size.

```csharp
// contentAnimator is application code; the Showcase main window and RTL Lab
// demonstrate an animator without making RibbonWindow own application content.
ribbon.LayoutTransitionPreparing += (_, e) =>
    contentAnimator.Hold(e.TransitionId, e.CoordinateRoot);
ribbon.LayoutTransitionStarting += (_, e) =>
    contentAnimator.Start(e.TransitionId, e.BoundaryMotion);
ribbon.LayoutTransitionEnded += (_, e) =>
    contentAnimator.Release(e.TransitionId, e.Outcome);
```

Starting supplies committed geometry and read-only eased Progress driven by
RibbonKit's shared clock. Bind render-only drawing, translation or clipping to
that source; do not animate layout properties or start an independent timer.
Preparing has no final geometry. Every prepared identity ends once, including
work superseded or skipped before Starting; cleanup must use TransitionId.
Handlers cannot defer or complete RibbonKit's transition. Bounds use the explicit
CoordinateRoot's local DIPs and distinguish occupied space from shadow paint.
Global/per-action/reduced-motion policy applies. Unsafe custom/native capture
snaps, while composed interruptions use short departure/arrival. Applications
without an animator take their final content layout immediately. See the
[host transition contract and acceptance](docs/18-HOST-LAYOUT-TRANSITION-PLAN.md).

`Ribbon.Density` is also an inherited attached property: use
`Ribbon.SetDensity(scope, RibbonDensity.Touch)` for standalone ribbon controls or
detached host content. Local overrides follow WPF precedence; `ClearValue` on
`Ribbon.DensityProperty` restores inheritance. Custom templates can consume the
setting and matching `RibbonKit.Metrics.Touch.*` theme keys. Application/window
resources can override touch metrics consistently across detached surfaces.

Hosts own the selector and persistence. Showcase offers **View → Touch/Mouse Mode**
with Mouse (Compact) and Touch choices, and saves the choice with appearance
preferences; customization import/reset does not change
density. Application-authored fixed-size content and native window/document UI
remain host-owned. See the [touch plan](docs/14-TOUCH-DENSITY-PLAN.md#verification-and-acceptance)
for automated evidence and pending native touch, visual and DPI acceptance.

### Feature availability and user permissions

Ribbon policy properties default to true and support authored XAML and bindings.
`IsSimplifiedRibbonEnabled="False"` enforces Classic while retaining the requested
layout/binding and saved profiles for re-enable.

`CanUserCustomizeRibbon`, `CanUserCustomizeQuickAccess`,
`CanUserRepositionQuickAccess`, `CanUserToggleQuickAccessVisibility`,
`CanUserMinimizeRibbon`, `CanUserChangeLayoutMode` and `CanUserChangeDensity`
control user actions independently. They preserve application configuration and
startup restoration. For example, set QAT placement to BelowRibbon and disable
`CanUserRepositionQuickAccess` to keep user-facing placement fixed. Disabling
minimization permission does not force an application-minimized Ribbon open.

Built-in menus/pages enforce these permissions, including user imports/resets;
host-owned layout/density selectors bind their availability to the corresponding
properties. Serializer `Apply` remains an application restoration API. Policy is
not saved in customization JSON. See the [contract and current verification](docs/16-RIBBON-FEATURE-AVAILABILITY-PLAN.md).

### Simplified ribbon

Set `Ribbon.LayoutMode="Simplified"` and mark the commands to show in its single
row. Classic is the default; Compact/Touch density applies to either layout.

```xml
<rk:Ribbon LayoutMode="Simplified">
    <rk:RibbonTab Header="Home">
        <rk:RibbonGroup Header="Clipboard">
            <rk:RibbonButton Header="Paste"
                             rk:Ribbon.SimplifiedPlacement="Inline"
                             rk:Ribbon.SimplifiedPriority="100" />
            <rk:RibbonButton Header="Paste Special" />
        </rk:RibbonGroup>
    </rk:RibbonTab>
</rk:Ribbon>
```

Higher priorities stay inline longer when space runs out; ties overflow from the
end. Set `Ribbon.SimplifiedSize="Small"` for an icon-only inline command (supply an
icon); Small action/toggle buttons have square targets, and the default Medium
size includes its label. Changing the property updates
the existing copy, and overflow entries keep their labels. Commands retain their
original tab/group ordering. **More Ribbon Commands**
offers displaced inline commands and each group's original full-content flyout,
so editors, arbitrary content and dialog launchers remain accessible. Inline
buttons/toggles/splits/dropdowns retain source state and actions. Combo boxes in
their original authored tab/group stay combo editors, including editable text,
current values and configured input widths. They keep their normal field
presentation at either command size. QAT, custom-tab/group and overflow copies
remain dropdown menus; galleries also retain their dropdown presentation.
The original full-group flyout remains available.

QAT and simplified overflow use menu-sized rows (32 DIP minimum height, 44 in
Touch, and 200 DIP minimum width). Dropdown, split, combo, gallery and group
entries have a trailing submenu arrow and open beside their row. Placement uses
the current monitor's work area, flips sides near an edge, and falls back to the
overlaid dropdown when neither side fits. RTL mirrors the preferred side and
arrow. Native menu and combo choices share the row minimums.

Showcase offers **View → Simplified Ribbon** and the shared ribbon context menu
offers the same switch. Its choice is saved with host-owned appearance preferences.
Home demonstrates Small Bold/Italic/Underline commands and a Styles gallery using
the existing QAT dropdown behavior.
Only the active layout's **Customize Ribbon** page is shown; both modes use the
same page title and context-menu label. QAT customization remains available in
either mode. Add `RibbonSimplifiedCustomizePage` to a
`RibbonOptionsDialog` with its `Ribbon` property pointing at the owning ribbon.
The host adds both `RibbonCustomizePage` and `RibbonSimplifiedCustomizePage` to
its dialog and handles both ribbon customization request events. On a request,
select the editor matching `Ribbon.LayoutMode`; the shared dialog handles page
eligibility and later mode changes. Capture the factory layout before restoring
saved customization and pass it as `ResetLayout` to both editors. RTL Lab and
Writer demonstrate this integration; MDI demonstrates command defaults only.
Each column has an independent full-width tab selector: the left filters source
commands, including an All Tabs choice, and the right chooses the destination.
The selected list has selectable group headers, including empty groups as Add
targets. Drag commands to reorder them, or use Move Up/Down. Ordering can cross
groups; repeated headers preserve contiguous group sections. Add/Remove retain
source/group identity and shared command membership.
Select a custom-group header and use the middle Remove button to delete the group;
use Edit → Remove tab for the selected custom tab. Authored structures are protected.
These deletions remain drafts until Apply/OK and update the shared structure in
both Classic and Simplified, including their customization pages and saved layout.
Group flyouts and arbitrary editors are access surfaces rather than pinnable commands.

The page edits a draft. Its Apply button and `ApplyChanges()` commit it;
`CancelChanges()` discards uncommitted edits. `RibbonOptionsDialog` commits on OK,
discards drafts on Cancel/close, hides the inactive customization page by mode,
and selects the newly eligible counterpart when the mode changes. Apply followed
by Cancel keeps the already applied choices. The QAT/classic pages retain their
existing live-edit contract.
Hosts with their own dialog-wide rollback must advance their saved ribbon
checkpoint on `SimplifiedCustomizationChanged`, so a later Cancel retains a
simplified Apply. Keep that checkpoint independent of unapplied appearance
previews. Writer demonstrates this alongside pin/remove persistence outside
the dialog.

In Simplified mode, a command's context menu offers Pin/Remove and **Customize
the Ribbon**. Hosts open their simplified options surface on
`Ribbon.SimplifiedCustomizeRequested` and save on
`Ribbon.SimplifiedCustomizationChanged`. The equivalent programmatic actions are
`PinToSimplifiedRibbon(source)` and `RemoveFromSimplifiedRibbon(source)`; copies
resolve to the original command and retain their target group. Both actions return false for unsupported,
transient or duplicate requests.

`RibbonCustomizationSerializer` stores simplified order/labels in a separate
optional `Simplified` section with version 2, recording source, target group and
size. Version 1 loads by inferring the first eligible group. Assign explicit,
stable `Ribbon.CommandId` values to customizable tabs, groups and commands for
restart persistence. New custom tabs/groups receive generated IDs. Built-in
groups without IDs retain source-only fallback; commands without IDs work in
the current session. Missing sources/groups are skipped, duplicate source/group
pairs use the first eligible entry, and contextual,
modal and merged contributions are excluded. Old classic-only JSON preserves
current simplified choices; malformed sections leave the layout unchanged.
Reset This Tab and Reset All Tabs restore app-authored placement/size choices
and preserve shared custom structure, membership and QAT. Layout mode remains a
host-owned appearance preference. See the
[simplified ribbon plan](docs/15-SIMPLIFIED-RIBBON-PLAN.md#customize-simplified-ribbon)
for acceptance and remaining full/native checks.

The **New** menu creates a tab with one custom group, or inserts a group after the
selected group. **Edit** offers Rename Tab/Group and, for a selected command, the
checkable **Show item label** choice. Custom groups reuse the full name/icon/layout
dialog and start with a neutral vector icon and Stacked layout. Creation, naming,
icons, layouts and membership stay in the draft until Apply/OK; Cancel leaves no new structure
behind. Custom groups accept commands from other tabs; built-in groups retain
their original command membership. Tabs/groups and custom-group membership
appear in both layouts, while simplified order/labels remain separate. Removing
a simplified selection leaves its shared custom-group command available through
the group's flyout. See the plan's
[structure editor](docs/15-SIMPLIFIED-RIBBON-PLAN.md#custom-tab-and-group-editor).

For a custom destination tab, **Edit → Move tab…** chooses Before/After another
eligible tab. New draft tabs and existing custom tabs use the same operation;
Apply/OK commits shared tab order, and Cancel discards the move. Contextual, modal
and merged tabs stay outside the target list. Tab moves preserve command order,
labels and shared group membership.

The source selector lists authored tabs, All Tabs, and **Commands not in the
ribbon** for retained QAT-only declarations. Custom tabs/groups are destination
structure, independent of the available-command catalog. Normal customization
additions start with hidden simplified labels; existing selections and group
layouts remain intact.

Below the left list are **Reset** and icon-only **Import/Export**; below the right
list are **New**, **Edit** and **Apply**. Each side wraps independently at narrow widths.
Supply the optional `ResetLayout` property with a startup capture made before
loading saved customization to enable Reset QAT and Reset All Customizations.
QAT reset preserves live tab/group objects and session-only simplified choices;
full reset restores the complete supplied customization baseline. Both remain
drafts until Apply/OK.

Import validates the existing customization JSON format into a detached draft.
Export includes the current draft without applying it. Cancel discards pending
imports and resets; an earlier Apply stays committed. The file contains shared/
classic structure, simplified profiles and QAT, while appearance stays host-owned.
Later live edits on another customization page supersede an older pending import
or reset of that scope. See the [editor redesign](docs/15-SIMPLIFIED-RIBBON-PLAN.md#s4-editor-redesign--authorized-2026-10-13)
for implementation and verification details.

### Dropdown headings and descriptive rows

`RibbonDropDownButton.DropDownHeader` adds a noninteractive heading above the
scrollable popup items. `RibbonSplitButton` inherits it, and QAT proxies follow
the source heading. `InRibbonGallery.DropDownHeader` adds the same heading above
the expanded gallery's tiles, outside their scroll viewport, without changing
the collapsed strip. Null or empty keeps the original popup layout. The heading
uses the shared theme's `RibbonKit.Brushes.ApplicationMenu.HeaderBackground` and
`RibbonKit.Brushes.ApplicationMenu.Foreground`, including scoped resource overrides.
This keeps light heading text on the dark Office2007/2010 header fills while
their pale gallery tiles retain the normal dark text.
`RibbonKit.Metrics.DropDownHeaderCornerRadius` rounds all four heading
corners: 3 DIP for Office2007/2010, 6 for Office2024 and 8 for Crystal; the other
Office themes remain square. Dark palettes inherit the same geometry.

For multiple gallery sections, bind `InRibbonGallery.ItemsSource` to a grouped
WPF collection view (for example, `CollectionViewSource.GroupDescriptions` with
`PropertyGroupDescription`). The shared template shows each group name above
its wrapped tiles in the popup and hides those headings in the collapsed strip.
One native scrollbar serves the complete set of section headings and tiles;
the section headings scroll with their items. The optional overall
`DropDownHeader` stays fixed above that viewport. Shared
`RibbonKit.Metrics.GallerySectionPadding` adds four DIP above and below each
section's tiles. A gallery with a single caption uses the same space above and
below its tile viewport. The collapsed strip keeps its original row spacing.
Consumer-provided `GroupStyle` takes precedence. `InRibbonGallery.PopupWidth`
sets the expanded card width independently of the strip; its default `NaN`
retains automatic sizing and wrapping at the strip width. Showcase's Theme
gallery uses a 440-DIP popup for Modern, Office Modern and Office Legacy,
with one row of tiles per section. The native expanded card starts at the gallery's
top-left corner in LTR and top-right corner in RTL, including its side buttons;
WPF keeps the popup inside the available screen area. Dismissing without changing
the selection keeps the viewed strip row; a different selection reveals its row.
Set `IsSynchronizedWithCurrentItem="False"`
when the application owns selection independently of the collection view's
current item. Dropdown and split buttons retain a single `DropDownHeader`;
multiple sections can be composed inside their popup content.

`RibbonMenuItem.Description` adds wrapped explanatory text below an emphasized
label and supplies the default UI Automation help text. `LargeIcon` takes
precedence over `Icon`, using 32 DIP in Compact and the theme's large-icon metric
in Touch. Leaving these properties unset retains ordinary menu-row geometry.

```xml
<rk:RibbonDropDownButton Header="Touch/Mouse Mode"
                       DropDownHeader="Optimize spacing between commands">
    <rk:RibbonMenuItem Header="Mouse"
                       Description="Standard ribbon and commands."
                       LargeIcon="{StaticResource MouseIcon}"
                       Command="{Binding MouseModeCommand}" />
    <rk:RibbonMenuItem Header="Touch"
                       Description="More space between commands."
                       LargeIcon="{StaticResource TouchIcon}"
                       Command="{Binding TouchModeCommand}" />
</rk:RibbonDropDownButton>
```

Applications provide the icons, commands and chosen-mode state; the menu item's
existing `Background` can reflect that choice through bindings or style triggers.
The heading and row presentation are shared RibbonKit behavior and require no
Showcase resources or helpers.

### Hiding and restoring QAT

The QAT context menu offers **Hide Quick Access Toolbar**. Right-click a ribbon
tab or empty ribbon area and choose **Show Quick Access Toolbar** to restore it.
Hiding preserves commands, their order and placement; adding a command to QAT
shows it again. The customization page keeps its existing layout.

`Ribbon.IsQuickAccessVisible` defaults to true and supports binding. The
customization serializer saves visibility with the layout; older files leave
the current visibility preference intact. Hosts that save changes immediately
should observe this property alongside `QuickAccessPosition` and QAT collection
changes. Storage remains application-controlled.

### Commands declared only in QAT

Buttons, toggles, dropdowns, split buttons, combo boxes and galleries declared directly in
`Ribbon.QuickAccessItems` appear in both customization pages' available-command
lists, even after removal from QAT. They can be re-added to QAT or copied into a
custom ribbon group. RibbonKit retains these command sources for the ribbon's
lifetime and keeps parentless sources in its logical tree so inherited bindings,
resources and routed commands remain connected after removal. Local data-context
overrides still take precedence. Generated proxies and transient merge commands
do not enter this catalog.

Declare the application's default QAT items before applying saved customization,
and assign each a stable `Ribbon.CommandId` (for example `cmd.undo`). Removed
commands then remain available after restart, custom-group copies resolve to the
new application's source, and Reset restores the original QAT items. Untagged
QAT-only commands remain available in the current instance but are not persisted.
Combo boxes and galleries are displayed as dropdown copies, including after Reset.

### Combo boxes in QAT

`RibbonComboBox.Icon` supplies the optional image for its QAT button and custom
ribbon-group copies. Add the combo through either customization page, right-click
its non-editing surface, or call `Ribbon.AddToQuickAccess(combo)`. The QAT dropdown
lists the source combo's choices, marks the selected choice and updates the
original selection, bindings and `SelectionChanged` handlers. This also works
when the source tab is inactive and when the QAT button is in overflow.
Opening focuses the current enabled choice; hovering moves the active focus
without selecting it. Click, Enter or Space commits the choice.

```xml
<rk:RibbonComboBox Header="Font size"
                   Icon="{StaticResource FontSizeIcon}"
                   rk:Ribbon.CommandId="command.font.size"
                   ItemsSource="{Binding FontSizes}"
                   SelectedItem="{Binding FontSize, Mode=TwoWay}" />
```

The chooser follows `DisplayMemberPath`, `ItemTemplate`, `ItemTemplateSelector`,
`ItemStringFormat` and `MaxDropDownHeight`; directly authored `ComboBoxItem`
presentation overrides take precedence. Use data and templates for rich choice
presentation. Directly authored visual elements are represented by their text
or accessible name, so each original item keeps its parent. Editable combos also
offer their existing choices in QAT; typing and the text-editing context menu
remain on the original input. Assign a stable command ID for saved customization.

Use WPF collection-view `GroupDescriptions` to organize combo choices into named
sections. RibbonKit supplies themed, nonselectable headings and uniform vertical
spacing: one DIP above and below each row, without extra space at the outer edges.
Native, QAT, Simplified and
custom-group combo dropdowns retain the grouping and source selection. Authored
`GroupStyle` values take precedence. Showcase's Font combo demonstrates
**Common fonts** and **Other fonts**.

```csharp
var view = new ListCollectionView(fontChoices);
view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(FontChoice.Section)));
fontCombo.ItemsSource = view;
fontCombo.DisplayMemberPath = nameof(FontChoice.Name);
```

Editable `RibbonComboBox` and `RibbonTextBox` use the current theme for their native
text-editing menus, including shortcut labels and Touch spacing. Authored
`ContextMenu` values keep precedence; an explicit `ContextMenu="{x:Null}"` on the
text editor disables its menu.

### Galleries in QAT

`RibbonGallery.Header` and `Icon` provide the customization caption and optional
dropdown image, including on `InRibbonGallery`. Add a gallery through either
customization page, its ribbon context menu, or `Ribbon.AddToQuickAccess(gallery)`.
Custom ribbon groups use the same dropdown representation.

```xml
<rk:InRibbonGallery Header="Styles" Icon="{StaticResource StylesIcon}"
                    ScreenTipTitle="Styles" ScreenTipText="Choose a text style."
                    rk:Ribbon.CommandId="command.styles" PopupWidth="320"
                    ItemsSource="{Binding Styles}"
                    ItemTemplate="{StaticResource StylePreviewTemplate}"
                    SelectedItem="{Binding SelectedStyle, Mode=TwoWay}" />
```

The popup retains the original rich tiles, native groups and `GroupStyle`, item
templates, selection bindings, `SelectionChanged`, `ItemPreview` and
`ItemPreviewCancelled` handlers. `InRibbonGallery.DropDownHeader` and `PopupWidth`
also apply to its copies. It works from inactive tabs and QAT overflow, across
all three placements. Arrows navigate tiles; Enter/Space picks and closes; Escape
closes. Mouse picks close after release, and closing cancels an active preview.

`RibbonGallery.ScreenTipTitle` and `ScreenTipText` create the shared rich tooltip
for either gallery type. QAT, overflow and custom-group copies follow both values
as they change; a copy falls back to `Header` when the tip title is null. Individual
tiles retain their own tooltips. Gallery choices use keyboard navigation rather
than individual KeyTip badges.

The source gallery keeps its items and ownership. Its existing items presenter
temporarily moves into the copy's separate popup viewport and returns on close,
removal or template replacement. A temporary vector preview keeps the visible
ribbon strip painted while the copy is open; closing restores the live strip
at its viewed row when selection is unchanged, or reveals a different selected
tile. The preview stays outside the scrolling surface until return layout and
focus settle. One copy can display a source gallery at a time;
opening another copy or the source's native flyout closes the previous copy.
Custom gallery templates must keep their items presenter inside a `ScrollViewer`.
The shared `InRibbonGallery` template also has a noninteractive
`PART_StripPreviewHost` decorator beside its viewport for this frozen strip view.

### Groups in QAT

Right-click a group caption, use **Customize QAT**, or call
`Ribbon.AddToQuickAccess(group)` to add its compact dropdown button. Group entries
appear only in Customize QAT; individual commands remain available in both
customization pages. Supply `RibbonGroup.Icon` for the QAT image and a stable
`Ribbon.CommandId` for saved customization.

The source group stays collapsed while it belongs to QAT. Its ribbon slot uses
the normal collapsed width, and opening or dismissing either opener leaves that
layout stable. Removing it from QAT releases the collapse and lets current
adaptive sizing choose its size, including remaining collapsed in a narrow window.
Hiding QAT preserves its membership and the source group's collapsed state.

The QAT button opens the group's existing full-content flyout at its own anchor,
including from an inactive tab or overflow. Native commands, editors, galleries,
resources and bindings retain their source ownership. KeyTips descend into the
flyout's controls; arrows, Home/End, nested Escape and UI Automation use the native
controls. Collapse and removal animate only the committed visible layout through
the existing dropdown motion policy, honoring global and reduced-motion settings.
Toggle, checkbox and radio options keep a collapsed group flyout open for further
changes; ordinary command buttons close it after invocation.

While a QAT popup is open, ribbon hover effects and ScreenTips are suppressed.
QAT and popup controls remain interactive, and outside presses dismiss the popup
without consuming the clicked ribbon command or File button's input.

### Theming & rendering

Choose **View > Theme > Windows > Luna Blue** in Showcase or call
`ThemeManager.Apply(Application.Current, RibbonTheme.WindowsXpLunaBlue)` for the
warm gray Explorer toolbar and dimensional green File button. A narrow orange
edge marks the selected tab. Checkboxes and radio buttons use green marks on
light inset faces. Luna is light only. A saved dark preference resumes on a
supported theme.

For one window, merge `ThemeManager.CreatePalette(RibbonTheme.WindowsXpLunaBlue)`
into its resources. The ribbon derives its accent and caption brushes from that
window's palette even when the application uses dark Office. To preview Luna
in Ribbon Editor, choose **Design Preview > Theme > Windows XP Luna Blue**.
Select **(project default)** to return to the project palette.

The caption starts neutral. **View > Colored Title Bar** switches it to XP blue.
**Ribbon Lab > Window Frame > Luna Frame** independently enables opaque blue
edges on restored windows. Showcase saves this choice with the frame preference.
Hosts can set `RibbonWindow.FrameAppearance` to `RibbonWindowFrameAppearance.Luna`.
The edges disappear when maximized or when another palette is active.

Luna's File surfaces pair a white command column with a pale blue pane.
In Showcase, open **View > Backstage**. Turn **Luna Menu** on for the drop-down
with the window title and icon, or off for **Luna Backstage**.
Applications use `RibbonApplicationMenu` or `Backstage Design="Classic2010"`.
Luna Backstage covers the tabs and joins the title bar in one blue header.
Only that window turns blue, and closing Backstage with the green Back button
or Esc restores the title bar preference. A restored Luna frame supplies the
bottom edge. Ordinary WPF buttons in custom File pages
can use `RibbonKit.Styles.FileSurface.Action` for the blue hover and pressed
states of the menu footer buttons.

Luna uses the current accent for rectangular menu and gallery highlights.
Toolbar command faces, the tab marker, the green File button and blue captions
keep their own colors. Gallery labels inherit contrasting text automatically. For custom
label colors, base the label's `TextBlock` style on `RibbonKit.Styles.GalleryText`
and set its normal foreground in a style setter.

Office 2007, 2010, 2013, 2019, 2021 and 2024 each have light and dark/black palettes,
with live theme/accent switching. **Office 2021** uses a square, full-width ribbon
with a soft lower shadow, 2024-style tab and File indicators, and the Classic
Backstage rail in Showcase. Its **Colored Title Bar** option colors the caption row.
Select it in Showcase's View → Theme gallery or apply `RibbonTheme.Office2021` in
another consumer.

`RibbonTheme.Office2024Flat` derives from Office 2024
in light and dark modes, using stronger one-DIP borders and a soft shadow behind
the ribbon body, lower QAT and attached message bars.
Normal buttons, collapsed groups and launchers have hover borders matching their
fill and distinct pressed/active outlines. Dropdowns outline hover; split buttons
outline both halves when either half is hovered. Combo box input and row styling
stay unchanged. The Modern/2024 Rail Backstage outlines the selected navigation item.
With title-bar coloring off, its content page has a quiet top/leading-edge border
and a four-DIP corner beside the rail, without a shadow. Coloring on uses a square
page with its soft shadow and no page border. This shared treatment follows
`ThemeManager.SetAccentedTitleBar` in any RibbonKit consumer.
The application menu gains clearer inner-panel borders.
Office 2007, Office 2010 and Office 2024 Flat split buttons use a single separator
in horizontal and vertical layouts, retaining their content insets and outer outlines.
The shared geometry also applies to QAT copies.
Select **2024 Flat** in Showcase's View → Theme gallery, or use
`ThemeManager.Apply` / `ThemeManager.CreatePalette` in another consumer.
The Crystal Light theme choice now has both light and
dark palettes for the same shared `Controls.*.xaml` templates. Shared Crystal
resources cover menu rows, inputs, galleries, check/radio controls, ScreenTips
and the built-in Ribbon/QAT customization pages, QAT drawer, message bars and
the two-pane application menu in applications using `ThemeManager.Apply`.
The drawer retains its inset, rim,
shadow and body rounding through light/dark, minimized and message states.
Its shared `QatExtender.*`, `QatExtenderShadow`, `ContentCornerRadiusQatBelow`
and `ContentZIndexQatBelow` theme resources support scoped overrides;
explicit local part values retain WPF precedence. Message rows retain semantic
amber paint, independent dismissal and actions. The shared
`RibbonKit.Styles.MessageBar.ActionButton` style uses one action template and state
implementation shared with Crystal Backstage. `RibbonKit.Metrics.MessageBar.ActionCornerRadius`,
`ActionUseGlassMaterial` and `ActionDisabledOpacity` preserve Crystal's 12-DIP glass
action and Office's compact appearance. Explicit message styles and the scoped
`RibbonKit.Templates.MessageBar.ActionButton` template key remain available.
`RibbonKit.Metrics.ContentCornerRadiusTop` keeps Crystal's body rounded above
messages. Scoped resources and explicit action styles/values retain WPF precedence.
`RibbonKit.Metrics.MessageBar.ExposedTopBorderThickness` supplies one top edge
when messages meet a minimized header without a below-ribbon QAT. All Office
palettes use `0,1,0,0`; Crystal uses `0` and retains its existing card borders.
Individual row seams remain unchanged.
`RibbonKit.Metrics.MessageBar.ExposedTopCornerRadius` rounds that exposed edge:
`3,3,0,0` in Office2007, `8,8,0,0` in Office2024, and `0` in the other palettes.
The shared stack clips the first row's paint to those corners and retains its
single border through dismissal. The exposed rim fades with the first presented
message, stays aligned with the corner clip during the row's glide, and follows
the next row after dismissal. Below-ribbon QAT placement keeps the join square;
the minimized Office2007/2024 QAT retains its own exposed upper corners above messages.
QAT icon/hover policy follows the ribbon's effective resource scope through
`RibbonKit.Metrics.QatTitleBarColored` and `QatTabRowColored`. ThemeManager sets
these alongside its accent bands; independent palettes retain their own defaults.
Crystal Sidebar/Floating Backstage geometry can be overridden through
`RibbonKit.Metrics.Backstage.*`, including `SidebarWidth`, `FloatingMargin` and
`ActionCornerRadius`. Those layouts contain no fixed application branding.
Classic (Office 2013) Backstage continues through a `RibbonWindow` caption using
the realized rail and page brushes, rail width and RTL direction. It hides the
custom caption icon while open; caption paint follows Backstage's fade and slide,
and caption glyphs follow the same fade. Normal chrome returns after the closing
animation completes. `Window.Icon` remains available to the taskbar.
The caption icon fades with Backstage, and the title glides as the icon slot and
quick access content disappear or return.
The application menu receives its translucent paint, 14-DIP outer corners,
rounded content/split rows, responsive pane width and outside-only shadow from
shared resources. `RibbonKit.Metrics.ApplicationMenuPaneWidth`,
`ApplicationMenuPaneMinimumWidth` and `ApplicationMenuPaneViewportInset` set its
preferred width, lower bound and viewport allowance; scoped resources and local
part values retain WPF precedence. The shared frame stays within the window's
available height, with scrolling navigation and pane content and a visible footer.
Office keeps its existing menu geometry when it fits.
Shared utility templates provide Crystal rims for minimize, modal close, QAT
overflow, ribbon/tab scroll arrows and merged-caption buttons. Native scrollbars
in Crystal scope use the shared 14-DIP template with 4-DIP corners and layered
6/8/11-percent thumb washes, including Options/customization pages. Scoped
scrollbar tokens and explicit styles/paint retain WPF precedence;
`RibbonKit.Brushes.ScrollBar.WashAccent` scopes the wash independently of text.
Customization list/tree frames share `RibbonKit.Metrics.Customize.FrameInset`:
2 DIPs in Crystal and 1 DIP in Office, with explicit control padding added to it.
The pages round inset edges individually to keep painted native-scrollbar gaps
equal at fractional DPI.
Ordinary `RibbonTab` controls in Crystal scope derive contextual glass headers,
rims, text and reflective markers from a solid `ContextualColor`; gradient/custom
brushes retain the ordinary renderer. Local foreground/marker values and scoped
paint overrides retain precedence. No Showcase contextual subclass is needed.

`ThemeManager.CreatePalette(theme, accent: null, dark: false)` creates an independent
palette for a window or control. Office uses its normal accent treatment; Crystal
tints the glass material while retaining highlight geometry, readable text and
semantic notice colors. Merge the returned dictionary into the owner's resources;
replace or remove it to change or clear that scope. Creation does not change the
global theme, accent preferences or other windows. For example:

```csharp
var palette = ThemeManager.CreatePalette(RibbonTheme.CrystalLight, Colors.Purple, dark: true);
window.Resources.MergedDictionaries.Add(palette);
```

`ThemeManager.SetAccent` retains its existing application accent behavior.
Showcase still owns document paint and document-under-QAT treatment. Optional
menu/popup capture is available through `CapturedBackdrop` in `RibbonKit.Controls`:

```csharp
var capture = new CapturedBackdrop(fileMenu, window);
capture.Apply(true);       // Also supports dropdown/split buttons, groups and overflow toolbars.
capture.Refresh();         // After the host changes document paint.
capture.Apply(false);      // Restores the ordinary shared surface.
capture.Dispose();         // When the registration/host is retired.
```

The host supplies a loaded WPF visual on the same dispatcher. For File menus it
must be an ancestor of the menu surface; popup capture can sample another visual
in the host window. Capture samples that visual, with a 6-DIP Gaussian blur and
24-DIP sampling margin. It excludes menu foreground, keeps captured pixels out of
measurement/input/focus, and follows scrolling, geometry, DPI, reopening and
template changes. Popup tint uses the scoped
`RibbonKit.Brushes.ApplicationMenu.FrameBand` token; explicit surface backgrounds
and bindings retain precedence. `Refresh` coalesces host paint/palette updates.
Unload releases paint and load reattaches while enabled; dispose removes all
registration handlers. Templates without the shared surface parts keep their
ordinary paint. Core Crystal needs neither capture nor a native window material.

The separate optional cross-theme glass treatment is a scoped resource overlay:

```csharp
var glass = ThemeManager.CreateGlassOverlay(window, dark: true);
window.Resources.MergedDictionaries.Add(glass);
// Let ribbon continuations follow this overlay, using the host's capture source.
var flyouts = new CapturedBackdrop(ribbon, window);
flyouts.Apply(true);
// Remove glass before regenerating after theme/accent/palette changes.
flyouts.Apply(false);
window.Resources.MergedDictionaries.Remove(glass);
flyouts.Dispose();
```

The factory clones the scope's effective brushes without changing global state.
Its separate `RibbonKit.Brushes.Ribbon.TabStripBackground` keeps the theme's tab
band readable while the command body reveals the host backdrop. That token is
transparent without the overlay. Colored File buttons retain their own hover
fill when white text on a light palette needs it.
`RibbonKit.Metrics.Ribbon.TabStripGlassOpacity` sets the overlay's tab-band
opacity multiplier. Office 2013/2019 use 0.48 to match the title bar's translucency,
including dark variants; other palettes retain 0.88.
`RibbonKit.Metrics.Ribbon.BodyGlassOpacity` defaults to 0.44. Office 2019 dark
uses 0.64 so the command body stays visibly darker than the header over gray
backdrops while remaining translucent.
The ribbon registration follows collapsed groups, constrained QAT overflow
(including the title bar) and Simplified overflow. Office 2013, 2019, 2024 and
2024 Flat opt in through the overlay; normal dropdown menus, combo lists and
galleries keep their theme material. Office 2007/2010 keep Aero, and Crystal
keeps its existing popup treatment. All palettes define
`RibbonKit.Metrics.Ribbon.SupportsGlassFlyouts` and
`RibbonKit.Metrics.Ribbon.FlyoutGlassOpacity`; the modern overlay changes the
latter from 1 to 0.84. Only the background tint is attenuated; command ink keeps
its authored opacity. Capture retains its opaque fallback outside the host
source. Custom overflow templates need `PART_OverflowPopup` and a Border named
`PART_OverflowPopupHost` to receive this optional material. The host owns the
registration and disposes it when retired. Showcase and Writer connect this to
their existing Glass choice; Writer also suspends Glass in legacy themes while
retaining the saved modern choice.
Direct scoped and child resources keep normal WPF precedence. The host owns
replacement/removal and the decision to use glass after native Mica or Acrylic
activation succeeds; the factory itself does not activate either backdrop. WPF
capture samples app content rather than the desktop or native DWM material. Document content, update
timing, preferences, native backdrop activation and window integration stay in
the host.

Showcase offers Glass look for Office 2013, 2019 and 2024 and defaults it on for
Crystal when Mica or Acrylic is active. Office 2007 and 2010 use their existing Aero
options; their disabled Glass look switch retains the saved modern-theme choice.

Office 2007 defaults to the round application orb, including its black palette;
other themes default to a File tab. Set `Ribbon.ApplicationButtonShape` to `Tab`
or `Orb` to override the theme, and clear that local value to follow the theme again.
The application menu or Backstage surface remains the host's choice.
Set `Ribbon.ApplicationOrbGlyphTemplate` to a `DataTemplate` for a custom vector
mark in the orb's 16-DIP glyph canvas. `null` keeps the built-in four-square mark.
The sphere and Classic2007 Backstage Back button use the same chrome, while the
glyph template is instantiated separately in each button.

`RibbonWindow` supports compatible Mica/Acrylic backdrops and separate optional
frame appearance. Theme selection does not silently enable a material.
During native window move/resize, it temporarily caches ribbon paint and detached
title-bar QAT paint to reduce rendering work. Controls remain live, and ordinary
rendering resumes when the drag ends. Authored `CacheMode` values and bindings are
preserved; an explicit `CacheMode="{x:Null}"` opts that element out. Host document
content is not cached by this behavior.
Contextual tabs can optionally set `RibbonTab.ContextualSelectionBrush` for a distinct
selection marker; null uses the contextual tint or Crystal's reflective treatment
of it. Showcase's **Samples** tab compares Crystal with Office 2024 and demonstrates
tab/body scrolling, QAT overflow, option states and optional document edge effects.
Use **View** for theme, tint, File layout and native backdrop selection.
Motion honors reduced-motion settings. Recorded DPI checks include 100/125/150/175/200%
and mixed-monitor scenarios; new changes still need their applicable checks.

![Office 2010 gradient chrome and connected selected tab](docs/images/theme-2010.png)

### Developer experience

MVVM-friendly binding/templates, public API/XML-doc enforcement, deterministic visual
snapshots and the runnable Showcase support development. The separate Visual Studio
design-tools assembly provides context commands, responsive Ribbon Editor, structural
drag/drop and design-only theme/tab/File preview. Its delivery surface is context
menus, **not a floating smart-tag glyph**.

New supported designer commands start visible in Simplified Ribbon with labels
shown. Ribbon Editor exposes **Show in simplified ribbon** and **Show simplified
label** as persistent XAML settings; existing authored values are preserved.

![Visual Studio Ribbon Editor](docs/images/ribbon-editor.png)

See [design-tools setup](src/RibbonKit.Design/SETUP-DESIGNTOOLS.md), including the
[Icons.xaml browser](src/RibbonKit.Design/SETUP-DESIGNTOOLS.md#using-the-iconsxaml-browser).

### Preview: MDI emulation

`MdiContainer`, `MdiDocument` and `MdiChild` provide themed floating child windows.
Setting `MdiContainer.Ribbon` merges the active document's tabs and, when maximized,
its caption controls. `IsCaptionMergeEnabled="False"` keeps tab merge without moving
caption controls. Leaving `Ribbon` unset maximizes inside the client area.

Arrange/cycle commands, full MVVM demonstration, tabbed mode and layout persistence
remain in the [MDI plan](docs/05-MDI-EMULATION-PLAN.md).

## Getting started

Download `RibbonKit.1.2.0.nupkg` from the
[v1.2.0 release](https://github.com/Wraith1080/RibbonKit/releases/tag/v1.2.0) into a local
package folder, then run in your WPF application project:

```powershell
dotnet add package RibbonKit --version 1.2.0 --source C:\path\to\downloaded-packages
```

For source development, reference `src/RibbonKit/RibbonKit.csproj` instead.
Use `urn:ribbonkit`; Office 2024 light is the default. A minimal window:

```xml
<rk:RibbonWindow x:Class="MyApp.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:rk="urn:ribbonkit" Title="My App" UseLayoutRounding="True">
  <DockPanel>
    <rk:Ribbon DockPanel.Dock="Top" QuickAccessPosition="BelowRibbon">
      <rk:RibbonTab Header="Home">
        <rk:RibbonGroup Header="Clipboard">
          <rk:RibbonButton Header="Paste" Size="Large"
              Command="{Binding PasteCommand}" ScreenTipTitle="Paste (Ctrl+V)" />
          <rk:RibbonButton Header="Cut" Size="Small" />
          <rk:RibbonButton Header="Copy" Size="Small" />
        </rk:RibbonGroup>
      </rk:RibbonTab>
    </rk:Ribbon>
    <Grid><!-- application content --></Grid>
  </DockPanel>
</rk:RibbonWindow>
```

Make the code-behind base `RibbonKit.Controls.RibbonWindow`, match `x:Class`, and wire
your commands. Assign application-owned `ImageSource` resources to `Icon`/`LargeIcon`.
A normal WPF `Window` can host the ribbon when title-bar integration is unnecessary.
For File surfaces, galleries and richer command wiring, use the Showcase examples.

### DPI manifest

The host owns process DPI awareness. Copy the complete
[Showcase manifest](samples/RibbonKit.Showcase/app.manifest) and set
`<ApplicationManifest>app.manifest</ApplicationManifest>` in the app project.
It contains the DPI-awareness and Windows compatibility declarations; copying only
one XML fragment can omit required host configuration. Verify actual monitor changes.

### Theme and localization APIs

```csharp
// using RibbonKit.Theming;
ThemeManager.Apply(Application.Current, RibbonTheme.Office2010);
ThemeManager.SetAccent(Application.Current, Colors.SeaGreen);
ThemeManager.SetDarkMode(Application.Current, true);
// ClearAccent returns to the selected theme's default accent.
```

Assign `RibbonLocalization.Provider` to override built-in text; returning null from
`IRibbonLocalizationProvider.GetString` uses the embedded culture fallback.

## Building from source

To build the WPF library, Showcase, Writer and test projects with the additional
`net11.0-windows` target, use the .NET 11 SDK and run:

```powershell
dotnet build RibbonKit.sln -c Release -p:RibbonKitIncludeNet11=true
dotnet run --project samples/RibbonKit.Showcase -c Release -f net11.0-windows -p:RibbonKitIncludeNet11=true --no-build
```

Use Windows with the .NET SDKs required by the projects and, for designer work,
Visual Studio with the .NET desktop workload. The solution also builds the separate
`net472` design-tools project.

```powershell
dotnet build RibbonKit.sln
dotnet run --project samples/RibbonKit.Showcase/RibbonKit.Showcase.csproj
dotnet run --project samples/RibbonKit.Writer/RibbonKit.Writer.csproj
```

Choose the app you want to inspect. [CONTRIBUTING.md](CONTRIBUTING.md#proportional-validation)
owns focused/full validation and pack/consumer-check commands. Packages go to ignored
`artifacts/`; repository scripts do not publish them. Use
`eng/Measure-ShowcasePerformance.ps1` for outside-debugger Release measurements.

## Documentation

| Reference | Purpose |
| --- | --- |
| [Design notes §5](04-DESIGN-NOTES.md#5-current-state--next-steps) | Current progress, next task and remaining acceptance |
| [Design-history index](04-DESIGN-NOTES.md#3-implemented-features-chronological-with-pitfalls) | Numbered implementation evidence and pitfalls |
| [Architecture](docs/01-ARCHITECTURE.md) | Actual source layout and subsystem contracts |
| [Roadmap](docs/03-ROADMAP.md) | Completed phases and candidate tracks |
| [MDI](docs/05-MDI-EMULATION-PLAN.md) / [merge and modal](docs/06-MERGE-AND-MODAL-PLAN.md) | Service/lifetime contracts and remaining MDI work |
| [Office 2007](docs/07-OFFICE-2007-THEME-PLAN.md) | Retained visual measurements and frame/File boundaries |
| [Custom projections](docs/08-CUSTOM-CONTROL-INTEGRATION-PLAN.md) / [future themes](docs/09-FUTURE-THEMES-PLAN.md) | Provisional designs, not shipped APIs |
| [Writer product](docs/10-RIBBONKIT-WRITER-PLAN.md) / [packet map](docs/11-RIBBONKIT-WRITER-LUNA-EXECUTION-PLAN.md) | Consumer scope and remaining delivery gates |
| [Writer friction](docs/12-RIBBONKIT-WRITER-CONSUMER-FRICTION-LOG.md) | Open investigations, corrections and linked evidence |
| [Visual tests](tests/RibbonKit.VisualTests/README.md) | Deterministic rendering and approval procedure |

## Post-v1 roadmap

Writer includes native persistence, page settings, preview/printing, tables/pictures,
contextual editing and Settings. Paper opens as one centered sheet that grows downward
with the document; its dotted margin guide grows with it. Print Preview and printing
retain physical pagination. View > Continuous provides a workspace-filling editor.
Writer's View menu offers Mouse / Touch mode. Appearance includes Office 2024 Flat,
Windows XP Luna Blue and the shared QAT icon choices. Selecting Luna starts with
Classic 2010 Backstage. The Luna frame and blue title bar are independent options.
Preferences survive restart and support preview,
Apply/OK/Cancel. Writer synchronizes document presentation with ribbon layout,
density and QAT transitions through the existing optional lifecycle; its
[integration checkpoint](docs/19-WRITER-HOST-INTEGRATION.md) records the remaining live gates.
Editable multipage editing was canceled due to bloat. Outstanding acceptance gates and
the distribution decision remain detailed in the current-status page.
Library work includes the remaining MDI milestones and separately scoped projection,
accessibility and theme candidates. Plans do not establish implementation or acceptance.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Keep changes focused and verify the affected
behavior. Public APIs follow the shipped/unshipped compatibility baseline.

## Development provenance

RibbonKit was developed primarily with AI assistants under human direction, visual
review and automated verification. Attribution is **RibbonKit contributors**.

## License

[MIT](LICENSE)
