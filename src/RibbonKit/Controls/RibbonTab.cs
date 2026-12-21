using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using RibbonKit.Animation;

namespace RibbonKit.Controls;

/// <summary>Controls where a contextual tab appears in the visible tab strip.</summary>
public enum RibbonContextualTabPlacement
{
    /// <summary>Uses the authored or merged order.</summary>
    Original,
    /// <summary>Places the tab before the other visible tabs.</summary>
    First,
    /// <summary>Places the tab after the other visible tabs.</summary>
    Last,
    /// <summary>Uses <see cref="RibbonTab.ContextualIndex"/>.</summary>
    Custom,
}

/// <summary>
/// A ribbon tab. Its header renders in the tab strip; its <see cref="Groups"/> render
/// in the groups row when the tab is selected. Declare groups directly as content:
/// <code language="xaml">
/// &lt;rk:RibbonTab Header="Home"&gt;
///     &lt;rk:RibbonGroup Header="Clipboard"&gt; ... &lt;/rk:RibbonGroup&gt;
/// &lt;/rk:RibbonTab&gt;
/// </code>
/// </summary>
[ContentProperty(nameof(Groups))]
public class RibbonTab : TabItem
{
    private static readonly DependencyPropertyKey GroupsPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(Groups),
            typeof(ObservableCollection<RibbonGroup>),
            typeof(RibbonTab),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the read-only <see cref="Groups"/> dependency property.</summary>
    public static readonly DependencyProperty GroupsProperty = GroupsPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsBackstageActivePropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsBackstageActive),
            typeof(bool),
            typeof(RibbonTab),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the read-only <see cref="IsBackstageActive"/> dependency property.</summary>
    public static readonly DependencyProperty IsBackstageActiveProperty =
        IsBackstageActivePropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="IsContextual"/> dependency property.</summary>
    public static readonly DependencyProperty IsContextualProperty =
        DependencyProperty.Register(
            nameof(IsContextual),
            typeof(bool),
            typeof(RibbonTab),
            new FrameworkPropertyMetadata(false, OnIsContextualChanged));

    /// <summary>Identifies the <see cref="ContextualPlacement"/> dependency property.</summary>
    public static readonly DependencyProperty ContextualPlacementProperty = DependencyProperty.Register(
        nameof(ContextualPlacement), typeof(RibbonContextualTabPlacement), typeof(RibbonTab),
        new FrameworkPropertyMetadata(RibbonContextualTabPlacement.Original, OnPresentationOrderChanged),
        value => Enum.IsDefined((RibbonContextualTabPlacement)value));

    /// <summary>Identifies the <see cref="ContextualIndex"/> dependency property.</summary>
    public static readonly DependencyProperty ContextualIndexProperty = DependencyProperty.Register(
        nameof(ContextualIndex), typeof(int), typeof(RibbonTab),
        new FrameworkPropertyMetadata(0, OnPresentationOrderChanged), value => (int)value >= 0);

    /// <summary>Identifies the <see cref="ContextualColor"/> dependency property.</summary>
    public static readonly DependencyProperty ContextualColorProperty =
        DependencyProperty.Register(
            nameof(ContextualColor),
            typeof(Brush),
            typeof(RibbonTab),
            new FrameworkPropertyMetadata(null, OnContextualAppearanceChanged));

    /// <summary>Identifies the <see cref="ContextualSelectionBrush"/> dependency property.</summary>
    public static readonly DependencyProperty ContextualSelectionBrushProperty =
        DependencyProperty.Register(nameof(ContextualSelectionBrush), typeof(Brush), typeof(RibbonTab),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsModal"/> dependency property.</summary>
    public static readonly DependencyProperty IsModalProperty =
        DependencyProperty.Register(
            nameof(IsModal),
            typeof(bool),
            typeof(RibbonTab),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="CanClose"/> dependency property.</summary>
    public static readonly DependencyProperty CanCloseProperty =
        DependencyProperty.Register(
            nameof(CanClose),
            typeof(bool),
            typeof(RibbonTab),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="CloseButtonText"/> dependency property.</summary>
    public static readonly DependencyProperty CloseButtonTextProperty =
        DependencyProperty.Register(
            nameof(CloseButtonText),
            typeof(string),
            typeof(RibbonTab),
            new FrameworkPropertyMetadata(null));

    private static readonly DependencyPropertyKey ContextualBrushPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(ContextualBrush),
            typeof(Brush),
            typeof(RibbonTab),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the read-only <see cref="ContextualBrush"/> dependency property.</summary>
    public static readonly DependencyProperty ContextualBrushProperty = ContextualBrushPropertyKey.DependencyProperty;

    static RibbonTab()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(RibbonTab),
            new FrameworkPropertyMetadata(typeof(RibbonTab)));
        VisibilityProperty.OverrideMetadata(typeof(RibbonTab),
            new FrameworkPropertyMetadata(Visibility.Visible, OnPresentationOrderChanged));
    }

    /// <summary>Initializes a new tab with an empty <see cref="Groups"/> collection.</summary>
    public RibbonTab()
    {
        var groups = new ObservableCollection<RibbonGroup>();
        SetValue(GroupsPropertyKey, groups);

        // The tab's TabControl content is a host ItemsControl whose panel is the
        // adaptive RibbonGroupsPanel. Users interact only with the Groups collection.
        Content = new RibbonGroupsHost { ItemsSource = groups };
        IsVisibleChanged += OnIsVisibleChanged;
    }

    /// <summary>The groups shown in the ribbon when this tab is selected.</summary>
    public ObservableCollection<RibbonGroup> Groups =>
        (ObservableCollection<RibbonGroup>)GetValue(GroupsProperty);

    /// <summary>
    /// Gets whether Backstage currently owns the exposed tab strip. The tab keeps its logical
    /// selection while this is true, but its template renders the unselected header chrome.
    /// </summary>
    public bool IsBackstageActive => (bool)GetValue(IsBackstageActiveProperty);

    internal void SetBackstageActive(bool value) =>
        SetValue(IsBackstageActivePropertyKey, value);

    /// <summary>
    /// Marks this as a contextual tab (e.g. "Picture Format"): the header renders with
    /// an accent tint. Show and hide it by setting <see cref="UIElement.Visibility"/>
    /// from application state; the ribbon moves selection to the first visible tab
    /// when a selected contextual tab disappears.
    /// </summary>
    public bool IsContextual
    {
        get => (bool)GetValue(IsContextualProperty);
        set => SetValue(IsContextualProperty, value);
    }

    /// <summary>Gets or sets the displayed position of a contextual tab. The default is Original.
    /// Tabs assigned to First or Last keep their relative authored or merged order.</summary>
    public RibbonContextualTabPlacement ContextualPlacement
    {
        get => (RibbonContextualTabPlacement)GetValue(ContextualPlacementProperty);
        set => SetValue(ContextualPlacementProperty, value);
    }

    /// <summary>Gets or sets the nonnegative, zero-based visible position for Custom placement,
    /// in logical reading order. Positions are clamped between First and Last tabs. Equal indices
    /// keep the tabs in their relative authored or merged order.</summary>
    public int ContextualIndex
    {
        get => (int)GetValue(ContextualIndexProperty);
        set => SetValue(ContextualIndexProperty, value);
    }

    internal event EventHandler? PresentationOrderChanged;

    /// <summary>
    /// The color that tints this contextual tab (like Office's per-tool-group color).
    /// In the 2024 theme it colors the header text — muted when unselected, full when
    /// selected — and the selection underline; flatter themes (2019/2013) color the
    /// header text. Crystal derives reflective header, rim and marker paint from a solid
    /// color; other brush types retain the ordinary contextual renderer.
    /// When left unset on a contextual tab, the scoped theme accent is used.
    /// Has no effect unless <see cref="IsContextual"/> is <see langword="true"/>.
    /// </summary>
    public Brush? ContextualColor
    {
        get => (Brush?)GetValue(ContextualColorProperty);
        set => SetValue(ContextualColorProperty, value);
    }

    /// <summary>
    /// The effective contextual tint the template renders: <see cref="ContextualColor"/>
    /// when set, otherwise the scoped theme accent, including live palette changes. This
    /// is what the control template binds to, so a contextual tab is never left with an
    /// unset (invisible) header color.
    /// </summary>
    public Brush? ContextualBrush => (Brush?)GetValue(ContextualBrushProperty);

    /// <summary>
    /// Optional brush for this contextual tab's selection marker. When null, the marker uses
    /// <see cref="ContextualBrush"/>, or Crystal's reflective treatment of that color.
    /// Does not change the header text or ordinary tab markers.
    /// </summary>
    public Brush? ContextualSelectionBrush
    {
        get => (Brush?)GetValue(ContextualSelectionBrushProperty);
        set => SetValue(ContextualSelectionBrushProperty, value);
    }

    /// <summary>
    /// Marks this as a <b>modal</b> tab — a Print-Preview-style mode that, while active, hides
    /// every other tab and the application (File) button, and blocks minimizing the ribbon and
    /// opening the backstage. Setting this property only declares the tab as eligible; the
    /// application enters and leaves the mode with <see cref="Ribbon.EnterModal"/> and
    /// <see cref="Ribbon.ExitModal()"/>.
    /// </summary>
    public bool IsModal
    {
        get => (bool)GetValue(IsModalProperty);
        set => SetValue(IsModalProperty, value);
    }

    /// <summary>
    /// Whether a close affordance appears at the end of the tab strip while this tab is modal,
    /// letting the user leave the mode. Default <see langword="true"/>. Set to
    /// <see langword="false"/> for a mode only the application can end.
    /// Ignored unless <see cref="IsModal"/> is <see langword="true"/>.
    /// </summary>
    public bool CanClose
    {
        get => (bool)GetValue(CanCloseProperty);
        set => SetValue(CanCloseProperty, value);
    }

    /// <summary>
    /// Optional label for the modal close affordance (Word's Print Preview reads
    /// "Close Print Preview"). When <see langword="null"/> the button shows a bare × glyph.
    /// </summary>
    public string? CloseButtonText
    {
        get => (string?)GetValue(CloseButtonTextProperty);
        set => SetValue(CloseButtonTextProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateContextualBrush();
    }

    private static void OnContextualAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RibbonTab)d).UpdateContextualBrush();

    private static void OnIsContextualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        OnContextualAppearanceChanged(d, e);
        OnPresentationOrderChanged(d, e);
    }

    private static void OnPresentationOrderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RibbonTab)d).PresentationOrderChanged?.Invoke(d, EventArgs.Empty);

    internal void UpdateContextualBrush()
    {
        // Prefer the explicit color; fall back to the theme accent so a contextual tab
        // is never rendered with an unset (invisible) header color.
        Brush? brush = ContextualColor;
        if (brush is null && IsContextual)
        {
            brush = ContextualMaterial.GetAccentBrush(this) ?? TryFindResource("RibbonKit.Brushes.Accent") as Brush;
        }

        SetValue(ContextualBrushPropertyKey, brush);
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        // A contextual tab appearing (its context activated) fades + slides its header in.
        if (IsContextual && e.NewValue is true)
        {
            RibbonMotion.PlayOpen(this, RibbonAnimationAction.ContextualTab, RibbonSlideFrom.Top);
        }
    }

    /// <summary>
    /// Double-clicking a tab header toggles ribbon minimize mode, matching Office.
    /// </summary>
    protected override void OnMouseDoubleClick(MouseButtonEventArgs e)
    {
        base.OnMouseDoubleClick(e);

        // A modal tab owns the whole ribbon, so double-click must not minimize it away. The
        // ribbon reverts the change anyway; stopping here keeps the gesture from flickering.
        if (e.ChangedButton == MouseButton.Left && FindAncestorRibbon() is { IsModal: false, CanUserMinimizeRibbon: true } ribbon)
        {
            ribbon.SetCurrentValue(Ribbon.IsMinimizedProperty, !ribbon.IsMinimized);
            e.Handled = true;
        }
    }

    private Ribbon? FindAncestorRibbon()
    {
        DependencyObject? node = this;
        while (node is not null and not Ribbon)
        {
            node = VisualTreeHelper.GetParent(node);
        }

        return node as Ribbon;
    }
}
