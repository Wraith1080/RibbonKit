using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace RibbonKit.Controls;

/// <summary>Default presentation of entries in a Backstage navigation rail.</summary>
public enum BackstageNavigationItemLayout
{
    /// <summary>Use horizontal navigation rows.</summary>
    Row,
    /// <summary>Use square tiles for entries with icons when space allows.</summary>
    IconAboveText,
}

/// <summary>Overrides the rail's default presentation for one Backstage entry.</summary>
public enum BackstageNavigationEntryLayout
{
    /// <summary>Follow the rail's presentation and icon rule.</summary>
    Auto,
    /// <summary>Use a horizontal row.</summary>
    Row,
    /// <summary>Use a square tile when space allows, including for a text-only entry.</summary>
    IconAboveText,
}

public partial class Backstage
{
    /// <summary>Identifies the <see cref="NavigationWidth"/> dependency property.</summary>
    public static readonly DependencyProperty NavigationWidthProperty = DependencyProperty.Register(
        nameof(NavigationWidth), typeof(double), typeof(Backstage),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure),
        value => value is double width && (double.IsNaN(width) || IsNavigationBound(width)));

    /// <summary>Identifies the <see cref="MinimumNavigationWidth"/> dependency property.</summary>
    public static readonly DependencyProperty MinimumNavigationWidthProperty = DependencyProperty.Register(
        nameof(MinimumNavigationWidth), typeof(double), typeof(Backstage),
        new FrameworkPropertyMetadata(160d, FrameworkPropertyMetadataOptions.AffectsMeasure),
        value => value is double width && IsNavigationBound(width));

    /// <summary>Identifies the <see cref="MaximumNavigationWidth"/> dependency property.</summary>
    public static readonly DependencyProperty MaximumNavigationWidthProperty = DependencyProperty.Register(
        nameof(MaximumNavigationWidth), typeof(double), typeof(Backstage),
        new FrameworkPropertyMetadata(320d, FrameworkPropertyMetadataOptions.AffectsMeasure),
        value => value is double width && IsNavigationBound(width));

    /// <summary>Identifies the <see cref="NavigationItemLayout"/> dependency property.</summary>
    public static readonly DependencyProperty NavigationItemLayoutProperty = DependencyProperty.Register(
        nameof(NavigationItemLayout), typeof(BackstageNavigationItemLayout), typeof(Backstage),
        new FrameworkPropertyMetadata(BackstageNavigationItemLayout.Row, OnNavigationLayoutChanged),
        value => value is BackstageNavigationItemLayout.Row or BackstageNavigationItemLayout.IconAboveText);

    /// <summary>Identifies the <see cref="MinimumVisibleSquareItems"/> dependency property.</summary>
    public static readonly DependencyProperty MinimumVisibleSquareItemsProperty = DependencyProperty.Register(
        nameof(MinimumVisibleSquareItems), typeof(int), typeof(Backstage),
        new FrameworkPropertyMetadata(2, OnNavigationLayoutChanged), value => (int)value >= 1);

    /// <summary>Gets or sets the preferred rail width in DIPs. Auto uses the design baseline and the visible captions.</summary>
    [Category("Layout"), TypeConverter(typeof(LengthConverter))]
    public double NavigationWidth
    {
        get => (double)GetValue(NavigationWidthProperty);
        set => SetValue(NavigationWidthProperty, value);
    }

    /// <summary>Gets or sets the preferred lower width bound in DIPs. A narrow host can temporarily use less.</summary>
    [Category("Layout")]
    public double MinimumNavigationWidth
    {
        get => (double)GetValue(MinimumNavigationWidthProperty);
        set => SetValue(MinimumNavigationWidthProperty, value);
    }

    /// <summary>Gets or sets the preferred upper width bound in DIPs. A larger minimum takes precedence.</summary>
    [Category("Layout")]
    public double MaximumNavigationWidth
    {
        get => (double)GetValue(MaximumNavigationWidthProperty);
        set => SetValue(MaximumNavigationWidthProperty, value);
    }

    /// <summary>Gets or sets the default presentation of entries in rail-based Backstage designs.</summary>
    [Category("Layout")]
    public BackstageNavigationItemLayout NavigationItemLayout
    {
        get => (BackstageNavigationItemLayout)GetValue(NavigationItemLayoutProperty);
        set => SetValue(NavigationItemLayoutProperty, value);
    }

    /// <summary>Gets or sets the number of square entries that should fit beside More before the rail falls back to rows.</summary>
    [Category("Layout")]
    public int MinimumVisibleSquareItems
    {
        get => (int)GetValue(MinimumVisibleSquareItemsProperty);
        set => SetValue(MinimumVisibleSquareItemsProperty, value);
    }

    private ColumnDefinition? _navigationColumn;
    private Border? _navigationRail;
    private BackstageNavPanel? _navigationPanel;
    private Popup? _navigationPopup;
    private IReadOnlyList<BackstageTabItem> _navigationOverflow = [];
    private double _naturalNavigationWidth;
    private DispatcherOperation? _refreshNavigationWidth;

    private static readonly DependencyProperty NavigationDesignWidthProperty = DependencyProperty.Register(
        "NavigationDesignWidth", typeof(GridLength), typeof(Backstage),
        new FrameworkPropertyMetadata(GridLength.Auto, FrameworkPropertyMetadataOptions.AffectsMeasure));

    internal BackstageMoreButton? NavigationMoreButton { get; private set; }

    private static bool IsNavigationBound(double width) => width > 0 && double.IsFinite(width);

    private static void OnNavigationLayoutChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        => ((Backstage)sender)._navigationPanel?.InvalidateMeasure();

    private void ApplyNavigationTemplate()
    {
        CloseNavigationMenu();
        if (NavigationMoreButton is { } previous) previous.Click -= OnNavigationMoreClick;
        _navigationColumn = GetTemplateChild("NavColumnDef") as ColumnDefinition;
        _navigationRail = GetTemplateChild("NavColumn") as Border;
        BindingOperations.ClearBinding(this, NavigationDesignWidthProperty);
        if (_navigationColumn is { } column)
            BindingOperations.SetBinding(this, NavigationDesignWidthProperty, new Binding(nameof(column.Width)) { Source = column });
        _navigationPanel = null;
        _naturalNavigationWidth = 0;
        foreach (var item in Items.OfType<BackstageTabItem>())
        {
            if (item.IsNavigationOverflowed) BackstageNavigationChrome.SetIsOverflowed(item, false);
            if (BackstageNavigationChrome.GetIsSquare(item)) BackstageNavigationChrome.SetIsSquare(item, false);
            if (BackstageNavigationChrome.GetIsCenteredRow(item)) BackstageNavigationChrome.SetIsCenteredRow(item, false);
        }
        _navigationOverflow = [];
        NavigationMoreButton = GetTemplateChild("PART_NavigationMore") as BackstageMoreButton;
        if (NavigationMoreButton is { } button) button.Click += OnNavigationMoreClick;
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size constraint)
    {
        MeasureNavigationWidth(constraint);
        return base.MeasureOverride(constraint);
    }

    private void MeasureNavigationWidth(Size constraint)
    {
        if (_navigationColumn is not { } column || _navigationRail is not { } rail
            || GetValue(NavigationDesignWidthProperty) is not GridLength { IsAbsolute: true } designWidth) return;

        var grid = VisualTreeHelper.GetParent(rail) as Grid;
        double requested = double.IsNaN(NavigationWidth)
            ? Math.Max(designWidth.Value, _naturalNavigationWidth)
            : NavigationWidth;

        double width = Math.Clamp(requested, MinimumNavigationWidth, Math.Max(MinimumNavigationWidth, MaximumNavigationWidth));
        if (double.IsFinite(constraint.Width))
        {
            double available = constraint.Width;
            if (grid is not null)
                available = Math.Max(0, available - grid.Margin.Left - grid.Margin.Right);
            width = Math.Min(width, available - Math.Min(240, available / 2));
        }

        // Keep the template's Width (and its theme trigger or resource) as
        // the design baseline. Only the measured column is constrained.
        if (column.MinWidth != width) column.MinWidth = width;
        if (column.MaxWidth != width) column.MaxWidth = width;
    }

    internal void UpdateNaturalNavigationWidth(BackstageNavPanel panel, double width)
    {
        _navigationPanel = panel;
        if (!double.IsNaN(NavigationWidth) || _navigationRail is not { } rail) return;

        // Include the template's borders and horizontal spacing around the captions.
        for (DependencyObject? element = panel; element is FrameworkElement frame;
            element = VisualTreeHelper.GetParent(frame))
        {
            width += frame.Margin.Left + frame.Margin.Right;
            if (frame is Border border)
                width += border.Padding.Left + border.Padding.Right + border.BorderThickness.Left + border.BorderThickness.Right;
            if (ReferenceEquals(frame, rail)) break;
        }

        if (Math.Abs(width - _naturalNavigationWidth) < 0.01) return;
        _naturalNavigationWidth = width;
        if (_refreshNavigationWidth is { Status: DispatcherOperationStatus.Pending }) return;

        // Let this measure finish before updating the fixed-width column. It can
        // otherwise absorb caption changes without invalidating the Backstage.
        _refreshNavigationWidth = Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            _refreshNavigationWidth = null;
            if (ReferenceEquals(_navigationPanel, panel) && double.IsNaN(NavigationWidth)) InvalidateMeasure();
        }));
    }

    internal void SetNavigationOverflow(IReadOnlyList<BackstageTabItem> items)
    {
        if (_navigationOverflow.SequenceEqual(items)) return;
        CloseNavigationMenu();
        _navigationOverflow = items;
        if (NavigationMoreButton is { } button)
            button.Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Hidden;
        (UIElementAutomationPeer.FromElement(this) as RibbonKit.Automation.BackstageAutomationPeer)?.InvalidateRegions();
    }

    internal bool CloseNavigationMenu()
    {
        if (_navigationPopup is not { IsOpen: true } popup) return false;
        if (NavigationMoreButton is { } button) BackstageNavigationChrome.SetIsActive(button, false);
        popup.IsOpen = false;
        return true;
    }

    private void OnNavigationMoreClick(object sender, RoutedEventArgs e)
    {
        if (_navigationOverflow.Count == 0 || NavigationMoreButton is not { } button) return;
        if (CloseNavigationMenu()) return;

        var popup = new Popup
        {
            FlowDirection = FlowDirection,
            StaysOpen = true,
            AllowsTransparency = true,
        };
        Ribbon.SetDensity(popup, Ribbon.GetDensity(this));
        var menu = new StackPanel();
        KeyboardNavigation.SetTabNavigation(menu, KeyboardNavigationMode.Cycle);
        var surface = new PopupBorder { Margin = new Thickness(4, 2, 8, 8),
            UseLayoutRounding = true, SnapsToDevicePixels = true };
        var chrome = new Border { Padding = new Thickness(4), BorderThickness = new Thickness(1) };
        chrome.SetResourceReference(Border.BackgroundProperty, "RibbonKit.Brushes.Ribbon.ContentBackground");
        chrome.SetResourceReference(Border.BorderBrushProperty, "RibbonKit.Brushes.Popup.Border");
        chrome.SetResourceReference(Border.CornerRadiusProperty, "RibbonKit.Metrics.PopupCornerRadius");
        RenderOptions.SetClearTypeHint(chrome, ClearTypeHint.Enabled);
        TextOptions.SetTextFormattingMode(chrome, TextFormattingMode.Display);
        chrome.Child = new ScrollViewer { Content = menu, Focusable = false,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        // Keep the rows out of the shadow's intermediate bitmap. The opaque card
        // and its text are drawn directly at the popup's monitor DPI.
        var shadow = new Border { IsHitTestVisible = false };
        shadow.SetBinding(Border.BackgroundProperty, new Binding(nameof(Border.Background)) { Source = chrome });
        shadow.SetBinding(Border.CornerRadiusProperty, new Binding(nameof(Border.CornerRadius)) { Source = chrome });
        shadow.SetResourceReference(EffectProperty, "RibbonKit.Effects.PopupShadow");
        surface.Child = new Grid { Children = { shadow, chrome } };
        popup.Child = surface;
        RibbonOverflowMenu.ConfigurePopup(button, popup, alignBottom: true);
        var dismiss = new PopupDismissHelper(button, () => popup, () =>
        {
            if (ReferenceEquals(_navigationPopup, popup)) CloseNavigationMenu();
        });
        surface.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
            {
                args.Handled = dismiss.TryDismissTopmostForEscape();
                return;
            }
            var direction = args.Key switch
            {
                Key.Up => FocusNavigationDirection.Previous,
                Key.Down => FocusNavigationDirection.Next,
                Key.Home => FocusNavigationDirection.First,
                Key.End => FocusNavigationDirection.Last,
                _ => (FocusNavigationDirection?)null,
            };
            if (direction is not { } move) return;
            var target = move is FocusNavigationDirection.First or FocusNavigationDirection.Last
                ? menu : Keyboard.FocusedElement as UIElement;
            args.Handled = target?.MoveFocus(new TraversalRequest(move)) == true;
        };
        bool hasTop = _navigationOverflow.Any(item => item.Placement == BackstageItemPlacement.Top);
        bool dividerAdded = false;
        foreach (var item in _navigationOverflow)
        {
            if (hasTop && !dividerAdded && item.Placement == BackstageItemPlacement.Bottom)
            {
                var divider = new Border { Height = 1, Margin = new Thickness(10, 4, 10, 4) };
                divider.SetResourceReference(Border.BackgroundProperty, "RibbonKit.Brushes.Group.Separator");
                menu.Children.Add(divider);
                dividerAdded = true;
            }

            var row = new RibbonMenuItem();
            if (item.Header is UIElement header)
                row.Header = AutomationProperties.GetName(item) is { Length: > 0 } name ? name
                    : header is TextBlock text ? text.Text
                    : UIElementAutomationPeer.CreatePeerForElement(header)?.GetName() ?? string.Empty;
            else
            {
                row.SetBinding(RibbonMenuItem.HeaderProperty, new Binding(nameof(item.Header)) { Source = item });
                var headerContent = new ContentPresenter();
                headerContent.SetBinding(ContentPresenter.ContentProperty, new Binding(nameof(item.Header)) { Source = item });
                headerContent.SetBinding(ContentPresenter.ContentTemplateProperty, new Binding(nameof(item.HeaderTemplate)) { Source = item });
                row.Content = headerContent;
            }
            row.SetBinding(IsEnabledProperty, new Binding(nameof(item.IsEnabled)) { Source = item });
            row.SetBinding(RibbonMenuItem.IconProperty, new Binding(nameof(item.Icon)) { Source = item });
            row.Click += (_, _) => ActivateOverflowItem(item);
            menu.Children.Add(row);
        }

        popup.Opened += (_, _) =>
        {
            dismiss.OnOpened();
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (popup.IsOpen) menu.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            }));
        };
        popup.Closed += (_, _) =>
        {
            dismiss.Dispose();
            if (!ReferenceEquals(_navigationPopup, popup)) return;
            _navigationPopup = null;
            BackstageNavigationChrome.SetIsActive(button, false);
            if (!dismiss.DismissedByOutsidePress && IsVisible && button.IsVisible && !IsKeyboardFocusWithin
                && PresentationSource.FromVisual(button)?.RootVisual is not Window { IsActive: false }) button.Focus();
        };
        _navigationPopup = popup;
        BackstageNavigationChrome.SetIsActive(button, true);
        popup.IsOpen = true;
    }

    private void ActivateOverflowItem(BackstageTabItem item)
    {
        CloseNavigationMenu();
        if (!item.IsEnabled || !item.IsVisible || !ReferenceEquals(ItemsControlFromItemContainer(item), this)) return;
        if (item.IsButton) item.InvokeAction();
        else
        {
            item.SetCurrentValue(System.Windows.Controls.Primitives.Selector.IsSelectedProperty, true);
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (IsVisible && item.IsSelected && !item.IsNavigationOverflowed) item.Focus();
            }));
        }
    }
}

// More is styled as a navigation action but lives outside the selectable items.
internal sealed class BackstageMoreButton : BackstageTabItem
{
    public BackstageMoreButton() => IsButton = true;

    protected override AutomationPeer OnCreateAutomationPeer() => new MoreButtonAutomationPeer(this);

    private sealed class MoreButtonAutomationPeer(BackstageMoreButton owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
        protected override string GetClassNameCore() => nameof(Button);
        protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name
            ? name : owner.Header?.ToString() ?? string.Empty;

        public override object? GetPattern(PatternInterface patternInterface) =>
            patternInterface == PatternInterface.Invoke ? this : base.GetPattern(patternInterface);

        void IInvokeProvider.Invoke()
        {
            if (!IsEnabled()) throw new ElementNotEnabledException();
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(owner.InvokeAction));
        }
    }
}

public partial class BackstageTabItem
{
    /// <summary>Identifies the <see cref="NavigationLayout"/> dependency property.</summary>
    public static readonly DependencyProperty NavigationLayoutProperty = DependencyProperty.Register(
        nameof(NavigationLayout), typeof(BackstageNavigationEntryLayout), typeof(BackstageTabItem),
        new FrameworkPropertyMetadata(BackstageNavigationEntryLayout.Auto, FrameworkPropertyMetadataOptions.AffectsParentMeasure),
        value => value is BackstageNavigationEntryLayout.Auto or BackstageNavigationEntryLayout.Row or BackstageNavigationEntryLayout.IconAboveText);

    /// <summary>Gets or sets the presentation override for this entry in a Backstage navigation rail.</summary>
    [Category("Layout")]
    public BackstageNavigationEntryLayout NavigationLayout
    {
        get => (BackstageNavigationEntryLayout)GetValue(NavigationLayoutProperty);
        set => SetValue(NavigationLayoutProperty, value);
    }

    internal bool IsNavigationOverflowed => BackstageNavigationChrome.GetIsOverflowed(this);
}

// Template-only state. The original tab stays in the item generator when its
// header moves into More, so no page content or selection bindings are cloned.
internal static class BackstageNavigationChrome
{
    internal static readonly DependencyProperty IsActiveProperty = DependencyProperty.RegisterAttached(
        "IsActive", typeof(bool), typeof(BackstageNavigationChrome), new FrameworkPropertyMetadata(false));
    internal static readonly DependencyProperty IsSquareProperty = DependencyProperty.RegisterAttached(
        "IsSquare", typeof(bool), typeof(BackstageNavigationChrome), new FrameworkPropertyMetadata(false));
    internal static readonly DependencyProperty SquareTileMetricsProperty = DependencyProperty.RegisterAttached(
        "SquareTileMetrics", typeof(BackstageSquareTileMetrics), typeof(BackstageNavigationChrome),
        new FrameworkPropertyMetadata(BackstageSquareTileMetrics.FromWidth(200)));
    internal static readonly DependencyProperty IsCenteredRowProperty = DependencyProperty.RegisterAttached(
        "IsCenteredRow", typeof(bool), typeof(BackstageNavigationChrome), new FrameworkPropertyMetadata(false));
    internal static readonly DependencyProperty IsOverflowedProperty = DependencyProperty.RegisterAttached(
        "IsOverflowed", typeof(bool), typeof(BackstageNavigationChrome), new FrameworkPropertyMetadata(false));

    public static bool GetIsActive(DependencyObject item) => (bool)item.GetValue(IsActiveProperty);
    public static void SetIsActive(DependencyObject item, bool value) => item.SetValue(IsActiveProperty, value);
    public static bool GetIsSquare(DependencyObject item) => (bool)item.GetValue(IsSquareProperty);
    public static void SetIsSquare(DependencyObject item, bool value) => item.SetValue(IsSquareProperty, value);
    public static BackstageSquareTileMetrics GetSquareTileMetrics(DependencyObject item) =>
        (BackstageSquareTileMetrics)item.GetValue(SquareTileMetricsProperty);
    public static void SetSquareTileMetrics(DependencyObject item, BackstageSquareTileMetrics value) =>
        item.SetValue(SquareTileMetricsProperty, value);
    public static bool GetIsCenteredRow(DependencyObject item) => (bool)item.GetValue(IsCenteredRowProperty);
    public static void SetIsCenteredRow(DependencyObject item, bool value) => item.SetValue(IsCenteredRowProperty, value);
    public static bool GetIsOverflowed(DependencyObject item) => (bool)item.GetValue(IsOverflowedProperty);
    public static void SetIsOverflowed(DependencyObject item, bool value) => item.SetValue(IsOverflowedProperty, value);
}

internal readonly record struct BackstageSquareTileMetrics(double IconSize, double SelectionWidth, double SelectionHeight)
{
    public double SelectionRadius => SelectionWidth / 2;

    internal static BackstageSquareTileMetrics FromWidth(double width)
    {
        // Match the approved 56-DIP artwork and 6 x 56 marker on the 200-DIP rail.
        double scale = width / 200;
        double height = Math.Round(56 * scale);
        // Leave room for the caption and padding on narrow custom rails.
        double iconSize = Math.Min(height, Math.Max(8, width - 60));
        return new BackstageSquareTileMetrics(iconSize, Math.Max(2, Math.Round(6 * scale)), height);
    }
}
