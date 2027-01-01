using System.ComponentModel;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

/// <summary>An optional native caption host for a direct, top-docked ribbon. Document controls, DPI startup and application lifetime remain application-owned.</summary>
public partial class RibbonForm : Form
{
    private RibbonControl? _ribbon;
    private int _hotCaption;
    private int _pressedCaption;
    private bool _updating;
    private bool _captionActive;
    private int _lastCaptionHeight;
    private FormWindowState _positionedWindowState;
    private bool _materialCaptionStyle;
    private RibbonBackdropBuffer? _captionTextBuffer;
    private readonly RoundedPainter _captionButtonPainter = new();
    private RibbonLunaCaptionRenderer? _lunaButtons;
    /// <summary>Creates a resizable native ribbon window with standard system-menu and caption semantics.</summary>
    public RibbonForm()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
    }
    /// <inheritdoc />
    protected override CreateParams CreateParams
    {
        get
        {
            var value = base.CreateParams;
            if (CustomCaption && (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime))
            {
                // The designer embeds this window as a child: DWM does not
                // provide the runtime frame, so native edge styles paint a
                // legacy bevel around our client caption. Designer adorners
                // retain resizing through the authored FormBorderStyle.
                value.Style &= ~0x00C40000; // WS_CAPTION | WS_THICKFRAME
                value.ExStyle &= ~0x00000301; // WINDOWEDGE | CLIENTEDGE | DLGMODALFRAME
                return value;
            }
            // The original Solid frame retains WS_CAPTION and its DWM frame.
            // Legacy extended-glass material headers need caption suppression.
            // Direct bitmap alpha on recent Windows retains the native style.
            if (CustomCaption && _materialCaptionStyle) value.Style = (value.Style & ~0x00C00000) | 0x00800000;
            return value;
        }
    }
    private void SetMaterialCaptionStyle(bool enabled, bool update = true)
    {
        if (_materialCaptionStyle == enabled) return;
        _materialCaptionStyle = enabled;
        if (!update || !IsHandleCreated || IsDisposed || Disposing || _disposingBackdrop) return;
        UpdateStyles();
        SetWindowPos(Handle, 0, 0, 0, 0, 0, 0x37); // Recalculate the frame without recreating the Form or child HWNDs.
    }

    /// <summary>Gets or sets a borrowed ribbon already added directly to Controls with Dock=Top. Caption integration requires empty Form padding and no other visible top-docked sibling. Association does not reparent or dispose it. Null releases the association and restores its ordinary toolbar fallback.</summary>
    [Category("Behavior"), DefaultValue(null)]
    public RibbonControl? Ribbon
    {
        get => _ribbon;
        set
        {
            if (ReferenceEquals(_ribbon, value)) return;
            if (value is not null)
            {
                value.VerifyAccess();
                if (value.IsDisposed || !ReferenceEquals(value.Parent, this) || value.Dock != DockStyle.Top || value.WindowHost is not null)
                    throw new ArgumentException("Associate a live, direct, top-docked ribbon without another window host.", nameof(value));
            }
            var old = _ribbon;
            old?.VerifyAccess();
            if (old is not null)
            {
                old.PrepareBackdropEditors(false);
                old.ParentChanged -= RibbonChanged; old.DockChanged -= RibbonChanged; old.VisibleChanged -= RibbonChanged; old.Disposed -= RibbonDisposed;
                old.WindowHost = null;
            }
            _ribbon = value;
            if (value is not null)
            {
                value.WindowHost = this;
                value.ParentChanged += RibbonChanged; value.DockChanged += RibbonChanged; value.VisibleChanged += RibbonChanged; value.Disposed += RibbonDisposed;
            }
            RefreshWindowCornerPreference();
            if (old is { IsDisposed: false, Disposing: false }) old.ModelChanged();
            RefreshRibbon();
            SyncMdiRibbon();
            RefreshMdiDocumentCaptions();
        }
    }
    internal bool SupportsRibbon(RibbonControl ribbon) => !IsDisposed && !Disposing && ReferenceEquals(Ribbon, ribbon)
        && ReferenceEquals(ribbon.Parent, this) && ribbon.Dock == DockStyle.Top && ribbon.Visible
        && Padding == Padding.Empty && !Controls.Cast<Control>().Any(c => !ReferenceEquals(c, ribbon) && c.Visible && c.Dock == DockStyle.Top)
        && FormBorderStyle is FormBorderStyle.Sizable or FormBorderStyle.FixedSingle or FormBorderStyle.Fixed3D;
    internal int CaptionHeight => LunaCaption?.Height ?? RibbonLayoutEngine.Scale(Ribbon is { Density: RibbonDensity.Touch } ? 48 : 36, DeviceDpi);
    internal bool CustomCaption => FormBorderStyle is FormBorderStyle.Sizable or FormBorderStyle.FixedSingle or FormBorderStyle.Fixed3D;
    internal int CaptionResizeInset => WindowState != FormWindowState.Maximized && FormBorderStyle == FormBorderStyle.Sizable
        ? Math.Max(1, GetSystemMetricsForDpi(33, (uint)DeviceDpi) + GetSystemMetricsForDpi(92, (uint)DeviceDpi)) : 0;
    internal bool CaptionIsRtl => _ribbon is { HasWindowCaption: true } ribbon ? ribbon.IsRtl : RightToLeft == RightToLeft.Yes;
    internal RibbonCaptionGeometry Caption => CaptionIsRtl ? LogicalCaption.Mirror(CaptionHostBounds.Width) : LogicalCaption;
    internal RibbonCaptionGeometry LogicalCaption => RibbonCaptionGeometry.Measure(CaptionHostBounds.Width, CaptionHeight, DeviceDpi, ControlBox, MinimizeBox, MaximizeBox, ShowIcon, _ribbon is { HasWindowCaption: true } ribbon ? ribbon.Theme : null, LunaCaption);
    internal Rectangle QuickAccessSlot(RibbonControl ribbon)
    {
        var geometry = LogicalCaption;
        int contentLeft = Math.Max(geometry.ContentLeft, RibbonApplicationButtonMetrics.Reservation(ribbon));
        int available = Math.Max(0, geometry.Buttons.Left - contentLeft);
        int cap = RibbonLayoutEngine.Scale(ribbon.QuickAccessMaxWidth, DeviceDpi);
        int minimum = RibbonLayoutEngine.Scale(RibbonDensityMetrics.For(ribbon.Density).QuickAccessButton + 2 * new RibbonChromeMetrics(ribbon.Theme, ribbon.Density).QuickAccessPadding, DeviceDpi);
        // At narrow widths preserve the overflow target before sacrificing the title.
        int width = Math.Min(available, Math.Min(cap, Math.Max(minimum, available - RibbonLayoutEngine.Scale(new RibbonCaptionMetrics(ribbon.Theme).TitleReservation, DeviceDpi))));
        return new(contentLeft, -LunaInset, Math.Max(0, width), CaptionHeight + LunaInset);
    }
    internal Rectangle CaptionTextBounds(RibbonControl? ribbon)
    {
        var geometry = LogicalCaption;
        if (ribbon is { IsBackstageOpen: true } && ribbon.BackstageCaptionPolicy.CenterTitle)
            return CenteredCaptionTextBounds();

        int left = Math.Max(geometry.ContentLeft, ribbon is null ? 0 : RibbonApplicationButtonMetrics.Reservation(ribbon));
        if (ribbon?.EffectiveQuickAccessPosition == RibbonQuickAccessPosition.TitleBar &&
            (ribbon.ShowQuickAccess || ribbon is { UsesLunaBackstage: true, BackstageOpeningMotion: { IsRunning: true, TitleToolbarBounds.Width: > 0 } }))
        {
            var toolbar = ribbon.ShowQuickAccess ? ribbon.Snapshot.QuickAccessBounds : ribbon.BackstageOpeningMotion!.TitleToolbarBounds;
            left = (CaptionIsRtl ? CaptionHostBounds.Width - toolbar.Left : toolbar.Right)
                + RibbonLayoutEngine.Scale(new RibbonCaptionMetrics(ribbon.Theme).QuickAccessGap, DeviceDpi);
        }
        return PlaceCaption(Rectangle.FromLTRB(Math.Min(left, geometry.Buttons.Left), -LunaInset, geometry.Buttons.Left, CaptionHeight));
    }
    private Rectangle PlaceCaption(Rectangle bounds) => CaptionIsRtl
        ? RibbonDirection.Mirror(bounds, new(0, 0, CaptionHostBounds.Width, CaptionHeight)) : bounds;
    private Rectangle CenteredCaptionTextBounds()
    {
        var geometry = LogicalCaption;
        int width = CaptionHostBounds.Width;
        int inset = Math.Min(width / 2, Math.Max(geometry.ContentLeft, width - geometry.Buttons.Left));
        return Rectangle.FromLTRB(inset, -LunaInset, width - inset, CaptionHeight);
    }
    private void RibbonDisposed(object? sender, EventArgs e) => Ribbon = null;
    private void RibbonChanged(object? sender, EventArgs e)
    {
        if (_ribbon is { } ribbon && (!ReferenceEquals(ribbon.Parent, this) || ribbon.Dock != DockStyle.Top)) Ribbon = null;
        else RefreshRibbon();
    }
    private void RefreshRibbon()
    {
        if (_updating || IsDisposed || Disposing) return;
        _updating = true;
        try { _ribbon?.ModelChanged(); PerformLayout(); RefreshBackdrop(); RefreshAeroBorder(); Invalidate(); }
        finally { _updating = false; }
    }
    /// <inheritdoc />
    public override Rectangle DisplayRectangle
    {
        get
        {
            var rectangle = base.DisplayRectangle;
            if (CustomCaption && (_ribbon is null || !SupportsRibbon(_ribbon)))
            { int height = Math.Min(CaptionHeight, rectangle.Height); rectangle.Y += height; rectangle.Height -= height; }
            return InsetFrame(rectangle);
        }
    }
    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RefreshWindowCornerPreference();
        FrameChanged();
        RefreshBackdrop();
    }
    private void FrameChanged()
    {
        if (!IsHandleCreated) return;
        SetWindowPos(Handle, 0, 0, 0, 0, 0, 0x37); // FRAMECHANGED | NOACTIVATE | NOMOVE | NOSIZE | NOZORDER
        RefreshRibbon();
    }
    /// <inheritdoc />
    protected override void OnDpiChanged(DpiChangedEventArgs e) { base.OnDpiChanged(e); FrameChanged(); }
    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        // Dock layout owns width changes and their group-motion handoff. A model
        // refresh here would settle the animation that layout just started.
        RefreshFrameChildClipping();
        base.OnResize(e); Invalidate(); _ribbon?.Invalidate();
        SnapCaptionTitle();
    }
    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs e)
    {
        // A restored top rail consumes part of the caption height. Dock the
        // document and native MDI client against the new ribbon height immediately.
        if (_ribbon is { IsDisposed: false } bar && bar.WindowCaptionHeight != _lastCaptionHeight)
            bar.PrepareCaptionLayout();
        base.OnLayout(e);
        RefreshFrameChildClipping();
        RefreshBackdrop();
        RefreshMdiWorkspace();
        int height = _ribbon?.WindowCaptionHeight ?? 0;
        if (_lastCaptionHeight == height) return;
        _lastCaptionHeight = height;
        RefreshRibbon();
    }
    /// <inheritdoc />
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); InvalidateCaption(); }
    /// <inheritdoc />
    protected override void OnActivated(EventArgs e) { base.OnActivated(e); InvalidateCaption(); }
    /// <inheritdoc />
    protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); _hotCaption = 0; InvalidateCaption(); }
    internal void InvalidateCaption()
    {
        RefreshAeroBorder();
        InvalidateFrameEdges();
        var bounds = Rectangle.Intersect(CaptionHostBounds, ClientRectangle);
        if (bounds.Width > 0 && bounds.Height > 0) Invalidate(bounds);
        if (_ribbon is { HasWindowCaption: true, IsDisposed: false } ribbon)
        {
            ribbon.Invalidate(new Rectangle(0, 0, ribbon.Width, AeroFrameSettings is not null || ribbon.Theme.ExtendTitleBarColorToHeader
                ? ribbon.BackdropHeaderHeight : ribbon.WindowCaptionHeight));
            ribbon.UpdateBackstageCaption();
        }
    }
    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        var content = IsMdiContainer || LunaInset > 0 ? FrameContentBounds : ClientRectangle;
        if (content == ClientRectangle) base.OnPaint(e);
        else
        {
            // Form.OnPaint fills the MDI parent's client area with AppWorkspace.
            // Limit that fill and client paint handlers to the frame opening.
            var state = e.Graphics.Save();
            try
            {
                using var interior = FrameOpening.CreateRegion();
                e.Graphics.SetClip(interior, System.Drawing.Drawing2D.CombineMode.Intersect);
                base.OnPaint(e);
            }
            finally { e.Graphics.Restore(state); }
        }
        if (CustomCaption && (_ribbon is null || !_ribbon.HasWindowCaption))
        {
            if (HasWindowBackdrop)
            {
                try { (_captionBackdrop ??= new()).Paint(e.Graphics, new(ClientSize.Width, CaptionHeight), CaptionHeight, BackColor, graphics => PaintCaption(graphics, null, true)); return; }
                catch (Exception error) when (error is Win32Exception or ExternalException) { BackdropPaintFailed(error); }
            }
            PaintCaption(e.Graphics, null);
        }
    }
    internal void PaintCaption(Graphics graphics, RibbonControl? ribbon, bool composited = false, bool foregroundOnly = false)
    {
        var geometry = Caption; var sourceTheme = ribbon?.Theme ?? RibbonThemes.Office2024Light;
        var captionTheme = CaptionTheme(sourceTheme, composited);
        using var background = new SolidBrush(CaptionColor(sourceTheme, composited));
        var captionBounds = new Rectangle(0, 0, CaptionHostBounds.Width, CaptionHeight);
        if (!foregroundOnly)
        {
            if (ribbon is not null) ribbon.PaintCaptionBackground(graphics, captionBounds, composited);
            else graphics.FillRectangle(background, captionBounds);
            if (ribbon is { HasBackstageCaption: true }) return; // The transparent foreground plane owns the chrome.
        }
        if (ShowIcon && Icon is { } icon && !geometry.Icon.IsEmpty && (ribbon is null || RibbonApplicationButtonMetrics.Reservation(ribbon) == 0)) graphics.DrawIcon(icon, geometry.Icon);
        var text = CaptionTextBounds(ribbon);
        if (ribbon is { IsBackstageOpen: true, HasFullHeightBackstage: true })
        {
            var state = graphics.Save();
            try { graphics.ExcludeClip(ribbon.CaptionOverlayBounds); PaintContents(captionTheme); }
            finally { graphics.Restore(state); }
            PaintPart(ribbon.CaptionNavigationBounds, BackstageNavigationCaptionTheme(ribbon, captionTheme, composited));
            PaintPart(ribbon.CaptionPageBounds, sourceTheme);
        }
        else if (ribbon is { IsBackstageOpen: true } && !ribbon.BackstageCaptionTintBounds.IsEmpty)
        {
            var tintBounds = ribbon.BackstageCaptionTintBounds;
            var state = graphics.Save();
            try { graphics.ExcludeClip(tintBounds); PaintContents(captionTheme); }
            finally { graphics.Restore(state); }
            PaintPart(tintBounds, BackstageTintCaptionTheme(ribbon, captionTheme, composited));
        }
        else PaintContents(captionTheme);

        void PaintPart(Rectangle bounds, RibbonTheme theme)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            var state = graphics.Save();
            try { graphics.SetClip(bounds, System.Drawing.Drawing2D.CombineMode.Intersect); PaintContents(theme); }
            finally { graphics.Restore(state); }
        }

        void PaintContents(RibbonTheme theme)
        {
            var title = ribbon is null ? text : CaptionTitleDrawingBounds(ribbon);
            var textContext = new RibbonPaintContext(graphics, title, theme, CaptionFont, DeviceDpi);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping;
            if (CaptionIsRtl) flags |= TextFormatFlags.RightToLeft | TextFormatFlags.Right;
            var ink = ribbon is { LunaBackstageAlpha: >= 192 } ? Color.White : _captionActive ? theme.Foreground : theme.SecondaryText;
            if (composited) RibbonBackdropBuffer.DrawText(textContext, Text, ink, flags);
            else if (title.Width > 0 && title.Height > 0)
            {
                // Match the temporary caption plane's grayscale glyph coverage.
                // Switching back to GDI ClearType at handback changes the title's
                // weight/color for a frame even when position and ink agree.
                var buffer = _captionTextBuffer ??= new();
                buffer.Paint(graphics, title.Size, title.Height, Color.Transparent,
                    canvas => RibbonBackdropBuffer.DrawText(textContext with { Graphics = canvas, Bounds = new(Point.Empty, title.Size) }, Text, ink, flags), copyToDestination: false);
                var mode = graphics.CompositingMode;
                try { graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver; graphics.DrawImageUnscaled(buffer.Image, title.Location); }
                finally { graphics.CompositingMode = mode; }
            }
            var caption = LunaCaption;
            foreach (var (bounds, hit) in geometry.Targets)
            {
                if (bounds.IsEmpty) continue;
                bool hot = _hotCaption == hit, pressed = hot && _pressedCaption == hit;
                if (caption is { } luna && sourceTheme.LunaWindow is { } settings)
                {
                    var face = luna.Face(bounds, hit == 20, CaptionIsRtl);
                    (_lunaButtons ??= new()).Draw(graphics, face, settings, theme.CaptionButtonAppearance, DeviceDpi,
                        hit, WindowState == FormWindowState.Maximized, hot, pressed);
                    var chrome = hit == 20 ? theme.CaptionButtonAppearance?.CloseStateChrome : theme.CaptionButtonAppearance?.StateChrome;
                    if (chrome?.HasOverrides == true)
                    {
                        var c = new RibbonPaintContext(graphics, face, theme, Font, DeviceDpi, hot, pressed);
                        var border = chrome.Border(c, Color.Transparent);
                        RibbonStateChromeRenderer.Paint(_captionButtonPainter, c, RibbonLayoutEngine.Scale(theme.CaptionButtonAppearance?.CornerRadius ?? 2, DeviceDpi),
                            new(Color.Transparent), border, border.A == 0 ? 0 : RibbonLayoutEngine.Scale(1, DeviceDpi), chrome);
                    }
                    continue;
                }
                RibbonCaptionButtonRenderer.Draw(_captionButtonPainter,
                    new(graphics, bounds, theme, Font, DeviceDpi, hot, pressed) { CompositedText = composited },
                    hit, WindowState == FormWindowState.Maximized, foregroundOnly, restoreBounds =>
                {
                    if (foregroundOnly) { using var clear = new SolidBrush(Color.Transparent); graphics.FillRectangle(clear, restoreBounds); }
                    else if (ribbon is not null) ribbon.PaintCaptionBackground(graphics, restoreBounds, composited);
                    else graphics.FillRectangle(background, restoreBounds);
                });
            }
        }
    }
    internal int CaptionHitTest(Point point)
    {
        if (!CustomCaption) return 1;
        var host = CaptionHostBounds;
        var local = new Point(point.X - host.Left, point.Y - host.Top);
        // The unframed terminal slot owns the outside gap. With a restored
        // frame the same targets are clipped inside the native sizing rails.
        var geometry = host.Contains(point) ? Caption : null;
        bool luna = LunaCaption is not null;
        if (luna && geometry is not null)
            foreach (var (bounds, hit) in geometry.Targets)
                if (bounds.Contains(local)) return hit;
        if (WindowState != FormWindowState.Maximized && FormBorderStyle == FormBorderStyle.Sizable)
        {
            int edge = luna && host.Top > 0 ? host.Top : CaptionResizeInset;
            bool left = point.X < edge, right = point.X >= ClientSize.Width - edge;
            bool top = point.Y < edge, bottom = point.Y >= ClientSize.Height - edge;
            if (top) return left ? 13 : right ? 14 : 12;
            if (bottom) return left ? 16 : right ? 17 : 15;
            if (left) return 10;
            if (right) return 11;
        }
        if (geometry is null) return 1;
        point = local;
        if (!luna)
            foreach (var (bounds, hit) in geometry.Targets) if (bounds.Contains(point)) return hit;
        if (_ribbon is { HasWindowCaption: true } orbRibbon && orbRibbon.ApplicationButtonContains(point)) return 1;
        if (geometry.Icon.Contains(point) && ControlBox && (_ribbon is null || RibbonApplicationButtonMetrics.Reservation(_ribbon) == 0)) return 3;
        if (_ribbon is { HasWindowCaption: true } ribbon && ribbon.Snapshot.QuickAccessBounds.Contains(point)) return 1;
        return 2;
    }
    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        if (m.Msg is 0x18 or 0x47) // SHOWWINDOW / WINDOWPOSCHANGED: first native visibility, before deferred Shown.
        {
            base.WndProc(ref m);
            if (m.Msg == 0x47 && _positionedWindowState != WindowState)
            {
                _positionedWindowState = WindowState;
                if (_positionedWindowState != FormWindowState.Minimized && AeroFrameSettings is { SeparateTabBand: true })
                    _ribbon?.RepaintBackstageOrbAfterFrameResize();
            }
            PrepareBackdropStartup();
            return;
        }
        if (m.Msg is 0x1A or 0x31A or 0x31E or 0x7D) // settings, theme, DWM composition, styles
        {
            base.WndProc(ref m);
            RefreshBackdrop(force: m.Msg == 0x31E);
            RefreshWindowCornerPreference();
            if (FrameAppearance != RibbonWindowFrameAppearance.Standard)
            {
                if (m.Msg == 0x31E) RefreshAeroBorder(force: true);
                PerformLayout();
                InvalidateFrameAppearance();
            }
            return;
        }
        if (CustomCaption)
        {
            // Keyboard focus belongs to an owned popup while it is open. The
            // native activation message (including the popup-family guard)
            // remains the authoritative state for the owner's caption color.
            if (m.Msg == 0x86)
            {
                _captionActive = m.WParam != 0;
                if (_ribbon is { IsBackstageOpen: true, BackstageSurface: { HasLunaBanner: true } pane })
                    pane.Invalidate(pane.HeaderBounds, true);
            }
            if (m.Msg == 0x86 && WindowState != FormWindowState.Minimized) // NCACTIVATE
            {
                // Keep native activation semantics without letting the default
                // nonclient painter briefly overwrite our reclaimed caption.
                // WM_NCACTIVATE documents -1 as the no-repaint sentinel.
                nint previous = m.LParam; m.LParam = -1;
                try { base.WndProc(ref m); }
                finally { m.LParam = previous; }
                InvalidateCaption(); return;
            }
            if (m.Msg == 0x24 && MaximizedBounds.IsEmpty && MaximumSize.IsEmpty) // GETMINMAXINFO
            {
                base.WndProc(ref m);
                // Without WS_CAPTION Windows otherwise maximizes to the whole
                // monitor. Keep the native resize border outside its work area.
                var screen = Screen.FromHandle(Handle); var work = screen.WorkingArea; var monitor = screen.Bounds;
                var frame = new NativeRect { Right = 1, Bottom = 1 }; var style = CreateParams;
                if (!AdjustWindowRectExForDpi(ref frame, (uint)style.Style, false, (uint)style.ExStyle, (uint)DeviceDpi)) frame = new() { Right = 1, Bottom = 1 };
                var limits = Marshal.PtrToStructure<MinMaxInfo>(m.LParam);
                // The client caption reclaims the native title height. Its
                // maximized top inset is the resize edge, like the left side.
                limits.MaxPosition = new(work.Left - monitor.Left + frame.Left, work.Top - monitor.Top + frame.Left);
                limits.MaxSize = new(work.Width + frame.Right - frame.Left - 1, work.Height + frame.Bottom - frame.Left - 1);
                Marshal.StructureToPtr(limits, m.LParam, false); m.Result = 0; return;
            }
            if (m.Msg == 0x83 && m.WParam != 0) // Reclaim the caption in the committed client-area calculation.
            {
                var original = Marshal.PtrToStructure<NativeRect>(m.LParam);
                base.WndProc(ref m);
                var client = Marshal.PtrToStructure<NativeRect>(m.LParam);
                client.Top = original.Top + (IsZoomed(Handle) ? client.Left - original.Left : 0);
                Marshal.StructureToPtr(client, m.LParam, false); m.Result = 0; return;
            }
            if (m.Msg == 0x84)
            {
                var point = PointToClient(new(unchecked((short)(long)m.LParam), unchecked((short)((long)m.LParam >> 16))));
                // DWM receives the message first; our measured client caption supplies custom targets.
                bool handled = DwmDefWindowProc(Handle, m.Msg, m.WParam, m.LParam, out var dwmResult);
                int hit = CaptionHitTest(point);
                if (hit != 1 || point.Y is >= 0 && point.Y < CaptionHostBounds.Bottom) { m.Result = hit; return; }
                if (point.Y >= CaptionHostBounds.Bottom && handled) { m.Result = dwmResult; return; }
            }
            if (m.Msg == 0xA1 && (int)m.WParam is 8 or 9 or 20)
            {
                _pressedCaption = _hotCaption = (int)m.WParam;
                Capture = true; InvalidateCaption();
                m.Result = 0; return;
            }
            if (m.Msg is 0x202 or 0xA2 && _pressedCaption != 0)
            {
                int pressed = _pressedCaption;
                bool invoke = pressed == CaptionHitTest(PointToClient(Cursor.Position));
                _pressedCaption = 0; Capture = false; InvalidateCaption();
                if (invoke) PostMessage(Handle, 0x112, pressed == 20 ? 0xF060 : pressed == 8 ? 0xF020 : WindowState == FormWindowState.Maximized ? 0xF120 : 0xF030, 0);
                m.Result = 0; return;
            }
            if (m.Msg is 0x1F or 0x215 && (_pressedCaption != 0 || _hotCaption != 0)) { _pressedCaption = 0; _hotCaption = 0; InvalidateCaption(); }
            if (m.Msg == 0xA0)
            {
                int hot = (int)m.WParam is 8 or 9 or 20 ? (int)m.WParam : 0;
                if (_hotCaption != hot)
                {
                    _hotCaption = hot; InvalidateCaption();
                    var track = new TrackMouse { Size = Marshal.SizeOf<TrackMouse>(), Flags = 0x12, Window = Handle }; TrackMouseEvent(ref track);
                }
            }
            if (m.Msg == 0x2A2 && _hotCaption != 0) { _hotCaption = 0; InvalidateCaption(); }
            if (m.Msg == 0xA4 && (int)m.WParam is 2 or 3)
            {
                var menu = GetSystemMenu(Handle, false);
                int command = TrackPopupMenu(menu, 0x100, unchecked((short)(long)m.LParam), unchecked((short)((long)m.LParam >> 16)), 0, Handle, 0);
                if (command != 0) PostMessage(Handle, 0x112, command, 0);
                m.Result = 0; return;
            }
        }
        base.WndProc(ref m);
    }
    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        // DWM needs the current material/alpha through the final visible frame.
        // Turning it off before Form destroys its HWND exposes the black client
        // backing in Windows' native closing animation. Window destruction owns
        // native attribute cleanup; detach managed associations afterwards.
        if (disposing) { _disposingBackdrop = true; ReleaseMdiSources(); _captionTitleMotion?.Dispose(); _captionTitleMotion = null; }
        try { base.Dispose(disposing); }
        finally
        {
            if (disposing)
            {
                _captionTextBuffer?.Dispose();
                _captionTextBuffer = null;
                _captionButtonPainter.Dispose();
                _lunaButtons?.Dispose();
                _boldCaptionFont?.Dispose();
                Ribbon = null;
            }
        }
    }
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct TrackMouse { public int Size, Flags; public nint Window; public uint HoverTime; }
    [DllImport("user32.dll")] private static extern bool IsZoomed(nint window);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint window, nint after, int x, int y, int cx, int cy, uint flags);
    [StructLayout(LayoutKind.Sequential)] private struct MinMaxInfo { internal Point Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize; }
    [DllImport("user32.dll", SetLastError = true)] private static extern bool AdjustWindowRectExForDpi(ref NativeRect bounds, uint style, [MarshalAs(UnmanagedType.Bool)] bool menu, uint extendedStyle, uint dpi);
    [DllImport("user32.dll")] private static extern int GetSystemMetricsForDpi(int index, uint dpi);
    [DllImport("dwmapi.dll")] private static extern bool DwmDefWindowProc(nint window, int message, nint wparam, nint lparam, out nint result);
    [DllImport("user32.dll")] private static extern bool TrackMouseEvent(ref TrackMouse track);
    [DllImport("user32.dll")] private static extern nint GetSystemMenu(nint window, bool revert);
    [DllImport("user32.dll")] private static extern int TrackPopupMenu(nint menu, uint flags, int x, int y, int reserved, nint window, nint rectangle);
    [DllImport("user32.dll")] private static extern bool PostMessage(nint window, int message, nint wparam, nint lparam);
}

internal sealed record RibbonCaptionGeometry(Rectangle Icon, int ContentLeft, Rectangle Buttons, (Rectangle Bounds, int Hit)[] Targets)
{
    internal RibbonCaptionGeometry Mirror(int width)
    {
        var axis = new Rectangle(0, 0, width, Buttons.Height);
        return this with
        {
            Icon = RibbonDirection.Mirror(Icon, axis),
            Buttons = RibbonDirection.Mirror(Buttons, axis),
            Targets = Targets.Select(t => (RibbonDirection.Mirror(t.Bounds, axis), t.Hit)).ToArray()
        };
    }

    internal static RibbonCaptionGeometry Measure(int width, int height, int dpi, bool controlBox, bool minimize, bool maximize, bool icon, RibbonTheme? theme = null, RibbonLunaCaptionMetrics? luna = null)
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
        int maxWidth = Math.Max(0, width / 3);
        int right = width;
        List<(Rectangle, int)> targets = [];
        if (controlBox)
            foreach (int hit in new[] { 20, 9, 8 })
            {
                if (hit == 9 && !maximize || hit == 8 && !minimize) continue;
                int button = Math.Min(luna?.TargetWidth(hit == 20) ?? S(46), maxWidth);
                right -= button; targets.Add((new(right, 0, button, height), hit));
            }
        var metrics = new RibbonCaptionMetrics(theme);
        int size = Math.Min(S(16), height);
        int inset = luna?.Inset ?? 0;
        int Leading(bool withIcon) => Math.Max(0, S(metrics.Leading(withIcon)) - inset);
        var iconBounds = icon && right + inset >= S(32) ? new Rectangle(Math.Min(Leading(true), Math.Max(0, right - size)),
            (height + inset - size) / 2 - inset, size, size) : Rectangle.Empty;
        return new(iconBounds, Math.Min(right, iconBounds.IsEmpty ? Leading(false) : iconBounds.Right + S(metrics.IconGap)), new(right, 0, width - right, height), targets.ToArray());
    }
}
