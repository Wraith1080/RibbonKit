namespace RibbonKit.WinForms;

internal sealed partial class RibbonPopupSurface
{
    private RibbonTouchPan? _touchPan;
    internal RibbonTouchPan TouchPan => _touchPan ??= new(this, GetPanTarget, BeginTouchPan);

    private bool HandleScrollInput(ref Message message)
    {
        if (message.Msg == 0x001F) _touchPan?.Reset(); // WM_CANCELMODE
        if (RibbonScrollInput.IsHorizontalWheel(message.Msg))
            return RibbonScrollInput.HandleHorizontalWheel(ref message, _ribbon);
        return RibbonTouchPan.IsGestureMessage(message.Msg) && !Disposing && TouchPan.Handle(ref message);
    }

    internal bool ScrollHorizontalWheel(Point point, int delta)
    {
        if (!Enabled || !Visible || !CanPanBody(point)) return false;
        _ribbon.SettleMotion(keepScroll: true);
        ScrollBody(RibbonScrollInput.HorizontalWheelPixels(delta, _ribbon));
        return true;
    }

    private bool CanPanBody(Point point) => _bodyLayout is { } body && body.BodyExtent > body.BodyViewport.Width
        && ClientRectangle.Contains(point) && body.BodyBounds.Contains(point);

    private RibbonPanTarget? GetPanTarget(Point point)
    {
        if (!Enabled || !Visible || !ClientRectangle.Contains(point)) return null;
        if (CanPanBody(point)) return new(true, delta => ScrollBody(_ribbon.IsRtl ? -delta : delta));
        if (HasOverflowBands && OverflowViewport.Contains(point))
            return new(false, delta => SetOverflowOffset(_overflowOffset + delta));
        if (IsApplicationMenu && _applicationScrollers.FirstOrDefault(pair => pair.Key.Contains(point)).Value is { } bar)
            return new(false, delta =>
            {
                if (!bar.IsDisposed) bar.Value = Math.Clamp(bar.Value + delta, 0, Math.Max(0, bar.Maximum - bar.LargeChange + 1));
            });
        if (AutoScroll && VerticalScroll.Visible && !HasCustomContent) return new(false, ScrollPopupVertically);
        return null;
    }

    private void BeginTouchPan()
    {
        _ribbon.SettleMotion();
        _ribbon.ScreenTips.Cancel();
        if (_ribbon.Popups.Surfaces.Contains(this)) _ribbon.Popups.PrepareChoice(this);
        if (_ribbon.KeyTipsActive) _ribbon.ExitKeyTips(false);
        _pressed = null;
        _pressedKind = null;
        if (Capture) Capture = false;
        StopOverflowRepeat();
        GalleryScrolled();
        Invalidate();
    }

    private void ScrollPopupVertically(int delta)
    {
        var before = AutoScrollPosition;
        AutoScrollPosition = new(-before.X, Math.Max(0, -before.Y + delta));
        if (before == AutoScrollPosition) return;
        _ribbon.SyncEditors();
        Invalidate();
        _ribbon.AccessibilityChanged();
    }
}
