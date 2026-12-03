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
    private bool _hot;

    internal RibbonContentNativeBorder(Control control)
    {
        _control = control;
        _shape = new(control);
        control.HandleCreated += (_, _) => { AssignHandle(control.Handle); UpdateShape(); };
        control.HandleDestroyed += (_, _) => { _hot = false; ReleaseHandle(); };
        control.SizeChanged += (_, _) => UpdateShape();
        control.DpiChangedAfterParent += (_, _) => UpdateShape();
        if (control is TextBox text) text.BorderStyleChanged += (_, _) => UpdateShape();
        control.SystemColorsChanged += (_, _) => UpdateShape();
        control.ParentChanged += (_, _) => UpdateShape();
        control.Disposed += (_, _) => _renderer.Dispose();
        control.GotFocus += (_, _) => InvalidateFrame();
        control.LostFocus += (_, _) => InvalidateFrame();
        control.MouseEnter += (_, _) => { _hot = true; InvalidateFrame(); };
        control.MouseLeave += (_, _) => { _hot = false; InvalidateFrame(); };
        control.EnabledChanged += (_, _) => InvalidateFrame();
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
        if (Handle != 0) RedrawWindow(Handle, 0, 0, 0x401); // RDW_FRAME | RDW_INVALIDATE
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
            var inset = FrameInset;
            // Keep the native client area and scrollbars inside the rounded window.
            radius = Math.Min(RibbonLayoutEngine.Scale(_theme.EditorAppearance?.CornerRadius ?? _theme.CornerRadius, _control.DeviceDpi),
                3 * Math.Min(inset.Width, inset.Height));
        }
        _shape.Update(radius);
    }

    protected override void WndProc(ref Message message)
    {
        const int ncPaint = 0x85, print = 0x317, printNonClient = 2;
        base.WndProc(ref message);
        if (message.Msg is 0x18 or 0x47) RibbonContentEditorOpacity.Refresh(_control);
        if (message.Msg == 0x7D) UpdateShape(); // WM_STYLECHANGED
        if (Handle == 0 || Border == BorderStyle.None || SystemInformation.HighContrast) return;
        if (message.Msg == print && message.WParam != 0 && (message.LParam & printNonClient) != 0)
            PaintFrame(message.WParam);
        else if (message.Msg == ncPaint)
        {
            nint dc = GetWindowDC(Handle);
            if (dc == 0) return;
            try { PaintFrame(dc); }
            finally { ReleaseDC(message.HWnd, dc); }
        }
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
        using var background = new SolidBrush(_control.BackColor);
        graphics.FillRectangle(background, outer);
        var border = RibbonContentTheming.FieldBorder(_theme, _control.ForeColor, _control.Enabled && _control.Focused, _control.Enabled && _hot);
        int radius = _shape.Radius;
        _renderer.PaintRounded(new(graphics, outer, _theme, _control.Font, _control.DeviceDpi),
            radius, new(_control.BackColor), border, opaqueWindowEdge: radius > 0);
    }

    [DllImport("user32.dll")] private static extern bool RedrawWindow(nint window, nint rectangle, nint region, uint flags);
    [DllImport("user32.dll")] private static extern nint GetWindowDC(nint window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint dc);
    [DllImport("user32.dll")] private static extern int GetSystemMetricsForDpi(int index, uint dpi);
}
