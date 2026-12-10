using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace RibbonKit.Controls;

/// <summary>
/// Explicit light-dismiss for RibbonKit flyouts. RibbonKit popups use
/// <c>StaysOpen=True</c> so that WPF's popup mouse-capture (the source of endless
/// close/reopen races on the opener button) never engages. This helper supplies the
/// dismissal instead: while a flyout is open, any mouse press outside the owner and
/// popup, window deactivation, window move/resize, or Esc closes it.
/// </summary>
internal sealed class PopupDismissHelper : IDisposable
{
    // Several StaysOpen flyouts can be nested on the same owner window (most visibly a
    // drop-down inside the QAT overflow). Routed-event handler order follows subscription order,
    // so without an explicit stack the older OUTER helper sees Escape first, closes its host and
    // marks the event handled before the newer INNER helper can close its own popup. The inner
    // StaysOpen popup may then outlive its unloaded owner and leave this handler subscribed,
    // swallowing Escape for every later flyout until the process exits.
    private static readonly ConditionalWeakTable<Window, List<PopupDismissHelper>> OpenStackByWindow = new();

    private readonly FrameworkElement _owner;
    private readonly Func<Popup?> _getPopup;
    private readonly Action _close;
    private readonly Action _closeImmediately;
    private readonly Action? _afterEscape;
    private readonly bool _dismissOnFocusOutside;
    private Window? _window;
    private Ribbon? _quickAccessRibbon;
    private int _openVersion;
    internal bool DismissedByOutsidePress { get; private set; }

    // Moving an open flyout's anchor with a render-only glide would leave its
    // native popup window at the final layout position until the next placement pass.
    internal static bool HasOpenPopupWithin(FrameworkElement surface)
    {
        var window = GetHostWindow(surface);
        return window is not null && OpenStackByWindow.TryGetValue(window, out var stack)
            && stack.Any(helper => helper._getPopup()?.IsOpen == true
                && (ReferenceEquals(surface, helper._owner) || surface.IsAncestorOf(helper._owner)));
    }

    // Snapshot ownership before closing anything: a parent's close can unload
    // nested owners or return borrowed content to a different tree.
    internal static void DismissOpenPopupsWithin(FrameworkElement surface)
    {
        var window = GetHostWindow(surface);
        var stack = window is not null && OpenStackByWindow.TryGetValue(window, out var open)
            ? open.ToArray() : Array.Empty<PopupDismissHelper>();
        var owned = stack.Where(helper => helper._getPopup()?.IsOpen == true
            && BelongsToSurface(helper, surface, stack)).Reverse().ToArray();
        foreach (var helper in owned)
        {
            if (helper._getPopup() is not { IsOpen: true } popup) continue;
            if (popup.Child is { } child) CloseNativePopupsWithin(child);
            helper._closeImmediately();
        }
        CloseNativePopupsWithin(surface);
    }

    // Deferred QAT relocation must retain the old ownership snapshot even after
    // reparenting, and must not close a popup opened again by a newer request.
    internal static Action CaptureDismissalWithin(FrameworkElement surface, Window window)
    {
        var stack = OpenStackByWindow.TryGetValue(window, out var open) ? open.ToArray() : [];
        var owned = stack.Where(helper => helper._getPopup()?.IsOpen == true && BelongsToSurface(helper, surface, stack))
            .Reverse().Select(helper => (Helper: helper, Popup: helper._getPopup()!, Version: helper._openVersion)).ToArray();
        var native = new List<Action>();
        CaptureNative(surface);
        foreach (var entry in owned) if (entry.Popup.Child is { } child) CaptureNative(child);
        return () =>
        {
            foreach (var close in native) close();
            foreach (var entry in owned)
                if (entry.Helper._openVersion == entry.Version && ReferenceEquals(entry.Helper._getPopup(), entry.Popup) && entry.Popup.IsOpen)
                    entry.Helper._closeImmediately();
        };

        void CaptureNative(DependencyObject node)
        {
            if (node is ComboBox { IsDropDownOpen: true } combo)
            {
                bool closed = false;
                EventHandler handler = (_, _) => closed = true;
                combo.DropDownClosed += handler;
                native.Add(() =>
                {
                    combo.DropDownClosed -= handler;
                    if (!closed && combo.IsDropDownOpen) combo.SetCurrentValue(ComboBox.IsDropDownOpenProperty, false);
                });
            }
            if (node is FrameworkElement { ContextMenu: { IsOpen: true } menu })
            {
                bool closed = false;
                RoutedEventHandler handler = (_, _) => closed = true;
                menu.Closed += handler;
                native.Add(() =>
                {
                    menu.Closed -= handler;
                    if (!closed && menu.IsOpen) menu.SetCurrentValue(ContextMenu.IsOpenProperty, false);
                });
            }
            if (node is not (Visual or Visual3D)) return;
            for (int index = 0; index < VisualTreeHelper.GetChildrenCount(node); index++)
                CaptureNative(VisualTreeHelper.GetChild(node, index));
        }
    }

    private static bool BelongsToSurface(PopupDismissHelper helper, FrameworkElement surface,
        PopupDismissHelper[] stack)
    {
        var visited = new HashSet<PopupDismissHelper>();
        while (visited.Add(helper))
        {
            if (IsWithin(helper._owner, surface)
                || surface is Ribbon ribbon && ReferenceEquals(helper._quickAccessRibbon, ribbon)) return true;
            // A nested opener can live in a separate native popup tree. Follow
            // the outer popup's registered owner, including title-bar QAT copies.
            var parent = stack.LastOrDefault(candidate => !ReferenceEquals(candidate, helper)
                && candidate._getPopup() is { IsOpen: true, Child: { } child }
                && IsWithin(helper._owner, child));
            if (parent is null) return false;
            helper = parent;
        }
        return false;
    }

    private static void CloseNativePopupsWithin(DependencyObject node)
    {
        // ComboBox uses WPF capture rather than a registered dismiss helper.
        if (node is ComboBox { IsDropDownOpen: true } combo)
            combo.SetCurrentValue(ComboBox.IsDropDownOpenProperty, false);
        if (node is FrameworkElement { ContextMenu: { IsOpen: true } menu })
            menu.SetCurrentValue(ContextMenu.IsOpenProperty, false);
        if (node is not (Visual or Visual3D)) return;
        var children = Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(node))
            .Select(index => VisualTreeHelper.GetChild(node, index)).ToArray();
        foreach (var child in children) CloseNativePopupsWithin(child);
    }

    public PopupDismissHelper(FrameworkElement owner, Func<Popup?> getPopup, Action close, Action? afterEscape = null,
        bool dismissOnFocusOutside = false, Action? closeImmediately = null)
    {
        _owner = owner;
        _getPopup = getPopup;
        _close = close;
        _closeImmediately = closeImmediately ?? close;
        _afterEscape = afterEscape;
        _dismissOnFocusOutside = dismissOnFocusOutside;
        _owner.Unloaded += OnOwnerUnloaded;
    }

    /// <summary>Call from the popup's Opened event.</summary>
    public void OnOpened()
    {
        _openVersion++;
        OnClosed(); // Defensive: never double-subscribe.
        DismissedByOutsidePress = false;

        _window = GetHostWindow(_owner);
        if (_window is null)
        {
            return;
        }

        _window.PreviewMouseDown += OnWindowPreviewMouseDown;
        _window.PreviewTouchDown += OnWindowPreviewTouchDown;
        _window.PreviewKeyDown += OnWindowPreviewKeyDown;
        _window.Deactivated += OnWindowDeactivated;
        _window.LocationChanged += OnWindowLocationChanged;
        _window.SizeChanged += OnWindowSizeChanged;
        if (_dismissOnFocusOutside)
            _window.AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnWindowGotKeyboardFocus), true);

        List<PopupDismissHelper> stack = OpenStackByWindow.GetOrCreateValue(_window);
        stack.Remove(this);
        stack.Add(this);
        _quickAccessRibbon = RibbonPopupInteraction.FindQuickAccessRibbon(_owner);
        if (_quickAccessRibbon is not null)
            RibbonPopupInteraction.SetSuppressHover(_quickAccessRibbon, true);
        if (_getPopup()?.Child is { } child)
        {
            RibbonPopupInteraction.SetSuppressHover(child, false);
            Mouse.AddPreviewMouseDownOutsideCapturedElementHandler(child, OnOutsideCapturedMouseDown);
        }
    }

    /// <summary>Call from the popup's Closed event.</summary>
    public void OnClosed()
    {
        if (_window is null)
        {
            return;
        }

        Window window = _window;
        window.PreviewMouseDown -= OnWindowPreviewMouseDown;
        window.PreviewTouchDown -= OnWindowPreviewTouchDown;
        window.PreviewKeyDown -= OnWindowPreviewKeyDown;
        window.Deactivated -= OnWindowDeactivated;
        window.LocationChanged -= OnWindowLocationChanged;
        window.SizeChanged -= OnWindowSizeChanged;
        if (_dismissOnFocusOutside)
            window.RemoveHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnWindowGotKeyboardFocus));

        if (OpenStackByWindow.TryGetValue(window, out List<PopupDismissHelper>? stack))
        {
            stack.Remove(this);
            if (_quickAccessRibbon is { } ribbon)
                RibbonPopupInteraction.SetSuppressHover(ribbon, stack.Any(helper => ReferenceEquals(helper._quickAccessRibbon, ribbon)));
        }

        if (_getPopup()?.Child is { } child)
            Mouse.RemovePreviewMouseDownOutsideCapturedElementHandler(child, OnOutsideCapturedMouseDown);
        _quickAccessRibbon = null;

        _window = null;
    }

    public void Dispose()
    {
        OnClosed();
        _owner.Unloaded -= OnOwnerUnloaded;
    }

    private void OnWindowPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        // Source-owned popup content can route through the main window's logical
        // tree. Recognize the flyout and its nested openers before dismissing.
        if (e.OriginalSource is DependencyObject source && !IsInsideOwnerOrPopup(source))
        {
            DismissOutsidePress(e);
        }
    }

    private void OnWindowPreviewTouchDown(object? sender, TouchEventArgs e)
    {
        // Dismiss even when a host handles touch and suppresses mouse promotion.
        // Leave the event available to the touched control's own interaction.
        if (e.OriginalSource is DependencyObject source && !IsInsideOwnerOrPopup(source))
            DismissOutsidePress(e);
    }

    private void DismissOutsidePress(InputEventArgs e)
    {
        DismissedByOutsidePress = true;
        _close();
    }

    private void OnOutsideCapturedMouseDown(object sender, MouseButtonEventArgs e)
    {
        // Release selector-owned capture before WPF routes the real press to its
        // hit-tested command. Do not consume it or synthesize another click.
        if (_window?.InputHitTest(Mouse.GetPosition(_window)) is DependencyObject hit
            && !IsInsideOwnerOrPopup(hit))
        {
            if (Mouse.Captured is DependencyObject captured && IsInsideOwnerOrPopup(captured)) Mouse.Capture(null);
            DismissOutsidePress(e);
        }
    }


    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && TryDismissTopmostForEscape())
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Closes this flyout only when it is the newest open flyout on its owner window.
    /// Older helpers deliberately leave Escape unhandled so the routed event can reach the
    /// nested helper that belongs to the visually topmost popup.
    /// </summary>
    internal bool TryDismissTopmostForEscape()
    {
        if (_window is null
            || !OpenStackByWindow.TryGetValue(_window, out List<PopupDismissHelper>? stack)
            || stack.Count == 0
            || !ReferenceEquals(stack[^1], this))
        {
            return false;
        }

        // Native ComboBox popups do not register a dismiss helper. Let their own
        // Escape handling run before either this window-preview hook or the
        // containing group's preview handler can dismiss the parent surface.
        if (_getPopup()?.Child is { } child && HasOpenCombo(child)) return false;

        _close();
        if (_afterEscape is not null)
            _owner.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, _afterEscape);
        return true;
    }

    private static bool HasOpenCombo(DependencyObject node)
    {
        if (node is ComboBox { IsDropDownOpen: true }) return true;
        if (node is not (Visual or Visual3D)) return false;
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(node); index++)
            if (HasOpenCombo(VisualTreeHelper.GetChild(node, index))) return true;
        return false;
    }

    private void OnWindowDeactivated(object? sender, EventArgs e) => _closeImmediately();

    private void OnWindowGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (e.NewFocus is not DependencyObject target || IsInsideOwnerOrPopup(target)) return;

        // A native ComboBox list has no registered owner in the dismiss stack. Focus that
        // moves into the main window still dismisses the flyout while the list is unwinding.
        if (target is Visual visual && sender is Window window
            && PresentationSource.FromVisual(visual) == PresentationSource.FromVisual(window)) _close();
        else if (_getPopup()?.Child is not { } child || !HasOpenCombo(child)) _close();
    }

    private void OnWindowLocationChanged(object? sender, EventArgs e) => _closeImmediately();

    private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e) => _closeImmediately();

    private void OnOwnerUnloaded(object sender, RoutedEventArgs e)
    {
        if (_window is null)
        {
            return;
        }

        // A host popup can unload this owner before the nested Popup raises Closed. Ask the
        // surface to close, but unregister in finally so even a coerced/no-op close cannot leave
        // a PreviewKeyDown handler swallowing Escape for the rest of the application lifetime.
        try
        {
            _closeImmediately();
        }
        finally
        {
            OnClosed();
        }
    }

    private bool IsInsideOwnerOrPopup(DependencyObject start)
    {
        HashSet<DependencyObject>? anchors = null;
        while (true)
        {
            if (IsWithin(start, _owner) || IsWithin(start, _getPopup()?.Child)) return true;
            if (_window is null || !OpenStackByWindow.TryGetValue(_window, out var stack)) return false;
            // Source-owned content can route through the active ribbon's logical
            // tree. Follow an inner flyout's opener back to this outer flyout.
            var inner = stack.LastOrDefault(helper => !ReferenceEquals(helper, this)
                && helper._getPopup() is { IsOpen: true, Child: { } child } && IsWithin(start, child));
            if (inner is null || !(anchors ??= new()).Add(inner._owner)) return false;
            start = inner._owner;
        }
    }

    private static bool IsWithin(DependencyObject start, DependencyObject? target)
    {
        if (target is null) return false;
        DependencyObject? node = start;
        while (node is not null)
        {
            if (ReferenceEquals(node, target))
            {
                return true;
            }

            node = GetParent(node);
        }

        return false;
    }

    private static DependencyObject? GetParent(DependencyObject node) =>
        node is Visual or Visual3D
            ? VisualTreeHelper.GetParent(node) ?? LogicalTreeHelper.GetParent(node)
            : LogicalTreeHelper.GetParent(node);

    // Adorner-hosted surfaces can be in the window's presentation source without
    // inheriting Window.GetWindow from its logical content tree.
    private static Window? GetHostWindow(FrameworkElement element) =>
        Window.GetWindow(element) ?? PresentationSource.FromVisual(element)?.RootVisual as Window;
}
