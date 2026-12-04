using System.ComponentModel;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

/// <summary>A native MDI document form that draws its frame using the parent ribbon's palette.</summary>
[DesignerCategory("Form")]
public class RibbonMdiChildForm : Form
{
    private const int NcActivate = 0x86, NcPaint = 0x85, NcMouseMove = 0xA0, NcMouseLeave = 0x2A2;
    private const int NcButtonDown = 0xA1, NcButtonUp = 0xA2, NcButtonDoubleClick = 0xA3;
    private const int NcDrawCaption = 0xAE, NcDrawFrame = 0xAF, GetTitleBarInfoEx = 0x33F;
    private const int ClientMouseMove = 0x200, ButtonUp = 0x202, CaptureChanged = 0x215, CancelMode = 0x1F;
    private const int NcHitTest = 0x84, SysCommand = 0x112, Print = 0x317;
    private const int Minimize = 8, Maximize = 9, CloseButton = 20, Help = 21;
    private const int Unavailable = 0x1, InvisibleOrOffscreen = 0x18000;
    private RibbonBackdropBuffer? _captionBuffer;
    private RoundedPainter? _buttonPainter;
    private bool _paintingCaption;
    private int _hotCaptionButton, _pressedCaptionButton;

    /// <summary>Initializes a document that can be designed and used as a standard WinForms MDI child.</summary>
    public RibbonMdiChildForm() { }

    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        if (MdiParent is not RibbonForm { Ribbon: { IsDisposed: false } ribbon } host || !Visible || Disposing ||
            DesignMode || SystemInformation.HighContrast || FormBorderStyle == FormBorderStyle.None || IsZoomed(m.HWnd))
        {
            if (_pressedCaptionButton != 0)
            {
                _pressedCaptionButton = _hotCaptionButton = 0;
                Capture = false;
            }
            base.WndProc(ref m);
            return;
        }

        // Preserve DefMDIChildProc's window geometry and system commands.
        // Only the nonclient pixels and the caption button tracking are ours.
        switch (m.Msg)
        {
            case NcHitTest:
                base.WndProc(ref m);
                if ((int)m.Result is 2 or 3 or Minimize or Maximize or CloseButton or Help)
                {
                    // Iconic MDI children can report hit slots at different
                    // positions from their title-bar accessibility rectangles.
                    // Give the painted buttons and their actions one geometry.
                    var info = ReadTitleBar(m.HWnd);
                    if (info.HasCaption)
                    {
                        int target = info.ButtonAt(UnpackPoint(m.LParam));
                        if (target != 0) m.Result = target;
                        else if (IsCaptionButton((int)m.Result)) m.Result = 2; // HTCAPTION
                    }
                }
                return;
            case NcPaint or NcDrawCaption or NcDrawFrame:
                if (!PaintDocumentFrame(host, ribbon)) base.WndProc(ref m);
                return;
            case NcActivate:
                if (m.WParam == 0) _hotCaptionButton = 0;
                nint region = m.LParam;
                m.LParam = -1; // Update native activation without repainting its frame.
                try { base.WndProc(ref m); }
                finally { m.LParam = region; }
                PaintDocumentFrame(host, ribbon);
                return;
            case NcButtonDown or NcButtonDoubleClick when IsCaptionButton((int)m.WParam):
                int button = (int)m.WParam;
                if (CaptionCommand(button, m.HWnd) != 0)
                {
                    if (!IsIconic(m.HWnd)) Activate();
                    _hotCaptionButton = _pressedCaptionButton = button;
                    Capture = true;
                    PaintDocumentFrame(host, ribbon, captionOnly: true);
                }
                m.Result = 0;
                return;
            case ButtonUp or NcButtonUp when _pressedCaptionButton != 0:
                var point = UnpackPoint(m.LParam);
                if (m.Msg == ButtonUp) point = PointToScreen(point);
                int hit = CaptionButtonAt(m.HWnd, point);
                int command = hit == _pressedCaptionButton ? CaptionCommand(hit, m.HWnd) : 0;
                _pressedCaptionButton = 0;
                Capture = false;
                _hotCaptionButton = 0;
                if (hit == 0) PaintDocumentFrame(host, ribbon, captionOnly: true);
                else UpdateHotButton(hit, host, ribbon);
                if (command != 0) PostMessage(m.HWnd, SysCommand, command, PackPoint(point));
                m.Result = 0;
                return;
            case ClientMouseMove when _pressedCaptionButton != 0:
                UpdateHotButton(CaptionButtonAt(m.HWnd, PointToScreen(UnpackPoint(m.LParam))), host, ribbon);
                return;
            case NcMouseMove:
                int hot = (int)m.WParam;
                UpdateHotButton(IsCaptionButton(hot) ? hot : 0, host, ribbon);
                if (!IsCaptionButton(hot)) base.WndProc(ref m);
                return;
            case NcMouseLeave or CancelMode or CaptureChanged:
                if (m.Msg != NcMouseLeave && _pressedCaptionButton != 0)
                {
                    _pressedCaptionButton = 0;
                    _hotCaptionButton = 0;
                    PaintDocumentFrame(host, ribbon, captionOnly: true);
                }
                else if (m.Msg != CaptureChanged) UpdateHotButton(0, host, ribbon);
                if (m.Msg != NcMouseLeave) base.WndProc(ref m);
                return;
            case Print when (m.LParam & 2) != 0:
                // PRF_NONCLIENT is painted at the window origin in the supplied DC.
                nint flags = m.LParam;
                m.LParam &= ~2;
                try { base.WndProc(ref m); }
                finally { m.LParam = flags; }
                PaintDocumentFrame(host, ribbon, m.WParam);
                return;
            default:
                int message = m.Msg;
                base.WndProc(ref m);
                if (message is 0xC or 0x80 or 0x5 or 0x222) // WM_SETTEXT, WM_SETICON, WM_SIZE, WM_MDIACTIVATE
                    PaintDocumentFrame(host, ribbon);
                return;
        }
    }

    private void UpdateHotButton(int button, RibbonForm host, RibbonControl ribbon)
    {
        if (_hotCaptionButton == button) return;
        _hotCaptionButton = button;
        if (button != 0 && _pressedCaptionButton == 0)
        {
            var track = new MouseTracking { Size = Marshal.SizeOf<MouseTracking>(), Flags = 0x12, Window = Handle };
            TrackMouseEvent(ref track);
        }
        PaintDocumentFrame(host, ribbon, captionOnly: true);
    }

    private static bool IsCaptionButton(int hit) => hit is Minimize or Maximize or CloseButton or Help;

    private static int CaptionButtonAt(nint window, Point point)
    {
        int hit = (int)SendMessage(window, NcHitTest, 0, PackPoint(point));
        return IsCaptionButton(hit) ? hit : 0;
    }

    private int CaptionCommand(int button, nint window) => button switch
    {
        Minimize when IsIconic(window) => 0xF120, // SC_RESTORE
        Minimize when MinimizeBox => 0xF020, // SC_MINIMIZE
        Maximize when MaximizeBox => 0xF030, // SC_MAXIMIZE
        CloseButton when (GetMenuState(GetSystemMenu(window, false), 0xF060, 0) & 3) == 0 => 0xF060, // SC_CLOSE
        Help when HelpButton => 0xF180, // SC_CONTEXTHELP
        _ => 0
    };

    private static Point UnpackPoint(nint point) => new(unchecked((short)point), unchecked((short)(point >> 16)));
    private static nint PackPoint(Point point) => (nint)((uint)(ushort)point.X | ((uint)(ushort)point.Y << 16));

    private static TitleBarInformation ReadTitleBar(nint window)
    {
        var info = new TitleBarInformation { Size = Marshal.SizeOf<TitleBarInformation>() };
        SendMessage(window, GetTitleBarInfoEx, 0, ref info);
        return info;
    }

    internal void RefreshDocumentCaption()
    {
        if (IsHandleCreated && Visible)
            RedrawWindow(Handle, 0, 0, 0x541); // INVALIDATE | NOCHILDREN | UPDATENOW | FRAME
    }

    private bool PaintDocumentFrame(RibbonForm host, RibbonControl ribbon, nint destination = 0, bool captionOnly = false)
    {
        if (_paintingCaption) return true;
        if (!IsHandleCreated || !Visible || Disposing || IsZoomed(Handle)) return false;

        _paintingCaption = true;
        nint window = Handle;
        nint dc = 0;
        int saved = 0;
        try
        {
            var info = ReadTitleBar(window);
            var title = info.Title.Bounds;
            if (!info.HasCaption || !GetWindowRect(window, out var frame)) return false;

            bool minimized = IsIconic(window);
            var windowBounds = new Rectangle(Point.Empty, frame.Bounds.Size);
            var client = Local(RectangleToScreen(ClientRectangle));
            var band = Rectangle.FromLTRB(1, 1, windowBounds.Right - 1, minimized
                ? windowBounds.Bottom - 1 : Math.Min(client.Top, windowBounds.Bottom - 1));
            if (!RibbonBackdropBuffer.SupportsSize(band.Size)) return false;
            dc = destination != 0 ? destination : GetDCEx(window, 0, 0x13); // WINDOW | CACHE | CLIPSIBLINGS
            if (dc == 0 || (saved = SaveDC(dc)) == 0) return false;
            bool rtl = RightToLeft == RightToLeft.Yes && RightToLeftLayout;
            // Native caption rectangles are physical screen coordinates.
            if (rtl && destination == 0) SetLayout(dc, 0);
            if (!minimized) ExcludeClipRect(dc, client.Left, client.Top, client.Right, client.Bottom);

            var theme = ribbon.Theme;
            bool active = host.ActiveMdiChild == this && host.ContainsFocus;
            var fill = theme.TitleBarBackgroundFill ?? new RibbonFill(theme.TitleBarBackground.IsEmpty ? theme.Background : theme.TitleBarBackground);
            fill = RibbonFillColors.Map(fill, color => RibbonAccentStateSettings.Wash(
                active ? theme.Accent : theme.Surface, Color.FromArgb(255, color), active ? .08 : .55).Start);
            using var graphics = Graphics.FromHdc(dc);
            if (!captionOnly) PaintFrameEdges(graphics, windowBounds.Size, band, theme, active);
            (_captionBuffer ??= new()).Paint(graphics, band.Size, band.Height, fill.Start, Paint, opaque: true, origin: band.Location);
            return true;

            void Paint(Graphics canvas)
            {
                var context = new RibbonPaintContext(canvas, band, theme, Font, DeviceDpi) { BackgroundBounds = band };
                ribbon.Painter.PaintFill(context, fill);
                var text = Rectangle.Intersect(Local(title), band);
                var iconBounds = minimized ? band : Rectangle.FromLTRB(Math.Clamp(client.Left, band.Left, band.Right),
                    text.Top, Math.Clamp(client.Right, band.Left, band.Right), text.Bottom);
                var iconArea = rtl
                    ? Rectangle.FromLTRB(text.Right, iconBounds.Top, iconBounds.Right, iconBounds.Bottom)
                    : Rectangle.FromLTRB(iconBounds.Left, iconBounds.Top, text.Left, iconBounds.Bottom);
                int side = Math.Min(RibbonLayoutEngine.Scale(16, DeviceDpi), Math.Min(iconArea.Width, iconArea.Height));
                if (side > 0 && ShowIcon && ControlBox && Icon is { } icon)
                    canvas.DrawIcon(icon, new Rectangle(iconArea.Left + (iconArea.Width - side) / 2,
                        iconArea.Top + (iconArea.Height - side) / 2, side, side));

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
                var background = RibbonFillColors.At(fill, .5);
                titleInk = RibbonForm.ReadableCaptionInk(titleInk, RibbonForm.Contrast(background), background);
                TextRenderer.DrawText(canvas, Text, Font, text, titleInk, flags);

                void DrawButton(NativeRectangle rectangle, int state, int button)
                {
                    var target = Rectangle.Intersect(Local(rectangle.Bounds), band);
                    if (target.Width <= 0 || target.Height <= 0 || (state & InvisibleOrOffscreen) != 0) return;
                    if (rtl) text = Rectangle.FromLTRB(Math.Clamp(target.Right, text.Left, text.Right), text.Top, text.Right, text.Bottom);
                    else text.Width = Math.Clamp(target.Left, text.Left, text.Right) - text.Left;
                    bool enabled = (state & Unavailable) == 0;
                    var palette = enabled ? theme : theme with
                    {
                        Foreground = theme.SecondaryText,
                        CaptionButtonAppearance = theme.CaptionButtonAppearance is { } appearance
                            ? appearance with { GlyphColor = theme.SecondaryText } : null
                    };
                    bool restore = minimized && button == Minimize;
                    var buttonContext = context with
                    {
                        Bounds = target, Theme = palette, Hot = enabled && _hotCaptionButton == button,
                        Pressed = _pressedCaptionButton == button
                    };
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
        catch (Win32Exception) { return false; }
        finally
        {
            if (saved != 0) RestoreDC(dc, saved);
            if (dc != 0 && destination == 0) ReleaseDC(window, dc);
            _paintingCaption = false;
        }
    }

    private static void PaintFrameEdges(Graphics graphics, Size size, Rectangle caption, RibbonTheme theme, bool active)
    {
        var surface = Color.FromArgb(255, theme.Surface);
        var border = theme.Border.IsEmpty || theme.Border.A == 0
            ? RibbonAccentStateSettings.Wash(theme.Foreground, surface, .22).Start
            : RibbonAccentStateSettings.Wash(theme.Border, surface, 1).Start;
        if (active) border = RibbonAccentStateSettings.Wash(theme.Accent, border, .3).Start;

        // Clip the inset fill to the nonclient area below the caption. Neither
        // this fill nor the buffered caption can erase the outer outline
        // between GDI operations while the window moves.
        using var frameBrush = new SolidBrush(surface);
        graphics.FillRectangle(frameBrush, Rectangle.FromLTRB(1, caption.Bottom, size.Width - 1, size.Height - 1));
        using var outline = new SolidBrush(border);
        graphics.FillRectangles(outline,
        [
            new Rectangle(0, 0, size.Width, 1),
            new Rectangle(0, size.Height - 1, size.Width, 1),
            new Rectangle(0, 1, 1, size.Height - 2),
            new Rectangle(size.Width - 1, 1, 1, size.Height - 2)
        ]);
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

        internal readonly bool HasCaption => Title.Left < Title.Right && Title.Top < Title.Bottom &&
            (TitleState & InvisibleOrOffscreen) == 0;

        internal readonly int ButtonAt(Point point)
        {
            if (Contains(Minimize, MinimizeState)) return RibbonMdiChildForm.Minimize;
            if (Contains(Maximize, MaximizeState)) return RibbonMdiChildForm.Maximize;
            if (Contains(Help, HelpState)) return RibbonMdiChildForm.Help;
            return Contains(Close, CloseState) ? CloseButton : 0;

            bool Contains(NativeRectangle bounds, int state) => (state & InvisibleOrOffscreen) == 0 && bounds.Bounds.Contains(point);
        }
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
    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);
    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    private static extern bool PostMessage(nint window, int message, nint wParam, nint lParam);
    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint window, out NativeRectangle bounds);
    [DllImport("user32.dll")]
    private static extern bool IsZoomed(nint window);
    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint window);
    [DllImport("user32.dll")]
    private static extern nint GetDCEx(nint window, nint region, uint flags);
    [DllImport("user32.dll")]
    private static extern nint GetSystemMenu(nint window, bool revert);
    [DllImport("user32.dll")]
    private static extern uint GetMenuState(nint menu, uint item, uint flags);
    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint window, nint dc);
    [DllImport("user32.dll")]
    private static extern bool TrackMouseEvent(ref MouseTracking tracking);
    [DllImport("user32.dll")]
    private static extern bool RedrawWindow(nint window, nint bounds, nint region, uint flags);
    [DllImport("gdi32.dll")]
    private static extern uint SetLayout(nint dc, uint layout);
    [DllImport("gdi32.dll")]
    private static extern int SaveDC(nint dc);
    [DllImport("gdi32.dll")]
    private static extern bool RestoreDC(nint dc, int state);
    [DllImport("gdi32.dll")]
    private static extern int ExcludeClipRect(nint dc, int left, int top, int right, int bottom);
}
