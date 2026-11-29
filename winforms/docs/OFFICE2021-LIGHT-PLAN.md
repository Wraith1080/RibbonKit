# Native Office 2021 Light

The [WPF theme trial](../../docs/history/library/13-flat-theme-variants.md#3283-office-2021-theme-trial--2026-11-29)
and [light palette](../../src/RibbonKit/Themes/Tokens.Office2021.xaml) define the
reference. Office 2021 Dark belongs to the native dark palette phase.

`RibbonBuiltInTheme.Office2021Light` appends value 6. The preset keeps native
Office 2019's compact square controls and selects the Office 2024 underline tab
and File renderer. The neutral caption uses `#EDEDED`. The tab strip, ribbon body
and below-ribbon Quick Access use `#F4F4F4`. Colored Title Bar accents the caption
and its Quick Access commands. Classic Backstage follows the accent in its rail
and inherits the white page backdrop from Office 2019. That backdrop continues
through the page side of the caption and matches the white native Showcase page.

The ribbon draws a single clipped shadow below its visible lower edge using
the native Office 2024 profile. Expanded and minimized layouts reserve its
clearance below that edge. The below-ribbon Quick Access separator uses the group
divider ink in both layouts. An attached message stack keeps its top border in
the same ink as its bottom border. The native geometry animation uses the same
edge and frame settings as the settled paint path.

Both native samples expose the preset under **View > Themes**. The designer
theme selector and application theme Reset use the existing enum contract.

## Verification

Normal Debug builds passed for the native runtime, Showcase, and packaged
Designer Sample. The in-process xUnit run verified 195 distinct focused cases
across the original selection and the corrected SVG fixture run. Coverage includes
96, 120, 144 and 192 DPI paint, Classic and Simplified layout, minimized QAT and
message edges, designer serialization and Undo/Redo, and frame and motion
regressions. The default runner's test-host connection timed out in this session.

The offscreen Showcase probe verified theme and accent persistence. The packaged
Designer Sample gallery probe verified Classic and Simplified selection, expanded
gallery commit, custom caption and accent, and application theme Reset at 120 DPI.
The Designer Sample was refreshed in place with
`0.1.0-designer.local20261129T005741329Z`. Live appearance and actual Visual Studio
designer review remain pending.
