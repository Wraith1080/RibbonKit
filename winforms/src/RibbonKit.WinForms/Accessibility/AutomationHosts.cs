using RibbonKit.WinForms.Accessibility;

namespace RibbonKit.WinForms;

/// <summary>Provides RibbonControl for native ribbon presentation.</summary>
public partial class RibbonControl
{
    private RibbonAutomationRoot? _automation;
    internal RibbonAutomationRoot AutomationRoot => _automation ??= new(this);
    internal AutomationScrollRange AutomationScrollRange(bool tabs)
    {
        var layout = Snapshot;
        return tabs ? new(_tabOffset, layout.TabViewport.Width, layout.TabExtent)
            : new(_bodyOffset, layout.BodyViewport.Width, layout.BodyExtent);
    }
    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        if (HandleWindowHitTest(ref m) || HandleCustomizationContext(ref m) || HandleScrollInput(ref m)) return;
        if (m.Msg == 0x3D && m.LParam.ToInt64() == -25 && !IsInDesignMode)
        {
            m.Result = UiaNative.UiaReturnRawElementProvider(Handle, m.WParam, m.LParam, AutomationRoot.NativeProvider);
            return;
        }
        base.WndProc(ref m);
        // WM_PAINT completes a live paint. WM_PRINT captures and designer previews
        // do not start the editor preload timer.
        if (m.Msg == 0x000F && !_disposing && IsHandleCreated && Visible && !IsInDesignMode)
            _editors.NotifyPainted();
    }
    internal void AccessibilityChanged()
    {
        _automation?.Changed();
        foreach (var surface in _popups.Surfaces)
            surface.AutomationChanged();
    }
    internal void AccessibilityFocusChanged(RibbonElement element)
    {
        if (_popups.Top is { IsApplicationMenu: true } application) { application.NotifyApplicationFocus(element); return; }
        if (!IsHandleCreated || IsInDesignMode || _disposing) return;
        // Focus alone should not install a persistent tree on every ribbon
        // and popup in applications without an automation client.
        if (_popups.Top is { ContainsFocus: true } surface)
        {
            if (surface.HasAutomationRoot || UiaNative.UiaClientsAreListening()) surface.AutomationRoot.NotifyFocus();
        }
        else if (_automation is not null || UiaNative.UiaClientsAreListening()) AutomationRoot.NotifyFocus();
    }
    private void DisposeAutomation()
    {
        _automation?.Disconnect();
        _automation = null;
    }
    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new RibbonMsaaObject(this);
    private sealed class RibbonMsaaObject(RibbonControl owner) : ControlAccessibleObject(owner)
    {
        public override AccessibleRole Role => AccessibleRole.Pane;
        public override string? Name
        {
            get => owner.AccessibleName ?? RibbonLocalization.GetString("Ribbon"); set => owner.AccessibleName = value;
        }
    }
}

internal sealed partial class RibbonPopupSurface
{
    private RibbonAutomationRoot? _automation;
    internal bool HasAutomationRoot => _automation is not null;
    internal RibbonAutomationRoot AutomationRoot => _automation ??= new(_ribbon, this);
    internal AutomationScrollRange AutomationScrollRange => _bodyLayout is { } body
        ? new(_bodyOffset, body.BodyViewport.Width, body.BodyExtent)
        : HasOverflowBands ? new(_overflowOffset, OverflowViewport.Height, _overflowExtent, true)
        : AutoScroll && VerticalScroll.Visible ? new(-AutoScrollPosition.Y, ClientSize.Height, DisplayRectangle.Height, true) : default;
    internal void AutomationScroll(int delta)
    {
        if (_bodyLayout is not null) ScrollBody(delta);
        else if (HasOverflowBands) SetOverflowOffset(_overflowOffset + delta);
        else
        {
            AutoScrollPosition = new(-AutoScrollPosition.X, Math.Max(0, -AutoScrollPosition.Y + delta));
            _ribbon.SyncEditors();
            _ribbon.AccessibilityChanged();
        }
    }
    internal void AutomationChanged()
    {
        if (IsApplicationMenu) AccessibilityNotifyClients(AccessibleEvents.Reorder, -1);
        else _automation?.Changed();
    }
    internal void NotifyApplicationFocus(RibbonElement element)
    {
        var elements = Targets.Where(t => t.Element is not null and not RibbonMenuSeparatorItem).Select(t => t.Element!).Distinct().ToList();
        int index = elements.IndexOf(element);
        if (index >= 0) AccessibilityNotifyClients(AccessibleEvents.Focus, index);
    }
    protected override void WndProc(ref Message m)
    {
        if (HandleCustomizationContext(ref m) || HandleScrollInput(ref m) || HandleGalleryScroll(ref m)) return;
        if (m.Msg == 0x3D && m.LParam.ToInt64() == -25 && !HasCustomContent && !IsApplicationMenu)
        {
            m.Result = UiaNative.UiaReturnRawElementProvider(Handle, m.WParam, m.LParam, AutomationRoot.NativeProvider);
            return;
        }
        base.WndProc(ref m);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DetachContent();
            DisposeApplicationMenu();
            DisposeOverflowScrolling();
            _automation?.Disconnect();
            _automation = null;
            DetachPresenter();
        }
        base.Dispose(disposing);
    }
}
