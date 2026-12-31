using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Imaging;

namespace RibbonKit.WinForms;

// Hold the composed document for opaque Backstage motion, or the closed
// ribbon and document view for a fade over native material.
internal sealed class RibbonBackstageBackground : IDisposable
{
    private readonly Form _form;
    private readonly Rectangle _bounds;
    private readonly Bitmap _image;
    private Drawing? _drawing;
    private readonly Rectangle _clientBounds;
    private readonly Rectangle _pane;
    private readonly RibbonTheme _theme;
    private readonly RibbonWindowBackdrop _backdrop;
    internal bool IsMaterial { get; }

    private RibbonBackstageBackground(RibbonControl ribbon, Form form, Rectangle pane, Rectangle bounds, Bitmap image)
    {
        (_form, _bounds, _image) = (form, bounds, image);
        _clientBounds = form.RectangleToScreen(form.ClientRectangle);
        _pane = pane;
        _theme = ribbon.Theme;
        _backdrop = ribbon.WindowHost?.EffectiveBackdrop ?? RibbonWindowBackdrop.None;
        IsMaterial = ribbon.UsesMaterialBackstage;
    }
    internal static RibbonBackstageBackground? Capture(RibbonControl ribbon, Form form, Rectangle pane)
    {
        if (!form.ContainsFocus || ribbon.AnimationLevel == RibbonAnimationLevel.None || ribbon.BackstageMotionPolicy.PaneDuration == 0 || !ribbon.CanAnimateBackstage || !ribbon.Motion.SystemEnabled ||
            form.Opacity != 1 || form.TransparencyKey != Color.Empty || form.WindowState == FormWindowState.Minimized) return null;
        var content = form is RibbonForm host ? host.FrameContentBounds : form.ClientRectangle;
        var client = form.RectangleToScreen(content);
        int top = ribbon.UsesMaterialBackstage && form is RibbonForm material
            ? form.PointToScreen(new(0, Math.Max(pane.Top, material.CaptionHostBounds.Bottom))).Y
            : ribbon.PointToScreen(new(0, ribbon.Height)).Y;
        top = Math.Clamp(top, client.Top, client.Bottom);
        var bounds = Rectangle.FromLTRB(client.Left, top, client.Right, client.Bottom);
        if (bounds.Width < 1 || bounds.Height < 1 || (long)bounds.Width * bounds.Height > 4_194_304 || !SystemInformation.VirtualScreen.Contains(bounds)) return null;
        Bitmap? image = null;
        try
        {
            if (ribbon.UsesMaterialBackstage) RibbonDrawingHold.UpdatePending(form.Handle);
            image = new(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
            using (var graphics = Graphics.FromImage(image))
            {
                graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                if (ribbon.UsesMaterialBackstage && ribbon.BackstageKeepsHeaders)
                    ribbon.PaintBackstageBodyEdge(graphics, bounds.Location);
            }
            return new(ribbon, form, pane, bounds, image);
        }
        catch (Win32Exception error) { image?.Dispose(); Trace.WriteLine("Backstage background unavailable: " + error.Message); return null; }
        catch { image?.Dispose(); throw; }
    }
    internal bool Matches(RibbonControl ribbon, Form form, Rectangle pane) =>
        ReferenceEquals(_form, form) && _clientBounds == form.RectangleToScreen(form.ClientRectangle)
        && _pane == pane && ReferenceEquals(_theme, ribbon.Theme) && _backdrop == ribbon.WindowHost?.EffectiveBackdrop;

    internal void PrepareBlend(RibbonMotionWindow window) => window.PrepareBackstageBackground(_image, _bounds);
    internal void ShowBehind(Control surface)
    {
        _drawing = new(_image) { Visible = false, Bounds = new(_form.PointToClient(_bounds.Location), _bounds.Size) };
        _form.SuspendLayout();
        try
        {
            _form.Controls.Add(_drawing);
            _form.Controls.SetChildIndex(_drawing, Math.Min(_form.Controls.GetChildIndex(surface) + 1, _form.Controls.Count - 1));
            _drawing.Visible = true; _drawing.Update();
        }
        finally { _form.ResumeLayout(false); }
    }
    public void Dispose() { _drawing?.Dispose(); _drawing = null; _image.Dispose(); }
    // Office 2007 uses the hold over native material too. Redirect the
    // snapshot as an opaque child, just like the live document it covers.
    private sealed class Drawing : RibbonBackdropPanel
    {
        private readonly Bitmap _image;
        internal Drawing(Bitmap image)
        {
            _image = image; TabStop = false; CausesValidation = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.Selectable, false);
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) => e.Graphics.DrawImageUnscaled(_image, Point.Empty);
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x84) { message.Result = -1; return; } // Passive drawing, never a native input target.
            base.WndProc(ref message);
        }
    }
}
