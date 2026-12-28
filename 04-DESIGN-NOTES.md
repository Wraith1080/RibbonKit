# RibbonKit — Design Notes & Session Context

> Documentation reconciled 2026-09-08 against the checkout and recorded evidence through
> 2026-09-05. No new build, test, or live acceptance is implied.

## 1. Project Overview

RibbonKit is an MIT-licensed WPF ribbon library distributed through GitHub Releases.
The runtime targets `net8.0-windows` and `net9.0-windows`; the separate Visual Studio
design-tools assembly targets `net472`. Showcase is the component lab and Writer is
the sustained rich-text consumer. See [README](README.md) for use and supported features.

## 2. Core Architecture

The maintained [architecture reference](docs/01-ARCHITECTURE.md) describes source layout
and subsystem contracts. `Themes/Office2024.xaml` is the shared `Controls.*.xaml`
aggregator, not an experimental split or a separate template set per theme.
All five Office generations have token dictionaries and dark/black variants.

Read the relevant historical entry below before modifying a subsystem. In particular:

- Template/resource scope: §3.37 and later popup/scrollbar corrections.
- Merge/modal/QAT lifetimes and selection geometry: §§3.32–3.36.
- Window maximize/DPI, Snap Layouts and frame composition: §§3.12, 3.18, 3.42, 3.89–3.98.
- Writer lifecycle, persistence and editing: §§3.99–3.136.
- Expanding Paper and margin-guide growth: §3.162.

## 3. Implemented Features (chronological, with pitfalls)

This index preserves numbered references and heading anchors. Follow the matching
entry's link for its implementation detail; do not load all history for routine work.
Historical pending items are superseded only by later evidence, never by a plan.

### 3.1 Core ribbon skeleton

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#31-core-ribbon-skeleton).

### 3.2 Minimized QAT card (2024)

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#32-minimized-qat-card-2024).

### 3.3 KeyTips (Alt / F10)

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#33-keytips-alt--f10).
Includes the 2026-09-16 animated Backstage badge-placement correction and focused verification.

### 3.4 Contextual tabs = custom coloring (no marker line)

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#34-contextual-tabs--custom-coloring-no-marker-line).

### 3.5 Colored title bar + accent customization

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#35-colored-title-bar--accent-customization).

[Authored accent and title bar](docs/history/library/01-core-controls.md#authored-accent-and-title-bar).

### 3.6 2019 modernization & hover consistency

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#36-2019-modernization--hover-consistency).

### 3.7 Large-button label alignment

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#37-large-button-label-alignment).

### 3.8 QAT placement (TitleBar / TabRow / BelowRibbon) + context menu

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#38-qat-placement-titlebar--tabrow--belowribbon--context-menu).

### 3.9 QAT white icons on colored surfaces

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#39-qat-white-icons-on-colored-surfaces).

### 3.10 Animation system (global + per-action)

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#310-animation-system-global--per-action).

### 3.11 Backstage redesign (Modern 2024) + icons

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#311-backstage-redesign-modern-2024--icons).

### 3.12 Mica (Windows 11 system backdrop) — EXPERIMENTAL

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#312-mica-windows-11-system-backdrop--experimental).

### 3.13 UI polish fixes

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#313-ui-polish-fixes).

### 3.14 XAML design-time preview (active tab + backstage)

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#314-xaml-design-time-preview-active-tab--backstage).

### 3.15 QAT customization + extensible options dialog (Word-Options style)

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#315-qat-customization--extensible-options-dialog-word-options-style).

### 3.16 "Customize the Ribbon" structure page

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#316-customize-the-ribbon-structure-page).

### 3.17 Customization persistence (serialize / restore / Reset)

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#317-customization-persistence-serialize--restore--reset).

### 3.18 QAT/dialog polish batch (context menus, persistence, maximize, layout, hover)

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#318-qatdialog-polish-batch-context-menus-persistence-maximize-layout-hover).

### 3.19 Dropdown proxies (real dropdown that borrows the source's menu)

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#319-dropdown-proxies-real-dropdown-that-borrows-the-sources-menu).

### 3.20 Large-button label: inline dropdown chevron + multi-line ellipsis

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#320-large-button-label-inline-dropdown-chevron--multi-line-ellipsis).

### 3.21 Backstage: footer items, button items, design-time page preview

[Decision, pitfalls and evidence](docs/history/library/01-core-controls.md#321-backstage-footer-items-button-items-design-time-page-preview).

### 3.22 Design-time smart tags / quick actions (XAML designer) — VERIFIED IN VS

[Decision, pitfalls and evidence](docs/history/library/02-designer-and-context-menus.md#322-design-time-smart-tags--quick-actions-xaml-designer--verified-in-vs).

### 3.23 Ribbon Editor dialog (design-time) + tab-preview feasibility

[Decision, pitfalls and evidence](docs/history/library/02-designer-and-context-menus.md#323-ribbon-editor-dialog-design-time--tab-preview-feasibility).

### 3.24 Animation polish batch — all six remaining transitions wired

[Decision, pitfalls and evidence](docs/history/library/02-designer-and-context-menus.md#324-animation-polish-batch--all-six-remaining-transitions-wired).

### 3.25 Ribbon horizontal scroll (tab strip + groups row)

[Decision, pitfalls and evidence](docs/history/library/02-designer-and-context-menus.md#325-ribbon-horizontal-scroll-tab-strip--groups-row).

### 3.26 Modern context menus (ribbon-item + QAT right-click)

[Decision, pitfalls and evidence](docs/history/library/02-designer-and-context-menus.md#326-modern-context-menus-ribbon-item--qat-right-click).

### 3.27 Office 2010 ("Blue") theme — the first gradient theme

[Decision, pitfalls and evidence](docs/history/library/03-office-themes-and-layout.md#327-office-2010-blue-theme--the-first-gradient-theme).

### 3.28 Backstage page-text colour + ribbon focus (RichTextBox) — 2026-07-21

[Decision, pitfalls and evidence](docs/history/library/03-office-themes-and-layout.md#328-backstage-page-text-colour--ribbon-focus-richtextbox--2026-07-21).

### 3.29 Connected-tab body-border cut (2010/2013) — the "notch" — 2026-07-23

[Decision, pitfalls and evidence](docs/history/library/03-office-themes-and-layout.md#329-connected-tab-body-border-cut-20102013--the-notch--2026-07-23).

### 3.30 Backstage Mica pass-through (Modern/2024) — hide, don't blur — 2026-07-23

[Decision, pitfalls and evidence](docs/history/library/03-office-themes-and-layout.md#330-backstage-mica-pass-through-modern2024--hide-dont-blur--2026-07-23).

### 3.31 Office 2024 default (Auto) accent aligned to #2B579A — 2026-07-23

[Decision, pitfalls and evidence](docs/history/library/03-office-themes-and-layout.md#331-office-2024-default-auto-accent-aligned-to-2b579a--2026-07-23).

### 3.32 Modal tabs (Print-Preview mode) — Phase 7 P7.1 — 2026-07-27

[Decision, pitfalls and evidence](docs/history/library/03-office-themes-and-layout.md#332-modal-tabs-print-preview-mode--phase-7-p71--2026-07-27).

### 3.33 Tab merging + group contributions — Phase 7 P7.2/P7.3 — 2026-07-27

[Decision, pitfalls and evidence](docs/history/library/03-office-themes-and-layout.md#333-tab-merging--group-contributions--phase-7-p72p73--2026-07-27).

### 3.34 MDI ⇄ ribbon integration: tab merge + caption merge — MDI M4 — 2026-07-27

[Decision, pitfalls and evidence](docs/history/library/03-office-themes-and-layout.md#334-mdi--ribbon-integration-tab-merge--caption-merge--mdi-m4--2026-07-27).

### 3.35 Quick access toolbar overflow — 2026-07-27

[Decision, pitfalls and evidence](docs/history/library/03-office-themes-and-layout.md#335-quick-access-toolbar-overflow--2026-07-27).
[Shared QAT/Simplified menu scrolling](docs/history/library/11-touch-density-and-gallery-projections.md#overflow-menu-scrolling-and-native-combobox-escape--2026-10-24).
[Below-ribbon full-row overflow](docs/history/library/11-touch-density-and-gallery-projections.md#below-ribbon-qat-overflow--2026-10-24).
[Screen-space-aware independent-consumer placement assertions](docs/history/library/20-release-preparation.md#overflow-popup-screen-space-assertions--2026-10-25).

### 3.36 Selection visuals: the tab-strip-row reflow rule

[Decision, pitfalls and evidence](docs/history/library/03-office-themes-and-layout.md#336-selection-visuals-the-tab-strip-row-reflow-rule).

### 3.37 Splitting Office2024.xaml into Controls.*.xaml parts — 2026-07-27 — ⚗ EXPERIMENTAL

[Decision, pitfalls and evidence](docs/history/library/03-office-themes-and-layout.md#337-splitting-office2024xaml-into-controlsxaml-parts--2026-07-27---experimental).

### 3.38 Office 2007 theme — the last generation, and the one that changed the templates — 2026-07-27

[Decision, pitfalls and evidence](docs/history/library/04-office2007-and-popup-motion.md#338-office-2007-theme--the-last-generation-and-the-one-that-changed-the-templates--2026-07-27).

### 3.39 Stranded menus, take two: the borrow must not hang off `Popup.Closed` — 2026-07-27

[Decision, pitfalls and evidence](docs/history/library/04-office2007-and-popup-motion.md#339-stranded-menus-take-two-the-borrow-must-not-hang-off-popupclosed--2026-07-27).

### 3.40 Chrome polish batch — pressed states, caption glass, and four hijacked tokens — 2026-07-28

[Decision, pitfalls and evidence](docs/history/library/04-office2007-and-popup-motion.md#340-chrome-polish-batch--pressed-states-caption-glass-and-four-hijacked-tokens--2026-07-28).

### 3.41 Two ordering bugs: an Effect painted over, and a FLIP that flashed — 2026-07-28

[Decision, pitfalls and evidence](docs/history/library/04-office2007-and-popup-motion.md#341-two-ordering-bugs-an-effect-painted-over-and-a-flip-that-flashed--2026-07-28).

### 3.42 Every flyout now opens as a whole surface — and the DPI manifest — 2026-07-28

[Decision, pitfalls and evidence](docs/history/library/04-office2007-and-popup-motion.md#342-every-flyout-now-opens-as-a-whole-surface--and-the-dpi-manifest--2026-07-28).

### 3.43 Split button: a vertical arrangement, and halves that acknowledge each other — 2026-07-28

[Decision, pitfalls and evidence](docs/history/library/04-office2007-and-popup-motion.md#343-split-button-a-vertical-arrangement-and-halves-that-acknowledge-each-other--2026-07-28).

### 3.44 The shared easing function was never frozen — 2026-07-28

[Decision, pitfalls and evidence](docs/history/library/04-office2007-and-popup-motion.md#344-the-shared-easing-function-was-never-frozen--2026-07-28).

### 3.45 Proxies never mirrored their source's enabled state — 2026-07-28

[Decision, pitfalls and evidence](docs/history/library/04-office2007-and-popup-motion.md#345-proxies-never-mirrored-their-sources-enabled-state--2026-07-28).

### 3.46 The real Office 2007 application menu — a control that had to sit BEHIND the orb — 2026-07-28

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#346-the-real-office-2007-application-menu--a-control-that-had-to-sit-behind-the-orb--2026-07-28).

### 3.47 Nested popup Escape is a stack, not five independent window handlers — 2026-08-01

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#347-nested-popup-escape-is-a-stack-not-five-independent-window-handlers--2026-08-01).
[Native ComboBox Escape ordering](docs/history/library/11-touch-density-and-gallery-projections.md#overflow-menu-scrolling-and-native-combobox-escape--2026-10-24).

### 3.48 Visual-regression snapshots: the complete theme × DPI matrix — 2026-08-01

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#348-visual-regression-snapshots-the-complete-theme--dpi-matrix--2026-08-01).

### 3.49 Dark/Black variants for every generation — 2026-08-01/02

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#349-darkblack-variants-for-every-generation--2026-08-0102).

### 3.50 Dark live-switch corrections from the 100% showcase pass — 2026-08-01

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#350-dark-live-switch-corrections-from-the-100-showcase-pass--2026-08-01).

### 3.51 First deterministic RTL snapshot slice — 2026-08-01

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#351-first-deterministic-rtl-snapshot-slice--2026-08-01).

### 3.52 Localization foundation + RTL ribbon context menus — 2026-08-02

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#352-localization-foundation--rtl-ribbon-context-menus--2026-08-02).

### 3.53 Customize/Options localization + RTL action snapshot — 2026-08-02

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#353-customizeoptions-localization--rtl-action-snapshot--2026-08-02).

### 3.54 Chrome tooltip localization — 2026-08-02

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#354-chrome-tooltip-localization--2026-08-02).

### 3.55 Live localized default File label — 2026-08-02

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#355-live-localized-default-file-label--2026-08-02).

### 3.56 Localized conventional application-menu footer actions — 2026-08-02

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#356-localized-conventional-application-menu-footer-actions--2026-08-02).

### 3.57 Application-button width now reflows the selection visuals — 2026-08-02

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#357-application-button-width-now-reflows-the-selection-visuals--2026-08-02).

### 3.58 Representative bidirectional content in RTL Backstage — 2026-08-03

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#358-representative-bidirectional-content-in-rtl-backstage--2026-08-03).

### 3.59 Live RTL Backstage rail, slide and title transition — 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#359-live-rtl-backstage-rail-slide-and-title-transition--2026-08-08).

### 3.60 Localization/RTL lab follows the Showcase File-surface policy — 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#360-localizationrtl-lab-follows-the-showcase-file-surface-policy--2026-08-08).

### 3.61 Live RTL popup/window verification closes Phase 6 — 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#361-live-rtl-popupwindow-verification-closes-phase-6--2026-08-08).

### 3.62 Flat-theme application-menu footer buttons retain their outline — 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#362-flat-theme-application-menu-footer-buttons-retain-their-outline--2026-08-08).

### 3.63 Failure-only CI artifacts for cross-machine snapshot diagnosis — 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#363-failure-only-ci-artifacts-for-cross-machine-snapshot-diagnosis--2026-08-08).

### 3.63a Responsive Ribbon Editor + application-menu authoring — VERIFIED IN VS, 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#363a-responsive-ribbon-editor--application-menu-authoring--verified-in-vs-2026-08-08).

[Editor options and Visual Studio verification boundary](docs/history/library/05-application-menu-localization-and-snapshots.md#editor-options-for-feature-parity).

### 3.64 Backstage sheet depth and the 2010 colored caption — 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/05-application-menu-localization-and-snapshots.md#364-backstage-sheet-depth-and-the-2010-colored-caption--2026-08-08).

### 3.65 Repeatable Ribbon message bar — 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#365-repeatable-ribbon-message-bar--2026-08-08).

### 3.66 Dark/Black Backstage rails use generation-matched neutrals â€” 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#366-darkblack-backstage-rails-use-generation-matched-neutrals-â-2026-08-08).

### 3.67 Compact RibbonCheckBox and RibbonRadioButton — 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#367-compact-ribboncheckbox-and-ribbonradiobutton--2026-08-08).

### 3.68 Compact RibbonTextBox — 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#368-compact-ribbontextbox--2026-08-08).

### 3.69 KeyTip resolution is typeable and prefix-free — 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#369-keytip-resolution-is-typeable-and-prefix-free--2026-08-08).

### 3.70 Explicit KeyTips inside arbitrary File-surface content — 2026-08-08

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#370-explicit-keytips-inside-arbitrary-file-surface-content--2026-08-08).

### 3.71 Showcase appearance preferences stay separate from ribbon customization — 2026-08-10

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#371-showcase-appearance-preferences-stay-separate-from-ribbon-customization--2026-08-10).

### 3.72 Customization serializer round-trip and foreign-JSON hardening — 2026-08-10

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#372-customization-serializer-round-trip-and-foreign-json-hardening--2026-08-10).

### 3.73 Reduction thresholds, priority order, and malformed-width coverage — 2026-08-10

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#373-reduction-thresholds-priority-order-and-malformed-width-coverage--2026-08-10).

### 3.74 Visual Studio debugger distorted live-resize performance — 2026-08-10

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#374-visual-studio-debugger-distorted-live-resize-performance--2026-08-10).

[Fractional-DPI caption stability correction, 2026-10-24](docs/history/library/18-window-layout.md#height-resize-caption-stability--2026-10-24).
[Temporary ribbon paint cache during native resizing, 2026-10-24](docs/history/library/18-window-layout.md#native-resize-paint-reuse--2026-10-24).

### 3.75 Phase 8 API review and freeze — 2026-08-10

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#375-phase-8-api-review-and-freeze--2026-08-10).

### 3.76 Repository-native v1 documentation gate — 2026-08-10

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#376-repository-native-v1-documentation-gate--2026-08-10).

### 3.77 NuGet and Showcase identity icon — 2026-08-11

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#377-nuget-and-showcase-identity-icon--2026-08-11).

### 3.78 Office 2007 application-menu open layout stability — 2026-08-11

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#378-office-2007-application-menu-open-layout-stability--2026-08-11).

### 3.79 Source Link and symbol package verification — 2026-08-11

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#379-source-link-and-symbol-package-verification--2026-08-11).

### 3.80 Portable local package output — 2026-08-11

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#380-portable-local-package-output--2026-08-11).

### 3.81 Deterministic package versioning — 2026-08-11

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#381-deterministic-package-versioning--2026-08-11).

### 3.82 NuGet package and clean-consumer release gate — 2026-08-11

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#382-nuget-package-and-clean-consumer-release-gate--2026-08-11).

### 3.83 Final live performance and installed-package pass — 2026-08-11

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#383-final-live-performance-and-installed-package-pass--2026-08-11).

### 3.84 Local v1.0.0 GitHub-release candidate — 2026-08-11

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#384-local-v100-github-release-candidate--2026-08-11).

### 3.85 GitHub v1.0.0 community release — 2026-08-11

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#385-github-v100-community-release--2026-08-11).

### 3.86 Post-v1 custom-control projection and future-theme plans — 2026-08-12

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#386-post-v1-custom-control-projection-and-future-theme-plans--2026-08-12).

### 3.87 RibbonKit Writer functional reference-app plan — 2026-08-12

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#387-ribbonkit-writer-functional-reference-app-plan--2026-08-12).

### 3.87a RibbonKit Writer Luna execution decomposition — 2026-08-20

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#387a-ribbonkit-writer-luna-execution-decomposition--2026-08-20).

### 3.88 Office 2007 opaque and Aero-inspired window-frame plan — 2026-08-12

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#388-office-2007-opaque-and-aero-inspired-window-frame-plan--2026-08-12).

### 3.89 Office 2007 opaque window baseline — reference correction — 2026-08-12

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#389-office-2007-opaque-window-baseline--reference-correction--2026-08-12).

### 3.90 Office 2007 Aero-inspired window-frame prototype — 2026-08-12

[Decision, pitfalls and evidence](docs/history/library/06-messages-release-and-window-frames.md#390-office-2007-aero-inspired-window-frame-prototype--2026-08-12).

### 3.91 RibbonKit-original Glass2007 Backstage prototype — 2026-08-12

[Decision, pitfalls and evidence](docs/history/library/07-backstage-and-crystal-foundation.md#391-ribbonkit-original-glass2007-backstage-prototype--2026-08-12).

### 3.92 Separate Classic2007 Backstage concept — 2026-08-13

[Decision, pitfalls and evidence](docs/history/library/07-backstage-and-crystal-foundation.md#392-separate-classic2007-backstage-concept--2026-08-13).

### 3.93 S7 Office 2007 window-frame final verification — 2026-08-13

[Decision, pitfalls and evidence](docs/history/library/07-backstage-and-crystal-foundation.md#393-s7-office-2007-window-frame-final-verification--2026-08-13).

### 3.94 Classic2007 Backstage orb proxy and seamless design switching — 2026-08-13

[Decision, pitfalls and evidence](docs/history/library/07-backstage-and-crystal-foundation.md#394-classic2007-backstage-orb-proxy-and-seamless-design-switching--2026-08-13).

### 3.95 Office 2010 Backstage begins below the tab headers — 2026-08-13

[Decision, pitfalls and evidence](docs/history/library/07-backstage-and-crystal-foundation.md#395-office-2010-backstage-begins-below-the-tab-headers--2026-08-13).

### 3.96 Office 2010 Backstage tab-strip polish — 2026-08-13

[Decision, pitfalls and evidence](docs/history/library/07-backstage-and-crystal-foundation.md#396-office-2010-backstage-tab-strip-polish--2026-08-13).

### 3.97 Office 2010 Aero-inspired frame prototype — 2026-08-20

[Decision, pitfalls and evidence](docs/history/library/07-backstage-and-crystal-foundation.md#397-office-2010-aero-inspired-frame-prototype--2026-08-20).

### 3.98 Collapsed-group and Classic2007 follow-up fixes — 2026-08-20

[Decision, pitfalls and evidence](docs/history/library/07-backstage-and-crystal-foundation.md#398-collapsed-group-and-classic2007-follow-up-fixes--2026-08-20).

### 3.99 RibbonKit Writer W0-A application scaffold — 2026-08-20

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#399-ribbonkit-writer-w0-a-application-scaffold--2026-08-20).

### 3.100 RibbonKit Writer W0-B document lifetime model — 2026-08-20

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3100-ribbonkit-writer-w0-b-document-lifetime-model--2026-08-20).

### 3.101 RibbonKit Writer W0-C TXT/RTF persistence and recent files — 2026-08-20

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3101-ribbonkit-writer-w0-c-txtrtf-persistence-and-recent-files--2026-08-20).

### 3.102 RibbonKit Writer W0-D shell, Backstage and file-command integration — 2026-08-20

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3102-ribbonkit-writer-w0-d-shell-backstage-and-file-command-integration--2026-08-20).

### 3.103 RibbonKit Writer W1-A formatting command and selection-state engine — 2026-08-20

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3103-ribbonkit-writer-w1-a-formatting-command-and-selection-state-engine--2026-08-20).
[Pending formatting across same-caret clicks, 2026-10-24](docs/history/03-writer-host-integration.md#2026-10-24--same-caret-mouse-click-formatting).

### 3.104 RibbonKit Writer W1-B editing utilities and status state — 2026-08-20

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3104-ribbonkit-writer-w1-b-editing-utilities-and-status-state--2026-08-20).
[Successful search returns focus to the editor, 2026-10-24](docs/history/03-writer-host-integration.md#2026-10-24--search-result-focus).

### 3.105 RibbonKit Writer W1-C editing ribbon integration — 2026-08-21

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3105-ribbonkit-writer-w1-c-editing-ribbon-integration--2026-08-21).

### 3.106 RibbonKit Writer W1-D iconography and first visual-polish candidate — 2026-08-21

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3106-ribbonkit-writer-w1-d-iconography-and-first-visual-polish-candidate--2026-08-21).

### 3.107 RibbonKit Writer W2-A page-settings model — 2026-08-24

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3107-ribbonkit-writer-w2-a-page-settings-model--2026-08-24).

### 3.108 RibbonKit Writer W2-B versioned native persistence — 2026-08-24

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3108-ribbonkit-writer-w2-b-versioned-native-persistence--2026-08-24).

### 3.109 RibbonKit Writer W2-C centred paper editing surface — 2026-08-24

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3109-ribbonkit-writer-w2-c-centred-paper-editing-surface--2026-08-24).

### 3.110 RibbonKit Writer W2-D stable preview, pagination and printing — 2026-08-24

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3110-ribbonkit-writer-w2-d-stable-preview-pagination-and-printing--2026-08-24).

### 3.111 RibbonKit Writer W2-E Page/View ribbon and preview integration — 2026-08-24

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3111-ribbonkit-writer-w2-e-pageview-ribbon-and-preview-integration--2026-08-24).

### 3.111a Writer W2-E modal-preview, typing-performance and print-setup correction — 2026-08-24

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3111a-writer-w2-e-modal-preview-typing-performance-and-print-setup-correction--2026-08-24).

### 3.111b Writer startup paper invariant and document-profile plan insertion — 2026-08-24

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3111b-writer-startup-paper-invariant-and-document-profile-plan-insertion--2026-08-24).

### 3.111c Writer cold-start editing state and ribbon-density correction — 2026-08-24

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3111c-writer-cold-start-editing-state-and-ribbon-density-correction--2026-08-24).

### 3.112 RibbonKit Writer W0-E document profiles and format-transition policy — 2026-08-24

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3112-ribbonkit-writer-w0-e-document-profiles-and-format-transition-policy--2026-08-24).

### 3.113 RibbonKit Writer W0-F New gallery and capability-aware command projection — 2026-08-24

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3113-ribbonkit-writer-w0-f-new-gallery-and-capability-aware-command-projection--2026-08-24).

### 3.114 RibbonKit Writer W2-F margin guides and interactive horizontal ruler — 2026-08-25

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3114-ribbonkit-writer-w2-f-margin-guides-and-interactive-horizontal-ruler--2026-08-25).

### 3.115 RibbonKit Writer W3-A portable images, hyperlinks and date/time — 2026-08-26

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3115-ribbonkit-writer-w3-a-portable-images-hyperlinks-and-datetime--2026-08-26).

### 3.116 RibbonKit Writer W3-B simple FlowDocument table core — 2026-08-26

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3116-ribbonkit-writer-w3-b-simple-flowdocument-table-core--2026-08-26).

### 3.117 RibbonKit Writer W3-C Insert, table interaction and contextual Table Tools — 2026-08-26

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3117-ribbonkit-writer-w3-c-insert-table-interaction-and-contextual-table-tools--2026-08-26).
[Semantic eight-column table picker, 2026-10-24](docs/history/03-writer-host-integration.md#2026-10-24--semantic-table-picker-layout).

### 3.118 RibbonKit Writer structured-object interaction planning correction — 2026-08-27

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3118-ribbonkit-writer-structured-object-interaction-planning-correction--2026-08-27).

### 3.119 RibbonKit Writer W1-E Home formatting completion — 2026-08-27

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3119-ribbonkit-writer-w1-e-home-formatting-completion--2026-08-27).

### 3.120 RibbonKit Writer final formatting/preview polish and W3-D structured-content round-trip — 2026-08-28

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3120-ribbonkit-writer-final-formattingpreview-polish-and-w3-d-structured-content-round-trip--2026-08-28).

### 3.121 RibbonKit Writer W3-E1 structured-context and contextual-state foundation — 2026-08-28

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3121-ribbonkit-writer-w3-e1-structured-context-and-contextual-state-foundation--2026-08-28).

### 3.122 RibbonKit Writer W3-E2a explicit picture selection, Picture Tools and resizing — 2026-08-29

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3122-ribbonkit-writer-w3-e2a-explicit-picture-selection-picture-tools-and-resizing--2026-08-29).

### 3.123 RibbonKit Writer W3-E2b table selection and direct resizing — 2026-08-29

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3123-ribbonkit-writer-w3-e2b-table-selection-and-direct-resizing--2026-08-29).

### 3.124 Writer-promoted RibbonKit friction corrections — 2026-08-29

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3124-writer-promoted-ribbonkit-friction-corrections--2026-08-29).

### 3.125 Showcase Ribbon Lab split and Office 2010 inactive frame continuity — 2026-08-29

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3125-showcase-ribbon-lab-split-and-office-2010-inactive-frame-continuity--2026-08-29).

### 3.126 Localization/RTL separator acceptance surface — 2026-08-30

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3126-localizationrtl-separator-acceptance-surface--2026-08-30).

### 3.127 Live-DPI InRibbonGallery viewport and side-button correction — 2026-08-30

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3127-live-dpi-inribbongallery-viewport-and-side-button-correction--2026-08-30).

### 3.128 Theme-aware scrollbar control and gallery overflow — 2026-08-30

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3128-theme-aware-scrollbar-control-and-gallery-overflow--2026-08-30).

### 3.129 RibbonKit Writer table selection normalization and vertical cell alignment — 2026-08-30

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3129-ribbonkit-writer-table-selection-normalization-and-vertical-cell-alignment--2026-08-30).

### 3.130 RibbonKit Writer alignment range and stable table adorners — 2026-08-30

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3130-ribbonkit-writer-alignment-range-and-stable-table-adorners--2026-08-30).

### 3.131 RibbonKit Writer table-placement persistence — 2026-08-30

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3131-ribbonkit-writer-table-placement-persistence--2026-08-30).

### 3.132 RibbonKit Writer table-adorners under editor zoom — 2026-08-30

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3132-ribbonkit-writer-table-adorners-under-editor-zoom--2026-08-30).

### 3.133 RibbonKit Writer semantic table placement across editing views — 2026-08-31

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3133-ribbonkit-writer-semantic-table-placement-across-editing-views--2026-08-31).

### 3.134 RibbonKit Writer pictured virtual-printer submission — 2026-08-31

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3134-ribbonkit-writer-pictured-virtual-printer-submission--2026-08-31).

### 3.135 RibbonKit Writer W3-E live acceptance closure — 2026-08-31

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3135-ribbonkit-writer-w3-e-live-acceptance-closure--2026-08-31).

### 3.136 RibbonKit Writer W4-A customization and appearance persistence — 2026-08-31

[Decision, pitfalls and evidence](docs/history/02-writer-foundation.md#3136-ribbonkit-writer-w4-a-customization-and-appearance-persistence--2026-08-31).

### 3.137 Editable multipage editing — canceled

Canceled due to bloat. Implementation, dedicated tests and obsolete documentation removed.

### 3.162 RibbonKit Writer expanding Paper default and growing margin guide — 2026-09-15

[Correction and verification](docs/history/02-writer-foundation.md#3162-ribbonkit-writer-expanding-paper-default-and-growing-margin-guide--2026-09-15).

### 3.163 Writer Insert dialog theming — 2026-09-16

[Correction and verification](docs/history/02-writer-foundation.md#3163-writer-insert-dialog-theming--2026-09-16).

### 3.164 Crystal contextual tab study and compact button refinement — 2026-09-21

[Implementation and verification](docs/history/library/07-backstage-and-crystal-foundation.md#3164-crystal-contextual-tab-study-and-compact-button-refinement--2026-09-21).

### 3.165 Crystal Light theme selection — 2026-09-24

[Implementation and verification](docs/history/library/07-backstage-and-crystal-foundation.md#3165-crystal-light-theme-selection--2026-09-24).

### 3.166 Crystal main Showcase presentation — 2026-09-24

[Screenshot finding and focused correction](docs/history/library/07-backstage-and-crystal-foundation.md#3166-crystal-main-showcase-presentation--2026-09-24).

### 3.167 Crystal Light first-phase gaps — 2026-09-24

[Screenshot findings and focused implementation](docs/history/library/07-backstage-and-crystal-foundation.md#3167-crystal-light-first-phase-gaps--2026-09-24).

### 3.168 Crystal Backstage designs and shared split hover — 2026-09-27

[Independent layout entries and theme-token parity](docs/history/library/07-backstage-and-crystal-foundation.md#3168-crystal-backstage-designs-and-shared-split-hover--2026-09-27).

### 3.169 Crystal File hover rim in the shared template — 2026-09-27

[Template and token promotion](docs/history/library/07-backstage-and-crystal-foundation.md#3169-crystal-file-hover-rim-in-the-shared-template--2026-09-27).

### 3.170 Minimized tab shape in the shared template — 2026-09-27

[State-driven tab geometry and Office token parity](docs/history/library/07-backstage-and-crystal-foundation.md#3170-minimized-tab-shape-in-the-shared-template--2026-09-27).

### 3.171 Crystal body-scroll geometry in the shared template — 2026-09-27

[Body-arrow tokens and utility-helper boundary](docs/history/library/07-backstage-and-crystal-foundation.md#3171-crystal-body-scroll-geometry-in-the-shared-template--2026-09-27).

### 3.172 Compact Showcase theme and Backstage choices — 2026-09-27

[View-tab gallery, layout dropdown, and startup selection](docs/history/library/07-backstage-and-crystal-foundation.md#3172-compact-showcase-theme-and-backstage-choices--2026-09-27).

### 3.173 Crystal Acrylic surface transparency — 2026-09-27

[Ribbon body token split and Acrylic-only Crystal opacity](docs/history/library/07-backstage-and-crystal-foundation.md#3173-crystal-acrylic-surface-transparency--2026-09-27).

### 3.174 Optional Acrylic glass treatment across Showcase themes — 2026-09-27

[Shared token overlay, tab and split hover, and opt-in behavior](docs/history/library/07-backstage-and-crystal-foundation.md#3174-optional-acrylic-glass-treatment-across-showcase-themes--2026-09-27).

### 3.175 Crystal translucent Backstage option — 2026-09-27

[Crystal layout templates honor the existing Translucent setting](docs/history/library/07-backstage-and-crystal-foundation.md#3175-crystal-translucent-backstage-option--2026-09-27).

### 3.176 Acrylic hover accent and File wash — 2026-09-27

[Accent-tinted command hover and brighter File hover](docs/history/library/07-backstage-and-crystal-foundation.md#3176-acrylic-hover-accent-and-file-wash--2026-09-27).

### 3.177 Crystal selected-tab bridge — 2026-09-27

[Enable the existing foot and body notch for Crystal](docs/history/library/07-backstage-and-crystal-foundation.md#3177-crystal-selected-tab-bridge--2026-09-27).

### 3.178 Crystal hover tab closes below the header — 2026-09-27

[Shared hover outline tokens without tab or body movement](docs/history/library/07-backstage-and-crystal-foundation.md#3178-crystal-hover-tab-closes-below-the-header--2026-09-27).

### 3.179 Crystal hover and selected tabs share an open lower edge — 2026-09-27

[Connected hover geometry and minimized-tab preservation](docs/history/library/07-backstage-and-crystal-foundation.md#3179-crystal-hover-and-selected-tabs-share-an-open-lower-edge--2026-09-27).

### 3.180 Crystal hover foot clipping — 2026-09-27

[Hover foot stays inside the clipped tab strip](docs/history/library/07-backstage-and-crystal-foundation.md#3180-crystal-hover-foot-clipping--2026-09-27).

### 3.181 Crystal hover uses one translucent surface — 2026-09-27

[Remove the overlapping hover foot while retaining the selected connector](docs/history/library/07-backstage-and-crystal-foundation.md#3181-crystal-hover-uses-one-translucent-surface--2026-09-27).

### 3.182 Crystal hover rounding and accent-tinted QAT glass — 2026-09-27

[Round the measured hover chrome and give the QAT its own shared background token](docs/history/library/07-backstage-and-crystal-foundation.md#3182-crystal-hover-rounding-and-accent-tinted-qat-glass--2026-09-27).

### 3.183 Glass tab hover follows the accent — 2026-09-27

[Remove the fixed blue-white tab hover cast while keeping its quiet opacity](docs/history/library/07-backstage-and-crystal-foundation.md#3183-glass-tab-hover-follows-the-accent--2026-09-27).

### 3.184 Crystal Light MDI Demo integration — 2026-09-27

[Shared MDI tokens and detached Showcase presentation](docs/history/library/08-crystal-integration-and-shared-materials.md#3184-crystal-light-mdi-demo-integration--2026-09-27).

### 3.185 Connected first tab with no File button — 2026-09-27

[Shared header-row QAT or tab inset for hidden application buttons](docs/history/library/08-crystal-integration-and-shared-materials.md#3185-connected-first-tab-with-no-file-button--2026-09-27).

### 3.186 Crystal Light Localization/RTL lab and Backstage templates — 2026-09-28

[Reuse Showcase presentation in the detached lab and localize Crystal Backstage](docs/history/library/08-crystal-integration-and-shared-materials.md#3186-crystal-light-localizationrtl-lab-and-backstage-templates--2026-09-28).

### 3.187 Crystal Light Print Preview host paint — 2026-09-28

[Reuse the shared modal tab and scope preview paint to Showcase](docs/history/library/08-crystal-integration-and-shared-materials.md#3187-crystal-light-print-preview-host-paint--2026-09-28).

### 3.188 Crystal dark palette — 2026-09-28

[Dark token overlay, Showcase materials and focused switching checks](docs/history/library/08-crystal-integration-and-shared-materials.md#3188-crystal-dark-palette--2026-09-28).

### 3.189 Crystal duplicate audit — 2026-09-28

[Keep distinct option lenses and remove the redundant Backstage resource wrapper](docs/history/library/08-crystal-integration-and-shared-materials.md#3189-crystal-duplicate-audit--2026-09-28).

### 3.190 Crystal customization list frames — 2026-09-28

[Round the four list and tree frames in Showcase while retaining native scrolling](docs/history/library/08-crystal-integration-and-shared-materials.md#3190-crystal-customization-list-frames--2026-09-28).

### 3.191 Showcase presentation portability audit — 2026-09-28

[Separate reusable Crystal control styling from optional host effects](docs/history/library/08-crystal-integration-and-shared-materials.md#3191-showcase-presentation-portability-audit--2026-09-28).

### 3.192 Theme-native Office 2007 orb default — 2026-09-28

[Shared token default, explicit override and consumer proof](docs/history/library/08-crystal-integration-and-shared-materials.md#3192-theme-native-office-2007-orb-default--2026-09-28).

### 3.193 Theme-owned no-application header inset and snapshot renewal — 2026-09-28

[Audit zero and rounded-corner insets across themes](docs/history/library/08-crystal-integration-and-shared-materials.md#3193-theme-owned-no-application-header-inset-and-snapshot-renewal--2026-09-28).

### 3.194 Portable application-orb glyph template — 2026-09-28

[Shared orb chrome and live host glyph in the real button and Classic2007 proxy](docs/history/library/08-crystal-integration-and-shared-materials.md#3194-portable-application-orb-glyph-template--2026-09-28).

### 3.195 Shared Crystal control resources — 2026-09-28

[Promote control materials and preserve local popup overrides](docs/history/library/08-crystal-integration-and-shared-materials.md#3195-shared-crystal-control-resources--2026-09-28).

### 3.196 Shared Crystal customization pages — 2026-09-30

[Promote Options visuals, preserve Office density and verify a RibbonKit-only consumer](docs/history/library/08-crystal-integration-and-shared-materials.md#3196-shared-crystal-customization-pages--2026-09-30).

### 3.197 Shared Crystal QAT drawer — 2026-09-30

[Promote QAT paint, geometry and body coordination without the Showcase helper](docs/history/library/08-crystal-integration-and-shared-materials.md#3197-shared-crystal-qat-drawer--2026-09-30).

### 3.198 Minimized Crystal QAT corners above messages — 2026-09-30

[Preserve all four minimized drawer corners without changing Office geometry](docs/history/library/08-crystal-integration-and-shared-materials.md#3198-minimized-crystal-qat-corners-above-messages--2026-09-30).

### 3.199 Shared Crystal message bars — 2026-09-30

[Promote message actions and body rounding without the Showcase adapter](docs/history/library/08-crystal-integration-and-shared-materials.md#3199-shared-crystal-message-bars--2026-09-30).

### 3.200 Shared Crystal application menu — 2026-09-30

[Promote menu paint, responsive geometry and outside-only shadows while preserving host capture](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3200-shared-crystal-application-menu--2026-09-30).

### 3.201 RTL lab bilingual application-menu header — 2026-09-30

[Wrap the lab-owned Save As label through the existing header template](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3201-rtl-lab-bilingual-application-menu-header--2026-09-30).

### 3.202 Application-menu footer at limited viewport height — 2026-09-30

[Bound the shared frame, scroll content and keep captured blur out of measurement](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3202-application-menu-footer-at-limited-viewport-height--2026-09-30).

### 3.203 Application-menu scrollbar clicks preserve the open menu — 2026-09-30

[Exempt scrollbar buttons from command-click dismissal](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3203-application-menu-scrollbar-clicks-preserve-the-open-menu--2026-09-30).

### 3.204 Shared Crystal utility buttons and scrollbars — 2026-09-30

[Promote utility rims and native scrollbar material with scoped overrides](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3204-shared-crystal-utility-buttons-and-scrollbars--2026-09-30).

### 3.205 Customization scrollbar insets and slice 7 live review — 2026-09-30

[Match list/tree clearance by theme and record accepted utility checks](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3205-customization-scrollbar-insets-and-slice-7-live-review--2026-09-30).

### 3.206 Customization scrollbar pixel gaps — 2026-10-01

[Round inset edges consistently and record accepted native scrolling](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3206-customization-scrollbar-pixel-gaps--2026-10-01).

### 3.207 Slice 7 bounded live review complete — 2026-10-01

[Record spacing and DPI-return acceptance for both reviewed themes](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3207-slice-7-bounded-live-review-complete--2026-10-01).

### 3.208 Shared Crystal contextual material and scoped palettes — 2026-10-01

[Replace the Showcase tab subclass and expose an independent generic palette factory](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3208-shared-crystal-contextual-material-and-scoped-palettes--2026-10-01).

### 3.209 Popup border and shadow DPI diagnostics — 2026-10-01

[Observe native popup bounds and distinguish simulated owner DPI from display-scale transitions](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3209-popup-border-and-shadow-dpi-diagnostics--2026-10-01).

### 3.210 Popup margins follow the DPI pixel grid — 2026-10-01

[Keep shared dropdown/split-button layout and shadow clearance on matching rounded margins](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3210-popup-margins-follow-the-dpi-pixel-grid--2026-10-01).

### 3.211 Vertical split hover width and diagnostic cleanup — 2026-10-01

[Align flat Office split-button paint and retire the temporary DPI observer](docs/history/library/09-crystal-menus-scrollbars-and-dpi.md#3211-vertical-split-hover-width-and-diagnostic-cleanup--2026-10-01).

### 3.212 Optional captured backdrops and scoped glass overlays — 2026-10-01

[Provide per-control host capture, scoped Glass ribbon continuations and explicit lifecycle ownership](docs/history/library/10-host-effects-and-keyboard-focus.md#3212-optional-captured-backdrops-and-scoped-glass-overlays--2026-10-01).
[Modern Office ribbon continuation follow-up](docs/history/library/17-glass-continuations.md#modern-office-ribbon-continuations--2026-10-24).

### 3.213 Main Showcase consolidation — 2026-10-01

[Move useful Crystal study demonstrations into the main window and retire the separate preview](docs/history/library/10-host-effects-and-keyboard-focus.md#3213-main-showcase-consolidation--2026-10-01).

### 3.214 Theme gallery clipping and deferred test corrections — 2026-10-01

[Fit Showcase Theme tiles into the strip and correct the RTL fixture and Office 2010 hover contract](docs/history/library/10-host-effects-and-keyboard-focus.md#3214-theme-gallery-clipping-and-deferred-test-corrections--2026-10-01).

### 3.215 Gallery selected-row retention after tab reload — 2026-10-01

[Restore the shared gallery's visible selected row after loading or template replacement](docs/history/library/10-host-effects-and-keyboard-focus.md#3215-gallery-selected-row-retention-after-tab-reload--2026-10-01).

### 3.216 Writer Crystal integration and deferred validation — 2026-10-02

[Writer appearance, shared W glyph and optional-effect integration with unfiltered automated evidence](docs/history/02-writer-foundation.md#3216-writer-crystal-integration-and-deferred-validation--2026-10-02).

### 3.217 Crystal pre-merge scope and resource cleanup — 2026-10-04

[Scoped QAT policy, dynamic capture registration and shared action/Backstage resources](docs/history/library/10-host-effects-and-keyboard-focus.md#3217-crystal-pre-merge-scope-and-resource-cleanup--2026-10-04).

### 3.218 Keyboard focus and application-menu navigation — 2026-10-04

[Shared focus outlines, actionable tab stops and native keyboard activation](docs/history/library/10-host-effects-and-keyboard-focus.md#3218-keyboard-focus-and-application-menu-navigation--2026-10-04).

### 3.219 QAT order, menu traversal and Backstage focus cycling — 2026-10-04

[Order focus independently of painting and traverse flyouts and Backstage actions](docs/history/library/10-host-effects-and-keyboard-focus.md#3219-qat-order-menu-traversal-and-backstage-focus-cycling--2026-10-04).

### 3.220 File-first entry, QAT overflow and Backstage opening focus — 2026-10-04

[Enter the ribbon at File, skip hidden QAT originals and focus Backstage actions](docs/history/library/10-host-effects-and-keyboard-focus.md#3220-file-first-entry-qat-overflow-and-backstage-opening-focus--2026-10-04).
[Overflow arrow-key row navigation](docs/history/library/11-touch-density-and-gallery-projections.md#overflow-arrow-key-row-navigation--2026-10-24).

### 3.221 Active Backstage entry and a single focus outline — 2026-10-04

[Focus the selected Backstage page and avoid duplicate Crystal focus borders](docs/history/library/10-host-effects-and-keyboard-focus.md#3221-active-backstage-entry-and-a-single-focus-outline--2026-10-04).

### 3.222 Animated focus placement and collapsed-group navigation — 2026-10-04

[Follow moving focus targets and enter collapsed-group flyouts with the keyboard](docs/history/library/10-host-effects-and-keyboard-focus.md#3222-animated-focus-placement-and-collapsed-group-navigation--2026-10-04).

### 3.223 Circular Back and application-orb focus — 2026-10-04

[Match focus rings to circular Back buttons, application orbs and Classic2007 return proxies](docs/history/library/10-host-effects-and-keyboard-focus.md#3223-circular-back-and-application-orb-focus--2026-10-04).

### 3.224 Focus outlines follow rendered button surfaces — 2026-10-05

[Measure visible borders and discs for focus placement and corner geometry](docs/history/library/10-host-effects-and-keyboard-focus.md#3224-focus-outlines-follow-rendered-button-surfaces--2026-10-05).

### 3.225 Focus contrast on accent-filled rails and headers — 2026-10-05

[Keep focus visible on Classic Backstage and colored Office 2019 ribbon headers](docs/history/library/10-host-effects-and-keyboard-focus.md#3225-focus-contrast-on-accent-filled-rails-and-headers--2026-10-05).

### 3.226 Shared Compact/Touch density — 2026-10-07

[Inherited density, detached surfaces, adaptive width refresh and live transitions](docs/history/library/11-touch-density-and-gallery-projections.md#3226-shared-compacttouch-density--2026-10-07).

### 3.227 Gallery popup headings and QAT-only command recovery — 2026-10-08

[Shared gallery headings and retained command sources for both customization pages and persistence](docs/history/library/11-touch-density-and-gallery-projections.md#3227-gallery-popup-headings-and-qat-only-command-recovery--2026-10-08).

### 3.228 Grouped Theme gallery with an independent popup width — 2026-10-08

[Native collection-view groups, shared headings and one-row Theme sections](docs/history/library/11-touch-density-and-gallery-projections.md#3228-grouped-theme-gallery-with-an-independent-popup-width--2026-10-08).

### 3.229 Combo-box dropdown copies for QAT and customization — 2026-10-08

[Optional combo icons, source-owned choices and selection, overflow and independent-consumer checks](docs/history/library/11-touch-density-and-gallery-projections.md#3229-combo-box-dropdown-copies-for-qat-and-customization--2026-10-08).
[Overflow choice completion and focus](docs/history/library/11-touch-density-and-gallery-projections.md#overflow-choice-completion-and-focus--2026-10-23)
records the 2026-10-23 shared dismissal correction.

### 3.230 Gallery dropdown copies for QAT and customization — 2026-10-08

[Gallery metadata, native rich-tile borrowing, selection/preview routing and consumer checks](docs/history/library/11-touch-density-and-gallery-projections.md#3230-gallery-dropdown-copies-for-qat-and-customization--2026-10-08).

### 3.231 Native gallery direction changes, popup origin and strip retention — 2026-10-08

[Refresh the complete viewport path after RTL changes and retain the visible row while opening](docs/history/library/11-touch-density-and-gallery-projections.md#3231-native-gallery-direction-changes-popup-origin-and-strip-retention--2026-10-08).

### 3.232 Native gallery dismissal preserves the viewed row — 2026-10-09

[Freeze the strip outside scrolling through native/QAT handoffs and preserve cancellation focus and row](docs/history/library/11-touch-density-and-gallery-projections.md#3232-native-gallery-dismissal-preserves-the-viewed-row--2026-10-09).

### 3.233 Sibling popup opening preserves other gallery rows — 2026-10-09

[Ignore descendant DPI notifications that bubble to the window when popup visuals are attached](docs/history/library/11-touch-density-and-gallery-projections.md#3233-sibling-popup-opening-preserves-other-gallery-rows--2026-10-09).

### 3.234 Combo-copy KeyTips hand control to the choice list — 2026-10-09

[Keep the opener badge, omit choice badges and preserve nested pickers during keyboard handoff](docs/history/library/12-keytips-layout-and-validation.md#3234-combo-copy-keytips-hand-control-to-the-choice-list--2026-10-09).

### 3.235 Touch stacked custom groups keep three rows per column — 2026-10-09

[Wrap extra commands into new columns without increasing the three-row ribbon height](docs/history/library/12-keytips-layout-and-validation.md#3235-touch-stacked-custom-groups-keep-three-rows-per-column--2026-10-09).

### 3.236 Touch horizontal split buttons retain a larger primary action — 2026-10-09

[Keep the primary action wider than the arrow in ribbon groups and QAT copies](docs/history/library/12-keytips-layout-and-validation.md#3236-touch-horizontal-split-buttons-retain-a-larger-primary-action--2026-10-09).

### 3.237 Gallery row scrolling stays aligned after direction reversals — 2026-10-09

[Follow arranged tile rows instead of accumulating viewport-height steps](docs/history/library/12-keytips-layout-and-validation.md#3237-gallery-row-scrolling-stays-aligned-after-direction-reversals--2026-10-09).

### 3.238 Focused local validation and visual scene selection — 2026-10-09

[Select affected regressions and visual scenes while retaining the full CI gate](docs/history/library/12-keytips-layout-and-validation.md#3238-focused-local-validation-and-visual-scene-selection--2026-10-09).

### 3.239 Test suite redundancy review — 2026-10-09

[Remove superseded smoke checks and reuse fixtures for related assertions](docs/history/library/12-keytips-layout-and-validation.md#3239-test-suite-redundancy-review--2026-10-09).

### 3.240 Modern Office glass surfaces and legacy Aero choices — 2026-10-11

[Separate the tab band from the translucent body and retain modern choices across legacy themes](docs/history/library/12-keytips-layout-and-validation.md#3240-modern-office-glass-surfaces-and-legacy-aero-choices--2026-10-11).

### 3.241 Gallery header contrast and balanced section spacing — 2026-10-11

[Pair heading paint, balance section gaps and verify one scrollbar across grouped content](docs/history/library/12-keytips-layout-and-validation.md#3241-gallery-header-contrast-and-balanced-section-spacing--2026-10-11).

### 3.242 Classic Backstage caption and Chart Tools selection — 2026-10-11

[Continue the rail through shared window chrome, release RTL state on close and preserve host-tab selection in the merge demo](docs/history/library/12-keytips-layout-and-validation.md#3242-classic-backstage-caption-and-chart-tools-selection--2026-10-11).

### 3.243 Classic caption icon fade and title continuity — 2026-10-11

[Track the icon slot in title movement and fade its paint with Backstage](docs/history/library/12-keytips-layout-and-validation.md#3243-classic-caption-icon-fade-and-title-continuity--2026-10-11).

### 3.244 Colored QAT split companion and legacy borders — 2026-10-11

[Keep split companions on the accent band and remove colored QAT outlines](docs/history/library/12-keytips-layout-and-validation.md#3244-colored-qat-split-companion-and-legacy-borders--2026-10-11).

### 3.245 Office 2024 neutral and backdrop QAT washes — 2026-10-11

[Strengthen neutral companion contrast and carry alpha washes onto material QAT surfaces](docs/history/library/12-keytips-layout-and-validation.md#3245-office-2024-neutral-and-backdrop-qat-washes--2026-10-11).

### 3.246 Restored QAT-only commands retain caption interaction — 2026-10-11

[Preserve native caption hit testing for retained commands after customization](docs/history/library/12-keytips-layout-and-validation.md#3246-restored-qat-only-commands-retain-caption-interaction--2026-10-11).

### 3.247 QAT visibility and customization viewport rounding — 2026-10-11

[Hide and restore QAT without losing commands, and align the options viewport clip](docs/history/library/12-keytips-layout-and-validation.md#3247-qat-visibility-and-customization-viewport-rounding--2026-10-11).

### 3.248 Glass look over Mica and Acrylic — 2026-10-11

[Use the existing shared glass overlay with either active native backdrop](docs/history/library/12-keytips-layout-and-validation.md#3248-glass-look-over-mica-and-acrylic--2026-10-11).

### 3.249 Groups in QAT with membership collapse — 2026-10-11

[Keep QAT groups collapsed and reuse their native flyout](docs/history/library/12-keytips-layout-and-validation.md#3249-groups-in-qat-with-membership-collapse--2026-10-11).

### 3.250 Custom-group command additions resolve the original QAT source — 2026-10-11

[Preserve native command menus and prevent duplicate QAT entries from custom copies](docs/history/library/12-keytips-layout-and-validation.md#3250-custom-group-command-additions-resolve-the-original-qat-source--2026-10-11).

### 3.251 Gallery ScreenTips follow QAT and custom-group copies — 2026-10-11

[Share gallery titles and descriptions across native galleries and command copies](docs/history/library/12-keytips-layout-and-validation.md#3251-gallery-screentips-follow-qat-and-custom-group-copies--2026-10-11).

### 3.252 Internal hover-suppression bindings use property identity — 2026-10-12

[Resolve shared utility-rim and orb bindings without exposing the internal helper](docs/history/library/12-keytips-layout-and-validation.md#3252-internal-hover-suppression-bindings-use-property-identity--2026-10-12).

### 3.253 Crystal utility snapshots initialize native rendering — 2026-10-12

[Initialize standalone utility captures before measurement and preserve repeatability diagnostics](docs/history/library/12-keytips-layout-and-validation.md#3253-crystal-utility-snapshots-initialize-native-rendering--2026-10-12).

## 4. Workflow / Session Conventions

Use [AGENTS.md](AGENTS.md), [proportional validation](CONTRIBUTING.md#proportional-validation),
and the [WPF workflow skill](.agents/skills/ribbonkit-wpf-workflow/SKILL.md).
Keep §5 as a brief subsystem summary and pointer. The active plan owns its current
slice status and live acceptance; `docs/history/` owns detailed implementation,
automated evidence and pitfalls. Follow the [quick documentation workflow](AGENTS.md#quick-documentation-and-acceptance-updates)
for routine confirmations. Update the plan once, without duplicating the result
here or adding another numbered history/index entry. Add those entries when new
technical evidence warrants them; preserve existing dated records.

### 3.254 Office 2024 Flat theme — 2026-10-12

[Derive light/dark borders and state outlines from the shared Office 2024 templates](docs/history/library/13-flat-theme-variants.md#3254-office-2024-flat-theme--2026-10-12).

### 3.255 Simplified ribbon layout and customization — 2026-10-13

[Source-linked single-row commands, native group access and a separate draft customization page](docs/history/library/14-simplified-ribbon.md#3255-simplified-ribbon-first-layout-slice--2026-10-13).
[Minimum-width reorder-column clipping](docs/history/library/14-simplified-ribbon.md#minimum-width-reorder-column-at-fractional-dpi--2026-10-25)
records the scoped rounding allowance and affected-check selection.

[Native combo editors in original slots](docs/history/library/14-simplified-ribbon.md#native-combo-editors-in-original-slots--2026-10-21), with [current verification and review](docs/15-SIMPLIFIED-RIBBON-PLAN.md#native-combo-editors-in-original-slots--2026-10-21).

[Read-only choice label binding correction](docs/history/library/14-simplified-ribbon.md#read-only-choice-labels--2026-10-22).

[Measured inline clearance and field/divider heights](docs/history/library/14-simplified-ribbon.md#measured-inline-clearance--2026-10-21).

[Shared layout/density motion trial](docs/history/library/14-simplified-ribbon.md#visible-layoutdensity-motion-trial--2026-10-13).

[Simplified defaults in designer authoring](docs/history/library/14-simplified-ribbon.md#simplified-defaults-in-designer-authoring--2026-10-14).

[MDI command defaults and RTL/Writer host dialog integration](docs/history/library/14-simplified-ribbon.md#mdi-rtl-and-writer-host-integration--2026-10-14).

[End-of-feature enabled-state, style-scope and QAT navigation repairs](docs/history/library/14-simplified-ribbon.md#end-of-feature-validation-repairs--2026-10-14).

[Square Small inline actions and toggle buttons](docs/history/library/14-simplified-ribbon.md#square-small-inline-actions--2026-10-21).

[Draft custom-tab/group removal and Classic settings synchronization](docs/history/library/14-simplified-ribbon.md#custom-structure-removal--2026-10-24).

### 3.256 Ribbon capability and user-operation policy — 2026-10-15

[Default-true capability, independent user permissions, binding preservation and locked import scopes](docs/history/library/15-feature-availability.md#3256-ribbon-capability-and-user-operation-policy--2026-10-15).

### 3.257 Toolbox definitions and discovery metadata — 2026-10-15

[Reviewed authoring list, separate package/project discovery, metadata contracts and cache/deployment pitfalls](docs/history/library/02-designer-and-context-menus.md#3257-toolbox-definitions-and-discovery-metadata--2026-10-15).

### 3.258 Dropdown opener paint precedes native popup creation — 2026-10-15

[Preserve pressed feedback and mouse-down activation for dropdown, overflow and collapsed-group openers](docs/history/library/04-office2007-and-popup-motion.md#3258-dropdown-opener-paint-precedes-native-popup-creation--2026-10-15).
[Current acceptance](docs/09-FUTURE-THEMES-PLAN.md#colored-qat-split-and-dropdown-states).

### 3.259 Ribbon-owned lifecycle and QAT relocation presentation — 2026-10-16

[Shared start/progress, inert QAT relocation, held drawing position, seeded body handoff and optional application content animation](docs/history/library/16-host-layout-transitions.md#3259-ribbon-owned-lifecycle-and-qat-relocation-presentation--2026-10-16).

### 3.260 Stable lower QAT and contextual selection geometry — 2026-10-16

[Reserve Flat's lower row and follow contextual header entrance geometry](docs/history/library/13-flat-theme-variants.md#3260-stable-lower-qat-and-contextual-selection-geometry--2026-10-16).

### 3.261 Foreground stays outside decorative shadow effects — 2026-10-17

[Separate shared chrome from text in resting and animated presentations](docs/history/library/16-host-layout-transitions.md#3261-foreground-stays-outside-decorative-shadow-effects--2026-10-17).

### 3.262 Refresh popup text when opening motion settles — 2026-10-17

[Native delayed-sharpening reproduction and one completion text redraw](docs/history/library/04-office2007-and-popup-motion.md#3262-refresh-popup-text-when-opening-motion-settles--2026-10-17).
[Current acceptance](docs/12-RIBBONKIT-WRITER-CONSUMER-FRICTION-LOG.md#rkwf-049--popup-text-sharpens-after-opening).

### 3.263 Shared text refresh after control animation — 2026-10-17

[Shared completion repaint for ribbon text, including both tab layouts](docs/history/library/04-office2007-and-popup-motion.md#3263-shared-text-refresh-after-control-animation--2026-10-17).
[Queued scroll completion ordering and visible-text regression fixtures](docs/history/library/20-release-preparation.md#scroll-completion-repaint-ordering--2026-10-25).

### 3.264 Stable caption and content paint during layout transitions — 2026-10-18

[Continuous caption paint, centered Touch caption foreground, steady mode-change command/lower-QAT ink, header gap coverage and application card decoration](docs/history/library/16-host-layout-transitions.md#3264-stable-caption-and-content-paint-during-layout-transitions--2026-10-18).

### 3.265 Office menu, hover and transition polish — 2026-10-18

[Shared frame/hover polish, stable connected tabs and fade-free caption/backdrop toggles](docs/history/library/13-flat-theme-variants.md#3265-office-menu-hover-and-transition-polish--2026-10-18).
[Current review status](docs/09-FUTURE-THEMES-PLAN.md#office-menu-hover-and-transition-polish).

### 3.266 Persistent Showcase application-menu choice — 2026-10-18

[Keep the existing toggle independent of theme changes](docs/history/library/13-flat-theme-variants.md#3266-persistent-showcase-application-menu-choice--2026-10-18).
[Current evidence](docs/09-FUTURE-THEMES-PLAN.md#persistent-application-menu-choice).

### 3.267 Showcase theme-preferred Backstage layouts — 2026-10-18

[Pair theme selection with a host-owned Backstage design](docs/history/library/13-flat-theme-variants.md#3267-showcase-theme-preferred-backstage-layouts--2026-10-18).
[Current mapping and evidence](docs/09-FUTURE-THEMES-PLAN.md#theme-preferred-backstage-layouts).

### 3.268 Concentric radio indicators at fractional DPI — 2026-10-18

[Keep the selected dot and focus ring centered through density changes](docs/history/library/11-touch-density-and-gallery-projections.md#3268-concentric-radio-indicators-at-fractional-dpi--2026-10-18).

### 3.269 Optional color-preserving QAT icon glow — 2026-10-19

[Shared appearance choice with host-owned selection and persistence](docs/history/library/01-core-controls.md#3269-optional-color-preserving-qat-icon-glow--2026-10-19).
[Current evidence and review](docs/09-FUTURE-THEMES-PLAN.md#qat-icon-appearance-choice).

### 3.270 Adaptive QAT vector colors — 2026-10-19

[Cached, layer-aware contrast adjustment with original artwork fallback](docs/history/library/01-core-controls.md#3270-adaptive-qat-vector-colors--2026-10-19).
[Current evidence and review](docs/09-FUTURE-THEMES-PLAN.md#adaptive-qat-icon-colors).

### 3.271 Gallery copy popup sizing and scrollbar parity — 2026-10-19

[Use the native popup budget and scrollbar style in QAT/custom-group gallery copies](docs/history/library/11-touch-density-and-gallery-projections.md#3271-gallery-copy-popup-sizing-and-scrollbar-parity--2026-10-19).
[Current evidence and review](docs/09-FUTURE-THEMES-PLAN.md#gallery-header-and-section-layout).

### 3.272 Colored Office 2024 captions preserve the ribbon backdrop — 2026-10-19

[Keep the material underlay independent of caption coloring in light and dark 2024 themes](docs/history/library/12-keytips-layout-and-validation.md#3272-colored-office-2024-captions-preserve-the-ribbon-backdrop--2026-10-19).
[Current evidence and review](docs/09-FUTURE-THEMES-PLAN.md#office-glass-iteration).

### 3.273 Themed native text-editor context menus — 2026-10-20

[Style the native editable combo and RibbonTextBox menus without replacing their commands](docs/history/library/02-designer-and-context-menus.md#3273-themed-native-text-editor-context-menus--2026-10-20).
[Current evidence and review](docs/09-FUTURE-THEMES-PLAN.md#text-editor-context-menus).

### 3.274 Grouped combo dropdown sections — 2026-10-21

[Native collection-view sections, themed heading spacing and source-linked combo copies](docs/history/library/11-touch-density-and-gallery-projections.md#3274-grouped-combo-dropdown-sections--2026-10-21).
[Current evidence and review](docs/08-CUSTOM-CONTROL-INTEGRATION-PLAN.md#grouped-combo-dropdowns).

### 3.275 Writer 1.1 host integration — 2026-10-22

[Preferences, shared presentation, document animation and consumer pitfalls](docs/history/03-writer-host-integration.md).

### 3.276 Selected-tab command accessibility — 2026-10-24

[Restore the standard selected-content part while retaining layout and consumer bindings](docs/history/library/19-accessibility.md#3276-selected-tab-command-accessibility--2026-10-24).

### 3.277 Actionable QAT and overflow automation — 2026-10-24

[Forward real command patterns through item peers and retain tab-row QAT discovery](docs/history/library/19-accessibility.md#3277-actionable-qat-and-overflow-automation--2026-10-24).

### 3.278 Source toggle automation completes host actions — 2026-10-25

[Use native click activation for existing Toggle providers while retaining bindings and command targets](docs/history/library/19-accessibility.md#3278-source-toggle-automation-completes-host-actions--2026-10-25).

### 3.279 Backstage page-content automation — 2026-10-25

[Expose native page controls in navigation/page regions while preserving layout and bindings](docs/history/library/19-accessibility.md#3279-backstage-page-content-automation--2026-10-25).

### 3.280 Simplified row automation discovery — 2026-10-25

[Publish the visible native toolbar while preserving Classic item peers and command bindings](docs/history/library/19-accessibility.md#3280-simplified-row-automation-discovery--2026-10-25).

### 3.281 Collapsed opener and minimize accessibility — 2026-10-25

[Name collapsed-group openers and expose the minimize chevron through its existing native activation path](docs/history/library/19-accessibility.md#3281-collapsed-opener-and-minimize-accessibility--2026-10-25).

### 3.282 Shared 1.1 version and API baseline promotion — 2026-10-25

[Decision, pitfalls and evidence](docs/history/library/20-release-preparation.md#3282-shared-11-version-and-api-baseline-promotion--2026-10-25).
[QAT live/frozen raster-position check](docs/history/library/20-release-preparation.md#qat-gallery-raster-position-assertions--2026-10-25)
records the bounded one-pixel test allowance and early CI gate.
[First-Apply fixtures and long matrix deadlines](docs/history/library/20-release-preparation.md#first-apply-fixtures-and-long-matrix-deadlines--2026-10-25)
records shared-state isolation and bounded test-only timeout exceptions.

### 3.283 Office 2021 theme trial - 2026-11-29

[Shared palette, caption, tab and Backstage decisions](docs/history/library/13-flat-theme-variants.md#3283-office-2021-theme-trial--2026-11-29).

### 3.284 WPF Luna Blue Explorer surfaces and frame - 2026-12-26

[Toolbar, File surfaces, selection, caption and frame decisions](docs/history/library/13-flat-theme-variants.md#3284-wpf-luna-blue-explorer-surfaces-and-frame--2026-12-26).
[XP-D preferences, scoped palettes, designer and consumers](docs/history/library/13-flat-theme-variants.md#xp-d-preferences-designer-and-consumers).
[XP-E1 and XP-E2 resource and layout checks](docs/history/library/13-flat-theme-variants.md#xp-e1-and-xp-e2-resource-and-layout-checks).
[XP-E3 and XP-E4 accessibility and validation](docs/history/library/13-flat-theme-variants.md#xp-e3-and-xp-e4-accessibility-and-validation).

## 5. Current State & Next Steps

> Subsystem summary; linked active plans own current slice and acceptance status.
> Counts below are dated results with their stated verification scope.

### Complete

- Library phases 0–8 and the `v1.0.0` GitHub release are complete (§3.85). The checkout
  includes later improvements; the released package is not a claim to contain every
  subsequent repository change.
- Five Office themes and dark/black variants, localization/RTL, KeyTips, customization,
  merge/modal services, design tooling, and package validation have recorded gates.
  Office 2007 S0–S9, including the optional frame and Glass2007/Classic2007 Backstage,
  are complete through §3.94. MDI floating children and caption/tab merging are complete
  (M0/M4); remaining MDI work is listed below.
- Writer W0-A–F, W1-A–D, W2-A–F, W3-A–E, and W4-A are accepted at their recorded scope
  and available hardware. They cover document/profile lifecycle, safe TXT/RTF/native
  persistence, editing, paper/ruler/preview/print, pictures/hyperlinks/tables,
  contextual resizing, and separate Settings/appearance/customization persistence.
  W3-E closes at §3.135; W4-A closes at §3.136.
- Shared consumer corrections and remaining narrower acceptance gates are indexed in
  the [Writer friction log](docs/12-RIBBONKIT-WRITER-CONSUMER-FRICTION-LOG.md).
  “Corrected” does not establish every theme/DPI/RTL gate.

### Remaining or intentionally deferred

- **WPF feature parity:** checkbox and radio Quick Access commands and the configurable
  Backstage rail are recorded in the [WPF improvements plan](docs/22-FUTURE-WPF-IMPROVEMENTS.md).

- **RibbonKit 1.1 acceptance and release:** campaign scope, inherited Writer
  evidence and execution gates are in the
  [acceptance plan](docs/20-V1.1-ACCEPTANCE-AND-RELEASE-PLAN.md).

- **Writer 1.1 host integration:** current focused evidence and remaining live review
  are in the [Writer checkpoint](docs/19-WRITER-HOST-INTEGRATION.md). Overall 1.1
  release acceptance remains separate.

- **Simplified ribbon:** layout/customization evidence and remaining acceptance are in the
  [active plan](docs/15-SIMPLIFIED-RIBBON-PLAN.md#delivery-and-acceptance).

- **Ribbon feature availability:** capability/user-policy implementation and current evidence are in
  the [design plan](docs/16-RIBBON-FEATURE-AVAILABILITY-PLAN.md).

- **Toolbox item definitions:** the follow-on inventory, authoring and package
  review is in the [design plan](docs/17-TOOLBOX-ITEM-DEFINITION-PLAN.md).

- **Ribbon/host animation synchronization:** shared lifecycle, QAT relocation and
  application examples are tracked in the [active plan](docs/18-HOST-LAYOUT-TRANSITION-PLAN.md).

- **Office 2024 Flat:** implementation and visual review status are in the
  [flat theme trial](docs/09-FUTURE-THEMES-PLAN.md#office-2024-flat-trial).

- **Office 2021:** implementation and visual review status are in the
  [theme trial](docs/09-FUTURE-THEMES-PLAN.md#office-2021-reference-direction).

- **Theme gallery review and deferred test follow-up:** implementation and
  automated evidence are in §3.214–§3.215. Native Theme gallery review and the
  bounded scope of the RTL/Office 2010 hover corrections are maintained in the
  [deferred layout list](docs/13-CRYSTAL-PORTABILITY-AND-ORB-PLAN.md#deferred-layout-observations-at-200).
- **Expanding Paper is the default again, by user direction (§3.162).** One native editor
  sits on a centered sheet with fixed page width and minimum page height. The sheet and
  dotted margin guide grow downward with content; preview/print retain physical pagination.

- **Genuine OS IME and production RTL** remain a later paired input/geometry slice.
  W4-B proceeds with expanding-Paper integration/hardening. W4-C includes live
  mixed-monitor/DPI and physical-printer checks; earlier single-display acceptance
  does not close them. W5 remains a distribution decision after sustained use.
- **W1-E:** Home formatting and the corrected Font/Color/Paragraph dialogs have
  automated evidence through §3.119, but live visual reacceptance remains unrecorded.
  Named styles remain unsupported without a complete style/persistence contract.
- **Library:** MDI arrange/cycle commands, full MVVM proof, tabbed mode and persistence
  (M1–M3); Office 2010 Aero live visual approval (§3.97/§3.125); optional designer
  scalar reset actions; richer QAT/custom-control projections and
  future themes. Complete Windows contrast-theme support is not claimed.
- **Touch density:** shared implementation and current verification/acceptance
  are tracked in the [active touch plan](docs/14-TOUCH-DENSITY-PLAN.md#verification-and-acceptance).
- **Modern Office glass:** current scope, evidence and live review are in the
  [glass iteration status](docs/09-FUTURE-THEMES-PLAN.md#office-glass-iteration).
- **Gallery headers and spacing:** current evidence and native review are in the
  [gallery header status](docs/09-FUTURE-THEMES-PLAN.md#gallery-header-and-section-layout).
- **Text-editor context menus:** shared theming and focused evidence are in the
  [text-menu status](docs/09-FUTURE-THEMES-PLAN.md#text-editor-context-menus).
- **Classic Backstage caption and merge demo:** current evidence and remaining
  live review are in the [caption status](docs/09-FUTURE-THEMES-PLAN.md#classic-backstage-caption-continuation).
- **Colored QAT split/dropdown states:** focused evidence and live review are in
  the [QAT status](docs/09-FUTURE-THEMES-PLAN.md#colored-qat-split-and-dropdown-states).
- **Restored QAT-only command interaction:** focused evidence and native click review
  are in the [customization follow-up](docs/09-FUTURE-THEMES-PLAN.md#qat-only-commands-after-customization).
- **QAT visibility and options layout:** menu behavior, focused evidence and live
  review are in the [current status](docs/09-FUTURE-THEMES-PLAN.md#qat-visibility-and-options-layout).
- **Groups in QAT:** permanent membership collapse, focused evidence and remaining
  live review are in the [group QAT status](docs/08-CUSTOM-CONTROL-INTEGRATION-PLAN.md#group-qat-implementation-and-acceptance).
- **Custom-group commands in QAT:** menu ownership and duplicate prevention are in
  the [current status](docs/08-CUSTOM-CONTROL-INTEGRATION-PLAN.md#custom-group-command-copies-in-qat).
- **Grouped combo dropdowns:** section headings, copied views and the Font sample
  are tracked in the [current status](docs/08-CUSTOM-CONTROL-INTEGRATION-PLAN.md#grouped-combo-dropdowns).
- **Gallery ScreenTips:** source descriptions, copy propagation and live hover review
  are in the [current status](docs/08-CUSTOM-CONTROL-INTEGRATION-PLAN.md#gallery-screentips).
- **Crystal portability and Office 2007 orb defaults:** use the
  [active plan's status and acceptance table](docs/13-CRYSTAL-PORTABILITY-AND-ORB-PLAN.md#current-status-and-acceptance)
  for slice progress, remaining live review and deferred issues. Shared work
  covers the theme-following orb/glyph hook, control materials, customization,
  QAT/message/application-menu chrome, utility/native-scrollbar material and
  contextual material/scoped palettes and optional host effects. Detailed evidence
  remains in §3.189–§3.215.
  Update current acceptance in the
  plan only; do not append each confirmation to this summary. Writer's Crystal
  appearance and W-glyph migration are implemented (§3.216); the active plan's
  Writer row owns its remaining live acceptance.

- Automatic `Icons.xaml` discovery remains best-effort; the manual browser is the
  fallback for no match, ambiguity, inaccessible paths or parse failure.

### Verification checkpoint

- Latest Writer/Crystal integration and unfiltered solution evidence: §3.216
  (2026-10-02). The linked history separates automated checks from remaining live gates.
- Earlier recorded full solution gate: §3.128 (2026-08-30),
  Release build with zero warnings/errors; RibbonKit 392/392, Writer 439/439, visual
  1/1 covering 63 approved images. These are historical counts, not today's inventory.
- Earlier full/focused results and acceptance limits remain in the
  [checkpoint ledger](docs/history/verification-checkpoints.md) and numbered history.
  Rerun proportionate checks before claiming current results.
