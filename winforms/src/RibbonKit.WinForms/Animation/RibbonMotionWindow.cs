using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace RibbonKit.WinForms;

// A click-through, nonactivating drawing plane with a reusable 32-bit DIB. Frames
// update existing memory/DCs; endpoint capture and layout never run on the timer.
internal sealed class RibbonMotionWindow : NativeWindow, IDisposable
{
    private nint _dc, _dib, _old;
    private Bitmap? _bitmap;
    private Graphics? _graphics;
    private RibbonBackdropBuffer? _captionBuffer;
    private readonly ImageAttributes _alpha = new();
    private Rectangle _bounds;
    private Rectangle _publishedBounds;
    private byte[]? _publishedPixels, _pendingPixels;
    internal int PublicationCount { get; private set; }
    private readonly Control? _clipOwner;
    internal RibbonMotionWindow(Control owner, bool clipToOwner = false, string name = "Ribbon motion")
    {
        // In-window drawings share the native frame's clip. An owned popup can
        // otherwise paint square pixels over RibbonForm's rounded caption edge.
        _clipOwner = clipToOwner ? owner : null;
        CreateHandle(new CreateParams { Caption = name, Style = clipToOwner ? 0x40000000 : unchecked((int)0x80000000), ExStyle = 0x080800A0, Parent = owner.Handle });
    }
    internal void Render(RibbonControl ribbon, RibbonMotionScene from, RibbonMotionScene to, double progress)
    {
        var bounds = Rectangle.Union(from.Bounds, to.Bounds);
        Prepare(bounds); RibbonMotionScene.Render(_graphics!, bounds, ribbon, from, to, progress, _alpha); Present();
    }
    internal void RenderPopup(RibbonPopupMotion motion, double progress)
    {
        Prepare(motion.Bounds); motion.Draw(_graphics!, _alpha, progress); Present();
    }
    internal void PreparePopup(Rectangle bounds) => Prepare(bounds);
    internal void RenderGroup(RibbonGroupMotion motion, double progress)
    {
        Prepare(motion.Bounds); motion.Draw(_graphics!, _alpha, progress); Present();
        // A row animation must remain below its live full-group/menu windows,
        // including popups flipped above their anchor by working-area fitting.
        if (_clipOwner is null && motion.BehindWindow is var above && above != 0)
            SetWindowPos(Handle, above, 0, 0, 0, 0, 0x0213); // NOOWNERZORDER | NOACTIVATE | NOMOVE | NOSIZE
    }
    internal void RenderDismissal(Bitmap image, Rectangle bounds, double opacity, int offset)
    {
        Prepare(bounds); _graphics!.Clear(Color.Transparent); _alpha.SetColorMatrix(new ColorMatrix { Matrix33 = (float)opacity });
        _graphics.DrawImage(image, new Rectangle(0, offset, image.Width, image.Height), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, _alpha); Present();
    }
    internal void PrepareBackstageBackground(Bitmap image, Rectangle bounds)
    {
        Prepare(bounds);
        _graphics!.DrawImageUnscaled(image, Point.Empty);
        _graphics.Flush();
    }
    internal void PresentBackstageBackground(Rectangle pane, byte opacity)
    {
        var clip = Rectangle.Intersect(_bounds, pane);
        if (clip.Width > 0 && clip.Height > 0)
            Publish(clip, new Point(clip.X - _bounds.X, clip.Y - _bounds.Y), opacity, position: true);
    }
    internal void RenderCaption(RibbonForm form, RibbonControl ribbon)
    {
        Prepare(form.RectangleToScreen(form.CaptionHostBounds));
        _graphics!.Clear(Color.Transparent);
        // Composited theme text needs a real selected DIB/DC. A GDI+ image HDC
        // can substitute its stock font when drawing the transparent caption.
        (_captionBuffer ??= new()).Paint(_graphics, _bounds.Size, _bounds.Height, Color.Transparent,
            graphics => form.PaintCaption(graphics, ribbon, composited: true, foregroundOnly: true), copyToDestination: false);
        _graphics.DrawImageUnscaled(_captionBuffer.Image, Point.Empty);
        Present();
    }
    internal void RenderBackstageApplicationButton(RibbonControl ribbon, bool closing)
    {
        var visual = ribbon.ApplicationButtonBounds;
        int shadow = Layout.RibbonLayoutEngine.Scale(ribbon.Theme.ApplicationButtonAppearance?.ShadowBlur ?? 0, ribbon.DeviceDpi) + 2;
        var canvas = Rectangle.Inflate(visual, shadow, shadow);
        Prepare(ribbon.RectangleToScreen(canvas)); _graphics!.Clear(Color.Transparent);
        ribbon.Painter.DrawFileButton(new(_graphics, new(visual.Left - canvas.Left, visual.Top - canvas.Top, visual.Width, visual.Height),
            ribbon.Theme, ribbon.Font, ribbon.DeviceDpi)
        {
            ApplicationButtonShape = RibbonApplicationButtonShape.Orb, ApplicationButtonIcon = ribbon.ApplicationButtonIcon,
            FileMenuPreviewOpen = true, FileMenuClosing = closing,
            Hot = closing && visual.Contains(ribbon.PointToClient(Control.MousePosition)), Density = ribbon.Density
        }, ribbon.FileMenu);
        Present(stationary: true);
    }
    private void Prepare(Rectangle bounds) { if (_bitmap?.Size != bounds.Size) Allocate(bounds.Size); _bounds = bounds; }
    private void Present(bool stationary = false)
    {
        _graphics!.Flush();
        var bounds = _bounds;
        if (stationary)
        {
            int length = checked(bounds.Width * bounds.Height * 4);
            if (_pendingPixels?.Length != length) _pendingPixels = new byte[length];
            var data = _bitmap!.LockBits(new(Point.Empty, bounds.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try { Marshal.Copy(data.Scan0, _pendingPixels, 0, length); }
            finally { _bitmap.UnlockBits(data); }
            // Retain renderer/icon callbacks, but avoid republishing an identical
            // stationary layer and raising its native window on every pane tick.
            if (_publishedBounds == bounds && _publishedPixels is not null && _pendingPixels.AsSpan().SequenceEqual(_publishedPixels)) return;
        }
        // Updating pixels in place must not keep raising the drawing window.
        // A child can still need raising after the live controls are reordered.
        bool position = _publishedBounds != bounds || (!stationary && _clipOwner is not null && GetWindow(Handle, 3) != 0);
        Publish(bounds, Point.Empty, 255, position);
        _publishedBounds = bounds;
        if (stationary) (_publishedPixels, _pendingPixels) = (_pendingPixels, _publishedPixels);
    }
    private void Publish(Rectangle bounds, Point source, byte opacity, bool position)
    {
        // Keep the child bitmap's compositor origin and HWND placement in the
        // same parent-client space. Correct HWND rectangles alone do not catch
        // a screen-space bitmap being composited over sibling controls.
        var size = bounds.Size; var location = _clipOwner?.PointToClient(bounds.Location) ?? bounds.Location; var blend = new Blend { Alpha = opacity, Format = 1 };
        if (!UpdateLayeredWindow(Handle, 0, ref location, ref size, _dc, ref source, 0, ref blend, 2)) { int error = Marshal.GetLastWin32Error(); throw new Win32Exception(error, "Native drawing plane failed: " + error); }
        if (position)
            SetWindowPos(Handle, 0, location.X, location.Y, bounds.Width, bounds.Height, 0x0050); // NOACTIVATE | SHOWWINDOW
        PublicationCount++;
    }
    private void Allocate(Size size)
    {
        ReleaseBuffer(); _dc = CreateCompatibleDC(0); var info = new BitmapInfo { Size = 40, Width = size.Width, Height = -size.Height, Planes = 1, BitCount = 32 };
        _dib = CreateDIBSection(_dc, ref info, 0, out var bits, 0, 0);
        if (_dc == 0 || _dib == 0 || bits == 0) throw new Win32Exception(Marshal.GetLastWin32Error());
        _old = SelectObject(_dc, _dib); _bitmap = new(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppPArgb, bits); _graphics = Graphics.FromImage(_bitmap);
    }
    internal Bitmap CaptureFrame() => (Bitmap)_bitmap!.Clone();
    internal Rectangle Bounds => _bounds;
    private void ReleaseBuffer()
    {
        _captionBuffer?.Dispose(); _captionBuffer = null;
        _publishedBounds = Rectangle.Empty; _publishedPixels = _pendingPixels = null;
        _graphics?.Dispose(); _graphics = null; _bitmap?.Dispose(); _bitmap = null;
        if (_old != 0) { SelectObject(_dc, _old); _old = 0; } if (_dib != 0) { DeleteObject(_dib); _dib = 0; } if (_dc != 0) { DeleteDC(_dc); _dc = 0; }
    }
    public void Dispose() { ReleaseBuffer(); _alpha.Dispose(); if (Handle != 0) DestroyHandle(); }
    [StructLayout(LayoutKind.Sequential)] private struct BitmapInfo { internal uint Size; internal int Width, Height; internal ushort Planes, BitCount; internal uint Compression, ImageSize; internal int X, Y; internal uint Colors, Important; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] private struct Blend { internal byte Operation, Flags, Alpha, Format; }
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll", SetLastError = true)] private static extern nint CreateDIBSection(nint dc, ref BitmapInfo info, uint usage, out nint bits, nint section, uint offset);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc, nint item);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint item);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UpdateLayeredWindow(nint window, nint destination, ref Point location, ref Size size, nint source, ref Point sourcePoint, uint key, ref Blend blend, uint flags);
    [DllImport("user32.dll")] private static extern nint GetWindow(nint window, uint relation);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
}
