using System.ComponentModel;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

/// <summary>A native dockable ribbon; all dimensions are measured by the library.</summary>
[DefaultProperty(nameof(Tabs)), DefaultEvent(nameof(SelectedTabChanged))]
[Designer("RibbonKit.WinForms.Design.RibbonControlDesigner, RibbonKit.WinForms.Design")]
public partial class RibbonControl : Control, ISupportInitialize
{
    internal bool PopupOnly;
    private readonly RibbonLayoutEngine _engine = new();
    private readonly RibbonRenderer _defaultRenderer = new RibbonOffice2024Renderer();
    private readonly RibbonInputFilter _input;
    private readonly RibbonPopupManager _popups;
    private readonly RibbonEditorManager _editors;
    private readonly RibbonGalleryStripManager _galleryStrips;
    private readonly RibbonScreenTipManager _screenTips;
    private readonly int _threadId = Environment.CurrentManagedThreadId;
    private RibbonLayoutSnapshot _snapshot = new();
    private RibbonTab? _selectedTab;
    private RibbonTheme _theme = RibbonThemes.Office2024Light;
    private RibbonTheme _notifiedTheme = RibbonThemes.Office2024Light;
    private RibbonTheme _applicationTheme = RibbonThemes.Office2024Light;
    private RibbonBuiltInTheme? _builtInTheme;
    private bool _darkMode;
    private Color _accentColor = Color.Empty;
    private bool _isTitleBarAccented;
    private RibbonRenderer? _renderer;
    private RibbonElement? _focused, _hot, _pressed;
    private bool _focusedDropDown, _hotDropDown, _pressedDropDown;
    private TargetKind? _hotScroll, _pressedScroll;
    private Control? _priorFocus;
    private int _tabOffset, _bodyOffset, _updateDepth, _fallbackTabIndex = -1;
    private bool _layoutDirty = true, _disposing, _keyTips, _topTips, _keyboardFocusCues;
    private string _keyPrefix = "";
    /// <summary>Initializes a RibbonControl instance.</summary>
    public RibbonControl()
    {
        Tabs = new(this);
        QuickAccessItems = new(this);
        QuickAccessOverflow = new(this);
        FileMenu = RibbonFileMenuDefaults.Create();
        FileMenu.Parent = this;
        ApplicationMenu = new() { DefaultTextKey = "ApplicationMenu", Parent = this };
        Backstage = new() { DefaultTextKey = "Backstage" };
        Backstage.Parent = this;
        MessageBar = new() { DefaultTextKey = "Messages", Parent = this };
        CommandCatalog = new(this) { DefaultTextKey = "ApplicationCommands", Parent = this };
        _simplified = new(this);
        _modalClose = new() { DefaultTextKey = "Close", KeyTip = "X" };
        _modalClose.Parent = this;
        _modalClose.Click += (_, _) => ExitModalByUser(RibbonModalReason.CloseButton);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Top;
        TabStop = true;
        _popups = new(this);
        _editors = new(this);
        _galleryStrips = new(this);
        _screenTips = new(this);
        _input = new(this);
        RibbonLocalization.Changed += OnLocalizationChanged;
        UpdateHeight();
    }
    /// <summary>Gets the stable, owned tab collection.</summary>
    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public RibbonTabCollection Tabs
    {
        get;
    }
    /// <summary>Gets or selects a visible, enabled tab belonging to this ribbon.</summary>
    [Bindable(true), Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonTab? SelectedTab
    {
        get => _selectedTab;
        set
        {
            VerifyAccess();
            if (value is not null && (!GetPresentedTabs().Contains(value) || !value.Visible || !value.EffectiveEnabled))
                throw new ArgumentException("Select a visible, enabled tab belonging to this ribbon.", nameof(value));
            if (IsBackstageOpen && BackstageKeepsHeaders && value is not null && !CloseBackstage(false, animate: false)) return;
            if (ReferenceEquals(_selectedTab, value))
                return;
            if (AnimationLevel != RibbonAnimationLevel.None && _motion?.Changing != true && _updateDepth == 0 && (!IsMinimized || _motion?.CanCoalesceHeaderSelection == true) && value is not null && _selectedTab is not null)
            { Motion.Change(false, () => SelectedTab = value, tabContents: true); return; }
            SettleMotion();
            _popups.CloseAll(false);
            _screenTips.Cancel();
            _selectedTab = value;
            _bodyOffset = 0;
            _layoutDirty = true;
            if (RibbonEditorMetrics.HasHeightOverride(_theme) || _theme.CommandContentVerticalPadding is not null) { _engine.Clear(); UpdateHeight(); }
            if (_focused is not RibbonTab)
            {
                _focused = value;
                _focusedDropDown = false;
            }
            SyncEditors();
            Invalidate();
            SelectedTabChanged?.Invoke(this, EventArgs.Empty);
            AccessibilityChanged();
        }
    }
    /// <summary>Occurs after the selected tab changes.</summary>
    public event EventHandler? SelectedTabChanged;
    /// <summary>Gets the effective immutable palette and logical metrics. Assignment supplies the application theme and clears BuiltInTheme.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonTheme Theme
    {
        get => _theme; set
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(value);
            if (!Enum.IsDefined(value.HeaderPresentation)) throw new ArgumentOutOfRangeException(nameof(value));
            if (!Enum.IsDefined(value.WindowCornerPreference)) throw new ArgumentOutOfRangeException(nameof(value));
            RibbonAccentStateSettings.Validate(value.AccentStates);
            RibbonAccentStateSettings.Validate(value.OptionsButtonAccentStates);
            RibbonFileButtonAppearanceSettings.Validate(value.FileButtonAppearance);
            RibbonMenuMetrics.Validate(value);
            RibbonEditorMetrics.Validate(value);
            RibbonIllustratedMenuMetrics.Validate(value);
            RibbonCommandSplitMetrics.Validate(value);
            RibbonCommandContentMetrics.Validate(value);
            RibbonApplicationMenuMetrics.Validate(value);
            RibbonChromeMetrics.Validate(value);
            RibbonHeaderMetrics.Validate(value);
            RibbonSharedEffectMetrics.Validate(value);
            RibbonGalleryMetrics.Validate(value);
            RibbonBackstageMetrics.Validate(value);
            RibbonTipMetrics.Validate(value);
            RibbonMessageAppearanceSettings.Validate(value.MessageAppearance);
            RibbonCaptionMetrics.Validate(value);
            RibbonFrameMetrics.Validate(value);
            if ((!value.PopupBackground.IsEmpty && value.PopupBackground.A != 255) ||
                (!value.EditorBackground.IsEmpty && value.EditorBackground.A != 255) ||
                (!value.DisabledEditorBackground.IsEmpty && value.DisabledEditorBackground.A != 255) ||
                (!value.TitleBarBackground.IsEmpty && value.TitleBarBackground.A != 255))
                throw new ArgumentException("Popup, native editor and title-bar colors must be opaque or Empty.", nameof(value));
            foreach (var fill in new[] { value.BodyBackground, value.BackgroundFill, value.PopupBackgroundFill, value.QuickAccessBackgroundFill, value.TitleBarBackgroundFill, value.BackstageNavigationBackgroundFill })
                if (fill is { } opaque && !RibbonFillColors.IsOpaque(opaque)) throw new ArgumentException("Every stop in opaque surface fills must be opaque.", nameof(value));
            foreach (var chrome in new[] { value.CommandAppearance?.StateChrome, value.FileButtonAppearance?.StateChrome, value.GalleryAppearance?.StateChrome, value.EditorAppearance?.StateChrome, value.OptionsAppearance?.StateChrome })
                RibbonStateChromeSettings.Validate(chrome);
            RibbonIdentityAccentSettings.Validate(value.IdentityAccent);
            value.AeroFrameAppearance?.Validate();
            if (value.EditorAppearance?.ChoiceBorderWidth is < 0 or > 32) throw new ArgumentOutOfRangeException(nameof(value), "Choice outline width must be 0..32 logical pixels, or null.");
            if (value.TabHeight <= 0 || value.BodyHeight <= 0 || value.BodyScrollButtonVerticalInset < 0 || value.HeaderButtonInset < 0 || value.LargeButtonMaxWidth < 60 || value.CollapsedGroupMaxWidth < 80 || value.CornerRadius < 0 || value.PopupCornerRadius < 0 ||
                !float.IsFinite(value.BackstageNavigationFontSize) || value.BackstageNavigationFontSize <= 0 || value.MessageMinimumHeight <= 0 ||
                !float.IsFinite(value.QuickAccessBackdropOpacity) || value.QuickAccessBackdropOpacity < 0 || value.QuickAccessBackdropOpacity > 1 ||
                !float.IsFinite(value.BackdropTabHoverOpacity) || value.BackdropTabHoverOpacity < 0 || value.BackdropTabHoverOpacity > 1 ||
                value.MessageContentPadding.Left < 0 || value.MessageContentPadding.Top < 0 || value.MessageContentPadding.Right < 0 || value.MessageContentPadding.Bottom < 0 ||
                value.BodyMargin.Left < 0 || value.BodyMargin.Top < 0 || value.BodyMargin.Right < 0 || value.BodyMargin.Bottom < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            _applicationTheme = value;
            _builtInTheme = null;
            RefreshEffectiveTheme();
        }
    }
    /// <summary>Gets or selects an optional built-in override. Null (the default and Reset value) uses the last application-assigned Theme, initially Office2024Light. Assigning Theme clears this override. Application page controls retain their own styling.</summary>
    [Category("Appearance"), DefaultValue(null), Description("Optional built-in ribbon theme. Reset uses the application theme; a new ribbon defaults to Office 2024 Light.")]
    public RibbonBuiltInTheme? BuiltInTheme
    {
        get => _builtInTheme;
        set
        {
            VerifyAccess();
            if (value is { } theme && !Enum.IsDefined(theme)) throw new ArgumentOutOfRangeException(nameof(value));
            if (_builtInTheme == value) return;
            _builtInTheme = value;
            RefreshEffectiveTheme();
        }
    }
    /// <summary>Gets or sets the retained dark palette preference. Supported built-in themes and the default palette follow it. Application-assigned custom palettes and unsupported built-ins retain their own colors.</summary>
    [Category("Appearance"), DefaultValue(false), Description("Start with the dark palette for a supported ribbon theme.")]
    public bool DarkMode
    {
        get => _darkMode;
        set
        {
            VerifyAccess();
            if (_darkMode == value) return;
            _darkMode = value;
            RefreshEffectiveTheme();
            DarkModeChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Occurs after the dark palette preference changes.</summary>
    public event EventHandler? DarkModeChanged;

    /// <summary>Gets or sets the opaque ribbon accent. Empty follows the selected palette.</summary>
    [Category("Appearance"), DefaultValue(typeof(Color), ""), Description("Ribbon accent. Reset to use the theme color.")]
    public Color AccentColor
    {
        get => _accentColor;
        set
        {
            VerifyAccess();
            if (!value.IsEmpty && value.A != 255) throw new ArgumentException("Choose an opaque accent or reset to Empty.", nameof(value));
            if (_accentColor == value) return;
            _accentColor = value;
            RefreshEffectiveTheme();
            AccentColorChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Occurs after the authored accent changes.</summary>
    public event EventHandler? AccentColorChanged;

    /// <summary>Gets or sets whether the associated RibbonForm uses a colored caption. Luna Blue uses fixed blues, other themes follow the accent. Explicit form colors take precedence.</summary>
    [Category("Appearance"), DefaultValue(false), Description("Color the RibbonForm title bar using the theme's caption palette or the ribbon accent.")]
    public bool IsTitleBarAccented
    {
        get => _isTitleBarAccented;
        set
        {
            VerifyAccess();
            if (_isTitleBarAccented == value) return;
            _isTitleBarAccented = value;
            RefreshEffectiveTheme();
            IsTitleBarAccentedChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Occurs after the title bar accent preference changes.</summary>
    public event EventHandler? IsTitleBarAccentedChanged;

    /// <summary>Occurs when the effective <see cref="Theme"/> changes. During an update batch, only the final palette is reported.</summary>
    [Category("Appearance")]
    public event EventHandler? ThemeChanged;

    private void RefreshEffectiveTheme()
    {
        var palette = _builtInTheme ?? (ReferenceEquals(_applicationTheme, RibbonThemes.Office2024Light)
            ? RibbonBuiltInTheme.Office2024Light : (RibbonBuiltInTheme?)null);
        Color? accent = _accentColor.IsEmpty ? null : _accentColor;
        var next = palette is { } builtIn ? RibbonThemes.GetPalette(builtIn, _darkMode, accent)
            : accent is { } custom ? _applicationTheme with { Accent = custom } : _applicationTheme;
        if (_isTitleBarAccented && next.FixedColoredCaption is { } colors)
        {
            next = next with
            {
                TitleBarBackground = colors.Active.End, TitleBarBackgroundFill = colors.Active,
                InactiveTitleBarBackgroundFill = colors.Inactive
            };
        }
        else if (_isTitleBarAccented)
        {
            // Keep the authored caption color even when a dark palette lightens the command accent.
            var caption = accent ?? (palette is { } family ? RibbonThemes.GetPalette(family).Accent : _applicationTheme.Accent);
            // Let RibbonForm choose readable ink against the actual fill or an explicit form color.
            next = next with { TitleBarBackground = caption, TitleBarForeground = Color.Empty };
            if (next.IdentityAccent is { } recipe)
                next = next with { TitleBarBackgroundFill = recipe.CreateCaptionFill(caption) };
        }
        if (Equals(_theme, next)) return;
        CancelApplicationButtonPress(); _theme = next;
        WindowHost?.RefreshBackdropPalette();
        WindowHost?.RefreshWindowCornerPreference();
        WindowHost?.RefreshAeroBorder();
        ModelChanged();
        WindowHost?.RefreshFrameLayout();
        WindowHost?.RefreshMdiWorkspace();
        WindowHost?.RefreshMdiDocumentCaptions();
        NotifyThemeChanged();
    }

    private void NotifyThemeChanged()
    {
        if (_updateDepth != 0 || Equals(_notifiedTheme, _theme)) return;
        _notifiedTheme = _theme;
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }
    internal RibbonTheme ApplicationTheme => _applicationTheme;
    /// <summary>Gets or sets a borrowed renderer; null selects RibbonOffice2024Renderer. Reassignment refreshes measurement after a renderer's layout policy changes.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonRenderer? Renderer
    {
        get => _renderer; set
        {
            VerifyAccess();
            _renderer = value;
            ModelChanged();
        }
    }
    internal RibbonTheme ClassicLayoutTheme
    {
        get
        {
            int text = (int)Math.Ceiling(Font.Height * 96d / DeviceDpi);
            var metrics = RibbonDensityMetrics.For(Density);
            bool fields = RibbonEditorMetrics.HasHeightOverride(_theme) && SelectedTab is { } tab && GetPresentedGroups(tab)
                .Any(g => g.Visible && g.Items.Any(i => i.Visible && RibbonEditorLayout.IsField(i, i is RibbonComboBoxItem ? i.SizePolicy.At(0) : RibbonItemSize.Medium)));
            int row = RibbonEditorLayout.CommandRowLogical(Font, DeviceDpi, Density, _theme, fields);
            if (_theme.CommandContentVerticalPadding is not null && SelectedTab is { } commandTab && GetPresentedGroups(commandTab).Any(RibbonCommandContentMetrics.HasCandidate))
                row = Math.Max(row, new RibbonCommandContentMetrics(_theme).RowLogical(Font, DeviceDpi));
            int rows = row * 3 + Math.Max(20, text + 6) + RibbonLayoutEngine.CommandVerticalInset;
            return _theme with
            {
                TabHeight = Math.Max(Math.Max(_theme.TabHeight, metrics.Touch ? metrics.TabHeight : 0), text + 12),
                BodyHeight = Math.Max(_theme.BodyHeight, rows),
                BodyMargin = new RibbonFrameMetrics(_theme).LayoutMargin(Painter, DeviceDpi)
            };
        }
    }
    internal RibbonTheme LayoutTheme
    {
        get
        {
            var theme = ClassicLayoutTheme;
            if (LayoutMode == RibbonLayoutMode.Classic) return theme;
            var metrics = RibbonDensityMetrics.For(Density);
            int height = Math.Max(metrics.SimplifiedBody, (int)Math.Ceiling(Font.Height * 96d / DeviceDpi) + (metrics.Touch ? 20 : 14));
            if (RibbonEditorMetrics.HasHeightOverride(_theme) && SelectedTab is { } tab && Simplified.Selected(tab)
                .Any(p => p.Command.Item is RibbonComboBoxItem && p.Size != RibbonItemSize.Small))
                height = Math.Max(height, (int)Math.Ceiling(RibbonEditorLayout.Height(Font, DeviceDpi, Density, true, _theme) * 96d / DeviceDpi) + 2 * metrics.SimplifiedClearance);
            if (_theme.CommandContentVerticalPadding is not null && SelectedTab is { } commandTab && Simplified.Selected(commandTab)
                .Any(p => RibbonCommandContentMetrics.Applies(p.Command.Item, p.Size)))
                height = Math.Max(height, (int)Math.Ceiling(new RibbonCommandContentMetrics(_theme).MinimumHeight(Font, DeviceDpi) * 96d / DeviceDpi) + 2 * metrics.SimplifiedClearance);
            return theme with { BodyHeight = height };
        }
    }
    internal RibbonRenderer Painter => Renderer ?? _defaultRenderer;
    internal RibbonLayoutEngine Engine => _engine;
    internal RibbonLayoutSnapshot Snapshot
    {
        get
        {
            EnsureLayout();
            return _snapshot;
        }
    }
    internal RibbonPopupManager Popups => _popups;
    internal RibbonEditorManager Editors => _editors;
    internal RibbonGalleryStripManager GalleryStrips => _galleryStrips;
    internal RibbonScreenTipManager ScreenTips => _screenTips;
    internal bool KeyTipsActive => _keyTips;
    internal IEnumerable<RibbonElement> AllElements => Tabs.SelectMany(t => t.Tree()).Concat(_merges?.ActiveElements ?? []).Concat(QuickAccessItems.SelectMany(e => e.Tree())).Concat(FileMenu.Tree()).Concat(ApplicationMenu.Tree()).Concat(Backstage.Tree()).Concat(MessageBar.Tree()).Concat(CommandCatalog.Tree()).Concat(IsModal ? _modalClose.Tree() : []).Concat(MdiCaptionItems).Concat(_simplified?.Elements ?? []);
    internal void VerifyAccess()
    {
        if (Environment.CurrentManagedThreadId != _threadId)
            throw new InvalidOperationException("Ribbon components must be changed on their owning UI thread.");
    }
    internal void ValidateIdentityChange(RibbonElement element, string id)
    {
        VerifyAccess();
        if (AllElements.Any(n => !ReferenceEquals(n, element) && n.Id == id))
            throw new ArgumentException("Duplicate ribbon identity: " + id);
    }
    internal void ValidateAddition(RibbonElement element, RibbonElement? replacing)
    {
        var excluded = replacing?.Tree().ToHashSet() ?? [];
        var ids = AllElements.Where(n => !excluded.Contains(n)).Select(n => n.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var node in element.Tree())
        {
            if (node is RibbonQuickAccessReference reference) RibbonQuickAccess.ValidateSource(reference.Source, this);
            if (node is RibbonQuickAccessComboBoxReference comboReference) RibbonQuickAccess.ValidateComboSource(comboReference.Source, this);
            if (node is RibbonQuickAccessDropDownReference menuReference) RibbonQuickAccess.ValidateMenuSource(menuReference.Source, this);
            if (node is RibbonQuickAccessGroupReference groupReference) RibbonQuickAccess.ValidateGroupSource(groupReference.Source, this);
            if (!ids.Add(node.Id))
                throw new ArgumentException("Duplicate ribbon identity: " + node.Id);
        }
    }
    internal static void DetachElement(RibbonElement element)
    {
        switch (element.Parent)
        {
            case RibbonMergeSource source when element is RibbonTab sourceTab:
                source.Tabs.Remove(sourceTab);
                break;
            case RibbonMergeSource source when element is RibbonGroupContribution contribution:
                source.Groups.Remove(contribution);
                break;
            case RibbonControl r when element is RibbonTab tab:
                r.Tabs.Remove(tab);
                break;
            case RibbonControl r when ReferenceEquals(element, r.FileMenu):
                r.ModelChanged();
                break;
            case RibbonControl r when ReferenceEquals(element, r.ApplicationMenu):
                r.ModelChanged();
                break;
            case RibbonControl r when ReferenceEquals(element, r.Backstage):
                r.ModelChanged();
                break;
            case RibbonApplicationMenu application when element is RibbonItem footer:
                if (!application.FooterItems.Remove(footer)) application.Ribbon?.ModelChanged();
                break;
            case RibbonBackstage backstage when element is RibbonItem entry:
                if (!backstage.Items.Remove(entry)) backstage.FooterItems.Remove(entry);
                break;
            case RibbonMessageBar bar when element is RibbonMessage message:
                bar.Items.Remove(message);
                break;
            case RibbonControl r when ReferenceEquals(element, r.MessageBar):
                r.ModelChanged();
                break;
            case RibbonCommandCatalog catalog when element is RibbonItem command:
                catalog.Commands.Remove(command);
                break;
            case RibbonControl r when ReferenceEquals(element, r.CommandCatalog):
                r.ModelChanged();
                break;
            case RibbonControl r:
                r.QuickAccessItems.Remove(element);
                break;
            case RibbonTab t when element is RibbonGroup group:
                t.Groups.Remove(group);
                break;
            case RibbonGroup g when element is RibbonGroupLauncherItem launcher && ReferenceEquals(g.DialogLauncher, launcher):
                g.DialogLauncher = null;
                break;
            case RibbonGroup g when element is RibbonItem item:
                g.Items.Remove(item);
                break;
            case RibbonDropDownItem d when element is RibbonItem item:
                d.Items.Remove(item);
                break;
        }
    }
    internal void RemovingTab(RibbonTab tab, int index)
    {
        if (ReferenceEquals(tab, _selectedTab))
            _fallbackTabIndex = GetPresentedTabs().ToList().IndexOf(tab) is var presented && presented >= 0 ? presented : index;
    }
    internal void ModelChanged(bool layout = true, bool preservePopups = false, RibbonElement? origin = null)
    {
        SettleMotion();
        if (_disposing)
            return;
        VerifyAccess();
        if (CommandCatalog?.Structure is { } structure)
        {
            if (structure.Synchronizing) return;
            if (structure.Applying) { _engine.Clear(); _layoutDirty = true; return; }
            structure.Synchronize(origin);
        }
        _screenTips?.Cancel();
        MessageBar.Reconcile();
        _modalScope?.Reconcile();
        foreach (var entry in QuickAccessItems) entry.MergeProvenance = GetMergeSource(entry);
        foreach (var gallery in AllElements.OfType<RibbonGalleryItem>().ToArray()) gallery.Reconcile();
        RefreshBackstage();
        if (_popupContentInitialized) InitializePopupContent();
        RefreshHostedContentAppearance();
        if (layout)
        {
            _engine.Clear();
            _layoutDirty = true;
            if (!preservePopups) _popups.CloseAll(false);
        }
        var presentedTabs = GetPresentedTabs();
        if (_selectedTab is null || !presentedTabs.Contains(_selectedTab) || !_selectedTab.Visible || !_selectedTab.EffectiveEnabled)
        {
            int index = _fallbackTabIndex >= 0 ? _fallbackTabIndex : Math.Max(0, _selectedTab is null ? 0 : presentedTabs.ToList().IndexOf(_selectedTab));
            var next = presentedTabs.Skip(index).FirstOrDefault(t => t.Visible && t.EffectiveEnabled) ?? presentedTabs.Take(index).LastOrDefault(t => t.Visible && t.EffectiveEnabled);
            _fallbackTabIndex = -1;
            if (!ReferenceEquals(next, _selectedTab))
            {
                _popups.CloseAll(false);
                _selectedTab = next;
                _layoutDirty = true;
                SelectedTabChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        if (_focused is { } focused && (!AllElements.Contains(focused) || !focused.Visible || !focused.EffectiveEnabled))
        {
            _focused = null;
            _focusedDropDown = false;
        }
        if (_updateDepth == 0)
        {
            UpdateHeight();
            SyncEditors();
            if (IsBackstageOpen && BackstageKeepsHeaders) BackstageHostResized(this, EventArgs.Empty);
            Invalidate();
            _popups.InvalidateAll();
            AccessibilityChanged();
        }
    }
    /// <summary>Defers measurement while applying a batch of component changes.</summary>
    public void BeginUpdate()
    {
        VerifyAccess();
        _updateDepth++;
    }
    /// <summary>Ends a matching update batch and refreshes presentation.</summary>
    public void EndUpdate()
    {
        VerifyAccess();
        if (_updateDepth == 0)
            throw new InvalidOperationException("EndUpdate requires a matching BeginUpdate.");
        if (--_updateDepth != 0) return;
        ModelChanged();
        NotifyThemeChanged();
    }
    /// <summary>Provides BeginInit for native ribbon presentation.</summary>
    public void BeginInit() => BeginUpdate();
    /// <summary>Completes native ribbon initialization and creates ContentType page and popup instances at runtime. Designer sessions do not create application content.</summary>
    public void EndInit()
    {
        EndUpdate();
        InitializeBackstageContent();
        InitializePopupContent();
        RefreshHostedContentAppearance();
    }
    internal void PrepareCaptionLayout()
    {
        if (_updateDepth == 0) UpdateHeight();
    }

    private void UpdateHeight()
    {
        if (_theme is null || _disposing)
            return;
        var layout = LayoutTheme;
        bool reserveMinimizedMargins = layout.BodyAppearance?.ShadowBelowRibbonOnly == true || JoinBelowRibbonQuickAccess || MessageBar.HasOpenMessages && JoinMessageBar;
        Height = WindowCaptionHeight + RibbonLayoutEngine.Scale(layout.TabHeight, DeviceDpi) + (IsMinimized ? 0 : RibbonLayoutEngine.Scale(layout.BodyHeight, DeviceDpi)
            + RibbonLayoutEngine.Scale(layout.BodyMargin.Top, DeviceDpi) + RibbonLayoutEngine.Scale(layout.BodyMargin.Bottom, DeviceDpi)) + QuickAccessHeight
            + (IsMinimized && reserveMinimizedMargins ? RibbonLayoutEngine.Scale(layout.BodyMargin.Top, DeviceDpi) + RibbonLayoutEngine.Scale(layout.BodyMargin.Bottom, DeviceDpi) : 0)
            + MessageHeight;
    }
    private bool _changingDirection;
    internal bool IsRtl => RightToLeft == RightToLeft.Yes;

    /// <inheritdoc />
    protected override void OnRightToLeftChanged(EventArgs e)
    {
        _changingDirection = true;
        Control? galleryFocus = null;
        Action? restoreEditorFocus = null;
        try
        {
            restoreEditorFocus = _editors?.ParkInlineHandlesForDirectionChange();
            galleryFocus = _galleryStrips?.ParkInlineHandlesForDirectionChange();
            base.OnRightToLeftChanged(e);
        }
        finally { _changingDirection = false; }
        if (_popups is null || _disposing) return;
        OnLocalizationChanged(this, e);
        restoreEditorFocus?.Invoke();
        if (galleryFocus is { CanFocus: true }) galleryFocus.Focus();
        WindowHost?.InvalidateCaption();
    }

    private void OnLocalizationChanged(object? sender, EventArgs e)
    {
        if (_disposing) return;
        SettleMotion();
        _screenTips.Cancel();
        _engine.Clear();
        _layoutDirty = true;
        RefreshHostedContentAppearance();
        RefreshBackstage();
        EnsureLayout();
        _popups.RefreshLocalization();
        SyncEditors();
        Invalidate();
        AccessibilityChanged();
    }

    private void EnsureLayout()
    {
        if (!_layoutDirty || _updateDepth > 0)
            return;
        _snapshot = _engine.Build(this, _tabOffset, _bodyOffset);
        _layoutDirty = false;
        _tabOffset = Math.Clamp(_tabOffset, 0, Math.Max(0, _snapshot.TabExtent - _snapshot.TabViewport.Width));
        _bodyOffset = Math.Clamp(_bodyOffset, 0, Math.Max(0, _snapshot.BodyExtent - _snapshot.BodyViewport.Width));
    }
    internal void SyncEditors(bool scrolling = false)
    {
        if (_editors is null || _disposing || _changingDirection || _updateDepth > 0) return;
        EnsureLayout();
        _editors.Sync();
        _galleryStrips.Sync(scrolling);
    }
    internal bool CanPreloadEditors => !_disposing && _updateDepth == 0 && !_changingDirection &&
        IsHandleCreated && Visible && !IsAnimating && !IsBackstageOpen && !_popups.HasOpen && !_editors.HasOpenList;
    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs e)
    {
        _screenTips?.Cancel();
        base.OnLayout(e);
        SyncEditors();
    }
    /// <inheritdoc />
    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        if (_engine is not null && width != Width && height == Height && CanAnimateGroups && _groupMotion?.Changing != true && !IsMinimized && SelectedTab is { } tab)
        {
            var before = Snapshot;
            var next = _engine.BuildBody(this, tab, width, _bodyOffset, before.BodyBounds.Top - RibbonLayoutEngine.Scale(LayoutTheme.BodyMargin.Top, DeviceDpi));
            if (IsRtl) next.Mirror(width);
            if (_groupMotion?.IsRunning == true || RibbonGroupScene.Changes(RibbonGroupScene.Measure(this, before), RibbonGroupScene.Measure(this, next)))
            { GroupMotion.Change(this, () => Snapshot, () => base.SetBoundsCore(x, y, width, height, specified)); return; }
        }
        base.SetBoundsCore(x, y, width, height, specified);
    }
    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        SettleMotion();
        _layoutDirty = true;
        if (MessageBar is { HasOpenMessages: true }) UpdateHeight();
        _screenTips?.Cancel();
        _popups?.CloseAll(false);
        base.OnResize(e);
        if (!_disposing && _updateDepth == 0) _automation?.Changed();
        if (IsBackstageOpen && Theme.BackstageStyle == RibbonBackstageStyle.Office2007 && HasWindowCaption)
            Invalidate(new Rectangle(0, 0, Width, WindowCaptionHeight));
    }
    /// <inheritdoc />
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        if (_engine is not null)
            ModelChanged();
    }
    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ModelChanged();
    }
    /// <inheritdoc />
    protected override void OnBindingContextChanged(EventArgs e)
    {
        base.OnBindingContextChanged(e);
        if (Tabs is not null)
            foreach (var element in Tabs.Cast<RibbonElement>().Concat(QuickAccessItems).Append(FileMenu).Append(ApplicationMenu).Append(Backstage).Append(MessageBar).Append(CommandCatalog))
                element.BindingContext = BindingContext;
    }
    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (_popups is not null)
        {
            if (!Enabled)
                _popups.CloseAll(false);
            ModelChanged(false);
        }
    }
    /// <inheritdoc />
    protected override void OnVisibleChanged(EventArgs e)
    {
        if (!Visible) { _scrollMotion?.Cancel(); _groupMotion?.Settle(); _motion?.Settle(); }
        base.OnVisibleChanged(e);
        if (_popups is null)
            return;
        RefreshBackstage();
        if (!Visible)
        {
            _editors.PausePreload();
            _screenTips.Cancel();
            _popups.CloseAll(false);
            _editors.Release(this);
            _galleryStrips.Release(this);
            ExitKeyTips(false);
        }
        else SyncEditors();
        AccessibilityChanged();
    }
    /// <inheritdoc />
    protected override void OnParentChanged(EventArgs e)
    {
        _scrollMotion?.Cancel();
        _groupMotion?.Settle();
        _motion?.Settle();
        ReleaseBackstageSurface();
        _popups?.ResetOwner();
        _screenTips?.ResetOwner();
        base.OnParentChanged(e);
        if (IsHandleCreated) _screenTips?.Attach();
    }
    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _input.Attach();
        _screenTips.Attach();
        if (!_changingDirection) ModelChanged();
    }
    /// <inheritdoc />
    protected override void OnCreateControl()
    {
        base.OnCreateControl();
        // Code-created consumers need the same pre-Form.Load initialization
        // even when they do not use the designer's ISupportInitialize batch.
        InitializeBackstageContent();
        InitializePopupContent();
        RefreshHostedContentAppearance();
    }
    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        _touchPan?.Reset();
        _editors.PausePreload();
        _scrollMotion?.Cancel();
        _backdropBuffer?.Dispose(); _backdropBuffer = null;
        _groupMotion?.Settle();
        _motion?.Settle();
        if (!_changingDirection) ReleaseBackstageSurface();
        _input.Detach();
        _screenTips.ResetOwner();
        if (!_changingDirection) _popups.CloseAll(false);
        DisposeAutomation();
        base.OnHandleDestroyed(e);
    }
    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        var backdropHost = WindowHost ?? Parent as RibbonForm;
        if (backdropHost is { HasWindowBackdrop: true } && Width > 0 && Height > 0)
        {
            try
            {
                // An unassociated ribbon still paints an opaque toolbar on a
                // material form. Keep its ordinary GDI text fully covered.
                bool composited = HasWindowBackdrop;
                if (composited) _editors.SetBackdrop(true);
                (_backdropBuffer ??= new()).Paint(e.Graphics, Size, composited ? Height : 0, Theme.Background, graphics =>
                {
                    PaintRibbon(new(graphics, e.ClipRectangle), composited);
                    if (composited && _backdropBodyMasked && !KeepsBackdropFrame && !CapturingBackdropScene)
                    {
                        graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                        using var clear = new SolidBrush(Color.Transparent);
                        graphics.FillRectangle(clear, 0, BackdropHeaderHeight, Width, Math.Max(0, Height - BackdropHeaderHeight));
                    }
                }, opaque: !composited);
                return;
            }
            catch (Exception error) when (error is System.ComponentModel.Win32Exception or System.Runtime.InteropServices.ExternalException) { backdropHost.BackdropPaintFailed(error); }
        }
        _backdropBuffer?.Dispose(); _backdropBuffer = null;
        PaintRibbon(e, false);
    }
    private void PaintRibbon(PaintEventArgs e, bool composited)
    {
        var state = e.Graphics.Save();
        try
        {
            e.Graphics.SetClip(e.ClipRectangle, System.Drawing.Drawing2D.CombineMode.Intersect);
            if (composited && _backdropBodyMasked && !KeepsBackdropFrame && !CapturingBackdropScene)
                e.Graphics.SetClip(new Rectangle(0, 0, Width, BackdropHeaderHeight), System.Drawing.Drawing2D.CombineMode.Intersect);
            PaintRibbonCore(e, composited);
        }
        finally { e.Graphics.Restore(state); }
    }
    private void PaintRibbonCore(PaintEventArgs e, bool composited)
    {
        base.OnPaint(e);
        EnsureLayout();
        var context = new RibbonPaintContext(e.Graphics, ClientRectangle, composited ? WindowPaintTheme : Theme, Font, DeviceDpi) { Density = Density, RightToLeft = IsRtl, SuppressTabIndicators = CapturingMotionIndicators, CompositedText = composited };
        var headerBackgroundBounds = new Rectangle(0, WindowCaptionHeight, Width, RibbonLayoutEngine.Scale(LayoutTheme.TabHeight, DeviceDpi));
        bool maskContent = composited && _backdropBodyMasked && KeepsBackdropFrame && !CapturingBackdropScene;
        Painter.DrawSurface(context with
        {
            Bounds = context.Theme.BackgroundFill is not null && HasWindowCaption ? new(0, WindowCaptionHeight, Width, Math.Max(0, Height - WindowCaptionHeight)) : context.Bounds,
            BackgroundBounds = headerBackgroundBounds
        }, false);
        var headerTheme = HeaderPaintTheme(composited);
        var headerChromeTheme = HeaderPaintTheme(composited, chrome: true);
        context = context with { HeaderBodyConnectionBounds = GetHeaderBodyConnection(context.Theme) };
        var frame = WindowHost?.AeroFrameSettings;
        if (frame is { SeparateTabBand: false })
            WindowHost!.PaintAeroFrameBand(context with { Bounds = headerBackgroundBounds }, new(0, 0, Width, BackdropHeaderHeight), frame);
        else if (frame is { SeparateTabBand: true } || !ReferenceEquals(headerTheme, context.Theme))
        {
            var headerState = e.Graphics.Save();
            try
            {
                if (composited) e.Graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                Painter.PaintFill(context with { Theme = headerTheme, Bounds = headerBackgroundBounds }, headerTheme.SurroundFill);
            }
            finally { e.Graphics.Restore(headerState); }
        }
        int qatBottom = EffectiveQuickAccessPosition == RibbonQuickAccessPosition.BelowRibbon ? _snapshot.QuickAccessBounds.Bottom : 0;
        int ribbonBottom = Math.Max(headerBackgroundBounds.Bottom, Math.Max(_snapshot.BodyFrameBounds.Bottom, qatBottom));
        if (Painter.PaintRibbonEdgeShadow(context, ribbonBottom)) context = context with { SuppressShadow = true };
        else if (MessageTopConnected && !_snapshot.MessageBounds.IsEmpty)
        {
            var upper = !_snapshot.BodyFrameBounds.IsEmpty ? _snapshot.BodyFrameBounds : _snapshot.QuickAccessBounds;
            if (Painter.PaintConnectedMessageShadow(context, upper, _snapshot.MessageBounds)) context = context with { SuppressShadow = true };
        }
        PaintMessages(context);
        if (!_snapshot.BodyBounds.IsEmpty) Painter.DrawBody(context with { Bounds = _snapshot.BodyFrameBounds, IsBottomEdgeConnected = MessageBar.HasOpenMessages && MessageTopConnected });
        if (HasWindowCaption) WindowHost!.PaintCaption(e.Graphics, this, composited);
        // Keep the leading space while Backstage owns the header so the File
        // button and the overlapping Orb retain their settled coordinates.
        if (!IsBackstageOpen && MdiCaptionIcon is { } documentIcon && _snapshot.MdiIconBounds is { Width: > 0 } iconBounds
            && iconBounds.IntersectsWith(e.ClipRectangle))
            e.Graphics.DrawIcon(documentIcon, iconBounds);
        var qatTheme = QuickAccessPaintTheme(composited);
        bool hideToolbar = CapturingMotionWithoutQuickAccess || _motion?.HidesCaptionQuickAccess == true;
        bool fadingToolbar = UsesLunaBackstage && EffectiveQuickAccessPosition == RibbonQuickAccessPosition.TitleBar &&
            IsBackstageOpen && BackstageOpeningMotion is { IsRunning: true };
        if (fadingToolbar && !hideToolbar) BackstageOpeningMotion!.PaintTitleToolbar(e.Graphics);
        hideToolbar |= fadingToolbar;
        if (!fadingToolbar && !_snapshot.QuickAccessBounds.IsEmpty) Painter.DrawQuickAccessToolbar(context with
            { Bounds = _snapshot.QuickAccessBounds,
            BackgroundBounds = EffectiveQuickAccessPosition == RibbonQuickAccessPosition.TabRow ? headerBackgroundBounds : context.BackgroundBounds,
            Theme = qatTheme,
            IsQuickAccessToolbarJoined = JoinBelowRibbonQuickAccess && !_snapshot.BodyBounds.IsEmpty,
            IsBottomEdgeConnected = MessageBar.HasOpenMessages && MessageTopConnected }, EffectiveQuickAccessPosition);
        PaintMessageContents(context);
        var state = e.Graphics.Save();
        try
        {
            e.Graphics.SetClip(_snapshot.BodyViewport, System.Drawing.Drawing2D.CombineMode.Intersect);
            if (!maskContent && _snapshot.BodyViewport.IntersectsWith(e.ClipRectangle))
            {
                foreach (var slot in _snapshot.Groups)
                    Painter.DrawGroup(context with
                    {
                        Bounds = slot.Bounds,
                        GroupSeparatorBounds = slot.Frame,
                        GroupFrameBounds = slot.Frame,
                        GroupCaptionBounds = slot.Collapsed || LayoutMode == RibbonLayoutMode.Simplified ? Rectangle.Empty : RibbonGroupPanelMetrics.CaptionBounds(slot.Bounds, Font, DeviceDpi),
                        IsSimplifiedGroup = LayoutMode == RibbonLayoutMode.Simplified,
                        Hot = slot.Group.EffectiveEnabled && ReferenceEquals(slot.Group, _hot),
                        Pressed = slot.Group.EffectiveEnabled && ReferenceEquals(slot.Group, _pressed),
                        Focused = slot.Group.EffectiveEnabled && _keyboardFocusCues && Focused && ReferenceEquals(slot.Group, _focused)
                    }, slot.Group, slot.Collapsed);
                if (LayoutMode == RibbonLayoutMode.Simplified && context.Theme.BodyAppearance?.GroupPanel is { HasOverrides: true })
                    foreach (var panel in RibbonGroupPanelMetrics.CompactFrames(_snapshot))
                        Painter.DrawGroupPanel(context with { Bounds = panel.Bounds, GroupFrameBounds = panel.Bounds, IsSimplifiedGroup = true }, panel.Group, false);
                foreach (var divider in _snapshot.SimplifiedDividers.Where(_ => context.Theme.BodyAppearance?.GroupPanel is not { HasOverrides: true, ShowInSimplified: true }))
                {
                    var bounds = RibbonBodyFrameMetrics.SeparatorBounds(context.Theme, DeviceDpi, divider);
                    if (bounds.Width > 0 && bounds.Height > 0) Painter.DrawGroupSeparator(context with { Bounds = bounds });
                }
            }
        }
        finally { e.Graphics.Restore(state); }
        foreach (var target in _snapshot.Targets)
        {
            // Caption/title animation must not rerender every command and SVG
            // in the body. Keep the native invalidation and caller clip intact.
            if (!target.Clip.IntersectsWith(e.ClipRectangle)) continue;
            if (composited && !CapturingBackdropScene && target.Kind == TargetKind.Tab && target.Element is RibbonTab arrivingTab &&
                _motion?.CoversArrivingHeader(arrivingTab) == true) continue;
            bool quickAccess = IsQuickAccessMotionTarget(target);
            if (hideToolbar && quickAccess) continue;
            if (maskContent && IsBodyContent(target) || target.DropDownPart || target.Element is RibbonItem field && RibbonEditorLayout.IsField(field, target.Size))
                continue;
            var arrow = SplitArrow(target);
            if (target.VisibleBounds.IsEmpty && (arrow is null || arrow.VisibleBounds.IsEmpty))
                continue;
            state = e.Graphics.Save();
            try
            {
                e.Graphics.SetClip(target.Clip, System.Drawing.Drawing2D.CombineMode.Intersect);
                var ctx = TargetPaintContext(context with
                {
                    Theme = quickAccess ? qatTheme
                        : target.Kind is TargetKind.Tab or TargetKind.FileMenu or TargetKind.TabBack or TargetKind.TabNext ? headerTheme
                        : target.Kind is TargetKind.Minimize or TargetKind.ModalClose or TargetKind.MdiCaption ? headerChromeTheme : context.Theme,
                    BackgroundBounds = target.Kind == TargetKind.Minimize ? headerBackgroundBounds : context.BackgroundBounds
                }, target, target.Bounds);
                if (target.Kind is TargetKind.QuickAccess or TargetKind.QuickAccessOverflow)
                    PaintQuickAccessTarget(ctx, target, arrow);
                else if (target.Kind == TargetKind.ModalClose)
                    Painter.DrawModalClose(ctx, _modalClose.Text);
                else if (target.Element is RibbonMdiButton mdi)
                    Painter.DrawMdiCaptionButton(ctx, mdi.Action);
                else if (target.Kind == TargetKind.FileMenu)
                {
                    // Reveal the final header underneath the outgoing fade;
                    // its model stays open until Backstage actually closes.
                    bool closing = _backstageClosing && !BackstageKeepsHeaders;
                    if (BackstageOpeningMotion?.OwnsApplicationButton == true) e.Graphics.SetClip(Rectangle.Empty, System.Drawing.Drawing2D.CombineMode.Intersect);
                    Painter.DrawFileButton(ctx with
                    {
                        ApplicationButtonShape = EffectiveApplicationButtonShape,
                        ApplicationButtonIcon = ApplicationButtonIcon,
                        SuppressApplicationButton = BackstageOpeningMotion?.OwnsApplicationButton == true,
                        Hot = ctx.Hot || closing && PointerOverBackstageFile(target),
                        FileMenuClosing = closing,
                        FileMenuPreviewOpen = DesignPreviewBackstage
                    }, FileMenu);
                }
                else if (target.Element is RibbonTab tab)
                    Painter.DrawTab(ctx, tab, !BackstageHeadersUnselected && ReferenceEquals(tab, DisplaySelectedTab));
                else if (target.Element is RibbonSplitButtonItem split && arrow is not null)
                    Painter.DrawSplitItem(ctx, ctx with
                    {
                        Bounds = arrow.Bounds,
                        Hot = target.Enabled && _hotDropDown && ReferenceEquals(target.Element, _hot),
                        Pressed = target.Enabled && _pressedDropDown && ReferenceEquals(target.Element, _pressed),
                        Focused = target.Enabled && _focusedDropDown && _keyboardFocusCues && Focused && ReferenceEquals(target.Element, _focused)
                    }, split, target.Size, false);
                else if (target.Kind == TargetKind.MessageAction && target.Element is RibbonButtonItem action)
                    Painter.DrawMessageAction(ctx, action);
                else if (target.Kind == TargetKind.MessageClose)
                    Painter.DrawMessageClose(ctx, target.Enabled);
                else if (target.Element is RibbonItem item)
                    Painter.DrawItem(ctx, item, target.Size, false);
                else if (target.Kind == TargetKind.Minimize)
                    Painter.DrawMinimizeButton(ctx with { Hot = Enabled && _hotScroll == target.Kind, Pressed = Enabled && _pressedScroll == target.Kind, Focused = false }, IsMinimized);
                else if (target.Element is null)
                    Painter.DrawScrollButton(ctx with
                    {
                        Hot = _hotScroll == target.Kind, Pressed = _pressedScroll == target.Kind, Focused = false,
                        IsBodyScrollButton = target.Kind is TargetKind.BodyBack or TargetKind.BodyNext
                    }, target.Kind is TargetKind.TabBack or TargetKind.BodyBack);
            }
            finally { e.Graphics.Restore(state); }
        }
        if (IsInDesignMode) DrawDesignEditors(e.Graphics);
        if (_keyTips && !_popups.HasOpen)
            DrawTips(e.Graphics, maskContent || hideToolbar ? TipTargets().Where(target => (!maskContent || !IsBodyContent(target)) && (!hideToolbar || !IsQuickAccessMotionTarget(target))).ToArray() : TipTargets(), composited);
    }
    private Rectangle GetHeaderBodyConnection(RibbonTheme theme) =>
        !BackstageHeadersUnselected && RibbonHeaderBodyConnectionMetrics.Enabled(theme) &&
        _snapshot.Targets.FirstOrDefault(t => t.Kind == TargetKind.Tab && ReferenceEquals(t.Element, DisplaySelectedTab)) is { } selected
            ? RibbonHeaderBodyConnectionMetrics.Resolve(theme, DeviceDpi, _snapshot.BodyFrameBounds, selected.Bounds, selected.Clip)
            : Rectangle.Empty;
    private RibbonTarget? SplitArrow(RibbonTarget target) => RibbonSplitLayout.IsSplit(target.Element)
        ? _snapshot.Targets.First(t => ReferenceEquals(t.Element, target.Element) && t.DropDownPart) : null;
    private RibbonPaintContext TargetPaintContext(RibbonPaintContext context, RibbonTarget target, Rectangle bounds) => context with
    {
        Bounds = bounds,
        IsSimplifiedGroup = target.Kind == TargetKind.Item && LayoutMode == RibbonLayoutMode.Simplified,
        Hot = target.Enabled && !_hotDropDown && ReferenceEquals(target.Element, _hot),
        Pressed = target.Enabled && !_pressedDropDown && ReferenceEquals(target.Element, _pressed),
        Focused = target.Enabled && !_focusedDropDown && _keyboardFocusCues && Focused && target.Element is not null && ReferenceEquals(target.Element, _focused),
        ReserveIcon = target.ReserveIcon,
        IsGalleryDropDown = target.GalleryDropDown
    };
    private static bool IsBodyContent(RibbonTarget target) => target.Kind is TargetKind.Item or TargetKind.Group or TargetKind.BodyBack or TargetKind.BodyNext || target.Element is RibbonSimplifiedMore;
    internal string? PopupKeyTipPrefix(RibbonPopupSurface popup) => !ReferenceEquals(_popups.Top, popup) ? null
        : popup.OwnerElement is RibbonBackstageOverflow ? _backstageSurface?.OverflowKeyTipPrefix : _keyTips ? _keyPrefix : null;
    internal void DrawTips(Graphics graphics, IReadOnlyList<RibbonTarget> targets, bool composited = false, string? prefix = null)
    {
        prefix ??= _keyPrefix;
        var keys = KeyTipResolver.Resolve(targets.Select(t => (t.TipText, t.PreferredKeyTip)));
        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i].VisibleBounds.IsEmpty || !keys[i].StartsWith(prefix, StringComparison.Ordinal))
                continue;
            var rect = targets[i].VisibleBounds;
            var metrics = new RibbonTipMetrics(Theme);
            var size = metrics.BadgeSize(TextRenderer.MeasureText(keys[i], Font), DeviceDpi);
            if (metrics.HasBadgeOverride) size = new(Math.Min(rect.Width, size.Width), Math.Min(rect.Height, size.Height));
            var badge = new Rectangle(rect.Left + Math.Max(0, (rect.Width - size.Width) / 2), Math.Max(rect.Top, rect.Bottom - size.Height), size.Width, size.Height);
            Painter.DrawKeyTip(new(graphics, badge, Theme, Font, DeviceDpi) { Density = Density, CompositedText = composited }, keys[i]);
        }
    }
    private IReadOnlyList<RibbonTarget> TipTargets() => _popups.Top?.KeyTipTargets() ?? Snapshot.Targets.Where(t => t.Element is not null && (_topTips ? t.Element is not RibbonSimplifiedMore && t.Kind is TargetKind.Tab or TargetKind.FileMenu or TargetKind.QuickAccess or TargetKind.QuickAccessOverflow or TargetKind.ModalClose or TargetKind.MessageAction or TargetKind.MessageClose : t.Element is RibbonSimplifiedMore || t.Kind is TargetKind.Item or TargetKind.Group or TargetKind.ModalClose)).ToArray();
    private RibbonTarget? Hit(Point point) => Snapshot.Targets.LastOrDefault(t => t.Enabled && t.Contains(point));
    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var target = Hit(e.Location);
        TargetKind? scroll = target?.Element is null ? target?.Kind : null;
        if (!ReferenceEquals(target?.Element, _hot) || (target?.DropDownPart ?? false) != _hotDropDown || scroll != _hotScroll)
        {
            var bounds = scroll is null && _hotScroll is null
                ? RibbonTarget.HoverBounds(Snapshot.Targets, _hot, target?.Element) : Rectangle.Empty;
            _hot = target?.Element;
            _hotDropDown = target?.DropDownPart ?? false;
            _hotScroll = scroll;
            Invalidate(bounds.IsEmpty ? ClientRectangle : bounds);
        }
    }
    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hot is null && _hotScroll is null) return;
        var bounds = RibbonTarget.HoverBounds(_snapshot.Targets, _hot, null);
        _hot = null;
        _hotDropDown = false;
        _hotScroll = null;
        Invalidate(bounds.IsEmpty ? ClientRectangle : bounds);
    }
    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        SetKeyboardFocusCues(false);
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        _keyTips = false;
        var hit = Hit(e.Location);
        if (hit is null)
        {
            _pressed = null;
            Capture = false;
            return;
        }
        if (CanUserMinimizeRibbon && e.Clicks == 2 && hit.Element is RibbonTab)
        {
            _pressed = null; _pressedScroll = null; Capture = false;
            ToggleMinimizedByUser();
            return;
        }
        _pressed = hit.Element;
        _pressedScroll = hit.Element is null ? hit.Kind : null;
        _pressedDropDown = hit.DropDownPart;
        Capture = true;
        if (!IsBackstageOpen && hit?.Element is { } element)
            FocusElement(element, hit.DropDownPart);
        Invalidate();
    }
    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
            return;
        var hit = Hit(e.Location);
        var pressed = _pressed;
        var pressedScroll = _pressedScroll;
        _pressed = null;
        Capture = false;
        if (hit is not null && ReferenceEquals(pressed, hit.Element) && _pressedDropDown == hit.DropDownPart && (hit.Element is not null || pressedScroll == hit.Kind))
            Activate(hit);
        Invalidate();
    }
    /// <inheritdoc />
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        _pressed = null;
        _pressedScroll = null;
        Invalidate();
    }
    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e.Delta != 0) Scroll(false, e.Delta < 0 ? 120 : -120, animate: true);
    }
    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End || base.IsInputKey(keyData);
    /// <inheritdoc />
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) => ProcessCustomizationKey(keyData) || ProcessRibbonKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
    internal bool ProcessRibbonKey(Keys keys)
    {
        _screenTips.Cancel();
        if (IsBackstageOpen && !BackstageHeaderHasKeyboardInput(keys)) return ProcessBackstageKey(keys);
        if (CanUserMinimizeRibbon && keys == (Keys.Control | Keys.F1)) { ToggleMinimizedByUser(); return true; }
        if (keys is Keys.Escape or Keys.Enter or Keys.Space or Keys.Tab or (Keys.Tab | Keys.Shift)
            or Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End)
            SetKeyboardFocusCues(true);
        if (keys == Keys.Escape)
        {
            if (_popups.HasOpen)
                _popups.CloseTop(true);
            else if (_keyTips && !_topTips)
            {
                _topTips = true;
                _keyPrefix = "";
                Invalidate();
            }
            else if (IsModal && !_keyTips)
                ExitModalByUser(RibbonModalReason.Escape);
            else
                ExitKeyTips(true);
            return true;
        }
        var tipKey = keys & Keys.KeyCode;
        if (_keyTips && (keys & (Keys.Control | Keys.Alt)) == 0 && (tipKey is >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9))
        {
            var character = tipKey is >= Keys.A and <= Keys.Z ? (char)('A' + tipKey - Keys.A) : (char)('0' + tipKey - Keys.D0);
            var prefix = _keyPrefix + character;
            var candidates = TipTargets();
            var tips = KeyTipResolver.Resolve(candidates.Select(t => (t.TipText, t.PreferredKeyTip)));
            int match = Array.FindIndex(tips, t => t == prefix);
            if (match >= 0)
            {
                _keyPrefix = "";
                var target = candidates[match];
                if (target.Enabled)
                {
                    if (target.Element is RibbonTab)
                        _topTips = false;
                    else if (target.Kind != TargetKind.QuickAccessOverflow && target.Element is not RibbonGroup and not RibbonQuickAccessGroupReference
                        && !(target.Element is RibbonQuickAccessDropDownReference menuReference && (menuReference.Source is not RibbonSplitButtonItem || target.DropDownPart))
                        && (target.Element is not RibbonDropDownItem || target.Element is RibbonSplitButtonItem && !target.DropDownPart))
                        _keyTips = false;
                    Activate(target);
                }
            }
            else if (tips.Any(t => t.StartsWith(prefix, StringComparison.Ordinal)))
                _keyPrefix = prefix;
            Invalidate();
            _popups.InvalidateAll();
            return true;
        }
        if (!Focused)
            return false;
        var targets = Snapshot.Targets.Where(t => t.Element is not null && t.Enabled && (!IsBackstageOpen || IsExposedBackstageTarget(t))).ToArray();
        int current = Array.FindIndex(targets, t => ReferenceEquals(t.Element, _focused) && t.DropDownPart == _focusedDropDown);
        if (current >= 0 && targets[current] is { Element: RibbonComboBoxItem compact, Size: RibbonItemSize.Small } && keys is Keys.F4 or (Keys.Alt | Keys.Down))
        { compact.ShowDropDown(); return true; }
        if (keys is Keys.Enter or Keys.Space)
        {
            if (current >= 0)
                Activate(targets[current]);
            return true;
        }
        if (keys is Keys.Tab or (Keys.Tab | Keys.Shift))
        {
            int next = current + (keys.HasFlag(Keys.Shift) ? -1 : 1);
            if (next >= 0 && next < targets.Length)
                FocusElement(targets[next].Element!, targets[next].DropDownPart);
            else
            {
                ExitKeyTips(false);
                if (IsBackstageOpen && BackstageKeepsHeaders) _backstageSurface?.FocusInitial(false);
                else FindForm()?.SelectNextControl(this, !keys.HasFlag(Keys.Shift), true, true, true);
            }
            return true;
        }
        if (keys is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End)
        {
            if (current >= 0 && targets[current].Kind == TargetKind.Tab && keys == Keys.Down)
            {
                if (IsMinimized) Activate(targets[current]);
                else if (targets.FirstOrDefault(t => t.Kind is TargetKind.Item or TargetKind.Group) is { Element: { } first })
                    FocusElement(first);
                return true;
            }
            if (current >= 0 && targets[current].Element is RibbonDropDownItem dropDown && keys == Keys.Down)
            {
                dropDown.ShowDropDown();
                return true;
            }
            if (current >= 0 && targets[current] is { Element: RibbonComboBoxItem combo, Size: RibbonItemSize.Small } && keys == Keys.Down)
            { combo.ShowDropDown(); return true; }
            if (current >= 0 && targets[current].Element is RibbonQuickAccessDropDownReference or RibbonQuickAccessGroupReference && keys == Keys.Down)
            {
                Activate(targets[current] with { DropDownPart = true });
                return true;
            }
            static int Scope(RibbonTarget t) => t.Element is RibbonSimplifiedMore ? 2 : t.Kind is TargetKind.Tab or TargetKind.FileMenu or TargetKind.ModalClose or TargetKind.MdiCaption ? 0 : t.Kind is TargetKind.QuickAccess or TargetKind.QuickAccessOverflow ? 1 : t.Kind is TargetKind.MessageAction or TargetKind.MessageClose ? 3 : 2;
            var scope = targets.Where(t => current < 0 || Scope(t) == Scope(targets[current])).ToArray();
            int index = Array.FindIndex(scope, t => ReferenceEquals(t.Element, _focused) && t.DropDownPart == _focusedDropDown);
            int next = keys == Keys.Home ? 0 : keys == Keys.End ? scope.Length - 1 : (index + (RibbonDirection.LogicalKey(keys, IsRtl) is Keys.Left or Keys.Up ? -1 : 1) + scope.Length) % Math.Max(1, scope.Length);
            if (scope.Length > 0)
            {
                FocusElement(scope[next].Element!, scope[next].DropDownPart);
                if (scope[next].Element is RibbonTab tab)
                    SelectedTab = tab;
            }
            return true;
        }
        return false;
    }
    internal void Activate(RibbonTarget target, Control? opener = null)
    {
        if (target.Kind == TargetKind.Minimize && !CanUserMinimizeRibbon) return;
        SettleMotion(keepScroll: target.Kind is TargetKind.TabBack or TargetKind.TabNext or TargetKind.BodyBack or TargetKind.BodyNext);
        bool closingSelectedTab = false;
        if (IsBackstageOpen)
        {
            if (opener is RibbonPopupSurface { OwnerElement: RibbonBackstageOverflow overflow } && target.Element is RibbonItem item)
            {
                if (target.Enabled && _popups.IsExpanded(overflow) && overflow.Entries.Contains(item))
                {
                    _backstageSurface?.HideKeyTipsIfActive();
                    _popups.Close(overflow, true);
                    ActivateBackstage(item);
                    if (item is RibbonBackstagePageItem page && ReferenceEquals(Backstage.SelectedPage, page))
                        _backstageSurface?.FocusInitial(false);
                }
                return;
            }
            if (!target.Enabled || !IsExposedBackstageTarget(target)) return;
            if (target.Kind == TargetKind.FileMenu) { CloseBackstage(true); return; }
            if (target.Kind is TargetKind.TabBack or TargetKind.TabNext) { Scroll(true, target.Kind == TargetKind.TabBack ? -120 : 120, animate: true); return; }
            if (target.Kind == TargetKind.Minimize) { ToggleMinimizedByUser(); return; }
            closingSelectedTab = target.Element is RibbonTab selected && ReferenceEquals(selected, SelectedTab);
            if (!CloseBackstage(false, animate: false)) return;
        }
        _screenTips.Cancel();
        if (!target.Enabled)
            return;
        if (target.Element is RibbonQuickAccessComboBoxReference openReference && _editors.IsQuickAccessOpen(openReference))
        { _editors.CloseQuickAccess(openReference); return; }
        if ((target.Element is not RibbonItem field || !RibbonEditorLayout.IsField(field, target.Size)) && !_editors.CommitFocused()) return;
        if (target.Element is { } element && !ReferenceEquals(element.Ribbon, this)) return;
        if (_popups.ApplicationAction(target)) return;
        if (target.Kind is TargetKind.MessageAction or TargetKind.MessageClose) { ActivateMessageTarget(target); return; }
        if (target.Kind == TargetKind.QuickAccess)
        {
            Control quickAccessOpener = opener ?? (Control?)_popups.Surfaces.LastOrDefault(s => s.Targets.Any(t => ReferenceEquals(t.Element, target.Element))) ?? this;
            ActivateQuickAccess(target.Element!, quickAccessOpener, target.VisibleBounds, target.DropDownPart);
            return;
        }
        if (target.Kind == TargetKind.QuickAccessOverflow) { _popups.Toggle(target.Element ?? QuickAccessOverflow, opener ?? this, target.VisibleBounds); return; }
        switch (target.Element)
        {
            case RibbonTab tab:
                FocusElement(tab);
                SelectedTab = tab;
                if (IsMinimized && !closingSelectedTab) _popups.Toggle(tab, this, target.VisibleBounds);
                break;
            case RibbonGroup group:
                Control groupOpener = opener ?? (Control?)_popups.Surfaces.LastOrDefault(s => s.Targets.Any(t => ReferenceEquals(t.Element, group))) ?? this;
                _popups.Toggle(group, groupOpener, target.VisibleBounds);
                break;
            case RibbonSplitButtonItem split when !target.DropDownPart:
                ActivateSplitPrimary(split, opener);
                break;
            case RibbonDropDownItem drop:
                OpenDropDown(drop);
                break;
            case RibbonComboBoxItem combo when target.Size == RibbonItemSize.Small:
                Control choiceOpener = opener ?? (Control?)_popups.Surfaces.LastOrDefault(s => s.Targets.Any(t => ReferenceEquals(t.Element, combo))) ?? this;
                if (combo.IsDropDownOpen) combo.CloseDropDown(); else _editors.OpenCompact(combo, choiceOpener, target.VisibleBounds);
                break;
            case RibbonItem editor when editor is IRibbonEditorItem:
                editor.PerformClick();
                break;
            case RibbonGalleryTile tile:
                ActivateGalleryTile(tile, opener, editorValidated: true);
                break;
            case RibbonItem item:
                bool keepGroup = KeepStatePopupOpen(item, opener);
                var popupBeforeClick = _popups.Top;
                item.PerformClick();
                // Click may deliberately open another library popup. Dismiss
                // only the unchanged command surface, never its replacement.
                if (!keepGroup && ReferenceEquals(popupBeforeClick, _popups.Top)) _popups.CloseAll(true);
                break;
            default:
                if (target.Kind == TargetKind.Minimize) ToggleMinimizedByUser();
                else Scroll(target.Kind is TargetKind.TabBack or TargetKind.TabNext, target.Kind is TargetKind.TabBack or TargetKind.BodyBack ? -120 : 120, animate: true);
                break;
        }
    }
    internal void Scroll(bool tabs, int amount, bool animate = false)
    {
        _screenTips.Cancel();
        if (animate) SettleMotion(keepScroll: true);
        EnsureLayout();
        if (_scrollTabs != tabs) _scrollMotion?.Cancel();
        _scrollTabs = tabs;
        int maximum = tabs ? _snapshot.TabExtent - _snapshot.TabViewport.Width : _snapshot.BodyExtent - _snapshot.BodyViewport.Width;
        var motion = _scrollMotion ??= new(this, this, ApplyScrollOffset, AccessibilityChanged);
        motion.Move(tabs ? _tabOffset : _bodyOffset, amount, Math.Max(0, maximum), animate);
        if (!motion.IsRunning) AccessibilityChanged();
    }
    private void ApplyScrollOffset(int offset)
    {
        ref int current = ref (_scrollTabs ? ref _tabOffset : ref _bodyOffset);
        if (current == offset) return;
        current = offset;
        _layoutDirty = true;
        SyncEditors(scrolling: true);
        if (_scrollTabs)
        {
            int bottom = BackdropHeaderHeight + (RibbonHeaderBodyConnectionMetrics.Enabled(Theme) ? 1 : 0);
            Invalidate(Rectangle.FromLTRB(0, WindowCaptionHeight, Width, bottom));
        }
        else Invalidate(_snapshot.BodyBounds);
    }
    internal bool ActivateGalleryTile(RibbonGalleryTile tile, Control? opener, bool editorValidated = false)
    {
        SettleMotion(); _screenTips.Cancel();
        if (IsBackstageOpen || tile.Parent is not RibbonGalleryItem gallery || !ReferenceEquals(gallery.Ribbon, this) || !gallery.Available(tile)
            || !editorValidated && !_editors.CommitFocused()) return false;
        // Validation can mutate the source or remove the requested tile.
        if (!gallery.Available(tile) || !ReferenceEquals(gallery.Ribbon, this)) return false;
        bool keepGroup = KeepStatePopupOpen(tile, opener);
        bool committed = gallery.Commit(tile);
        if (!keepGroup) _popups.CloseAll(true);
        return committed;
    }
    internal void ActivateSplitPrimary(RibbonSplitButtonItem split, Control? opener = null)
    {
        bool keepGroup = KeepStatePopupOpen(split, opener);
        var popupBeforeClick = _popups.Top;
        split.PerformClick();
        if (!keepGroup && ReferenceEquals(popupBeforeClick, _popups.Top)) _popups.CloseAll(true);
    }
    internal bool KeyboardFocusCues => _keyboardFocusCues;
    internal void SetKeyboardFocusCues(bool visible)
    {
        if (_keyboardFocusCues == visible)
            return;
        // Logical/native focus remains available to keyboard and UI Automation.
        // Only the painted cue follows keyboard navigation versus pointer presses.
        _keyboardFocusCues = visible;
        Invalidate();
        _popups.InvalidateAll();
    }
    internal void FocusElement(RibbonElement element, bool dropDownPart = false, bool enterEditor = true)
    {
        SettleMotion();
        if (IsBackstageOpen && (!IsExposedBackstageElement(element) || !ValidateBackstagePage())) return;
        if (!ReferenceEquals(element, _focused) && !_editors.CommitFocused()) return;
        _focused = element;
        _focusedDropDown = RibbonSplitLayout.IsSplit(element) && dropDownPart;
        Focus();
        var target = Snapshot.Targets.FirstOrDefault(t => ReferenceEquals(t.Element, element) && t.DropDownPart == _focusedDropDown);
        if (target is not null)
        {
            int delta = target.Bounds.Left < target.Clip.Left ? target.Bounds.Left - target.Clip.Left : target.Bounds.Right > target.Clip.Right ? target.Bounds.Right - target.Clip.Right : 0;
            if (delta != 0)
                Scroll(target.Kind == TargetKind.Tab, IsRtl ? -delta : delta);
        }
        Invalidate();
        if (enterEditor && element is RibbonItem editor && editor is IRibbonEditorItem) _editors.Focus(editor);
        if (enterEditor && element is RibbonGalleryItem { IsInRibbon: true } gallery) _galleryStrips.Focus(gallery);
        AccessibilityFocusChanged(element);
    }
    internal void EditorFocused(RibbonItem item)
    {
        _focused = item;
        _focusedDropDown = false;
        Invalidate();
    }
    internal void FocusEditor(RibbonItem item)
    {
        _screenTips.Cancel();
        foreach (var popup in _popups.Surfaces.Reverse())
            if (popup.Targets.Any(t => ReferenceEquals(t.Element, item)))
            {
                popup.FocusElement(item);
                return;
            }
        if (Snapshot.Targets.Any(t => ReferenceEquals(t.Element, item))) FocusElement(item);
    }
    internal RibbonElement? FocusedElement => _popups.Top?.FocusedElement ?? _focused;
    internal bool FocusedDropDownPart => _popups.Top?.FocusedDropDownPart ?? _focusedDropDown;
    /// <inheritdoc />
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _focused ??= Snapshot.Targets.FirstOrDefault(t => t.Enabled && t.Element is not null)?.Element;
        _automation?.NotifyFocus();
        if (_keyboardFocusCues) Invalidate();
    }
    /// <inheritdoc />
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        _automation?.NotifyFocus();
        if (_keyboardFocusCues) Invalidate();
    }
    internal void ToggleKeyTips()
    {
        if (IsBackstageOpen) { _backstageSurface?.ToggleKeyTips(); return; }
        _screenTips.Cancel();
        SetKeyboardFocusCues(true);
        if (_keyTips)
        {
            ExitKeyTips(true);
            return;
        }
        _priorFocus = FindForm()?.ActiveControl;
        _keyTips = true;
        _topTips = !_popups.HasOpen;
        _keyPrefix = "";
        Focus();
        Invalidate();
        _popups.InvalidateAll();
    }
    internal void ExitKeyTips(bool restore)
    {
        if (IsBackstageOpen && (Theme.BackstageStyle == RibbonBackstageStyle.Office2007 || _popups.Top?.OwnerElement is RibbonBackstageOverflow))
            _backstageSurface?.HideKeyTipsIfActive();
        _keyTips = false;
        _keyPrefix = "";
        Invalidate();
        _popups.InvalidateAll();
        if (restore && _priorFocus is { IsDisposed: false, CanFocus: true } prior && !ReferenceEquals(prior, this))
            prior.Focus();
    }
    internal void OpenDropDown(RibbonDropDownItem item)
    {
        if (IsInDesignMode)
            return;
        if (IsModal && ReferenceEquals(item, FileMenu)) return;
        if (ReferenceEquals(item, FileMenu) && FileMenuMode == RibbonFileMenuMode.Backstage)
        {
            IsBackstageOpen = !IsBackstageOpen;
            return;
        }
        if (IsBackstageOpen) return;
        if (_popups.SelectApplicationPane(item)) return;
        if (!_editors.CommitFocused() || !ReferenceEquals(item.Ribbon, this) || !item.EffectiveEnabled || !item.Visible) return;
        foreach (var surface in _popups.Surfaces.Reverse())
            if (surface.Targets.Where(t => ReferenceEquals(t.Element, item)).ToArray() is { Length: > 0 } rows)
            {
                var anchor = rows.Select(t => t.VisibleBounds).Where(r => !r.IsEmpty).Aggregate(Rectangle.Empty, (a, b) => a.IsEmpty ? b : Rectangle.Union(a, b));
                if (!anchor.IsEmpty)
                    _popups.Toggle(item, surface, anchor);
                return;
            }
        var bounds = Snapshot.Targets.Where(t => ReferenceEquals(t.Element, item)).Select(t => t.VisibleBounds).Where(r => !r.IsEmpty)
            .Aggregate(Rectangle.Empty, (a, b) => a.IsEmpty ? b : Rectangle.Union(a, b));
        if (!bounds.IsEmpty)
            _popups.Toggle(item, this, bounds);
    }
    internal void CloseDropDown(RibbonDropDownItem item)
    {
        if (ReferenceEquals(item, FileMenu) && IsBackstageOpen) IsBackstageOpen = false;
        else _popups.CloseMenu(CommandCatalog.Structure.Source(item) as RibbonDropDownItem ?? item, true);
    }
    internal bool IsInDesignMode => LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode;
    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && !_disposing)
        {
            _disposing = true;
            _backdropBuffer?.Dispose(); _backdropBuffer = null;
            _groupMotion?.Dispose();
            _motion?.Dispose();
            _scrollMotion?.Dispose(); _scrollMotion = null;
            _modalScope?.Release();
            ReleaseBackstageSurface();
            ReleaseCustomizationMenu();
            RibbonLocalization.Changed -= OnLocalizationChanged;
            _input.Dispose();
            _screenTips.Dispose();
            _popups.Dispose();
            _merges?.Dispose();
            _galleryStrips.Dispose();
            _editors.Dispose();
            _simplified.Dispose();
            foreach (var tab in Tabs.ToArray())
                tab.Dispose();
            Tabs.Clear();
            foreach (var entry in QuickAccessItems.ToArray()) entry.Dispose();
            QuickAccessItems.Clear();
            FileMenu.Dispose();
            ApplicationMenu.Dispose();
            Backstage.Dispose();
            MessageBar.Dispose();
            CommandCatalog.Dispose();
            QuickAccessOverflow.Dispose();
            _modalClose.Dispose();
            if (_mdiCaptionButtons is not null)
                foreach (var button in _mdiCaptionButtons) button.Dispose();
            _mdiCaptionChild = null;
            _defaultRenderer.Dispose();
            DisposeAutomation();
        }
        base.Dispose(disposing);
    }
}
