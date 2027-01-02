# Windows XP Luna Blue for native WinForms

**L7 is ready for owner review.** [Integration verification](#l7-verification) · [Backstage verification](#l6-verification) · [Application Menu verification](#l5-verification) · [Showcase picker verification](#showcase-picker-verification) · [L4 evidence and scope](#l4-verification) · [L3 verification](#l3-verification) · [L2 verification](#l2-verification) · [L1 verification](#l1-verification). The original audit used `2e1c0e42` on `codex/Windows-XP-Winform`. L1 started from a clean `80d3fb5` on that branch.

## Recommendation

Port the WPF Luna Blue appearance as a **light-only built-in**. Start with a plain consumer that switches between dark Office, Luna and its own application palette. Show the neutral and blue captions side by side before tackling the optional window frame. That separates palette and caption bugs from native window geometry.

The existing filled header, connected body, group panels, two-pane menu, popup sessions and Backstage navigation give us a useful starting point. Three areas need structural work.

1. **Paint depends on where a command is shown.** One toggle can have a white latch on the toolbar, a recessed blue face on the caption and a solid selection in a menu. The current shared state fills cannot express these differences alone.
2. **The restored frame and caption buttons need measured geometry.** The current Aero inset has no top rail. Current caption buttons paint feedback only when hot.
3. **File has two distinct compositions.** The menu needs a measured title and icon banner. Backstage needs 2010-style navigation beneath a banner that covers the tabs and temporarily joins the caption.

Target parity for RibbonKit-owned surfaces and interactions. Track OS-owned controls separately, particularly dialog captions and native scrollbars. The name describes an appearance on the existing WinForms targets. It implies no change to Windows support.

**Decisions for review.** Keep explicit native title colors authoritative outside Backstage. Compare WPF's low-contrast pressed labels with a more readable variant. Retain system-owned scrollbars and dialog buttons in the first pass, with visible differences documented. These are proposals, pending review.

[Source map](#reference-and-scope) · [API boundaries](#native-ownership-and-compatibility) · [Surface audit](#surface-audit-and-parity-targets) · [Designer and samples](#designer-samples-and-persistence) · [Delivery stages](#proposed-delivery-order) · [Verification](#verification-plan)

## Reference and scope

[WPF appearance guide](../../docs/WPF-ADVANCED.md#theming--rendering) · [WPF Showcase reference](../../docs/images/wpf-luna-blue.png) · [WPF design history §3.284](../../docs/history/library/13-flat-theme-variants.md#3284-wpf-luna-blue-explorer-surfaces-and-frame---2026-12-26)

The checked-in screenshot shows the **colored** caption, green File, orange selected edge, warm band, framed groups and rectangular blue selection. The caption **starts neutral**. Blue title, optional frame, selection accent, File route and host backdrop are separate choices. The screenshot alone cannot establish defaults, hover, motion or window behavior.

Use these sources together. The rows below describe source findings and proposed native work. They are not measurements of a running WinForms app.

| WPF evidence | What it establishes |
| --- | --- |
| [Tokens.WindowsXpLunaBlue.xaml](../../src/RibbonKit/Themes/Tokens.WindowsXpLunaBlue.xaml) and [shared templates](../../src/RibbonKit/Themes/) | Exact stops, opacity, dimensions and state triggers. Trace `LunaChrome`, `SolidItemHighlight` and `Controls.*.xaml` consumers. Keys for other presentations can exist in the dictionary without appearing on Luna. |
| [ThemeManager.cs](../../src/RibbonKit/Theming/ThemeManager.cs), [Ribbon.cs](../../src/RibbonKit/Controls/Ribbon.cs), [Controls.Window.xaml](../../src/RibbonKit/Themes/Controls.Window.xaml) | Effective light palette, contrast, caption and QAT overrides, File coverage and window composition. |
| [LunaBlueThemeTests.cs](../../tests/RibbonKit.Tests/LunaBlueThemeTests.cs) | Plain host, state and pixel checks, frame and fractional DPI, menu placement, Backstage fade, minimized and borrowed presentations. |
| [Surface tests](../../tests/RibbonKit.Tests/LunaBlueThemeTests.Surfaces.cs) and [transition tests](../../tests/RibbonKit.Tests/LunaBlueThemeTests.Transitions.cs) | Selection, arrows, inputs, tips, dialogs, MDI, high contrast, two windows, narrow layouts and recovery. |
| [Keyboard focus tests](../../tests/RibbonKit.Tests/KeyboardFocusInteractionTests.cs), [Backstage automation](../../tests/RibbonKit.Tests/BackstageAutomationTests.cs), [portability checks](../../tests/RibbonKit.Portability.Tests/) | Interaction expectations beyond screenshots. Translate observable outcomes to native tests. |

Follow the [WinForms theme architecture](THEME-ARCHITECTURE-PLAN.md#adding-themes-after-the-migration), [appearance roles](APPEARANCE-COLOR-ROLES.md) and [content-control boundary](CONTROL-SAMPLES-THEMING.md). Use [Office 2010](OFFICE2010-BLUE-PLAN.md) and [Office 2007](OFFICE2007-BLUE-PLAN.md) as implementation precedents. WPF stays read-only. No WPF hosting, dictionary import, screenshot textures, new UI framework, Office renderer copy or sample-only fixes.

## Native ownership and compatibility

Paths below are relative to [the native runtime](../src/RibbonKit.WinForms/) unless prefixed with `samples/`, `tests/`, `eng/` or another project name. Metrics are logical pixels at 96 DPI. Names and enum values in the proposal are candidates, subject to API review.

| Boundary | Current source finding | Proposed contract |
| --- | --- | --- |
| Catalog | [RibbonTheme.cs](../src/RibbonKit.WinForms/Rendering/RibbonTheme.cs) has seven `RibbonBuiltInTheme` values 0–6. [RibbonThemes.Dark.cs](../src/RibbonKit.WinForms/Rendering/RibbonThemes.Dark.cs) has separate support and palette switches. | Append `WindowsXpLunaBlue = 7` and expose `RibbonThemes.WindowsXpLunaBlue` in its own partial file. Construct an independent immutable preset. Preserve all existing IDs, default Office 2024 and null Reset. Never copy WPF's designer ordinal. |
| Dark preference | `GetPalette` washes a requested accent when `darkMode` is true and `IdentityAccent` is absent. A switch arm returning a light palette alone would still alter that accent. | Leave Luna out of `SupportsDarkMode`. Use effective dark support for both palette selection and accent adaptation. Retain the requested `DarkMode`, show a light palette, resume dark Office on return. Keep opaque-or-Empty validation for native `AccentColor`. |
| Caption | [RibbonControl.RefreshEffectiveTheme](../src/RibbonKit.WinForms/RibbonControl.cs) derives the colored caption from the accent. [RibbonForm.Appearance.cs](../src/RibbonKit.WinForms/RibbonForm.Appearance.cs) gives explicit `TitleBarColor` priority. | Resolve a fixed blue active/inactive recipe for Luna's `IsTitleBarAccented`, neutral `#EDECE3` otherwise. Keep explicit form color authoritative in normal use. Keep the tab strip warm. Support a direct preset assignment and `with` clones as well as the built-in. |
| Composition | [RibbonPresentationResolver.cs](../src/RibbonKit.WinForms/Rendering/RibbonPresentationResolver.cs) pairs surface helpers. `RibbonOffice2024Renderer` already delegates across families. | Compose per surface through explicit settings. Reuse `Filled` headers. Add a sibling Backstage registration for the structural difference. Keep palette identity out of input, model and layout algorithms. No theme-name, reference, color or radius tests to infer a style. |
| Extension and lifecycle | `Theme` assignment validates metrics, installs the application value and clears `BuiltInTheme`. `BeginUpdate` batches notification. Renderers, native controls and popup sessions have existing owners. | Validate new data before mutation, keep nullable defaults compatible, preserve actual virtual drawing and measurement hooks and authored overrides. Never mutate shared palettes. Keep timers, caches, GDI objects, regions and subscriptions scoped to their owners. |

**API budget.** Prefer existing fills and metrics. Candidate additive selectors are `RibbonWindowFrameAppearance.Luna = 2` and `RibbonBackstageStyle.Luna = 4`. Provide independent settings for genuinely new effects where a host needs to tune or disable them. Review any such additions with default, range, Reset, clone and custom-renderer tests. Document new public APIs in XML and `PublicAPI.Unshipped.txt`, preserve `PublicAPI.Shipped.txt`. The [project](../src/RibbonKit.WinForms/RibbonKit.WinForms.csproj) enforces CS1591, RS0016 and RS0017.

## Surface audit and parity targets

### 1. Shell, tabs and groups

- **Canvas.** Use `BackgroundFill`, `BodyBackground` and `QuickAccessBackgroundFill` independently. The horizontal surround runs from `#F0EFE6` through `#EEEDE0` at 52% to `#ECE9D8`. The body holds the first color to 18%, reaches `#EEECE0` at 62% and ends at `#ECE9D8`. Keep white content and popup backgrounds independent. Assign base colors before fill overrides because some setters clear their fills. Reuse [gradient stops](../src/RibbonKit.WinForms/Rendering/RibbonGradientStops.cs), `RoundedPainter` and a common background origin across clips.
- **Selected tab.** Use `HeaderSelectedBackground` with orange `#FF9B18` through 6.5%, white at 7%, `#F9F9F6` at 25% and `#F0EFE6` at the foot. Use 3-unit top corners, a 1-unit `#ACA899` outline and an open bottom. Only selection carries orange. [Connection metrics](../src/RibbonKit.WinForms/Layout/RibbonHeaderBodyConnectionMetrics.cs) already intersect the measured tab, viewport and body. [Header/body drawing](../src/RibbonKit.WinForms/Rendering/RibbonHeaderBodyRenderer.cs) omits the stroke but retains the underlying gradient. Check the far end of the band for a two-color seam. If visible, give the foot and notch an explicit matching fill within the resolved gap.
- **Layout.** Use zero body margin and the existing group panel metrics with a 1-unit `#C8C6BA` outline, 3-unit corners, inner highlight, transparent label band and no redundant separator. Verify launcher centering and scrolled clips. Keep the crown, notch and hit bounds synchronized through selection, contextual merge, scroll, density, Simplified and minimize transitions. Check bottom alignment with an explicitly requested tall Orb. Preserve explicit tab ink over derived contextual ink.
- **File.** Default to `Rectangular`. [RibbonFileButtonRenderer](../src/RibbonKit.WinForms/Rendering/RibbonFileButtonRenderer.cs) already distinguishes disabled, open, pressed, hover and idle. Supply fixed green state ramps, white type, `#286119` border, inner light, 4-unit upper corners and square bottom. The current File radius comes from `HeaderFilledCornerRadius`, shared with 3-unit tabs. Separate the File override. Do not let accent derivation, a colored caption or open-menu paint replace green. Keep explicit Orb, icon, shape Reset and File routing independent.

### 2. Commands, selections and popup context

[RibbonCommandRenderer.cs](../src/RibbonKit.WinForms/Rendering/RibbonCommandRenderer.cs) clips split halves and resolves fills. [RibbonRenderer.cs](../src/RibbonKit.WinForms/Rendering/RibbonRenderer.cs) paints content separately, often with `Theme.Foreground`. `RibbonGalleryRenderer.DrawTileState` and `RibbonApplicationMenuChromeRenderer` also consume `CommandStateFill`. Changing that fill globally would couple checked toolbar items to list selections.

Resolve the current **presentation, state, fill, border and content ink together** at paint time. Use the existing paint context and measured bounds. Add a narrowly scoped presentation input where the current flags cannot distinguish surfaces. Resolve text, secondary labels, arrows and checks consistently while preserving authored images and icon modes.

| Surface | Required result |
| --- | --- |
| Toolbar, group opener, neutral caption, tab-row and lower QAT | Explorer hover with fixed 2-unit right and 3-unit bottom shade. Press/open uses gray `#D6D5CE` to `#E5E4DD` over the first 3 units with white labels. Checked and checked-hover settle on white with dark labels. Disabled items suppress interaction feedback. |
| Split and drop-down | Preserve primary and arrow targets, horizontal and vertical seams, companion border and open precedence. Check both halves, large labels, release, Escape and disabled state. Restore ordinary ink immediately on close. |
| Blue caption QAT | Share the File footer blue hover/press stops and borders. Open and checked stay recessed. Preserve the selected QAT icon treatment. `RibbonControl.QuickAccess.cs` already selects a paint theme by placement. `RibbonForm.CaptionTheme` rewrites state colors, so verify these on the actual title bar and separately in overflow. |
| Menus, combo rows, galleries, File navigation, Options and Backstage choices | Square opaque selection, default `#316AC5` or exact authored accent. Match border to fill and resolve contrasting primary and secondary ink. Keep Explorer toolbar states, green marks, caption and MDI independent. Preserve preview, commit and cancel behavior. |
| Ordinary popups and collapsed groups | White content with square `#A0A0A0` frame, warm heading strips and appropriate floating shadow. Use white hover and `#EFEFEF` press with readable ink in collapsed group flyouts. The opener keeps its toolbar skin. Check QAT groups, gallery presenters, nested menus and overflow for leaked overrides. |
| Minimized tab | Temporary warm ribbon body opens at the tab edge over lower QAT and notices. The document stays still. Restore the same rows on dismissal. The minimized lower QAT owns the 1-unit divider until expansion. |

**Bevels and popup placement.** `RibbonFill` supports horizontal and vertical ramps. A relative ramp stretches a small bevel on a wide or tall command. Use a clipped center and fixed-depth edge paint with DPI-scaled insets for raised, recessed and diagonal effects. Compare 24×24, 144×24, 24×96 and 80×56 faces. [RibbonPopupManager.cs](../src/RibbonKit.WinForms/Popups/RibbonPopupManager.cs) paints a common popup surface and computes the minimized anchor on both open and reposition from caption, tab height and margin. Verify both paths against measured header bounds. Carry any adjustment through one shared calculation. Keep session-owned views, keyboard focus and the source model intact.

### 3. Window, caption and optional frame

[Frame appearance](../src/RibbonKit.WinForms/RibbonForm.FrameAppearance.cs) currently treats any non-Standard request as potentially Aero. Its restored inset subtracts sides and bottom. [RibbonForm.cs](../src/RibbonKit.WinForms/RibbonForm.cs) measures up to 46 units per caption target. [RibbonCaptionButtonRenderer](../src/RibbonKit.WinForms/Rendering/RibbonCaptionButtonRenderer.cs) paints a state only when hot. None of these alone can supply Luna.

- Gate Aero explicitly on `Office2010Aero` before adding a third value. Separate requested frame, compatible presentation and visible restored rails. Retain the request across incompatible palettes and maximize/restore. Gate custom edges on a compatible top-level runtime host with integrated caption. Preserve design mode, ordinary Form, high contrast and unsupported material fallbacks.
- Share frame bounds, child clipping and invalidation where possible. Audit `AeroContentBounds`, `CaptionHostBounds`, `DisplayRectangle`, MDI workspace, Backstage bounds, child regions, caption paint and nonclient hit testing together. Keep native resizable styles, system menu, drag, Snap and DWM corner preference. Preserve and restore borrowed regions. Never use an outer window Region to simulate inner corners.
- Restored rails are opaque, 4 units on all four sides, active `#0054E3` and inactive `#7C9FDB`. Neutral caption sits inside them. Colored caption extends over the top and sides as a single gradient ending on the rail color, with a 2-unit lower lip over client width only. Round the **inner** opening by 3 units, below the colored caption or around the neutral interior. Maximized removes rails and inner curves. No Aero reflections or tint. Keep the host's backdrop request even where Luna paints opaquely.
- Measure button **faces** separately from hit targets. Blue minimize/maximize/restore and red Close need permanent 26-unit square faces, white rims, balanced glyphs and reversed bevels on press. For the compact 36-unit caption, round the two 5-unit gaps separately from the face at fractional DPI. Keep faces square in touch mode. Clip framed hits at resize rails and retain edge clicks without the frame. Mirror placement in RTL. Recheck QAT, icon and title positions when toggling frame or coloring.

### 4. File and Backstage

Keep `RibbonFileMenuMode.CommandMenu` and `Backstage` host-selected. Both share a white command column, pale blue `#D3E5FA` content, blue bands and accent selection. Keep hosted controls in their existing owners.

**Application Menu.** [RibbonApplicationMenuLayout](../src/RibbonKit.WinForms/Layout/RibbonApplicationMenuLayout.cs) measures two panes, pane heading and footer. The current reserved top band comes through the Orb path in `RibbonPopupManager`. The pane heading cannot double as a full-width window banner.

- Reserve a separate banner for rectangular File. Anchor its flat top immediately below File. Paint the host icon and title within the measured pane span, trim a long title without widening the menu, and handle missing icon/title. Keep Backstage's banner free of this identity. Preserve work-area clamping, open-above fallback, RTL and existing Orb exclusions.
- WPF compact references are 174 and 284 for pane widths, 52 for the banner, 42 for rows and footer, 28 for the arrow column. Respect native font, touch and viewport constraints. Shade the band edges over 12 units. Round only the lower outer, inner and footer corners at 8, 7 and 6. [RibbonPopupWindow](../src/RibbonKit.WinForms/Popups/RibbonPopupWindow.cs) currently uses a uniform radius for window and child regions. Coordinate paint, clip, shadow and hit bounds without changing ordinary popups.
- Check default and active pane headings, footer actions, split arrows, keyboard pane switching, scrolling, hosted content and narrow resize/reopen. Keep native dismissal rules explicit if they differ from WPF.

**Backstage.** Office 2010 registers `BelowTabs` and hides Back by default. Office 2007 has a framed workspace with special return/Orb and caption-join paths. Modern uses a separate caption tint. None matches Luna's full behavior.

- Register a sibling layout, renderer, caption and motion policy at the existing resolver. Reuse `RibbonBackstageLayoutMeasurement`, navigation arrangement, More, native pages and footer. Cover the tabs below the integrated caption. Put the real green Back action with vector arrow in a square banner slot. Hide underlying tab/File input, KeyTips and automation while covered. Use the lower blue band only when restored rails do not already supply that edge.
- [RibbonControl.Backstage.cs](../src/RibbonKit.WinForms/RibbonControl.Backstage.cs) computes host bounds and surface exposure. `UsesMaterialBackstage` currently exempts only Office 2007. Give Luna explicit opaque coverage. [RibbonBackstageHeaderJoin](../src/RibbonKit.WinForms/Rendering/RibbonBackstageHeaderJoin.cs) extends a 2007 ramp. Luna needs a temporary blue caption and lip joined to the active/inactive banner with no second highlight. Preserve all host preferences and the other windows.
- Drive the layer from [live Backstage motion](../src/RibbonKit.WinForms/Animation/RibbonBackstageMotion.cs). [WPF caption conversion](../../src/RibbonKit/Controls/BackstageCaptionForegroundConverter.cs) selects white title ink at opacity ≥0.75, original ink below, with QAT and upper corner opacity equal to one minus pane opacity. Restore title/QAT space at accepted close start. Native `IsBackstageOpen` remains true until animated close ends, so use closing state for visual timing. Preserve validation cancellation and event order. Test interruption, resize, activation, maximize/restore and no-motion completion without duplicate title, flashes or stale input.
- Keep pane and page motion separate. Both frameworks slide the opening pane from the leading edge. WPF [Backstage.cs](../../src/RibbonKit/Controls/Backstage.cs) slides a newly selected page from below at full opacity. Native [page motion](../src/RibbonKit.WinForms/Animation/RibbonBackstagePageMotion.cs) supports fade or a slide from above. Preserve the native host's explicit animation choice. Compare the default page switch on review and record any direction difference.

### 5. Editors, scrolling and companion windows

| Area | Reuse | Gap and acceptance condition |
| --- | --- | --- |
| Inputs | `RibbonEditorRenderer`, `RibbonEditorMetrics`, `RibbonCommandContentRenderer`, existing native editor hosts | White wells with `#7F9DB9` edges, light inset checkbox/radio faces and green marks. Resolve combo arrow and selection separately from field chrome. The current `DrawCheck` fills the marked box with the accent. Changing only tick ink would leave a green tick on blue. Verify both `DrawCheck` and `DrawHostedCheck`, mixed, focus, disabled, editable, read-only, keyboard and IME states. WPF arrow references are 22 compact and 44 touch. Keep short values visible and clicks aligned in RTL. |
| Scrolling | [RibbonThemedScrollHost](../src/RibbonKit.WinForms/Editors/RibbonThemedScrollHost.cs) exposes a vertical rail for supported controls, arrow preference, native range and drag logic. `RibbonContentTheming.PaintEditorButton` shares arrow decoration. | Target an 18-unit white rail with 1-unit gray edge, blue arrows and thumbs, white outline and a 1-unit reversible bevel. Lighten hover, reverse press/drag, orient grip without reversing lighting. Honor explicit arrow visibility. Exercise repeat, end stops, wheel, capture loss and disabled state. |
| Notices and tips | `RibbonRenderer.Messages.cs`, `RibbonMessageAppearanceSettings`, `RibbonTipRenderer`, `RibbonScreenTipManager` | Use `#FFFFE1` on notices, ScreenTips and KeyTips with independent borders. Reuse red Close decoration in a larger notice target. Dismiss just that row. Verify stacked rows, long text, action invocation, F10, Escape and removal of all badges. |
| Actions | `RibbonOptionsButtonRenderer` and message action drawing have separate content/interaction owners. `RibbonOptionsDialog` assigns a distinct accept button. | Share a neutral face and thin blue outline for default, ordinary and message buttons. Inset 2-unit blue focus or orange hover, then a reversed 1-unit bevel on pressed gray. Keep text stationary, preserve Enter, Cancel, access keys and validation. File footer and opted-in File page actions keep their blue states. |
| Options and Customize | `RibbonOptionsDialog`, `RibbonQuickAccessCustomizationForm`, navigation, tree, row, search and icon-picker helpers | White navigation, pale blue page and a full-width neutral action bar. Check page switching, selection, edits, cancel, apply and first paint. Current ordinary Forms use native caption color integration. A blue native caption alone cannot reproduce the WPF custom Close face. |
| MDI and host content | `RibbonMdiChildForm`, `RibbonControl.Mdi.cs`, `RibbonMdiWorkspace`, `IRibbonAppearanceAware` and `RibbonContentTheming` | MDI's non-accent path still mixes the active accent into the title fill. Give Luna fixed active/inactive caption paint and matching button faces. Test activation, child maximize/restore, merged controls and unmerge. Preserve document colors, control values, focus, ownership and opt-in styling. |

**Native boundary to review.** WPF styles both scrollbar axes, including ScrollViewer. The WinForms vertical host does not cover `VScrollBar` in `RibbonPopupSurface.ApplicationMenu.cs`, AutoScroll, horizontal system bars or all combo dropdowns. Inventory each live surface with its owner. Apply the shared bevel to library-owned rails and controls first. Keep OS-owned scrollbars and standard dialog nonclient buttons native initially. Record visible differences with captures. Decide separately whether broader native chrome work is justified before claiming full parity. Avoid replacing a working native editor or intercepting unrelated application windows for decoration.

### 6. Accessibility and state changes

- Reuse `RibbonFillColors.RelativeLuminance`. WPF chooses black selection text above 0.179 linear luminance and white otherwise. `LunaDetailBrush` caps luminance at 0.14 for thin focus and contextual details without altering the selection fill. Test default, dark and very pale accents. Target at least 4.5:1 for selected text and KeyTips.
- WPF [focus tracking](../../src/RibbonKit/Controls/FocusVisualTracking.cs) tests the inset File and Back ring against the actual face. Compare every opaque stop, select the stronger minimum when the preferred ink fails, and check ≥3:1 on the focused faces in LTR and RTL. Native `DrawFocus` can use foreground or system drawing. Setting the accent alone cannot guarantee this result.
- **Readability decision.** The WPF pressed label is white over a gray face ending at `#E5E4DD`. The calculated white-to-endpoint contrast is about **1.27:1**, compared with **5.25:1** for white on default selection blue. These are sRGB token calculations, separate from rendered measurements. Compare the reference with a dark-ink pressed variant on the first command review. Prefer legibility for sustained open states and document any deliberate departure. Also inspect File text separately from its focus ring.
- Exercise live system high contrast and recovery while menus, actions and rails are visible. The runtime already guards some native controls, MDI, Aero and backdrop paths. Verify owner-drawn surfaces separately. Prefer system colors and visible keyboard cues over decorative gradients in high contrast. Respect reduced motion and `RibbonAnimationLevel.None`. Keep keyboard, automation and hit rectangles aligned with the same clipped geometry.

## Designer, samples and persistence

1. [RibbonDesignCommitter](../src/RibbonKit.WinForms.Design/RibbonDesignCommitter.cs) enumerates names for `ThemeChoices` but `ParseTheme` has a closed list. Update and round-trip both together. The [protocol snapshot](../src/RibbonKit.WinForms.Design.Protocol/RibbonDesignSnapshot.cs) transfers a theme string and optional dark preference. No schema change is expected. Verify preview, commit, cancel, undo, Reset, invalid names, generated code and reopen. Keep the designer client independent of the runtime. Label dark mode as a retained preference when unavailable.
2. [SampleAppearance.Apply](../samples/Shared/SampleAppearance.cs) has two paths. Authored ribbon colors use built-in properties. Other samples can assign a palette copy and set `form.TitleBarColor` to the accent. Ensure both paths use the same blue caption behavior without replacing a real form override. `SelectTheme` currently clears the sample accent override. Preserve existing Office sample semantics and explicitly test theme selection versus restoring saved settings. Do not silently change application-owned accent state.
3. [Showcase theme choices](../samples/RibbonKit.WinForms.Showcase/MainForm.Themes.cs) and thumbnails are explicit. The Luna swatch and independent frame choice moved ahead of L5. Keep property-grid and designer review in L7. Show effective light mode while retaining the user preference. Verify `MainForm.Persistence.cs`, `Persistence/ShowcasePreferences.cs` and `Diagnostics/MainForm.ThemeProbe.cs` using isolated settings across two processes. Keep older preferences readable, honor saved File mode and preserve unknown-value handling.
4. [Designer Sample mapping](../samples/RibbonKit.WinForms.DesignerSample/DesignerForm.Themes.cs) manually maps tiles in both directions. Keep the existing project, authored Forms, UserControls and resources intact. Validate selection through the real editor/property grid. Treat a matching authored gallery tile as a separate sample edit subject to owner review. Use [Update-DesignerSample.ps1](../eng/Update-DesignerSample.ps1) for future in-place package refresh. Do not generate a replacement review solution.

## Proposed delivery order

**Owner review, 2026-12-31.** The owner tested Luna and reported that the work through L4, the early Showcase picker and the tab-animation corner fix worked well. This confirmation covers the features tried, with the individual hardware and accessibility checks below still tracked separately.

| Stage | Work and dependency | Exit evidence |
| --- | --- | --- |
| L1 — Palette and switching | Independent preset, catalog and designer round trip, effective dark handling, accent and caption policy. Establish plain-host fixtures and unchanged Office references. | Two simultaneous windows. Switch dark Office → Luna → Office and reset to a custom palette. Compare neutral, blue and explicit captions, both sample paths, opaque accents, clone overrides and batched events. |
| L2 — Ribbon and Explorer states | Filled tabs, body, groups, File face, command and selection paint, QAT and popup context. | Review a wide and narrow ribbon, both densities, split states, minimized rows and flyouts. Resolve pressed-label contrast before propagating action paint. |
| L3 — Window | Caption targets, permanent button faces, active/inactive gradients and optional restored rails. | Compare frame on/off × caption neutral/blue, activation, maximize/restore, all corners, title/QAT alignment, ordinary Form fallback and Office Aero. |
| L4 — Editors and companions | Bevels, choices, hosted rails, tips, notices, Options, customization and MDI. Reuse L2 and L3 decoration. | Review state strips and live interactions. List the exact native scrollbar and dialog-caption exceptions. |
| Showcase picker | Move the Luna tile and frame toggle ahead of L5 for interactive review. | Check the gallery, light-only state, frame, caption and selection after restart. |
| L5 — Application Menu | Full-width banner, shape and clipping, pane and footer paint, rectangular and explicit Orb variants. | Verify long and absent title/icon, narrow work area, open/reopen, scrolling, split, keyboard and hosted controls. |
| L6 — Backstage | Sibling presentation, caption handoff, frame join, Back and More. Reuse L3 geometry and L5 band paint. | Sample opening, mid-fade, cancellation, close and immediate reversal in both directions. Verify one active page, intact handles and restored preferences. |
| L7 — Integration (review pending) | Remaining Showcase and persistence checks, designer verification, independent packaged consumer and public native docs. | Review composed scenes, compare Office regressions, record remaining differences and request scoped human acceptance. |

## Verification plan

Use the [native solution](../RibbonKit.WinForms.sln) only, from `winforms/`. Normal Debug and Release output, default `net10.0-windows`, optional .NET 11 via `RibbonKitIncludeNet11` when available. Keep checks proportional to the affected surface.

- **First checks after implementation.** Build the native solution and run the affected xUnit/STA classes. [Office2010ThemeTests](../tests/RibbonKit.WinForms.Tests/Office2010ThemeTests.cs) pins the enum sequence to 0–6. Extend that assertion, retain every old ordinal and exercise invalid values. Add explicit light-only cases to `DarkModeTests`, `DesignerThemeTests` and `ThemeAccentAdaptationTests`. Do not bulk-apply Office dark expectations to Luna.
- **Shared regressions.** Review enum loops in `BackstageLayoutInputTests`, `BackstageAppearanceSettingsTests`, `BackstageSquareNavigationTests`, `BackstagePageMotionTests`, `GroupLauncherTests`, `TabSelectionHandoffTests`, `LocalizationDirectionTests` and `PopupMotionTests`. The public `HeaderRefinementChecks` assumes a 64-unit File minimum for every family except Office 2024 Light. Check that assumption against measured Luna labels. Keep Office assertions precise.
- **Focused neighbors.** Select `GradientFoundationTests`, `HeaderPresentationTests`, `TabHeaderClippingTests`, QAT/gallery, editor and `ThemedScrollHostTests` for shared paint. For window work select `CaptionButtonAppearanceTests`, `AeroFrameTests` and backdrop/corner checks. For File use Application Menu geometry, caption placement and joins, `BackstagePresentationPolicyTests`, caption handoff and motion tests. Compare 2007 Orb/workspace, 2010 exposed tabs, 2019 full-height panes and 2024 separate caption, plus 2013, 2021, Flat, dark and custom palettes on affected paths.
- **Visual and interaction evidence.** At 96, 120, 144 and 192 DPI inspect all four corners, one-pixel gaps, border continuity, caption rims and both ends of gradients. Include 125% active/inactive rails with Backstage open. Stress 1540 → 360 → 1540 logical width, short height, long translated text, RTL, Classic/Simplified, touch, minimized, keyboard-only, all QAT positions and overflow. Separate controlled raster tests from actual host DPI. Use the real Debug Showcase and a plain public consumer without sample resources.
- **Package and designer.** Use [designer protocol checks](../eng/Test-DesignerProtocol.ps1), [Showcase persistence checks](../eng/Test-ShowcasePersistence.ps1) and a Luna-specific package-only check modeled on [the Office shell runner](../eng/Test-Office2007Shell.ps1). Verify package identity and version before testing. Existing scripts alone provide no Luna coverage guarantee. Reserve [Test-Native.ps1](../eng/Test-Native.ps1) for broad integration when warranted.
- **Manual gates.** Record actual Visual Studio save/reopen, external UI Automation and screen reader observations, OS high contrast, real mixed-monitor moves, resize/drag/Snap, material fallback, touch, flicker and owner review independently. Capture environment, build, commands, selection, actual DPI, screenshots and unresolved differences per stage. An automated bitmap or in-process provider check cannot close those gates.

## L1 verification

**2026-12-31 — palette and switching.** [The preset](../src/RibbonKit.WinForms/Rendering/RibbonThemes.WindowsXpLunaBlue.cs) and `RibbonBuiltInTheme.WindowsXpLunaBlue = 7` are the only new public entries. The built-in keeps the dark preference and opaque accent. The optional colored caption uses fixed active and inactive blues even on a cloned preset. An explicit form color wins. The designer accepts the new name, previews the palette, and shows dark mode as a saved preference. The sample handles a restored selection without requiring a matching picker tile.

For review, set `BuiltInTheme` to `WindowsXpLunaBlue` on a ribbon hosted by `RibbonForm`. Toggle `IsTitleBarAccented`, set a pale `AccentColor`, and try setting and resetting `RibbonForm.TitleBarColor`. Switch back to a supported Office theme with `DarkMode` requested. Expect a neutral or blue Luna caption and a warm base palette. Existing tab shapes, File button, caption buttons, frame and Backstage remain in place. The [Showcase picker](#showcase-picker-verification) was subsequently moved ahead of L5.

**Local environment and results.** Windows 10.0.26300, SDK 11.0.100, default `net10.0-windows` target. Both solution builds succeeded with one CS8602 warning at the unchanged `samples/RibbonKit.WinForms.Showcase/Diagnostics/MdiShowcaseChecks.cs:271`. The final focused selection passed **241/241 in Debug and 241/241 in Release**, zero skipped. Run from `winforms/` with restored dependencies.

```powershell
$filter = 'FullyQualifiedName~Luna|FullyQualifiedName~Office2010ThemeTests|FullyQualifiedName~DarkModeTests|FullyQualifiedName~DesignerThemeTests|FullyQualifiedName~ThemeAccentAdaptationTests|FullyQualifiedName~SampleAppearanceTests|FullyQualifiedName~HiddenCaptionColorTests|FullyQualifiedName~Office2007ThemeTests|FullyQualifiedName~Office2021ThemeTests|FullyQualifiedName~GroupLauncherTests|FullyQualifiedName~GroupItemLayoutTests|FullyQualifiedName~LocalizationDirectionTests|DisplayName~WindowsXpLunaBlue'
foreach ($configuration in 'Debug','Release') {
    dotnet build RibbonKit.WinForms.sln -c $configuration --no-restore -v:q
    if ($LASTEXITCODE) { throw 'Build failed' }
    dotnet test tests/RibbonKit.WinForms.Tests -c $configuration --no-build --filter $filter -v:q --logger "trx;LogFileName=luna-l1-$configuration.trx"
    if ($LASTEXITCODE) { throw 'Focused tests failed' }
}
.\eng\Test-DesignerProtocol.ps1 -Configuration Debug
```

- [Two-window and designer tests](../tests/RibbonKit.WinForms.Tests/LunaBlueThemeTests.cs) exercised simultaneous offscreen Forms, simulated native activation, painted pixels, form overrides, application Reset and designer cancel/commit/reopen. Related tests covered batched events, direct assignment and clones, both sample paths, enum serialization, undo/redo and Office regressions. The Debug protocol check passed with the installed VS 18.12.0.0 client assemblies.
- Inspected the 96 DPI captions and detached ribbon/Backstage previews from the earlier 149-test Debug run with `RIBBONKIT_THEME_CAPTURE` set to `artifacts/luna-l1/Debug` under the native root. The active and restored PNGs were byte-identical. Captures are local evidence.
- Ran the Debug Showcase executable with `--persistence-probe <isolated-directory> defaults <report.json>`. The isolated version 1 settings restored theme 7, accent ARGB −1331, colored title and requested dark mode with no persistence warning. The report recorded 120 DPI. No user settings were used.
- Pending evidence includes interactive Visual Studio editing, external automation, physical mixed-DPI and owner acceptance. No package, full regression or .NET 11 target run was performed for this stage.

## L2 verification

**2026-12-31 — ribbon and Explorer states.** Started from clean `8b8f48d` on `codex/Windows-XP-Winform`. L2 adds [preset settings](../src/RibbonKit.WinForms/Rendering/RibbonThemes.WindowsXpLunaBlue.cs), [fixed-depth command shading](../src/RibbonKit.WinForms/Rendering/RibbonCommandBevel.cs) and [per-item selection paint](../src/RibbonKit.WinForms/Rendering/RibbonRenderer.ItemHighlight.cs). The renderer uses the existing measured hit bounds, split parts and popup sessions. The optional public [FileButtonAppearance.CornerRadius](../src/RibbonKit.WinForms/Rendering/RibbonFileButtonAppearanceSettings.cs) accepts 0–64 logical pixels. Null restores the shared header radius. Luna uses 4 for File and 3 for tabs. The Orb still uses its own geometry.

**Decision for owner review.** The implementation uses dark `#151515` labels on pressed and open gray Explorer faces. On `#E5E4DD` the calculated contrast is **14.32∶1** with dark text and **1.27∶1** with WPF's white text. In `commands-144.png` compare the second and third buttons in the top row. Both are WinForms renders with the same face. The third uses the reference text color for comparison only.

**File text and focus.** File retains WPF’s white label. Some green stops fall below 4.5∶1 for white text, including **2.55∶1** at the hover stop `#4CB83C`. The separate focus ring switches between black and white and meets 3∶1 against every tested opaque File stop. These ratios use sRGB palette values. They do not measure antialiasing or physical display contrast.

**Review evidence.** The [15 L2 cases](../tests/RibbonKit.WinForms.Tests/LunaBlueRibbonTests.cs) use native WinForms controls on STA threads and direct renderer calls. The ignored local review page `artifacts/luna-l2/REVIEW.html` groups the Debug PNGs. Set `RIBBONKIT_LUNA_CAPTURE` to regenerate the images.

- Inspected 1540 → 360 → 1540 px in Classic and Simplified at Compact and Touch density. The clipped selected tab and the last contextual tab keep the same warm foot as the notch. Verified a tall explicit Orb and reset. Inspected all four File corners, horizontal and vertical splits, hover, press, checked, checked hover, disabled and flyout states in controlled 96/120/144/192 DPI strips.
- Compared neutral and blue title-bar Quick Access with tab-row and below-ribbon placement. Checked default, dark and pale selection colors for menus, combo rows, galleries, File navigation, Backstage and overflow. Checked Options row colors separately. These changes cover selection paint only on those surfaces.
- Opened a real split menu and dismissed it with Escape. Opened the same group from its collapsed button and Quick Access. Verified that the temporary minimized body opens and repositions at the tab edge above the lower toolbar and notice, with stable document bounds. Popup images show client content.
- Ran the Debug Showcase with `--persistence-probe <isolated-directory> defaults <report.json>` using isolated version 1 settings. It restored theme 7, a pale accent, colored title and the saved dark preference with no warning at 120 DPI. The test-host ribbon captures are at 96 DPI.
- Pending checks include live system high contrast and recovery, physical mixed-monitor scaling, real touch, external UI Automation, Visual Studio and owner review. The package, optional .NET 11 target and full suite were outside this stage. Window chrome, editor and companion styling, Application Menu and Backstage composition, and the Showcase picker remain in L3–L7.

**Local results.** Debug and Release builds succeeded on Windows 10.0.26300 with SDK 11.0.100 targeting `net10.0-windows`. **All 15 L2 cases passed in each configuration.** They were part of a broader run that had already completed with 1,093 passes and zero skips in each configuration. The existing Showcase warning CS8602 remains at `Diagnostics/MdiShowcaseChecks.cs` line 271.

**Rerun only L2.** From `winforms/` with dependencies restored, use the following filter to run just the native ribbon cases and refresh the captures.

```powershell
$filter = 'FullyQualifiedName~LunaBlueRibbonTests'
foreach ($configuration in 'Debug','Release') {
    $env:RIBBONKIT_LUNA_CAPTURE = Join-Path (Get-Location) "artifacts/luna-l2/$configuration"
    dotnet build RibbonKit.WinForms.sln -c $configuration --no-restore -v:q
    if ($LASTEXITCODE) { throw 'Build failed' }
    dotnet test tests/RibbonKit.WinForms.Tests -c $configuration --no-build --filter $filter -v:minimal --logger "trx;LogFileName=luna-l2-ribbon-$configuration.trx"
    if ($LASTEXITCODE) { throw 'Focused tests failed' }
}
```

## L3 verification

**2026-12-31 — window and caption.** Started from clean `4010871` on `codex/Windows-XP-Winform`. The only public API addition is [`RibbonWindowFrameAppearance.Luna = 2`](../src/RibbonKit.WinForms/RibbonWindowFrameAppearance.cs). A top-docked Luna ribbon associated with `RibbonForm.Ribbon` gets permanent caption faces with either frame setting. The default frame remains Standard. To review the restored rails and blue caption independently, use an associated ribbon and form.

```csharp
ribbon.BuiltInTheme = RibbonBuiltInTheme.WindowsXpLunaBlue;
form.FrameAppearance = RibbonWindowFrameAppearance.Luna;
ribbon.IsTitleBarAccented = true;
```

- [Caption metrics](../src/RibbonKit.WinForms/Layout/RibbonLunaCaptionMetrics.cs) round the two compact outside gaps separately. The [caption renderer](../src/RibbonKit.WinForms/Rendering/RibbonLunaCaptionRenderer.cs) uses 26-unit faces, including Touch, with larger Touch targets. The integrated title is bold. Without a frame the outer gap belongs to Close. Restored rails retain the native resize hits.
- [Window paint](../src/RibbonKit.WinForms/RibbonForm.Luna.cs) shares a [client opening](../src/RibbonKit.WinForms/Layout/RibbonFrameOpening.cs) with native child clipping. Restored rails occupy four logical units on each side. The neutral interior rounds at the caption. The blue gradient extends to the outer edge, with a two-unit lip over the client and upper curves below the caption. Maximize removes the inset and curves. The frame and backdrop requests survive theme and state changes. An explicit form title color still wins.
- **Review evidence.** The local, ignored `artifacts/luna-l3/REVIEW.html` groups 34 Debug images. The window images combine native client paint and child captures clipped to their HWND regions. Checked neutral/blue, frame off/on, activation, mirrored controls, both densities, maximize/restore and application overrides. Inspected all four corners and the active/inactive joins in controlled 96, 120, 144 and 192 DPI strips. The strips exercise calculated geometry and paint at those scales. Actual monitor changes remain a separate check.
- **Regression findings.** The Touch Close slot now accounts for the rail so its neighbors stay fixed. The ribbon updates caption height before docking the native MDI client to prevent a four-pixel gap at 96 DPI. Tests also cover document placement, owned handles, borrowed regions, the existing Backstage bounds, Mica request retention, ordinary Form fallback and Office Aero compatibility.
- **Manual gates.** Live drag and resize, Snap flyouts, DWM material appearance and outer corner preferences, real mixed-DPI moves, physical touch, system high-contrast switching and owner acceptance remain open. Window integration only. No editor, companion, Application Menu, Backstage presentation or Showcase picker work was started.

**Focused checks.** Windows 10.0.26300, SDK 11.0.100, default `net10.0-windows`. Built the native test project and its references in the normal Debug and Release folders with zero warnings or errors. **65/65 passed in each configuration** with no skips. These include [17 new L3 cases](../tests/RibbonKit.WinForms.Tests/LunaBlueWindowTests.cs) and 48 related caption, frame, title color and native target checks. Run from `winforms/` with restored dependencies. To run only L3, shorten the filter to `FullyQualifiedName~LunaBlueWindowTests`.

```powershell
$filter = 'FullyQualifiedName~LunaBlueWindowTests|FullyQualifiedName~LunaBlueThemeTests.Two_windows|FullyQualifiedName~LunaBlueRibbonTests.Caption_quick_access|FullyQualifiedName~AeroFrameTests|FullyQualifiedName~CaptionButtonAppearanceTests|FullyQualifiedName~WindowCornerPreferenceTests.Creation_recreation_native_resize|FullyQualifiedName~TitleBarAppearanceTests.Color_theme_fallback'
foreach ($configuration in 'Debug','Release') {
    $env:RIBBONKIT_LUNA_WINDOW_CAPTURE = Join-Path (Get-Location) "artifacts/luna-l3/$configuration"
    dotnet build tests/RibbonKit.WinForms.Tests -c $configuration --no-restore -v:q
    if ($LASTEXITCODE) { throw 'Build failed' }
    dotnet test tests/RibbonKit.WinForms.Tests -c $configuration --no-build --filter $filter -v:minimal --logger "trx;LogFileName=luna-l3-$configuration.trx"
    if ($LASTEXITCODE) { throw 'Window tests failed' }
}
```

## L4 verification

**2026-12-31 — editors and companions.** Started from clean `f78abf3` on `codex/Windows-XP-Winform`. No new public API. The [Luna preset](../src/RibbonKit.WinForms/Rendering/RibbonThemes.WindowsXpLunaBlue.cs) supplies the settings for [editor and action paint](../src/RibbonKit.WinForms/Rendering/RibbonCompanionBevels.cs). The [rounded painter](../src/RibbonKit.WinForms/Rendering/RoundedPainter.cs) samples the face, rim and outline together. The raised light stays at the top and left in either reading direction. Press and drag reverse it.

- **Editors.** White wells, separate hover and focus borders, diagonal inset check and radio faces, green marks including mixed state, and a blue combo arrow. Ribbon and Options combo slots measure 22 logical units in Compact and 44 in Touch. The short-value test clicks the mirrored slot, checks the native text region, previews, cancels and commits. The IME mode and handle survive. Read-only text stays in the native editor.
- **Notices and tips.** The stack, ScreenTips and KeyTips use `#FFFFE1`. The message Close reuses the window face inside a 30-unit Compact or 44-unit Touch target. Invoking the action leaves the message open. Dismissing the first row preserves the second. F10 and Escape enter and leave KeyTip mode.
- **Options and Customize.** White navigation, pale blue page and full-width neutral footer. Default, ordinary, opted-in content and notice buttons share a stationary neutral face, blue focus rim, orange hover and recessed gray press. Default-button status alone leaves the rim off. Checked first paint, page changes, search, Apply, validation veto, Cancel, group icon selection and Enter. A pale accent changes the selection while the green check and action palette remain independent.
- **MDI and host content.** Active and inactive child bands use fixed blue gradients. Restored and minimized documents use compact Luna caption buttons. Maximized documents use the same tab-row styling as the ribbon collapse button. The workspace uses `#AEC3DE` when the host has left its color at the system default. Checked activation, contribution merge and removal, maximize, restore from the merged command and application-owned document color. Opted-in content retains its control handles, focus, selection and values across a theme switch. Excluded content keeps its own color.

### Native controls retained in L4

| Owner | Appearance and limits |
| --- | --- |
| [RibbonThemedScrollHost](../src/RibbonKit.WinForms/Editors/RibbonThemedScrollHost.cs) | The visible vertical rail uses 18 logical units, a one-unit gray frame, white track, square arrow slots and blue thumb with horizontal grip. The viewport clips the actual Windows bar width independently. Line repeat, wheel, capture loss, dragging, both ends, disabled content and arrow overrides use the native range. Eligible controls are borderless single-column ListBox and CheckedListBox without horizontal scrolling, TreeView, ungrouped Details ListView and multiline TextBox with vertical scrolling only. |
| Windows scrollbars | High contrast, a horizontal scrollbar style, unsupported modes or a missing usable native vertical bar keep system behavior. Horizontal bars, unwrapped lists and trees, [choice popup ListBox](../src/RibbonKit.WinForms/Editors/RibbonChoicePopup.cs), Options navigation and command lists, customization tree and group icon ListView retain native scrolling. The row background can be owner-drawn while the scrollbar remains native. Opted-in standard ComboBox controls keep native arrow geometry, edit and dropdown scrolling. |
| Scrolling containers | The Options page viewport and ordinary popup surfaces with AutoScroll keep their system bars. Application Menu pane VScrollBar controls and its hosted AutoScroll panel remain unchanged. Application-owned controls keep their own scrolling unless explicitly hosted. |
| [Options and customization captions](../src/RibbonKit.WinForms/Customization/RibbonOptionsDialog.cs) | Options, Customize, the group editor and the Classic and Simplified edit dialogs request blue and white caption colors on supported Windows builds outside high contrast. Windows still owns the nonclient frame, buttons and hit tests. Ordinary Form and MDI children outside RibbonMdiChildForm also keep system chrome. |

### L4 evidence

The local ignored `artifacts/luna-l4/REVIEW.html` groups **33 Debug captures**. Reviewed the four corners, edges and reversed lighting on the state strips at controlled 96, 120, 144 and 192 DPI, plus Compact and Touch, LTR and RTL, notices, dialogs, MDI, native scrollbar fallback and host controls. Combo images use the existing ribbon motion capture to respect the native text clip. Whole-control printing otherwise draws the hidden system arrow over the painted slot. MDI client and nonclient prints use their separate origins. Printed dialog captions do not establish live DWM color.

**Focused checks.** Windows 10.0.26300, SDK 11.0.100, default `net10.0-windows`. The native test project and references built with zero warnings and errors. **60/60 passed in each of Debug and Release**, including [16 new L4 cases](../tests/RibbonKit.WinForms.Tests/LunaBlueCompanionTests.cs) and 44 related regressions. No skips. Reproduce from `winforms/` with restored dependencies.

```powershell
$filter = 'FullyQualifiedName~LunaBlueCompanionTests|FullyQualifiedName~LunaBlueRibbonTests.Menu_gallery_combo|FullyQualifiedName~LunaBlueRibbonTests.Options_navigation|FullyQualifiedName~ThemedScrollHostTests|FullyQualifiedName~EditorAppearanceTests.Field_decorations|FullyQualifiedName~EditorAppearanceTests.Actual_chrome|FullyQualifiedName~OptionsShellAppearanceTests.Button_shapes|FullyQualifiedName~OptionsShellAppearanceTests.Initial_options_show|FullyQualifiedName~OptionsIconPickerAppearanceTests.Actual_tiles|FullyQualifiedName~Office2010OptionsTests.Ordinary_buttons|FullyQualifiedName~MessageTests.Message_frames|FullyQualifiedName~MessageTests.Wrapped_message|FullyQualifiedName~TipAppearanceTests.Badge_outline'
foreach ($configuration in 'Debug','Release') {
    $env:RIBBONKIT_LUNA_COMPANION_CAPTURE = Join-Path (Get-Location) "artifacts/luna-l4/$configuration"
    dotnet build tests/RibbonKit.WinForms.Tests -c $configuration --no-restore -v:q
    if ($LASTEXITCODE) { throw 'Build failed' }
    dotnet test tests/RibbonKit.WinForms.Tests -c $configuration --no-build --filter $filter -v:minimal --logger "trx;LogFileName=luna-l4-$configuration.trx"
    if ($LASTEXITCODE) { throw 'Companion tests failed' }
}
```

**Remaining manual review.** Real IME composition, physical touch, mixed-monitor DPI transitions, system high-contrast changes, live DWM captions, and screen reader output remain open. No Application Menu, Backstage or sample integration work was started in L4.

### Companion control review follow-up

**2026-12-31.** Luna push buttons use a one-device-pixel outline by default. Explicit width overrides still scale. The combo arrow uses the light blue of its face for the raised edge so it stays distinct from the white separator. Disabled selections and arrows share the field background. The [companion tests](../tests/RibbonKit.WinForms.Tests/LunaBlueCompanionTests.cs) cover the edge colors, default and ordinary buttons, and disabling and re-enabling a selected combo.

**2027-01-01.** The shared blue bevel separates the scrollbar arrows and thumb from their white margins. The [Control Samples form](../samples/RibbonKit.WinForms.DesignerSample/Appearance/ControlSamplesWindow.Designer.cs) gives its three combo frames the same padding on all sides across themes. Application frame padding stays under host control. The [Luna content tabs](../src/RibbonKit.WinForms/Rendering/RibbonContentTabSettings.cs) raise the active tab and cover the page rule with the page fill. The old join used the ribbon gradient's warm last color, which left a line on white pages. Native tab hit areas and keyboard handling are unchanged.

**Focused verification.** All 25 checks passed in Debug and Release. Both Showcase builds succeeded with the existing CS8602 warning at `MdiShowcaseChecks.cs:271`. Inspected controlled editor and action renders at 96, 120, 144 and 192 DPI. The running Debug Showcase at 120 DPI showed a one-pixel outline on Reset, OK and disabled Add, equal one-pixel gaps above and below both combo buttons, and the same `#EDECE3` behind Disabled choice and Disabled input. Checked both sample tabs, the scrolled list, and the mirrored layout. Local comparison page and test logs are in `artifacts/luna-controls/`. No Visual Studio designer session or physical monitor transition was tested.

## Showcase picker verification

**2026-12-31 — early interactive review.** Only the [Showcase theme gallery and frame choice](../samples/RibbonKit.WinForms.Showcase/MainForm.Themes.cs) moved forward from L7. The [View tab](../samples/RibbonKit.WinForms.Showcase/MainForm.Merging.cs) shows **Windows XP Luna Blue** beside Application theme. Expand **Themes** to see the three-by-three gallery. Select **Luna frame** in the same group to show the blue border on a restored window. Turn on **Colors → Color title bar** separately for the blue caption.

The [frame toggle](../samples/RibbonKit.WinForms.Showcase/Assets/CommandIcons/luna-frame.svg) follows the selected family even with an accent override. Aero and Luna share the existing frame preference. Changing themes leaves the request checked but disabled when incompatible. Selecting another frame replaces the request. Clearing the enabled toggle restores Standard. The [document host](../samples/RibbonKit.WinForms.Showcase/MainForm.Backdrops.cs) uses the existing custom-frame padding rule for Luna as well as Aero. The settings format and runtime are unchanged.

**Focused verification.** On Windows 10.0.26300 with SDK 11.0.100, built only the WinForms Showcase project and its references for `net10.0-windows` in Debug and Release. Both builds succeeded with the existing nullable warning CS8602 in `Diagnostics/MdiShowcaseChecks.cs` at line 271. Both phases of the [picker check](../samples/RibbonKit.WinForms.Showcase/Diagnostics/MainForm.ThemeProbe.cs) passed in each configuration. The first process selected Luna from dark Office 2010 with Aero, applied a purple accent, enabled the frame and then colored the caption. The second checked the restored selection before entering View, opened the gallery, switched back to dark Office, returned to Luna and cleared its frame. File mode and backdrop stayed unchanged. The probes used isolated settings and programmatic actions. Inspected the Debug ribbon and expanded gallery captures at 120 DPI.

To repeat from `winforms/`, use a fresh settings directory per configuration.

```powershell
$project = 'samples/RibbonKit.WinForms.Showcase'
foreach ($configuration in 'Debug','Release') {
    dotnet build $project -c $configuration --no-restore -v:minimal
    if ($LASTEXITCODE) { throw 'Build failed' }
    $exe = "$project/bin/$configuration/net10.0-windows/RibbonKit.WinForms.Showcase.exe"
    $output = New-Item -ItemType Directory -Path "artifacts/luna-picker/$configuration-$([guid]::NewGuid())"
    foreach ($phase in 'luna-write','luna-read') {
        $arguments = @('--persistence-probe', ('"' + $output.FullName + '\settings"'), $phase, ('"' + $output.FullName + "\$phase.json" + '"'))
        $process = Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
        if ($process.ExitCode) { throw "Picker check failed in $phase" }
    }
}
```

## L5 verification

**2026-12-31 · Application Menu**
Choose **View → Themes → Windows XP Luna Blue**, then open **File**. If the Showcase opens Backstage, choose **Application Menu** in its footer. Compare Recent Documents with the Save As arrow, then press Escape and reopen File. The frame and title color choices remain independent.

- [Layout](../src/RibbonKit.WinForms/Layout/RibbonApplicationMenuLayout.cs) measures the panes before placing the identity. Compact uses 174 and 284 logical pixels, a 52-unit banner, 42-unit row and footer minima and a 28-unit split column. Font, density, available height and scrollbars can change those measurements. The menu keeps its height when switching panes.
- [Banner and footer](../src/RibbonKit.WinForms/Rendering/RibbonLunaMenuSettings.cs) use the host title and visible icon, the localized File string for a blank title, a bounded ellipsis and 12-unit edge shading. The [popup surface](../src/RibbonKit.WinForms/Popups/RibbonPopupSurface.ApplicationMenu.cs) listens for title changes while open. It borrows the icon and leaves hosted controls under the existing validation and ownership rules.
- [Native clipping](../src/RibbonKit.WinForms/Popups/RibbonPopupWindow.cs) and [frame paint](../src/RibbonKit.WinForms/Rendering/RibbonPopupFrameRenderer.cs) keep the top flat. The bottom radii are 8, 7 and 6 logical pixels for the outer frame, inner rim and footer. A [single shadow mask](../src/RibbonKit.WinForms/Rendering/ShadowPainter.cs) handles differing top and bottom shapes. This fixes a one-column alpha difference measured at 120 DPI on a 350-pixel-wide test canvas.
- Rectangular File opens directly below the button when there is room. The native manager can open above it near the work-area bottom. An explicit Orb keeps the existing Orb and caption cutouts. The title fits in the larger unobstructed span. Moving the host or starting an interactive resize dismisses the menu. Reopening measures it again. Escape, outside clicks and validation use the existing native rules. Whole-File custom content and nested menus keep the ordinary popup path.

**Evidence.** Windows 10.0.26300, SDK 11.0.100, `net10.0-windows`. All 60 selected tests passed in both Debug and Release, including 17 [Luna cases](../tests/RibbonKit.WinForms.Tests/LunaBlueApplicationMenuTests.cs). The tests cover both directions, compact and touch layouts, narrow scrollable panes and footer, keyboard switching, split actions, borrowed content, popup motion, host identity, hit regions, placement and Office neighbors. Both Showcase builds succeeded with the existing CS8602 warning in `Diagnostics/MdiShowcaseChecks.cs` at line 271.

At 120 DPI, inspected the rebuilt Debug Showcase with persistence disabled and a plain Form using the public library. Programmatic checks covered the default pane, Save As, an explicit Orb, a title change with no icon, and a narrower reopen. The Showcase fits all nine navigation commands without an extra scrollbar. Local captures are grouped in `artifacts/luna-l5/REVIEW.html`. Controlled paint checks cover all four corners at odd and even sizes at 96, 120, 144 and 192 DPI. Physical mixed-monitor moves, hardware touch, external accessibility tools and owner review of L5 remain open. No Backstage, packaging, designer or full-suite work was included.

Repeat the focused checks from `winforms/` with restored dependencies.

```powershell
$names = @(
    'LunaBlueApplicationMenuTests',
    'ApplicationMenuCaptionPlacementTests',
    'ApplicationMenuTests.Measured_columns',
    'ApplicationMenuTests.Borrowed_controls',
    'ApplicationMenuTests.Pane_commands',
    'ApplicationMenuTests.Keytips_switch',
    'ApplicationMenuHoverTests',
    'ApplicationMenuJoinTests',
    'ApplicationButtonCompositionTests.Menu_native',
    'ApplicationButtonCompositionTests.Above_caption',
    'ApplicationMenuSurfaceTests.Mirrored',
    'Office2007ApplicationMenuTests.Top_and_footer',
    'Office2007ApplicationMenuTests.Outer_menu',
    'Office2010ApplicationMenuTests.Black_file',
    'FrameGeometryTests.Frame_radius_shadow',
    'QuickAccessFrameTests.Joined_row_preserves'
)
$filter = ($names | ForEach-Object { "FullyQualifiedName~$_" }) -join '|'
foreach ($configuration in 'Debug','Release') {
    dotnet test tests/RibbonKit.WinForms.Tests/RibbonKit.WinForms.Tests.csproj -c $configuration -f net10.0-windows --no-restore --filter $filter
    if ($LASTEXITCODE) { throw 'L5 checks failed' }
    dotnet build samples/RibbonKit.WinForms.Showcase -c $configuration -f net10.0-windows --no-restore -v:minimal
    if ($LASTEXITCODE) { throw 'Showcase build failed' }
}
```

## L6 verification

**2027-01-01 · Backstage**

Choose **View → Themes → Windows XP Luna Blue** in Showcase and open **File**. If the Application Menu opens, choose **Backstage** in its footer. Type in Info, switch to Print, then return to Info. Shorten the window to reveal **More**. Use the green Back button or Escape to return to the ribbon.

- [Luna layout](../src/RibbonKit.WinForms/Layout/RibbonBackstageLunaLayout.cs) and [renderer](../src/RibbonKit.WinForms/Rendering/RibbonBackstageLunaRenderer.cs) register as `RibbonBackstageStyle.Luna = 4`. The opaque pane covers File and the tabs below the integrated caption. The banner reuses the L5 shading and holds a real Back button with a mirrored arrow. A restored Luna frame supplies the lower edge. Standard, maximized and plain hosts get a seven-unit band.
- [Caption handoff](../src/RibbonKit.WinForms/Animation/RibbonBackstageMotion.cs) follows the live pane opacity. The caption keeps one title, with white text from alpha 192 of 255. The title-bar Quick Access Toolbar fades in the opposite direction. Its space returns at accepted close start. Validation and Closing can veto the close. Reopening during close returns to the open state without a second Opened event.
- Page changes retain the native `TabContentAnimation` setting. The default is Fade. SlideDown enters from above. WPF enters from below at full opacity. Both native choices were checked at Subtle and Expressive levels, including page visibility, control handles, parents and field values.
- [Luna tests](../tests/RibbonKit.WinForms.Tests/LunaBlueBackstageTests.cs) cover the plain host and integrated form, both directions, covered automation and input targets, Back and More KeyTips, minimized state, explicit title color, neutral and blue captions, activation, a second window, maximize/restore, interruption in both directions, resize and immediate completion. The focused neighbors include Office caption, workspace, navigation and page behavior.
- Windows 10.0.26300, .NET SDK 11.0.100, `net10.0-windows`, starting at `db66f06`. **66 passed, 0 failed, 0 skipped** in each of Debug and Release. Both Showcase builds succeeded. The existing CS8602 warning in `Diagnostics/MdiShowcaseChecks.cs` at line 271 remains.
- Local [review captures](../artifacts/luna-l6/REVIEW.html) include the Debug Showcase form at 120 DPI with persistence disabled. The inactive sample uses WM_NCACTIVATE. Opening and closing were paused halfway through the live transition. The captured reopened view matched the original open view byte for byte. Review caught a clipped text-only footer command and a blue icon disappearing into its selection. Long labels now use the empty icon space and solid highlights use contrasting silhouettes.
- The 96, 120, 144 and 192 DPI band samples are controlled renders. Physical monitor transitions, real touch, external UI Automation, screen readers, animation smoothness and owner acceptance remain open. L7 packaging, designer and integration checks remain separate.

Run the focused checks from `winforms/` with restored dependencies.

```powershell
$names = @(
    'LunaBlueBackstageTests',
    'BackstageLayoutInputTests',
    'BackstageAppearanceSettingsTests.Spacing_uses',
    'BackstageSquareNavigationTests.Square_entries',
    'BackstagePresentationPolicyTests',
    'BackstageCaptionHandoffTests',
    'LunaBlueWindowTests.Frame_bounds_hold',
    'LunaBlueApplicationMenuTests.Only_the_root',
    'Office2007BackstageTests.Opaque_workspace',
    'Office2010BackstageTests.Header_actions',
    'BackstageStyleIsolationTests.Modern_neutral',
    'LunaBlueRibbonTests.Menu_gallery_combo'
)
$filter = ($names | ForEach-Object { "FullyQualifiedName~$_" }) -join '|'
foreach ($configuration in 'Debug','Release') {
    $env:RIBBONKIT_LUNA_BACKSTAGE_CAPTURE = Join-Path (Get-Location) "artifacts/luna-l6/$configuration"
    dotnet test tests/RibbonKit.WinForms.Tests -c $configuration --no-restore --filter $filter -v:minimal
    if ($LASTEXITCODE) { throw 'L6 checks failed' }
    dotnet build samples/RibbonKit.WinForms.Showcase -c $configuration --no-restore -v:q
    if ($LASTEXITCODE) { throw 'Showcase build failed' }
}
Remove-Item Env:RIBBONKIT_LUNA_BACKSTAGE_CAPTURE
```

## L7 verification

**2027-01-01 · Integration ready for owner review**

Started at `85f8cf8` on `codex/Windows-XP-Winform`. The [local review page](../artifacts/luna-l7/REVIEW.html) collects Showcase, designer and package captures and the focused logs. For interactive review, choose **View → Themes → Windows XP Luna Blue**, set **Luna frame** and **Color title bar** independently, then switch between the two File surfaces. In the refreshed Designer Sample, try **BuiltInTheme** on the ribbon and **Frame Appearance** on the form. The [native API guide](API.md#windows-xp-luna-blue) covers selection and Reset.

- **Showcase.** The [Luna persistence checks](../eng/Test-ShowcasePersistence.ps1) start with older version 1 settings. Separate processes write and restore each File destination, open it, and check the saved accent, caption, frame and dark preference. Selecting Office restores dark mode and clears the sample accent. Returning to Luna reactivates the requested frame. Unknown theme and frame names produce warnings and leave their files untouched. Both configurations passed all six process checks using isolated settings.
- **Designer.** The [editor bitmap](../src/RibbonKit.WinForms.Design/RibbonBackstagePreviewRenderer.cs) and [design surface](../src/RibbonKit.WinForms.Design/RibbonBackstageDesignPreview.cs) share the full Luna banner and Back button in both directions. The [committer](../src/RibbonKit.WinForms.Design/RibbonDesignCommitter.cs) only applies Aero when its checkbox changes, preserving a Luna frame chosen in Properties. Tests checked the real editor dialog, preview, cancel, commit, reopen, undo/redo, Reset, rejected drafts and CodeDOM assignments. The packaged protocol resolved all four endpoints with Visual Studio 18.12.0.0 client assemblies.
- **Designer Sample.** Refreshed the existing project in place with `1.0.0-designer.local20270101T010628391Z` from the Debug build. A WinForms PropertyGrid test used the exposed choices and descriptors for the ribbon and form, checked Reset and returned to Office with the same page handle. The [authored gallery](../samples/RibbonKit.WinForms.DesignerSample/DesignerForm.Themes.cs) now includes **Windows XP Luna Blue** beside **Application theme**. The follow-up `--verify-luna-theme` check passed in Debug and Release at 120 DPI for Classic and Simplified layouts. Office 2024 remains the startup theme.
- **Independent consumer.** [Test-LunaBlue.ps1](../eng/Test-LunaBlue.ps1) checks package ID, exact version, runtime and designer binaries, then builds [public API checks](../tests/RibbonKit.WinForms.Consumer/LunaBlueChecks.cs) without project references or sample resources. Debug and Release consumers used that same local package. A plain Form and an integrated RibbonForm exercised both File routes, native page retention, independent caption and accent colors, frame fallback, Office 2007, 2010 and 2024 switches, and Reset. No package was published.
- **Evidence.** Windows 10.0.26300, .NET SDK 11.0.100, `net10.0-windows`. **30 focused tests passed in Debug and 30 in Release**, with no failures or skips. Inspected the Debug Showcase at 120 DPI, including active and inactive Backstage joins using controlled activation messages. Also inspected direct renders of the two designer previews, Designer Sample and packaged controls, including Simplified RTL and comparison captures. Existing sample MDI warnings were CS8602 in Showcase and CS8618/CS8622 in Designer Sample.
- **Remaining review.** The tests used in-process editor and grid controls. Interactive Visual Studio save/reopen, physical mixed-monitor movement, real touch, external assistive technology, system high contrast and owner acceptance remain open. Windows still owns standard dialog captions and native control details. Page switches keep WinForms Fade or SlideDown. The full suite and optional .NET 11 target were outside this check.

### Reproduce L7 checks

Run from `winforms/` with restored dependencies. Refreshing the sample creates a new local version. The consumer verifies that version and the corresponding binaries.

```powershell
./eng/Update-DesignerSample.ps1 -Configuration Debug
$state = Get-Content samples/RibbonKit.WinForms.DesignerSample/.local/last-refresh.json -Raw | ConvertFrom-Json
$protocol = Join-Path $state.PackageCache "ribbonkit.winforms/$($state.PackageVersion)/lib/net10.0-windows7.0/Design/WinForms/RibbonKit.WinForms.Design.Protocol.dll"
./eng/Test-DesignerProtocol.ps1 -ProtocolAssembly $protocol
./eng/Test-DesignerSample.ps1 -Check '--verify-luna-theme'
$filter = @(
    'FullyQualifiedName~DesignerBackdropTests.Luna_frame',
    'FullyQualifiedName~DesignerBackdropTests.Aero_frame',
    'FullyQualifiedName~DesignerBackdropTests.Form_backdrop',
    'FullyQualifiedName~DesignerThemeTests&DisplayName~WindowsXpLunaBlue',
    'FullyQualifiedName~DesignerThemeTests.Invalid_or_stale',
    'FullyQualifiedName~LunaBlueThemeTests.Designer_choice',
    'FullyQualifiedName~DesignerFileSettingsTests.File_destination',
    'FullyQualifiedName~BackstageDesignerTests.Office2007_header',
    'FullyQualifiedName~BackstageDesignerTests.Candidate_theme_pairs',
    'FullyQualifiedName~BackstageDesignerTests.Dialog_preview_pins',
    'FullyQualifiedName~BackstageDesignerTests.Square_navigation_setting',
    'FullyQualifiedName~DesignerThemeTests.Both_previews'
) -join '|'
foreach ($configuration in 'Debug','Release') {
    $env:RIBBONKIT_THEME_CAPTURE = Join-Path (Get-Location) "artifacts/luna-l7/$configuration"
    dotnet test tests/RibbonKit.WinForms.Tests -c $configuration --no-restore --filter $filter
    if ($LASTEXITCODE) { throw 'Designer checks failed' }
    dotnet build samples/RibbonKit.WinForms.Showcase -c $configuration --no-restore
    if ($LASTEXITCODE) { throw 'Showcase build failed' }
    ./eng/Test-ShowcasePersistence.ps1 -Configuration $configuration -LunaOnly
    ./eng/Test-LunaBlue.ps1 -Configuration $configuration
}
Remove-Item Env:RIBBONKIT_THEME_CAPTURE
```
