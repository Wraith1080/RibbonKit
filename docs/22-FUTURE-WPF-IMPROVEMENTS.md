# WPF improvements

## Checkbox and radio options in Quick Access

Standalone `RibbonCheckBox` and `RibbonRadioButton` commands support Add to
Quick Access and the customization lists. Both expose optional `Icon` and
`LargeIcon` image sources in XAML and in the Ribbon Editor. Compact copies use
the small icon or fall back to the large icon, then to a label. Large custom
group copies prefer the large icon. The original ribbon options keep their
compact check and radio indicators.

Each copy reads state from the original option and invokes that option's native
click path. This preserves checkbox bindings, the three-state cycle, radio
groups, commands and routed events. The action icon stays visible when a
separate mark indicates a mixed checkbox state. Mouse and KeyTip activation
leave QAT overflow open.

Options use a separate automatic ID sequence so previously saved button
references stay stable. Explicit `Ribbon.CommandId` values also work. The
Showcase View tab offers icon and label examples, and the Samples tab includes
a three-state option.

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
