using System.Diagnostics;
using System.ComponentModel;
using System.Drawing.Imaging;

namespace RibbonKit.WinForms;

// Translate the one live surface, including its native pages. Only its location
// changes alongside temporary native opacity; child layout, handles and ownership stay intact.
internal sealed class RibbonBackstageMotion : IDisposable
{
    private readonly RibbonControl _ribbon;
    private readonly RibbonBackstageSurface _surface;
    private readonly Form _form;
    private readonly Point _origin;
    private readonly int _width;
    private readonly int _travel;
    private readonly bool _workspace;
    private readonly bool _reuseDrawing;
    private readonly RibbonBackstageMotionPolicy _policy;
    // Cap this large native scene near 60 updates/second; progress uses elapsed
    // time, so pacing does not extend its authored transition duration.
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private Action? _completed;
    private long _start;
    private bool _disposed, _subscribed;
    private RibbonBackstageBackground? _background;
    private RibbonMotionWindow? _materialBlend;
    private RibbonMotionWindow? _applicationButton;
    private Bitmap? _titleToolbar;
    internal Rectangle TitleToolbarBounds { get; private set; }
    internal bool OwnsApplicationButton => !_disposed && _applicationButton is not null;
    internal bool BlendsFromOwner => !_disposed && _materialBlend is not null;
    internal Bitmap? CaptureApplicationButton() => _applicationButton?.CaptureFrame();
    internal Bitmap? CaptureMaterialBackground() => _materialBlend?.CaptureFrame();
    internal Rectangle ApplicationButtonPlaneBounds => _applicationButton?.Bounds ?? Rectangle.Empty;
    internal nint ApplicationButtonPlaneHandle => _applicationButton?.Handle ?? 0;
    internal int ApplicationButtonPublications => _applicationButton?.PublicationCount ?? 0;
    internal bool IsRunning => !_disposed;
    internal bool IsClosing { get; }
    internal Rectangle Bounds { get; }
    internal Point Origin => _origin;
    internal int VisibleWidth => Math.Clamp(_width - Math.Abs(_surface.Left - _origin.X), 0, _width);
    internal byte Opacity => _surface.MotionAlpha;

    private RibbonBackstageMotion(RibbonControl ribbon, RibbonBackstageSurface surface, Form form, bool closing, Action? completed, RibbonBackstageMotionPolicy policy)
    {
        _ribbon = ribbon; _surface = surface; _form = form; IsClosing = closing; _completed = completed;
        _origin = surface.Location; _width = surface.Width;
        _workspace = ribbon.Theme.BackstageStyle == RibbonBackstageStyle.Office2007;
        _reuseDrawing = closing && surface.HasMotionDrawing;
        _policy = policy;
        _travel = _policy.PaneTravel(_width);
        Bounds = surface.RectangleToScreen(surface.ClientRectangle);
        _timer.Tick += Tick;
    }
    internal static RibbonBackstageMotion? Prepare(RibbonControl ribbon, RibbonBackstageSurface surface, Form form, bool closing = false, Action? completed = null)
    {
        var policy = ribbon.BackstageMotionPolicy;
        if (ribbon.AnimationLevel == RibbonAnimationLevel.None || !ribbon.CanAnimateBackstage || !ribbon.Motion.SystemEnabled ||
            form.WindowState == FormWindowState.Minimized || form.Opacity != 1 || form.TransparencyKey != Color.Empty ||
            surface.Width < 1 || surface.Height < 1 || policy.PaneDuration == 0 || surface.HasApplicationOpacity) return null;
        var motion = new RibbonBackstageMotion(ribbon, surface, form, closing, completed, policy);
        try
        {
            // Let the first native drawing finish before exposing even an
            // opening whose authored fade starts at full opacity.
            byte alpha = closing ? policy.PaneOpacity(0, closing: true) : (byte)1;
            surface.AcquireMotionOpacity(alpha);
            surface.SetMotionAlpha(alpha);
            if (!closing) motion.CaptureTitleToolbar();
            // Material Backstage uses a separate page layer. The opaque
            // Office 2007 workspace still needs a full-origin paint on Acrylic.
            if (!closing && ribbon.UsesMaterialBackstage)
                motion.MovePane(motion._travel);
            return motion;
        }
        catch (Win32Exception error) { Trace.WriteLine("Backstage motion skipped: " + error.Message); motion.Cancel(); return null; }
        catch { motion.Cancel(); throw; }
    }
    internal void Start()
    {
        if (_disposed) return;
        if (!_surface.Visible || !_ribbon.IsBackstageOpen) { Dispose(); return; }
        _surface.ClientSizeChanged += Unsafe; _surface.HandleDestroyed += Unsafe; _surface.VisibleChanged += Visibility; _surface.Disposed += Unsafe;
        _form.LocationChanged += Unsafe; _form.Deactivate += Unsafe; _form.HandleDestroyed += Unsafe;
        _subscribed = true;
        try
        {
            if (IsClosing) CaptureTitleToolbar();
            if (_ribbon.BackstageKeepsHeaders && _ribbon.UsesMaterialBackstage && _ribbon.WindowHost?.AeroFrameSettings is not null)
                _surface.MotionRailSource = new object();
            if (_workspace && _ribbon.EffectiveApplicationButtonShape == RibbonApplicationButtonShape.Orb)
            {
                // Publish before transferring paint ownership. Native seed/flush
                // callbacks must never suppress File for a still-hidden plane.
                var drawing = new RibbonMotionWindow(_form, clipToOwner: true);
                try
                {
                    drawing.RenderBackstageApplicationButton(_ribbon, IsClosing);
                    if (_disposed) { drawing.Dispose(); return; }
                    _applicationButton = drawing;
                    _surface.Invalidate(_surface.HeaderBounds, true);
                }
                catch { drawing.Dispose(); throw; }
            }
            if (!IsClosing)
            {
                // Force the seed paint while the opaque workspace is still
                // unclipped at alpha one. Pending damage alone can leave
                // unpainted pixels in the redirected surface during travel.
                _surface.RepaintBackdrop(publishOpacity: false);
                if (_disposed) return;
                if (_workspace) _ribbon.InvalidateBackstageCaption();
                SetProgress(0);
            }
            // Closing normally starts from a fully painted native layer. Only
            // seed a new one if motion was enabled after the pane was shown.
            else PaintFrame(retainPage: _reuseDrawing || _surface.RetainsMotionRail);
            // Cold native drawing can outlast the transition itself. Start its
            // clock only after frame zero is ready, including under CPU load.
            if (_disposed) return;
            _start = Stopwatch.GetTimestamp(); _timer.Start();
        }
        catch (Win32Exception error) { Trace.WriteLine("Backstage presentation skipped: " + error.Message); Dispose(); }
        catch { Dispose(); throw; }
    }
    // Capture only the caption commands, never the title or native caption
    // controls. They remain live throughout both directions of the pane fade.
    private void CaptureTitleToolbar()
    {
        if (!_ribbon.UsesLunaBackstage || !_ribbon.HasWindowCaption ||
            _ribbon.EffectiveQuickAccessPosition != RibbonQuickAccessPosition.TitleBar) return;
        TitleToolbarBounds = _ribbon.Snapshot.QuickAccessBounds;
        if (TitleToolbarBounds is { Width: > 0, Height: > 0 })
            _titleToolbar = _ribbon.CaptureQuickAccessMotion(TitleToolbarBounds);
    }

    internal void PaintTitleToolbar(Graphics graphics)
    {
        if (_titleToolbar is null || Opacity == 255) return;
        using var alpha = new ImageAttributes();
        alpha.SetColorMatrix(new ColorMatrix { Matrix33 = (255 - Opacity) / 255f });
        graphics.DrawImage(_titleToolbar, TitleToolbarBounds, 0, 0, _titleToolbar.Width, _titleToolbar.Height, GraphicsUnit.Pixel, alpha);
    }

    internal void HoldBackground(RibbonBackstageBackground? background)
    {
        _background = background;
        if (_disposed || background is null) return;
        try { background.ShowBehind(_surface); }
        catch (Win32Exception error) { Trace.WriteLine("Backstage background skipped: " + error.Message); Dispose(); }
        catch { Dispose(); throw; }
    }
    internal bool UseMaterialBackground(RibbonBackstageBackground background)
    {
        if (_disposed) return false;
        // The stationary closed view is composited over the native pane at
        // the inverse alpha. The material inside the pane never replaces the
        // owner view before it has actually faded in.
        try
        {
            _materialBlend = new RibbonMotionWindow(_form, clipToOwner: true, name: "Ribbon Backstage background");
            background.PrepareBlend(_materialBlend);
            // Showing the native pane can erase the still-exposed end of a
            // document editor. Cover its full width during first layout and paint.
            if (!IsClosing)
                _materialBlend.PresentBackstageBackground(Bounds, 255);
            _surface.SetMotionAlpha(Opacity, blendFromOwner: true);
            return true;
        }
        catch (Win32Exception error)
        {
            Trace.WriteLine("Backstage blend unavailable: " + error.Message);
            _materialBlend?.Dispose();
            _materialBlend = null;
            return false;
        }
        catch { Dispose(); throw; }
    }
    internal void SetProgress(double progress)
    {
        if (_disposed) return;
        double p = _policy.PaneProgress(progress);
        _surface.SetMotionAlpha(_policy.PaneOpacity(progress, IsClosing), blendFromOwner: _materialBlend is not null);
        int offset = (int)Math.Round(_travel * (IsClosing ? p : 1 - p));
        if (!IsClosing && _materialBlend is { } blend)
        {
            // Opening gains coverage. Publish the blend over the new strip
            // before the live pane covers those owner pixels.
            var pane = Bounds;
            if (progress > 0) pane.Offset(HorizontalOffset(offset), 0);
            blend.PresentBackstageBackground(pane, (byte)(255 - Opacity));
        }
        MovePane(offset);
        PaintFrame(retainPage: true);
    }
    private int HorizontalOffset(int offset) => _ribbon.IsRtl ? offset : -offset;
    private void MovePane(int offset) => _surface.MoveForMotion(new(_origin.X + HorizontalOffset(offset), _origin.Y));
    private void PaintFrame(bool retainPage = false)
    {
        _surface.RepaintBackdrop(retainPage, publishOpacity: false);
        if (_disposed) return;
        if (!_surface.RetainsMotionRail)
        {
            // The 2007 caption and published Orb are stationary. Only an
            // explicitly enabled caption tint follows the pane's fade.
            if (!_workspace || !_ribbon.BackstageCaptionTintBounds.IsEmpty) _ribbon.InvalidateBackstageCaption();
            _surface.PublishMotionOpacity();
        }
        else if (!_ribbon.BackstageCaptionTintBounds.IsEmpty) _ribbon.InvalidateBackstageCaption();
        _applicationButton?.RenderBackstageApplicationButton(_ribbon, IsClosing);
        if (IsClosing)
            _materialBlend?.PresentBackstageBackground(_surface.RectangleToScreen(_surface.ClientRectangle), (byte)(255 - Opacity));
    }
    private void Tick(object? sender, EventArgs e)
    {
        if (!_ribbon.Motion.SystemEnabled || _ribbon.AnimationLevel == RibbonAnimationLevel.None) { Dispose(); return; }
        double progress = Stopwatch.GetElapsedTime(_start).TotalMilliseconds / _policy.PaneDuration;
        try { SetProgress(progress); }
        catch { Dispose(); throw; }
        if (progress >= 1) Dispose();
    }
    internal bool ObserveInput(ref Message message)
    {
        // Pane movement can also generate mouse moves under a stationary
        // pointer. Settle for deliberate input before dispatching it.
        if (!IsRunning || message.Msg is not (0x100 or 0x104 or 0x201 or 0x204 or 0x207 or 0x20A or 0x20E or 0x240 or 0x246)) return false;
        var control = Control.FromChildHandle(message.HWnd);
        if (control?.FindForm() != _form) return false;
        bool keyboard = message.Msg is 0x100 or 0x104;
        bool altF4 = keyboard && (Keys)(int)message.WParam == Keys.F4 && Control.ModifierKeys.HasFlag(Keys.Alt);
        bool consume = IsClosing && (keyboard || Bounds.Contains(Cursor.Position)) && !altF4;
        Dispose();
        return consume;
    }
    internal void Cancel() { _completed = null; Dispose(); }
    private void Unsafe(object? sender, EventArgs e) => Dispose();
    private void Visibility(object? sender, EventArgs e) { if (!_surface.Visible) Dispose(); }
    public void Dispose()
    {
        if (_disposed) return; _disposed = true; _timer.Stop();
        _titleToolbar?.Dispose(); _titleToolbar = null;
        _surface.MotionRailSource = null;
        if (_subscribed)
        {
            _surface.ClientSizeChanged -= Unsafe; _surface.HandleDestroyed -= Unsafe; _surface.VisibleChanged -= Visibility; _surface.Disposed -= Unsafe;
            _form.LocationChanged -= Unsafe; _form.Deactivate -= Unsafe; _form.HandleDestroyed -= Unsafe; _subscribed = false;
        }
        var completed = _completed; _completed = null;
        try { completed?.Invoke(); } // Hide before restoring the closing location.
        finally
        {
            try
            {
                if (!_surface.IsDisposed)
                {
                    _surface.MoveForMotion(_origin, clipFrame: false);
                    if (_applicationButton is not null) _surface.Invalidate(_surface.HeaderBounds, true);
                    _surface.RestoreMotionOpacity();
                }
                if (_applicationButton is not null && !_ribbon.IsDisposed)
                {
                    _ribbon.Invalidate(_ribbon.ApplicationButtonBounds); _ribbon.Update();
                }
            }
            finally
            {
                try { _background?.Dispose(); }
                finally
                {
                    _background = null;
                    try { _applicationButton?.Dispose(); }
                    finally
                    {
                        _applicationButton = null;
                        try
                        {
                            // Paint the uncovered ribbon and document before removing
                            // the last animation frame, including on solid windows.
                            if (IsClosing && _form is { IsDisposed: false, IsHandleCreated: true, Visible: true })
                                RibbonDrawingHold.UpdatePending(_form.Handle);
                            _ribbon.InvalidateBackstageCaption();
                        }
                        finally { _materialBlend?.Dispose(); _timer.Dispose(); }
                    }
                }
            }
        }
    }
}
