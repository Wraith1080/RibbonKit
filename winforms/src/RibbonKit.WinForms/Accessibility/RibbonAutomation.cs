using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms.Accessibility;

[ComVisible(false)]
internal partial class RibbonAutomationNode : IRawProvider, IFragmentProvider, IInvokeProvider, IToggleProvider, ISelectionProvider, ISelectionItemProvider, IExpandProvider
{
    private static int s_nextId;
    private readonly int _runtimeId = Interlocked.Increment(ref s_nextId);
    protected RibbonAutomationRoot Root;
    private RibbonNativeProvider? _nativeProvider;
    internal RibbonNativeProvider NativeProvider => _nativeProvider ??= this is RibbonAutomationRoot root ? new RibbonNativeRootProvider(root) : new RibbonNativeProvider(this);
    internal RibbonAutomationRoot OwnerRoot => Root;
    internal readonly RibbonElement? Element;
    internal readonly bool TabList;
    internal readonly TargetKind? ScrollButton;
    private bool IsHeaderScroll => ScrollButton is TargetKind.TabBack or TargetKind.TabNext;
    private bool IsBackward => ScrollButton is TargetKind.TabBack or TargetKind.BodyBack;
    private readonly Dictionary<int, object> _lastProperties = [];
    internal RibbonAutomationNode(RibbonAutomationRoot root, RibbonElement? element, bool tabList = false, TargetKind? scrollButton = null)
        => (Root, Element, TabList, ScrollButton) = (root, element, tabList, scrollButton);
    public int ProviderOptions => 2;
    private bool QuickAccess => this == Root.QuickAccessNode;
    private bool Simplified => this == Root.SimplifiedNode;
    private bool Minimize => this == Root.MinimizeNode;
    internal virtual RibbonAutomationNode? Parent => Element switch
    {
        RibbonGalleryTile when InlineGallery is { } gallery => gallery,
        _ when Root.Surface is not null => Root,
        RibbonTab => Root.TabsNode,
        _ when QuickAccess || TabList || Minimize => Root,
        _ when Simplified => Root.Ribbon.SelectedTab is { } selected ? Root.Node(selected) : Root,
        _ when Target is { } target && RibbonControl.IsQuickAccessMotionTarget(target) => Root.QuickAccessNode,
        _ when Root.Ribbon.LayoutMode == RibbonLayoutMode.Simplified && Target is { Kind: TargetKind.Item or TargetKind.Group, Element: not null }
            or { Element: RibbonSimplifiedMore } => Root.SimplifiedNode,
        RibbonGroup { Parent: RibbonTab tab } => Root.Node(tab),
        RibbonGroup { Parent: RibbonGroupContribution { TargetTab: { } tab } } => Root.Node(tab),
        RibbonItem { Parent: RibbonGroup group } => Root.Node(group),
        _ => Root
    };
    internal virtual IReadOnlyList<RibbonAutomationNode> Children => Root.Read<IReadOnlyList<RibbonAutomationNode>>(() =>
    {
        if (Gallery is { } gallery)
            return gallery.Items.OfType<RibbonGalleryTile>().Where(t => t.Visible && !t.IsDisposed).Select(Root.Node).ToArray();
        if (TabList) return Root.Nodes(Root.Targets.Where(t => t.Kind == TargetKind.Tab));
        if (QuickAccess) return Root.Nodes(Root.Targets.Where(RibbonControl.IsQuickAccessMotionTarget));
        if (Simplified) return Root.Nodes(Root.Targets.Where(t => t.Kind is TargetKind.Item or TargetKind.Group || t.Element is RibbonSimplifiedMore));
        if (Element is RibbonTab tab && ReferenceEquals(tab, Root.Ribbon.SelectedTab) && !Root.Ribbon.IsMinimized && !Root.Ribbon.IsBackstageOpen)
            return Root.Ribbon.LayoutMode == RibbonLayoutMode.Simplified ? [Root.SimplifiedNode]
                : Root.Ribbon.Snapshot.Groups.Select(g => Root.Node(g.Group)).ToArray();
        if (Element is RibbonGroup group && Root.Surface is null && !Expandable && !Root.Ribbon.IsBackstageOpen)
            return Root.Nodes(Root.Targets.Where(t => t.Element is RibbonItem item && ReferenceEquals(item.Parent, group)));
        return [];
    });
    internal virtual Rectangle ScreenBounds => Root.Read(() =>
    {
        if (Element is RibbonGalleryTile tile && InlineGallery is { } parent) return parent.TileBounds(tile);
        var layout = Root.Ribbon.Snapshot;
        var bounds = TabList ? layout.TabViewport : QuickAccess ? layout.QuickAccessBounds : Simplified ? layout.BodyViewport
            : Element is RibbonGroup group && Root.Surface is null ? Rectangle.Intersect(layout.Groups.FirstOrDefault(s => s.Group == group)?.Bounds ?? Rectangle.Empty, layout.BodyViewport)
            : Target?.VisibleBounds ?? Rectangle.Empty;
        return bounds.Width <= 0 || bounds.Height <= 0 || !Root.Control.Visible ? Rectangle.Empty : Root.Control.RectangleToScreen(bounds);
    });
    internal RibbonTarget? Target => ScrollButton is { } kind ? Root.Targets.FirstOrDefault(t => t.Kind == kind)
        : Minimize ? Root.Targets.FirstOrDefault(t => t.Kind == TargetKind.Minimize)
        : Element is null ? null : Root.Targets.FirstOrDefault(t => ReferenceEquals(t.Element, Element));
    private string Name => ScrollButton is { } kind ? RibbonLocalization.GetString(kind.ToString())
        : TabList ? RibbonLocalization.GetString("RibbonTabs")
        : QuickAccess ? RibbonLocalization.GetString("QuickAccessToolbar")
        : Simplified ? RibbonLocalization.GetString("SimplifiedRibbon")
        : Minimize ? RibbonLocalization.GetString("MinimizeRibbon")
        : Command is RibbonItem { AccessibleName.Length: > 0 } item ? item.AccessibleName
        : Target is { Kind: TargetKind.QuickAccess } ? RibbonQuickAccess.Caption(Element!)
        : Element?.DisplayText ?? RibbonLocalization.GetString("Ribbon");
    private string AutomationId => ScrollButton is { } kind ? "ribbon.scroll." + kind
        : TabList ? "ribbon.tabs" : QuickAccess ? "ribbon.qat" : Simplified ? "ribbon.simplified"
        : Minimize ? "ribbon.minimize" : Element is RibbonSimplifiedMore ? "ribbon.simplified.more"
        : Element is RibbonQuickAccessOverflow ? "ribbon.qat.more" : Element?.Id ?? "ribbon";
    private RibbonElement? Command => Element is null ? null : RibbonQuickAccess.Source(Element) ?? Element;
    internal bool Enabled
    {
        get
        {
            if (!Root.Ribbon.Enabled || !Root.Control.Enabled || !Root.Control.Visible) return false;
            if (Minimize) return Root.Ribbon.CanUserMinimizeRibbon && Target is not null;
            if (ScrollButton is not null)
            {
                var range = (IsHeaderScroll ? Root.TabsNode : Root).ScrollRange;
                return Target is not null && (IsBackward ? range.Offset > 0 : range.Offset < range.Maximum);
            }
            if (Element is null) return true;
            if (!Element.EffectiveEnabled || !Element.Visible) return false;
            if (Element is RibbonGalleryTile tile && InlineGallery is { } parent) return parent.TileEnabled(tile);
            if (Target is { } target) return target.Enabled;
            return Element is RibbonGroup group && Root.Surface is null && !Root.Ribbon.IsBackstageOpen
                && Root.Ribbon.Snapshot.Groups.Any(slot => slot.Group == group);
        }
    }
    private bool Invokable => ScrollButton is not null || Command is RibbonSplitButtonItem or RibbonButtonItem and not (RibbonToggleItem or RibbonCheckBoxItem or RibbonRadioButtonItem)
        || Command is RibbonBackstagePageItem;
    private bool Toggleable => Minimize || Command is RibbonToggleItem or RibbonCheckBoxItem or RibbonSplitButtonItem { CheckOnClick: true };
    private bool Selectable => Command is RibbonTab or RibbonRadioButtonItem or RibbonGalleryTile;
    private bool Selection => TabList || Gallery is not null;
    private bool Expandable => Element is RibbonDropDownItem or RibbonComboBoxItem or RibbonQuickAccessOverflow
        or RibbonQuickAccessDropDownReference or RibbonQuickAccessGroupReference or RibbonQuickAccessComboBoxReference
        || Element is RibbonTab && Root.Ribbon.IsMinimized || Element is RibbonGroup && Target is { Kind: TargetKind.Group };
    public object? GetPatternProvider(int patternId) => Root.Read<object?>(() => patternId switch
    {
        10000 when Invokable => this,
        10015 when Toggleable => this,
        10001 when Selection => this,
        10010 when Selectable => this,
        10005 when Expandable => this,
        10002 when HasValue => this,
        10004 when ScrollRange.Maximum > 0 => this,
        _ => null
    });
    public virtual object? GetPropertyValue(int propertyId) => Root.Read<object?>(() => propertyId switch
    {
        30003 => Command switch
        {
            _ when Gallery is not null => 50008,
            _ when QuickAccess || Simplified => 50021,
            _ when TabList => 50018,
            RibbonTab => 50019,
            RibbonGroup when !Expandable => 50026,
            RibbonCheckBoxItem => 50002,
            RibbonRadioButtonItem => 50013,
            RibbonSplitButtonItem => 50031,
            RibbonComboBoxItem => 50003,
            RibbonTextBoxItem => 50004,
            RibbonGalleryTile => 50007,
            _ => 50000
        },
        30005 => Name,
        30006 => (Target?.PreferredKeyTip ?? Element?.KeyTip) is { Length: > 0 } keys ? "Alt, " + keys : "",
        30008 => Element is not null && ReferenceEquals(Root.Focused, Element),
        30009 => Enabled && Element is not null && (Element is not RibbonGroup || Expandable),
        30010 => Enabled,
        30011 => AutomationId,
        30012 => Element?.GetType().Name ?? "RibbonControl",
        30013 => (Command as RibbonItem)?.AccessibleDescription ?? "",
        30016 => true,
        30017 => true,
        30022 => ScreenBounds.IsEmpty,
        30024 => "WinForm",
        30028 => Expandable,
        30031 => Invokable,
        30034 => ScrollRange.Maximum > 0,
        30036 => Selectable,
        30037 => Selection,
        30041 => Toggleable,
        30043 => HasValue,
        30045 => HasValue ? EditorValue : null,
        30046 => HasValue ? ReadOnlyValue : null,
        30053 => ScrollRange.Percent(false),
        30054 => ScrollRange.Size(false),
        30055 => ScrollRange.Percent(true),
        30056 => ScrollRange.Size(true),
        30057 => ScrollRange.CanScroll(false),
        30058 => ScrollRange.CanScroll(true),
        30070 => Expandable ? ExpandCollapseState : null,
        30079 => Selectable ? IsSelected : null,
        30086 => Toggleable ? ToggleState : null,
        _ => null
    });
    public virtual IRawProvider? HostRawElementProvider => null;
    public IFragmentProvider? Navigate(int direction) => Root.Read<IFragmentProvider?>(() =>
    {
        if (direction == 0)
            return Parent;
        if (direction == 3)
            return Children.FirstOrDefault();
        if (direction == 4)
            return Children.LastOrDefault();
        var siblings = Parent?.Children ?? [];
        int i = siblings.ToList().IndexOf(this);
        if (i < 0) return null;
        i += direction == 1 ? 1 : -1;
        return i >= 0 && i < siblings.Count ? siblings[i] : null;
    });
    public int[] GetRuntimeId() => [3, _runtimeId];
    public UiaRectangle BoundingRectangle => new(ScreenBounds);
    public virtual IFragmentRootProvider[]? GetEmbeddedFragmentRoots() => null;
    public void SetFocus() => Root.Run(() =>
    {
        CheckEnabled();
        Root.Ribbon.SetKeyboardFocusCues(true);
        if (Element is RibbonGalleryTile tile && InlineGallery is { } parent) parent.FocusTile(tile);
        else if (Root.Surface is { } surface && Element is { } element) surface.FocusElement(element);
        else if (Element is { } node) Root.Ribbon.FocusElement(node);
        else Root.Control.Focus();
    });
    public IFragmentRootProvider FragmentRoot => Root;
    private void CheckEnabled()
    {
        if (Element?.IsDisposed == true || Element is not null && !Root.Owns(Element))
            throw new COMException("Element is no longer available.", unchecked((int)0x80040201));
        if (!Enabled)
            throw new COMException("Element is disabled.", unchecked((int)0x80040200));
    }
    public void Invoke() => Root.Run(() =>
    {
        CheckEnabled();
        if (ScrollButton is not null && Root.Surface is { } popup) popup.AutomationScroll(IsBackward ? -120 : 120);
        else if (Target is { } target) Root.Ribbon.Activate(target, Root.Control);
    });
    public void Toggle() => Invoke();
    public int ToggleState => Root.Read(() => Minimize ? Root.Ribbon.IsMinimized ? 1 : 0 : Command switch
    {
        RibbonCheckBoxItem check => (int)check.CheckState,
        RibbonToggleItem { Checked: true } or RibbonSplitButtonItem { Checked: true } => 1,
        _ => 0
    });
    public IRawProvider[] GetSelection() => Root.Read<IRawProvider[]>(() =>
    {
        if (Gallery?.SelectedItem is { Visible: true, IsDisposed: false } selected) return [Root.Node(selected)];
        return TabList && Root.Ribbon.SelectedTab is { } tab ? [Root.Node(tab)] : [];
    });
    public bool CanSelectMultiple => false;
    public bool IsSelectionRequired => TabList && Root.Ribbon.SelectedTab is not null;
    public void Select() => Root.Run(() =>
    {
        CheckEnabled();
        if (Element is RibbonTab tab) Root.Ribbon.SelectedTab = tab;
        else if (Element is RibbonGalleryTile tile) Root.Ribbon.ActivateGalleryTile(tile, Root.Control);
        else if (Command is RibbonRadioButtonItem { Checked: false }) Invoke();
    });
    internal int ChangeSelection(bool add)
    {
        if (add)
        {
            if (IsSelected) return 0;
            if (Element is RibbonTab && Root.Ribbon.SelectedTab is not null ||
                Element is RibbonGalleryTile { Parent: RibbonGalleryItem { SelectedItem: not null } })
                return RibbonNativeProvider.InvalidOperation;
            Select();
            return 0;
        }
        if (!IsSelected) return 0;
        if (Element is not RibbonGalleryTile { Parent: RibbonGalleryItem gallery }) return RibbonNativeProvider.InvalidOperation;
        gallery.SelectedItem = null;
        return 0;
    }
    public void AddToSelection() => UpdateSelection(true);
    public void RemoveFromSelection() => UpdateSelection(false);
    private void UpdateSelection(bool add) => Root.Run(() =>
    {
        CheckEnabled();
        if (ChangeSelection(add) != 0) throw new InvalidOperationException("The selection change is not supported.");
    });
    public bool IsSelected => Root.Read(() => Command switch
    {
        RibbonRadioButtonItem radio => radio.Checked,
        RibbonGalleryTile { Parent: RibbonGalleryItem gallery } tile => gallery.SelectedItem == tile,
        RibbonTab tab => tab == Root.Ribbon.SelectedTab,
        _ => false
    });
    // Named radio groups may span tabs, so they have no single selection container.
    public IRawProvider SelectionContainer => Root.Read<IRawProvider>(() => Element switch
    {
        RibbonTab => Root.TabsNode,
        RibbonGalleryTile => InlineGallery ?? Root,
        _ => null!
    });
    public void Expand() => Root.Run(() =>
    {
        CheckEnabled();
        if (!Expandable || ExpandCollapseState == 1 || Target is not { } target) return;
        if (Element is RibbonComboBoxItem combo && target.Size != RibbonItemSize.Small) combo.ShowDropDown();
        else Root.Ribbon.Activate(RibbonSplitLayout.IsSplit(Element!) ? target with { DropDownPart = true } : target, Root.Control);
    });
    public void Collapse() => Root.Run(() =>
    {
        CheckEnabled();
        if (ExpandCollapseState == 0) return;
        if (ReferenceEquals(Element, Root.Ribbon.FileMenu) && Root.Ribbon.IsBackstageOpen) Root.Ribbon.IsBackstageOpen = false;
        else if (Element is RibbonComboBoxItem combo) combo.CloseDropDown();
        else if (Element is RibbonQuickAccessComboBoxReference reference) Root.Ribbon.Editors.CloseQuickAccess(reference);
        else if (Element is { } element) Root.Ribbon.Popups.Close(element, true);
    });
    public int ExpandCollapseState => Root.Read(() => (Element switch
    {
        RibbonComboBoxItem combo => combo.IsDropDownOpen,
        RibbonQuickAccessComboBoxReference reference => reference.IsDropDownOpen,
        _ => ReferenceEquals(Element, Root.Ribbon.FileMenu) && Root.Ribbon.IsBackstageOpen || Element is not null && Root.Ribbon.Popups.IsExpanded(Element)
    }) ? 1 : 0);
    private static readonly int[] StateProperties = [30005, 30010, 30011, 30013, 30045, 30046, 30070, 30079, 30086];
    private static readonly int[] ScrollProperties = [30034, 30053, 30054, 30055, 30056, 30057, 30058];
    internal void RaiseChanges()
    {
        foreach (int property in StateProperties) Publish(property);
        if (TabList || this == Root || Element is RibbonGalleryItem)
            foreach (int property in ScrollProperties) Publish(property);
    }
    private void Publish(int property)
    {
        var value = GetPropertyValue(property);
        if (value is null) { _lastProperties.Remove(property); return; }
        bool changed = _lastProperties.TryGetValue(property, out var old) && !Equals(old, value);
        _lastProperties[property] = value;
        if (!changed) return;
        _ = UiaNative.UiaRaiseAutomationPropertyChangedEvent(NativeProvider, property, old!, value);
        if (property == 30079 && value is true)
            _ = UiaNative.UiaRaiseAutomationEvent(NativeProvider, 20012); // SelectionItem.ElementSelected
    }
}

[ComVisible(false)]
internal sealed class RibbonAutomationRoot : RibbonAutomationNode, IFragmentRootProvider
{
    private readonly Dictionary<RibbonElement, RibbonAutomationNode> _nodes = [];
    private bool _disconnecting;
    private volatile bool _disconnected;
    internal RibbonControl Ribbon
    {
        get;
    }
    internal RibbonPopupSurface? Surface
    {
        get;
    }
    internal Control Control => (Control?)Surface ?? Ribbon;
    internal RibbonAutomationNode TabsNode
    {
        get;
    }
    private readonly RibbonAutomationNode[] _scrollButtons;
    internal RibbonAutomationNode QuickAccessNode { get; }
    internal RibbonAutomationNode SimplifiedNode { get; }
    internal RibbonAutomationNode MinimizeNode { get; }
    internal IReadOnlyList<RibbonTarget> Targets => Surface?.Targets ?? (Ribbon.IsBackstageOpen
        ? Ribbon.Snapshot.Targets.Where(t => Ribbon.IsExposedBackstageTarget(t) || t.Kind == TargetKind.FileMenu && !Ribbon.UsesLunaBackstage).ToArray()
        : Ribbon.Snapshot.Targets);
    internal bool Owns(RibbonElement element) => element == Ribbon.QuickAccessOverflow || Ribbon.AllElements.Contains(element)
        || Surface?.Targets.Any(t => t.Element == element) == true && element.Ribbon == Ribbon;
    internal RibbonElement? Focused
    {
        get
        {
            if (!Control.ContainsFocus) return null;
            var focused = Surface is null ? Ribbon.FocusedElement : Surface.FocusedElement;
            if (focused is RibbonGalleryItem gallery)
            {
                var node = Node(gallery);
                if (node.Strip is { ContainsFocus: true } strip) return strip.FocusedTile;
                if (node.CustomStrip is { ContainsFocus: true } custom) return custom.FocusedTile;
            }
            return focused;
        }
    }
    internal RibbonAutomationNode[] Nodes(IEnumerable<RibbonTarget> targets) => targets
        .Where(t => t.Element is not null and not RibbonMenuSeparatorItem).Select(t => t.Element!).Distinct().Select(Node).ToArray();
    internal bool Disconnected => _disconnected;
    // The base needs a root reference; assign it through a separate constructor overload below.
    internal RibbonAutomationRoot(RibbonControl ribbon, RibbonPopupSurface? surface = null) : base(null!, null)
    {
        Root = this;
        Ribbon = ribbon;
        Surface = surface;
        TabsNode = new(this, null, true);
        QuickAccessNode = new(this, null);
        SimplifiedNode = new(this, null);
        MinimizeNode = new(this, null);
        _scrollButtons = [new(this, null, scrollButton: TargetKind.TabBack), new(this, null, scrollButton: TargetKind.TabNext),
            new(this, null, scrollButton: TargetKind.BodyBack), new(this, null, scrollButton: TargetKind.BodyNext)];
        if (Control.IsHandleCreated)
        {
            _structure = Structure();
            RefreshContainers();
        }
    }
    internal override RibbonAutomationNode? Parent => null;
    internal override IReadOnlyList<RibbonAutomationNode> Children => Read<IReadOnlyList<RibbonAutomationNode>>(() =>
    {
        var targets = Targets;
        var children = _scrollButtons.Where(n => targets.Any(t => t.Kind == n.ScrollButton)).ToList();
        if (Surface is not null) { children.AddRange(Nodes(targets)); return children; }
        if (targets.Any(t => t.Kind == TargetKind.FileMenu)) children.Add(Node(Ribbon.FileMenu));
        if (targets.Any(RibbonControl.IsQuickAccessMotionTarget)) children.Add(QuickAccessNode);
        if (targets.Any(t => t.Kind == TargetKind.Tab)) children.Add(TabsNode);
        if (targets.Any(t => t.Kind == TargetKind.Minimize)) children.Add(MinimizeNode);
        children.AddRange(Nodes(targets.Where(t => t.Kind is TargetKind.ModalClose or TargetKind.MdiCaption)));
        return children;
    });
    internal override Rectangle ScreenBounds => Read(() => Control.Visible ? Control.RectangleToScreen(Control.ClientRectangle) : Rectangle.Empty);
    public override IRawProvider? HostRawElementProvider => Read(() => { UiaNative.UiaHostProviderFromHwnd(Control.Handle, out var host); return host; });
    public override object? GetPropertyValue(int propertyId) => Read<object?>(() => propertyId switch
    {
        30003 => Surface is null ? 50033 : Surface.GallerySource is not null ? 50008 : 50009,
        30005 => Surface?.OwnerElement switch
        {
            RibbonItem { AccessibleName.Length: > 0 } item => item.AccessibleName,
            RibbonQuickAccessDropDownReference or RibbonQuickAccessGroupReference => RibbonQuickAccess.Caption(Surface.OwnerElement),
            { } owner => owner.DisplayText,
            _ => Ribbon.AccessibleName ?? RibbonLocalization.GetString("Ribbon")
        },
        30011 => Surface is null ? Ribbon.Name is { Length: > 0 } name ? name : "ribbon" : "popup:" + Surface.OwnerElement.Id,
        30012 => "RibbonControl",
        30013 => Control.AccessibleDescription ?? "",
        _ => base.GetPropertyValue(propertyId)
    });
    internal RibbonAutomationNode Node(RibbonElement element)
    {
        if (!_nodes.TryGetValue(element, out var node))
        {
            node = new(this, element);
            _nodes.Add(element, node);
            node.RaiseChanges();
        }
        return node;
    }
    internal T Read<T>(Func<T> action)
    {
        CheckAvailable();
        // A queued popup can disappear before this delegate runs. Return a
        // lifetime result instead of throwing through WinForms' UI dispatcher;
        // the requesting client still receives UIA_E_ELEMENTNOTAVAILABLE.
        (bool Available, T Value) ReadOnOwnerThread() => Unavailable ? (false, default!) : (true, action());
        try
        {
            // UIAutomationCore can synchronously call back while disconnecting
            // after the ribbon dispatcher has begun teardown. Those owner-thread
            // callbacks may still use the live popup HWND until disconnect ends.
            if (_disconnecting && !Control.InvokeRequired) return ReadResult(ReadOnOwnerThread());
            if (DispatcherUnavailable) throw ElementUnavailable();
            // A popup can close while a client is waiting for the UI thread.
            // Dispatch through its retained ribbon, then recheck the popup's
            // lifetime on that thread before touching provider/model state.
            return ReadResult(Ribbon.InvokeRequired ? Ribbon.Invoke(ReadOnOwnerThread) : ReadOnOwnerThread());
        }
        catch (ObjectDisposedException) when (Unavailable || DispatcherUnavailable) { throw ElementUnavailable(); }
        catch (InvalidOperationException) when (Unavailable || DispatcherUnavailable) { throw ElementUnavailable(); }
        static T ReadResult((bool Available, T Value) result) => result.Available ? result.Value : throw ElementUnavailable();
    }
    internal int ReadNative<T>(Func<T> action, out T value)
    {
        value = default!;
        if (Unavailable) return RibbonNativeProvider.Unavailable;
        (bool Available, T Value) ReadOnOwnerThread() => Unavailable ? (false, default!) : (true, action());
        try
        {
            bool direct = _disconnecting && !Control.InvokeRequired;
            if (!direct && DispatcherUnavailable) return RibbonNativeProvider.Unavailable;
            var result = direct || !Ribbon.InvokeRequired ? ReadOnOwnerThread() : Ribbon.Invoke(ReadOnOwnerThread);
            if (!result.Available) return RibbonNativeProvider.Unavailable;
            value = result.Value; return 0;
        }
        catch (ObjectDisposedException) when (Unavailable || DispatcherUnavailable) { return RibbonNativeProvider.Unavailable; }
        catch (InvalidOperationException) when (Unavailable || DispatcherUnavailable) { return RibbonNativeProvider.Unavailable; }
    }
    private bool DispatcherUnavailable => Ribbon.IsDisposed || Ribbon.Disposing || !Ribbon.IsHandleCreated;
    private bool Unavailable => Disconnected || Control.IsDisposed || !Control.IsHandleCreated
        || !_disconnecting && (Control.Disposing || DispatcherUnavailable);
    private void CheckAvailable() { if (Unavailable) throw ElementUnavailable(); }
    private static COMException ElementUnavailable() => new("Element is no longer available.", unchecked((int)0x80040201));
    internal void Run(Action action) => Read(() => { action(); return 0; });
    public IFragmentProvider? ElementProviderFromPoint(double x, double y) => Read<IFragmentProvider?>(() =>
    {
        var point = Control.PointToClient(new((int)x, (int)y));
        var target = Targets.LastOrDefault(t => t.Contains(point));
        if (target?.Element is RibbonGalleryItem gallery)
        {
            var hit = Node(gallery).Children.FirstOrDefault(n => n.ScreenBounds.Contains((int)x, (int)y));
            if (hit is not null) return hit;
        }
        if (target?.Kind == TargetKind.Minimize) return MinimizeNode;
        if (target is not null && _scrollButtons.FirstOrDefault(n => n.ScrollButton == target.Kind) is { } arrow) return arrow;
        return target?.Element is { } element and not RibbonMenuSeparatorItem ? Node(element) : this;
    });
    public IFragmentProvider? GetFocus() => Read<IFragmentProvider?>(() => Focused is { } item && (item is RibbonGalleryTile || Targets.Any(t => t.Element == item)) ? Node(item) : null);
    private RibbonAutomationNode? _lastFocus;
    internal void NotifyFocus()
    {
        if (Unavailable || _disconnecting) return;
        var current = GetFocus() as RibbonAutomationNode;
        if (current == _lastFocus) return;
        var previous = _lastFocus;
        _lastFocus = current;
        if (previous is not null)
            _ = UiaNative.UiaRaiseAutomationPropertyChangedEvent(previous.NativeProvider, 30008, true, false);
        if (current is null) return;
        _ = UiaNative.UiaRaiseAutomationPropertyChangedEvent(current.NativeProvider, 30008, false, true);
        _ = UiaNative.UiaRaiseAutomationEvent(current.NativeProvider, 20005);
    }

    // Cache identities and order only. Scrolling and repainting must not
    // invalidate a client's tree or realize all providers on every frame.
    private object?[] _structure = [];
    private object?[] Structure()
    {
        var ids = new List<object?>();
        if (Surface is null)
        {
            ids.Add(Ribbon.SelectedTab);
            ids.Add(Ribbon.LayoutMode);
            ids.Add(Ribbon.IsMinimized);
            ids.Add(Ribbon.IsBackstageOpen);
            foreach (var slot in Ribbon.Snapshot.Groups) { ids.Add(slot.Group); ids.Add(slot.Collapsed); }
        }
        ids.Add(Ribbon.Popups.Top);
        ids.Add(Ribbon.Editors.HasOpenList);
        foreach (var target in Targets)
        {
            if (target.Kind is TargetKind.Minimize or TargetKind.BodyBack or TargetKind.BodyNext or TargetKind.TabBack or TargetKind.TabNext)
                ids.Add(target.Kind);
            if (target.Element is null or RibbonMenuSeparatorItem || target.DropDownPart) continue;
            ids.Add(target.Element);
            if (target is { Element: RibbonGalleryItem { IsInRibbon: true } gallery, Size: RibbonItemSize.Large, GalleryDropDown: false })
                ids.AddRange(gallery.Items.OfType<RibbonGalleryTile>().Where(t => t.Visible));
        }
        return ids.ToArray();
    }
    private void RefreshContainers()
    {
        RaiseChanges();
        foreach (var arrow in _scrollButtons) arrow.RaiseChanges();
        if (Surface is not null) return;
        TabsNode.RaiseChanges();
        MinimizeNode.RaiseChanges();
        QuickAccessNode.RaiseChanges();
        SimplifiedNode.RaiseChanges();
    }
    internal void Changed()
    {
        if (Unavailable || _disconnecting)
            return;
        var next = Structure();
        bool reordered = !_structure.SequenceEqual(next);
        _structure = next;
        var live = Ribbon.AllElements.ToHashSet();
        live.Add(Ribbon.QuickAccessOverflow);
        if (Surface is not null)
            foreach (var target in Targets)
                if (target.Element is { } element && element.Ribbon == Ribbon) live.Add(element);
        foreach (var entry in _nodes.ToArray())
        {
            if (!live.Contains(entry.Key))
            {
                _ = UiaNative.UiaDisconnectProvider(entry.Value.NativeProvider);
                _nodes.Remove(entry.Key);
            }
            else
                entry.Value.RaiseChanges();
        }
        RefreshContainers();
        NotifyFocus();
        if (reordered) _ = UiaNative.UiaRaiseStructureChangedEvent(NativeProvider, 2, null, 0);
    }
    internal void Disconnect()
    {
        if (Disconnected || _disconnecting)
            return;
        _disconnecting = true;
        try
        {
            // UIAutomationCore reenters property/navigation/host callbacks while
            // disconnecting. Keep the live HWND and cached tree available until
            // those callbacks finish; subsequent stale client calls still fail.
            foreach (var node in _nodes.Values.ToArray())
                _ = UiaNative.UiaDisconnectProvider(node.NativeProvider);
            foreach (var button in _scrollButtons) _ = UiaNative.UiaDisconnectProvider(button.NativeProvider);
            foreach (var container in new[] { TabsNode, MinimizeNode, QuickAccessNode, SimplifiedNode })
                _ = UiaNative.UiaDisconnectProvider(container.NativeProvider);
            _ = UiaNative.UiaDisconnectProvider(NativeProvider);
        }
        finally
        {
            _disconnected = true;
            _nodes.Clear();
            _disconnecting = false;
        }
    }
}
