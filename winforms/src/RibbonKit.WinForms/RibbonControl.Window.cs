using System.ComponentModel;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

public partial class RibbonControl
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal RibbonForm? WindowHost { get; set; }
    internal bool HasWindowCaption => WindowHost is { } host && host.SupportsRibbon(this);
    internal bool HasWindowBackdrop => HasWindowCaption && WindowHost!.HasWindowBackdrop;
    internal int BackdropHeaderHeight => WindowCaptionHeight + RibbonLayoutEngine.Scale(LayoutTheme.TabHeight, DeviceDpi);
    private RibbonBackdropBuffer? _backdropBuffer;
    private RibbonTheme? _backdropThemeSource, _backdropTheme;
    private RibbonTheme? _headerThemeSource, _headerCaptionTheme, _headerTheme, _headerChromeTheme;
    private bool _headerComposited;
    internal RibbonTheme HeaderPaintTheme(bool composited, bool chrome = false)
    {
        var frame = WindowHost?.AeroFrameSettings;
        bool separate = frame is { SeparateTabBand: true };
        var source = composited && !separate ? WindowPaintTheme : Theme;
        bool aero = frame is { SeparateTabBand: false };
        bool colored = !separate && Theme.ExtendTitleBarColorToHeader && HasWindowCaption &&
            (!WindowHost!.TitleBarColor.IsEmpty || !Theme.TitleBarBackground.IsEmpty || Theme.TitleBarBackgroundFill is not null);
        if (!aero && !colored && source.HeaderHover is null && source.HeaderPressed is null && source.HeaderForeground.IsEmpty) return source;
        var caption = colored || aero ? WindowHost!.CaptionTheme(Theme, composited) : null;
        if (!ReferenceEquals(source, _headerThemeSource) || !ReferenceEquals(caption, _headerCaptionTheme) || composited != _headerComposited)
        {
            _headerThemeSource = source; _headerCaptionTheme = caption; _headerComposited = composited;
            _headerTheme = caption is null ? source : source with
            {
                Background = aero ? Color.Transparent : WindowHost!.CaptionColor(Theme, composited),
                BackgroundFill = aero ? null : WindowHost!.CaptionFill(Theme, composited), HeaderForeground = caption.Foreground,
                HeaderHover = aero ? source.HeaderHover : source.ColoredHeaderHover ?? caption.Hover,
                HeaderPressed = aero ? source.HeaderPressed : source.ColoredHeaderPressed ?? caption.Pressed, DisabledForeground = caption.DisabledForeground,
                BackdropHover = aero ? source.BackdropHover : source.ColoredHeaderHover ?? caption.BackdropHover,
                BackdropPressed = aero ? source.BackdropPressed : source.ColoredHeaderPressed ?? caption.BackdropPressed
            };
            var header = _headerTheme;
            _headerChromeTheme = header with
            {
                Background = composited ? Color.Transparent : header.Background,
                BackgroundFill = header.BackgroundFill,
                Surface = composited ? Color.Transparent : header.Background,
                Foreground = header.HeaderTextColor, SecondaryText = caption?.SecondaryText ?? header.SecondaryText,
                Accent = caption?.Accent ?? header.Accent, Border = caption?.Border ?? header.Border,
                Hover = header.CommandAppearance?.Bevel is not null ? header.Hover : header.HeaderHover ?? header.Hover,
                Pressed = header.CommandAppearance?.Bevel is not null ? header.Pressed : header.HeaderPressed ?? header.Pressed,
                Checked = caption?.Checked ?? header.Checked
            };
        }
        return chrome ? _headerChromeTheme! : _headerTheme!;
    }
    private RibbonBackstageCaptionFrame BackstageCaptionFrame(bool composited)
    {
        var theme = Theme;
        var policy = RibbonPresentationResolver.Backstage(theme).Caption.Resolve(theme);
        var host = WindowHost;
        var motion = BackstageOpeningMotion is { IsRunning: true } running ? running : null;
        var normal = host?.CaptionColor(theme, composited) ?? (composited ? Color.Transparent : theme.Background);
        var state = new RibbonBackstageCaptionState(IsBackstageOpen, HasWindowCaption,
            host is not null && !host.TitleBarColor.IsEmpty || !theme.TitleBarBackground.IsEmpty || theme.TitleBarBackgroundFill is not null, HasWindowBackdrop, normal,
            motion?.VisibleWidth ?? host?.CaptionHostBounds.Width ?? Width, WindowCaptionHeight, motion?.Opacity ?? (byte)255, Backstage?.NavigationBackgroundOpacity ?? 1);
        var frame = policy.Resolve(state);
        return IsRtl ? frame with { TintBounds = PlaceCaptionOverlay(frame.TintBounds) } : frame;
    }
    internal Color CaptionBackground(bool composited) => BackstageCaptionFrame(composited).CaptionColor;
    internal Rectangle BackstageCaptionTintBounds => BackstageCaptionFrame(false).TintBounds;
    private Rectangle PlaceCaptionOverlay(Rectangle logical) =>
        IsRtl ? RibbonDirection.Mirror(logical, new(0, 0, WindowHost?.CaptionHostBounds.Width ?? Width, WindowCaptionHeight)) : logical;

    internal Rectangle CaptionOverlayBounds => HasFullHeightBackstage && IsBackstageOpen
        ? PlaceCaptionOverlay(new(0, 0, _backstageMotion is { IsRunning: true } motion ? motion.VisibleWidth : WindowHost?.CaptionHostBounds.Width ?? Width, WindowCaptionHeight))
        : Rectangle.Empty;
    internal Rectangle CaptionPageBounds
    {
        get
        {
            var overlay = CaptionOverlayBounds;
            if (overlay.IsEmpty || _backstageSurface is not { IsDisposed: false } surface) return Rectangle.Empty;
            // Use the live surface position: the caption split moves with the
            // navigation/page boundary throughout opening and closing.
            int boundary = IsRtl ? surface.NavigationBounds.Left : surface.NavigationBounds.Right;
            int split = Math.Clamp(surface.Left - (WindowHost?.CaptionHostBounds.Left ?? 0) + boundary, overlay.Left, overlay.Right);
            return Rectangle.FromLTRB(IsRtl ? overlay.Left : split, overlay.Top, IsRtl ? split : overlay.Right, overlay.Bottom);
        }
    }
    internal Rectangle CaptionNavigationBounds
    {
        get
        {
            var overlay = CaptionOverlayBounds;
            if (overlay.IsEmpty) return Rectangle.Empty;
            var page = CaptionPageBounds;
            return Rectangle.FromLTRB(IsRtl ? page.Right : overlay.Left, overlay.Top,
                IsRtl ? overlay.Right : page.Left, overlay.Bottom);
        }
    }
    internal void PaintCaptionBackground(Graphics graphics, Rectangle bounds, bool composited)
    {
        var state = graphics.Save();
        try
        {
            graphics.SetClip(bounds, System.Drawing.Drawing2D.CombineMode.Intersect);
            var canvas = new Rectangle(0, 0, WindowHost?.CaptionHostBounds.Width ?? Width, WindowCaptionHeight);
            var fill = WindowHost?.CaptionFill(Theme, composited);
            bool joined = TryGetBackstageHeaderJoin(composited, out var joinedFill, out var joinedCanvas);
            BackstageCaptionFrame(composited).Paint(graphics, canvas, joined
                ? () => Painter.PaintFill(new(graphics, canvas, Theme, Font, DeviceDpi) { BackgroundBounds = joinedCanvas }, joinedFill)
                : WindowHost is { } luna && luna.UseBlueCaption(composited)
                ? () => luna.PaintBlueCaption(graphics, canvas)
                : WindowHost?.AeroFrameSettings is { } frame
                ? () => WindowHost.PaintAeroFrameBand(new(graphics, bounds, Theme, Font, DeviceDpi) { CompositedText = composited },
                    new(0, 0, canvas.Width, frame.SeparateTabBand ? canvas.Height : BackdropHeaderHeight), frame)
                : fill is { } authored
                ? () => Painter.PaintFill(new(graphics, canvas, Theme, Font, DeviceDpi), authored) : null);
            if (WindowHost is { } host)
            {
                if (LunaBackstageAlpha > 0)
                {
                    host.PaintLunaBackstageCaption(graphics, canvas, host.CaptionHostBounds.Top);
                    return;
                }
                int separatorY = host.AeroClientSeparatorY(joinedCanvas.Bottom);
                if (separatorY < canvas.Bottom)
                    host.PaintAeroClientSeparator(graphics, new(canvas.Left, separatorY, canvas.Width, 1), composited);
            }
        }
        finally { graphics.Restore(state); }
    }
    internal void InvalidateBackstageCaption()
    {
        if (IsDisposed) return;
        // Windows may clip the first invalidation while Backstage fully covers
        // File. Keep its closed-state paint pending as the pane fades away.
        if (_backstageClosing) InvalidateBackstageFileHeader();
        if (HasWindowCaption)
        {
            WindowHost!.InvalidateCaption();
            // Paint in the same timer turn as the native surface move.
            Update(); WindowHost.Update();
        }
        else if (_backstageClosing) Update();
    }
    internal RibbonTheme WindowPaintTheme
    {
        get
        {
            if (!HasWindowBackdrop) return Theme;
            if (!ReferenceEquals(Theme, _backdropThemeSource))
            {
                _backdropThemeSource = Theme;
                _backdropTheme = Theme with
                {
                    Background = Theme.BackdropHeaderTint.IsEmpty ? Color.Transparent : Theme.BackdropHeaderTint,
                    BackgroundFill = Theme.BackgroundFill,
                    QuickAccessBackgroundFill = Theme.QuickAccessBackgroundFill
                };
            }
            return _backdropTheme!;
        }
    }
    private bool _backdropBodyMasked;
    internal bool CapturingBackdropScene;
    internal bool BackdropBodyMasked => _backdropBodyMasked;
    internal bool KeepsBackdropFrame => _motion?.KeepsBodyFrame == true;
    internal void PrepareBackdropEditors(bool enabled)
    {
        _editors.SetBackdrop(enabled);
        if (enabled) _backstageSurface?.PrepareBackdrop();
    }
    internal void CopyBackdropSnapshot(Bitmap destination)
    {
        using var graphics = Graphics.FromImage(destination);
        graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        graphics.DrawImageUnscaled(_backdropBuffer!.Image, Point.Empty);
    }
    internal Bitmap CaptureMaterialTabHeaders(RibbonLayoutSnapshot snapshot, IReadOnlyDictionary<RibbonTab, Rectangle> departure)
    {
        var strip = snapshot.TabViewport;
        var image = new Bitmap(strip.Width, strip.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        try
        {
            using var buffer = new RibbonBackdropBuffer();
            using var output = Graphics.FromImage(image);
            var theme = HeaderPaintTheme(composited: true);
            var connection = GetHeaderBodyConnection(WindowPaintTheme);
            if (!connection.IsEmpty) connection.Offset(-strip.X, -strip.Y);
            // Only tab artwork moves. The live ribbon owns the backdrop tint
            // and the shadow where the ribbon body meets the header.
            buffer.Paint(output, strip.Size, strip.Height, Color.Transparent, graphics =>
            {
                var context = new RibbonPaintContext(graphics, Rectangle.Empty, theme, Font, DeviceDpi)
                {
                    Density = Density, RightToLeft = IsRtl, CompositedText = true,
                    HeaderBodyConnectionBounds = connection
                };
                foreach (var target in snapshot.Targets)
                {
                    if (target.Kind != TargetKind.Tab || target.Element is not RibbonTab tab || departure.ContainsKey(tab) ||
                        target.VisibleBounds.IsEmpty) continue;
                    var bounds = target.Bounds;
                    var clip = target.VisibleBounds;
                    bounds.Offset(-strip.X, -strip.Y);
                    clip.Offset(-strip.X, -strip.Y);
                    var state = graphics.Save();
                    try
                    {
                        graphics.SetClip(clip);
                        Painter.DrawTab(TargetPaintContext(context, target, bounds), tab,
                            !BackstageHeadersUnselected && ReferenceEquals(tab, DisplaySelectedTab));
                    }
                    finally { graphics.Restore(state); }
                }
            }, copyToDestination: false);
            output.DrawImageUnscaled(buffer.Image, Point.Empty);
            return image;
        }
        catch { image.Dispose(); throw; }
    }
    internal void SetBackdropBodyMasked(bool masked)
    {
        if (_backdropBodyMasked == masked) return;
        _backdropBodyMasked = masked; _editors.SetBackdropOpacity(BackdropBodyMasked ? (byte)1 : (byte)255);
        _galleryStrips.SetBackdropOpacity(BackdropBodyMasked ? (byte)1 : (byte)255);
        if (!IsDisposed && IsHandleCreated) { Invalidate(); Update(); }
        // A move or resize while the presenter is nearly transparent can leave
        // stale pixels in the native child backing. Repaint at full opacity,
        // with the animation cover still in place.
        if (!masked) _editors.RepaintMovedBackdropEditors();
    }
    internal int WindowCaptionHeight => HasWindowCaption ? WindowHost!.CaptionHeight : 0;
    /// <summary>Gets the displayed toolbar position. A retained TitleBar preference falls back to TabRow without a supporting RibbonForm association or room beside its caption buttons.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonQuickAccessPosition EffectiveQuickAccessPosition => QuickAccessPosition == RibbonQuickAccessPosition.TitleBar
        && (!HasWindowCaption || WindowHost!.QuickAccessSlot(this).Width <= 0)
        ? RibbonQuickAccessPosition.TabRow : QuickAccessPosition;

    internal bool HandleWindowHitTest(ref Message message)
    {
        if (message.Msg != 0x84 || !HasWindowCaption) return false;
        var local = PointToClient(new(unchecked((short)(long)message.LParam), unchecked((short)((long)message.LParam >> 16))));
        if (local.Y >= WindowCaptionHeight) return false;
        // Keep disabled targets client-side too: they must never drag the window.
        message.Result = Snapshot.QuickAccessBounds.Contains(local) || ApplicationButtonContains(local) ? 1 : -1; // HTCLIENT / HTTRANSPARENT to the parent Form.
        return true;
    }
}
