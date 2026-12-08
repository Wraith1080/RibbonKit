# Future WPF improvements

Status: **Deferred design ideas**, 2026-10-27. No WPF implementation is authorized
by this record. Current development remains focused on native WinForms. Revisit
these proposals as a separate WPF slice, including API review and focused checks.

## Checkbox and radio options in Quick Access

The current WPF Add to Quick Access/customization source path supports buttons,
toggles, dropdowns/split buttons, ComboBoxes, galleries and groups. Standalone
`RibbonCheckBox` and `RibbonRadioButton` are excluded; options inside a borrowed
group are a different presentation. Relevant code: `Ribbon.IsSupportedQuickAccessSource`,
`Ribbon.CreateCommandProxy` and `RibbonCommandCatalog.CollectControls`.

### Proposed presentation and API

- Present standalone options in QAT as compact icon buttons using the existing
  toggle-button chrome. Keep ordinary ribbon checkbox/radio indicators unchanged.
- Consider additive optional `Icon` and `LargeIcon` dependency properties on both
  option controls, following the existing button metadata convention. Bind icon
  changes into projections; icons identify the action, such as Gridlines or an
  alignment choice. Preserve a readable no-icon fallback and descriptive ScreenTips.
- Show checked/selected state through QAT chrome. Give a three-state checkbox's
  indeterminate value a distinct mixed-state mark without replacing its action icon.
- Overflow retains the icon, caption and state. Changing an option should keep the
  overflow open, consistent with the intended toggle interaction.

### Source-owned behavior

The source retains bindings, commands, routed events, identity and radio scope.
Do not clone/reparent the source or make QAT proxies into another radio group.
Activation must invoke the source's original behavior once: a checkbox follows
its two/three-state cycle, and a radio selects itself and clears its original
peers. Clicking an already selected radio must not clear it. Programmatic source
updates must refresh all projections without synthesizing another click.

The existing toggle proxy's two-way binding is useful precedent, but must not be
copied blindly for radio activation or three-state checks. Preserve command
target/CanExecute behavior, source availability independent of tab selection,
per-presentation focus/KeyTips, and automation semantics appropriate to the source.

### Later implementation and acceptance

Review the additive API, proxy lifetime/cleanup, catalog/context-menu eligibility,
customization identity and persistence together. Existing saved customization must
remain compatible. Keep this reusable in RibbonKit, with a RibbonKit-only consumer
that does not depend on Showcase helpers or resources.

Focused acceptance should cover checkbox bindings and event order, all three
states, named and unnamed radio groups, repeated selected-radio activation,
duplicate projections, inactive tabs, disabled sources/references, source removal
and disposal, icons/fallbacks, overflow retention, keyboard/KeyTips and the affected
automation contract. Review representative theme/DPI/RTL visuals and all supported
QAT placements, including the title bar. Historical WinForms results do not establish
WPF acceptance. No WPF build or tests are required for this deferred document.

## Backstage navigation rail in WPF

Implemented in the shared WPF Backstage control. The Ribbon Editor exposes
`NavigationWidth` (Auto or DIPs), `MinimumNavigationWidth`, and
`MaximumNavigationWidth`. Auto uses each design's usual width as its baseline
and grows for long visible headers. A narrow window temporarily constrains the
rail to leave room for the page. Resizing preserves the authored value and binding.

Set `NavigationItemLayout` to `IconAboveText` for square icon tiles, and use
`BackstageTabItem.NavigationLayout` for individual row or tile overrides.
`MinimumVisibleSquareItems` controls when the rail returns to rows. Row entries
are centered when shown alongside tiles. **More…** uses the same chrome as an
iconless navigation row. The rail separates the main entries from the footer,
including when overflow puts **More…** in the footer. Choosing a page selects the
original item and brings its header above More when space permits. Footer actions
still invoke the original commands. Crystal Floating retains horizontal navigation.
More keeps the active rail styling while its popup is open beside the button.
Clicking outside the popup or switching windows dismisses it. Showcase saves
the layout and width in its appearance preferences.

The width uses the template's original column width as the theme baseline. In
WPF a fixed column can absorb a caption's desired-size change, so the items panel
invalidates Backstage's Auto measurement explicitly. Overflow also keeps headers
in the original item generator so the active page and its bindings stay intact.
