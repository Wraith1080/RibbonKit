using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using RibbonKit.Animation;
using RibbonKit.Automation;

namespace RibbonKit.Controls;

/// <summary>
/// The tab host inside a <see cref="Ribbon"/>: a restyled <see cref="TabControl"/>
/// whose headers form the ribbon tab strip and whose content area shows the selected
/// tab's groups row. Usually created by the <see cref="Ribbon"/> template rather than
/// used directly.
/// </summary>
/// <remarks>
/// Owns the <b>sliding selection marker</b>: a single underline (<c>PART_TabMarker</c> in the
/// template) that glides — position and width — from the old tab to the newly selected one,
/// instead of the underline cutting instantly. Driven by the <see cref="RibbonAnimationAction.TabMarker"/>
/// timing, so it snaps when that action is disabled or under system reduced-motion. Flat themes
/// leave <c>Tab.SelectedUnderline</c> transparent, so the marker is simply invisible there.
/// <para>
/// Also owns the <b>body-border notch</b> (<c>PART_ConnectNotch</c>): in the connected-tab themes
/// (Office 2010/2013) a 1px body-coloured sliver in the BODY row that covers the body's top border
/// directly under the selected tab, so the tab appears to open into the body. See
/// <see cref="UpdateConnectNotch"/> for why it cannot live inside the tab strip.
/// </para>
/// </remarks>
[TemplatePart(Name = ApplicationMenuLayerPartName, Type = typeof(Canvas))]
[TemplatePart(Name = ApplicationMenuPresenterPartName, Type = typeof(ContentPresenter))]
[TemplatePart(Name = TabHeaderHostPartName, Type = typeof(FrameworkElement))]
[System.ComponentModel.ToolboxItem(false)]
[System.ComponentModel.DesignTimeVisible(false)]
public partial class RibbonTabControl : TabControl
{
    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonTabControlAutomationPeer(this);

    internal const string ApplicationMenuLayerPartName = "ApplicationMenuLayer";
    internal const string ApplicationMenuPresenterPartName = "PART_ApplicationMenuPresenter";
    internal const string TabHeaderHostPartName = "PART_TabHeaderHost";

    private const string ApplicationMenuAnchorBelowButtonResourceKey =
        "RibbonKit.Behaviors.ApplicationMenuAnchorBelowButton";

    /// <summary>Horizontal inset of the underline from each edge of the tab (matches the old per-tab underline's <c>Margin="10,0"</c>).</summary>
    private const double UnderlineInset = 10d;

    private static readonly DependencyPropertyKey IsBackstageActivePropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsBackstageActive),
            typeof(bool),
            typeof(RibbonTabControl),
            new FrameworkPropertyMetadata(false, OnIsBackstageActiveChanged));

    /// <summary>Identifies the read-only <see cref="IsBackstageActive"/> dependency property.</summary>
    public static readonly DependencyProperty IsBackstageActiveProperty =
        IsBackstageActivePropertyKey.DependencyProperty;

    private ToggleButton? _minimizeToggle;
    private Rectangle? _marker;
    private TranslateTransform? _markerTranslate;
    private Panel? _markerHost;
    private bool _markerPlaced;
    private RibbonKit.Layout.RibbonScrollContentHost? _contentScroll;
    private RibbonKit.Layout.RibbonScrollContentHost? _tabScroll;
    private Border? _connectNotch;
    private TranslateTransform? _connectNotchTranslate;
    private Canvas? _applicationMenuLayer;
    private FrameworkElement? _applicationButton;
    private FrameworkElement? _applicationMenuPresenter;
    private FrameworkElement? _tabHeaderHost;
    private bool _selectionVisualsRefreshPending;
    private readonly HashSet<RibbonTab> _observedTabs = [];
    private RibbonTab? _selectionGeometryTab;
    private Rect _selectionGeometryBounds;

    /// <summary>The realized tab-row surface used to anchor the Office 2010 Backstage.</summary>
    internal FrameworkElement? TabHeaderHost => _tabHeaderHost;

    /// <summary>
    /// Gets whether the owning ribbon's Backstage currently owns the exposed tab strip.
    /// Templates use this host-level state for both locally declared and merged tabs.
    /// </summary>
    public bool IsBackstageActive => (bool)GetValue(IsBackstageActiveProperty);

    internal void SetBackstageActive(bool value) =>
        SetValue(IsBackstageActivePropertyKey, value);

    static RibbonTabControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(RibbonTabControl),
            new FrameworkPropertyMetadata(typeof(RibbonTabControl)));
    }

    /// <summary>Initializes a new <see cref="RibbonTabControl"/>.</summary>
    public RibbonTabControl()
    {
        ((INotifyCollectionChanged)Items).CollectionChanged += OnItemsCollectionChanged;

        // Keep the marker and the body-border notch under the selected tab when the strip
        // reflows (window resize). These don't fire on tab selection (the strip's own size is
        // unchanged), so they never race the selection glide.
        SizeChanged += (_, _) => RefreshSelectionVisuals();
        Loaded += OnSelectionGeometryLoaded;
        Unloaded += OnSelectionGeometryUnloaded;
        LayoutUpdated += (_, _) => UpdateApplicationMenuPlacement();
    }

    private void OnSelectionGeometryLoaded(object sender, RoutedEventArgs e)
    {
        RefreshSelectionVisuals();
        CompositionTarget.Rendering -= OnSelectionGeometryRendering;
        CompositionTarget.Rendering += OnSelectionGeometryRendering;
    }

    private void OnSelectionGeometryUnloaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering -= OnSelectionGeometryRendering;
        _selectionGeometryTab = null;
    }

    private bool TrySelectionGeometry(out RibbonTab? tab, out Rect bounds)
    {
        tab = SelectedItem as RibbonTab; bounds = Rect.Empty;
        if (tab is not { IsVisible: true, ActualWidth: > 0, ActualHeight: > 0 }) return false;
        try { bounds = tab.TransformToAncestor(this).TransformBounds(new Rect(tab.RenderSize)); return true; }
        catch (InvalidOperationException) { return false; } // A merged container can be between trees.
    }

    private void RememberSelectionGeometry()
    {
        if (TrySelectionGeometry(out var tab, out var bounds))
        { _selectionGeometryTab = tab; _selectionGeometryBounds = bounds; }
        else _selectionGeometryTab = null;
    }

    private void OnSelectionGeometryRendering(object? sender, EventArgs e)
    {
        // Render-only contextual entrance does not raise SizeChanged or arrange
        // the marker. Refresh only when its target moved, so a normal selection
        // glide keeps its own clock and is not canceled on every rendering tick.
        if (IsVisible && TrySelectionGeometry(out var tab, out var bounds)
            && (!ReferenceEquals(tab, _selectionGeometryTab) || bounds != _selectionGeometryBounds))
            RefreshSelectionVisuals();
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonTab;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new RibbonTab();

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is RibbonTab tab && _observedTabs.Add(tab))
        {
            tab.IsVisibleChanged += OnTabIsVisibleChanged;
        }
    }

    /// <inheritdoc />
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is RibbonTab tab && _observedTabs.Remove(tab))
        {
            tab.IsVisibleChanged -= OnTabIsVisibleChanged;
        }

        base.ClearContainerForItemOverride(element, item);
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // A tab added, removed, moved, or revealed can shift the selected header without changing
        // this control's size or selection. Container preparation tracks visibility for both
        // direct RibbonTab items and containers generated by an ItemsSource.
        RequestSelectionVisualsRefresh();
    }

    private void OnMinimizeToggleClick(object sender, RoutedEventArgs e)
    {
        for (DependencyObject? node = this; node is not null; node = VisualTreeHelper.GetParent(node))
            if (node is Ribbon ribbon)
            {
                if (ribbon.CanUserMinimizeRibbon && !ribbon.IsModal)
                    ribbon.SetCurrentValue(Ribbon.IsMinimizedProperty, !ribbon.IsMinimized);
                // OneWay keeps the host state authoritative, including stale clicks after a policy change.
                _minimizeToggle?.GetBindingExpression(ToggleButton.IsCheckedProperty)?.UpdateTarget();
                return;
            }
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachMinimizedBodyParts();
        if (_minimizeToggle is not null) _minimizeToggle.Click -= OnMinimizeToggleClick;
        base.OnApplyTemplate();
        AttachMinimizedBodyParts();
        _minimizeToggle = GetTemplateChild("MinimizeToggle") as ToggleButton;
        if (_minimizeToggle is not null) _minimizeToggle.Click += OnMinimizeToggleClick;

        _marker = GetTemplateChild("PART_TabMarker") as Rectangle;
        _markerTranslate = GetTemplateChild("PART_TabMarkerTranslate") as TranslateTransform;
        _markerHost = _marker?.Parent as Panel;
        _markerPlaced = false;
        _contentScroll = GetTemplateChild("PART_ContentScroll") as RibbonKit.Layout.RibbonScrollContentHost;
        _tabHeaderHost = GetTemplateChild(TabHeaderHostPartName) as FrameworkElement;

        // The notch tracks the selected tab from OUTSIDE the tab scroller, so it must be told
        // when the strip scrolls under it (every frame of a glide). Re-applying the template
        // swaps the scroller instance: detach from the old one before attaching to the new.
        if (_tabScroll is not null)
        {
            _tabScroll.OffsetChanged -= OnTabScrollOffsetChanged;
            Binding.RemoveTargetUpdatedHandler(_tabScroll, OnTabScrollClipUpdated);
        }

        _tabScroll = GetTemplateChild("PART_TabScroll") as RibbonKit.Layout.RibbonScrollContentHost;
        if (_tabScroll is not null)
        {
            _tabScroll.OffsetChanged += OnTabScrollOffsetChanged;
            Binding.AddTargetUpdatedHandler(_tabScroll, OnTabScrollClipUpdated);
        }

        _connectNotch = GetTemplateChild("PART_ConnectNotch") as Border;
        _connectNotchTranslate = GetTemplateChild("PART_ConnectNotchTranslate") as TranslateTransform;
        _applicationMenuLayer = GetTemplateChild(ApplicationMenuLayerPartName) as Canvas;

        if (_applicationButton is not null)
        {
            _applicationButton.SizeChanged -= OnApplicationButtonSizeChanged;
        }

        _applicationButton = GetTemplateChild(Ribbon.ApplicationButtonPartName) as FrameworkElement;
        if (_applicationButton is not null)
        {
            _applicationButton.SizeChanged += OnApplicationButtonSizeChanged;
        }

        _applicationMenuPresenter = GetTemplateChild(ApplicationMenuPresenterPartName) as FrameworkElement;

        // Selection may already be set before the template applied; place once layout has run.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            UpdateMarker(animate: false);
            UpdateConnectNotch();
            UpdateApplicationMenuPlacement();
        }));
    }

    /// <inheritdoc />
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        UpdateMarker(animate: true);
        UpdateConnectNotch();
        RememberSelectionGeometry();

        // Swapping the selected tab replaces the groups row inside the shared content scroller without
        // changing any size, so WPF reuses each level's cached measure and the scroller keeps the
        // previous tab's overflow state (the chevrons don't update for the new row). Re-evaluate once the
        // new content has been realized under the scroller — Loaded priority runs after that layout pass.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => _contentScroll?.Refresh()));
    }

    /// <summary>
    /// Positions the shared underline under the selected tab, gliding when
    /// <paramref name="animate"/> is set and the marker has already been placed at least once
    /// (so the first appearance and reflows are instant, only tab-to-tab moves glide).
    /// </summary>
    private void UpdateMarker(bool animate)
    {
        if (_marker is null || _markerTranslate is null || _markerHost is null)
        {
            return;
        }

        if (IsBackstageActive
            || SelectedItem is not RibbonTab tab
            || !tab.IsVisible
            || tab.ActualWidth <= 0d)
        {
            _marker.Opacity = 0d;
            _markerPlaced = false;
            return;
        }

        // The sliding underline is an Office-2024 accent. Flat themes (Office 2013/2019) set
        // RibbonKit.Brushes.Tab.SelectedUnderline to Transparent to hide it. Gate the WHOLE marker on
        // that token being a visible colour — otherwise a selected contextual tab (which tints the
        // marker with its own colour below) would leak an underline into themes that don't want one.
        if (TryFindResource("RibbonKit.Brushes.Tab.SelectedUnderline") is not Brush underline || !IsVisibleBrush(underline))
        {
            _marker.Opacity = 0d;
            _markerPlaced = false;
            return;
        }

        // Selected tab's top-left in the marker host's coordinate space.
        Point origin;
        try
        {
            origin = tab.TransformToAncestor(_markerHost).Transform(new Point(0d, 0d));
        }
        catch (InvalidOperationException)
        {
            // Tab not yet connected under the host; retry after the next layout pass.
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => UpdateMarker(animate)));
            return;
        }

        double targetX = origin.X + UnderlineInset;
        double targetWidth = Math.Max(0d, tab.ActualWidth - (2d * UnderlineInset));
        double targetY = origin.Y + tab.ActualHeight - _marker.Height;

        // Tint: a selected contextual tab underlines in its own colour; otherwise the theme's
        // accent underline token (which flat themes set Transparent, hiding the marker there).
        if (tab.IsContextual && tab.ContextualBrush is not null)
        {
            _marker.SetBinding(Shape.FillProperty, ContextualMaterialConverter.MarkerBinding(tab));
        }
        else
        {
            _marker.SetResourceReference(Shape.FillProperty, "RibbonKit.Brushes.Tab.SelectedUnderline");
        }

        _markerTranslate.Y = targetY;

        bool glide = animate && _markerPlaced && RibbonAnimation.IsEnabled(RibbonAnimationAction.TabMarker);
        if (glide)
        {
            Duration duration = RibbonAnimation.GetDuration(RibbonAnimationAction.TabMarker);
            IEasingFunction ease = RibbonAnimation.GetEase(RibbonAnimationAction.TabMarker);
            _marker.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(targetWidth, duration) { EasingFunction = ease });
            _markerTranslate.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(targetX, duration) { EasingFunction = ease });
        }
        else
        {
            _marker.BeginAnimation(FrameworkElement.WidthProperty, null);
            _markerTranslate.BeginAnimation(TranslateTransform.XProperty, null);
            _marker.Width = targetWidth;
            _markerTranslate.X = targetX;
        }

        _marker.Opacity = 1d;
        _markerPlaced = true;
    }

    /// <summary>
    /// Re-places both selection visuals (the gliding marker and the body-border notch) without
    /// animation. Called by <see cref="Ribbon"/> after a theme swap: the notch/marker tokens have
    /// changed, but no selection or size change fires, so nothing else would re-evaluate them.
    /// </summary>
    internal void RefreshSelectionVisuals()
    {
        UpdateMarker(animate: false);
        UpdateConnectNotch();
        UpdateApplicationMenuPlacement();
        RememberSelectionGeometry();
    }

    /// <summary>
    /// Anchors the application menu to the measured application-button bounds. Office 2007 keeps
    /// its historical overlay position so the orb can cover the frame; later themes place the menu
    /// below the button, with the presenter's theme margin supplying either a flush edge or a gap.
    /// </summary>
    private void UpdateApplicationMenuPlacement()
    {
        if (_applicationMenuLayer is null
            || _applicationButton is null
            || _applicationMenuPresenter is null
            || _applicationButton.ActualHeight <= 0d)
        {
            return;
        }

        try
        {
            Point origin = _applicationButton
                .TransformToVisual(_applicationMenuLayer)
                .Transform(new Point(0d, 0d));

            bool anchorBelow = TryFindResource(ApplicationMenuAnchorBelowButtonResourceKey) is true;
            Canvas.SetLeft(_applicationMenuPresenter, origin.X);
            Canvas.SetTop(
                _applicationMenuPresenter,
                origin.Y + (anchorBelow ? _applicationButton.ActualHeight : 0d));
        }
        catch (InvalidOperationException)
        {
            // Template branches are not yet connected. The next LayoutUpdated pass retries.
        }
    }

    private void OnTabScrollClipUpdated(object? sender, DataTransferEventArgs e)
    {
        // An arrow can finish measuring after the scroll offset has already settled.
        if (e.TargetObject == _tabScroll && e.Property == ClipProperty)
            UpdateConnectNotch();
    }

    private void OnTabScrollOffsetChanged(object? sender, EventArgs e)
    {
        // Track the strip scrolling under the notch. Offset is AffectsArrange, so the scroller's
        // translate is applied on the NEXT arrange pass — the immediate update below reads the
        // PREVIOUS frame's transform and lags ~1 frame during a glide (imperceptible). The
        // Loaded-priority re-run fires after layout settles, correcting the final resting position.
        UpdateConnectNotch();
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(UpdateConnectNotch));
    }

    private void OnApplicationButtonSizeChanged(object sender, SizeChangedEventArgs e)
    {
        // The application button and tab strip are siblings. A wider localized/custom header
        // moves every tab without changing this TabControl's own size, so its SizeChanged hook
        // cannot re-place the marker/notch. Defer until the sibling-driven layout pass completes.
        RequestSelectionVisualsRefresh();
    }

    private void OnTabIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e) =>
        RequestSelectionVisualsRefresh();

    private void RequestSelectionVisualsRefresh()
    {
        if (_selectionVisualsRefreshPending)
        {
            return;
        }

        _selectionVisualsRefreshPending = true;
        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            new Action(() =>
            {
                _selectionVisualsRefreshPending = false;
                RefreshSelectionVisuals();
            }));
    }

    /// <summary>
    /// Positions the body-border notch (<c>PART_ConnectNotch</c>): a 1px body-coloured sliver
    /// lying OVER the ribbon body's top border, sized and translated to sit exactly under the
    /// selected tab, cutting a tab-wide gap into the border so the tab opens seamlessly into the
    /// body (the Office 2010/2013 connected-tab look).
    /// </summary>
    /// <remarks>
    /// The notch lives in the BODY row of the <see cref="RibbonTabControl"/> template — NOT
    /// inside the tab strip — for two reasons that defeated the in-strip approaches:
    /// <list type="bullet">
    /// <item><c>PART_TabScroll</c> clips its subtree (<c>ClipToBounds</c>), so nothing inside the
    /// strip (e.g. the tab's <c>ConnectFoot</c>) can ever paint past the strip's bottom edge onto
    /// the body's border.</item>
    /// <item><c>Panel.ZIndex</c> only orders siblings of the SAME panel; the strip (row 0) and the
    /// body (row 1) are separate branches, so no ZIndex on either subtree can reorder one against
    /// the other.</item>
    /// </list>
    /// As a later-declared sibling of <c>ContentHost</c>, the notch simply paints on top of the
    /// border. Themes without a connected tab (2019/2024) set
    /// <c>RibbonKit.Brushes.Tab.ConnectNotch</c> Transparent, which collapses it here. Deliberately
    /// NOT animated: in the connecting themes the tab's chrome (selected fill + outline) swaps
    /// instantly on selection, so the notch snaps with it — a gliding gap under an already-switched
    /// tab would read as a detached white slit sliding along the border.
    /// </remarks>
    private void UpdateConnectNotch()
    {
        if (_connectNotch is null || _connectNotchTranslate is null || _connectNotch.Parent is not Visual host)
        {
            return;
        }

        if (IsBackstageActive
            || SelectedItem is not RibbonTab tab
            || !tab.IsVisible
            || tab.ActualWidth <= 0d
            || TryFindResource("RibbonKit.Brushes.Tab.ConnectNotch") is not Brush fill
            || !IsVisibleBrush(fill))
        {
            _connectNotch.Width = 0d;
            return;
        }

        double left, right;
        try
        {
            // TransformToVisual (not TransformToAncestor — the notch's parent is a sibling
            // branch, not an ancestor of the tab) includes the scroller's translate, so the
            // result is already in the notch parent's coordinate space, scroll and all.
            Point origin = tab.TransformToVisual(host).Transform(new Point(0d, 0d));
            left = origin.X;
            right = origin.X + tab.ActualWidth;

            // Clamp to the strip's viewport: a selected tab scrolled (partly) out of view must
            // not cut an orphan gap into the border where there is no tab above it.
            if (_tabScroll is { IsVisible: true } scroll)
            {
                Point scrollOrigin = scroll.TransformToVisual(host).Transform(new Point(0d, 0d));
                // The notch lives outside the scroller, so also exclude the arrow slots.
                var viewport = scroll.Clip?.Bounds ?? new Rect(scroll.RenderSize);
                left = Math.Max(left, scrollOrigin.X + viewport.Left);
                right = Math.Min(right, scrollOrigin.X + viewport.Right);
            }
        }
        catch (InvalidOperationException)
        {
            // Tab not yet connected under a common root; retry after the next layout pass.
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(UpdateConnectNotch));
            return;
        }

        if (right - left < 2d)
        {
            _connectNotch.Width = 0d;
            return;
        }

        _connectNotch.Width = right - left;
        _connectNotchTranslate.X = left;
    }

    /// <summary>True when the brush would actually paint something — i.e. it isn't null and isn't a fully transparent solid colour (how flat themes disable the underline).</summary>
    private static bool IsVisibleBrush(Brush brush) => brush is not SolidColorBrush solid || solid.Color.A != 0;

    private static void OnIsBackstageActiveChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e) =>
        ((RibbonTabControl)d).RefreshSelectionVisuals();
}
