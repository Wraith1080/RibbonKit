using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// Native children (and their descendants) are otherwise clipped only to the
// form's full client area, which includes the painted frame. Intersect the original native region without replacing
// the application's managed Control.Region.
internal sealed class RibbonAeroChildClipping : IDisposable
{
    private readonly RibbonForm _owner;
    private readonly Dictionary<Control, ChildClip> _children = [];

    internal RibbonAeroChildClipping(RibbonForm owner)
    {
        _owner = owner;
        owner.ControlAdded += ControlAdded;
        owner.ControlRemoved += ControlRemoved;
        // Form.ClientSize can publish its final dimensions after layout.
        owner.ClientSizeChanged += ClientSizeChanged;
    }

    private void ControlAdded(object? sender, ControlEventArgs e)
    {
        if (e.Control is { } control) Add(control);
    }

    private void ControlRemoved(object? sender, ControlEventArgs e)
    {
        if (e.Control is { } control && _children.Remove(control, out var child)) child.Dispose();
    }

    private void ClientSizeChanged(object? sender, EventArgs e) => Refresh();

    internal void Add(Control control)
    {
        if (_children.ContainsKey(control)) return;
        var child = new ChildClip(_owner, control);
        _children.Add(control, child);
        child.Refresh();
    }

    internal void Refresh()
    {
        foreach (var child in _children.Values.ToArray()) child.Refresh();
    }

    public void Dispose()
    {
        _owner.ControlAdded -= ControlAdded;
        _owner.ControlRemoved -= ControlRemoved;
        _owner.ClientSizeChanged -= ClientSizeChanged;
        foreach (var child in _children.Values.ToArray()) child.Dispose();
        _children.Clear();
    }

    private sealed class ChildClip : IDisposable
    {
        private readonly RibbonForm _owner;
        private readonly Control _control;
        private nint _window, _originalRegion;
        private (Rectangle Clip, RibbonFrameOpening Opening)? _clip;
        private bool _applying, _disposed;

        internal ChildClip(RibbonForm owner, Control control)
        {
            _owner = owner;
            _control = control;
            control.LocationChanged += GeometryChanged;
            control.SizeChanged += GeometryChanged;
            control.HandleCreated += GeometryChanged;
            control.HandleDestroyed += HandleDestroyed;
            control.RegionChanged += RegionChanged;
        }

        private void GeometryChanged(object? sender, EventArgs e) => Refresh();
        private void HandleDestroyed(object? sender, EventArgs e) => ForgetRegion();

        private void RegionChanged(object? sender, EventArgs e)
        {
            // WinForms has applied the new application region to the HWND.
            ForgetRegion();
            // Backstage widens its region for the next position before moving.
            // Intersecting it with the old position clips the incoming strip
            // out of the rail paint. LocationChanged will see the new bounds.
            if (_control is RibbonBackstageSurface { MovingOpeningRail: true }) return;
            Refresh();
        }

        internal void Refresh()
        {
            if (_disposed || _applying || !_control.IsHandleCreated || !ReferenceEquals(_control.Parent, _owner) ||
                !_owner.IsHandleCreated || !GetWindowRect(_control.Handle, out var rect)) return;
            var windowBounds = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
            var opening = _owner.FrameOpening;
            // The temporary blue banner fills the upper opening, including the
            // corners below a colored caption. Retain the lower native clip.
            if (_control is RibbonBackstageSurface { HasLunaBanner: true } && opening.Radius > 0)
                opening = opening with { SquareTop = true };
            var frameInterior = _owner.RectangleToScreen(opening.Bounds);
            var local = _owner.RectangleToClient(windowBounds);
            bool rounded = opening.TouchesCorner(local);
            if (!rounded && frameInterior.Contains(windowBounds)) { Restore(); return; }

            // Window regions include nonclient pixels and follow the HWND's
            // direction, so use the native window rectangle as their origin.
            var clip = Rectangle.Intersect(frameInterior, windowBounds);
            var shape = default(RibbonFrameOpening);
            if (clip.Width <= 0 || clip.Height <= 0) clip = Rectangle.Empty;
            else
            {
                clip.Offset(-windowBounds.Left, -windowBounds.Top);
                const int extendedStyle = -20, layoutRightToLeft = 0x00400000;
                frameInterior.Offset(-windowBounds.Left, -windowBounds.Top);
                if ((GetWindowLong(_control.Handle, extendedStyle) & layoutRightToLeft) != 0)
                {
                    clip.X = windowBounds.Width - clip.Right;
                    frameInterior.X = windowBounds.Width - frameInterior.Right;
                }
                if (rounded) shape = opening with { Bounds = frameInterior };
            }
            if (_clip == (clip, shape)) return;

            nint window = _control.Handle;
            if (_window == 0)
            {
                _originalRegion = CreateRectRgn(0, 0, 0, 0);
                if (_originalRegion == 0) return;
                if (GetWindowRgn(window, _originalRegion) == 0) ReleaseOriginalRegion();
                _window = window;
            }

            nint region = CreateRectRgn(clip.Left, clip.Top, clip.Right, clip.Bottom);
            if (region == 0) return;
            try
            {
                const int intersect = 1;
                if (shape.Radius > 0)
                {
                    using var visible = shape.CreateRegion();
                    using var graphics = Graphics.FromHwnd(window);
                    nint corners = visible.GetHrgn(graphics);
                    try { if (CombineRgn(region, region, corners, intersect) == 0) return; }
                    finally { visible.ReleaseHrgn(corners); }
                }
                if (_originalRegion != 0 && CombineRgn(region, region, _originalRegion, intersect) == 0) return;
                if (Apply(window, region)) { _clip = (clip, shape); region = 0; }
            }
            finally { if (region != 0) DeleteObject(region); }
        }

        private bool Apply(nint window, nint region)
        {
            _applying = true;
            try { return SetWindowRgn(window, region, _control.Visible) != 0; }
            finally { _applying = false; }
        }

        private void Restore()
        {
            if (_window == 0) return;
            if (_control.IsHandleCreated && _control.Handle == _window && Apply(_window, _originalRegion))
                _originalRegion = 0; // Windows owns the restored region after success.
            ForgetRegion();
        }

        private void ForgetRegion()
        {
            _window = 0;
            _clip = null;
            ReleaseOriginalRegion();
        }

        private void ReleaseOriginalRegion()
        {
            if (_originalRegion == 0) return;
            DeleteObject(_originalRegion);
            _originalRegion = 0;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _control.LocationChanged -= GeometryChanged;
            _control.SizeChanged -= GeometryChanged;
            _control.HandleCreated -= GeometryChanged;
            _control.HandleDestroyed -= HandleDestroyed;
            _control.RegionChanged -= RegionChanged;
            Restore();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { internal int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetWindowRect(nint window, out NativeRect rect);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint window, int index);
    [DllImport("user32.dll")] private static extern int GetWindowRgn(nint window, nint region);
    [DllImport("user32.dll")] private static extern int SetWindowRgn(nint window, nint region, [MarshalAs(UnmanagedType.Bool)] bool redraw);
    [DllImport("gdi32.dll")] private static extern nint CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("gdi32.dll")] private static extern int CombineRgn(nint combined, nint first, nint second, int mode);
    [DllImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool DeleteObject(nint region);
}
