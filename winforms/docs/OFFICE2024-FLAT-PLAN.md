# Native Office 2024 Flat

The user selected Office 2024 Flat Light on 2026-11-28. Dark themes follow this
slice. Localization and RTL follow the completed theme catalog. Crystal Light
is deferred while transparency-related flicker remains a concern.

Use the [Flat Light token dictionary](../../src/RibbonKit/Themes/Tokens.Office2024Flat.xaml)
and the [bounded WPF design record](../../docs/history/library/13-flat-theme-variants.md#3254-office-2024-flat-theme--2026-10-12)
as read-only references. Keep Office 2024 Light's native layout, rounded chrome,
underlined tabs, Modern Backstage, accent and window behavior. Append the new
palette identity and expose it in both permanent View galleries and the designer.

- Use `#A6A6A6` for the connected ribbon body and QAT seam and `#757575` for
  floating popup and ScreenTip frames. Use weaker connected-panel shadows and
  omit floating-popup shadows.
- Ordinary hover blends into its fill. Dropdown and split hover use the surface
  border, and pressed or checked commands use `#8A8A8A`. Keep one split separator
  and the existing native editor presentation.
- Application Menu uses the stronger popup perimeter and a lighter inner frame.
  Modern Backstage uses a `#8A8A8A` selected-row outline and a `#A6A6A6`
  top/leading page frame. Keep the existing native Backstage preparation and
  page ownership, and retain the independent choice of Solid, Mica or Acrylic.

## Implementation and verification

`RibbonBuiltInTheme.Office2024Flat` appends value 5. The preset derives from
Office 2024 Light and adds configurable dropdown hover, selected navigation and
page-frame ink to the shared renderers. It uses the same native Backstage page
rim with neutral and accent-colored captions. Solid, Mica and Acrylic still use
the existing host and motion paths.

The **144 focused Release cases** include paint checks at 96, 120, 144 and
192 DPI, designer serialization and Undo/Redo, and the affected Backstage, frame
and command regressions. Showcase verified accent and theme persistence. The
Designer Sample verified inline and expanded selection, accent and caption color,
and native editor retention in Classic and Simplified. The independent consumer
passed both File routes and Reset at 120 DPI under Solid, Mica and Acrylic.
The Designer Sample was refreshed in place with
`0.1.0-designer.local20261128T021729827Z`.

Evidence is under `artifacts/office2024-flat/` in `focused-final-release.log`,
`showcase/result.log`, `designer-final/result.log`, and `public/final-result.log`.
Flicker under load, actual Visual Studio and mixed-monitor DPI remain separate
verification scopes. The [themes ledger](THEMES-PLAN.md#current-status-and-review-ledger)
records live appearance acceptance.

## Hosted group box outline

The themed WinForms group box uses the Flat Light surface border `#A6A6A6`
on Solid, Mica and Acrylic.

## Header spacing and Backstage pane border

Live review showed a larger gap above Flat's ribbon body and a pale Backstage
content outline. The explicit Flat shadow offset caused layout to reserve extra
space above the body. Flat now inherits the regular Office 2024 shadow geometry
and keeps its lower shadow opacity. The Backstage content outline uses the same
`#A6A6A6` ink as the ribbon-body frame.

**65 focused Release cases passed.** The Classic and Simplified regressions
reproduced a four-pixel body shift at 96 DPI before the correction. Both now
preserve the tab, body and joined QAT bounds when switching presets. The
Backstage top and leading strokes pass at 96, 120, 144 and 192 DPI. At 120 DPI,
the Designer Sample's printed Flat top stroke moved from row 103 to row 96,
matching regular Office 2024. The sample was refreshed in place with
`0.1.0-designer.local20261128T022852387Z`. Evidence is under
`artifacts/office2024-flat/body-gap/`.

## Pressed borders for header buttons

The ribbon minimize and modal close buttons use Flat’s `#8A8A8A` pressed outline
through the existing header appearance settings. Their hover state uses the
fill alone. The focused Release run passed 79 cases, including checks of all
four edges and rounded corners at 96, 120, 144 and 192 DPI. Evidence is in
`artifacts/office2024-flat/header-utility-final.log`.

## Message action outline

The message panel action uses Flat's `#A6A6A6` surface outline at rest and on
hover, and `#8A8A8A` while pressed. The button keeps its flat fill.
[Focused evidence](OFFICE2010-BLUE-PLAN.md#message-action-button-follow-up)
covers all four edges.
