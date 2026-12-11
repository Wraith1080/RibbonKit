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

## Optional tab-content fade

`Ribbon.TabContentAnimation` defaults to `SlideDown`. `Fade` restores incoming
commands to full resting opacity in Classic and Simplified layouts. Subtle
starts at 75% of resting opacity and runs for 160 ms. Expressive starts at 60%
and runs for 240 ms. Both use a quadratic ease-out so the visible portion lasts
longer than the initial 85% trial with cubic ease-out. TabSwitch overrides and
system reduced-motion policy still apply. Showcase exposes the choice under
**Ribbon Lab → Motion → Fade Tab Content**. The Motion group has a dropdown for
No Motion, Subtle and Expressive. Showcase restores the chosen level and fade
toggle on launch. The tuned fade passed live review on 2026-12-10.

A .NET 8 Release probe used a RibbonKit-only window with an inline gallery on
each of two tabs. It sampled rendered gallery pixels on `CompositionTarget.Rendering`
with Subtle motion, comparing the current slide, `PlayFadeIn` from zero opacity,
and an experimental fade from 85% opacity. All 12 combinations ran across Office
2024 and Crystal Light, with and without the outgoing gallery popup open.

| Motion | Lowest incoming body opacity | First-frame gallery result |
| --- | ---: | --- |
| Slide Down | 100% | The tile retained its full color. |
| Full fade | 0% | The tile disappeared against the body background. |
| 85% fade | 85% | The tile stayed visible with reduced contrast. |

An open native gallery popup used a separate presentation source. It closed
before the first sampled frame of the new tab in each run. Returning to the
original tab restored the same gallery presenter and selected item. The full
fade blanked the inline tile in both popup states, so fixing the popup would
leave the tab-body flash in place. See the
[original animation decisions](history/library/01-core-controls.md#310-animation-system-global--per-action).

The probe covered Classic tab selection and the outgoing popup lifecycle on
one Windows setup. The opt-in fade reuses RibbonKit's opacity transition clock
to preserve authored opacity and restore it at rest or on interruption. The
gallery popup owns its separate window and presenter while open.

## Contextual tab placement

Set `RibbonTab.ContextualPlacement` on contextual tabs to `Original`, `First`,
`Last`, or `Custom`. `Original` preserves authored or merged order. `First` and
`Last` keep their relative order at each end. `Custom` uses a zero-based
`ContextualIndex` among visible tabs in logical reading order. First and Last
tabs reserve their slots, and tabs with equal custom indices stay in their
original relative order. The Ribbon Editor and Properties window expose both
properties.

The shared tab strip binds to `Ribbon.PresentedTabs`. It updates presentation
using collection moves so tabs keep their identity. `Ribbon.Tabs`, its
`SelectedIndex`, and customization serialization continue to use the authored
and merged order. Custom ribbon templates can bind to `PresentedTabs` for the
same displayed order. Showcase demonstrates the choices under **Ribbon Lab →
Application → Chart Tab Position**, with Chart Tools enabled.

## Toggleable split buttons

Set `RibbonSplitButton.CheckOnClick` to let the primary half toggle
`IsChecked` before raising `Click` and executing `Command`. `IsChecked` binds
two-way by default. Setting it directly raises `IsCheckedChanged`. The arrow
opens the dropdown independently, so the primary half can stay checked while
the menu is open. Quick Access and custom command copies display the original
button's state and invoke that button's action once. Both properties are
available in the Ribbon Editor. Themes with checked outlines carry the border
around the arrow half without applying the primary checked fill to it.
Showcase demonstrates the horizontal **Show guides** and vertical **Gridlines**
buttons under **Samples → Options**.
Toggling the primary half keeps the temporary ribbon, group flyout, or overflow
open so the same option can be toggled again.

## Temporary minimized ribbon body

A single click on a minimized tab shows its commands in a popup below the
ribbon, including when the tab was already selected. The ribbon keeps its
minimized layout. The popup moves the live tab presenter and horizontal
scroller together so it preserves the command controls and editor state.
The popup slides down and fades in, then slides up and fades out on dismissal.
It uses the Ribbon Minimize motion setting and respects reduced motion.
Click outside, move focus outside, switch windows, or press Escape to dismiss.
With a tab header focused, Down, Enter, and Space can open its commands.
KeyTips can also open the commands. Double-click a tab or use the existing
ribbon toggle to restore the docked body.

## Quick Access icon appearance

`Ribbon.QuickAccessIconAppearance` includes `Original` and `ForegroundTint` for
colored toolbar surfaces. Original displays the authored icon. Foreground Tint
uses the icon's alpha mask with the effective title-bar or tab-strip foreground
brush. The existing `WhiteOverlay` default and stored enum values are preserved.
Showcase exposes both choices under **View → Accent** and restores the chosen
mode on launch.
