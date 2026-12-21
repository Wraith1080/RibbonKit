using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Shell;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Automation.Peers;
using RibbonKit.Animation;
using RibbonKit.Automation;
using RibbonKit.Layout;

namespace RibbonKit.Controls;

/// <summary>
/// The strip that hosts <see cref="Ribbon.QuickAccessItems"/>. When the items need more room than
/// the strip is allowed, the ones that don't fit move into an overflow flyout behind a » button,
/// like Office.
/// </summary>
/// <remarks>
/// <para>
/// Whether overflow can happen at all is decided by the width the placement gives the toolbar.
/// Below the ribbon the strip uses the full available row width before overflowing.
/// In the tab-strip row and the title bar it competes with the tabs and the window title, so the
/// ribbon caps it at <see cref="Ribbon.QuickAccessMaxWidth"/> and the overflow button appears as
/// soon as that cap is reached.
/// </para>
/// <para>
/// The flyout shows PROXIES rather than the real buttons: a WPF element has one visual parent, and
/// the real ones are still in the strip. Proxying is how the quick access toolbar already mirrors
/// ribbon commands (design notes §3.19), so the overflow menu reuses that machinery — and it
/// proxies the ORIGINAL command, not the QAT proxy, to avoid proxy-of-proxy chains.
/// </para>
/// </remarks>
[System.ComponentModel.ToolboxItem(false)]
[System.ComponentModel.DesignTimeVisible(false)]
public class RibbonQuickAccessToolBar : ItemsControl
{
    internal const string OverflowButtonPartName = "PART_OverflowButton";
    internal const string OverflowPopupPartName = "PART_OverflowPopup";
    internal const string OverflowHostPartName = "PART_OverflowHost";

    private static readonly DependencyPropertyKey HasOverflowPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(HasOverflow),
            typeof(bool),
            typeof(RibbonQuickAccessToolBar),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the read-only <see cref="HasOverflow"/> dependency property.</summary>
    public static readonly DependencyProperty HasOverflowProperty = HasOverflowPropertyKey.DependencyProperty;

    private RibbonQuickAccessPanel? _panel;
    private ToggleButton? _overflowButton;
    private Popup? _overflowPopup;
    private ItemsControl? _overflowHost;
    private OverflowMenuScroller? _overflowScroller;
    private PopupDismissHelper? _dismiss;
    private bool _overflowUpdatePending;
    private bool _focusLastOnOpen;
    private int _overflowFocusRequest;

    // Flyout proxy per quick-access item, kept for the toolbar's lifetime. See GetOrCreateEntry:
    // rebuilding these per open strands borrowed drop-down menus.
    private readonly Dictionary<FrameworkElement, FrameworkElement> _entries = new();

    static RibbonQuickAccessToolBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(RibbonQuickAccessToolBar),
            new FrameworkPropertyMetadata(typeof(RibbonQuickAccessToolBar)));
    }

    /// <summary>Initializes the interactive QAT surface.</summary>
    public RibbonQuickAccessToolBar() => RibbonPopupInteraction.SetSuppressHover(this, false);

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() =>
        new RibbonCommandItemsAutomationPeer(this, AutomationControlType.ToolBar);

    /// <summary>Whether one or more items currently don't fit and live in the overflow flyout.</summary>
    public bool HasOverflow => (bool)GetValue(HasOverflowProperty);

    /// <summary>
    /// The ribbon whose quick access items this strip shows. Set by the ribbon for every placement,
    /// including the title bar — where the toolbar is hosted by the window, outside the ribbon's
    /// visual tree, so it cannot be found by walking up.
    /// </summary>
    internal Ribbon? Owner { get; set; }

    // The simplified body reuses the source-linked overflow lifecycle, independently of QAT membership.
    internal bool IsSimplified { get; set; }

    /// <inheritdoc />
    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        base.OnContextMenuOpening(e);
        if (!IsSimplified || e.Handled || ContextMenu is not null || Owner is not { } owner) return;
        FrameworkElement? target = owner.ResolveCommandControl(e.OriginalSource as DependencyObject);
        e.Handled = true;
        var menu = owner.CreateRibbonContextMenu(target);
        RibbonPopupMotion.SuppressNativeContextMenuAnimationForOpen(menu);
        menu.IsOpen = true;
    }
    internal Dictionary<FrameworkElement, RibbonGroup> SimplifiedGroups { get; } = new();

    /// <summary>The chevron that opens the overflow flyout, exposed for the KeyTip service.</summary>
    internal ToggleButton? OverflowButton => _overflowButton;

    /// <summary>The currently-realized proxy entries inside the open overflow flyout.</summary>
    internal IEnumerable<FrameworkElement> OverflowEntries =>
        _overflowHost?.Items.OfType<FrameworkElement>() ?? Enumerable.Empty<FrameworkElement>();

    /// <summary>Whether <paramref name="element"/> currently has a zero-sized strip slot.</summary>
    internal bool IsOverflowed(UIElement element) =>
        _panel?.OverflowedChildren.Contains(element) == true;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        CloseOverflow();
        _overflowScroller?.Dispose();
        _overflowScroller = null;
        if (_overflowHost is not null) _overflowHost.PreviewKeyDown -= OnOverflowHostKeyDown;
        _dismiss?.OnClosed();
        _panel?.RestoreOverflowFocus();
        _panel = null;
        base.OnApplyTemplate();

        if (_overflowPopup is not null)
        {
            _overflowPopup.Opened -= OnOverflowOpened;
            _overflowPopup.Closed -= OnOverflowClosed;
        }

        _overflowButton = GetTemplateChild(OverflowButtonPartName) as ToggleButton;
        _overflowPopup = GetTemplateChild(OverflowPopupPartName) as Popup;
        _overflowHost = GetTemplateChild(OverflowHostPartName) as ItemsControl;
        if (_overflowHost is not null) _overflowHost.PreviewKeyDown += OnOverflowHostKeyDown;
        if (_overflowHost is not null && GetTemplateChild("PART_OverflowScrollViewer") is ScrollViewer viewer)
            _overflowScroller = new OverflowMenuScroller(viewer, _overflowHost);

        // The flyout is StaysOpen=True and dismissed explicitly, like every other RibbonKit popup.
        // With WPF's own light-dismiss, clicking the » button a SECOND time does nothing visible:
        // the popup's mouse capture closes it on mouse-DOWN (clearing IsChecked), then the button's
        // click sets IsChecked back to true and it reopens. Excluding the button from the dismiss
        // walk leaves its own toggle as the single owner of open/close.
        _dismiss = _overflowButton is null
            ? null
            : new PopupDismissHelper(_overflowButton, () => _overflowPopup, CloseOverflow, () =>
            {
                if (_overflowButton is { IsVisible: true, IsEnabled: true }) _overflowButton.Focus();
            });

        if (_overflowPopup is not null)
        {
            _overflowPopup.Opened += OnOverflowOpened;
            _overflowPopup.Closed += OnOverflowClosed;
        }
    }

    /// <inheritdoc />
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled || _overflowButton?.IsKeyboardFocusWithin != true || e.Key is not (Key.Down or Key.Up)) return;
        bool last = e.Key == Key.Up;
        if (_overflowPopup is { IsOpen: true }) QueueOverflowFocus(last);
        else
        {
            _focusLastOnOpen = last;
            OpenOverflow();
        }
        e.Handled = true;
    }

    private void QueueOverflowFocus(bool last)
    {
        var popup = _overflowPopup;
        int request = ++_overflowFocusRequest;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            // A dismiss, reopen or template replacement supersedes this realization request.
            if (request != _overflowFocusRequest || !ReferenceEquals(popup, _overflowPopup) || popup?.IsOpen != true) return;
            var candidates = OverflowEntries.Where(entry => entry.IsEnabled && entry.IsVisible);
            foreach (var entry in last ? candidates.Reverse() : candidates)
            {
                if (entry.Focus() || entry.MoveFocus(new TraversalRequest(last ? FocusNavigationDirection.Last : FocusNavigationDirection.First))) break;
            }
        }));
    }

    private void OnOverflowHostKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Handled || Keyboard.Modifiers != ModifierKeys.None || e.Key is not (Key.Down or Key.Up)
            || _overflowPopup is not { IsOpen: true } || Keyboard.FocusedElement is not ButtonBase focused
            || _overflowHost?.IsAncestorOf(focused) != true) return;

        var rows = OverflowEntries.Where(entry => entry.IsEnabled && entry.IsVisible).ToArray();
        int current = Array.FindIndex(rows, row => row.IsKeyboardFocusWithin);
        // An open child owns its own keys, including editors in borrowed groups.
        if (current < 0 || rows[current] is RibbonDropDownButton { IsDropDownOpen: true }) return;

        int direction = e.Key == Key.Down ? 1 : -1;
        for (int step = 1; step <= rows.Length; step++)
        {
            var next = rows[(current + step * direction + rows.Length) % rows.Length];
            if (next.Focus() || next.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)))
            {
                next.BringIntoView();
                break;
            }
        }
        // Handle before dropdown/group row openers interpret Up/Down as a
        // ribbon-button request to enter their submenu. Forward/Enter stay native.
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        _panel?.RestoreOverflowFocus();
        base.OnItemsChanged(e);

        // Retained QAT-only commands are logical children of Ribbon. On re-add they can
        // inherit false from that parent instead of true from the caption's visual host.
        // Mark each item explicitly so Windows routes caption input to WPF. Reset also
        // reaches this path when ItemsSource is attached or customization is restored.
        foreach (FrameworkElement item in Items.OfType<FrameworkElement>())
            item.SetCurrentValue(WindowChrome.IsHitTestVisibleInChromeProperty, true);

        // The flyout's contents are a SNAPSHOT taken when it opened, so any change to the toolbar
        // makes it stale. That matters most for "Remove from Quick Access Toolbar" invoked on an
        // entry inside the flyout: the command would otherwise stay listed and still clickable,
        // and the strip behind it wouldn't reflow until the flyout was dismissed. Closing is the
        // honest answer — reopening shows the real state.
        //
        // Deferred to Background so the collection change finishes dispatching first: closing can
        // make a drop-down entry return its borrowed menu items, and §3.19's rule is never to
        // reparent a menu item mid-dispatch.
        if (_overflowPopup is { IsOpen: true })
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)CloseOverflow);
        }
    }

    /// <summary>
    /// Called by <see cref="RibbonQuickAccessPanel"/> from its measure pass with the current
    /// overflow state.
    /// </summary>
    /// <remarks>
    /// The flag is published on the DISPATCHER, not inline: it drives the overflow button's
    /// visibility, and setting it during the panel's own measure would invalidate layout from
    /// inside layout. Posting it lets the current pass finish and the next one settle.
    /// </remarks>
    internal void OnOverflowChanged(RibbonQuickAccessPanel panel, bool hasOverflow)
    {
        _panel = panel;

        if (hasOverflow == HasOverflow || _overflowUpdatePending)
        {
            return;
        }

        _overflowUpdatePending = true;
        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            (Action)(() =>
            {
                _overflowUpdatePending = false;
                bool current = IsSimplified
                    ? _panel?.OverflowedChildren.Any(child => child.Visibility == Visibility.Visible && child is not RibbonGroupSeparator) == true
                    : _panel is { OverflowedChildren.Count: > 0 };
                SetValue(HasOverflowPropertyKey, current);

                // Items came back into the strip while the flyout was open — close it rather than
                // leave a menu of commands that are now visible right next to it.
                if (!current && _overflowPopup is { IsOpen: true })
                {
                    _overflowPopup.IsOpen = false;
                }
            }));
    }

    private void OnOverflowOpened(object? sender, EventArgs e)
    {
        _dismiss?.OnOpened();
        FrameworkElement? surface = _overflowPopup?.Child is AdornerDecorator decorator
            ? decorator.Child as FrameworkElement
            : _overflowPopup?.Child as FrameworkElement;

        if (_overflowHost is null)
        {
            return;
        }

        var entries = new List<object>();

        if (_panel is not null && Owner is { } ribbon)
        {
            foreach (UIElement child in _panel.OverflowedChildren)
            {
                if (child is FrameworkElement element)
                {
                    if (element is not RibbonGroupSeparator && element.Visibility == Visibility.Visible)
                        entries.Add(GetOrCreateEntry(ribbon, element));
                }
            }
        }

        // Anything no longer in the toolbar at all can go; anything merely back in the strip is
        // kept, because it will very likely overflow again on the next resize.
        PruneEntries();
        foreach (FrameworkElement entry in entries.OfType<FrameworkElement>())
            entry.SetValue(RibbonOverflowMenu.ParentSurfaceProperty, surface);

        _overflowHost.ItemsSource = entries;
        _overflowScroller?.Open(_overflowButton ?? (FrameworkElement)this, surface);

        // Unfold the whole flyout surface, like every other RibbonKit popup (§3.42). Done here
        // rather than through RibbonPopupMotion because this control already owns the popup's
        // Opened handler — the attached behaviour exists only for flyouts that have no such hook.
        // Order does not matter: the transition runs on the Border, independent of the items just
        // assigned above.
        // The AdornerDecorator is infrastructure for KeyTips, not the visible flyout surface.
        // Keep motion targeted at its Border child so PlayFlyoutOpen fades the chrome and slides
        // the padded content, preserving §3.42's no-clipping invariant.
        RibbonMotion.PlayFlyoutOpen(surface, RibbonAnimationAction.DropdownMenu);
        // Click, Enter/Space and KeyTips use the same focus handoff as the arrow keys.
        // Defer until the newly assigned proxy controls have their native templates/layout.
        QueueOverflowFocus(_focusLastOnOpen);
        _focusLastOnOpen = false;
    }

    /// <summary>
    /// Returns the flyout proxy for a quick-access item, creating it on first use and REUSING it
    /// forever after.
    /// </summary>
    /// <remarks>
    /// Reuse is not an optimisation, it is a correctness requirement. A drop-down or split proxy
    /// BORROWS its source's menu items while its flyout is open and returns them when that flyout
    /// closes (design notes §3.19 — a <c>RibbonMenuItem</c> is a single-parent element, so borrowing
    /// is the only option). Rebuilding the proxies on every open meant a proxy could be discarded
    /// while it still held the borrowed items: they were never returned, the SOURCE menu was left
    /// permanently empty, and every later open showed an empty popup — a bare rounded panel. That
    /// is exactly the symptom, and it only appeared after a few opens because the first borrow is
    /// what strands the items.
    /// </remarks>
    private FrameworkElement GetOrCreateEntry(Ribbon ribbon, FrameworkElement item)
    {
        if (_entries.TryGetValue(item, out FrameworkElement? existing))
        {
            return existing;
        }

        // Proxy the ORIGINAL command where there is one — a proxy of a QAT proxy would mirror the
        // mirror, and the catalog deliberately refuses to build those.
        FrameworkElement source = Ribbon.GetQuickAccessSource(item) ?? item;
        FrameworkElement entry = ribbon.CreateCommandProxy(source, RibbonControlSize.Medium);
        if (IsSimplified)
        {
            Ribbon.MirrorCommandPresentation(entry, item);
            entry.SetBinding(Ribbon.SimplifiedCommandGroupProperty, new System.Windows.Data.Binding
            { Source = item, Path = new PropertyPath(Ribbon.SimplifiedCommandGroupProperty) });
        }
        entry.SetValue(RibbonOverflowMenu.IsEntryProperty, true);

        entry.HorizontalAlignment = HorizontalAlignment.Stretch;

        // The dropdown's menu-row grid stretches to put its arrow at the trailing
        // edge. Other entries keep their primary icon/label aligned to the start.
        entry.SetValue(HorizontalContentAlignmentProperty,
            entry is RibbonDropDownButton and not RibbonSplitButton ? HorizontalAlignment.Stretch : HorizontalAlignment.Left);

        // Remember which quick-access item this stands for, so a right-click inside the flyout can
        // offer "Remove from Quick Access Toolbar" for the REAL item rather than for this proxy.
        if (!IsSimplified) Ribbon.SetQuickAccessOverflowItemInternal(entry, item);
        if (entry is RibbonGroupQuickAccessProxy)
            entry.SetBinding(KeyTip.KeysProperty, new System.Windows.Data.Binding
            {
                Source = item,
                Path = new PropertyPath("(0)", KeyTip.KeysProperty),
            });

        // ⚠ Enabled state comes from the STRIP ITEM, not from the source. CreateCommandProxy wires a
        // fresh proxy to its SOURCE (§3.45), which is right for a strip proxy but one hop short
        // here: the strip item can also be disabled by PARKING (Ribbon.IsCommandParked, for a merged
        // command that has stepped out), and the merge service only ever sets that flag on elements
        // in QuickAccessItems — this entry is not one of them, so it stayed enabled while its twin
        // in the strip greyed. Binding to the item this entry STANDS FOR picks up both reasons at
        // once, and any future third reason for free. It replaces the binding CreateCommandProxy
        // installed, deliberately: content and behaviour still come from the source, only the
        // enabled state is delegated.
        entry.SetBinding(
            IsEnabledProperty,
            new System.Windows.Data.Binding(nameof(IsEnabled)) { Source = item });

        // Picking a command closes the flyout, like a menu. A split button isn't a ButtonBase — its
        // primary part raises RibbonSplitButton.Click — and a drop-down opener must NOT close it,
        // since opening its menu is the whole point.
        switch (entry)
        {
            case RibbonSplitButton split:
                split.Click += OnOverflowEntryInvoked;
                split.MenuItemInvoked += OnOverflowMenuItemInvoked;
                break;
            case RibbonDropDownButton dropDown:
                dropDown.MenuItemInvoked += OnOverflowMenuItemInvoked;
                break;
            case RibbonOptionQuickAccessProxy:
                break;
            case ButtonBase button:
                button.Click += OnOverflowEntryInvoked;
                break;
        }

        _entries[item] = entry;
        return entry;
    }

    private void PruneEntries()
    {
        if (Owner is not { } ribbon)
        {
            return;
        }

        foreach (FrameworkElement item in _entries.Keys.ToList())
        {
            if (Items.Contains(item))
            {
                continue;
            }

            if (_entries[item] is RibbonDropDownButton stale)
            {
                // Never drop a proxy still holding a borrowed menu — send the items home first,
                // closing the proxy's dropdown if it is (or still thinks it is) open.
                stale.EnsureBorrowedItemsReturned();
            }

            _entries.Remove(item);
        }
    }

    private void OnOverflowClosed(object? sender, EventArgs e)
    {
        _overflowScroller?.Close();
        _overflowFocusRequest++;
        _focusLastOnOpen = false;
        _dismiss?.OnClosed();

        // Close any entry menu still open AND make sure its BORROWED items go home. Testing
        // IsDropDownOpen here is not enough: the flyout closing UNLOADS the entries, and WPF then
        // coerces the entry's own popup shut without that travelling back to IsDropDownOpen — so a
        // dropdown or split entry the user had just opened would read as "still open", the close we
        // asked for would be a no-op the popup never sees, and the items borrowed from the source
        // would be stranded in the proxy. The source menu then stays EMPTY for the rest of the
        // session, which is why clicking the ORIGINAL button in the ribbon opened onto nothing.
        // EnsureBorrowedItemsReturned drives the return itself instead of hoping for a Closed.
        foreach (FrameworkElement entry in _entries.Values)
        {
            if (entry is RibbonDropDownButton dropDown)
            {
                dropDown.EnsureBorrowedItemsReturned();
            }
        }

        // The entries themselves are kept — see GetOrCreateEntry for why rebuilding is unsafe.
    }

    private void OnOverflowEntryInvoked(object sender, RoutedEventArgs e)
    {
        if (sender is RibbonSplitButton { HasTogglePrimary: true }) return;
        OnOverflowMenuItemInvoked(_overflowHost?.IsKeyboardFocusWithin == true);
    }

    private void OnOverflowMenuItemInvoked(bool returnFocus)
    {
        CloseOverflow();
        if (!returnFocus) return;
        var window = Window.GetWindow(this);
        var focusAtClose = Keyboard.FocusedElement;
        // Closing the containing popup unloads its focused entry. Keep keyboard
        // navigation on a visible opener after native popup teardown. A newer
        // open/close or a host command's focus choice takes precedence.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (_overflowPopup is { IsOpen: true }
                || _overflowButton is not { IsVisible: true, IsEnabled: true }) return;
            if (Keyboard.FocusedElement is null || ReferenceEquals(Keyboard.FocusedElement, window)
                || ReferenceEquals(Keyboard.FocusedElement, focusAtClose)
                || Keyboard.FocusedElement is DependencyObject focused && _overflowHost?.IsAncestorOf(focused) == true)
                _overflowButton.Focus();
        }));
    }

    // Always closes through the BUTTON's IsChecked, never the popup's IsOpen: the two are bound
    // two-way, and driving the popup directly would leave the button stuck looking pressed.
    /// <summary>Opens the overflow through its toggle, keeping button and popup state synchronized.</summary>
    internal void OpenOverflow()
    {
        if (_overflowButton is not null)
        {
            _overflowButton.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
        }
        else if (_overflowPopup is not null)
        {
            _overflowPopup.SetCurrentValue(Popup.IsOpenProperty, true);
        }
    }

    /// <summary>Closes the overflow through its toggle, keeping button and popup state synchronized.</summary>
    internal void CloseOverflow()
    {
        _overflowFocusRequest++;
        _focusLastOnOpen = false;
        if (_overflowButton is not null)
        {
            _overflowButton.SetCurrentValue(ToggleButton.IsCheckedProperty, false);
        }
        else if (_overflowPopup is not null)
        {
            _overflowPopup.SetCurrentValue(Popup.IsOpenProperty, false);
        }
    }
}
