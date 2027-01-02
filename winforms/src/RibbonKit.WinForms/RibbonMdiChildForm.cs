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
    private const int NcDrawCaption = 0xAE, NcDrawFrame = 0xAF;
    private const int ClientMouseMove = 0x200, ButtonUp = 0x202, CaptureChanged = 0x215, CancelMode = 0x1F;
    private const int NcCalcSize = 0x83, NcHitTest = 0x84, SysCommand = 0x112, Print = 0x317;
    private const int Caption = 2, SystemMenu = 3, Minimize = 8, Maximize = 9, CloseButton = 20, Help = 21;
    private RibbonBackdropBuffer? _captionBuffer;
    private RibbonBackdropBuffer?[]? _frameEdgeBuffers;
    private RoundedPainter? _buttonPainter;
    private RibbonLunaCaptionRenderer? _documentFaces;
    private Region? _squareFrame;
    private Size _squareFrameSize;
    private bool _paintingCaption;
    private int _hotCaptionButton, _pressedCaptionButton;

    /// <summary>Initializes a document that can be designed and used as a standard WinForms MDI child.</summary>
    public RibbonMdiChildForm()
    {
        SizeChanged += (_, _) => UpdateFrameShape();
        VisibleChanged += (_, _) => UpdateFrameShape();
        SystemColorsChanged += (_, _) => UpdateFrameShape();
    }

    private void UpdateFrameShape()
    {
        // Windows clips a themed MDI child independently of the top-level DWM
        // corner preference. Leave any application-supplied shape alone.
        if (!IsHandleCreated || !Visible || Disposing || DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
        if (Region is not null && Region != _squareFrame) return;
        bool square = MdiParent is RibbonForm { Ribbon.Theme.WindowCornerPreference: RibbonWindowCornerPreference.Square } &&
            FormBorderStyle != FormBorderStyle.None && !SystemInformation.HighContrast && !IsZoomed(Handle);
        var size = square ? Size : Size.Empty;
        if (size == _squareFrameSize && Region == _squareFrame) return;
        _squareFrameSize = size;
        Region = _squareFrame = square ? new Region(new Rectangle(Point.Empty, size)) : null;
    }

    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        if (MdiParent is not RibbonForm { Ribbon: { IsDisposed: false } ribbon } host || Disposing ||
            (!Visible && m.Msg != NcCalcSize) || DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime ||
            SystemInformation.HighContrast || FormBorderStyle == FormBorderStyle.None || IsZoomed(m.HWnd))
        {
            if (_pressedCaptionButton != 0)
            {
                _pressedCaptionButton = _hotCaptionButton = 0;
                Capture = false;
            }
            base.WndProc(ref m);
            return;
        }

        if (m.Msg == NcCalcSize && !IsIconic(m.HWnd))
        {
            // Keep the native caption height and reserve just the three edges
            // we paint, so docked content meets the themed outline.
            var window = Marshal.PtrToStructure<NativeRectangle>(m.LParam);
            base.WndProc(ref m);
            var client = Marshal.PtrToStructure<NativeRectangle>(m.LParam);
            int edge = FrameEdge(window.Bounds.Size);
            client.Left = window.Left + edge;
            client.Right = window.Right - edge;
            client.Bottom = Math.Max(client.Top, window.Bottom - edge);
            Marshal.StructureToPtr(client, m.LParam, false);
            m.Result = 0; // Keep child HWNDs aligned to the new client origin.
            return;
        }

        // Keep DefMDIChildProc's placement and system commands.
        switch (m.Msg)
        {
            case NcHitTest:
                base.WndProc(ref m);
                if (m.Result != 1 && TryGetCaptionLayout(m.HWnd, ribbon.Theme, out var layout))
                {
                    var pointInFrame = UnpackPoint(m.LParam) - (Size)layout.Origin;
                    foreach (var target in layout.Buttons)
                    {
                        if (!target.Bounds.Contains(pointInFrame)) continue;
                        m.Result = target.Hit;
                        return;
                    }
                    if (layout.Icon.Contains(pointInFrame)) m.Result = SystemMenu;
                    else if (IsCaptionButton((int)m.Result) || m.Result == SystemMenu) m.Result = Caption;
                }
                return;
            case NcPaint or NcDrawCaption or NcDrawFrame:
                // Transient frame geometry must not hand these pixels back to
                // the native painter while the themed child owns its frame.
                PaintDocumentFrame(host, ribbon);
                m.Result = 0;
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

    private int FrameEdge(Size size) =>
        Math.Min(RibbonLayoutEngine.Scale(3, DeviceDpi), Math.Max(0, (Math.Min(size.Width, size.Height) - 1) / 2));

    private bool TryGetCaptionLayout(nint window, RibbonTheme theme, out DocumentCaptionLayout layout)
    {
        layout = default;
        if (!GetWindowRect(window, out var frame)) return false;
        int S(int logical) => RibbonLayoutEngine.Scale(logical, DeviceDpi);
        bool minimized = IsIconic(window);
        bool rtl = RightToLeft == RightToLeft.Yes && RightToLeftLayout;
        var bounds = new Rectangle(Point.Empty, frame.Bounds.Size);
        var client = RectangleToScreen(ClientRectangle);
        client.Offset(-frame.Left, -frame.Top);
        int edge = FrameEdge(bounds.Size);
        var interior = Rectangle.FromLTRB(edge, 1, bounds.Right - edge, bounds.Bottom - edge);
        var band = interior;
        if (!minimized) band.Height = Math.Min(client.Top, band.Bottom) - band.Top;
        if (band.Width <= 0 || band.Height <= 0) return false;

        // Anchor all content to the window and its client insets. Native
        // accessibility rectangles can shift while MDI changes activation.
        var content = band;
        if (!minimized)
        {
            int left = Math.Clamp(client.Left, band.Left, band.Right);
            int right = Math.Clamp(client.Right, left, band.Right);
            content = Rectangle.FromLTRB(left, band.Top, right, band.Bottom);
        }
        var text = content;
        var icon = Rectangle.Empty;
        CaptionButton[] buttons = [];
        if (ControlBox)
        {
            bool toolWindow = FormBorderStyle is FormBorderStyle.FixedToolWindow or FormBorderStyle.SizableToolWindow;
            bool pair = minimized || !toolWindow && (MinimizeBox || MaximizeBox);
            int count = pair ? 3 : HelpButton && !toolWindow ? 2 : 1;
            int padding = Math.Min(S(2), (content.Height - 1) / 2);
            int height = content.Height - 2 * padding;
            bool luna = theme.LunaWindow is not null;
            int preferred = luna ? Math.Min(S(20), height) : S(minimized ? 22 : toolWindow ? 24 : 34);
            int width = Math.Min(preferred, content.Width / (count + 1));
            if (width > 0)
            {
                // Luna's square faces meet at the hit boundaries. Keep the extra
                // space at the outer edge and retain the taller vertical targets.
                int margin = luna ? Math.Clamp((content.Height - width) / 2 - edge, 0, width) : 0;
                var slot = new Rectangle(content.Right - margin - width, content.Top + padding, width, height);
                buttons = new CaptionButton[count];
                buttons[0] = Button(CloseButton, 0);
                if (pair)
                {
                    buttons[1] = Button(Maximize, 1);
                    buttons[2] = Button(Minimize, 2);
                }
                else if (count == 2) buttons[1] = Button(Help, 1);
                text.Width -= width * count + margin;

                CaptionButton Button(int hit, int index)
                {
                    var target = slot;
                    target.Offset(-width * index, 0);
                    return new(hit, rtl ? RibbonDirection.Mirror(target, content) : target);
                }
            }
            if (ShowIcon && !toolWindow && Icon is not null)
            {
                int side = Math.Min(S(16), Math.Min(Math.Max(0, text.Width - 2 * S(4)), text.Height));
                if (side > 0)
                {
                    icon = new(text.Left + S(4), text.Top + (text.Height - side) / 2, side, side);
                    text = Rectangle.FromLTRB(icon.Right, text.Top, text.Right, text.Bottom);
                    if (rtl) icon = RibbonDirection.Mirror(icon, content);
                }
            }
        }
        text.Inflate(-S(4), 0);
        if (rtl) text = RibbonDirection.Mirror(text, content);
        layout = new(frame.Bounds.Location, bounds, client, interior, band, text, icon, buttons, minimized, rtl);
        return true;
    }

    internal void RefreshDocumentCaption()
    {
        if (IsHandleCreated && Visible)
        {
            UpdateFrameShape();
            RedrawWindow(Handle, 0, 0, 0x541); // INVALIDATE | NOCHILDREN | UPDATENOW | FRAME
        }
    }

    private void PaintDocumentFrame(RibbonForm host, RibbonControl ribbon, nint destination = 0, bool captionOnly = false)
    {
        if (_paintingCaption || !IsHandleCreated || !Visible || Disposing || IsZoomed(Handle)) return;

        _paintingCaption = true;
        nint window = Handle;
        nint dc = 0;
        int saved = 0;
        try
        {
            var theme = ribbon.Theme;
            if (!TryGetCaptionLayout(window, theme, out var layout) || !RibbonBackdropBuffer.SupportsSize(layout.Band.Size)) return;
            var band = layout.Band;
            var client = layout.Client;
            dc = destination != 0 ? destination : GetDCEx(window, 0, 0x13); // WINDOW | CACHE | CLIPSIBLINGS
            if (dc == 0 || (saved = SaveDC(dc)) == 0) return;
            // Native caption rectangles are physical screen coordinates.
            if (layout.Rtl && destination == 0) SetLayout(dc, 0);
            if (!layout.Minimized) ExcludeClipRect(dc, client.Left, client.Top, client.Right, client.Bottom);

            bool active = host.ActiveMdiChild == this && (theme.MdiFrameUsesAccent || host.ContainsFocus);
            bool accentCaption = active && theme.MdiFrameUsesAccent;
            var fill = DocumentCaptionFill(theme, active);
            var background = RibbonFillColors.At(fill, .5);
            var contrast = RibbonForm.Contrast(background);
            var titleInk = !active ? theme.SecondaryText : theme.TitleBarForeground.IsEmpty ? theme.Foreground : theme.TitleBarForeground;
            titleInk = theme.LunaWindow is not null
                ? theme.TitleBarForeground.IsEmpty ? Color.White : theme.TitleBarForeground
                : RibbonForm.ReadableCaptionInk(titleInk, contrast, background);
            var captionTheme = theme;
            if (accentCaption)
            {
                var appearance = theme.CaptionButtonAppearance ?? new();
                var tint = contrast == Color.White ? Color.Black : Color.White;
                captionTheme = theme with
                {
                    Foreground = titleInk, SecondaryText = RibbonAccentStateSettings.Wash(titleInk, background, .65).Start,
                    CaptionButtonAppearance = appearance with
                    {
                        HoverBackground = appearance.HoverBackground ?? new(Color.FromArgb(38, tint)),
                        PressedBackground = appearance.PressedBackground ?? new(Color.FromArgb(64, tint))
                    }
                };
            }
            if (!captionOnly) PaintFrameEdges(dc, layout.Bounds.Size, layout.Interior, band, layout.Minimized ? band : client,
                ribbon, theme.LunaWindow is { } frame ? new(active ? frame.Active : frame.Inactive) : fill, host.HasWindowBackdrop);
            using var graphics = Graphics.FromHdc(dc);
            (_captionBuffer ??= new()).Paint(graphics, band.Size, band.Height, fill.Start, Paint, opaque: true, origin: band.Location);

            void Paint(Graphics canvas)
            {
                var context = new RibbonPaintContext(canvas, band, theme, Font, DeviceDpi) { BackgroundBounds = band };
                ribbon.Painter.PaintFill(context, fill);
                if (!layout.Icon.IsEmpty && Icon is { } icon) canvas.DrawIcon(icon, layout.Icon);
                foreach (var button in layout.Buttons) DrawButton(button);

                if (layout.Text.Width <= 0) return;
                var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping | TextFormatFlags.PreserveGraphicsTranslateTransform;
                if (layout.Rtl) flags |= TextFormatFlags.RightToLeft | TextFormatFlags.Right;
                TextRenderer.DrawText(canvas, Text, Font, layout.Text, titleInk, flags);

                void DrawButton(CaptionButton button)
                {
                    var target = button.Bounds;
                    bool enabled = CaptionCommand(button.Hit, window) != 0;
                    var palette = enabled ? captionTheme : captionTheme with
                    {
                        Foreground = captionTheme.SecondaryText,
                        CaptionButtonAppearance = captionTheme.CaptionButtonAppearance is { } appearance
                            ? appearance with { GlyphColor = captionTheme.SecondaryText } : null
                    };
                    bool restore = layout.Minimized && button.Hit == Minimize;
                    var buttonContext = context with
                    {
                        Bounds = target, Theme = palette, Hot = enabled && _hotCaptionButton == button.Hit,
                        Pressed = _pressedCaptionButton == button.Hit
                    };
                    if (enabled && theme.LunaWindow is { } luna && button.Hit != Help)
                    {
                        (_documentFaces ??= new(compact: true)).DrawInSlot(buttonContext, luna, restore ? Maximize : button.Hit, restore);
                        return;
                    }
                    double offset = fill.Direction == RibbonGradientDirection.Horizontal
                        ? (target.Left - band.Left + target.Width / 2d) / band.Width
                        : (target.Top - band.Top + target.Height / 2d) / band.Height;
                    RibbonCaptionButtonRenderer.Draw(_buttonPainter ??= new(), buttonContext, restore ? Maximize : button.Hit, restore,
                        foregroundOnly: false, cleared => ribbon.Painter.PaintFill(context with { Bounds = cleared }, fill),
                        contrastBackground: enabled ? RibbonFillColors.At(fill, offset) : null);
                }
            }

        }
        catch (Win32Exception) { } // Retain the current frame when the window DC cannot be painted.
        finally
        {
            if (saved != 0) RestoreDC(dc, saved);
            if (dc != 0 && destination == 0) ReleaseDC(window, dc);
            _paintingCaption = false;
        }
    }

    private static RibbonFill DocumentCaptionFill(RibbonTheme theme, bool active)
    {
        if (theme.LunaWindow is not null && theme.FixedColoredCaption is { } colors)
            return active ? colors.Active : colors.Inactive;
        if (theme.MdiFrameUsesAccent)
        {
            if (active) return RibbonAccentStateSettings.Wash(theme.Accent, Color.FromArgb(255, theme.Surface), 1);
            return new(theme.MdiInactiveFrame);
        }

        var fill = theme.TitleBarBackgroundFill ?? new RibbonFill(theme.TitleBarBackground.IsEmpty ? theme.Background : theme.TitleBarBackground);
        return RibbonFillColors.Map(fill, color => RibbonAccentStateSettings.Wash(
            active ? theme.Accent : theme.Surface, Color.FromArgb(255, color), active ? .08 : .55).Start);
    }

    private void PaintFrameEdges(nint dc, Size size, Rectangle interior, Rectangle caption, Rectangle client,
        RibbonControl ribbon, RibbonFill fill, bool material)
    {
        var theme = ribbon.Theme;
        var surface = Color.FromArgb(255, theme.Surface);
        var window = new Rectangle(Point.Empty, size);
        Rectangle[] outlineBounds =
        [
            new Rectangle(0, 0, size.Width, interior.Top),
            new Rectangle(0, interior.Bottom, size.Width, size.Height - interior.Bottom),
            new Rectangle(0, interior.Top, interior.Left, interior.Height),
            new Rectangle(interior.Right, interior.Top, size.Width - interior.Right, interior.Height)
        ];
        if (!material)
        {
            // Fill only the inset area so a redraw cannot erase the outline.
            using var graphics = Graphics.FromHdc(dc);
            using var frameBrush = new SolidBrush(surface);
            graphics.FillRectangle(frameBrush, Rectangle.FromLTRB(interior.Left, caption.Bottom, interior.Right, interior.Bottom));
            PaintOutline(graphics, window);
            return;
        }

        // Compose the nonclient strips with explicit alpha. The window DC
        // still clips out the document client and any overlapping siblings.
        int bottom = Math.Clamp(client.Bottom, caption.Bottom, interior.Bottom);
        int left = Math.Clamp(client.Left, interior.Left, interior.Right);
        int right = Math.Clamp(client.Right, left, interior.Right);
        Rectangle[] strips =
        [
            outlineBounds[0],
            Rectangle.FromLTRB(0, bottom, size.Width, size.Height),
            Rectangle.FromLTRB(0, interior.Top, left, bottom),
            Rectangle.FromLTRB(right, interior.Top, size.Width, bottom)
        ];
        int clip = SaveDC(dc);
        if (clip == 0) throw new Win32Exception();
        try
        {
            ExcludeClipRect(dc, caption.Left, caption.Top, caption.Right, caption.Bottom);
            using var graphics = Graphics.FromHdc(dc);
            var buffers = _frameEdgeBuffers ??= new RibbonBackdropBuffer?[strips.Length];
            for (int i = 0; i < strips.Length; i++)
            {
                var strip = strips[i];
                if (strip.Width <= 0 || strip.Height <= 0) continue;
                (buffers[i] ??= new()).Paint(graphics, strip.Size, 0, surface,
                    canvas => PaintOutline(canvas, strip), opaque: true, origin: strip.Location);
            }
        }
        finally { RestoreDC(dc, clip); }

        void PaintOutline(Graphics graphics, Rectangle region)
        {
            // Anchor the outline to the same fill as the caption. The ribbon
            // painter extends a gradient's endpoint colors beyond that band.
            var context = new RibbonPaintContext(graphics, Rectangle.Empty, theme, Font, DeviceDpi) { BackgroundBounds = caption };
            foreach (var outline in outlineBounds)
            {
                var bounds = Rectangle.Intersect(outline, region);
                if (bounds.Width > 0 && bounds.Height > 0)
                    ribbon.Painter.PaintFill(context with { Bounds = bounds }, fill);
            }
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _captionBuffer?.Dispose();
            if (_frameEdgeBuffers is not null)
                foreach (var buffer in _frameEdgeBuffers) buffer?.Dispose();
            _documentFaces?.Dispose();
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

    private readonly record struct CaptionButton(int Hit, Rectangle Bounds);

    private readonly record struct DocumentCaptionLayout(Point Origin, Rectangle Bounds, Rectangle Client, Rectangle Interior,
        Rectangle Band, Rectangle Text, Rectangle Icon, CaptionButton[] Buttons, bool Minimized, bool Rtl);

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseTracking
    {
        internal int Size, Flags;
        internal nint Window;
        internal uint HoverTime;
    }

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
