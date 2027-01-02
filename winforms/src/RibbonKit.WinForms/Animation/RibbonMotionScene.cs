using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// One capture per committed endpoint, including owned native editor HWNDs.
internal sealed class RibbonMotionScene : IDisposable
{
    internal readonly RibbonContentMotionPolicy ContentMotion;
    internal readonly Bitmap Image;
    internal readonly Bitmap? Toolbar;
    internal readonly Rectangle Bounds, Header, Body, Frame, Qat, Strip, Messages;
    internal readonly RibbonQuickAccessPosition Placement;
    internal readonly bool Joined, BottomConnected, Minimized;
    internal readonly int Dpi;
    internal readonly Rectangle Indicator, IndicatorClip;
    internal readonly RibbonTab? ActiveTab;
    internal readonly Rectangle TabViewport;
    internal readonly Dictionary<RibbonTab, Rectangle> Headers;
    private readonly RibbonGroup[] _groups;
    internal bool AnimateMergedGroups;
    internal readonly Dictionary<RibbonMessage, MessageRow> MessageRows;
    internal readonly record struct MessageRow(Rectangle Bounds, Rectangle Content);
    private readonly record struct MessageTrack(RibbonMotionScene Scene, MessageRow Row, Rectangle From, Rectangle To, bool Arriving, bool Leaving);
    private RibbonMotionScene? _messageDeparture;
    private MessageTrack[] _messageTracks = [];
    private RibbonMotionScene? _headerDeparture;
    private HeaderTrack[] _headerTracks = [];
    private Bitmap? _materialHeaders;
    private readonly Region? _frameClip;
    private Point _clipOrigin;
    private readonly Rectangle[] _bodyScrollButtons;
    internal readonly record struct HeaderTrack(Rectangle Bounds, bool Arriving);
    internal RibbonMotionScene(RibbonControl ribbon, bool separateToolbar = false)
    {
        var snapshot = ribbon.Snapshot; Dpi = ribbon.DeviceDpi; Bounds = ribbon.RectangleToScreen(ribbon.ClientRectangle);
        ContentMotion = RibbonContentMotionPolicy.Resolve(ribbon.Theme);
        Header = new(0, ribbon.WindowCaptionHeight, ribbon.Width, RibbonLayoutEngine.Scale(ribbon.LayoutTheme.TabHeight, Dpi));
        Body = snapshot.BodyBounds; Frame = snapshot.BodyFrameBounds; Qat = snapshot.QuickAccessBounds; Messages = snapshot.MessageBounds;
        _bodyScrollButtons = snapshot.Targets.Where(t => t.Kind is TargetKind.BodyBack or TargetKind.BodyNext)
            .Select(t => t.VisibleBounds).Where(bounds => bounds.Width > 0 && bounds.Height > 0).ToArray();
        MessageRows = snapshot.Messages.ToDictionary(row => row.Message, row =>
        {
            var content = Rectangle.Empty;
            foreach (var slot in new[] { row.Title, row.Text, row.Icon, row.Action, row.Close })
                if (slot.Width > 0 && slot.Height > 0) content = content.IsEmpty ? slot : Rectangle.Union(content, slot);
            return new MessageRow(row.Bounds, Rectangle.Intersect(row.Bounds, content));
        });
        var strip = snapshot.Targets.Where(RibbonControl.IsQuickAccessMotionTarget).Select(t => t.VisibleBounds).Where(b => !b.IsEmpty).ToArray();
        Strip = strip.Length == 0 ? Rectangle.Empty : strip.Aggregate(Rectangle.Union);
        Placement = ribbon.EffectiveQuickAccessPosition; Joined = ribbon.JoinBelowRibbonQuickAccess && !Body.IsEmpty; BottomConnected = ribbon.MotionBottomConnected;
        ActiveTab = ribbon.SelectedTab; Minimized = ribbon.IsMinimized;
        TabViewport = snapshot.TabViewport;
        Headers = snapshot.Targets.Where(t => t.Kind == TargetKind.Tab && t.Element is RibbonTab).ToDictionary(t => (RibbonTab)t.Element!, t => t.Bounds);
        _groups = snapshot.Groups.Select(slot => slot.Group).ToArray();
        if (ActiveTab is not null && snapshot.Targets.FirstOrDefault(t => t.Kind == TargetKind.Tab && ReferenceEquals(t.Element, ActiveTab)) is { } active)
        {
            using var measurement = Graphics.FromHwnd(ribbon.Handle);
            Indicator = ribbon.Painter.GetTabIndicatorBounds(new(measurement, active.Bounds, ribbon.Theme, ribbon.Font, Dpi) { Density = ribbon.Density }, ActiveTab);
            IndicatorClip = Rectangle.Intersect(Header, active.Clip);
        }
        // TextRenderer/native GDI writes RGB glyphs without maintaining alpha.
        // Endpoint surfaces are opaque; the optional native material header stays
        // live and is excluded from the body drawing.
        Image = new(ribbon.Width, ribbon.Height, ribbon.HasWindowBackdrop ? PixelFormat.Format32bppPArgb : PixelFormat.Format24bppRgb);
        bool previous = ribbon.CapturingMotionIndicators, material = ribbon.CapturingBackdropScene, omitToolbar = ribbon.CapturingMotionWithoutQuickAccess;
        ribbon.CapturingMotionIndicators = !ribbon.HasWindowBackdrop; ribbon.CapturingBackdropScene = ribbon.HasWindowBackdrop;
        ribbon.CapturingMotionWithoutQuickAccess = separateToolbar;
        try
        {
            // The layered motion window is a sibling of the ribbon. It does
            // not inherit the ribbon HWND's rounded client opening.
            if (ribbon.WindowHost is { FrameOpening: { Radius: > 0 } opening } host)
            {
                _frameClip = opening.CreateRegion();
                _clipOrigin = host.RectangleToScreen(host.ClientRectangle).Location;
            }
            if (separateToolbar && !Strip.IsEmpty) Toolbar = ribbon.CaptureQuickAccessMotion(Strip);
            Capture(ribbon, ribbon, Image);
        }
        catch { Dispose(); throw; }
        finally { ribbon.CapturingMotionIndicators = previous; ribbon.CapturingBackdropScene = material; ribbon.CapturingMotionWithoutQuickAccess = omitToolbar; }
    }
    public void Dispose() { _frameClip?.Dispose(); _materialHeaders?.Dispose(); Toolbar?.Dispose(); Image.Dispose(); }
    private void ClipToFrame(Graphics graphics, Point canvasOrigin)
    {
        if (_frameClip is null) return;
        // The first cover uses the departure bounds, then the union of both
        // endpoints. Keep the opening fixed in screen coordinates.
        if (_clipOrigin != canvasOrigin)
        {
            _frameClip.Translate(_clipOrigin.X - canvasOrigin.X, _clipOrigin.Y - canvasOrigin.Y);
            _clipOrigin = canvasOrigin;
        }
        graphics.SetClip(_frameClip, CombineMode.Intersect);
    }
    internal void CaptureMaterialHeaderArrivals(RibbonControl ribbon, RibbonMotionScene from)
    {
        if (ribbon.HasWindowBackdrop && HasHeaderArrivalsFrom(from))
            _materialHeaders = ribbon.CaptureMaterialTabHeaders(ribbon.Snapshot, from.Headers);
    }
    internal static void Capture(RibbonControl ribbon, Control surface, Bitmap image, bool includeNonClient = false)
    {
        PrintClient(surface, image, includeNonClient);
        if (ReferenceEquals(surface, ribbon) && ribbon.HasWindowBackdrop) ribbon.CopyBackdropSnapshot(image);
        CaptureChildren(ribbon, surface.Controls.Cast<Control>(), image);
    }
    internal static void CaptureChildren(RibbonControl ribbon, IEnumerable<Control> children, Bitmap image)
    {
        using var graphics = Graphics.FromImage(image);
        foreach (Control child in children)
        {
            if (!child.Visible || child.Width < 1 || child.Height < 1 || ribbon.Editors.PaintMotionScene(child, graphics)) continue;
            using var childImage = new Bitmap(child.Width, child.Height, PixelFormat.Format24bppRgb);
            child.DrawToBitmap(childImage, new(Point.Empty, childImage.Size)); var saved = graphics.Save();
            try { graphics.TranslateTransform(child.Left, child.Top); if (child.Region is { } region) graphics.SetClip(region, CombineMode.Intersect); graphics.DrawImageUnscaled(childImage, Point.Empty); }
            finally { graphics.Restore(saved); }
        }
    }
    internal bool HasHeaderArrivals(RibbonControl ribbon) => ribbon.Snapshot.Targets.Any(t => t.Kind == TargetKind.Tab && t.Element is RibbonTab tab && !Headers.ContainsKey(tab) && t.VisibleBounds.Width > 0 && t.VisibleBounds.Height > 0);
    internal bool HasGroupChanges(RibbonControl ribbon) => !_groups.SequenceEqual(ribbon.Snapshot.Groups.Select(slot => slot.Group));
    internal bool HasMessageChanges(RibbonControl ribbon) => ribbon.Snapshot.Messages.Count != MessageRows.Count || ribbon.Snapshot.Messages.Any(row => !MessageRows.ContainsKey(row.Message));
    private MessageTrack[] MessageTracksFrom(RibbonMotionScene from)
    {
        if (ReferenceEquals(_messageDeparture, from)) return _messageTracks;
        _messageDeparture = from;
        if (MessageRows.Count == from.MessageRows.Count && MessageRows.Keys.All(from.MessageRows.ContainsKey)) return _messageTracks = [];
        var tracks = new List<MessageTrack>();
        int removedBefore = 0;
        foreach (var (message, row) in from.MessageRows)
            if (!MessageRows.ContainsKey(message)) { tracks.Add(new(from, row, row.Bounds, row.Bounds with { Y = row.Bounds.Y - removedBefore, Height = 0 }, false, true)); removedBefore += row.Bounds.Height; }
        int addedBefore = 0;
        foreach (var (message, row) in MessageRows)
        {
            bool arriving = !from.MessageRows.TryGetValue(message, out var old);
            tracks.Add(new(this, row, arriving ? row.Bounds with { Y = row.Bounds.Y - addedBefore, Height = 0 } : old.Bounds, row.Bounds, arriving, false));
            if (arriving) addedBefore += row.Bounds.Height;
        }
        return _messageTracks = tracks.ToArray();
    }
    private HeaderTrack[] HeaderTracksFrom(RibbonMotionScene from)
    {
        if (ReferenceEquals(_headerDeparture, from)) return _headerTracks;
        _headerDeparture = from; _headerTracks = [];
        if (!HasHeaderArrivalsFrom(from)) return _headerTracks;
        // Header layout is already committed. Keep complete natural-size labels
        // in those slots; only incoming headers fade or travel vertically.
        return _headerTracks = Headers.Select(h => new HeaderTrack(h.Value, !from.Headers.ContainsKey(h.Key))).ToArray();
    }
    private bool HasHeaderArrivalsFrom(RibbonMotionScene from) => Headers.Any(header =>
        !from.Headers.ContainsKey(header.Key) && Rectangle.Intersect(header.Value, TabViewport) is { Width: > 0, Height: > 0 });
    internal static void PrintClient(Control control, Bitmap image, bool includeNonClient = false)
    {
        // WM_PRINT without PRF_CHILDREN uses the normal HWND paint context and
        // font metrics. Owned editors are composed separately with their clips.
        // Whole gallery cards also need PRF_NONCLIENT: native scrollbars lie
        // outside ClientRectangle but inside the captured control's Size.
        using var graphics = Graphics.FromImage(image); var dc = graphics.GetHdc();
        try { SendMessage(control.Handle, 0x317, dc, includeNonClient ? 0xE : 0xC); }
        finally { graphics.ReleaseHdc(dc); }
    }
    [DllImport("user32.dll", EntryPoint = "SendMessageW")] private static extern nint SendMessage(nint window, uint message, nint parameter, nint flags);
    internal static Rectangle At(Rectangle rectangle, Rectangle bounds) => rectangle.IsEmpty ? Rectangle.Empty : new(rectangle.X + bounds.X, rectangle.Y + bounds.Y, rectangle.Width, rectangle.Height);
    internal static Rectangle Between(Rectangle from, Rectangle to, double progress)
    {
        // Round the travel once so joined rows move by the same pixel count
        // even when their starting coordinates have different parity.
        int L(int a, int b) => a + (int)Math.Round((b - a) * progress);
        return new(L(from.X, to.X), L(from.Y, to.Y), L(from.Width, to.Width), L(from.Height, to.Height));
    }
    internal static void Render(Graphics graphics, Rectangle canvas, RibbonControl ribbon, RibbonMotionScene from, RibbonMotionScene to, double progress, ImageAttributes alpha)
    {
        double remaining = 1 - Math.Clamp(progress, 0, 1);
        double p = 1 - remaining * remaining * remaining;
        bool slideDown = ribbon.TabContentAnimation == RibbonTabContentAnimation.SlideDown;
        bool slideTab = slideDown && (to.AnimateMergedGroups ||
            from.ActiveTab is not null && to.ActiveTab is not null && !ReferenceEquals(from.ActiveTab, to.ActiveTab));
        var state = graphics.Save();
        try
        {
            // Clear the entire reused bitmap before applying either clip.
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.Clear(Color.Transparent);
            graphics.CompositingMode = CompositingMode.SourceOver;
            to.ClipToFrame(graphics, canvas.Location);
            GraphicsState? material = null;
            if (ribbon.HasWindowBackdrop)
            {
                material = graphics.Save();
                var origin = to.Bounds.Location; origin.Offset(-canvas.X, -canvas.Y);
                graphics.ExcludeClip(new Rectangle(origin, new Size(to.Bounds.Width, ribbon.BackdropHeaderHeight)));
                if (ribbon.KeepsBackdropFrame)
                {
                    // The live card owns its border, shadow and stationary QAT.
                    // Carry only commands inside the opaque body interior.
                    int inset = RibbonLayoutEngine.Scale(4, to.Dpi);
                    var interior = Rectangle.Inflate(to.Body, -inset, -inset);
                    interior.Offset(origin);
                    graphics.SetClip(interior, CombineMode.Intersect);
                }
            }
            RenderCore(graphics, canvas, ribbon, from, to, p, remaining, slideTab, alpha);
            if (material is not null) graphics.Restore(material);
            DrawOverlays(graphics, canvas, ribbon, from, to, p, slideDown, slideTab, alpha);
        }
        finally { graphics.Restore(state); }
    }
    private static void DrawOverlays(Graphics graphics, Rectangle canvas, RibbonControl ribbon, RibbonMotionScene from,
        RibbonMotionScene to, double p, bool slideDown, bool slideTab, ImageAttributes alpha)
    {
        // The material header stays live under the moving tab artwork.
        if (ribbon.HasWindowBackdrop) DrawHeaders(graphics, canvas, ribbon, from, to, p, alpha, arrivalsOnly: true);
        if (to._bodyScrollButtons.Length > 0 && (slideTab || (slideDown && ribbon.HasWindowBackdrop && ribbon.KeepsBackdropFrame && ReferenceEquals(from, to))))
        {
            // The scroll buttons stay anchored to the body. Copy their full
            // slots outside the command clip, including on a material cover.
            var body = Between(At(from.Body, from.Bounds), At(to.Body, to.Bounds), p);
            foreach (var button in to._bodyScrollButtons)
            {
                var destination = button;
                destination.Offset(body.X - to.Body.X - canvas.X, body.Y - to.Body.Y - canvas.Y);
                graphics.DrawImage(to.Image, destination, button, GraphicsUnit.Pixel);
            }
        }
        // The caption strip must travel over both the live material header and
        // the body plane. Its item bitmap has no sampled caption or body fill.
        if (from.Toolbar is { } departure && to.Toolbar is { } arrival)
        {
            var strip = Between(At(from.Strip, from.Bounds), At(to.Strip, to.Bounds), p);
            strip.Offset(-canvas.X, -canvas.Y);
            if (p < 1) DrawToolbar(departure, 1 - p);
            if (p > 0) DrawToolbar(arrival, p);

            void DrawToolbar(Bitmap image, double opacity)
            {
                int width = Math.Min(strip.Width, image.Width), height = Math.Min(strip.Height, image.Height);
                alpha.SetColorMatrix(new ColorMatrix { Matrix33 = (float)opacity });
                graphics.DrawImage(image, new Rectangle(strip.Location, new(width, height)), 0, 0, width, height, GraphicsUnit.Pixel, alpha);
            }
        }
    }
    private static void DrawHeaders(Graphics graphics, Rectangle canvas, RibbonControl ribbon, RibbonMotionScene from,
        RibbonMotionScene to, double progress, ImageAttributes alpha, bool arrivalsOnly)
    {
        var image = arrivalsOnly ? to._materialHeaders : to.Image;
        if (image is null) return;
        var imageBounds = arrivalsOnly ? to.TabViewport : new Rectangle(Point.Empty, image.Size);
        var viewport = Between(At(from.TabViewport, from.Bounds), At(to.TabViewport, to.Bounds), progress);
        viewport.Offset(-canvas.X, -canvas.Y);
        foreach (var track in to.HeaderTracksFrom(from))
        {
            if (arrivalsOnly && !track.Arriving) continue;
            var slot = At(track.Bounds, to.Bounds);
            slot.Offset(-canvas.X, -canvas.Y);
            var clip = Rectangle.Intersect(slot, viewport);
            if (clip.Width <= 0 || clip.Height <= 0) continue;
            var position = slot.Location;
            if (track.Arriving && ribbon.TabContentAnimation == RibbonTabContentAnimation.SlideDown)
                position.Y -= (int)Math.Round(to.ContentMotion.DeviceSlideDistance(ribbon.AnimationLevel, to.Dpi) * (1 - progress));
            var crop = Rectangle.Intersect(imageBounds, track.Bounds);
            if (crop.Width <= 0 || crop.Height <= 0) continue;
            position.Offset(crop.Left - track.Bounds.Left, crop.Top - track.Bounds.Top);
            crop.Offset(-imageBounds.Left, -imageBounds.Top);
            alpha.SetColorMatrix(new ColorMatrix { Matrix33 = track.Arriving && ribbon.TabContentAnimation == RibbonTabContentAnimation.Fade ? (float)progress : 1 });
            var saved = graphics.Save();
            try { graphics.SetClip(clip, CombineMode.Intersect); graphics.DrawImage(image, new Rectangle(position, crop.Size), crop.X, crop.Y, crop.Width, crop.Height, GraphicsUnit.Pixel, alpha); }
            finally { graphics.Restore(saved); }
        }
    }
    private static void RenderCore(Graphics graphics, Rectangle canvas, RibbonControl ribbon, RibbonMotionScene from, RibbonMotionScene to,
        double p, double remaining, bool slideTab, ImageAttributes alpha)
    {
        var headerTracks = to.HeaderTracksFrom(from);
        var messageTracks = to.MessageTracksFrom(from); bool messages = messageTracks.Length > 0;
        bool minimize = from.Minimized != to.Minimized;
        // The first cover renders the departure against itself, before any
        // message tracks exist. Preserve the same stationary details on both.
        bool stationaryBody = from.Body == to.Body && (messages || ReferenceEquals(from, to));
        bool keepGroupRims = stationaryBody && ribbon.Theme.BodyAppearance?.GroupPanel is { HasOverrides: true };
        // A connected selected header is a committed selection marker. Keep
        // ordinary selection changes immediate while retaining content motion
        // and the separate animation policy for newly arriving headers.
        bool instantHeaderSelection = RibbonHeaderBodyConnectionMetrics.Enabled(ribbon.Theme) && !minimize && headerTracks.Length == 0
            && to.ActiveTab is not null && !ReferenceEquals(from.ActiveTab, to.ActiveTab);
        Rectangle Local(Rectangle screen) => new(screen.X - canvas.X, screen.Y - canvas.Y, screen.Width, screen.Height);
        Rectangle Interpolate(Rectangle old, Rectangle next) => Local(Between(At(old, from.Bounds), At(next, to.Bounds), p));
        var expandedBody = from.Minimized ? to.Body : from.Body;
        var body = minimize ? Interpolate(from.Body.IsEmpty ? expandedBody with { Height = 0 } : from.Body, to.Body.IsEmpty ? expandedBody with { Height = 0 } : to.Body) : Rectangle.Empty;
        var occupied = Local(Between(from.Bounds, to.Bounds, p));
        var messageFrame = messages ? Interpolate(from.Messages.IsEmpty ? to.Messages with { Height = 0 } : from.Messages, to.Messages.IsEmpty ? from.Messages with { Height = 0 } : to.Messages) : Rectangle.Empty;
        ribbon.Painter.PaintFill(new(graphics, occupied, ribbon.WindowPaintTheme, ribbon.Font, to.Dpi), ribbon.WindowPaintTheme.SurroundFill);
        var aero = ribbon.WindowHost?.AeroFrameSettings;
        if (!ribbon.HasWindowBackdrop && aero is { SeparateTabBand: false })
        {
            var header = Interpolate(from.Header, to.Header);
            var band = Rectangle.FromLTRB(header.Left, occupied.Top, header.Right, header.Bottom);
            ribbon.WindowHost!.PaintAeroFrameBand(new(graphics, header, ribbon.Theme, ribbon.Font, to.Dpi), band, aero);
        }
        else if (!ribbon.HasWindowBackdrop && (aero is { SeparateTabBand: true } || ribbon.Theme.ExtendTitleBarColorToHeader))
        {
            var header = ribbon.HeaderPaintTheme(false);
            ribbon.Painter.PaintFill(new(graphics, Interpolate(from.Header, to.Header), header, ribbon.Font, to.Dpi), header.SurroundFill);
        }
        var belowFrom = from.Placement == RibbonQuickAccessPosition.BelowRibbon && !from.Qat.IsEmpty;
        var belowTo = to.Placement == RibbonQuickAccessPosition.BelowRibbon && !to.Qat.IsEmpty;
        bool joined = minimize ? body.Height > 0 && (from.Joined || to.Joined) : to.Joined || from.Joined;
        bool connected = messages ? messageFrame.Height > 0 && (from.BottomConnected || to.BottomConnected) : minimize ? (from.BottomConnected || to.BottomConnected) && (body.Height > 0 || belowTo && ribbon.JoinBelowRibbonQuickAccess) : to.BottomConnected;
        var context = new RibbonPaintContext(graphics, occupied, ribbon.WindowPaintTheme, ribbon.Font, to.Dpi) { Density = ribbon.Density, IsBottomEdgeConnected = connected };
        var bodyFrame = minimize ? body.Width > 0 && body.Height > 0 ? joined ? Rectangle.Union(body, Interpolate(from.Qat, to.Qat)) : body : Rectangle.Empty
            : !from.Frame.IsEmpty && !to.Frame.IsEmpty ? Interpolate(from.Frame, to.Frame) : !to.Frame.IsEmpty ? Local(At(to.Frame, to.Bounds)) : Rectangle.Empty;
        var qatFrame = Rectangle.Empty;
        if (belowFrom || belowTo)
        {
            var old = belowFrom ? At(from.Qat, from.Bounds) : new Rectangle(to.Bounds.Left + to.Qat.Left, from.Bounds.Top + (from.Frame.IsEmpty ? from.Header.Bottom : from.Frame.Bottom), to.Qat.Width, 0);
            var next = belowTo ? At(to.Qat, to.Bounds) : new Rectangle(from.Bounds.Left + from.Qat.Left, to.Bounds.Top + (to.Frame.IsEmpty ? to.Header.Bottom : to.Frame.Bottom), from.Qat.Width, 0);
            qatFrame = Local(Between(old, next, p));
        }
        if (RibbonHeaderBodyConnectionMetrics.Enabled(context.Theme) && to.ActiveTab is { } selected && to.Headers.TryGetValue(selected, out var nextHeader))
        {
            var header = Interpolate(from.Headers.TryGetValue(selected, out var oldHeader) ? oldHeader : nextHeader, nextHeader);
            // Shared boundaries must round once even when header height changes.
            header.Height = Math.Max(0, bodyFrame.Top - header.Top);
            context = context with { HeaderBodyConnectionBounds = RibbonHeaderBodyConnectionMetrics.Resolve(context.Theme, to.Dpi, bodyFrame, header, Interpolate(from.TabViewport, to.TabViewport)) };
        }
        int ribbonBottom = Math.Max(Interpolate(from.Header, to.Header).Bottom, Math.Max(bodyFrame.Bottom, qatFrame.Bottom));
        if (ribbon.Painter.PaintRibbonEdgeShadow(context, ribbonBottom)) context = context with { SuppressShadow = true };
        else if (connected)
        {
            var panel = messages ? messageFrame : Interpolate(from.Messages, to.Messages);
            var upper = minimize ? body : Interpolate(from.Frame, to.Frame);
            if (belowFrom || belowTo) { var qat = Interpolate(from.Qat, to.Qat); upper = upper.IsEmpty ? qat : Rectangle.Union(upper, qat); }
            if (!upper.IsEmpty && !panel.IsEmpty && ribbon.Painter.PaintConnectedMessageShadow(context, upper, panel)) context = context with { SuppressShadow = true };
        }
        if (messages && messageFrame.Width > 0 && messageFrame.Height > 0)
            ribbon.Painter.DrawMessageBar(context with { Bounds = messageFrame, IsTopEdgeConnected = connected, IsBottomEdgeConnected = false });
        if (minimize && !from.Messages.IsEmpty && !to.Messages.IsEmpty)
            ribbon.Painter.DrawMessageBar(context with { Bounds = Interpolate(from.Messages, to.Messages), IsTopEdgeConnected = connected, IsBottomEdgeConnected = false });
        if (!bodyFrame.IsEmpty) ribbon.Painter.DrawBody(context with { Bounds = bodyFrame });
        if (belowFrom || belowTo)
            ribbon.Painter.DrawQuickAccessToolbar(context with { Bounds = qatFrame, IsQuickAccessToolbarJoined = joined }, RibbonQuickAccessPosition.BelowRibbon);
        // Keep the departure opaque beneath the arriving image. Fading both
        // with source-over changes the weight of identical overlapping glyphs.
        Draw(from, to, 1); Draw(to, from, p);
        // The caption stays on its own measured band during body/header motion.
        if (!ribbon.HasWindowBackdrop && to.Header.Top > 0)
        {
            var caption = new Rectangle(0, 0, to.Image.Width, to.Header.Top);
            graphics.DrawImage(to.Image, Local(At(caption, to.Bounds)), caption, GraphicsUnit.Pixel);
        }
        if (messages && messageFrame.Width > 2 && messageFrame.Height > 2)
        {
            int sideInset = ribbon.Theme.MessageSideBordersVisible ? 1 : 0;
            var interior = Rectangle.Inflate(messageFrame, -sideInset, -1);
            foreach (var track in messageTracks)
            {
                var row = Interpolate(track.From, track.To);
                var visibleRow = Rectangle.Intersect(messageFrame, row);
                if (visibleRow.Width <= 0 || visibleRow.Height <= 0) continue;
                if (context.Theme.MessageAppearance?.BackgroundPerRow == true)
                {
                    var rowState = graphics.Save();
                    try
                    {
                        graphics.SetClip(visibleRow, CombineMode.Intersect);
                        ribbon.Painter.PaintMessageRowBackground(context with
                        {
                            Bounds = row with { Size = track.Row.Bounds.Size }, BackgroundBounds = messageFrame, IsTopEdgeConnected = connected
                        });
                    }
                    finally { graphics.Restore(rowState); }
                }
                var clip = Rectangle.Intersect(interior, visibleRow);
                if (clip.Width <= 0 || clip.Height <= 0) continue;
                var crop = track.Row.Content; if (crop.Width <= 0 || crop.Height <= 0) continue;
                double opacity = track.Arriving ? p : track.Leaving ? 1 - p : 1; alpha.SetColorMatrix(new ColorMatrix { Matrix33 = (float)opacity }); var saved = graphics.Save();
                try
                {
                    graphics.SetClip(clip, CombineMode.Intersect);
                    if (row.Top > messageFrame.Top) { using var border = new SolidBrush(ribbon.Theme.MessageBorder); graphics.FillRectangle(border, interior.Left, row.Top, interior.Width, 1); }
                    var destination = new Rectangle(row.X + crop.X - track.Row.Bounds.X, row.Y + crop.Y - track.Row.Bounds.Y, crop.Width, crop.Height);
                    graphics.DrawImage(track.Scene.Image, destination, crop.X, crop.Y, crop.Width, crop.Height, GraphicsUnit.Pixel, alpha);
                }
                finally { graphics.Restore(saved); }
            }
        }
        if (slideTab && !from.Body.IsEmpty && !to.Body.IsEmpty)
        {
            int inset = RibbonLayoutEngine.Scale(4, to.Dpi); var crop = Rectangle.Inflate(to.Body, -inset, -inset);
            var clip = Interpolate(from.Body, to.Body); clip.Inflate(-inset, -inset); var position = clip;
            int distance = to.ContentMotion.DeviceSlideDistance(ribbon.AnimationLevel, to.Dpi);
            position.Y -= (int)Math.Round(distance * (1 - p)); var saved = graphics.Save();
            try
            {
                alpha.SetColorMatrix(new ColorMatrix { Matrix33 = 1 }); graphics.SetClip(clip, CombineMode.Intersect);
                foreach (var button in to._bodyScrollButtons)
                {
                    var movingButton = button;
                    movingButton.Offset(position.X - crop.X, position.Y - crop.Y);
                    graphics.ExcludeClip(movingButton);
                }
                graphics.DrawImage(to.Image, new Rectangle(position.Location, crop.Size), crop.X, crop.Y, crop.Width, crop.Height, GraphicsUnit.Pixel, alpha);
            }
            finally { graphics.Restore(saved); }
        }
        if (!ribbon.HasWindowBackdrop) DrawHeaders(graphics, canvas, ribbon, from, to, p, alpha, arrivalsOnly: false);
        if (!ribbon.HasWindowBackdrop && to.ActiveTab is { } activeTab && !to.Indicator.IsEmpty)
        {
            var indicator = from.Indicator.IsEmpty ? Local(At(to.Indicator, to.Bounds)) : Interpolate(from.Indicator, to.Indicator);
            if (!from.Indicator.IsEmpty && ribbon.AnimationLevel == RibbonAnimationLevel.Expressive)
            {
                // Only the marker springs. Keep panel clips/opacity on their
                // bounded curve and prevent a shrinking pill from inverting.
                double spring = p + to.ContentMotion.IndicatorSpringAmount * remaining * Math.Sin(Math.PI * remaining);
                var sprung = Local(Between(At(from.Indicator, from.Bounds), At(to.Indicator, to.Bounds), spring));
                indicator.X = sprung.X;
                indicator.Width = Math.Clamp(sprung.Width, Math.Min(from.Indicator.Width, to.Indicator.Width), Math.Max(from.Indicator.Width, to.Indicator.Width));
            }
            var clip = from.IndicatorClip.IsEmpty ? Local(At(to.IndicatorClip, to.Bounds)) : Interpolate(from.IndicatorClip, to.IndicatorClip);
            var saved = graphics.Save();
            try { graphics.SetClip(clip, CombineMode.Intersect); ribbon.Painter.DrawTabIndicator(context with { Bounds = indicator }, activeTab, true); }
            finally { graphics.Restore(saved); }
        }
        void Draw(RibbonMotionScene scene, RibbonMotionScene other, double opacity)
        {
            if (opacity <= 0 && !((minimize || instantHeaderSelection) && ReferenceEquals(scene, to))) return;
            var matrix = new ColorMatrix { Matrix33 = (float)opacity }; alpha.SetColorMatrix(matrix);
            var origin = Between(from.Bounds, to.Bounds, p).Location;
            void Segment(Rectangle crop, Rectangle destination, Rectangle? clip = null, Rectangle? exclude = null, bool headerBackdrop = false)
            {
                crop = Rectangle.Intersect(new(Point.Empty, scene.Image.Size), crop); if (crop.IsEmpty) return;
                var saved = graphics.Save();
                try
                {
                    if (clip is { } clipping) graphics.SetClip(clipping, CombineMode.Intersect);
                    if (exclude is { } excluded) graphics.ExcludeClip(excluded);
                    if (headerBackdrop && headerTracks.Length > 0)
                        foreach (var tab in scene.Headers.Values) graphics.ExcludeClip(new Rectangle(origin.X + tab.Left - canvas.X, origin.Y + tab.Top - canvas.Y, tab.Width, tab.Height));
                    graphics.DrawImage(scene.Image, new Rectangle(destination.Location, crop.Size), crop.X, crop.Y, crop.Width, crop.Height, GraphicsUnit.Pixel, alpha);
                }
                finally { graphics.Restore(saved); }
            }
            if (!ribbon.HasWindowBackdrop && scene.Header.Top > 0)
            {
                // Solid motion holds the entire real ribbon, including its
                // custom caption. Carry that row too; Header starts below it.
                // QAT glyphs keep their existing independently moving track.
                var caption = new Rectangle(0, 0, scene.Image.Width, scene.Header.Top);
                var destination = new Rectangle(origin.X - canvas.X, origin.Y - canvas.Y, caption.Width, caption.Height);
                Rectangle? qat = scene.Toolbar is null && scene.Placement == RibbonQuickAccessPosition.TitleBar && !scene.Strip.IsEmpty
                    ? new Rectangle(origin.X + scene.Strip.X - canvas.X, origin.Y + scene.Strip.Y - canvas.Y, scene.Strip.Width, scene.Strip.Height) : null;
                Segment(caption, destination, exclude: qat);
            }
            var header = Interpolate(from.Header, to.Header);
            if (!ribbon.HasWindowBackdrop && (!minimize || ReferenceEquals(scene, to)) && (!instantHeaderSelection || ReferenceEquals(scene, to)))
            {
                // The utility chevron reflects committed state immediately;
                // crossfading up/down glyphs would briefly produce an X.
                if (minimize || instantHeaderSelection) alpha.SetColorMatrix(new ColorMatrix { Matrix33 = 1 });
                Segment(scene.Header, new(origin.X + scene.Header.X - canvas.X, origin.Y + scene.Header.Y - canvas.Y, scene.Header.Width, scene.Header.Height), header,
                    scene.Toolbar is null && scene.Placement == RibbonQuickAccessPosition.TabRow ? new Rectangle(origin.X + scene.Qat.X - canvas.X, origin.Y + scene.Qat.Y - canvas.Y, scene.Qat.Width, scene.Qat.Height) : null, headerBackdrop: true);
                if (minimize || instantHeaderSelection) alpha.SetColorMatrix(matrix);
            }
            if (minimize && !scene.Body.IsEmpty)
            {
                int inset = RibbonLayoutEngine.Scale(4, scene.Dpi); var crop = Rectangle.Inflate(scene.Body, -inset, -inset); var clip = Rectangle.Inflate(body, -inset, -inset);
                if (crop.Width > 0 && crop.Height > 0 && clip.Width > 0 && clip.Height > 0)
                {
                    // Reveal/retract the complete body drawing through a moving
                    // edge. Native text and icons stay opaque and natural size.
                    alpha.SetColorMatrix(new ColorMatrix { Matrix33 = 1 }); Segment(crop, new(clip.Location, crop.Size), clip); alpha.SetColorMatrix(matrix);
                }
            }
            else if (!slideTab && !scene.Body.IsEmpty && !other.Body.IsEmpty)
            {
                // Message-only motion keeps the measured groups stationary.
                // Leave the outer body stroke to the animated frame but retain
                // group borders right up to the inside of that stroke.
                int inset = keepGroupRims
                    ? RibbonBodyFrameMetrics.Width(context.Theme.BodyAppearance?.BorderWidth, scene.Dpi)
                    : RibbonLayoutEngine.Scale(4, scene.Dpi);
                var crop = Rectangle.Inflate(scene.Body, -inset, -inset);
                var bodyBounds = Interpolate(from.Body, to.Body);
                var interior = Rectangle.Inflate(bodyBounds, -inset, -inset);
                Segment(crop, interior, interior);
                if (stationaryBody)
                    foreach (var button in scene._bodyScrollButtons)
                    {
                        // The button chrome can extend past the body-content
                        // crop. Copy the missing pixels from the same endpoint.
                        var destination = button;
                        destination.Offset(bodyBounds.X - scene.Body.X, bodyBounds.Y - scene.Body.Y);
                        if (!interior.Contains(destination))
                            Segment(button, destination, exclude: interior);
                    }
            }
            if (!messages && !scene.Messages.IsEmpty && !other.Messages.IsEmpty) Segment(scene.Messages, Interpolate(from.Messages, to.Messages));
            if (scene.Toolbar is null && (!ribbon.HasWindowBackdrop || scene.Placement == RibbonQuickAccessPosition.BelowRibbon) && !scene.Strip.IsEmpty && !other.Strip.IsEmpty) { var strip = Interpolate(from.Strip, to.Strip); Segment(scene.Strip, strip, strip); }
        }
    }
}
