using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

internal sealed class RibbonPopupManager : IDisposable
{
    private sealed record Session(RibbonElement Owner, RibbonDropDownItem? MenuSource, Control Opener, Rectangle Anchor,
        RibbonPopupWindow Window, RibbonPopupSurface Surface, Point? ContextPoint, bool Submenu);
    private readonly RibbonControl _ribbon;
    private readonly List<Session> _sessions = [];
    private Form? _form;
    private bool _activationCheckPending;
    // STA fixtures can model a foreground transition without taking desktop focus.
    internal nint? ForegroundWindowOverride;
    private RibbonDropDownItem? _preparingMenu;
    private RibbonTabPopupDismissal? _dismissal;
    // Opening handlers may construct descendants without dismissing the parent
    // overflow. Changes to the source or its opener still close stale sessions.
    internal bool IsPreparingContent(RibbonElement? element, bool includeOwner = false)
    {
        if (_preparingMenu is null || element is null) return false;
        if (!includeOwner) element = element.Parent as RibbonElement;
        for (; element is not null; element = element.Parent as RibbonElement)
            if (ReferenceEquals(element, _preparingMenu)) return true;
        return false;
    }
    internal RibbonPopupManager(RibbonControl ribbon) => _ribbon = ribbon;
    internal bool HasOpen => _sessions.Count > 0;
    internal bool IsAnimating => _dismissal?.IsRunning == true || _sessions.Any(s => s.Window.OpeningMotion?.IsRunning == true);
    internal bool HasScrollingBody => _sessions.Any(s => s.Surface.IsBodyScrolling);
    internal void CancelBodyScroll() { foreach (var session in _sessions) session.Surface.CancelBodyScroll(); }
    internal bool IsOpening(RibbonPopupSurface surface) => _sessions.Any(s => ReferenceEquals(s.Surface, surface) && s.Window.OpeningMotion?.IsRunning == true);
    internal void SettleMotion() { _dismissal?.Dispose(); _dismissal = null; foreach (var session in _sessions.ToArray()) session.Window.SettleMotion(); }
    internal void ObserveMotionInput(ref Message message)
    {
        if (!IsAnimating) return;
        if (message.Msg is 0x100 or 0x104 or 0x201 or 0x204 or 0x207 or 0x20A or 0x20E or 0x240 or 0x246) { _dismissal?.Dispose(); _dismissal = null; }
        var control = Control.FromChildHandle(message.HWnd);
        bool within = control is not null && _sessions.Any(s => ReferenceEquals(s.Window, control) || s.Window.Contains(control));
        if (message.Msg == 0x200)
        {
            if (within && _sessions.Any(s => s.Window.OpeningMotion is { IsRunning: true, PointerMoved: true })) SettleMotion();
        }
        else if (message.Msg is 0x100 or 0x104 or 0x201 or 0x204 or 0x207 or 0x20A or 0x20E or 0x240 or 0x246)
        {
            if (within || control?.FindForm() == _ribbon.FindForm()) SettleMotion();
        }
    }
    internal bool ContainsFocus => _sessions.Any(s => s.Window.ContainsFocus);
    internal bool OwnsWindow(nint handle) => _sessions.Any(s => s.Window.IsHandleCreated && s.Window.Handle == handle);
    internal bool HasActiveOwner
    {
        get { nint active = ForegroundWindowOverride ?? GetForegroundWindow(); return _ribbon.FindForm() is { IsHandleCreated: true } form && active == form.Handle || OwnsWindow(active) || _ribbon.Editors.OwnsWindow(active); }
    }
    internal void PrepareChoice(Control opener)
    {
        int parent = _sessions.FindIndex(s => ReferenceEquals(s.Surface, opener));
        while (_sessions.Count > parent + 1) CloseTop(false);
    }
    internal RibbonPopupSurface? Top => _sessions.LastOrDefault()?.Surface;
    internal IEnumerable<RibbonPopupSurface> Surfaces => _sessions.Select(s => s.Surface);
    internal nint WindowAbove(Control row)
    {
        int parent = _sessions.FindIndex(s => ReferenceEquals(s.Surface, row));
        return _sessions.Skip(parent + 1).FirstOrDefault()?.Window.Handle ?? 0;
    }
    internal bool IsQuickAccessContext(Control surface)
    {
        while (surface is RibbonPopupSurface popup && _sessions.FirstOrDefault(s => ReferenceEquals(s.Surface, popup)) is { } session)
        {
            if (ReferenceEquals(session.Owner, _ribbon.QuickAccessOverflow) || _ribbon.QuickAccessItems.Contains(session.Owner)) return true;
            surface = session.Opener;
        }
        return false;
    }
    internal bool BorrowsGroup(RibbonGroup group) => _sessions.Any(s => ReferenceEquals(s.Surface.GroupSource, group));
    internal bool IsExpanded(RibbonElement element) => _sessions.Any(s => ReferenceEquals(s.Surface.ApplicationPane, element) || ReferenceEquals(s.Owner, element) || element is RibbonGroup group && ReferenceEquals(s.Surface.GroupSource, group));
    internal bool IsMenuExpanded(RibbonDropDownItem source) => _sessions.Any(s => ReferenceEquals(s.MenuSource, source) || ReferenceEquals(s.Surface.ApplicationPane, source));
    internal void Toggle(RibbonElement owner, Control opener, Rectangle anchor, Point? contextPoint = null)
    {
        _ribbon.SettleMotion();
        if (_ribbon.LayoutMode == RibbonLayoutMode.Simplified && owner is RibbonGroup or RibbonQuickAccessGroupReference && _ribbon.CanAnimateGroups && !_ribbon.GroupMotion.Changing)
        { _ribbon.AnimateGroupChange(() => Toggle(owner, opener, anchor, contextPoint)); return; }
        _ribbon.ScreenTips.Cancel();
        bool backstageOverflow = owner is RibbonBackstageOverflow;
        if (_ribbon.IsInDesignMode || _ribbon.IsBackstageOpen != backstageOverflow)
            return;
        if (ReferenceEquals(owner, _ribbon.FileMenu) && _ribbon.FileMenu.Content is null && (!_ribbon.ApplicationMenu.Visible || !_ribbon.ApplicationMenu.EffectiveEnabled)) return;
        if (IsExpanded(owner))
        {
            if (_sessions.FirstOrDefault(s => ReferenceEquals(s.Owner, owner)) is not { } existing || existing.Surface.ValidateApplicationContent()) Close(owner, true);
            return;
        }
        var menuSource = owner is RibbonQuickAccessDropDownReference reference ? reference.Source : owner as RibbonDropDownItem;
        if (menuSource is not null) menuSource = _ribbon.CommandCatalog.Structure.Source(menuSource) as RibbonDropDownItem;
        var groupSource = owner is RibbonQuickAccessGroupReference groupReference ? groupReference.Source : owner as RibbonGroup;
        if (!CurrentProjection(owner, menuSource, groupSource)) return;
        if (menuSource is RibbonGalleryItem openingGallery) openingGallery.CancelPreview();
        // The same source menu has one live presentation, including its editors.
        if (menuSource is not null && _sessions.FirstOrDefault(s => ReferenceEquals(s.MenuSource, menuSource)) is { } previous)
            Close(previous.Owner, false);
        if (groupSource is not null && _sessions.FirstOrDefault(s => ReferenceEquals(s.Surface.GroupSource, groupSource)) is { } previousGroup)
            Close(previousGroup.Owner, false);
        if (menuSource is not null)
        {
            var priorPreparation = _preparingMenu; _preparingMenu = menuSource;
            bool allowed;
            try { allowed = menuSource.CanOpen(); }
            finally { _preparingMenu = priorPreparation; }
            if (!allowed) return;
        }
        if (!CurrentProjection(owner, menuSource, groupSource)) return;
        // Opening callbacks may remove/hide an owner or destroy its current
        // presentation. Revalidate before creating another popup session.
        if (opener.IsDisposed || !opener.Visible || (!_ribbon.Visible && !_ribbon.PopupOnly) || _ribbon.IsDisposed || !owner.EffectiveEnabled || !owner.Visible)
            return;
        var currentTargets = opener is RibbonPopupSurface popup ? popup.Targets : _ribbon.Snapshot.Targets;
        if (contextPoint is null && !_ribbon.PopupOnly && !backstageOverflow && !currentTargets.Any(t => ReferenceEquals(t.Element, owner) && !t.VisibleBounds.IsEmpty))
            return;
        if (contextPoint is null && !_ribbon.PopupOnly && !backstageOverflow)
            anchor = currentTargets.Where(t => ReferenceEquals(t.Element, owner)).Select(t => t.VisibleBounds).Where(r => !r.IsEmpty)
                .Aggregate(Rectangle.Empty, (a, b) => a.IsEmpty ? b : Rectangle.Union(a, b));
        if (ReferenceEquals(opener, _ribbon))
            CloseAll(false);
        else
        {
            int parent = _sessions.FindIndex(s => ReferenceEquals(s.Surface, opener));
            while (_sessions.Count > parent + 1)
                CloseTop(false);
        }
        if (opener.IsDisposed || !opener.Visible || owner.IsDisposed || !owner.EffectiveEnabled || !owner.Visible
            || !CurrentProjection(owner, menuSource, groupSource)) return;
        if (_form is null)
        {
            _form = _ribbon.FindForm();
            if (_form is not null)
            {
                _form.Deactivate += OnDeactivate;
                _form.LocationChanged += OnMove;
                _form.ResizeBegin += OnMove;
            }
        }
        var screenAnchor = contextPoint is { } context ? new Rectangle(context, Size.Empty) : opener.RectangleToScreen(anchor);
        int S(int n) => RibbonLayoutEngine.Scale(n, _ribbon.DeviceDpi);
        var placementAnchor = owner is RibbonTab
            ? opener.RectangleToScreen(new Rectangle(S(_ribbon.LayoutTheme.BodyMargin.Left), _ribbon.WindowCaptionHeight + S(_ribbon.LayoutTheme.TabHeight + _ribbon.LayoutTheme.BodyMargin.Top),
                Math.Max(1, opener.ClientSize.Width - S(_ribbon.LayoutTheme.BodyMargin.Left) - S(_ribbon.LayoutTheme.BodyMargin.Right)), 0)) : screenAnchor;
        var work = Screen.FromRectangle(placementAnchor).WorkingArea;
        bool orbMenu = ReferenceEquals(owner, _ribbon.FileMenu) && menuSource?.Content is null && _ribbon.EffectiveApplicationButtonShape == RibbonApplicationButtonShape.Orb;
        var applicationComposition = default(RibbonApplicationMenuComposition);
        Point applicationOrigin = default;
        int applicationTopBand = 0;
        bool applicationAbove = false;
        var applicationWork = work;
        if (orbMenu)
        {
            var appearance = _ribbon.Theme.ApplicationButtonAppearance ?? RibbonApplicationButtonAppearanceSettings.Default;
            int workInset = Math.Clamp(S(_ribbon.Theme.ApplicationMenuWorkAreaInset ?? 8), 0, Math.Max(0, (Math.Min(work.Width, work.Height) - 1) / 2));
            applicationWork.Inflate(-workInset, -workInset);
            applicationOrigin = new(Math.Clamp(_ribbon.IsRtl ? screenAnchor.Right - S(appearance.MenuOffset.X) : screenAnchor.Left + S(appearance.MenuOffset.X), applicationWork.Left, applicationWork.Right - 1), Math.Clamp(screenAnchor.Top + S(appearance.MenuOffset.Y), applicationWork.Top, applicationWork.Bottom - 1));
            int shadow = RibbonApplicationButtonMetrics.ShadowPadding(appearance, _ribbon.DeviceDpi);
            var visual = Rectangle.Inflate(screenAnchor, shadow, shadow);
            applicationComposition = new(visual, _ribbon.HasWindowCaption ? _ribbon.RectangleToScreen(new(0, 0, _ribbon.Width, _ribbon.WindowCaptionHeight)) : Rectangle.Empty);
            // Keep the full top frame below the caption exclusion. The Orb still
            // overlaps it; the clearance shrinks by the same amount, retaining
            // the content's screen position when the Orb determines that clearance.
            applicationOrigin = applicationComposition.BelowCaptionOrigin(applicationOrigin, applicationWork);
            int minimumBand = Math.Max(S(appearance.MenuTopBandHeight), RibbonApplicationMenuMetrics.BannerHeight(_ribbon));
            applicationTopBand = applicationComposition.TopClearance(applicationOrigin.Y, minimumBand);
            if (applicationComposition.OpensAbove(applicationOrigin, applicationWork, minimumBand, Math.Max(S(96), _ribbon.Font.Height + S(48)), out int aboveBottom))
            {
                applicationAbove = true; applicationOrigin.Y = aboveBottom;
                applicationTopBand = minimumBand;
            }
        }
        bool quickAccess = _ribbon.QuickAccessItems.Contains(owner) || ReferenceEquals(owner, _ribbon.QuickAccessOverflow) || IsQuickAccessContext(opener);
        // File budgets its two panes against the larger usable side of its
        // anchor, keeping overflow in the menu instead of covering the header.
        int availableHeight = orbMenu ? Math.Max(1, applicationAbove ? applicationOrigin.Y - applicationWork.Top : applicationWork.Bottom - applicationOrigin.Y) : ReferenceEquals(owner, _ribbon.FileMenu) && menuSource?.Content is null
            ? Math.Max(work.Bottom - placementAnchor.Bottom, placementAnchor.Top - work.Top) : work.Height;
        int frameInset = RibbonPopupFrameMetrics.ContentInset(_ribbon.Painter, _ribbon.Theme, _ribbon.DeviceDpi, new(work.Width, availableHeight));
        int frame = 2 * frameInset;
        var surface = new RibbonPopupSurface(_ribbon, owner, new(Math.Max(1, (orbMenu ? applicationWork.Width : work.Width) - frame), Math.Max(1, availableHeight - frame)), menuSource, groupSource, quickAccess, applicationTopBand, applicationAbove);
        if (opener.IsDisposed || !opener.Visible || owner.IsDisposed || !owner.Visible || !owner.EffectiveEnabled || _ribbon.IsDisposed
            || menuSource is not null && !ReferenceEquals(menuSource.Ribbon, _ribbon) || !CurrentProjection(owner, menuSource, groupSource)
            || surface.HasGalleryPresenter && quickAccess && menuSource is RibbonGalleryItem { UseDropDownPresenterInQuickAccess: false })
        { surface.Dispose(); return; }
        var host = new ToolStripControlHost(surface) { AutoSize = false, Size = surface.Size, Margin = Padding.Empty, Padding = Padding.Empty };
        var window = new RibbonPopupWindow(_ribbon, QueueActivationCheck)
        {
            AutoSize = false, AutoClose = false, Padding = new(frameInset), Margin = Padding.Empty,
            Size = new(surface.Width + frame, surface.Height + frame), DropShadowEnabled = false,
            AccessibleName = PopupName(owner)
        };
        window.ApplicationComposition = applicationComposition;
        window.IsApplicationMenu = surface.IsApplicationMenu;
        window.Items.Add(host);
        surface.SizeChanged += (_, _) =>
        {
            if (!surface.HasCustomContent || window.IsDisposed) return;
            host.Size = surface.Size;
            var next = orbMenu ? CalculateOrbMenuBounds(applicationOrigin, applicationWork, new(surface.Width + frame, surface.Height + frame), applicationAbove, _ribbon.IsRtl) : CalculateBounds(placementAnchor, work, new(surface.Width + frame, surface.Height + frame),
                contextPoint is null && opener is RibbonPopupSurface, _ribbon.DeviceDpi, surface.IsApplicationMenu ? _ribbon.Theme.ApplicationMenuWorkAreaInset : null, _ribbon.IsRtl);
            window.Bounds = next;
        };
        bool submenu = backstageOverflow || contextPoint is null && opener is RibbonPopupSurface parentSurface
            && (parentSurface.MenuSource is not null || parentSurface.OwnerElement is RibbonQuickAccessOverflow);
        var session = new Session(owner, menuSource, opener, anchor, window, surface, contextPoint, submenu);
        _sessions.Add(session);
        if (backstageOverflow) _ribbon.BackstageSurface?.OverflowPopupChanged();
        if (surface.GroupSource is not null) _ribbon.RefreshBorrowedGroupPresentation();
        window.Closed += (_, _) => { if (_sessions.Contains(session)) Close(owner, false); };
        var bounds = orbMenu ? CalculateOrbMenuBounds(applicationOrigin, applicationWork, window.Size, applicationAbove, _ribbon.IsRtl) : owner is RibbonTab ? CalculateTabBounds(placementAnchor, work, window.Size, _ribbon.IsRtl) : CalculateBounds(placementAnchor, work, window.Size, submenu, _ribbon.DeviceDpi, surface.IsApplicationMenu ? _ribbon.Theme.ApplicationMenuWorkAreaInset : null, _ribbon.IsRtl);
        if (bounds.Size != window.Size)
        {
            window.Size = bounds.Size;
            surface.Size = new(Math.Max(1, bounds.Width - frame), Math.Max(1, bounds.Height - frame));
            host.Size = surface.Size;
        }
        bool accessibilityPublished = false;
        using (new RibbonPopupActivation(_form, window))
        {
            window.PrepareOpening(surface);
            try
            {
                window.Show(bounds.Location);
                opener.Invalidate(); _ribbon.Invalidate(); _ribbon.SyncEditors(); surface.FocusFirst();
                if (window.OpeningMotion?.FadesGallery == true)
                {
                    _ribbon.AccessibilityChanged(); accessibilityPublished = true;
                }
                window.StartOpening();
            }
            catch { Close(owner, false); throw; }
        }
        if (!accessibilityPublished) _ribbon.AccessibilityChanged();
    }
    internal static Rectangle CalculateOrbMenuBounds(Point origin, Rectangle work, Size size, bool above = false, bool rtl = false)
    {
        int anchor = Math.Clamp(origin.Y, above ? work.Top + 1 : work.Top, above ? work.Bottom : work.Bottom - 1);
        size = new(Math.Max(1, Math.Min(size.Width, work.Width)), Math.Max(1, Math.Min(size.Height, above ? anchor - work.Top : work.Bottom - anchor)));
        return new(Math.Clamp(rtl ? origin.X - size.Width : origin.X, work.Left, work.Right - size.Width), above ? anchor - size.Height : anchor, size.Width, size.Height);
    }
    private static bool CurrentProjection(RibbonElement owner, RibbonDropDownItem? menuSource, RibbonGroup? groupSource) => owner switch
    {
        RibbonQuickAccessDropDownReference menu => RibbonQuickAccess.Available(menu) && ReferenceEquals(menu.Source, menuSource),
        RibbonQuickAccessGroupReference group => RibbonQuickAccess.Available(group) && ReferenceEquals(group.Source, groupSource),
        _ => true
    };
    internal static Rectangle CalculateBounds(Rectangle anchor, Rectangle work, Size size, bool submenu, int dpi, int? workAreaInset = null, bool rtl = false)
    {
        int inset = RibbonLayoutEngine.Scale(workAreaInset ?? 8, dpi), rowPadding = RibbonLayoutEngine.Scale(4, dpi);
        if (workAreaInset is not null) inset = Math.Min(inset, Math.Max(0, (Math.Min(work.Width, work.Height) - 1) / 2));
        if (work.Width > 2 * inset && work.Height > 2 * inset) work.Inflate(-inset, -inset);
        size = new(Math.Max(1, Math.Min(size.Width, work.Width)), Math.Max(1, Math.Min(size.Height, work.Height)));
        // The row is inset by the menu padding and the one-device-pixel frame.
        if (rtl) anchor.X = work.Left + work.Right - anchor.Right;
        int x = submenu ? anchor.Right + rowPadding + 1 : anchor.Left;
        int y = submenu ? anchor.Top - rowPadding : anchor.Bottom;
        if (submenu && x + size.Width > work.Right) x = anchor.Left - size.Width - rowPadding - 1;
        if (!submenu && y + size.Height > work.Bottom) y = anchor.Top - size.Height;
        var result = new Rectangle(Math.Clamp(x, work.Left, work.Right - size.Width),
            Math.Clamp(y, work.Top, work.Bottom - size.Height), size.Width, size.Height);
        return rtl ? RibbonDirection.Mirror(result, work) : result;
    }
    internal static Rectangle CalculateTabBounds(Rectangle anchor, Rectangle work, Size size, bool rtl = false)
    {
        size = new(Math.Min(size.Width, work.Width), Math.Min(size.Height, work.Height));
        int y = anchor.Bottom + size.Height <= work.Bottom ? anchor.Bottom : anchor.Top - size.Height;
        return new(Math.Clamp(rtl ? anchor.Right - size.Width : anchor.Left, work.Left, work.Right - size.Width), Math.Clamp(y, work.Top, work.Bottom - size.Height), size.Width, size.Height);
    }
    private static string PopupName(RibbonElement owner) =>
        string.Format(System.Globalization.CultureInfo.CurrentUICulture, RibbonLocalization.GetString("PopupCommandsFormat"),
            owner is RibbonQuickAccessDropDownReference or RibbonQuickAccessGroupReference ? RibbonQuickAccess.Caption(owner) : owner.Text);

    internal void RefreshLocalization()
    {
        foreach (var session in _sessions.ToArray())
        {
            if (session.Surface.IsDisposed || session.Window.IsDisposed) continue;
            session.Window.AccessibleName = PopupName(session.Owner);
            session.Surface.RefreshDirection();
            var before = session.Surface.Size;
            session.Surface.RefreshLocalization();
            session.Surface.SynchronizePresenter();
            if (session.Surface.Size != before) session.Surface.ResizeOwnedPopup(session.Window);
        }
        Reposition();
    }

    internal void Reposition()
    {
        foreach (var session in _sessions)
        {
            var surface = session.Surface;
            var anchor = ReferenceEquals(session.Opener, _ribbon)
                ? _ribbon.Snapshot.Targets.Where(t => ReferenceEquals(t.Element, session.Owner))
                    .Select(t => t.VisibleBounds).Aggregate(Rectangle.Empty, (a, b) => a.IsEmpty ? b : Rectangle.Union(a, b))
                : session.Opener is RibbonPopupSurface parent
                    ? parent.Targets.Where(t => ReferenceEquals(t.Element, session.Owner)).Select(t => t.VisibleBounds).FirstOrDefault()
                    : session.Owner is RibbonBackstageOverflow ? session.Opener.ClientRectangle : session.Anchor;
            if (anchor.IsEmpty) anchor = session.Anchor;
            anchor = session.ContextPoint is { } point ? new Rectangle(point, Size.Empty) : session.Opener.RectangleToScreen(anchor);
            var work = Screen.FromRectangle(anchor).WorkingArea;
            if (session.Owner is RibbonTab)
            {
                int S(int value) => RibbonLayoutEngine.Scale(value, _ribbon.DeviceDpi);
                var margin = _ribbon.LayoutTheme.BodyMargin;
                var body = new Rectangle(S(margin.Left), _ribbon.WindowCaptionHeight + S(_ribbon.LayoutTheme.TabHeight + margin.Top),
                    Math.Max(1, _ribbon.Width - S(margin.Left) - S(margin.Right)), 0);
                session.Window.Bounds = CalculateTabBounds(_ribbon.RectangleToScreen(body), work, session.Window.Size, _ribbon.IsRtl);
            }
            else if (surface.IsApplicationMenu && ReferenceEquals(session.Owner, _ribbon.FileMenu)
                && _ribbon.EffectiveApplicationButtonShape == RibbonApplicationButtonShape.Orb)
            {
                int S(int value) => RibbonLayoutEngine.Scale(value, _ribbon.DeviceDpi);
                int inset = Math.Clamp(S(_ribbon.Theme.ApplicationMenuWorkAreaInset ?? 8), 0, Math.Max(0, (Math.Min(work.Width, work.Height) - 1) / 2));
                work.Inflate(-inset, -inset);
                var appearance = _ribbon.Theme.ApplicationButtonAppearance ?? RibbonApplicationButtonAppearanceSettings.Default;
                var origin = new Point(_ribbon.IsRtl ? anchor.Right - S(appearance.MenuOffset.X) : anchor.Left + S(appearance.MenuOffset.X),
                    Math.Max(anchor.Top + S(appearance.MenuOffset.Y), _ribbon.HasWindowCaption ? _ribbon.PointToScreen(new(0, _ribbon.WindowCaptionHeight)).Y : work.Top));
                bool above = work.Bottom - origin.Y < session.Window.Height && origin.Y - work.Top > work.Bottom - origin.Y;
                int shadow = RibbonApplicationButtonMetrics.ShadowPadding(appearance, _ribbon.DeviceDpi);
                session.Window.ApplicationComposition = new(Rectangle.Inflate(anchor, shadow, shadow), _ribbon.HasWindowCaption
                    ? _ribbon.RectangleToScreen(new(0, 0, _ribbon.Width, _ribbon.WindowCaptionHeight)) : Rectangle.Empty);
                session.Window.Bounds = CalculateOrbMenuBounds(origin, work, session.Window.Size, above, _ribbon.IsRtl);
            }
            else
                session.Window.Bounds = CalculateBounds(anchor, work, session.Window.Size, session.Submenu,
                    _ribbon.DeviceDpi, surface.IsApplicationMenu ? _ribbon.Theme.ApplicationMenuWorkAreaInset : null, _ribbon.IsRtl);
        }
    }

    private void OnDeactivate(object? sender, EventArgs e) => QueueActivationCheck();
    internal void QueueActivationCheck()
    {
        if (_activationCheckPending || !HasOpen || !_ribbon.IsHandleCreated || _ribbon.IsDisposed)
            return;
        _activationCheckPending = true;
        _ribbon.BeginInvoke(() =>
        {
            _activationCheckPending = false;
            if (!HasOpen || _ribbon.IsDisposed)
                return;
            // Per-thread keyboard focus can still identify a popup after another
            // application becomes active. Use the real foreground window instead.
            nint foreground = ForegroundWindowOverride ?? GetForegroundWindow();
            if (_form is { IsHandleCreated: true } && foreground == _form.Handle)
                return;
            if (_sessions.Any(s => s.Window.IsHandleCreated && s.Window.Handle == foreground))
                return;
            if (_ribbon.Editors.OwnsWindow(foreground)) return;
            CloseAll(false);
            _ribbon.ExitKeyTips(false);
        });
    }
    private void OnMove(object? sender, EventArgs e) => CloseAll(false);
    internal bool OutsidePress(Point point)
    {
        if (_ribbon.LayoutMode == RibbonLayoutMode.Simplified)
        {
            var rows = _sessions.Where(s => s.Owner is RibbonTab).Select(s => (Surface: (Control)s.Surface, Targets: s.Surface.Targets, Keep: _sessions.IndexOf(s)))
                .Prepend((Surface: (Control)_ribbon, Targets: (IReadOnlyList<RibbonTarget>)_ribbon.Snapshot.Targets, Keep: -1));
            foreach (var row in rows)
                if (row.Targets.Any(t => t.Kind == TargetKind.Group && t.Element is RibbonGroup group && BorrowsGroup(group) && row.Surface.RectangleToScreen(t.VisibleBounds).Contains(point)))
                { while (_sessions.Count > row.Keep + 1) CloseTop(false); return true; }
        }
        int inside = _sessions.FindLastIndex(s =>
            (s.Window.Bounds.Contains(point) && (s.Window.Region is null || s.Window.Region.IsVisible(s.Window.PointToClient(point))))
            || (ReferenceEquals(s.Owner, _ribbon.FileMenu) && _ribbon.EffectiveApplicationButtonShape == RibbonApplicationButtonShape.Orb
                ? _ribbon.ApplicationButtonContains(_ribbon.PointToClient(point)) : s.Opener.RectangleToScreen(s.Anchor).Contains(point)));
        if (inside < 0 && _sessions.All(s => s.Surface.ValidateApplicationContent()))
            CloseAll(false, animateTab: true);
        else if (inside >= 0)
            while (_sessions.Count > inside + 1)
                CloseTop(false);
        return false;
    }
    internal void Close(RibbonElement owner, bool restoreFocus)
    {
        int index = _sessions.FindIndex(s => ReferenceEquals(s.Owner, owner) || owner is RibbonGroup group && ReferenceEquals(s.Surface.GroupSource, group));
        if (index < 0)
            return;
        while (_sessions.Count > index + 1)
            CloseTop(false);
        CloseTop(restoreFocus);
    }
    internal void CloseMenu(RibbonDropDownItem source, bool restoreFocus)
    {
        if (_sessions.FirstOrDefault(s => ReferenceEquals(s.MenuSource, source) || ReferenceEquals(s.Surface.ApplicationPane, source)) is { } session) Close(session.Owner, restoreFocus);
    }
    internal bool PrepareApplicationPane(RibbonPopupSurface surface, RibbonDropDownItem pane)
    {
        if (!surface.ValidateApplicationContent()) return false;
        var previous = _preparingMenu; _preparingMenu = pane;
        try { return pane.CanOpen() && _sessions.Any(s => ReferenceEquals(s.Surface, surface)); }
        finally { _preparingMenu = previous; }
    }
    internal bool SelectApplicationPane(RibbonDropDownItem pane)
    {
        foreach (var surface in Surfaces.ToArray())
            if (surface.SelectApplicationPane(pane)) return true;
        return false;
    }
    internal bool ApplicationAction(RibbonTarget target)
    {
        var root = Surfaces.FirstOrDefault(s => s.IsApplicationMenu);
        if (root is null || target.Element is not RibbonItem item || !Surfaces.Any(s => s.Targets.Any(t => ReferenceEquals(t.Element, item)))) return false;
        if (root.IsApplicationNavigation(item) && item is RibbonDropDownItem drop and not RibbonGalleryItem
            && (item is not RibbonSplitButtonItem || target.DropDownPart)) return root.SelectApplicationPane(drop);
        if (item is RibbonDropDownItem && (item is not RibbonSplitButtonItem || target.DropDownPart) || item is IRibbonEditorItem or RibbonMenuSeparatorItem) return false;
        if (!root.ValidateApplicationContent()) return true;
        CloseAll(true);
        if (!item.IsDisposed && item.Visible && item.EffectiveEnabled && ReferenceEquals(item.Ribbon, _ribbon)) item.PerformClick();
        return true;
    }
    internal void CloseQuickAccessGallery(RibbonGalleryItem source)
    {
        foreach (var session in _sessions.Where(session => session.Surface.IsQuickAccess && ReferenceEquals(session.MenuSource, source)).ToArray())
            Close(session.Owner, false);
    }
    internal void CloseTop(bool restoreFocus, bool animateTab = false)
    {
        _ribbon.ScreenTips.Cancel();
        if (_sessions.Count == 0)
            return;
        var session = _sessions[^1];
        if (session.Surface.GroupSource is not null && _ribbon.LayoutMode == RibbonLayoutMode.Simplified && _ribbon.CanAnimateGroups && !_ribbon.GroupMotion.Changing)
        { _ribbon.AnimateGroupChange(() => CloseTop(restoreFocus, animateTab)); return; }
        _sessions.RemoveAt(_sessions.Count - 1);
        if (session.Owner is RibbonBackstageOverflow) _ribbon.BackstageSurface?.OverflowPopupChanged();
        if (session.Surface.GroupSource is not null) _ribbon.RefreshBorrowedGroupPresentation();
        if (!HasOpen)
            _activationCheckPending = false;
        session.Window.SettleMotion();
        try
        {
            if (animateTab && session.Owner is RibbonTab)
            { _dismissal?.Dispose(); _dismissal = RibbonTabPopupDismissal.Start(_ribbon, session.Window, session.Surface); }
        }
        finally
        {
            // A presentation failure must not strand an untracked live popup.
            _ribbon.Editors.Release(session.Surface);
            _ribbon.GalleryStrips.Release(session.Surface);
            session.Surface.DetachContent();
            session.Window.Close(); session.Window.Dispose();
            _ribbon.SyncEditors();
        }
        if (!session.Opener.IsDisposed) session.Opener.Invalidate();
        _ribbon.Invalidate();
        session.MenuSource?.OnClosed();
        if (session.Owner is RibbonTab) _ribbon.TabPopupClosed();
        if (restoreFocus && !session.Opener.IsDisposed)
        {
            if (session.Opener is RibbonPopupSurface surface)
                surface.FocusElement(surface.Targets.Any(t => t.Element == session.Owner) ? session.Owner : surface.FocusedElement ?? session.Owner, RibbonSplitLayout.IsSplit(session.Owner));
            else if (_ribbon.PopupOnly || session.Owner is RibbonBackstageOverflow) session.Opener.Focus();
            else if ((_ribbon.AllElements.Contains(session.Owner) || session.Owner is RibbonQuickAccessOverflow) && session.Owner.Visible)
                _ribbon.FocusElement(session.Owner, RibbonSplitLayout.IsSplit(session.Owner));
            else
                _ribbon.Focus();
        }
        _ribbon.SyncEditors();
        _ribbon.AccessibilityChanged();
    }
    internal void CloseAll(bool restoreFocus, bool animateTab = false)
    {
        while (_sessions.Count > 0)
            CloseTop(restoreFocus && _sessions.Count == 1, animateTab);
    }
    internal void InvalidateAll()
    {
        SettleMotion();
        foreach (var session in _sessions.ToArray())
        {
            if (!_sessions.Contains(session)) continue;
            if (!CurrentProjection(session.Owner, session.MenuSource, session.Surface.GroupSource)
                || session.MenuSource is { } source && (!source.EffectiveEnabled || !source.Visible || !ReferenceEquals(source.Ribbon, _ribbon))
                || ReferenceEquals(session.Owner, _ribbon.FileMenu) && (!session.Owner.EffectiveEnabled || !session.Owner.Visible)
                || session.Surface.IsApplicationMenu && (!_ribbon.ApplicationMenu.EffectiveEnabled || !_ribbon.ApplicationMenu.Visible || session.Surface.ApplicationPane is { } pane && (!pane.EffectiveEnabled || !pane.Visible || !ReferenceEquals(pane.Ribbon, _ribbon)))
                || session.Surface.GroupSource is { } group && (!group.EffectiveEnabled || !group.Visible || !ReferenceEquals(group.Ribbon, _ribbon)))
            { Close(session.Owner, false); continue; }
            try { session.Surface.SynchronizePresenter(); }
            catch { Close(session.Owner, false); throw; }
            session.Surface.Invalidate();
            session.Window.Invalidate();
        }
    }
    internal void ResetOwner()
    {
        SettleMotion();
        CloseAll(false);
        if (_form is not null)
        {
            _form.Deactivate -= OnDeactivate;
            _form.LocationChanged -= OnMove;
            _form.ResizeBegin -= OnMove;
            _form = null;
        }
    }
    public void Dispose() => ResetOwner();
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();


}

internal sealed partial class RibbonPopupSurface : ScrollableControl
{
    private readonly RibbonControl _ribbon;
    private readonly List<RibbonTarget> _targets = [];
    private readonly int _contentPadding;
    private readonly bool _singleColumn;
    private RibbonLayoutSnapshot? _bodyLayout;
    private Rectangle _menuHeader;
    private int _bodyOffset, _bodyWidth;
    private RibbonScrollMotion? _bodyScrollMotion;
    internal bool IsBodyScrolling => _bodyScrollMotion?.IsRunning == true;
    internal void CancelBodyScroll() => _bodyScrollMotion?.Cancel();
    private RibbonElement? _hot, _pressed, _focused;
    private TargetKind? _hotKind, _pressedKind;
    private bool _hotDropDown, _pressedDropDown, _focusedDropDown;
    internal RibbonElement OwnerElement
    {
        get;
    }
    internal RibbonControl Ribbon => _ribbon;
    internal RibbonDropDownItem? MenuSource { get; }
    internal bool UsesMenuEditorGutter => MenuSource is not null && GroupSource is null && GallerySource is null && !IsApplicationMenu && MenuSource.Content is null;
    internal Rectangle MenuHeaderBounds => _menuHeader;
    internal RibbonGalleryItem? GallerySource => MenuSource as RibbonGalleryItem;
    internal bool IsQuickAccess { get; }
    internal RibbonGroup? GroupSource { get; }
    internal RibbonLayoutSnapshot? BodyLayout => _bodyLayout;
    internal RibbonElement? FocusedElement => _focused;
    internal bool FocusedDropDownPart => _focusedDropDown;
    internal IReadOnlyList<RibbonTarget> Targets => IsApplicationMenu ? ApplicationTargets() : HasGalleryPresenter ? PresenterTargets() : _targets.Select(t => t with
    {
        Bounds = new(t.Bounds.X + AutoScrollPosition.X, t.Bounds.Y + (OwnerElement is RibbonQuickAccessOverflow ? OverflowViewport.Top - _overflowOffset : AutoScrollPosition.Y),
            OwnerElement is RibbonQuickAccessOverflow ? Math.Max(0, ClientSize.Width - 2 * _contentPadding)
                : _singleColumn && t.Element is not RibbonGroupLauncherItem ? Math.Max(t.Bounds.Width, ClientSize.Width - t.Bounds.X - _contentPadding) : t.Bounds.Width, t.Bounds.Height),
        Clip = OwnerElement is RibbonQuickAccessOverflow ? OverflowViewport : _bodyLayout is null ? ClientRectangle : Rectangle.Intersect(ClientRectangle,
            new(t.Clip.X + AutoScrollPosition.X, t.Clip.Y + AutoScrollPosition.Y, t.Clip.Width, t.Clip.Height))
    }).SelectMany(t => RibbonSplitLayout.Expand(t, _ribbon.DeviceDpi, MenuSource is not null || OwnerElement is RibbonQuickAccessOverflow, _ribbon.IsRtl)).ToArray();
    internal RibbonPopupSurface(RibbonControl ribbon, RibbonElement owner, Size workArea, RibbonDropDownItem? menuSource = null, RibbonGroup? groupSource = null, bool quickAccess = false, int applicationTopBand = 0, bool pinApplicationHeight = false)
    {
        _ribbon = ribbon;
        _workArea = workArea;
        _layoutRtl = ribbon.IsRtl;
        Disposed += (_, _) => { _bodyScrollMotion?.Dispose(); _bodyScrollMotion = null; };
        _applicationTopBand = applicationTopBand;
        _pinApplicationHeight = pinApplicationHeight;
        OwnerElement = owner;
        IsQuickAccess = quickAccess || ribbon.QuickAccessItems.Contains(owner) || ReferenceEquals(owner, ribbon.QuickAccessOverflow);
        MenuSource = menuSource ?? (owner as RibbonDropDownItem) ?? (owner as RibbonQuickAccessDropDownReference)?.Source;
        if (GallerySource is { } gallerySource) Disposed += (_, _) => gallerySource.CancelPreview(this);
        GroupSource = groupSource ?? (owner as RibbonGroup) ?? (owner as RibbonQuickAccessGroupReference)?.Source;
        Font = ribbon.Font;
        AutoScroll = owner is not RibbonQuickAccessOverflow;
        TabStop = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        int S(double n) => RibbonLayoutEngine.Scale(n, ribbon.DeviceDpi);
        var menuMetrics = RibbonMenuMetrics.For(ribbon.Density, ribbon.Theme);
        _contentPadding = S(4);
        int width, height, galleryViewport = 0;
        if (owner is RibbonTab tab)
        {
            width = _bodyWidth = Math.Clamp(Math.Max(S(200), ribbon.ClientSize.Width - S(ribbon.LayoutTheme.BodyMargin.Left) - S(ribbon.LayoutTheme.BodyMargin.Right) - 2), 1, Math.Max(1, workArea.Width));
            _bodyLayout = BuildTabBody(tab, width, 0);
            _targets.AddRange(_bodyLayout.Targets);
            height = _bodyLayout.BodyBounds.Bottom;
        }
        else if (GroupSource is { } group)
        {
            // The flyout has no group caption, so fit the natural command bounds.
            var measured = ribbon.Engine.Measure(group, 0, Font, ribbon.DeviceDpi, ribbon.ClassicLayoutTheme, includeCaption: false);
            int left = measured.Items.Select(i => i.Bounds.Left).DefaultIfEmpty(0).Min();
            int top = measured.Items.Select(i => i.Bounds.Top).DefaultIfEmpty(0).Min();
            int right = measured.Items.Select(i => i.Bounds.Right).DefaultIfEmpty(S(62)).Max();
            int bottom = measured.Items.Select(i => i.Bounds.Bottom).DefaultIfEmpty(S(24)).Max();
            width = right - left + 2 * _contentPadding;
            height = bottom - top + 2 * _contentPadding;
            foreach (var item in measured.Items)
                _targets.Add(new(TargetKind.Item, item.Item, new(item.Bounds.X - left + _contentPadding, item.Bounds.Y - top + _contentPadding, item.Bounds.Width, item.Bounds.Height), Rectangle.Empty, item.Size, item.ReserveIcon, LabelWidth: item.LabelWidth, GalleryDropDown: item.GalleryDropDown));
            if (group.VisibleLauncher is { } launcher)
            {
                width = Math.Max(width, RibbonGroupPanelMetrics.LauncherWidth(ribbon.DeviceDpi, ribbon.Density) + S(12));
                var caption = RibbonGroupPanelMetrics.CaptionBounds(new(0, 0, width, height), Font, ribbon.DeviceDpi);
                caption.Y = height - _contentPadding;
                var button = RibbonGroupPanelMetrics.LauncherBounds(caption with { Height = caption.Height - _contentPadding }, ribbon.DeviceDpi, ribbon.Density);
                _targets.Add(new(TargetKind.Item, launcher, button, Rectangle.Empty, RibbonItemSize.Small));
                height = caption.Bottom;
            }
        }
        else if (GallerySource is { } gallery)
        {
            var spacing = new RibbonGalleryMetrics(ribbon.Theme, ribbon.Density);
            _contentPadding = Math.Min(S(spacing.ContentPadding), Math.Max(0, Math.Min(workArea.Width - S(24) - 1, workArea.Height - S(56) - 1) / 2));
            if (gallery.HasCustomDropDownPresenter && (!IsQuickAccess || gallery.UseDropDownPresenterInQuickAccess))
            { Size = InitializeGalleryPresenter(gallery, workArea); return; }
            _galleryLayout = RibbonGalleryLayout.Build(gallery, Font, ribbon.DeviceDpi, workArea);
            width = _galleryLayout.Extent.Width; height = _galleryLayout.Extent.Height;
            galleryViewport = _galleryLayout.ViewportHeight;
            _targets.AddRange(_galleryLayout.Targets);
        }
        else if (MenuSource?.Content is { } content)
        { Size = InitializeContent(content, workArea); return; }
        else if (ReferenceEquals(owner, ribbon.FileMenu))
        { InitializeApplicationMenu(workArea); return; }
        else if (owner is RibbonQuickAccessOverflow)
        {
            IReadOnlyList<RibbonElement> items = owner is RibbonSimplifiedMore more ? more.Entries : ribbon.Snapshot.QuickAccessOverflowItems;
            width = Math.Max(S(menuMetrics.MenuMinimumWidth), items.Select(e => TextRenderer.MeasureText(RibbonQuickAccess.Caption(e), Font).Width + S(menuMetrics.QuickAccessWidthPadding)).DefaultIfEmpty(S(menuMetrics.MenuMinimumWidth)).Max());
            if (items.Select(RibbonQuickAccess.Command).Any(c => c is not null && RibbonMenuLayout.HasDescription(c))) width = Math.Max(width, S(menuMetrics.MenuDescriptionWidth));
            var heights = RibbonMenuLayout.RowHeights(items.Select(e => e as RibbonMenuSeparatorItem ?? RibbonQuickAccess.Command(e)).ToArray(), width - S(8), Font, ribbon.DeviceDpi, ribbon.Density, illustrated: false, theme: ribbon.Theme, quickAccess: true);
            int top = S(4);
            var visible = owner is RibbonSimplifiedMore simplified ? simplified.Entries : ribbon.QuickAccessItems.Where(e => e.Visible).ToList();
            for (int i = 0; i < items.Count; i++)
            {
                var entry = items[i]; int rowHeight = heights[i];
                _targets.Add(new(entry is RibbonMenuSeparatorItem ? TargetKind.Item : TargetKind.QuickAccess, entry, new(S(4), top, width - S(8), rowHeight), Rectangle.Empty, RibbonItemSize.Medium,
                    AutomaticKeyTip: RibbonQuickAccess.AutomaticKeyTip(visible.IndexOf(entry), visible.Count)));
                top += rowHeight;
            }
            height = Math.Max(S(32), top + S(4));
        }
        else
        {
            var measured = MeasureMenu();
            width = measured.Width;
            height = measured.Height;
        }
        _logicalWidth = width;
        if (_layoutRtl && owner is not RibbonTab)
            MirrorTargets(width);
        _singleColumn = GallerySource is null && owner is not RibbonTab && _targets.Where(t => t.Element is not RibbonGroupLauncherItem).Select(t => t.Bounds.Left).Distinct().Take(2).Count() <= 1;
        ApplyMeasuredSize(width, height, galleryViewport);
    }

    private Size MeasureMenu()
    {
        var ribbon = _ribbon;
        int S(double n) => RibbonLayoutEngine.Scale(n, ribbon.DeviceDpi);
        var menuMetrics = RibbonMenuMetrics.For(ribbon.Density, ribbon.Theme);
        _menuHeader = Rectangle.Empty;
        _targets.Clear();
        var items = OwnerElement is RibbonBackstageOverflow overflow ? overflow.Entries : MenuSource!.Items.Where(i => i.Visible).ToArray();
        string header = MenuSource?.DropDownHeader ?? "";
        var illustrated = RibbonIllustratedMenuMetrics.For(ribbon.Density, ribbon.Theme);
        int width = Math.Max(S(menuMetrics.MenuMinimumWidth), items.Where(i => i is not RibbonMenuSeparatorItem and not IRibbonEditorItem).Select(i => TextRenderer.MeasureText(i.Text, Font).Width
            + (RibbonMenuLayout.IsIllustratedChoice(i) ? illustrated.WidthPadding(ribbon.DeviceDpi, menuMetrics.MenuWidthPadding) : S(menuMetrics.MenuWidthPadding))).DefaultIfEmpty(S(menuMetrics.MenuMinimumWidth)).Max());
        if (items.Any(RibbonMenuLayout.HasDescription)) width = Math.Max(width, S(menuMetrics.MenuDescriptionWidth));
        if (MenuSource?.MenuPresentation == RibbonMenuPresentation.IllustratedChoices)
            width = Math.Max(width, Math.Max(S(illustrated.MinimumWidth), illustrated.HasOverride ? illustrated.ContentWidth(ribbon.DeviceDpi) + S(8) : 0));
        if (header.Length > 0) width = Math.Max(width, Math.Min(S(420), TextRenderer.MeasureText(header, Font).Width + menuMetrics.HeaderWidthPadding(ribbon.DeviceDpi)));
        int labelWidth = items.Where(i => i is IRibbonEditorItem).Select(i => RibbonEditorLayout.LabelWidth(i, Font, ribbon.DeviceDpi)).DefaultIfEmpty(0).Max();
        width = Math.Max(width, items.Where(i => i is IRibbonEditorItem).Select(i => RibbonEditorLayout.MenuWidth(i, labelWidth, Font, ribbon.DeviceDpi, ribbon.Density, ribbon.Theme)).DefaultIfEmpty(0).Max());
        int padding = S(RibbonMenuMetrics.ContentPadding);
        int rowWidth = width - S(2 * RibbonMenuMetrics.ContentPadding);
        int top = padding;
        if (header.Length > 0)
        {
            int headerHeight = menuMetrics.HeaderHeight(Font, ribbon.DeviceDpi);
            _menuHeader = new(padding, top, rowWidth, headerHeight); top += headerHeight + S(menuMetrics.MenuHeaderBottomGap);
        }
        var heights = RibbonMenuLayout.RowHeights(items, rowWidth, Font, ribbon.DeviceDpi, ribbon.Density, theme: ribbon.Theme);
        for (int i = 0; i < items.Count; i++)
        {
            int rowHeight = heights[i];
            _targets.Add(new(TargetKind.Item, items[i], new(padding, top, rowWidth, rowHeight), Rectangle.Empty, RibbonItemSize.Medium, LabelWidth: labelWidth));
            top += rowHeight;
        }
        return new(width, Math.Max(S(32), top + padding));
    }

    private void ApplyMeasuredSize(int width, int height, int galleryViewport = 0)
    {
        int S(double n) => RibbonLayoutEngine.Scale(n, _ribbon.DeviceDpi);
        int maxWidth = Math.Max(1, _workArea.Width - (OwnerElement is RibbonTab ? 0 : S(24))), maxHeight = Math.Max(1, _workArea.Height - S(32));
        if (galleryViewport > 0) maxHeight = Math.Min(maxHeight, galleryViewport);
        if (OwnerElement is RibbonQuickAccessOverflow)
        {
            _overflowExtent = height;
            InitializeOverflowScrolling();
            Size = new(Math.Min(width, maxWidth), Math.Min(height, maxHeight));
            return;
        }
        AutoScrollMinSize = new(width, height);
        int verticalBar = SystemInformation.GetVerticalScrollBarWidthForDpi(_ribbon.DeviceDpi);
        int horizontalBar = SystemInformation.GetHorizontalScrollBarHeightForDpi(_ribbon.DeviceDpi);
        bool vertical = height > maxHeight;
        bool horizontal = width + (vertical ? verticalBar : 0) > maxWidth;
        vertical = height + (horizontal ? horizontalBar : 0) > maxHeight;
        Size = new(Math.Min(width + (vertical ? verticalBar : 0), maxWidth),
            Math.Min(height + (horizontal ? horizontalBar : 0), maxHeight));
    }
    private bool _layoutRtl;
    private int _logicalWidth;
    private readonly Size _workArea;
    private void MirrorTargets(int width)
    {
        var axis = new Rectangle(0, 0, width, 0);
        for (int i = 0; i < _targets.Count; i++) _targets[i] = RibbonDirection.Mirror(_targets[i], axis);
    }

    internal void RefreshLocalization()
    {
        if (IsApplicationMenu) LayoutApplicationMenu();
        else if (OwnerElement is RibbonBackstageOverflow || MenuSource is { } menu
            && menu.Items.Any(item => item.DefaultTextKey is not null) && !HasCustomContent && GallerySource is null)
        {
            var offset = AutoScrollPosition;
            var measured = MeasureMenu();
            _logicalWidth = measured.Width;
            if (_layoutRtl) MirrorTargets(_logicalWidth);
            ApplyMeasuredSize(measured.Width, measured.Height);
            AutoScrollPosition = new(-offset.X, -offset.Y);
        }
        Invalidate(true);
    }

    internal void ResizeOwnedPopup(RibbonPopupWindow window)
    {
        if (window.Items.Count > 0) window.Items[0].Size = Size;
        window.Size = new(Width + window.Padding.Horizontal, Height + window.Padding.Vertical);
    }

    internal void RefreshDirection()
    {
        if (_layoutRtl == _ribbon.IsRtl) return;
        _layoutRtl = _ribbon.IsRtl;
        if (_bodyLayout is not null) RefreshSimplifiedBody();
        else if (HasGalleryPresenter) MirrorPresenterButtons(Width);
        else if (!IsApplicationMenu) MirrorTargets(_logicalWidth);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var context = new RibbonPaintContext(e.Graphics, ClientRectangle, _ribbon.Theme, Font, DeviceDpi) {
            Density = _ribbon.Density, RightToLeft = _ribbon.IsRtl, BackgroundBounds = ClientRectangle,
            IsApplicationMenu = IsApplicationMenu, IsGroupFlyout = GroupSource is not null, IsMinimizedBody = _bodyLayout is not null
        };
        _ribbon.Painter.DrawSurface(context, true);
        PaintHostedContentFrame(context);
        PaintApplicationMenu(context);
        PaintGalleryHeadings(e.Graphics);
        if (!_menuHeader.IsEmpty && MenuSource is { } source)
        {
            var header = _menuHeader; header.Offset(AutoScrollPosition);
            header.Width = Math.Max(header.Width, ClientSize.Width - header.Left - _contentPadding);
            _ribbon.Painter.DrawMenuHeader(context with { Bounds = header }, source.DropDownHeader);
        }
        if (_bodyLayout is { } body)
        {
            var saved = e.Graphics.Save();
            try
            {
                var clip = body.BodyViewport; clip.Offset(AutoScrollPosition);
                e.Graphics.SetClip(Rectangle.Intersect(ClientRectangle, clip));
                foreach (var slot in body.Groups)
                {
                    var bounds = slot.Bounds; bounds.Offset(AutoScrollPosition);
                    var frame = slot.Frame; frame.Offset(AutoScrollPosition);
                    var caption = slot.Collapsed || _ribbon.LayoutMode == RibbonLayoutMode.Simplified ? Rectangle.Empty : RibbonGroupPanelMetrics.CaptionBounds(bounds, Font, DeviceDpi);
                    _ribbon.Painter.DrawGroup(context with { Bounds = bounds, GroupSeparatorBounds = frame, GroupFrameBounds = frame, GroupCaptionBounds = caption, IsSimplifiedGroup = _ribbon.LayoutMode == RibbonLayoutMode.Simplified,
                        Hot = slot.Group.EffectiveEnabled && ReferenceEquals(_hot, slot.Group),
                        Pressed = slot.Group.EffectiveEnabled && ReferenceEquals(_pressed, slot.Group),
                        Focused = slot.Group.EffectiveEnabled && _ribbon.KeyboardFocusCues && Focused && ReferenceEquals(_focused, slot.Group) }, slot.Group, slot.Collapsed);
                }
                if (_ribbon.LayoutMode == RibbonLayoutMode.Simplified && context.Theme.BodyAppearance?.GroupPanel is { HasOverrides: true })
                    foreach (var panel in RibbonGroupPanelMetrics.CompactFrames(body))
                    {
                        var bounds = panel.Bounds; bounds.Offset(AutoScrollPosition);
                        _ribbon.Painter.DrawGroupPanel(context with { Bounds = bounds, GroupFrameBounds = bounds, IsSimplifiedGroup = true }, panel.Group, false);
                    }
                foreach (var divider in body.SimplifiedDividers.Where(_ => context.Theme.BodyAppearance?.GroupPanel is not { HasOverrides: true, ShowInSimplified: true }))
                {
                    var bounds = divider; bounds.Offset(AutoScrollPosition);
                    if (context.Theme.BodyAppearance?.GroupPanel is { ShowInSimplified: false })
                    {
                        bounds = RibbonBodyFrameMetrics.SeparatorBounds(context.Theme, DeviceDpi, bounds);
                        if (bounds.Width > 0 && bounds.Height > 0) _ribbon.Painter.DrawGroupSeparator(context with { Bounds = bounds });
                    }
                    else { using var brush = new SolidBrush(_ribbon.Theme.Border); e.Graphics.FillRectangle(brush, bounds); }
                }
            }
            finally { e.Graphics.Restore(saved); }
        }
        var targets = Targets;
        foreach (var target in targets.Where(t => !t.DropDownPart && !HasGalleryPresenter))
        {
            if (target.VisibleBounds.IsEmpty && !(RibbonSplitLayout.IsSplit(target.Element)
                && targets.Any(t => t.DropDownPart && ReferenceEquals(t.Element, target.Element) && !t.VisibleBounds.IsEmpty))) continue;
            var saved = e.Graphics.Save();
            try
            {
                e.Graphics.SetClip(target.Clip);
                if (IsApplicationMenu && _applicationLayout is { } menuLayout && target.Clip != menuLayout.Footer && _applicationItemClip is not null)
                    e.Graphics.SetClip(_applicationItemClip, System.Drawing.Drawing2D.CombineMode.Intersect);
                if (target.Kind == TargetKind.QuickAccessOverflow) _ribbon.Painter.DrawQuickAccessOverflow(context with { Bounds = target.Bounds, Hot = ReferenceEquals(_hot, target.Element), Pressed = ReferenceEquals(_pressed, target.Element) });
                else if (target.Kind == TargetKind.QuickAccess)
                {
                    var primary = context with { Bounds = target.Bounds,
                        Hot = target.Enabled && !_hotDropDown && ReferenceEquals(_hot, target.Element), Pressed = target.Enabled && !_pressedDropDown && ReferenceEquals(_pressed, target.Element),
                        Focused = target.Enabled && !_focusedDropDown && _ribbon.KeyboardFocusCues && Focused && ReferenceEquals(_focused, target.Element) };
                    if (target.Element is RibbonQuickAccessDropDownReference { Source: RibbonSplitButtonItem } splitReference)
                    {
                        var arrow = targets.First(t => ReferenceEquals(t.Element, target.Element) && t.DropDownPart);
                        _ribbon.Painter.DrawQuickAccessSplitItem(primary, primary with { Bounds = arrow.Bounds,
                            Hot = target.Enabled && _hotDropDown && ReferenceEquals(_hot, target.Element), Pressed = target.Enabled && _pressedDropDown && ReferenceEquals(_pressed, target.Element),
                            Focused = target.Enabled && _focusedDropDown && _ribbon.KeyboardFocusCues && Focused && ReferenceEquals(_focused, target.Element) }, splitReference, true);
                    }
                    else _ribbon.Painter.DrawQuickAccessItem(primary, target.Element!, true);
                }
                else if (target.Element is RibbonMenuSeparatorItem separator)
                    _ribbon.Painter.DrawItem(context with { Bounds = target.Bounds, ApplicationMenuPart = ApplicationPart(target) }, separator, target.Size, MenuSource is not null || OwnerElement is RibbonQuickAccessOverflow or RibbonBackstageOverflow);
                else if (target.Element is RibbonItem item && !RibbonEditorLayout.IsField(item, target.Size))
                {
                    var primary = context with
                    {
                        Bounds = target.Bounds,
                        IsSimplifiedGroup = _bodyLayout is not null && _ribbon.LayoutMode == RibbonLayoutMode.Simplified,
                        Hot = target.Enabled && !_hotDropDown && ReferenceEquals(_hot, item),
                        Pressed = target.Enabled && !_pressedDropDown && ReferenceEquals(_pressed, item),
                        Focused = target.Enabled && !_focusedDropDown && _ribbon.KeyboardFocusCues && Focused && ReferenceEquals(_focused, item),
                        ReserveIcon = target.ReserveIcon,
                        IsGalleryDropDown = target.GalleryDropDown,
                        ApplicationMenuPart = ApplicationPart(target)
                    };
                    if (item is RibbonGalleryTile tile && GallerySource is { } gallery)
                        _ribbon.Painter.DrawGalleryTile(primary, tile, ReferenceEquals(gallery.SelectedItem, tile));
                    else if (item is RibbonSplitButtonItem split)
                    {
                        var arrow = targets.First(t => ReferenceEquals(t.Element, item) && t.DropDownPart);
                        _ribbon.Painter.DrawSplitItem(primary, primary with
                        {
                            Bounds = arrow.Bounds,
                            Hot = target.Enabled && _hotDropDown && ReferenceEquals(_hot, item),
                            Pressed = target.Enabled && _pressedDropDown && ReferenceEquals(_pressed, item),
                            Focused = target.Enabled && _focusedDropDown && _ribbon.KeyboardFocusCues && Focused && ReferenceEquals(_focused, item)
                        }, split, target.Size, MenuSource is not null);
                    }
                    else
                        _ribbon.Painter.DrawItem(primary, item, target.Size, MenuSource is not null || OwnerElement is RibbonBackstageOverflow);
                }
                else if (target.Kind is TargetKind.BodyBack or TargetKind.BodyNext)
                    _ribbon.Painter.DrawScrollButton(context with { Bounds = target.Bounds, Hot = _hotKind == target.Kind,
                        Pressed = _pressedKind == target.Kind, IsBodyScrollButton = true }, target.Kind == TargetKind.BodyBack);
            }
            finally { e.Graphics.Restore(saved); }
        }
        if (_ribbon.PopupKeyTipPrefix(this) is { } prefix)
        {
            var saved = e.Graphics.Save();
            try
            {
                if (OwnerElement is RibbonQuickAccessOverflow) e.Graphics.SetClip(OverflowViewport);
                _ribbon.DrawTips(e.Graphics, KeyTipTargets(), prefix: prefix);
            }
            finally { e.Graphics.Restore(saved); }
        }
        PaintOverflowScrollers(context);
    }
    internal RibbonTarget[] KeyTipTargets() => Targets.Where(t => t.Enabled && t.Element is not null).ToArray();
    private RibbonTarget? Hit(Point point, IReadOnlyList<RibbonTarget>? targets = null) =>
        HitOverflowScroller(point) ?? (targets ?? Targets).FirstOrDefault(t => t.Enabled && t.VisibleBounds.Contains(point));
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_ribbon.Popups.IsOpening(this)) return;
        var targets = Targets;
        var target = Hit(e.Location, targets);
        var kind = target?.Element is null ? target?.Kind : null;
        bool changed = !ReferenceEquals(_hot, target?.Element) || _hotKind != kind || _hotDropDown != (target?.DropDownPart ?? false);
        var bounds = changed && !IsApplicationMenu && _hotKind is null && kind is null
            ? RibbonTarget.HoverBounds(targets, _hot, target?.Element) : Rectangle.Empty;
        _hot = target?.Element;
        _hotKind = kind;
        _hotDropDown = target?.DropDownPart ?? false;
        PreviewGalleryPointer(target?.Element as RibbonGalleryTile);
        UpdateOverflowHover(_hotKind);
        if (changed)
        {
            HoverApplicationNavigation(target);
            if (!IsDisposed) Invalidate(bounds.IsEmpty ? ClientRectangle : bounds);
        }
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        bool changed = _hot is not null || _hotKind is not null || _hotDropDown;
        var bounds = _hot is not null && !IsApplicationMenu ? RibbonTarget.HoverBounds(Targets, _hot, null) : Rectangle.Empty;
        _hot = null;
        _hotKind = null;
        _hotDropDown = false;
        if (!_galleryKeyboardPreview || _galleryLastPointer != MousePosition)
        { _galleryKeyboardPreview = false; GallerySource?.CancelPreview(this); }
        StopOverflowRepeat();
        if (changed) Invalidate(bounds.IsEmpty ? ClientRectangle : bounds);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        _ribbon.SetKeyboardFocusCues(false);
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        var hit = Hit(e.Location);
        if (hit is null)
        {
            _pressed = null;
            Capture = false;
            return;
        }
        _pressed = hit.Element;
        _pressedKind = hit.Element is null ? hit.Kind : null;
        _pressedDropDown = hit.DropDownPart;
        Capture = true;
        if (IsOverflowScroller(hit.Kind))
        {
            ScrollOverflow(hit.Kind == TargetKind.OverflowDown);
            StartOverflowRepeat(hit.Kind, true);
            Invalidate();
            return;
        }
        if (hit.Element is { } element)
            FocusElement(element, hit.DropDownPart);
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var hit = Hit(e.Location);
        var pressed = _pressed;
        var kind = _pressedKind;
        _pressed = null;
        Capture = false;
        if (IsOverflowScroller(kind))
        {
            StopOverflowRepeat();
            UpdateOverflowHover(hit?.Kind);
            Invalidate();
            return;
        }
        if (e.Button == MouseButtons.Left && hit is not null && ReferenceEquals(pressed, hit.Element)
            && (hit.Element is not null || kind == hit.Kind) && _pressedDropDown == hit.DropDownPart)
        {
            _ribbon.ExitKeyTips(false);
            ActivateTarget(hit);
        }
    }
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        _pressed = null;
        _pressedKind = null;
        StopOverflowRepeat();
        Invalidate();
    }
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        _automation?.NotifyFocus();
        StopOverflowRepeat();
        _ribbon.Popups.QueueActivationCheck();
    }
    internal void FocusFirst()
    {
        if (HasCustomContent && (!IsApplicationMenu || !_ribbon.FileMenu.Items.Any(i => i.Visible && i.EffectiveEnabled))) { FocusContent(); return; }
        if (HasGalleryPresenter && GallerySource is { } custom)
        { FocusPresenterItem(custom.SelectedItem is { } selectedItem && custom.Available(selectedItem) ? selectedItem : custom.Items.OfType<RibbonGalleryTile>().FirstOrDefault(custom.Available)); return; }
        if (GallerySource?.SelectedItem is { } selected && Targets.Any(t => ReferenceEquals(t.Element, selected) && t.Enabled))
        { FocusElement(selected); return; }
        if (Targets.FirstOrDefault(t => t.Enabled && t.Element is not null)?.Element is { } item)
            FocusElement(item);
        else
            Focus();
    }
    internal void FocusElement(RibbonElement item, bool dropDownPart = false, bool enterEditor = true)
    {
        if (item is RibbonMenuSeparatorItem || !item.EffectiveEnabled || !item.Visible) return;
        CancelBodyScroll();
        if (HasGalleryPresenter && item is RibbonGalleryTile tile) { FocusPresenterItem(tile); return; }
        _focused = item;
        _focusedDropDown = RibbonSplitLayout.IsSplit(item) && dropDownPart;
        Focus();
        if (_bodyLayout is { } body && _targets.FirstOrDefault(t => ReferenceEquals(t.Element, item)) is { } bodyTarget)
        {
            int delta = bodyTarget.Bounds.Left < body.BodyViewport.Left ? bodyTarget.Bounds.Left - body.BodyViewport.Left
                : bodyTarget.Bounds.Right > body.BodyViewport.Right ? bodyTarget.Bounds.Right - body.BodyViewport.Right : 0;
            if (delta != 0) ScrollBody(_ribbon.IsRtl ? -delta : delta);
        }
        var rawTargets = IsApplicationMenu ? RawApplicationTargets() : _targets.SelectMany(t => RibbonSplitLayout.Expand(t, _ribbon.DeviceDpi, MenuSource is not null || OwnerElement is RibbonQuickAccessOverflow, _ribbon.IsRtl));
        if (rawTargets.FirstOrDefault(t => ReferenceEquals(t.Element, item) && t.DropDownPart == _focusedDropDown) is { } target)
        {
            if (IsApplicationMenu) RevealApplicationTarget(target);
            else if (OwnerElement is RibbonQuickAccessOverflow)
            {
                int offset = _overflowOffset;
                if (target.Bounds.Top - _contentPadding < offset) offset = target.Bounds.Top - _contentPadding;
                else if (target.Bounds.Bottom + _contentPadding > offset + OverflowViewport.Height) offset = target.Bounds.Bottom + _contentPadding - OverflowViewport.Height;
                SetOverflowOffset(offset);
            }
            else
            {
                int x = -AutoScrollPosition.X, y = -AutoScrollPosition.Y;
                if (target.Bounds.Left < x)
                    x = target.Bounds.Left;
                else if (target.Bounds.Right > x + ClientSize.Width)
                    x = target.Bounds.Right - ClientSize.Width;
                if (target.Bounds.Top < y)
                    y = target.Bounds.Top;
                else if (target.Bounds.Bottom > y + ClientSize.Height)
                    y = target.Bounds.Bottom - ClientSize.Height;
                _galleryMovingFocus = true;
                try { AutoScrollPosition = new(_bodyLayout is null ? Math.Max(0, x) : 0, Math.Max(0, y)); }
                finally { _galleryMovingFocus = false; }
            }
        }
        Invalidate();
        _ribbon.SyncEditors();
        if (enterEditor && item is RibbonItem editor && editor is IRibbonEditorItem) _ribbon.Editors.Focus(editor);
        if (enterEditor && item is RibbonGalleryItem { IsInRibbon: true } gallery) _ribbon.GalleryStrips.Focus(gallery);
        _ribbon.AccessibilityFocusChanged(item);
    }
    internal void EditorFocused(RibbonItem item)
    {
        _focused = item;
        _focusedDropDown = false;
        Invalidate();
    }
    internal void NavigateFromEditor(RibbonItem item, Keys keys)
        => NavigateFromElement(item, keys);
    internal void NavigateFromElement(RibbonElement item, Keys keys)
    {
        FocusElement(item, enterEditor: false);
        ProcessPopupKey(keys);
    }
    protected override void OnScroll(ScrollEventArgs se)
    {
        _ribbon.ScreenTips.Cancel();
        if (_ribbon.Popups.Surfaces.Contains(this)) _ribbon.Popups.PrepareChoice(this);
        base.OnScroll(se);
        GalleryScrolled();
        _ribbon.SyncEditors();
    }
    private void ActivateTarget(RibbonTarget target)
    {
        if (target.Kind is TargetKind.BodyBack or TargetKind.BodyNext) ScrollBody(target.Kind == TargetKind.BodyBack ? -120 : 120, animate: true);
        else _ribbon.Activate(target, this);
    }
    private void ScrollBody(int amount, bool animate = false)
    {
        if (_bodyLayout is not { } body || OwnerElement is not RibbonTab) return;
        _ribbon.ScreenTips.Cancel();
        if (_ribbon.Popups.Surfaces.Contains(this)) _ribbon.Popups.PrepareChoice(this);
        if (IsDisposed) return;
        var motion = _bodyScrollMotion ??= new(this, _ribbon, ApplyBodyScroll, _ribbon.AccessibilityChanged);
        motion.Move(_bodyOffset, amount, Math.Max(0, body.BodyExtent - body.BodyViewport.Width), animate);
        if (!motion.IsRunning) _ribbon.AccessibilityChanged();
    }
    private void ApplyBodyScroll(int offset)
    {
        if (_bodyOffset == offset || OwnerElement is not RibbonTab tab) return;
        _bodyOffset = offset;
        _bodyLayout = BuildTabBody(tab, _bodyWidth, _bodyOffset);
        _targets.Clear(); _targets.AddRange(_bodyLayout.Targets);
        _ribbon.SyncEditors(scrolling: true); Invalidate();
    }
    private RibbonLayoutSnapshot BuildTabBody(RibbonTab tab, int width, int offset)
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, _ribbon.DeviceDpi);
        var margin = _ribbon.LayoutTheme.BodyMargin;
        int horizontal = _ribbon.LayoutMode == RibbonLayoutMode.Simplified ? S(margin.Horizontal) : S(margin.Left) + S(margin.Right);
        var body = _ribbon.Engine.BuildBody(_ribbon, tab, width + horizontal, offset, -S(margin.Top));
        Rectangle Shift(Rectangle r) => r with { X = r.X - S(margin.Left) };
        body.BodyBounds = Shift(body.BodyBounds); body.BodyFrameBounds = Shift(body.BodyFrameBounds); body.BodyViewport = Shift(body.BodyViewport);
        for (int i = 0; i < body.Groups.Count; i++) body.Groups[i] = body.Groups[i] with { Bounds = Shift(body.Groups[i].Bounds), Frame = Shift(body.Groups[i].Frame) };
        for (int i = 0; i < body.Targets.Count; i++) body.Targets[i] = body.Targets[i] with { Bounds = Shift(body.Targets[i].Bounds), Clip = Shift(body.Targets[i].Clip) };
        for (int i = 0; i < body.SimplifiedDividers.Count; i++) body.SimplifiedDividers[i] = Shift(body.SimplifiedDividers[i]);
        return _ribbon.IsRtl ? body.Mirror(width) : body;
    }
    internal void RefreshSimplifiedBody()
    {
        if (OwnerElement is not RibbonTab tab || _bodyLayout is null) return;
        CancelBodyScroll();
        _bodyLayout = BuildTabBody(tab, _bodyWidth, _bodyOffset); _targets.Clear(); _targets.AddRange(_bodyLayout.Targets); Invalidate();
    }
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (ScrollApplicationMenu(e)) return;
        if (e.Delta != 0) GalleryScrolled();
        if (OwnerElement is RibbonQuickAccessOverflow)
        {
            StopOverflowRepeat();
            for (int i = 0; i < Math.Max(1, Math.Abs(e.Delta) / SystemInformation.MouseWheelScrollDelta); i++) ScrollOverflow(e.Delta < 0);
            if (e is HandledMouseEventArgs handled) handled.Handled = true;
        }
        else if (e.Delta != 0 && _bodyLayout is { } body && body.BodyExtent > body.BodyViewport.Width) ScrollBody(e.Delta < 0 ? 120 : -120, animate: true);
        else base.OnMouseWheel(e);
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys keys)
        => ProcessCustomizationKey(keys) || ProcessPopupKey(keys) || base.ProcessCmdKey(ref msg, keys);
    internal bool ProcessPopupKey(Keys keys)
    {
        if (!Focused) return false;
        if (keys is Keys.Escape or Keys.Enter or Keys.Space or Keys.Tab or (Keys.Tab | Keys.Shift)
            or Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End)
            _ribbon.SetKeyboardFocusCues(true);
        keys = RibbonDirection.LogicalKey(keys, _ribbon.IsRtl);
        if (ProcessApplicationKey(keys)) return true;
        if (keys == Keys.Escape)
        {
            _ribbon.Popups.CloseTop(true);
            return true;
        }
        if (GallerySource is not null && ProcessGalleryKey(keys)) return true;
        if (keys == Keys.Left && (OwnerElement is RibbonBackstageOverflow || MenuSource is not null && !IsApplicationMenu))
        {
            _ribbon.Popups.CloseTop(true);
            return true;
        }
        var targets = Targets.Where(t => t.Enabled && t.Element is not null).ToArray();
        if (targets.FirstOrDefault(t => ReferenceEquals(t.Element, _focused)) is { Element: RibbonComboBoxItem compact, Size: RibbonItemSize.Small }
            && keys is Keys.Down or Keys.F4 or (Keys.Alt | Keys.Down))
        { compact.ShowDropDown(); return true; }
        if (keys is Keys.Enter or Keys.Space or Keys.Right)
        {
            var target = targets.FirstOrDefault(t => ReferenceEquals(t.Element, _focused) && t.DropDownPart == _focusedDropDown);
            if (target is not null && (keys != Keys.Right || target.Element is RibbonDropDownItem or RibbonQuickAccessDropDownReference or RibbonQuickAccessGroupReference))
            {
                if (keys == Keys.Right && target.Element is RibbonQuickAccessDropDownReference)
                    ActivateTarget(target with { DropDownPart = true });
                else if (keys == Keys.Right && target.Element is RibbonDropDownItem drop)
                    drop.ShowDropDown();
                else
                    ActivateTarget(target);
                return true;
            }
        }
        if (keys is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Home or Keys.End or Keys.Tab or (Keys.Tab | Keys.Shift))
        {
            int i = Array.FindIndex(targets, t => ReferenceEquals(t.Element, _focused) && t.DropDownPart == _focusedDropDown);
            int next = keys == Keys.Home ? 0 : keys == Keys.End ? targets.Length - 1 : (i + (keys is Keys.Up or Keys.Left or (Keys.Tab | Keys.Shift) ? -1 : 1) + targets.Length) % Math.Max(1, targets.Length);
            if (targets.Length > 0)
                FocusElement(targets[next].Element!, targets[next].DropDownPart);
            return true;
        }
        return false;
    }
}
