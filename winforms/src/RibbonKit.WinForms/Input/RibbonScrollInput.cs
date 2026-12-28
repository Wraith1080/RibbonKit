using System.Runtime.InteropServices;

namespace RibbonKit.WinForms;

internal static class RibbonScrollInput
{
    internal const int MouseHorizontalWheel = 0x020E, PointerHorizontalWheel = 0x024F;

    internal static bool IsHorizontalWheel(int message) => message is MouseHorizontalWheel or PointerHorizontalWheel;

    // Both wheel messages carry a signed delta and a signed screen point.
    // Resolve the surface under the pointer because the message can go to the
    // focused editor or document, including when a popup is under the pointer.
    internal static bool HandleHorizontalWheel(ref Message message, RibbonControl owner)
    {
        if (!IsHorizontalWheel(message.Msg) || owner.IsDisposed || owner.IsInDesignMode) return false;
        int delta = unchecked((short)((long)message.WParam >> 16));
        if (delta == 0) return false;
        var screen = new Point(unchecked((short)message.LParam), unchecked((short)((long)message.LParam >> 16)));
        nint window = owner.WheelWindowFromPointOverride?.Invoke(screen) ?? WindowFromPoint(screen);
        for (var control = Control.FromChildHandle(window); control is not null; control = control.Parent)
        {
            bool handled;
            if (control is RibbonPopupSurface popup)
                handled = ReferenceEquals(popup.Ribbon, owner) && popup.ScrollHorizontalWheel(popup.PointToClient(screen), delta);
            else if (control is RibbonControl ribbon)
                handled = ReferenceEquals(ribbon, owner) && ribbon.ScrollHorizontalWheel(ribbon.PointToClient(screen), delta);
            else continue;

            if (handled) message.Result = 0;
            return handled;
        }
        return false;
    }

    internal static int HorizontalWheelPixels(int delta, RibbonControl owner) =>
        Layout.RibbonLayoutEngine.Scale(owner.IsRtl ? -delta : delta, owner.DeviceDpi);

    [DllImport("user32.dll")] private static extern nint WindowFromPoint(Point point);
}

internal readonly record struct RibbonPanTarget(bool Horizontal, Action<int> Scroll);

// Let Windows recognize touch taps and hold gestures normally. Once Windows
// announces a pan, clear any pending mouse press and keep the original viewport
// until the gesture ends, even if the finger crosses its bounds.
internal sealed class RibbonTouchPan(Control surface, Func<Point, RibbonPanTarget?> findTarget, Action cancelPress)
{
    private const int Gesture = 0x0119, GestureNotify = 0x011A;
    private const uint GestureSequenceEnd = 2, Pan = 4, Begin = 1, End = 4;
    private const uint PanEnabled = 1, SingleVertical = 2, SingleHorizontal = 4, Gutter = 8, Inertia = 16;
    private static readonly uint GestureInfoSize = (uint)Marshal.SizeOf<GestureInfo>();
    private static readonly uint GestureConfigSize = (uint)Marshal.SizeOf<GestureConfig>();
    private RibbonPanTarget? _target;
    private Point? _touchStart;
    private Point _last;

    internal static bool IsGestureMessage(int message) => message is Gesture or GestureNotify;

    internal bool Handle(ref Message message)
    {
        if (message.Msg == GestureNotify)
        {
            Reset();
            var notify = Marshal.PtrToStructure<GestureNotification>(message.LParam);
            if (notify.Target != message.HWnd) return false;
            _touchStart = new Point(notify.X, notify.Y);
            if (findTarget(surface.PointToClient(_touchStart.Value)) is { } target)
            {
                uint axis = target.Horizontal ? SingleHorizontal : SingleVertical;
                var config = new GestureConfig
                {
                    Id = Pan, Want = PanEnabled | axis | Gutter,
                    Block = (target.Horizontal ? SingleVertical : SingleHorizontal) | Inertia
                };
                _ = SetGestureConfig(message.HWnd, 0, 1, ref config, GestureConfigSize);
            }
            return false;
        }

        var info = new GestureInfo { Size = GestureInfoSize };
        if (!GetGestureInfo(message.LParam, ref info) || info.Target != message.HWnd) return false;
        if (info.Id == GestureSequenceEnd) Reset(); // GID_END still goes through the native handler.
        if (info.Id != Pan) return false;

        var location = new Point(info.X, info.Y);
        bool starting = (info.Flags & Begin) != 0;
        bool ending = (info.Flags & End) != 0;
        bool handled = false;
        try
        {
            handled = starting ? Start(location) : _target is not null;
            if (!handled) return false;
            if (!starting) Move(location);
        }
        catch
        {
            handled = true; // A failing application callback still leaves us owning the handle.
            Reset();
            throw;
        }
        finally
        {
            if (ending) Reset();
            if (handled) _ = CloseGestureInfoHandle(message.LParam);
        }
        message.Result = 0;
        return true;
    }

    internal bool Start(Point screen)
    {
        _target = findTarget(surface.PointToClient(_touchStart ?? screen));
        _touchStart = null;
        if (_target is null) return false;
        _last = screen;
        cancelPress();
        return true;
    }

    internal void Move(Point screen)
    {
        if (_target is not { } target || !surface.Visible || !surface.Enabled) return;
        int delta = target.Horizontal ? _last.X - screen.X : _last.Y - screen.Y;
        _last = screen;
        if (delta != 0) target.Scroll(delta);
    }

    internal void Reset() { _target = null; _touchStart = null; }

    [StructLayout(LayoutKind.Sequential)]
    private struct GestureConfig { internal uint Id, Want, Block; }

    [StructLayout(LayoutKind.Sequential)]
    private struct GestureNotification
    {
        internal uint Size, Flags;
        internal nint Target;
        internal short X, Y;
        internal uint Instance;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GestureInfo
    {
        internal uint Size, Flags, Id;
        internal nint Target;
        internal short X, Y;
        internal uint Instance, Sequence;
        internal ulong Arguments;
        internal uint ExtraSize;
    }

    [DllImport("user32.dll")]
    private static extern bool SetGestureConfig(nint window, uint reserved, uint count, ref GestureConfig config, uint size);

    [DllImport("user32.dll")]
    private static extern bool GetGestureInfo(nint gesture, ref GestureInfo info);

    [DllImport("user32.dll")]
    private static extern bool CloseGestureInfoHandle(nint gesture);
}
