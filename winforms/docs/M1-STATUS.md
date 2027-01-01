# M1 native foundation evidence

Status: **implementation available for review; M1 acceptance remains open**.
Date: 2026-10-26. Branch: `codex/Ribbonkit-Winform`. Base commit:
`cf1b942a1ec707538084a51202b03ad68d9be33e`; the user committed the original native
foundation as `300c741` (Ribbon Winform First Commit). The popup-width, disabled
input/window-activation and keyboard-focus-cue follow-ups are uncommitted. The agent has not pushed,
published or merged these changes.
The WPF runtime/build/CI are unchanged.

Current native theme evidence and remaining VS, physical input/IME, UIA,
mixed-monitor and human appearance gates are tracked in the
[themes ledger](THEMES-PLAN.md#current-status-and-review-ledger).

The [Luna Blue integration review](LUNA-BLUE-PLAN.md#l7-verification) records
designer and package checks and outstanding Visual Studio, hardware,
accessibility and owner review.

Current Application Menu evidence and pending VS, hardware, accessibility and
human review gates are tracked in the [Application Menu checkpoint](APPLICATION-MENU-PLAN.md#wpf-hover-parity-follow-up---2026-11-03).

Current native frame geometry review and its separate VS, hardware, accessibility
and native top-edge capture limits are tracked in the
[geometry plan](GEOMETRY-CONSOLIDATION-PLAN.md#seventeenth-session-frames-and-shadows-2026-11-05).

The [designer checkpoint](DESIGNER-AUTHORING.md) records the pending Visual
Studio review of the Control Samples layout.
The [group dialog launcher checkpoint](DESIGNER-AUTHORING.md#group-dialog-launchers)
records the live designer selection, the confirmed runtime click and the glyph colors.
Live Visual Studio authoring of the
[editor preload property](M2-STATUS.md#optional-native-editor-preloading) is
also pending.

Office 2007 Backstage header text is editable under **Edit Backstage → Backstage → Office 2007 header**.
STA tests cover both designer previews, generated property assignments, the empty
header layout and Orb hit testing in Office 2007, and File/Back hit testing in
Office 2010. The Visual Studio designer round trip and pointer check are pending.

The Aero frame clips overlapping native child windows at its inner edge. STA
resize tests cover Office 2010 Solid and Office 2007 Acrylic, including restoring
application-owned child shapes. Live pointer-driven resize review is pending.

The implementation uses independent .NET 10 projects in this subtree, an ordinary
Form, component collections, a native layout/paint/input pipeline, ToolStrip popup
windows and a public Windows COM UIA bridge. The provisional public API remains
Unshipped. Initial scope is Office2024 light, Compact, LTR and immediate transitions.

## Environment

- SDK 10.0.401; .NET desktop runtime 10.0.12; x64; Windows build 10.0.26300.
- Intel Core Ultra 7 255H, 16 logical processors; Balanced power plan.
- One reported display, 1920 x 1200; actual control DPI 120 (125%). No OS scale was changed.
- Visual Studio Community 2026 18.10.2 is installed. Design projects use
  Microsoft.WinForms.Designer.SDK 1.6.0. Current native authoring evidence and
  pending review are tracked in [the designer checkpoint](DESIGNER-AUTHORING.md).

## Acceptance ledger

Rows correspond to [the plan's F1-F12 gates](../../docs/21-NATIVE-WINFORMS-PLAN.md#7-implementation-ready-m1-work-package).
Passed describes the named automated scope; Partial does not close the full gate.

| Gate | Result and evidence | Remaining scope |
| --- | --- | --- |
| F1 build/API/package | Passed: normal Debug/Release builds; XML documentation and public API analyzer checks; local pack. Isolated source/cache restore outside checkout, consumer build and external input/UIA execution. Package contains runtime/XML, MIT notices and design server DLL; no runtime WPF/SDK dependency. | Public API is provisional; packaging does not prove designer loading. |
| F2 pure selection | Passed: adapted WPF selector cases plus native caller priority/fixed-group/tie behavior. Original file hashes and adaptations are in the reference record. | No WPF test result is counted as native evidence. |
| F3 layout | Passed for bounded automated scope: width decrease/increase, reduction, fixed policies, residual/tab scrolling and focus reveal, stable repeated snapshots, font/text invalidation, ownership and visibility. Three real-HWND resize sweeps completed. | Human appearance and genuine DPI movement are F9/F10. |
| F4 commands/binding | Passed: PerformClick/order/disabled rules; handler detach/disposal; real mouse, Enter, Space, KeyTips, external Invoke/Toggle; two-way BindingSource in independent consumer. Checked state survives tab switch, resize, collapsed popup and reopen. | No editor/IME/native touch scope is implied. |
| F5 popups/lifetime | Partial: cancellation/reopen, model removal, ribbon hiding/Form disposal, repeat dropdown/group cycles, nested Escape and focus return, outside press preserving content focus. | Human opener re-click, movement/resize and edge-placement review remain. See the dated activation follow-up for automated window-switch coverage. |
| F6 keys/KeyTips | Passed for native automated scope: Alt release, F10 toggle, tab/command tips, Escape, arrows, Home/End, Tab/Shift+Tab, F6, disabled skipping, scrolling focus reveal; prefix/conflict/non-Latin and 80-item resolution cases. Both test host and package consumer pass. | Badge appearance is part of F9. Complex nested containers and multiple ribbons per Form are outside this slice. |
| F7 accessibility | Partial. The [2026-12-13 review](#f7-accessibility-review) records native patterns, focus and event coverage on .NET 10 and .NET 11. | Manual review and the listed platform differences remain open. Narrator is outside scope. |
| F8 designer | Partial: Content metadata, serialization, typed editors and custom Edit Ribbon client/protocol/server are implemented. Current evidence and acceptance: [designer checkpoint](DESIGNER-AUTHORING.md). | Scope-specific review and remaining limits live in the checkpoint; broader designer authoring is outside this increment. |
| F9 appearance/DPI | Partial: native Form captures at actual 125% inspected at 1080, 420 and 260 widths; medium-row widths/icon slots/text starts and large-label first line covered at synthetic 96/120/144/192 DPI and varying fonts. Four equal-radius fill/stroke corner pixel checks pass at those scales. | Human review at actual 100/125/150/200%, hover/press/checked/focus, popup edges and WPF reference comparison remains. Synthetic DPI does not close this gate. |
| F10 monitor boundary | Unavailable: one display reported. | Genuine mixed-scale monitor movement has not run. No hardware limitation has been accepted as a substitute. |
| F11 independent consumer | Passed bounded runtime scope: package-only app with its own Form, image, BindingSource and handlers; same external UIA, keyboard, mouse and nested-popup actions. No Showcase reference/helpers or internal-access grant. | Package designer authoring follows F8; human/native display review follows F9/F10. |
| F12 baseline/stability | Partial: ten launches, three 30-second sweeps, 100 dropdown and 100 collapsed-group cycles plus ten nested cycles; raw timings/resource checkpoints retained. No unhandled exception or stranded popup in completed workloads. | Human drag responsiveness, extended idle resource plateau and any performance budget remain unaccepted. Initial timings precede the final icon-clipping refinement. No animation/frame-rate claim. |

Automated evidence: the combined 57-case Release suite and package checks passed.
Final review then corrected a cached UIA group's parent after its tab became
inactive; the new focused HWND/provider regression also passed (58 distinct
cases verified, not a claimed single 58-case run). Focused alignment checks passed
after measurement and drawing were changed to matching GDI text-padding flags.
The original aggregate package run preceded that one-line inactive-provider correction;
the new case is covered in-process and broader external inactive-provider review
remains part of F7.

Popup-width follow-up, 2026-10-26: five focused Debug checks passed for single-column
row paint/hit bounds at two font sizes, multi-column separation, and normal versus
two-axis overflow sizing. The existing popup-lifetime regression and separate-process
native UIA/mouse/keyboard scenario also passed. Native popup capture at actual
120 DPI (125%) confirmed a 136 x 106 surface, five-pixel right inset and no unused
scrollbar gutter; checked and hover images were inspected. The normal Debug solution
build and a fresh isolated Debug package consumer also passed with the updated
popup implementation. These checks are
separate from the earlier aggregate runs and do not close the broader F8-F10 gates.

Disabled interaction/window-activation follow-up, 2026-10-26: three new disabled
input/render regressions failed before the fix and passed afterward. The focused
Debug run passed nine cases including the existing popup layout/lifetime checks.
Disabled rows in both strip and popup receive no hover/pressed/focus paint flags,
do not capture the mouse or execute, and the default renderer ignores contradictory
interaction flags. Native 120-DPI disabled-hover/pressed captures were inspected.
The native popup-dismissal reproduction failed while another process was genuinely
foreground, then passed after the fix: normal dropdown and complete nested stack
dismiss without restoring focus; opening nested popups does not dismiss their
parent; another Form in the same process also dismisses without losing its focus.
The existing external input/UIA and keyboard scenarios passed. A fresh isolated
Debug package consumer passed the cross-process/nested dismissal cases. Same-process
second-Form coverage belongs to the native test host. No full suite, Release run,
or additional hardware-DPI review was performed for this bounded correction.

Keyboard-focus-cue follow-up, 2026-10-26: the new regressions reproduced unwanted
mouse focus outlines. Seven new cases pass in a 16-case focused Debug run including
the related disabled-input and popup layout/lifetime checks. The normal Debug
solution builds with zero warnings/errors. Separate-process screen checks pass
for the native host and a fresh isolated package consumer: click retains UIA focus
without an outline, keyboard navigation restores it, pointer motion preserves it,
and Tab/F6 entry, assistive SetFocus, mouse/keyboard popup opening and nested Escape
returns have the expected cues. The existing Alt/F10/navigation scenarios also
pass in both apps. Native screen crops were inspected. An initial probe stalled on
a rapid second click at the same document point; using a different document point
completed the probe without a runtime focus workaround. No full suite, Release
run or additional hardware scale was exercised; M1 acceptance remains open.

## Alignment and rendering decisions

The engine owns row pitch, group caption height, medium column width and leading
icon slots. Neighbouring medium labels have the same text origin, including rows
without an image. Large labels share a first-line origin. Fonts expand row/body
metrics instead of inheriting a fixed clipped height. Main strip and popups use
the same content rectangles. Image drawing, including disabled images, is scaled
and clipped to its icon slot so it cannot bleed into neighbouring rows.

Collapsed flyouts now measure visible command extents, excluding strip-only
caption/trailing space. Single-column row painting, focus, hit targets and UIA
bounds fill the usable popup width. Scrollbar space uses actual DPI metrics and
is reserved only for overflow, including interaction between the two scrollbars.
Multi-column group geometry is retained.

Disabled targets are excluded from mouse interaction, and both default and custom
renderers receive inert interaction state. A disabled toggle can retain its actual
checked indication; it gains no hover, pressed or focus feedback.

Focus cues are shared library input state, separate from logical/native focus and
UIA HasKeyboardFocus. Pointer presses hide the cue; supported keyboard navigation,
Alt/F10 KeyTips and explicit assistive SetFocus show it. Pointer motion alone does
not hide a keyboard cue. Popup opening and focus restoration inherit that state,
so a mouse-opened popup has no automatic first-row outline and keyboard dismissal
returns a visible cue to its opener. Default and custom renderers receive the same
cue policy through the existing paint context; no public API was added.

Popup windows now observe native activation changes as well as the owner's Form
events and surface focus changes. A deferred check uses the real
[foreground window](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getforegroundwindow),
because [thread-local keyboard focus](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getfocus)
can still identify an inactive popup. The owner or any live popup in the same
stack is allowed; switching to a different window closes the stack without focus
restoration. The observer belongs to each disposable popup window; no timer or
application-owned dismissal handler is needed.

The rounded painter samples one canonical quadrant and mirrors coverage. Pixel
symmetry checks cover the candidate native implementation, not a correction to
.NET/GDI rounded-rectangle helpers. Native edge-join/appearance acceptance remains
open. Mica and animations have not been enabled.

## Initial measurements

These are instrumented native paint-completion proxies, not compositor/display
latency, a WPF comparison or a cold-cache study. The workload has 32 commands,
five groups and two tabs. Resize uses a 33 ms WinForms timer; normal dropdown
measurement shows one expanded group and collapsed measurement shows all five.

- Startup: first observed process-age-to-ready 855 ms; subsequent nine launches
  approximately 342 ms median, 283-497 ms range. Managed-entry warm median 272 ms.
- Resize: 637/635/632 timed updates in three 30-second sweeps. UI-thread work
  medians 17.4/19.7/20.3 ms, p95 30.7/34.8/43.2 ms, maxima 61.2/101.1/99.2 ms.
  Paint interval p95 approximately 57-60 ms; maxima 88-93 ms. These timer/paint
  intervals do not establish smooth animation. No motion is implemented.
- Warm popup medians/p95/max: dropdown 49.4/62.1/69.9 ms; collapsed group
  55.7/70.8/97.1 ms; ten nested openings 44.3/48.2/48.6 ms.
- Separate first-open probe: dropdown 117.4 ms, collapsed group 57.7 ms. It uses
  a fresh process; it is distinct from the warmed 100-cycle distributions.
- During the warmed popup checkpoints GDI/USER counts stayed at 25/31, with
  total handles 371-372. After Form disposal and GC: GDI 22, USER 14, total
  handles 364; managed bytes about 0.61 MB versus 1.09 MB at initial warm-up.
  Private bytes rose from 12.4 MB to 39.3 MB before GC, then 35.5 MB. This short
  workload shows no sustained GDI/USER growth; it does not establish leak freedom.

One benchmark setup failed after the completed resize sweeps: a monitor tracking
limit kept the normal-dropdown opener collapsed. The successful resize evidence
was retained; only popup measurement was retried after explicitly keeping that
group expanded. The earlier outside-press test also hit the popup rather than
uncovered document space; correcting the test geometry passed without adding a
focus workaround. These failures are not concealed as successful whole runs.

## Local artifacts and reproducibility

Ignored local evidence is under `TestResults/`: `validation-release.log`,
`validation-inactive-provider.log`,
`baseline/startup.json`, `baseline/native-baseline.json` (completed resize plus
the recorded fixture failure), `baseline/native-popups.json`,
`baseline/first-popups.json` and `visual/native-*-120dpi.png`.
The popup-width follow-up adds `visual/popup-width/` (test-runner DPI 96) and
`visual/popup-width-native/popup-{checked,hover}-120dpi.png` (native PMv2 window).
`popup-width-consumer-path.txt` records the fresh package consumer location.
The disabled/activation correction adds `disabled-before.log`,
`disabled-popup-focused.log`, `disabled-popup-native.log`,
`disabled-popup-package.log`, `disabled-popup-consumer-path.txt`, and
`visual/popup-disabled/popup-disabled-{hover,pressed}-120dpi.png`.
The focus-cue correction adds `focus-cues-{before,focused,build,native,keyboard,package,package-keyboard}.log`,
`focus-cues-consumer-path.txt`, and `visual/focus-{test-host,package-consumer}/`.
The external package consumer's retained temporary path is printed in the log.

From this folder's parent (`winforms/`), `eng/Test-Native.ps1 -Configuration Release -Package`
rebuilds, tests, packs and runs a fresh isolated package consumer.
`eng/Measure-Baseline.ps1` executes the full baseline; `-Scope Startup` or
`-Scope Popups` isolates unfinished measurement work. No passed workload needs
repeating without a relevant change or unresolved concern.
Capture the native popup alone with `dotnet run --project tests/RibbonKit.WinForms.NativeTests -- --capture-popups TestResults/visual/popup-width-native`.
Run just window-switch dismissal with `dotnet run --project tests/RibbonKit.WinForms.NativeTests -- --popup-dismissal`;
append `--app <consumer.exe>` for the package consumer. The normal native validation
script now includes this scope.
Run native screen/input focus checks with `dotnet run --project tests/RibbonKit.WinForms.NativeTests -- --focus-cues TestResults/visual/focus-test-host`;
append `--app <consumer.exe>` for an independent consumer. This scope is also in
the normal native validation script.

Next human review: open `RibbonKit.WinForms.sln`, use the sample's normal Debug
Form, then complete F8 and the applicable F5/F7/F9 native cases. Reopen VS and the
package consumer designer; edit/reorder/remove tab/group/item collections,
resources, events and binding; verify one-step undo/redo and save/reopen/build.
Showcase review, 2026-10-26: the user reported that the current Showcase is going
well and explicitly authorized the next slice. Continue with the bounded
[M2A split-button work](M2-STATUS.md); the remaining M1 gates above stay open and
are not implied to have passed by that Showcase review.

On 2026-12-05, the user confirmed that the new Report child works in the
Designer Sample MDI workspace.
Native MDI designer review remains open in Visual Studio. Open the packaged
Designer Sample's `MdiDocumentForm` in the designer, edit the child form and
its `RibbonMergeSource`, then save and reopen the form.
Live pointer and visual review for the themed MDI frame remains open for normal
and minimized documents with Solid and Mica.

The Showcase MDI checks at 120 DPI on .NET 10 and .NET 11 verify that maximized
cycling paints the incoming layered editor on Mica and Acrylic and that the
scrollbar meets the restored child's painted right and bottom insets. Focused
motion tests verify that merging follows the tab-content animation setting for
both the arriving header and changes to groups on the selected tab.

## Feature availability and user permissions (2026-12-11)

The seven independent `CanUser` properties default to true. Native menus,
shortcuts and customization pages honor them, including profiles staged before
a permission changes. Host configuration and saved-profile restoration remain
available through the public properties and command catalog.

`IsSimplifiedRibbonEnabled` controls availability per Ribbon. Disabling it
closes Simplified popups and displays Classic. Re-enabling it applies the
latest `LayoutMode` request and retained Simplified choices. Showcase exposes
the eight settings under **Options → Feature Availability**.

The live Showcase review covered the Classic fallback, Simplified restoration,
and removal and return of the minimize chevron. Visual Studio Properties-window
serialization and live review of the rest of the permission matrix remain open.

Debug built for .NET 10 and .NET 11. All 13 feature-policy cases passed on both
targets, and the Showcase persistence probe restored Simplified after saving
while Classic was displayed. The VSTest connection timed out, so the focused
cases ran directly in process. The broader .NET 10 selection passed 91 of 92.
The popup-focus case passed in isolation and failed at the same assertion in a
batch against the earlier Release binaries.

Options hides Customize Ribbon and Quick Access Toolbar according to
`CanUserCustomizeRibbon` and `CanUserCustomizeQuickAccess` respectively.
Changing either setting refreshes an open dialog and keeps pending edits
available on re-enable. Cancel discards unapplied edits on hidden pages as
well. The .NET 10 Debug build and all 28 focused policy, Simplified Ribbon,
and Options cases passed using the in-process runner.
On 2026-12-11, the user confirmed the Quick Access Toolbar page visibility
behavior in WinForms Options.

## Horizontal wheel and touch panning (2026-12-13)

Horizontal wheel input scrolls the tab strip, docked ribbon body or minimized
tab flyout under the pointer. Small deltas move the live viewport directly,
with physical left and right preserved in RTL. Windows touch pans stay on
their starting viewport, use pixel offsets and cancel pending command presses.
Scrollable built-in menus, gallery popups and overflow lists pan vertically.

Normal Debug builds passed for .NET 10 and .NET 11. The 13 focused cases
passed on both targets using the in-process runner. They cover native wheel
message routing, RTL, minimized body scrolling, pan state, and scroll-button
and overflow behavior. Physical touchpad and touchscreen review remains open.
Windows touch injection could not send a contact from the verification process.

Small scroll steps now move and clip the retained gallery strip in both the
docked and minimized ribbon body. Position-only movement reuses the built-in
tile layout and the custom presenter's current content. The regression
reproduced the redundant layout rebuild in both body hosts before the fix.
Debug builds and 51 focused gallery and scrolling cases passed on .NET 10 and
.NET 11 via the in-process runner. Live touchpad smoothness remains open.

## F7 accessibility review

2026-12-13 on `codex/feature-parity`, starting at `c421f4d`. See the
[gap analysis, implementation sequence and reproduction commands](ACCESSIBILITY.md).
The earlier M1 counts above describe the original foundation only.

| Evidence | .NET 10 | .NET 11 |
| --- | --- | --- |
| Normal Debug WinForms solution, SDK 11.0.100 | Built | Built |
| New accessibility STA cases | 8/8 | 8/8 |
| Focused regression set, including the eight new cases | 273/274 | 273/274 |
| Separate-process `--accessibility` checks | 16/16 | 16/16 |

The combined solution build reported 127 warnings and zero errors. VSTest
timed out connecting to testhost. The focused run used direct invocation of
compiled xUnit Fact and InlineData cases through the local STA runner. The
selection covered provider lifetime and COM boundaries, feature permissions,
File and Backstage, options, Quick Access, Simplified, modal and minimized
modes, galleries, editor and split geometry, scrolling, touch input routing
and localization. This was neither a full-suite run nor a VSTest pass.

The sole failure on both runtimes was the Mica case in
`Office2007BackstageTests.Opaque_workspace_retains_native_pages_host_material_preference_and_both_return_paths`,
line 143. The same opacity assertion failed against a separate Debug build of
the unmodified `c421f4d` runtime. The solid case passed. The later designer
and stabilization review below resolves the conflicting test expectation.

The external client discovered the ribbon, checkbox role/help, shared QAT
three-state value, radio selection and selection event, editor Value, tab
scroll percentage, gallery selection container and split primary action.
It also verified keyboard focus and a focus event, split popup discovery,
collapse and focus return, a minimize structure event, application-menu
activation and discovery of native Backstage content after a page switch.
The focus test observes AutomationFocusChanged. A separate subscription to
the HasKeyboardFocus property did not reliably deliver a callback. No claim
is made for that property event.

**Remaining acceptance**

- Review live traversal and focus with a Windows inspection client across
  QAT placements, both directions, nested overflow, custom gallery presenters,
  minimized and modal transitions, and policy changes with cached elements.
- Check native application-menu row identities and Backstage selection with
  target clients. The menu retains its native accessible-object path. Backstage
  exposes buttons, a selected description and the active pane. It does not
  implement WPF's navigation Selection/SelectionItem contract. Custom presenter
  scroll percentages depend on information the presenter interface does not supply.
- Actual Visual Studio designer use, physical touchpad/touch input, mixed-DPI
  movement and human accessibility acceptance were not performed. Narrator
  remains out of scope. No accessibility certification is implied.

## Designer and stabilization review (2026-12-13)

**Edit Ribbon** exposes the eight feature switches on the Ribbon root,
icon appearance under Quick Access Toolbar, and accessibility text on
supported items. The existing tab animation choice remains on the root.
Preview and commit use the same setting values. A missing option in a draft
keeps its authored value. The designer serializes the requested layout so a
temporary Classic fallback can survive a save and reopen without losing the
Simplified preference.

The Office 2007 opacity test conflicted with the native control repaint fix
in `c8cf25d`. With animations off, a solid host uses no drawing layer. An
effective material backdrop uses one whole-workspace layer at alpha 255,
leaving the page area unlayered. The test now checks these conditions as
well as page retention and both return paths. Rendering is unchanged.

**Automated evidence**

Normal Debug builds succeeded on .NET 10 and .NET 11. The combined build
reported 127 warnings. On each target, 396 of 397 cases passed in the initial
VSTest selection. The new test assumed that LayoutMode would report Simplified
while disabled. After correcting the expectation and adding CodeDOM coverage,
96 of 96 focused cases passed on each target, including the corrected case,
Undo/Redo, stale drafts, feature policies, accessibility, scrolling and Mica.
The full 397-case selection was not repeated. External UI Automation passed
root discovery and all 16 checks on both targets. The refreshed Designer
Sample built on both targets and its packaged runtime, client, protocol and
designer server assemblies matched their Debug outputs.

On 2026-12-13 the user confirmed that the feature switches, QAT icon appearance,
tab animation and accessibility options were present in both Visual Studio
editors. This confirmation covers discovery of those four option groups.

**Live Visual Studio checks still open**

1. In Designer Sample, request Simplified and then disable it in Edit Ribbon.
   Verify Classic appears. Save, reopen and re-enable the feature. Verify
   Simplified returns with the same command placements.
2. Change a permission, choose a QAT icon appearance, and give a button
   an accessible name and description. Verify Cancel discards the draft,
   then apply and exercise Undo/Redo. Reopen and check the generated settings.
3. At runtime, check the colored QAT, a disabled user action and the button
   name and help in a Windows accessibility inspector. Confirm that the
   caption and ScreenTip still display their original text.

## Editor accent and title bar (2026-12-13)

On the Ribbon root, **Appearance** now offers **Accent color** and
**Color title bar**. Both persist on the ribbon so changes to a built-in
theme or dark mode can reapply the authored colors. Reset preserves the
application palette. Explicit form caption and Aero tint settings take
precedence. The Designer Sample initializes its gallery and toggle from
the authored settings.

Debug builds and 159 focused VSTest cases passed on each of .NET 10 and
.NET 11. Coverage included detached preview, CodeDOM assignments, Undo/Redo,
reset, dark palettes, older caption gradients and the sample controls.
The refreshed Designer Sample built on both targets. The .NET Framework
designer client resolved the color dropdown, accepted an RGB value and
reset it to Empty.

On 2026-12-13 the user confirmed that the accent selector and title bar
coloring work in both the WinForms and WPF editors. This completes the
editor parity slice.
