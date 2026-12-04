using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// Paint the outer edge around the native client area and scrollbars.
internal sealed class RibbonContentNativeBorder : NativeWindow, IRibbonContentChrome
{
    private readonly Control _control;
    private readonly RibbonRenderer _renderer = new();
    private readonly RibbonContentEditorShape _shape;
    private RibbonTheme _theme = RibbonThemes.Office2024Light;
    private bool _hot, _trackingFrame, _framePending;

    internal RibbonContentNativeBorder(Control control)
    {
        _control = control;
        _shape = new(control);
        control.HandleCreated += (_, _) => { AssignHandle(control.Handle); UpdateShape(); };
        control.HandleDestroyed += (_, _) => { _hot = _trackingFrame = _framePending = false; ReleaseHandle(); };
        control.SizeChanged += (_, _) => UpdateShape();
        control.DpiChangedAfterParent += (_, _) => UpdateShape();
        if (control is TextBox text) text.BorderStyleChanged += (_, _) => UpdateShape();
        control.SystemColorsChanged += (_, _) => UpdateShape();
        control.ParentChanged += (_, _) => UpdateShape();
        control.Disposed += (_, _) => _renderer.Dispose();
        control.GotFocus += (_, _) => InvalidateFrame();
        control.LostFocus += (_, _) => InvalidateFrame();
        control.VisibleChanged += (_, _) => { if (!control.Visible) _hot = false; };
        control.EnabledChanged += (_, _) => { if (!control.Enabled) _hot = false; InvalidateFrame(); };
        if (control.IsHandleCreated) AssignHandle(control.Handle);
        RibbonContentEditorOpacity.Attach(control);
    }

    public void SetAppearance(RibbonContentAppearance appearance)
    {
        _theme = appearance.Theme;
        UpdateShape();
        InvalidateFrame();
    }

    private void InvalidateFrame()
    {
        nint window = Handle;
        if (_framePending || !CanDrawFrame(window)) return;
        // Coalesce pointer and focus transitions without invalidating the
        // native client or asking Windows to repaint the stock border first.
        _framePending = true;
        _control.BeginInvoke(() =>
        {
            if (Handle != window || !_framePending) return;
            _framePending = false;
            if (CanDrawFrame(window)) PaintWindowFrame(window);
        });
    }

    private bool CanDrawFrame(nint window) => window != 0 && _control.Visible && !SystemInformation.HighContrast && Border != BorderStyle.None;

    private void SetHot(bool hot)
    {
        hot = hot && _control.Enabled && _control.Visible;
        if (_hot == hot) return;
        _hot = hot;
        InvalidateFrame();
    }

    private BorderStyle Border => _control switch
    {
        TextBox text => text.BorderStyle,
        ListBox list => list.BorderStyle,
        TreeView tree => tree.BorderStyle,
        ListView details => details.BorderStyle,
        _ => BorderStyle.None
    };

    private Size FrameInset
    {
        get
        {
            bool fixed3D = Border == BorderStyle.Fixed3D;
            uint dpi = (uint)_control.DeviceDpi;
            return new(GetSystemMetricsForDpi(fixed3D ? 45 : 5, dpi), GetSystemMetricsForDpi(fixed3D ? 46 : 6, dpi));
        }
    }

    private void UpdateShape()
    {
        int radius = 0;
        if (Border != BorderStyle.None && _control.Parent is not RibbonContentFrame && !SystemInformation.HighContrast)
        {
            int themedRadius = RibbonLayoutEngine.Scale(_theme.EditorAppearance?.CornerRadius ?? _theme.CornerRadius, _control.DeviceDpi);
            radius = RoundedPainter.FitNativeBorderRadius(themedRadius, FrameInset);
        }
        _shape.Update(radius);
    }

    protected override void WndProc(ref Message message)
    {
        const int ncPaint = 0x85, print = 0x317, printNonClient = 2;
        const int mouseMove = 0x200, mouseLeave = 0x2A3, ncMouseMove = 0xA0, ncMouseLeave = 0x2A2;
        const int cancelMode = 0x1F, captureChanged = 0x215;
        if (message.Msg == mouseMove)
        {
            var point = new Point(unchecked((short)message.LParam), unchecked((short)(message.LParam.ToInt64() >> 16)));
            SetHot(_control.ClientRectangle.Contains(point));
        }
        else if (message.Msg == ncMouseMove && Border != BorderStyle.None && !SystemInformation.HighContrast)
        {
            if (!_trackingFrame)
            {
                var track = new MouseTracking { Size = Marshal.SizeOf<MouseTracking>(), Flags = 0x12, Window = message.HWnd };
                _trackingFrame = TrackMouseEvent(ref track); // TME_NONCLIENT | TME_LEAVE
            }
            SetHot(_trackingFrame);
        }
        else if (message.Msg is mouseLeave or ncMouseLeave or cancelMode or captureChanged)
        {
            if (message.Msg == ncMouseLeave) _trackingFrame = false;
            SetHot(false);
        }
        if (message.Msg == ncPaint && CanDrawFrame(Handle))
        {
            // A single-line EDIT has no native scrollbars to preserve. Other
            // controls still get their native non-client drawing before the outline.
            if (_control is not TextBox { Multiline: false } || _control.GetType() != typeof(TextBox))
                base.WndProc(ref message);
            _framePending = false;
            if (Handle != 0) PaintWindowFrame(Handle);
            message.Result = 0;
            return;
        }
        base.WndProc(ref message);
        if (message.Msg is 0x18 or 0x47) RibbonContentEditorOpacity.Refresh(_control);
        if (message.Msg == 0x7D) UpdateShape(); // WM_STYLECHANGED
        if (Handle == 0 || Border == BorderStyle.None || SystemInformation.HighContrast) return;
        if (message.Msg == print && message.WParam != 0 && (message.LParam & printNonClient) != 0)
            PaintFrame(message.WParam);
    }

    private void PaintWindowFrame(nint window)
    {
        nint dc = GetWindowDC(window);
        if (dc == 0) return;
        try { PaintFrame(dc); }
        finally { ReleaseDC(window, dc); }
    }

    private void PaintFrame(nint dc)
    {
        var outer = new Rectangle(Point.Empty, _control.Size);
        var inset = FrameInset;
        int x = Math.Min(outer.Width / 2, inset.Width);
        int y = Math.Min(outer.Height / 2, inset.Height);
        if (x <= 0 || y <= 0) return;
        using var graphics = Graphics.FromHdc(dc);
        graphics.ExcludeClip(Rectangle.Inflate(outer, -x, -y));
        var border = RibbonContentTheming.FieldBorder(_theme, _control.ForeColor, _control.Enabled && _control.Focused, _control.Enabled && _hot);
        if (border.A < 255)
        {
            using var background = new SolidBrush(_control.BackColor);
            graphics.FillRectangle(background, outer);
        }
        int radius = _shape.Radius;
        _renderer.PaintRounded(new(graphics, outer, _theme, _control.Font, _control.DeviceDpi),
            radius, new(_control.BackColor), border, opaqueWindowEdge: radius > 0);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseTracking { internal int Size, Flags; internal nint Window; internal uint HoverTime; }
    [DllImport("user32.dll")] private static extern bool TrackMouseEvent(ref MouseTracking tracking);
    [DllImport("user32.dll")] private static extern nint GetWindowDC(nint window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint dc);
    [DllImport("user32.dll")] private static extern int GetSystemMetricsForDpi(int index, uint dpi);
}
