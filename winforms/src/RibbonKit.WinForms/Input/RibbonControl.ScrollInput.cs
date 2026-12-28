using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

public partial class RibbonControl
{
    internal Func<Point, nint>? WheelWindowFromPointOverride;
    private RibbonTouchPan? _touchPan;
    internal RibbonTouchPan TouchPan => _touchPan ??= new(this, GetPanTarget, BeginTouchPan);

    private bool HandleScrollInput(ref Message message)
    {
        if (message.Msg == 0x001F) _touchPan?.Reset(); // WM_CANCELMODE
        if (RibbonScrollInput.IsHorizontalWheel(message.Msg))
            return RibbonScrollInput.HandleHorizontalWheel(ref message, this);
        return RibbonTouchPan.IsGestureMessage(message.Msg) && !_disposing && !IsInDesignMode && TouchPan.Handle(ref message);
    }

    internal bool ScrollHorizontalWheel(Point point, int delta)
    {
        if (!TryGetScrollRegion(point, out bool tabs)) return false;
        SettleMotion(keepScroll: true);
        Scroll(tabs, RibbonScrollInput.HorizontalWheelPixels(delta, this));
        return true;
    }

    private RibbonPanTarget? GetPanTarget(Point point) =>
        TryGetScrollRegion(point, out bool tabs) ? new(true, delta => Scroll(tabs, IsRtl ? -delta : delta)) : null;

    private bool TryGetScrollRegion(Point point, out bool tabs)
    {
        tabs = false;
        if (!Enabled || !Visible || PopupOnly) return false;
        var snapshot = Snapshot;
        if ((!IsBackstageOpen || BackstageKeepsHeaders) && snapshot.TabExtent > snapshot.TabViewport.Width
            && (snapshot.TabViewport.Contains(point) || snapshot.Targets.Any(t => t.Kind is TargetKind.TabBack or TargetKind.TabNext && t.Contains(point))))
        {
            tabs = true;
            return true;
        }
        return !IsBackstageOpen && snapshot.BodyExtent > snapshot.BodyViewport.Width && snapshot.BodyBounds.Contains(point);
    }

    private void BeginTouchPan()
    {
        SettleMotion();
        ScreenTips.Cancel();
        _popups.PrepareChoice(this);
        ExitKeyTips(false);
        _pressed = null;
        _pressedScroll = null;
        if (Capture) Capture = false;
        Invalidate();
    }
}
