using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RibbonKit.WinForms;

// Gives an existing WinForms HWND one buffered paint pass while leaving its
// native messages, input and application event handlers in place.
internal abstract class RibbonContentChromeWindow : NativeWindow
{
    private RibbonBackdropBuffer? _materialBuffer;
    private RibbonContentPaintInvoker? _nativePainter;
    protected Control Control { get; }
    protected RibbonContentPaintInvoker NativePainter => _nativePainter ??= new();
    protected bool MirrorDeviceContext { get; init; }
    protected virtual bool HandlesPaint => !SystemInformation.HighContrast;
    protected virtual Rectangle NativeChildBounds => Rectangle.Empty;

    protected RibbonContentChromeWindow(Control control)
    {
        Control = control;
        control.HandleCreated += Attach;
        control.HandleDestroyed += Detach;
        control.Disposed += (_, _) => _nativePainter?.Dispose();
        if (control.IsHandleCreated) Attach(control, EventArgs.Empty);
    }

    private void Attach(object? sender, EventArgs e) => AssignHandle(Control.Handle);
    private void Detach(object? sender, EventArgs e)
    {
        ReleaseMaterialBuffer();
        ReleaseHandle();
    }

    private void ReleaseMaterialBuffer()
    {
        _materialBuffer?.Dispose();
        _materialBuffer = null;
    }

    protected override void WndProc(ref Message message)
    {
        const int paint = 0x000F, eraseBackground = 0x0014, print = 0x0317, printClient = 0x0318;
        const int printClientArea = 4, printChildren = 16;
        if (!HandlesPaint) { base.WndProc(ref message); return; }

        switch (message.Msg)
        {
            case eraseBackground:
                message.Result = 1;
                return;
            case paint when message.WParam == 0:
                nint dc = BeginPaint(message.HWnd, out var state);
                try { if (dc != 0) PaintBuffered(dc, excludeChildren: true); }
                finally { EndPaint(message.HWnd, in state); }
                message.Result = 0;
                return;
            case paint or printClient when message.WParam != 0:
                PaintBuffered(message.WParam, excludeChildren: message.Msg == paint || (message.LParam & printChildren) != 0);
                message.Result = 0;
                return;
            case print when message.WParam != 0 && (message.LParam & printClientArea) != 0:
                // Let WinForms print the native frame and children before
                // replacing just this control's pixels in the bitmap.
                base.WndProc(ref message);
                PaintBuffered(message.WParam, excludeChildren: (message.LParam & printChildren) != 0);
                return;
            default:
                base.WndProc(ref message);
                return;
        }
    }

    private void PaintBuffered(nint dc, bool excludeChildren)
    {
        var bounds = Control.ClientRectangle;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        int saved = SaveDC(dc);
        if (saved == 0) return;
        try
        {
            if (MirrorDeviceContext) SetLayout(dc, 0);
            if (excludeChildren)
            {
                var nativeChild = NativeChildBounds;
                if (!nativeChild.IsEmpty) ExcludeClipRect(dc, nativeChild.Left, nativeChild.Top, nativeChild.Right, nativeChild.Bottom);
            }
            if (excludeChildren && Control.HasChildren)
            {
                foreach (Control child in Control.Controls)
                {
                    if (!child.Visible) continue;
                    var area = child.Bounds;
                    if (Control is TabControl { RightToLeft: RightToLeft.Yes, RightToLeftLayout: true })
                        area.X = bounds.Width - area.Right;
                    ExcludeChild(dc, child, area);
                }
            }
            const int emptyClip = 1; // NULLREGION
            if (GetClipBox(dc, out _) == emptyClip) return;
            if (Control.FindForm() is RibbonForm { HasWindowBackdrop: true } host && RibbonBackdropBuffer.SupportsSize(bounds.Size))
            {
                try
                {
                    // Ordinary chrome restores coverage erased by native GDI.
                    // Shaped chrome supplies its own coverage and composited text.
                    var transparentPaint = GetTransparentMaterialPaint(bounds);
                    using var destination = Graphics.FromHdc(dc);
                    (_materialBuffer ??= new()).Paint(destination, bounds.Size, bounds.Height, Color.Transparent,
                        transparentPaint ?? (graphics => Draw(graphics, bounds)), opaque: transparentPaint is null);
                    return;
                }
                catch (Exception error) when (error is Win32Exception or ExternalException) { host.BackdropPaintFailed(error); }
            }
            ReleaseMaterialBuffer();
            using var buffer = BufferedGraphicsManager.Current.Allocate(dc, bounds);
            Draw(buffer.Graphics, bounds);
            buffer.Render(dc);
        }
        finally { RestoreDC(dc, saved); }
    }

    protected abstract void Draw(Graphics graphics, Rectangle bounds);
    protected virtual Action<Graphics>? GetTransparentMaterialPaint(Rectangle bounds) => null;

    protected void DrawSurround(Graphics graphics, Rectangle bounds, Color fallback)
    {
        if (Control is GroupBox)
        {
            NativePainter.DrawBackground(Control, graphics, bounds);
            return;
        }
        if (Control.Parent is not { } parent || !RibbonContentMaterialBackground.HasTransparentGroupBehind(parent))
        {
            graphics.Clear(fallback);
            return;
        }

        var state = graphics.Save();
        try
        {
            bounds.Offset(Control.Location);
            graphics.TranslateTransform(-Control.Left, -Control.Top);
            NativePainter.DrawBackground(parent, graphics, bounds);
        }
        finally { graphics.Restore(state); }
    }

    private static void ExcludeChild(nint dc, Control child, Rectangle bounds)
    {
        if (child.Region is not null && child.IsHandleCreated)
        {
            // A shaped window leaves its parent responsible for its cutouts.
            const int intersect = 1, subtract = 4;
            nint region = CreateRectRgn(0, 0, 0, 0);
            nint boundsRegion = CreateRectRgn(0, 0, bounds.Width, bounds.Height);
            try
            {
                if (region != 0 && boundsRegion != 0 && GetWindowRgn(child.Handle, region) != 0 &&
                    CombineRgn(region, region, boundsRegion, intersect) != 0 && OffsetRgn(region, bounds.X, bounds.Y) != 0 &&
                    ExtSelectClipRgn(dc, region, subtract) != 0) return;
            }
            finally
            {
                if (boundsRegion != 0) DeleteObject(boundsRegion);
                if (region != 0) DeleteObject(region);
            }
        }
        ExcludeClipRect(dc, bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { internal int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct PaintState
    {
        internal nint Dc;
        internal int Erase, Left, Top, Right, Bottom, Restore, IncrementalUpdate;
        internal int Reserved1, Reserved2, Reserved3, Reserved4, Reserved5, Reserved6, Reserved7, Reserved8;
    }

    [DllImport("user32.dll")] private static extern nint BeginPaint(nint window, out PaintState state);
    [DllImport("user32.dll")] private static extern bool EndPaint(nint window, in PaintState state);
    [DllImport("gdi32.dll")] private static extern uint SetLayout(nint deviceContext, uint layout);
    [DllImport("gdi32.dll")] private static extern int SaveDC(nint deviceContext);
    [DllImport("gdi32.dll")] private static extern bool RestoreDC(nint deviceContext, int saved);
    [DllImport("gdi32.dll")] private static extern int GetClipBox(nint deviceContext, out NativeRect bounds);
    [DllImport("gdi32.dll")] private static extern int ExcludeClipRect(nint deviceContext, int left, int top, int right, int bottom);
    [DllImport("user32.dll")] private static extern int GetWindowRgn(nint window, nint region);
    [DllImport("gdi32.dll")] private static extern nint CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("gdi32.dll")] private static extern int CombineRgn(nint destination, nint first, nint second, int mode);
    [DllImport("gdi32.dll")] private static extern int OffsetRgn(nint region, int x, int y);
    [DllImport("gdi32.dll")] private static extern int ExtSelectClipRgn(nint deviceContext, nint region, int mode);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint handle);
}

internal sealed class RibbonContentPaintInvoker : Control
{
    internal void DrawBackground(Control control, Graphics graphics, Rectangle bounds)
    {
        using var args = new PaintEventArgs(graphics, bounds);
        InvokePaintBackground(control, args);
    }

    internal void DrawControl(Control control, Graphics graphics, Rectangle bounds)
    {
        using var args = new PaintEventArgs(graphics, bounds);
        InvokePaintBackground(control, args);
        InvokePaint(control, args);
    }
}

[StructLayout(LayoutKind.Sequential)]
internal struct RibbonContentWindowPosition
{
    internal nint Window, InsertAfter;
    internal int X, Y, Width, Height;
    internal uint Flags;
}
