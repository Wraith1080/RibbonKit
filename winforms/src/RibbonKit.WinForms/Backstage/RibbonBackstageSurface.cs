using RibbonKit.WinForms.Layout;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RibbonKit.WinForms;

// A child of an ordinary Form, with one persistent native parent per borrowed page.
// No document Controls are moved, disabled or disposed to produce the overlay.
internal sealed class RibbonBackstageSurface : ContainerControl
{
    private readonly RibbonControl _ribbon;
    private readonly Panel _navigation;
    private readonly Panel _footer;
    private readonly Panel _pages;
    private readonly Panel _pageContent;
    private readonly EntryButton _back;
    private readonly RibbonBackstageOverflow _overflow = new();
    private readonly EntryButton _more;
    private SeparatorControl? _sectionDivider;
    private bool _compactNavigation;
    private readonly Dictionary<RibbonItem, Control> _entries = [];
    private bool _arranging;
    private readonly Dictionary<RibbonBackstagePageItem, PageSlot> _slots = [];
    private RibbonBackstagePageItem? _shownPage;
    private RibbonBackstagePageMotion? _pageMotion;
    internal RibbonBackstagePageMotion? PageMotion => _pageMotion;
    internal bool IsPageAnimating => _pageMotion?.IsRunning == true;
    internal void SettlePageMotion() { var motion = _pageMotion; _pageMotion = null; motion?.Dispose(); }
    internal void ObservePageMotionInput(ref Message message) => _pageMotion?.ObserveInput(ref message);
    private Font? _navigationFont, _navigationFontSource;
    private float _navigationFontMinimum;
    private int _navigationFontDpi;
    private bool _syncing, _tips, _disposing;
    private string _prefix = "";
    private string _fileTip = "";
    private RibbonDrawingHold? _motionOpacity;
    private Control? _motionTarget;
    private RibbonBackdropBuffer? _paintBuffer;
    private RibbonBackdropBuffer? _topFrameBuffer;
    private Rectangle _pageFrameBounds;
    private Rectangle _headerBounds, _navigationCanvas;
    private Size _pageRegionSize;
    private int _pageRegionRadius, _motionClip;
    private bool _layoutRtl, _pageRegionRtl;
    private bool _movingForMotion, _railPaintedForMove;
    internal byte MotionAlpha { get; private set; } = 255;
    private byte PaintMotionAlpha { get; set; } = 255;
    internal object? MotionRailSource;
    internal bool RetainsMotionRail => MotionRailSource is not null;
    internal bool MovingOpeningRail => _movingForMotion && RetainsMotionRail &&
        _ribbon.BackstageOpeningMotion is { IsRunning: true, IsClosing: false };
    // Existing material styles retain their rail/page redirection owners at full
    // opacity. Office2007 is an opaque workspace without changing the host preference.
    private bool MaterialPaint => _ribbon.UsesMaterialBackstage;
    internal bool TransparentNavigation => MaterialPaint && _ribbon.Backstage.NavigationBackgroundOpacity < 1;
    internal RibbonTheme PaintTheme
    {
        get
        {
            var theme = _ribbon.Theme;
            if (_ribbon.TryGetBackstageHeaderJoin(false, out var joined, out _))
                theme = theme with { BackstageAppearance = (theme.BackstageAppearance ?? new()) with { Workspace = (theme.BackstageAppearance?.Workspace ?? new()) with { HeaderBackground = joined } } };
            bool transparentNavigation = TransparentNavigation;
            if (!theme.BackstageNavigationUsesAccent && !transparentNavigation && theme.BackstageNavigationColor.A == 255)
                return theme;
            // Inset material rows keep generic backdrop defaults when no fill
            // was authored. Do not turn derived accent fills into overrides.
            bool derive = theme.BackstageNavigationUsesAccent && (!MaterialPaint || theme.BackstageFullWidthNavigation);
            bool translucentHover = transparentNavigation && theme.BackstageStyle == RibbonBackstageStyle.Office2010;
            return theme with
            {
                BackstageNavigationUsesAccent = false,
                BackstageNavigationHover = translucentHover ? RibbonFillColors.Map(theme.BackstageHoverFill, MaterialHoverInk) :
                    derive ? theme.BackstageHoverFill : theme.BackstageNavigationHover,
                BackstageNavigationSelected = derive ? theme.BackstageSelectedFill : theme.BackstageNavigationSelected,
                BackstageAppearance = translucentHover && theme.BackstageAppearance is { NavigationHoverEdgeColor.A: > 0 } appearance
                    ? appearance with { NavigationHoverEdgeColor = MaterialHoverInk(appearance.NavigationHoverEdgeColor) } : theme.BackstageAppearance,
                BackstageNavigationBackground = Color.FromArgb(transparentNavigation ? (int)Math.Round(255 * _ribbon.Backstage.NavigationBackgroundOpacity) : 255,
                    theme.BackstageNavigationColor),
                BackstageNavigationBackgroundFill = theme.BackstageNavigationBackgroundFill is { } fill
                    ? RibbonFillColors.Map(fill, color => Color.FromArgb(transparentNavigation ? (int)Math.Round(color.A * _ribbon.Backstage.NavigationBackgroundOpacity) : color.A, color)) : null
            };
        }
    }
    private static Color MaterialHoverInk(Color color) => Color.FromArgb(Math.Min(144, (int)color.A), color);
    private Rectangle GradientBounds(Control child, Rectangle bounds)
    {
        var canvas = _ribbon.UsesLunaBackstage && child == _back ? _headerBounds :
            _navigationCanvas.IsEmpty ? ClientRectangle : _navigationCanvas;
        var origin = child.PointToClient(PointToScreen(canvas.Location)); origin.Offset(bounds.Location);
        return new(origin, canvas.Size);
    }
    private Rectangle HeaderBackgroundBounds(Control child, Rectangle bounds)
    {
        if (!_ribbon.TryGetBackstageHeaderJoin(false, out _, out var canvas)) return Rectangle.Empty;
        var origin = child.PointToClient(_ribbon.PointToScreen(canvas.Location)); origin.Offset(bounds.Location);
        if (_ribbon.BackstageOpeningMotion is { } motion) origin.Offset(Left - motion.Origin.X, Top - motion.Origin.Y);
        return new(origin, canvas.Size);
    }
    private void PaintWorkspaceHeader(Graphics graphics, Control child, Rectangle bounds, bool hot = false, bool pressed = false, bool focused = false)
    {
        if (_headerBounds.Width <= 0 || _headerBounds.Height <= 0) return;
        var origin = child.PointToClient(PointToScreen(_headerBounds.Location)); origin.Offset(bounds.Location);
        var orb = _ribbon.UsesLunaBackstage ? Rectangle.Empty : WorkspaceHeaderOrbBounds(child, bounds);
        var canvas = new Rectangle(origin, _headerBounds.Size);
        _ribbon.Painter.DrawBackstageHeader(new(graphics, Rectangle.Intersect(bounds, canvas), PaintTheme, child.Font, DeviceDpi, hot, pressed, focused)
        {
            BackgroundBounds = canvas, BackstageHeaderBackgroundBounds = HeaderBackgroundBounds(child, bounds), Density = _ribbon.Density, RightToLeft = _ribbon.IsRtl,
            BackstageInactive = InactiveBanner,
            BackstageDocumentName = _ribbon.Backstage.DocumentName, BackstageDocumentStatus = _ribbon.Backstage.DocumentStatus,
            ApplicationButtonShape = _ribbon.EffectiveApplicationButtonShape, ApplicationButtonIcon = _ribbon.ApplicationButtonIcon,
            SuppressApplicationButton = _ribbon.BackstageOpeningMotion?.OwnsApplicationButton == true,
            CompositedText = MaterialPaint, WindowBackdrop = MaterialPaint
        }, _ribbon.FileMenu, orb);
        if (_fileTip.Length > 0)
        {
            var text = TextRenderer.MeasureText(graphics, _fileTip, child.Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            var badge = new RibbonTipMetrics(_ribbon.Theme).BackstageFileBadgeBounds(orb, canvas, text, DeviceDpi);
            if (badge.Width > 0 && badge.Height > 0)
                _ribbon.Painter.DrawKeyTip(new(graphics, badge, PaintTheme, child.Font, DeviceDpi) { Density = _ribbon.Density, RightToLeft = _ribbon.IsRtl, CompositedText = MaterialPaint, WindowBackdrop = MaterialPaint }, _fileTip);
        }
    }
    private Rectangle WorkspaceHeaderOrbBounds(Control child, Rectangle bounds)
    {
        var orb = _ribbon.ApplicationButtonBounds;
        if (_ribbon.WindowHost is { AeroFrameSettings.SeparateTabBand: true } host &&
            ReferenceEquals(Parent, host) && _ribbon.HasWindowCaption)
        {
            // The docked ribbon and the Office 2007 pane share the same frame
            // inset. Their HWNDs can move separately during maximize and restore.
            orb.Offset(0, -host.CaptionHeight);
            if (!ReferenceEquals(child, this)) orb.Offset(-child.Left, -child.Top);
        }
        else
        {
            orb = child.RectangleToClient(_ribbon.RectangleToScreen(orb));
            // Retained drawing moves with the pane, so use its settled origin.
            if (_ribbon.BackstageOpeningMotion is { } motion)
                orb.Offset(Left - motion.Origin.X, Top - motion.Origin.Y);
        }
        orb.Offset(bounds.Location);
        return orb;
    }
    private Rectangle DividerShadowBounds(Control child, Rectangle bounds)
    {
        int width = RibbonRenderer.BackstageDividerShadowWidth(_ribbon.Theme, DeviceDpi, NavigationBounds.Width);
        int seam = RibbonRenderer.BackstageSeamHeight(_ribbon.Theme, DeviceDpi, Height);
        var origin = child.PointToClient(PointToScreen(new(_ribbon.IsRtl ? _pageFrameBounds.Right : _pageFrameBounds.Left - width, seam))); origin.Offset(bounds.Location);
        return new(origin, new Size(width, Math.Max(0, Height - seam)));
    }
    private void PaintNavigationPanel(Graphics graphics, Control child)
    {
        var c = new RibbonPaintContext(graphics, child.ClientRectangle, PaintTheme, child.Font, DeviceDpi)
        { RightToLeft = _ribbon.IsRtl, BackgroundBounds = GradientBounds(child, child.ClientRectangle), BackstageDividerShadowBounds = DividerShadowBounds(child, child.ClientRectangle), CompositedText = MaterialPaint };
        _ribbon.Painter.PaintFill(c, c.Theme.BackstageNavigationFill); _ribbon.Painter.PaintBackstageDividerShadow(c);
    }
    private Control MotionTarget => MaterialPaint ? _pages : this;
    internal bool HasMotionDrawing => _motionOpacity is not null && _motionTarget == MotionTarget &&
        MotionTarget.IsHandleCreated && RibbonDrawingHold.HasOpacity(MotionTarget.Handle);
    internal bool HasApplicationOpacity => _motionOpacity is null && RibbonDrawingHold.HasOpacity(MotionTarget.Handle);
    internal RibbonDrawingHold AcquireMotionOpacity(byte alpha)
    {
        var target = MotionTarget;
        if (!ReferenceEquals(_motionTarget, target)) ReleaseMotionOpacity();
        _motionTarget = target;
        _motionOpacity ??= RibbonDrawingHold.Create(target.Handle, alpha, compositeChildren: true);
        _motionOpacity.SetOpacity(alpha);
        return _motionOpacity;
    }
    internal void PrepareBackdrop()
    {
        if (Visible && IsHandleCreated && !HasApplicationOpacity) AcquireMotionOpacity(255).CompositeChildren();
    }
    internal void RepaintBackdrop(bool retainPage = false, bool publishOpacity = true)
    {
        bool railPainted = _railPaintedForMove;
        _railPaintedForMove = false;
        if (retainPage && MaterialPaint)
        {
            // Only the rail/frame changes its drawing during travel. Keep the
            // page's redirected pixels and finish any native exposed-area paint,
            // rather than erasing every application editor on each timer step.
            int rail = Math.Clamp(_pages.Left + _pageRegionRadius, 0, Width);
            int top = Math.Clamp(_pages.Top, 0, Height);
            if (RetainsMotionRail)
            {
                // Seed newly exposed page pixels, then publish its alpha in
                // the same turn as the retained rail. The Aero frame stays live.
                RibbonDrawingHold.UpdatePending(_pages.Handle);
                PublishMotionOpacity();
            }
            if (rail > 0 && !railPainted) Invalidate(new Rectangle(0, 0, rail, Height), true);
            if (top > 0 && rail < Width) Invalidate(new Rectangle(rail, 0, Width - rail, top), true);
            RibbonDrawingHold.UpdatePending(Handle);
            if (!RetainsMotionRail && _motionTarget is { IsDisposed: false, IsHandleCreated: true } target) RibbonDrawingHold.UpdatePending(target.Handle);
        }
        else if (retainPage)
            RibbonDrawingHold.UpdatePending(Handle);
        else
        {
            RibbonDrawingHold.Repaint(Handle);
            // The layered page can have no pending damage after the parent
            // repaint even though its first frame is still empty.
            if (_motionTarget is { IsDisposed: false, IsHandleCreated: true } target && !ReferenceEquals(target, this)) RibbonDrawingHold.Repaint(target.Handle);
        }
        if (publishOpacity) PublishMotionOpacity();
    }
    internal void PublishMotionOpacity() => _motionOpacity?.SetOpacity(PaintMotionAlpha);
    // Publish native opacity after painting the corresponding moved frame.
    internal void SetMotionAlpha(byte alpha, bool blendFromOwner = false)
    {
        MotionAlpha = alpha;
        PaintMotionAlpha = blendFromOwner ? (byte)255 : alpha;
    }
    internal void RestoreMotionOpacity()
    {
        SetMotionAlpha(255);
        if (Visible && IsHandleCreated) RepaintBackdrop(retainPage: true);
        else ReleaseMotionOpacity();
    }
    internal void MoveForMotion(Point location, bool clipFrame = true)
    {
        _railPaintedForMove = false;
        // Solid motion retains the pane's composed pixels. Material already
        // redraws its alpha rail and only needs the page's newly exposed pixels.
        Control movingDrawing = MaterialPaint ? _pages : this;
        bool repaintExposed = Visible && movingDrawing.IsHandleCreated;
        var exposedBefore = repaintExposed ? VisibleMotionBounds(movingDrawing) : Rectangle.Empty;
        _movingForMotion = true;
        try
        {
            // The pane stays a direct child of the form. Clip the part of the
            // live pane that would otherwise slide over the restored Aero rail.
            int clip = 0;
            if (clipFrame && Parent is RibbonForm host)
            {
                var frame = host.FrameContentBounds;
                if (_ribbon.IsRtl && frame.Right < host.ClientSize.Width)
                    clip = Math.Clamp(location.X + Width - frame.Right, 0, Width);
                else if (!_ribbon.IsRtl && frame.Left > 0)
                    clip = Math.Clamp(frame.Left - location.X, 0, Width);
            }
            // When the pane moves left, move before narrowing its region. On
            // the return trip, widen before moving right. Applying the smaller
            // region at the old location exposes an interior strip to DWM.
            if (clip < _motionClip) SetMotionClip(clip);
            Location = location;
            if (clip > _motionClip) SetMotionClip(clip);
        }
        finally { _movingForMotion = false; }
        if (!repaintExposed) return;
        var exposedAfter = VisibleMotionBounds(movingDrawing);
        if (exposedAfter.IsEmpty || exposedBefore.Contains(exposedAfter)) return;
        using var exposed = new Region(exposedAfter);
        exposed.Exclude(exposedBefore);
        movingDrawing.Invalidate(exposed, true);
    }
    protected override void OnLocationChanged(EventArgs e)
    {
        // The layered page moves immediately. Finish the exposed Aero rail
        // before layout and location callbacks can delay the rest of the frame.
        if (MovingOpeningRail && Visible && IsHandleCreated)
        {
            Invalidate(NavigationBounds, true);
            RibbonDrawingHold.UpdatePending(Handle);
            GdiFlush();
            _railPaintedForMove = true;
        }
        base.OnLocationChanged(e);
    }
    [DllImport("gdi32.dll")] private static extern bool GdiFlush();
    private void SetMotionClip(int clip)
    {
        var previous = Region;
        Region = clip > 0 ? new Region(new Rectangle(_ribbon.IsRtl ? 0 : clip, 0, Width - clip, Height)) : null;
        _motionClip = clip;
        previous?.Dispose();
    }
    private Rectangle VisibleMotionBounds(Control drawing)
    {
        if (Parent is not { IsDisposed: false } parent) return Rectangle.Empty;
        var client = parent is RibbonForm host ? host.FrameContentBounds : parent.ClientRectangle;
        var clip = Rectangle.Intersect(parent.RectangleToScreen(client), SystemInformation.VirtualScreen);
        var visible = Rectangle.Intersect(drawing.RectangleToScreen(drawing.ClientRectangle), clip);
        return visible.Width > 0 && visible.Height > 0 ? drawing.RectangleToClient(visible) : Rectangle.Empty;
    }
    protected override void WndProc(ref Message message)
    {
        if (IsCaptionHit(message)) { message.Result = -1; return; }
        if (_movingForMotion && MaterialPaint && message.Msg == 0x46) // WINDOWPOSCHANGING
        {
            var position = Marshal.PtrToStructure<MotionWindowPosition>(message.LParam);
            position.Flags |= 0x0100; // SWP_NOCOPYBITS; retain WinForms' native bounds transaction.
            Marshal.StructureToPtr(position, message.LParam, false);
        }
        base.WndProc(ref message);
    }
    private bool IsCaptionHit(Message message)
    {
        if (message.Msg != 0x84 || CaptionHeight <= 0) return false;
        var point = PointToClient(new(unchecked((short)(long)message.LParam), unchecked((short)((long)message.LParam >> 16))));
        return point.Y >= 0 && point.Y < CaptionHeight;
    }
    private sealed class PagePanel(RibbonBackstageSurface surface) : Panel
    {
        protected override void WndProc(ref Message message)
        {
            if (surface.IsCaptionHit(message)) { message.Result = -1; return; }
            base.WndProc(ref message);
        }
    }
    [StructLayout(LayoutKind.Sequential)] private struct MotionWindowPosition
    { internal nint Window, After; internal int X, Y, Width, Height; internal uint Flags; }
    private void ReleaseMotionOpacity() { _motionOpacity?.Dispose(); _motionOpacity = null; _motionTarget = null; }
    internal Rectangle NavigationBounds => _ribbon.IsRtl
        ? Rectangle.FromLTRB(_pageFrameBounds.Right, 0, ClientSize.Width, ClientSize.Height)
        : new(0, 0, _pageFrameBounds.Left, ClientSize.Height);
    internal Control PageArea => _pages;
    internal Rectangle HeaderBounds => _headerBounds;
    internal bool HasLunaBanner => _ribbon.UsesLunaBackstage;
    private bool InactiveBanner => _ribbon.WindowHost is { CaptionActive: false };
    internal bool ShowsKeyTips => _tips;
    internal int CaptionHeight => _ribbon.HasFullHeightBackstage ? _ribbon.WindowCaptionHeight : 0;
    internal RibbonBackstageSurface(RibbonControl ribbon)
    {
        _ribbon = ribbon;
        _pageContent = new PageViewport(this) { Name = "ribbon.backstage.page", AccessibleRole = AccessibleRole.Pane, TabIndex = 0 };
        _pages = new PagePanel(this) { TabIndex = 3 };
        _pages.Controls.Add(_pageContent);
        _navigation = new NavigationPanel(this) { Name = "ribbon.backstage.navigation", AccessibleRole = AccessibleRole.Grouping, TabIndex = 1 };
        _footer = new NavigationPanel(this) { Name = "ribbon.backstage.footer", AccessibleRole = AccessibleRole.Grouping, TabIndex = 2, Visible = false };
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        AutoScaleMode = AutoScaleMode.None;
        AutoValidate = AutoValidate.EnablePreventFocusChange;
        TabStop = false;
        AccessibleName = RibbonLocalization.GetString("Backstage");
        _back = new(this, null) { Name = "ribbon.backstage.back", Text = RibbonLocalization.GetString("Back"), AccessibleName = RibbonLocalization.GetString("Back"), TabIndex = 0 };
        _more = new(this, _overflow) { Name = "ribbon.backstage.more", Text = _overflow.Text, AccessibleName = _overflow.Text, TabIndex = int.MaxValue, Visible = false };
        _navigation.Controls.Add(_more);
        Controls.AddRange([_back, _navigation, _footer, _pages]);
        _back.Click += (_, _) => _ribbon.IsBackstageOpen = false;
        _more.Click += (_, _) => _ribbon.Popups.Toggle(_overflow, _more, _more.ClientRectangle);
    }
    internal void Synchronize()
    {
        if (_syncing || IsDisposed || _disposing) return;
        _syncing = true;
        try
        {
            _ribbon.Popups.Close(_overflow, true);
            bool hadFocus = ContainsFocus, hadPageFocus = _pages.ContainsFocus;
            bool interrupted = IsPageAnimating || _ribbon.BackstageOpeningMotion?.IsRunning == true;
            bool changedPage = !ReferenceEquals(_shownPage, _ribbon.Backstage.SelectedPage);
            bool animatePage = changedPage && !interrupted && _shownPage is { Content: not null } previous && _ribbon.Backstage.Available(previous);
            SettlePageMotion();
            if (_ribbon.IsBackstageOpen && !ReferenceEquals(_shownPage, _ribbon.Backstage.SelectedPage)) _ribbon.BackstageOpeningMotion?.Dispose();
            Font = _ribbon.Font;
            UpdateNavigationFont();
            BackColor = _ribbon.Theme.BackstageNavigationColor;
            _navigation.BackColor = _ribbon.Theme.BackstageNavigationColor;
            _footer.BackColor = _navigation.BackColor;
            _pages.BackColor = _ribbon.Theme.BackstagePageColor;
            _pageContent.BackColor = _ribbon.Theme.BackstagePageColor;
            AccessibleName = RibbonLocalization.GetString("Backstage");
            _navigation.AccessibleName = _footer.AccessibleName = RibbonLocalization.GetString("BackstageNavigation");
            _more.AccessibleName = _overflow.Text;
            var active = _ribbon.Backstage.SelectedPage;
            _pageContent.AccessibleName = active is { AccessibleName.Length: > 0 } ? active.AccessibleName : active?.Text ?? AccessibleName;
            var returnText = _ribbon.Theme.BackstageStyle == RibbonBackstageStyle.Office2007 ? _ribbon.Theme.BackstageAppearance?.Workspace?.ReturnText ?? RibbonLocalization.GetString("BackToDocument") : RibbonLocalization.GetString("Back");
            _back.Text = returnText;
            _back.AccessibleName = string.IsNullOrEmpty(returnText) ? RibbonLocalization.GetString("Back") : returnText;
            UpdateDocumentDescription();
            if (_motionOpacity is not null && !ReferenceEquals(_motionTarget, MotionTarget)) ReleaseMotionOpacity();
            if (Visible && _ribbon.HasWindowBackdrop && _motionOpacity is null) PrepareBackdrop();
            var items = _ribbon.Backstage.NavigationItems.Where(i => i.Visible && !i.IsDisposed).ToArray();
            foreach (var old in _entries.Keys.Except(items).ToArray()) { _entries[old].Dispose(); _entries.Remove(old); }
            int index = 0;
            foreach (var item in items)
            {
                if (!_entries.TryGetValue(item, out var button))
                {
                    button = item is RibbonMenuSeparatorItem separator ? new SeparatorControl(this, separator) : new EntryButton(this, item);
                    if (button is EntryButton) button.Click += (_, _) => _ribbon.ActivateBackstage(item);
                    _entries.Add(item, button);
                    _navigation.Controls.Add(button);
                }
                button.Name = item.Id;
                button.Text = item.Text;
                button.AccessibleName = string.IsNullOrEmpty(item.AccessibleName) ? item.Text : item.AccessibleName;
                button.AccessibleDescription = ReferenceEquals(item, active)
                    ? (RibbonLocalization.GetString("Selected") + " " + item.AccessibleDescription).TrimEnd()
                    : item.AccessibleDescription;
                button.Enabled = item is not RibbonMenuSeparatorItem && item.EffectiveEnabled;
                button.TabIndex = index++;
            }
            var pages = _ribbon.Backstage.NavigationItems.OfType<RibbonBackstagePageItem>().Where(p => !p.IsDisposed).ToArray();
            foreach (var old in _slots.Keys.Where(p => !pages.Contains(p) || !ReferenceEquals(p.Content, _slots[p].Content)).ToArray())
            { _slots[old].Dispose(); _slots.Remove(old); }
            foreach (var page in pages.Where(p => p.Content is { IsDisposed: false }))
            {
                if (!_slots.TryGetValue(page, out var slot))
                {
                    slot = new(page.Content!);
                    _slots.Add(page, slot);
                    _pageContent.Controls.Add(slot);
                }
            }
            PerformLayout();
            if (animatePage && _shownPage is { } oldPage && _slots.TryGetValue(oldPage, out var departing) &&
                _ribbon.Backstage.SelectedPage is { } selected && _slots.TryGetValue(selected, out var arriving))
                _pageMotion = RibbonBackstagePageMotion.Prepare(_ribbon, arriving, _pageContent, departing);
            if (changedPage && _ribbon.IsBackstageOpen && _ribbon.Backstage.SelectedPage is { } next && _slots.TryGetValue(next, out var nextSlot))
            {
                // Seed the arrival at its full bounds and at alpha one, including
                // any paint exposed when it is raised. Then publish the first frame.
                nextSlot.Visible = true;
                RibbonDrawingHold.UpdatePending(nextSlot.Handle);
                nextSlot.BringToFront();
                RibbonDrawingHold.UpdatePending(nextSlot.Handle);
                _pageMotion?.PublishFirstFrame();
            }
            foreach (var pair in _slots) pair.Value.Visible = ReferenceEquals(pair.Key, _ribbon.Backstage.SelectedPage);
            bool movedFocus = hadFocus && (!ContainsFocus || hadPageFocus && !ReferenceEquals(_shownPage, _ribbon.Backstage.SelectedPage));
            _shownPage = _ribbon.Backstage.SelectedPage;
            if (changedPage && IsHandleCreated && _ribbon.IsBackstageOpen)
            {
                AccessibilityNotifyClients(AccessibleEvents.Reorder, -1);
                if (active is not null && _entries.TryGetValue(active, out var current) && current is EntryButton entry)
                    entry.NotifySelected();
            }
            if (Visible) PerformLayout();
            AssignTips();
            // Selection changes chrome, not authored page pixels. Invalidating
            // every descendant also invalidates native edit/RichEdit windows.
            Invalidate(); _back.Invalidate(); _navigation.Invalidate(true); _footer.Invalidate(true);
            if (movedFocus && _ribbon.IsBackstageOpen) FocusInitial(false);
            _pageMotion?.Start();
        }
        catch { SettlePageMotion(); throw; }
        finally { _syncing = false; }
    }
    private void UpdateNavigationFont()
    {
        var source = _ribbon.Font;
        float minimum = _ribbon.Theme.BackstageNavigationFontSize;
        if (ReferenceEquals(_navigationFontSource, source) && _navigationFontMinimum == minimum && _navigationFontDpi == DeviceDpi) return;
        var font = new Font(source.FontFamily, Math.Max(source.SizeInPoints, minimum * 72 / 96), source.Style,
            GraphicsUnit.Point, source.GdiCharSet, source.GdiVerticalFont);
        var previous = _navigationFont;
        _navigationFont = font; _navigationFontSource = source; _navigationFontMinimum = minimum; _navigationFontDpi = DeviceDpi;
        _navigation.Font = font;
        _footer.Font = font;
        previous?.Dispose();
    }
    internal void DetachContent(Control content)
    {
        SettlePageMotion();
        foreach (var page in _slots.Keys.Where(p => ReferenceEquals(_slots[p].Content, content)).ToArray())
        { _slots[page].Dispose(); _slots.Remove(page); }
    }
    internal bool ValidatePage() => ValidateChildren(ValidationConstraints.Enabled | ValidationConstraints.Visible);
    internal void FocusInitial(bool tips)
    {
        _tips = tips;
        _prefix = "";
        var selected = _ribbon.Backstage.SelectedPage;
        if (selected is not null && _entries.TryGetValue(selected, out var entry) && entry.CanFocus) entry.Focus();
        else if (selected is not null && _overflow.Entries.Contains(selected) && _more.CanFocus) _more.Focus();
        else if (_entries.Values.FirstOrDefault(b => b.CanFocus) is { } first) first.Focus();
        else if (_more.CanFocus) _more.Focus();
        else if (_back.CanFocus) _back.Focus();
        else _pages.SelectNextControl(null, true, true, true, true);
        AssignTips();
    }
    private RibbonPopupSurface? OverflowPopup => _ribbon.Popups.Top is { } popup && ReferenceEquals(popup.OwnerElement, _overflow) ? popup : null;
    internal string? OverflowKeyTipPrefix => _tips && OverflowPopup is not null ? _prefix : null;

    internal void ToggleKeyTips()
    {
        _tips = !_tips;
        _prefix = "";
        if (_tips && _ribbon.BackstageKeepsHeaders && OverflowPopup is null) FocusInitial(true);
        else AssignTips();
    }
    internal void OverflowPopupChanged()
    {
        _prefix = "";
        if (_tips) AssignTips();
    }
    internal void HideKeyTips() { _tips = false; _prefix = ""; AssignTips(); }
    internal void HideKeyTipsIfActive() { if (_tips) HideKeyTips(); }
    private void AssignTips()
    {
        var buttons = NavigationButtons().ToArray();
        var tips = ResolveTips(buttons); int offset = HasFileKeyTip ? 1 : 0;
        var popup = OverflowPopup;
        bool showNavigationTips = _tips && popup is null;
        _fileTip = showNavigationTips && offset == 1 && tips[0].StartsWith(_prefix, StringComparison.Ordinal) ? tips[0] : "";
        for (int i = 0; i < buttons.Length; i++) { buttons[i].Tip = showNavigationTips && tips[i + offset].StartsWith(_prefix, StringComparison.Ordinal) ? tips[i + offset] : ""; buttons[i].Invalidate(); }
        if (_headerBounds.Width > 0 && _headerBounds.Height > 0) { Invalidate(_headerBounds); _back.Invalidate(); }
        popup?.Invalidate();
    }
    private bool HasFileKeyTip => _ribbon.Theme.BackstageStyle == RibbonBackstageStyle.Office2007 && _headerBounds.Width > 0 && _headerBounds.Height > 0
        && _ribbon.HasFileMenu && _ribbon.FileMenu.EffectiveEnabled;
    private string[] ResolveTips(EntryButton[] buttons)
    {
        IEnumerable<(string Text, string Keys)> candidates = buttons.Select(b => (b.Text, b.Item?.KeyTip ?? "B"));
        if (HasFileKeyTip) candidates = new[] { (_ribbon.FileMenu.Text, _ribbon.FileMenu.KeyTip) }.Concat(candidates);
        return KeyTipResolver.Resolve(candidates);
    }
    private IEnumerable<EntryButton> NavigationButtons() => new[] { _back }
        .Concat(_ribbon.Backstage.NavigationItems.Where(i => _entries.ContainsKey(i)).Select(i => _entries[i]).OfType<EntryButton>())
        .Append(_more).Where(b => b.Visible && b.Enabled);
    internal bool ProcessSurfaceKey(Keys keys)
    {
        if (!_ribbon.IsBackstageOpen) return false;
        if (keys == Keys.F10) { ToggleKeyTips(); return true; }
        var popup = OverflowPopup;
        if (popup is not null)
        {
            if (keys == Keys.Escape) { _ribbon.Popups.Close(_overflow, true); return true; }
            if (popup.ProcessPopupKey(keys)) return true;
        }
        if (keys == (Keys.Control | Keys.F1)) return true;
        if (keys == Keys.Escape)
        {
            if (FocusedControl(_ribbon.FindForm()!) is ComboBox { DroppedDown: true } combo) combo.DroppedDown = false;
            else _ribbon.IsBackstageOpen = false;
            return true;
        }
        if (keys is Keys.Tab or (Keys.Tab | Keys.Shift))
        {
            HideKeyTips();
            SelectNextControl(RibbonControl.FocusedControl(this), !keys.HasFlag(Keys.Shift), true, true, true);
            return true;
        }
        if (keys is Keys.F6 or (Keys.F6 | Keys.Shift))
        {
            HideKeyTips();
            if (_ribbon.BackstageKeepsHeaders)
            {
                int region = _ribbon.ContainsFocus ? 0 : _pages.ContainsFocus ? 2 : 1;
                int next = (region + (keys.HasFlag(Keys.Shift) ? 2 : 1)) % 3;
                if (next == 0) _ribbon.FocusElement(_ribbon.FileMenu, enterEditor: false);
                else if (next == 1) FocusInitial(false);
                else if (!_pages.SelectNextControl(null, true, true, true, true)) _ribbon.FocusElement(_ribbon.FileMenu, enterEditor: false);
                return true;
            }
            if (_pages.ContainsFocus || !_pages.SelectNextControl(null, true, true, true, true)) FocusInitial(false);
            return true;
        }
        if (_tips && (keys & (Keys.Control | Keys.Alt)) == 0 && (keys & Keys.KeyCode) is >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9)
        {
            var key = keys & Keys.KeyCode;
            char c = key is >= Keys.A and <= Keys.Z ? (char)('A' + key - Keys.A) : (char)('0' + key - Keys.D0);
            string prefix = _prefix + c;
            if (popup is not null)
            {
                var targets = popup.KeyTipTargets();
                var popupTips = KeyTipResolver.Resolve(targets.Select(t => (t.TipText, t.PreferredKeyTip)));
                int selected = Array.IndexOf(popupTips, prefix);
                if (selected >= 0) _ribbon.Activate(targets[selected], popup);
                else
                {
                    _prefix = popupTips.Any(t => t.StartsWith(prefix, StringComparison.Ordinal)) ? prefix : "";
                    popup.Invalidate();
                }
                return true;
            }
            var buttons = NavigationButtons().ToArray();
            var tips = ResolveTips(buttons); int offset = HasFileKeyTip ? 1 : 0;
            int match = Array.FindIndex(tips, t => t == prefix);
            if (match >= 0)
            {
                var button = offset == 1 && match == 0 ? null : buttons[match - offset];
                if (!ReferenceEquals(button, _more)) HideKeyTips();
                if (button is null) _ribbon.IsBackstageOpen = false;
                else
                {
                    _prefix = "";
                    button.PerformClick();
                }
            }
            else { _prefix = tips.Any(t => t.StartsWith(prefix, StringComparison.Ordinal)) ? prefix : ""; AssignTips(); }
            return true;
        }
        if (keys is Keys.Up or Keys.Down or Keys.Home or Keys.End && (_navigation.ContainsFocus || _footer.ContainsFocus || _back.Focused))
        {
            HideKeyTips();
            var buttons = NavigationButtons().ToArray();
            if (buttons.Length == 0) return true;
            int index = Array.FindIndex(buttons, b => b.Focused);
            index = keys == Keys.Home ? 0 : keys == Keys.End ? buttons.Length - 1 : (index + (keys == Keys.Up ? -1 : 1) + buttons.Length) % buttons.Length;
            buttons[index].Focus();
            return true;
        }
        return false;
    }
    private static Control? FocusedControl(ContainerControl container) => RibbonControl.FocusedControl(container);
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) => ProcessSurfaceKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (keyData == Keys.Enter)
        {
            // Keep the Form's document AcceptButton outside this active surface.
            // Native multiline editors handle their input before dialog-key routing.
            if (RibbonControl.FocusedControl(this) is IButtonControl button) button.PerformClick();
            return true;
        }
        return base.ProcessDialogKey(keyData);
    }
    protected override bool ProcessMnemonic(char charCode) => base.ProcessMnemonic(charCode) || _ribbon.IsBackstageOpen;
    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (_more is null || _arranging) return;
        _arranging = true;
        try
        {
            var layout = RibbonBackstageLayout.Build(ClientSize, _navigation.Font, DeviceDpi, _ribbon.Backstage,
                captionHeight: CaptionHeight, minimumWorkspaceHeaderHeight: MinimumWorkspaceHeaderHeight());
            _headerBounds = layout.Header; _navigationCanvas = layout.NavigationCanvas;
            _back.Bounds = layout.Back;
            _back.Visible = !layout.Back.IsEmpty;
            _pageFrameBounds = layout.Page;
            int border = RibbonBackstageLayout.PageBorderWidth(_ribbon.Painter, _ribbon.Theme, DeviceDpi, layout.Page.Size);
            int radius = RibbonBackstageLayout.PageCornerRadius(_ribbon.Painter, _ribbon.Theme, DeviceDpi, layout.Page.Size);
            _pages.Bounds = layout.PageContentBounds(border);
            _pageContent.Bounds = new(0, Math.Min(CaptionHeight, _pages.Height), _pages.Width, Math.Max(0, _pages.Height - CaptionHeight));
            int padding = layout.PagePadding;
            UpdatePageRegion(Math.Max(0, radius - border - padding));
            ArrangeNavigation(layout);
            foreach (var slot in _slots.Values)
                if (!IsPageAnimating || !ReferenceEquals(_pageMotion!.Target, slot)) slot.Bounds = new(Point.Empty, _pageContent.ClientSize);
        }
        finally { _arranging = false; }
    }
    private void ArrangeNavigation(RibbonBackstageLayout layout)
    {
        bool hadNavigationFocus = _navigation.ContainsFocus || _footer.ContainsFocus || _ribbon.Popups.IsExpanded(_overflow);
        bool tilesChanged = _compactNavigation != layout.CompactNavigation;
        _compactNavigation = layout.CompactNavigation;
        bool directionChanged = _layoutRtl != layout.IsRtl;
        _layoutRtl = layout.IsRtl;
        bool navigationMoved = _navigation.Bounds != layout.Navigation;
        _navigation.Bounds = layout.Navigation;
        _footer.Bounds = layout.Footer;
        _navigation.SuspendLayout(); _footer.SuspendLayout();
        try
        {
            var arrangement = layout.ArrangeNavigation(_ribbon.Backstage);
            var moreBounds = arrangement.MoreBounds;
            if (!moreBounds.IsEmpty) moreBounds.Offset(-_navigation.Left, -_navigation.Top);
            if (!directionChanged && (navigationMoved || _more.Bounds != moreBounds) || !_overflow.Entries.SequenceEqual(arrangement.Overflow))
                _ribbon.Popups.Close(_overflow, false);
            _overflow.Entries = arrangement.Overflow;

            var shown = arrangement.Entries.Select(slot => slot.Item).ToHashSet();
            foreach (var pair in _entries)
                if (!shown.Contains(pair.Key)) pair.Value.Visible = false;
            var backstage = _ribbon.Backstage;
            if (_sectionDivider is not null) _sectionDivider.Visible = shown.Contains(backstage.SectionDivider);
            foreach (var slot in arrangement.Entries)
            {
                if (!_entries.TryGetValue(slot.Item, out var entry))
                {
                    if (!backstage.IsSectionDivider(slot.Item)) continue;
                    entry = _sectionDivider ??= new SeparatorControl(this, backstage.SectionDivider);
                }
                var parent = slot.Footer && !layout.FooterInline ? _footer : _navigation;
                if (!ReferenceEquals(entry.Parent, parent)) parent.Controls.Add(entry);
                var bounds = slot.Bounds; bounds.Offset(-parent.Left, -parent.Top);
                entry.Bounds = bounds;
                entry.Visible = true;
                if (tilesChanged) entry.Invalidate();
            }
            _footer.Visible = layout.Footer.Height > 0;
            _more.Bounds = moreBounds;
            _more.Visible = moreBounds.Width > 0 && moreBounds.Height > 0;
        }
        finally { _navigation.ResumeLayout(false); _footer.ResumeLayout(false); }
        if (hadNavigationFocus && !_navigation.ContainsFocus && !_footer.ContainsFocus && !_ribbon.Popups.IsExpanded(_overflow) && Visible)
            FocusInitial(_tips);
        else if (_tips) AssignTips();
    }
    private int MinimumWorkspaceHeaderHeight()
    {
        if (_ribbon.Theme.BackstageStyle != RibbonBackstageStyle.Office2007) return 0;
        int ribbonTop = IsHandleCreated && _ribbon.IsHandleCreated
            ? PointToClient(_ribbon.PointToScreen(Point.Empty)).Y
            : -_ribbon.WindowCaptionHeight;
        return RibbonBackstageWorkspaceGeometry.MinimumHeaderHeight(_ribbon, DeviceDpi, ribbonTop, Height);
    }
    internal void UpdateDocumentContext()
    {
        UpdateDocumentDescription();
        Invalidate(_headerBounds, true);
    }
    private void UpdateDocumentDescription()
    {
        var backstage = _ribbon.Backstage;
        AccessibleDescription = _ribbon.Theme.BackstageStyle == RibbonBackstageStyle.Office2007 && backstage.HasDocumentContext
            ? string.Join(Environment.NewLine, new[] { backstage.DocumentName, backstage.DocumentStatus }.Where(text => text.Length > 0))
            : null;
    }
    private void UpdatePageRegion(int radius)
    {
        var size = _pages.ClientSize;
        radius = Math.Clamp(radius, 0, Math.Max(0, Math.Min(size.Width, size.Height) / 2));
        bool rtl = _ribbon.IsRtl;
        if (size == _pageRegionSize && radius == _pageRegionRadius && rtl == _pageRegionRtl) return;
        Region? next = null;
        if (radius > 0)
        {
            next = RoundedPainter.CreateOpaqueRegion(new(size.Width + radius, size.Height + radius), radius);
            if (rtl) next.Translate(-radius, 0);
            next.Intersect(new Rectangle(Point.Empty, size)); // Clip the top corner alongside the rail.
        }
        var previous = _pages.Region; _pages.Region = next; previous?.Dispose();
        _pageRegionSize = size; _pageRegionRadius = radius; _pageRegionRtl = rtl;
    }
    protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); Synchronize(); }
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (_back is null || _ribbon.Theme.BackstageStyle != RibbonBackstageStyle.Office2007) return;
        // The header label, page frame and navigation gradient depend on the
        // whole viewport. Win32 can preserve stale pixels in the old bounds.
        Invalidate();
        _navigation.Invalidate(true);
        _footer.Invalidate(true);
        _back.Invalidate();
    }
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) { _ribbon.Popups.Close(_overflow, false); SettlePageMotion(); ReleaseMotionOpacity(); }
        // Without opening motion, native page controls still need an opaque
        // target over material. Office 2007 uses the whole workspace for it.
        else if (_ribbon.HasWindowBackdrop && _motionOpacity is null) PrepareBackdrop();
    }
    protected override void OnHandleDestroyed(EventArgs e) { SettlePageMotion(); ReleaseMotionOpacity(); base.OnHandleDestroyed(e); }
    protected override void OnPaintBackground(PaintEventArgs e) { if (!MaterialPaint) base.OnPaintBackground(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        void Paint(Graphics graphics)
        {
            var joinedCanvas = HeaderBackgroundBounds(this, ClientRectangle);
            _ribbon.Painter.DrawBackstageBackground(new(graphics, ClientRectangle, PaintTheme, Font, DeviceDpi) { Density = _ribbon.Density, RightToLeft = _ribbon.IsRtl,
                BackstageWorkspaceHeaderHeight = _headerBounds.Height, BackstageDocumentName = _ribbon.Backstage.DocumentName,
                BackstageHasBottomRail = _ribbon.WindowHost?.HasRestoredLunaRails == true, BackstageInactive = InactiveBanner,
                BackstageDocumentStatus = _ribbon.Backstage.DocumentStatus,
                BackstageHeaderBackgroundBounds = joinedCanvas, CompositedText = MaterialPaint, WindowBackdrop = MaterialPaint }, NavigationBounds.Width);
            if (!_headerBounds.IsEmpty) PaintWorkspaceHeader(graphics, this, ClientRectangle);
            if (!joinedCanvas.IsEmpty && _ribbon.WindowHost is { AeroFrameSettings.SeparateTabBand: true } host)
                host.PaintAeroClientSeparator(graphics, new(0, joinedCanvas.Bottom, Width, 1), material: false);
        }
        if (MaterialPaint)
        {
            // The native page owns its pixels and opacity. Only redirect the
            // uncovered rail/corner and top frame, not a window-sized white page.
            int rail = Math.Clamp(_pages.Left + _pageRegionRadius, 0, Width);
            int top = Math.Clamp(_pages.Top, 0, Height);
            if (rail > 0) (_paintBuffer ??= new()).Paint(e.Graphics, new(rail, Height), Height, Color.Transparent, Paint, opacity: PaintMotionAlpha, retainedSource: MotionRailSource);
            if (top > 0 && rail < Width)
                (_topFrameBuffer ??= new()).Paint(e.Graphics, new(Width - rail, top), top, Color.Transparent, Paint, opacity: PaintMotionAlpha, origin: new(rail, 0), retainedSource: MotionRailSource);
        }
        else
        {
            _paintBuffer?.Dispose(); _paintBuffer = null; _topFrameBuffer?.Dispose(); _topFrameBuffer = null;
            Paint(e.Graphics);
        }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _back.Visible || !_headerBounds.Contains(e.Location)) return;
        var file = RectangleToClient(_ribbon.RectangleToScreen(_ribbon.ApplicationButtonBounds));
        bool hit = _ribbon.EffectiveApplicationButtonShape == RibbonApplicationButtonShape.Orb
            ? RibbonApplicationButtonMetrics.Contains(file, e.Location) : file.Contains(e.Location);
        if (hit) _ribbon.IsBackstageOpen = false;
    }
    private sealed class NavigationPanel : Panel
    {
        private readonly RibbonBackstageSurface _surface;
        internal NavigationPanel(RibbonBackstageSurface surface)
        {
            _surface = surface;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        private RibbonBackdropBuffer? _buffer;
        protected override void OnPaintBackground(PaintEventArgs e)
        { if (!_surface.MaterialPaint && _surface.PaintTheme.BackstageNavigationBackgroundFill is null && RibbonRenderer.BackstageDividerShadowWidth(_surface._ribbon.Theme, DeviceDpi, Width) == 0) base.OnPaintBackground(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (!_surface.MaterialPaint)
            {
                _buffer?.Dispose(); _buffer = null; base.OnPaint(e);
                if (_surface.PaintTheme.BackstageNavigationBackgroundFill is not null || RibbonRenderer.BackstageDividerShadowWidth(_surface._ribbon.Theme, DeviceDpi, Width) > 0) _surface.PaintNavigationPanel(e.Graphics, this);
                return;
            }
            (_buffer ??= new()).Paint(e.Graphics, Size, Height, Color.Transparent, graphics =>
                { _surface.PaintNavigationPanel(graphics, this); }, opacity: _surface.PaintMotionAlpha, retainedSource: _surface.MotionRailSource);
        }
        protected override void Dispose(bool disposing) { if (disposing) _buffer?.Dispose(); base.Dispose(disposing); }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing && !_disposing)
        {
            _disposing = true;
            _ribbon.Popups.Close(_overflow, false);
            _overflow.Dispose();
            SettlePageMotion();
            ReleaseMotionOpacity();
            _paintBuffer?.Dispose(); _paintBuffer = null; _topFrameBuffer?.Dispose(); _topFrameBuffer = null;
            foreach (var slot in _slots.Values) slot.Detach();
            _ribbon.BackstageSurfaceDisposed(this);
        }
        base.Dispose(disposing);
        if (disposing) { _navigationFont?.Dispose(); _navigationFont = null; _navigationFontSource = null; }
    }
    private sealed class PageViewport(RibbonBackstageSurface owner) : Panel
    {
        internal void PreserveFinalFrame(PageSlot slot)
        {
            // Removing WS_EX_LAYERED exposes the page area immediately, even
            // when its live children are still painting. Seed that area from
            // the finished layer, including native fields, before releasing it.
            // Solid redirects the whole pane. Material redirects just the page area.
            if (!owner.HasMotionDrawing || slot.Bounds != ClientRectangle ||
                owner.FindForm() is not { WindowState: not FormWindowState.Minimized }) return;

            const uint dcxCache = 0x0002; // Include child pixels in both redirected client DCs.
            const uint srcCopy = 0x00CC0020;
            nint source = GetDCEx(slot.Handle, 0, dcxCache);
            if (source == 0) return;
            nint destination = GetDCEx(Handle, 0, dcxCache);
            try
            {
                // The normal live repaint still runs if a DC or the copy fails.
                if (destination != 0) BitBlt(destination, 0, 0, Width, Height, source, 0, 0, srcCopy);
            }
            finally
            {
                if (destination != 0) ReleaseDC(Handle, destination);
                ReleaseDC(slot.Handle, source);
            }
        }
        [DllImport("user32.dll")] private static extern nint GetDCEx(nint window, nint region, uint flags);
        [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint dc);
        [DllImport("gdi32.dll")] private static extern bool BitBlt(nint destination, int x, int y, int width, int height, nint source, int sourceX, int sourceY, uint operation);

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (owner._pageMotion is not { IsRunning: true, RetainsViewport: true } slide)
            {
                base.OnPaintBackground(e);
                return;
            }

            // Windows can present the viewport before its layered child. Only
            // clear the exposed strip below the opaque page during the slide.
            var covered = slide.Target.Bounds;
            if (covered.Contains(e.ClipRectangle)) return;
            var state = e.Graphics.Save();
            try
            {
                e.Graphics.ExcludeClip(covered);
                base.OnPaintBackground(e);
            }
            finally { e.Graphics.Restore(state); }
        }
    }
    internal sealed class PageSlot : Panel
    {
        internal Control Content { get; }
        private readonly DockStyle _dock;
        private readonly Rectangle _bounds;
        private readonly bool _visible;
        private bool _moving;
        private RibbonDrawingHold? _pageOpacity;
        internal byte PageOpacity { get; private set; } = 255;
        internal bool HasApplicationOpacity => _pageOpacity is null && RibbonDrawingHold.HasOpacity(Handle);
        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                // Compose this native page subtree atomically, including edit
                // HWNDs. WinForms' managed double buffering cannot cover them.
                parameters.ExStyle |= 0x02000000; // WS_EX_COMPOSITED, scoped to the library-owned slot.
                return parameters;
            }
        }
        internal void AcquirePageOpacity(byte alpha)
        {
            _pageOpacity ??= RibbonDrawingHold.Create(Handle, alpha, compositeChildren: true);
            SetPageOpacity(alpha);
        }
        internal void SetPageOpacity(byte alpha) { _pageOpacity?.SetOpacity(alpha); PageOpacity = _pageOpacity is null ? (byte)255 : alpha; }
        internal void RestorePageOpacity()
        {
            // Return the finished slot to ordinary child painting. Keeping a
            // layered child under the Backstage drawing can leave its editors'
            // pixels stale and lose the page when the owner is minimized.
            var opacity = _pageOpacity;
            if (opacity is not null && PageOpacity == 255 && Visible && IsHandleCreated && Parent is PageViewport viewport)
                viewport.PreserveFinalFrame(this);
            _pageOpacity = null;
            PageOpacity = 255;
            opacity?.ReleaseWithoutErase();
        }
        private void ReleasePageOpacity() { _pageOpacity?.Dispose(); _pageOpacity = null; PageOpacity = 255; }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (!Visible) ReleasePageOpacity(); }
        protected override void OnHandleDestroyed(EventArgs e) { ReleasePageOpacity(); base.OnHandleDestroyed(e); }
        internal void MoveForMotion(Point location)
        {
            bool repaintExposed = Visible && IsHandleCreated;
            using var before = repaintExposed ? VisibleClientRegion() : null;
            _moving = true;
            try { Location = location; }
            finally { _moving = false; }
            if (!repaintExposed || !Visible) return;
            using var after = VisibleClientRegion();
            // The redirected page initially paints only its unclipped rows.
            // Sliding down exposes rows above that cached drawing; update just
            // those pixels before publishing the next frame, including the
            // curved viewport edge and native children within the exposed area.
            if (before is not null) after.Exclude(before);
            Invalidate(after, true);
        }
        private Region VisibleClientRegion()
        {
            if (Parent is null) return new Region(Rectangle.Empty);
            var region = new Region(ClientRectangle);
            int x = -Left, y = -Top;
            // The content viewport is rectangular; the page frame above it
            // owns the rounded clip. Include both, in slot coordinates, so a
            // slide repaints pixels newly exposed along that curved edge too.
            for (Control? ancestor = Parent; ancestor is not null; ancestor = ancestor.Parent)
            {
                using var clip = ancestor.Region?.Clone() ?? new Region(ancestor.ClientRectangle);
                clip.Translate(x, y); region.Intersect(clip);
                x -= ancestor.Left; y -= ancestor.Top;
            }
            return region;
        }
        protected override void WndProc(ref Message message)
        {
            if (_moving && message.Msg == 0x46)
            {
                var position = Marshal.PtrToStructure<MotionWindowPosition>(message.LParam);
                position.Flags |= 0x0100; // SWP_NOCOPYBITS; repaint exposed native strips.
                Marshal.StructureToPtr(position, message.LParam, false);
            }
            base.WndProc(ref message);
        }
        internal PageSlot(Control content)
        {
            Visible = false;
            Content = content;
            _dock = content.Dock; _bounds = content.Bounds; _visible = content.Visible;
            // Preserve an already established binding context when taking a native parent.
            if (content.BindingContext is { } context) content.BindingContext = context;
            Controls.Add(content);
            content.Dock = DockStyle.Fill;
            content.Visible = true;
            TabStop = false;
        }
        internal void Detach()
        {
            if (!ReferenceEquals(Content.Parent, this)) return;
            Controls.Remove(Content);
            if (!Content.IsDisposed) { Content.Dock = _dock; Content.Bounds = _bounds; Content.Visible = _visible; }
        }
        protected override void Dispose(bool disposing) { if (disposing) { Visible = false; ReleasePageOpacity(); Detach(); } base.Dispose(disposing); }
    }
    private sealed class SeparatorControl : Control
    {
        private readonly RibbonBackstageSurface _surface;
        private readonly RibbonMenuSeparatorItem _item;
        private RibbonBackdropBuffer? _buffer;
        internal SeparatorControl(RibbonBackstageSurface surface, RibbonMenuSeparatorItem item)
        {
            _surface = surface; _item = item; TabStop = false; Enabled = false; AccessibleRole = AccessibleRole.Separator;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.Selectable, false);
        }
        protected override void OnPaintBackground(PaintEventArgs e) { if (!_surface.MaterialPaint) base.OnPaintBackground(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            void Paint(Graphics graphics) => _surface._ribbon.Painter.DrawBackstageEntry(new(graphics, ClientRectangle, _surface.PaintTheme, Font, DeviceDpi)
                { BackgroundBounds = _surface.GradientBounds(this, ClientRectangle), BackstageDividerShadowBounds = _surface.DividerShadowBounds(this, ClientRectangle), Density = _surface._ribbon.Density, RightToLeft = _surface._ribbon.IsRtl, CompositedText = _surface.MaterialPaint, WindowBackdrop = _surface.MaterialPaint }, _item, false);
            if (_surface.MaterialPaint) (_buffer ??= new()).Paint(e.Graphics, Size, Height, Color.Transparent, Paint, opacity: _surface.PaintMotionAlpha, retainedSource: _surface.MotionRailSource);
            else { _buffer?.Dispose(); _buffer = null; Paint(e.Graphics); }
        }
        protected override void Dispose(bool disposing) { if (disposing) _buffer?.Dispose(); base.Dispose(disposing); }
    }
    private sealed class EntryButton : Button
    {
        private readonly RibbonBackstageSurface _surface;
        internal RibbonItem? Item { get; }
        internal string Tip = "";
        private bool _hot, _pressed;
        private RibbonBackdropBuffer? _buffer;
        internal void NotifySelected()
        {
            if (IsHandleCreated && Visible) AccessibilityNotifyClients(AccessibleEvents.Selection, -1);
        }
        internal EntryButton(RibbonBackstageSurface surface, RibbonItem? item)
        {
            _surface = surface; Item = item;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            CausesValidation = false;
            FlatStyle = FlatStyle.Flat;
        }
        protected override void OnMouseEnter(EventArgs e) { _hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _surface.HideKeyTips(); _pressed = e.Button == MouseButtons.Left; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            // Button repaints synchronously before dispatching Click. Keep the
            // pressed visual through that paint so a page click can select its row.
            try { base.OnMouseUp(e); }
            finally
            {
                if (_pressed)
                {
                    _pressed = false;
                    Invalidate();
                }
            }
        }
        protected override void OnMouseCaptureChanged(EventArgs e) { _pressed = false; Invalidate(); base.OnMouseCaptureChanged(e); }
        protected override void OnPaintBackground(PaintEventArgs e) { if (!_surface.MaterialPaint) base.OnPaintBackground(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (_surface.MaterialPaint) (_buffer ??= new()).Paint(e.Graphics, Size, Height, Color.Transparent, PaintEntry, opacity: _surface.PaintMotionAlpha, retainedSource: _surface.MotionRailSource);
            else { _buffer?.Dispose(); _buffer = null; PaintEntry(e.Graphics); }
        }
        internal void PaintAt(Graphics graphics, Point origin)
        {
            // Native theme text draws in HDC coordinates, so provide absolute
            // bounds instead of relying on a GDI+ translation reaching GDI.
            PaintEntry(graphics, new Rectangle(origin, Size));
        }
        private void PaintEntry(Graphics graphics) => PaintEntry(graphics, ClientRectangle);
        private void PaintEntry(Graphics graphics, Rectangle bounds)
        {
            var ribbon = _surface._ribbon;
            bool pressed = _pressed || Item is RibbonBackstageOverflow overflow && ribbon.Popups.IsExpanded(overflow);
            var context = new RibbonPaintContext(graphics, bounds, _surface.PaintTheme, Font, DeviceDpi, _hot, pressed, Focused && ribbon.KeyboardFocusCues) { BackgroundBounds = _surface.GradientBounds(this, bounds), BackstageDividerShadowBounds = _surface.DividerShadowBounds(this, bounds), Density = ribbon.Density, RightToLeft = ribbon.IsRtl, CompositedText = _surface.MaterialPaint, WindowBackdrop = _surface.MaterialPaint, BackstageCompactNavigation = _surface._compactNavigation };
            if (Item is null && ribbon.Theme.BackstageStyle == RibbonBackstageStyle.Office2007)
                _surface.PaintWorkspaceHeader(graphics, this, bounds, _hot, _pressed, Focused && ribbon.KeyboardFocusCues);
            else ribbon.Painter.DrawBackstageEntry(context with { BackstageInactive = _surface.InactiveBanner }, Item, ReferenceEquals(Item, ribbon.Backstage.SelectedPage) && Item is not null);
            if (Tip.Length > 0)
            {
                var text = TextRenderer.MeasureText(graphics, Tip, Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                var badge = new RibbonTipMetrics(ribbon.Theme).BackstageBadgeBounds(bounds, text, DeviceDpi);
                ribbon.Painter.DrawKeyTip(context with { Bounds = badge }, Tip);
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) _buffer?.Dispose(); base.Dispose(disposing); }
    }
}

internal sealed class RibbonBackstageOverflow : RibbonButtonItem
{
    internal RibbonBackstageOverflow() { DefaultTextKey = "More"; KeyTip = "M"; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal IReadOnlyList<RibbonItem> Entries { get; set; } = [];
}
