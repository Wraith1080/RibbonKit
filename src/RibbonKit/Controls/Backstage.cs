using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using RibbonKit.Animation;

namespace RibbonKit.Controls;

/// <summary>Where a <see cref="BackstageTabItem"/> sits in the nav column.</summary>
public enum BackstageItemPlacement
{
    /// <summary>Packed from the TOP of the nav column (the default), in declared order.</summary>
    Top,

    /// <summary>Pinned to the BOTTOM of the nav column (like Word's Account / Options), in declared order.</summary>
    Bottom,
}

/// <summary>
/// The Office 2013+ style backstage view: a window-level File surface with a navigation
/// column (back button + tabs) and a content area. Most designs cover the complete window
/// content. <see cref="RibbonBackstageDesign.Classic2010"/> begins below the ribbon tab
/// headers except in Luna Blue, where the File header meets the caption. Assign one to
/// <see cref="Ribbon.Backstage"/>; the ribbon's File button opens it.
/// <code language="xaml">
/// &lt;rk:Ribbon.Backstage&gt;
///     &lt;rk:Backstage&gt;
///         &lt;rk:BackstageTabItem Header="Info"&gt; ... &lt;/rk:BackstageTabItem&gt;
///     &lt;/rk:Backstage&gt;
/// &lt;/rk:Ribbon.Backstage&gt;
/// </code>
/// <para>
/// <b>Design-time preview.</b> <see cref="Backstage"/> is a <see cref="TabControl"/>, so its
/// <see cref="Selector.SelectedIndex"/> selects the previewed page. Pair
/// <c>d:IsBackstageOpen="True"</c> on the ribbon (which renders the backstage into the designer
/// via its design-time host) with <c>d:SelectedIndex="2"</c> on the backstage to design a
/// specific page on the XAML surface — no runtime value is set.
/// </para>
/// </summary>
[TemplatePart(Name = BackButtonPartName, Type = typeof(ButtonBase))]
[TemplatePart(Name = Classic2007AeroJoinBevelPartName, Type = typeof(Border))]
[System.ComponentModel.ToolboxItem(false)]
[System.ComponentModel.DesignTimeVisible(false)]
public partial class Backstage : TabControl
{
    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonKit.Automation.BackstageAutomationPeer(this);

    private const string BackButtonPartName = "PART_BackButton";
    private const string Classic2007AeroJoinBevelPartName = "Classic2007AeroJoinBevel";

    private static readonly DependencyProperty HostFrameAppearanceProperty =
        DependencyProperty.Register(
            "HostFrameAppearance",
            typeof(RibbonWindowFrameAppearance),
            typeof(Backstage),
            new FrameworkPropertyMetadata(
                RibbonWindowFrameAppearance.Default,
                OnHostFrameAppearanceChanged));

    /// <summary>
    /// Identifies the <see cref="Design"/> attached dependency property. Registered as
    /// inheriting so the value set on a <see cref="Backstage"/> flows to its
    /// <see cref="BackstageTabItem"/>s, letting both restyle from a single setting.
    /// </summary>
    public static readonly DependencyProperty DesignProperty =
        DependencyProperty.RegisterAttached(
            "Design",
            typeof(RibbonBackstageDesign),
            typeof(Backstage),
            new FrameworkPropertyMetadata(
                RibbonBackstageDesign.Classic,
                FrameworkPropertyMetadataOptions.Inherits,
                OnDesignChanged));

    /// <summary>Sets the backstage <see cref="Design"/> for an element (and its subtree).</summary>
    public static void SetDesign(DependencyObject element, RibbonBackstageDesign value) =>
        element.SetValue(DesignProperty, value);

    /// <summary>Gets the backstage <see cref="Design"/> for an element.</summary>
    public static RibbonBackstageDesign GetDesign(DependencyObject element) =>
        (RibbonBackstageDesign)element.GetValue(DesignProperty);

    /// <summary>Identifies the <see cref="Translucent"/> dependency property.</summary>
    public static readonly DependencyProperty TranslucentProperty =
        DependencyProperty.Register(
            nameof(Translucent),
            typeof(bool),
            typeof(Backstage),
            new FrameworkPropertyMetadata(false));

    private ButtonBase? _backButton;

    private Border? _classic2007AeroJoinBevel;

    private RibbonWindow? _hostFrameAppearanceSource;

    private bool _isBelowTabsPlacement;

    private FrameworkElement? _contentArea;

    /// <summary>
    /// Notifies the owning ribbon when the live design changes so design-specific overlay chrome
    /// can move between its normal ribbon host and the Backstage adorner without an app restart.
    /// </summary>
    internal event EventHandler? DesignChanged;

    internal void FocusInitialAction()
    {
        // Own Escape immediately, then enter the realized chrome rather than leaving the
        // overlay itself as a keyboard stop. Do not steal focus if the user moved it meanwhile.
        Focus();
        IInputElement? initialFocus = Keyboard.FocusedElement;
        Dispatcher.BeginInvoke(DispatcherPriority.Input, (Action)(() =>
        {
            if (!IsVisible) return;
            // TabControl may choose its selected header while its containers are generated.
            // That automatic move is part of opening; other user focus changes take precedence.
            var selectedHeader = ItemContainerGenerator.ContainerFromIndex(SelectedIndex);
            if (Keyboard.FocusedElement != initialFocus && Keyboard.FocusedElement != selectedHeader) return;
            ApplyTemplate();
            UpdateLayout();
            if (ItemContainerGenerator.ContainerFromIndex(SelectedIndex)
                is UIElement { IsVisible: true, IsEnabled: true, Focusable: true } active
                && active.Focus()) return;
            for (int index = 0; index < Items.Count; index++)
            {
                if (ItemContainerGenerator.ContainerFromIndex(index)
                    is UIElement { IsVisible: true, IsEnabled: true, Focusable: true } item
                    && item.Focus()) return;
            }
            if (_backButton is { IsVisible: true, IsEnabled: true, Focusable: true }
                && _backButton.Focus()) return;
            MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }));
    }

    /// <summary>
    /// Binds private frame chrome to the real host window. The Backstage adorner is a separate
    /// visual branch, so an AncestorType binding from its template cannot reliably find the window.
    /// </summary>
    internal void SetHostFrameAppearanceSource(RibbonWindow? window)
    {
        if (ReferenceEquals(_hostFrameAppearanceSource, window))
        {
            return;
        }

        _hostFrameAppearanceSource = window;
        BindingOperations.ClearBinding(this, HostFrameAppearanceProperty);
        if (window is null)
        {
            SetCurrentValue(HostFrameAppearanceProperty, RibbonWindowFrameAppearance.Default);
            return;
        }

        BindingOperations.SetBinding(
            this,
            HostFrameAppearanceProperty,
            new Binding(nameof(RibbonWindow.FrameAppearance))
            {
                Source = window,
                Mode = BindingMode.OneWay,
            });
    }

    /// <summary>
    /// Applies the placement-owned Back button state without adding a public layout option.
    /// The visible File tab is the return affordance while the Office 2010 surface sits below it.
    /// </summary>
    internal void SetBelowTabsPlacement(bool active)
    {
        if (_isBelowTabsPlacement == active)
        {
            return;
        }

        _isBelowTabsPlacement = active;
        UpdatePlacementChrome();
    }

    private void UpdatePlacementChrome()
    {
        if (_backButton is null)
        {
            return;
        }

        if (_isBelowTabsPlacement)
        {
            _backButton.SetCurrentValue(VisibilityProperty, Visibility.Collapsed);
        }
        else
        {
            // Clear only our placement-owned local value so design triggers such as Classic2007
            // regain control when the same Backstage instance switches appearance while open.
            _backButton.ClearValue(VisibilityProperty);
        }
    }

    static Backstage()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Backstage),
            new FrameworkPropertyMetadata(typeof(Backstage)));

        // The nav column is vertical, like Office.
        TabStripPlacementProperty.OverrideMetadata(
            typeof(Backstage),
            new FrameworkPropertyMetadata(Dock.Left));
    }

    /// <summary>Initializes a new <see cref="Backstage"/>.</summary>
    public Backstage()
    {
        // Focus trap. The backstage is shown in the WINDOW'S ADORNER
        // LAYER — a separate visual branch that paints on top of the ribbon but does NOT sit
        // between it and the keyboard-focus tree. Without a trap, Tab walks straight past the
        // overlay into the ribbon/document controls sitting behind it (they're visually covered
        // but still in the tab order), which is the "Tab leaks to the ribbon" bug.
        //
        // Cycle contains Tab (and Shift+Tab) within this element's subtree and wraps at the
        // ends, so once focus is inside the backstage (the host Focus()es it on open) keyboard
        // focus can never escape while it's open — matching Office. When the overlay closes the
        // element leaves the tree, so the setting is inert the rest of the time; safe to apply
        // unconditionally because a Backstage is only ever used as this overlay.
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
        Unloaded += (_, _) => CloseNavigationMenu();
    }

    /// <summary>
    /// The backstage chrome design. <see cref="RibbonBackstageDesign.Classic"/> is the
    /// accent-colored 2013 column (the default), <see cref="RibbonBackstageDesign.Modern"/>
    /// is the light 2024 rail, <see cref="RibbonBackstageDesign.Classic2010"/> is the shared
    /// pre-2013 glass rail, and <see cref="RibbonBackstageDesign.Glass2007"/> is RibbonKit's
    /// optional modern Office 2007 glass interpretation. <see cref="RibbonBackstageDesign.Classic2007"/>
    /// is the separate opaque, document-oriented Office 2007 concept. The Crystal sidebar and
    /// floating workspace are independent values. Inherited by the nav items.
    /// </summary>
    public RibbonBackstageDesign Design
    {
        get => GetDesign(this);
        set => SetDesign(this, value);
    }

    private static void OnDesignChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs eventArgs)
    {
        if (dependencyObject is Backstage backstage && eventArgs.OldValue != eventArgs.NewValue)
        {
            backstage.UpdateHostFrameChrome();
            backstage.DesignChanged?.Invoke(backstage, EventArgs.Empty);
        }
    }

    private static void OnHostFrameAppearanceChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs eventArgs) =>
        ((Backstage)dependencyObject).UpdateHostFrameChrome();

    private void UpdateHostFrameChrome()
    {
        _classic2007AeroJoinBevel?.SetCurrentValue(
            VisibilityProperty,
            Design == RibbonBackstageDesign.Classic2007
                && (RibbonWindowFrameAppearance)GetValue(HostFrameAppearanceProperty)
                    == RibbonWindowFrameAppearance.Office2007Aero
                    ? Visibility.Visible
                    : Visibility.Collapsed);
    }

    /// <summary>
    /// When <see langword="true"/>, the backstage renders its background and (modern) nav rail
    /// semi-transparent so a window system backdrop such as Mica shows through. Requires the
    /// host window and the content behind the backstage to be transparent as well. Default
    /// <see langword="false"/>.
    /// </summary>
    public bool Translucent
    {
        get => (bool)GetValue(TranslucentProperty);
        set => SetValue(TranslucentProperty, value);
    }

    /// <summary>
    /// Raised when the user asks to leave the backstage (back button or Esc).
    /// The hosting <see cref="Ribbon"/> subscribes and closes the overlay.
    /// </summary>
    public event EventHandler? BackRequested;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_backButton is not null)
        {
            _backButton.Click -= OnBackButtonClick;
        }

        base.OnApplyTemplate();
        ApplyNavigationTemplate();

        _contentArea = GetTemplateChild("ContentArea") as FrameworkElement;
        UtilityChrome.SetBackstageCaptionRail(this, GetTemplateChild("NavColumn") as Border);
        UtilityChrome.SetBackstageCaptionPage(this, _contentArea as Border);

        _backButton = GetTemplateChild(BackButtonPartName) as ButtonBase;
        _classic2007AeroJoinBevel =
            GetTemplateChild(Classic2007AeroJoinBevelPartName) as Border;
        if (_backButton is not null)
        {
            _backButton.Click += OnBackButtonClick;
        }

        UpdatePlacementChrome();
        UpdateHostFrameChrome();
        (UIElementAutomationPeer.FromElement(this) as RibbonKit.Automation.BackstageAutomationPeer)?.InvalidateRegions();
    }

    /// <summary>Esc leaves the backstage, matching Office.</summary>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (e.Key == Key.Escape)
        {
            if (CloseNavigationMenu()) { e.Handled = true; return; }
            RaiseBackRequested();
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is BackstageTabItem;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new BackstageTabItem();

    private bool _revertingSelection;

    /// <inheritdoc />
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        // Guard programmatic SelectedItem changes as well as the container's IsSelected
        // coercion. Action focus leaves selection alone; only click/Enter/Space invokes it.
        if (!_revertingSelection && SelectedItem is BackstageTabItem { IsButton: true })
        {
            _revertingSelection = true;
            SelectedItem = e.RemovedItems.Count > 0 ? e.RemovedItems[0] : null;
            _revertingSelection = false;
            e.Handled = true;
            return;
        }

        base.OnSelectionChanged(e);
        if (ReferenceEquals(e.Source, this))
        {
            _navigationPanel?.InvalidateMeasure();
            (UIElementAutomationPeer.FromElement(this) as RibbonKit.Automation.BackstageAutomationPeer)?.InvalidateRegions();
        }

        // Slide the newly-selected page in (no fade — it's freshly shown at full opacity, so a fade
        // would flash it). Skipped while bouncing off a button item.
        if (!_revertingSelection)
        {
            RibbonMotion.PlaySlideIn(_contentArea, RibbonAnimationAction.TabSwitch, RibbonSlideFrom.Bottom);
        }
    }

    private void OnBackButtonClick(object sender, RoutedEventArgs e) => RaiseBackRequested();

    private void RaiseBackRequested() => BackRequested?.Invoke(this, EventArgs.Empty);
}

/// <summary>
/// A navigation entry inside a <see cref="Backstage"/>. By default it's a PAGE (its content
/// shows when selected). Set <see cref="IsButton"/> to make it an ACTION instead (Options, Exit
/// …): clicking raises <see cref="Click"/> / runs <see cref="Command"/> and it never becomes the
/// selected page. <see cref="Placement"/> pins it to the top (default) or bottom of the column.
/// </summary>
[System.ComponentModel.ToolboxItem(false)]
[System.ComponentModel.DesignTimeVisible(false)]
public partial class BackstageTabItem : TabItem
{
    /// <summary>Identifies the <see cref="Icon"/> dependency property.</summary>
    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(
            nameof(Icon),
            typeof(ImageSource),
            typeof(BackstageTabItem),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    /// <summary>Identifies the <see cref="Placement"/> dependency property.</summary>
    public static readonly DependencyProperty PlacementProperty =
        DependencyProperty.Register(
            nameof(Placement),
            typeof(BackstageItemPlacement),
            typeof(BackstageTabItem),
            new FrameworkPropertyMetadata(
                BackstageItemPlacement.Top,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    /// <summary>Identifies the <see cref="IsButton"/> dependency property.</summary>
    public static readonly DependencyProperty IsButtonProperty =
        DependencyProperty.Register(
            nameof(IsButton),
            typeof(bool),
            typeof(BackstageTabItem),
            new FrameworkPropertyMetadata(false, OnIsButtonChanged));

    /// <summary>Identifies the <see cref="Command"/> dependency property.</summary>
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            nameof(Command),
            typeof(ICommand),
            typeof(BackstageTabItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="CommandParameter"/> dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(
            nameof(CommandParameter),
            typeof(object),
            typeof(BackstageTabItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Click"/> routed event.</summary>
    public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(
        nameof(Click),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(BackstageTabItem));

    static BackstageTabItem()
    {
        // TabItem selects itself during PreviewGotKeyboardFocus. An action must remain
        // unselected without bouncing selection back (which also moves focus back).
        IsSelectedProperty.OverrideMetadata(typeof(BackstageTabItem),
            new FrameworkPropertyMetadata(false, (item, e) => BackstageNavigationChrome.SetIsActive(item, (bool)e.NewValue), CoerceIsSelected));
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(BackstageTabItem),
            new FrameworkPropertyMetadata(typeof(BackstageTabItem)));
        HeaderProperty.OverrideMetadata(typeof(BackstageTabItem),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsParentMeasure));
    }

    private static object CoerceIsSelected(DependencyObject d, object value) =>
        ((BackstageTabItem)d).IsButton ? false : value;

    private static void OnIsButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        d.CoerceValue(IsSelectedProperty);

    /// <summary>Raised when a <see cref="IsButton"/> item is activated (click or Enter/Space).</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>
    /// Optional glyph shown to the left of the header. Rendered as a silhouette tinted to
    /// the item's foreground (so it follows the design and the selection accent). The icon
    /// column is always reserved, so items without an icon stay aligned with those that have one.
    /// </summary>
    public ImageSource? Icon
    {
        get => (ImageSource?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>Whether this item sits at the top (default) or bottom of the nav column.</summary>
    public BackstageItemPlacement Placement
    {
        get => (BackstageItemPlacement)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>
    /// When <see langword="true"/>, this item is an ACTION rather than a page: clicking it raises
    /// <see cref="Click"/> and runs <see cref="Command"/> without selecting it (no page switch).
    /// </summary>
    public bool IsButton
    {
        get => (bool)GetValue(IsButtonProperty);
        set => SetValue(IsButtonProperty, value);
    }

    /// <summary>Command run when a <see cref="IsButton"/> item is activated.</summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Parameter passed to <see cref="Command"/>.</summary>
    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);

        // Handling the tunnelling preview marks the input handled, so the bubbling
        // MouseLeftButtonDown that TabItem uses to select this item is suppressed — the click
        // fires the action instead of switching pages.
        if (IsButton && !e.Handled)
        {
            Activate();
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (IsButton && (e.Key == Key.Enter || e.Key == Key.Space))
        {
            Activate();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private void Activate()
    {
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        if (Command is { } command && command.CanExecute(CommandParameter))
        {
            command.Execute(CommandParameter);
        }
    }

    /// <summary>Invokes an action item through the same path as mouse and keyboard input.</summary>
    internal void InvokeAction() => Activate();
}

/// <summary>
/// The nav column's items host: packs <see cref="BackstageItemPlacement.Top"/> items from the top
/// and <see cref="BackstageItemPlacement.Bottom"/> items from the bottom (Word's Account / Options
/// footer), with a subtle divider above the footer block. Used as the <c>IsItemsHost</c> panel in
/// the <see cref="Backstage"/> template so all items stay in the one <see cref="TabControl"/>
/// so changing the layout or invoking an overflow entry retains page selection and content.
/// </summary>
[System.ComponentModel.ToolboxItem(false)]
[System.ComponentModel.DesignTimeVisible(false)]
public partial class BackstageNavPanel : Panel
{
    /// <summary>Identifies the <see cref="SeparatorBrush"/> dependency property.</summary>
    public static readonly DependencyProperty SeparatorBrushProperty =
        DependencyProperty.Register(
            nameof(SeparatorBrush),
            typeof(Brush),
            typeof(BackstageNavPanel),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    // Gap left between the divider line and the first footer item so the item's hover fill
    // doesn't blend into the line.
    private const double FooterDividerGap = 9;

    private double _dividerY = -1;

    /// <summary>Brush for the 1px divider drawn above the footer block (drawn at low opacity).</summary>
    public Brush? SeparatorBrush
    {
        get => (Brush?)GetValue(SeparatorBrushProperty);
        set => SetValue(SeparatorBrushProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        if (double.IsFinite(availableSize.Width) && ItemsControl.GetItemsOwner(this) is Backstage owner && owner.NavigationMoreButton is not null)
            return MeasureNavigation(owner, availableSize);

        double childWidth = double.IsInfinity(availableSize.Width) ? double.PositiveInfinity : availableSize.Width;
        double maxWidth = 0;
        double totalHeight = 0;
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(new Size(childWidth, double.PositiveInfinity));
            maxWidth = Math.Max(maxWidth, child.DesiredSize.Width);
            totalHeight += child.DesiredSize.Height;
        }

        return new Size(double.IsInfinity(availableSize.Width) ? maxWidth : availableSize.Width, totalHeight);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (ItemsControl.GetItemsOwner(this) is Backstage owner && owner.NavigationMoreButton is not null)
            return ArrangeNavigation(owner, finalSize);

        double top = 0;
        double bottom = finalSize.Height;
        var bottomItems = new List<UIElement>();

        foreach (UIElement child in InternalChildren)
        {
            if (child is BackstageTabItem { Placement: BackstageItemPlacement.Bottom })
            {
                bottomItems.Add(child);
            }
            else
            {
                child.Arrange(new Rect(0, top, finalSize.Width, child.DesiredSize.Height));
                top += child.DesiredSize.Height;
            }
        }

        // Bottom items keep declared order: arrange from the bottom up in reverse.
        for (int i = bottomItems.Count - 1; i >= 0; i--)
        {
            UIElement child = bottomItems[i];
            bottom -= child.DesiredSize.Height;
            child.Arrange(new Rect(0, bottom, finalSize.Width, child.DesiredSize.Height));
        }

        _dividerY = bottomItems.Count > 0 ? bottom - FooterDividerGap : -1;
        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        if (_dividerY > 0 && SeparatorBrush is { } brush)
        {
            var pen = new Pen(brush, 1);
            pen.Freeze();
            double y = Math.Round(_dividerY) + 0.5; // crisp 1px line
            drawingContext.PushOpacity(0.25);
            drawingContext.DrawLine(pen, new Point(12, y), new Point(Math.Max(12, ActualWidth - 12), y));
            drawingContext.Pop();
        }
    }
}
