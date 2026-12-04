using System.ComponentModel;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

/// <summary>A native MDI document form that draws its caption using the parent ribbon's palette.</summary>
[DesignerCategory("Form")]
public class RibbonMdiChildForm : Form
{
    private const int NcActivate = 0x86, NcPaint = 0x85, NcMouseMove = 0xA0, NcMouseLeave = 0x2A2;
    private const int NcButtonDown = 0xA1, NcDrawCaption = 0xAE, NcDrawFrame = 0xAF, GetTitleBarInfoEx = 0x33F;
    private const int Minimize = 8, Maximize = 9, CloseButton = 20, Help = 21;
    private const int Unavailable = 0x1, Pressed = 0x8, InvisibleOrOffscreen = 0x18000;
    private RibbonBackdropBuffer? _captionBuffer;
    private RoundedPainter? _buttonPainter;
    private bool _paintingCaption;
    private int _hotCaptionButton;

    /// <summary>Initializes a document that can be designed and used as a standard WinForms MDI child.</summary>
    public RibbonMdiChildForm() { }

    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        int message = m.Msg;
        int previousHot = _hotCaptionButton;
        if (message == NcMouseMove)
        {
            int hot = (int)m.WParam;
            _hotCaptionButton = hot is Minimize or Maximize or CloseButton or Help ? hot : 0;
            if (_hotCaptionButton != 0 && previousHot != _hotCaptionButton && MdiParent is RibbonForm)
            {
                var track = new MouseTracking { Size = Marshal.SizeOf<MouseTracking>(), Flags = 0x12, Window = Handle };
                TrackMouseEvent(ref track);
            }
        }
        else if (message is NcMouseLeave or NcActivate) _hotCaptionButton = 0;

        // The native window keeps its resize frame, button hit targets and
        // system commands. Repaint alternate native caption paths as well.
        base.WndProc(ref m);
        if (previousHot != _hotCaptionButton || message is NcPaint or NcActivate or NcDrawCaption or NcDrawFrame
            or NcButtonDown or 0xC or 0x80 or 0x5 or 0x222) // WM_SETTEXT, WM_SETICON, WM_SIZE, WM_MDIACTIVATE
            PaintDocumentCaption();
        else if (message == 0x317 && (m.LParam & 2) != 0) // WM_PRINT with PRF_NONCLIENT
            PaintDocumentCaption(m.WParam);
    }

    internal void RefreshDocumentCaption()
    {
        if (IsHandleCreated && Visible)
            RedrawWindow(Handle, 0, 0, 0x541); // INVALIDATE | NOCHILDREN | UPDATENOW | FRAME
    }

    private void PaintDocumentCaption(nint destination = 0)
    {
        if (_paintingCaption || !IsHandleCreated || !Visible || Disposing || DesignMode || SystemInformation.HighContrast ||
            MdiParent is not RibbonForm { Ribbon: { IsDisposed: false } ribbon } host || IsZoomed(Handle)) return;

        _paintingCaption = true;
        nint window = Handle;
        nint dc = 0;
        try
        {
            var info = new TitleBarInformation { Size = Marshal.SizeOf<TitleBarInformation>() };
            SendMessage(window, GetTitleBarInfoEx, 0, ref info);
            var title = info.Title.Bounds;
            if (title.Width <= 0 || title.Height <= 0 || (info.TitleState & InvisibleOrOffscreen) != 0 ||
                !GetWindowRect(window, out var frame)) return;

            var client = RectangleToScreen(ClientRectangle);
            var band = Rectangle.Intersect(frame.Bounds, Rectangle.FromLTRB(
                Math.Min(client.Left, title.Left), title.Top, Math.Max(client.Right, title.Right), title.Bottom));
            if (!RibbonBackdropBuffer.SupportsSize(band.Size)) return;
            dc = destination != 0 ? destination : GetWindowDC(window);
            if (dc == 0) return;
            bool rtl = RightToLeft == RightToLeft.Yes && RightToLeftLayout;
            // Native caption rectangles are physical screen coordinates.
            if (rtl && destination == 0) SetLayout(dc, 0);

            var theme = ribbon.Theme;
            bool active = host.ActiveMdiChild == this && host.ContainsFocus;
            var fill = theme.TitleBarBackgroundFill ?? new RibbonFill(theme.TitleBarBackground.IsEmpty ? theme.Background : theme.TitleBarBackground);
            fill = RibbonFillColors.Map(fill, color => RibbonAccentStateSettings.Wash(
                active ? theme.Accent : theme.Surface, Color.FromArgb(255, color), active ? .08 : .55).Start);
            var origin = new Point(band.Left - frame.Left, band.Top - frame.Top);
            using var graphics = Graphics.FromHdc(dc);
            (_captionBuffer ??= new()).Paint(graphics, band.Size, band.Height, fill.Start, Paint, opaque: true, origin: origin);

            void Paint(Graphics canvas)
            {
                var bounds = new Rectangle(origin, band.Size);
                var context = new RibbonPaintContext(canvas, bounds, theme, Font, DeviceDpi) { BackgroundBounds = bounds };
                ribbon.Painter.PaintFill(context, fill);
                var text = Rectangle.Intersect(title, band);
                var iconArea = rtl
                    ? Rectangle.FromLTRB(title.Right, band.Top, band.Right, band.Bottom)
                    : Rectangle.FromLTRB(band.Left, band.Top, title.Left, band.Bottom);
                int side = Math.Min(RibbonLayoutEngine.Scale(16, DeviceDpi), Math.Min(iconArea.Width, iconArea.Height));
                if (side > 0 && ShowIcon && ControlBox && Icon is { } icon)
                    canvas.DrawIcon(icon, Local(new(iconArea.Left + (iconArea.Width - side) / 2,
                        iconArea.Top + (iconArea.Height - side) / 2, side, side)));

                DrawButton(info.Minimize, info.MinimizeState, Minimize);
                DrawButton(info.Maximize, info.MaximizeState, Maximize);
                DrawButton(info.Help, info.HelpState, Help);
                DrawButton(info.Close, info.CloseState, CloseButton);

                text.Inflate(-RibbonLayoutEngine.Scale(4, DeviceDpi), 0);
                if (text.Width <= 0) return;
                var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping | TextFormatFlags.PreserveGraphicsTranslateTransform;
                if (rtl) flags |= TextFormatFlags.RightToLeft | TextFormatFlags.Right;
                var titleInk = !active ? theme.SecondaryText : theme.TitleBarForeground.IsEmpty ? theme.Foreground : theme.TitleBarForeground;
                TextRenderer.DrawText(canvas, Text, Font, Local(text), titleInk, flags);

                void DrawButton(NativeRectangle rectangle, int state, int button)
                {
                    var target = Rectangle.Intersect(rectangle.Bounds, band);
                    if (target.Width <= 0 || target.Height <= 0 || (state & InvisibleOrOffscreen) != 0) return;
                    if (rtl) text = Rectangle.FromLTRB(Math.Clamp(target.Right, text.Left, text.Right), text.Top, text.Right, text.Bottom);
                    else text.Width = Math.Clamp(target.Left, text.Left, text.Right) - text.Left;
                    var slot = Local(target);
                    bool enabled = (state & Unavailable) == 0;
                    if (button == Help)
                    {
                        TextRenderer.DrawText(canvas, "?", Font, slot, theme.Foreground,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                            TextFormatFlags.PreserveGraphicsClipping | TextFormatFlags.PreserveGraphicsTranslateTransform);
                        return;
                    }
                    var palette = enabled ? theme : theme with
                    {
                        Foreground = theme.SecondaryText,
                        CaptionButtonAppearance = theme.CaptionButtonAppearance is { } appearance
                            ? appearance with { GlyphColor = theme.SecondaryText } : null
                    };
                    bool restore = WindowState == FormWindowState.Minimized && button == Minimize;
                    var buttonContext = context with { Bounds = slot, Theme = palette, Hot = enabled && _hotCaptionButton == button, Pressed = (state & Pressed) != 0 };
                    RibbonCaptionButtonRenderer.Draw(_buttonPainter ??= new(), buttonContext, restore ? Maximize : button, restore,
                        foregroundOnly: false, cleared => ribbon.Painter.PaintFill(context with { Bounds = cleared }, fill));
                }
            }

            Rectangle Local(Rectangle screenBounds)
            {
                screenBounds.Offset(-frame.Left, -frame.Top);
                return screenBounds;
            }
        }
        finally
        {
            if (dc != 0 && destination == 0) ReleaseDC(window, dc);
            _paintingCaption = false;
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _captionBuffer?.Dispose();
            _buttonPainter?.Dispose();
        }
        base.Dispose(disposing);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRectangle
    {
        internal int Left, Top, Right, Bottom;
        internal readonly Rectangle Bounds => Rectangle.FromLTRB(Left, Top, Right, Bottom);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TitleBarInformation
    {
        internal int Size;
        internal NativeRectangle Title;
        // TITLEBARINFOEX contains two arrays in this order.
        internal int TitleState, ReservedState, MinimizeState, MaximizeState, HelpState, CloseState;
        internal NativeRectangle ReservedTitle, Reserved, Minimize, Maximize, Help, Close;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseTracking
    {
        internal int Size, Flags;
        internal nint Window;
        internal uint HoverTime;
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nint wParam, ref TitleBarInformation info);
    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint window, out NativeRectangle bounds);
    [DllImport("user32.dll")]
    private static extern bool IsZoomed(nint window);
    [DllImport("user32.dll")]
    private static extern nint GetWindowDC(nint window);
    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint window, nint dc);
    [DllImport("user32.dll")]
    private static extern bool TrackMouseEvent(ref MouseTracking tracking);
    [DllImport("user32.dll")]
    private static extern bool RedrawWindow(nint window, nint bounds, nint region, uint flags);
    [DllImport("gdi32.dll")]
    private static extern uint SetLayout(nint dc, uint layout);
}
