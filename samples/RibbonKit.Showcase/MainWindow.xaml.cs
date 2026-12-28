using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using RibbonKit.Animation;
using RibbonKit.Controls;
using RibbonKit.Interop;
using RibbonKit.Localization;
using RibbonKit.Theming;

namespace RibbonKit.Showcase;

internal readonly record struct ShowcaseApplicationSurfaceState(
    RibbonApplicationButtonShape ApplicationButtonShape,
    bool UsesApplicationMenu,
    RibbonBackstageDesign BackstageDesign,
    bool BackstageTranslucent);

/// <summary>
/// Main window of the showcase app, hosting the RibbonKit ribbon and demonstrating
/// gallery live preview: hovering a style previews it on the sample text, clicking
/// commits it, and leaving the gallery reverts to the committed style.
/// </summary>
public partial class MainWindow : RibbonWindow
{
    private static readonly string SettingsFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RibbonKitShowcase");

    // Where this app persists the user's ribbon customizations between runs. A real app
    // would use its own product folder; LocalApplicationData keeps it per-user, per-machine.
    private static readonly string CustomizationFile = Path.Combine(
        SettingsFolder,
        "ribbon-customization.json");

    // Appearance is intentionally separate from structural ribbon customization. Importing or
    // resetting tabs/QAT must never switch theme, File surface, or a DWM window material.
    private static readonly string AppearancePreferencesFile = Path.Combine(
        SettingsFolder,
        "appearance-preferences.json");

    private string _committedStyle = "Normal";

    // The factory ribbon captured at startup (before saved edits are applied) — the layout
    // the customize page's Reset button restores.
    private string? _baselineLayout;

    // The Office 2007 application menu, declared in XAML so the designer renders it, then parked
    // here. Ribbon.ApplicationMenu WINS over Ribbon.Backstage whenever it is set, and this app
    // wants the backstage by default — so it is detached at startup and handed back by the
    // saved File-surface choice or the "2007 Menu" toggle, independently of theme. A real app
    // that ships one File surface just leaves it assigned in XAML and never touches this.
    private readonly RibbonApplicationMenu _applicationMenu;
    private CrystalMainWindowPresentation? _crystalPresentation;
    private AcrylicGlassPresentation? _acrylicGlassPresentation;
    private readonly List<MdiDemo> _mdiDemos = new();
    private LocalizationRtlDemo? _localizationRtlDemo;
    private string? _customAccent;
    private ShowcaseBackdropPreference _preferredBackdrop;
    private RibbonWindowFrameAppearance _preferredFrameAppearance;
    private bool _useAccentForAeroFrame;
    private double _aeroFrameTintIntensity =
        ShowcaseAppearancePreferences.DefaultAeroFrameTintIntensity;
    private bool _restoringAppearance;
    private bool _frameAppearanceSync;
    private bool _syncingThemeGallery;
    private bool? _glassTreatmentOverride;
    private bool _glassTreatmentSync;

    internal event EventHandler? ApplicationSurfaceChanged;

    internal ShowcaseApplicationSurfaceState ApplicationSurfaceState => new(
        MainRibbon.ApplicationButtonShape,
        MainRibbon.ApplicationMenu is not null,
        ShowcaseBackstage.Design,
        ShowcaseBackstage.Translucent);

    public MainWindow()
    {
        InitializeComponent();
        var fonts = new ListCollectionView(new[]
        {
            new FontChoice("Calibri", "Common fonts"),
            new FontChoice("Segoe UI", "Common fonts"),
            new FontChoice("Arial", "Other fonts"),
            new FontChoice("Times New Roman", "Other fonts"),
            new FontChoice("Consolas", "Other fonts"),
            new FontChoice("Georgia", "Other fonts"),
        });
        fonts.GroupDescriptions.Add(new PropertyGroupDescription(nameof(FontChoice.Section)));
        FontFamilyCombo.ItemsSource = fonts;
        FontFamilyCombo.SelectedIndex = 0;
        InitializeFeatureSelectors();
        var documentTransition = new ShowcaseContentTransition(MainRibbon, DocumentSurface);
        Closed += (_, _) => documentTransition.Dispose();

        _applicationMenu = ShowcaseApplicationMenu;
        MainRibbon.ApplicationMenu = null;
        InitializeSamples();
        SyncThemeGallery(ThemeManager.CurrentTheme ?? RibbonTheme.Office2024);
        SyncGlassTreatmentToggle();

        Loaded += OnWindowLoaded;
    }

    private void InitializeFeatureSelectors()
    {
        // Inactive tabs and borrowed popup content need not share the Window's
        // namescope. Keep an explicit owner so policy also reaches command copies.
        var simplifiedEnabled = new MultiBinding
        {
            Mode = BindingMode.OneWay,
            Converter = new SimplifiedRibbonPermissionConverter(),
        };
        simplifiedEnabled.Bindings.Add(new Binding(nameof(Ribbon.IsSimplifiedRibbonEnabled)) { Source = MainRibbon });
        simplifiedEnabled.Bindings.Add(new Binding(nameof(Ribbon.CanUserChangeLayoutMode)) { Source = MainRibbon });
        SimplifiedRibbonToggle.SetBinding(IsEnabledProperty, simplifiedEnabled);
        TouchModeSelector.SetBinding(IsEnabledProperty, new Binding(nameof(Ribbon.CanUserChangeDensity))
        {
            Source = MainRibbon,
            Mode = BindingMode.OneWay,
        });
    }

    private sealed class SimplifiedRibbonPermissionConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
            values.Length == 2 && values[0] is true && values[1] is true;

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnWindowLoaded; // One-shot: capture the baseline and restore once.

        // Capture the pristine ribbon FIRST — this is the Reset target, so it must be taken
        // before any saved customization is layered on.
        _baselineLayout = RibbonCustomizationSerializer.Serialize(MainRibbon);

        // Then restore the user's saved customizations, if the file exists. Apply tolerates a
        // missing/foreign/corrupt string, so a bad file just leaves the factory ribbon.
        try
        {
            if (File.Exists(CustomizationFile))
            {
                RibbonCustomizationSerializer.Apply(MainRibbon, File.ReadAllText(CustomizationFile));
            }
        }
        catch (IOException)
        {
            // Unreadable file — start from the factory ribbon.
        }
        catch (UnauthorizedAccessException)
        {
        }

        RestoreAppearancePreferences();
        DependencyPropertyDescriptor.FromProperty(Ribbon.LayoutModeProperty, typeof(Ribbon))
            .AddValueChanged(MainRibbon, (_, _) =>
            {
                SimplifiedRibbonToggle.IsChecked = MainRibbon.LayoutMode == RibbonLayoutMode.Simplified;
                SaveAppearancePreferences();
            });
        SimplifiedRibbonToggle.IsChecked = MainRibbon.LayoutMode == RibbonLayoutMode.Simplified;

        // Persist QAT edits made OUTSIDE the options dialog too: right-click "Add/Remove from
        // Quick Access Toolbar" mutates QuickAccessItems, and the placement menu changes
        // QuickAccessPosition — neither goes through the dialog's Apply. Subscribe AFTER the
        // restore above so replaying the saved state doesn't itself trigger a save.
        MainRibbon.QuickAccessItems.CollectionChanged += (_, _) => SaveCustomization();
        MainRibbon.SimplifiedCustomizationChanged += (_, _) => SaveCustomization();
        MainRibbon.SimplifiedCustomizeRequested += (_, _) => OpenOptionsDialog(OptionsPageKind.SimplifiedRibbon);
        DependencyPropertyDescriptor
            .FromProperty(Ribbon.QuickAccessPositionProperty, typeof(Ribbon))
            ?.AddValueChanged(MainRibbon, (_, _) => SaveCustomization());
        DependencyPropertyDescriptor
            .FromProperty(Ribbon.IsQuickAccessVisibleProperty, typeof(Ribbon))
            ?.AddValueChanged(MainRibbon, (_, _) => SaveCustomization());
    }

    // Persists the ribbon's current customization; called when the options dialog applies.
    private void SaveCustomization()
    {
        if (_restoringAppearance || _changingSamples || _overflowPreviewItems.Count > 0) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CustomizationFile)!);
            File.WriteAllText(CustomizationFile, RibbonCustomizationSerializer.Serialize(MainRibbon));
        }
        catch (IOException)
        {
            // Best-effort persistence — a locked/unwritable file just isn't saved this time.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private void RestoreAppearancePreferences()
    {
        ShowcaseAppearancePreferences preferences = new();
        try
        {
            if (File.Exists(AppearancePreferencesFile)
                && ShowcaseAppearancePreferencesSerializer.TryDeserialize(
                    File.ReadAllText(AppearancePreferencesFile),
                    out ShowcaseAppearancePreferences restored))
            {
                preferences = restored;
            }
        }
        catch (IOException)
        {
            // Unreadable preferences are equivalent to first run.
        }
        catch (UnauthorizedAccessException)
        {
        }

        ApplyAppearancePreferences(preferences);
    }

    internal void ApplyAppearancePreferences(ShowcaseAppearancePreferences preferences)
    {
        _restoringAppearance = true;
        try
        {
            ApplyMotionLevel(preferences.MotionLevel);
            ApplyTabContentFade(preferences.FadeTabContent);
            FadeTabContentToggle.IsChecked = preferences.FadeTabContent;
            _glassTreatmentOverride = preferences.GlassTreatment;
            // Restore the palette before the independent, saved File-surface choice.
            ApplyTheme(preferences.Theme);

            DarkModeToggle.IsChecked = preferences.DarkMode;
            MainRibbon.Density = preferences.TouchMode ? RibbonDensity.Touch : RibbonDensity.Compact;
            MainRibbon.LayoutMode = preferences.SimplifiedRibbon ? RibbonLayoutMode.Simplified : RibbonLayoutMode.Classic;
            AccentedTitleBarToggle.IsChecked = preferences.AccentedTitleBar;
            MainRibbon.QuickAccessIconAppearance = preferences.QuickAccessIconAppearance;
            SyncQatIconAppearanceLabel();
            ApplyAccentPreference(preferences.Accent);

            _preferredFrameAppearance = preferences.FrameAppearance;
            SyncFrameToggles();
            ApplyFrameAppearancePreference();

            _useAccentForAeroFrame = preferences.UseAccentForAeroFrame;
            UseAccentForAeroFrameToggle.IsChecked = preferences.UseAccentForAeroFrame;
            _aeroFrameTintIntensity = preferences.AeroFrameTintIntensity;
            AeroFrameTintIntensitySlider.Value = preferences.AeroFrameTintIntensity;
            ApplyAeroFrameTintPreference();

            ShowcaseBackstage.Design = preferences.BackstageDesign;
            ShowcaseBackstage.NavigationItemLayout = preferences.BackstageNavigationLayout;
            ShowcaseBackstage.NavigationWidth = preferences.BackstageNavigationWidth ?? double.NaN;
            SyncBackstageLayoutLabel();
            BackstageTranslucentToggle.IsChecked = preferences.BackstageTranslucent;
            ApplicationMenuToggle.IsChecked =
                preferences.FileSurface == ShowcaseFileSurface.ApplicationMenu;

            _preferredBackdrop = preferences.Backdrop;
            switch (preferences.Backdrop)
            {
                case ShowcaseBackdropPreference.Mica:
                    MicaToggle.IsChecked = true;
                    break;
                case ShowcaseBackdropPreference.Acrylic:
                    AcrylicToggle.IsChecked = true;
                    break;
                default:
                    MicaToggle.IsChecked = false;
                    AcrylicToggle.IsChecked = false;
                    break;
            }

            NotifyApplicationSurfaceChanged();
        }
        finally
        {
            _restoringAppearance = false;
        }
    }

    private void SaveAppearancePreferences()
    {
        if (_restoringAppearance)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(SettingsFolder);
            File.WriteAllText(
                AppearancePreferencesFile,
                ShowcaseAppearancePreferencesSerializer.Serialize(CaptureAppearancePreferences()));
        }
        catch (IOException)
        {
            // Best-effort per-user preferences; keep the live selection when persistence fails.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    internal ShowcaseAppearancePreferences CaptureAppearancePreferences() => new()
    {
        Theme = ThemeManager.CurrentTheme ?? RibbonTheme.Office2024,
        Accent = _customAccent,
        DarkMode = ThemeManager.IsDarkMode,
        TouchMode = MainRibbon.Density == RibbonDensity.Touch,
        SimplifiedRibbon = MainRibbon.LayoutMode == RibbonLayoutMode.Simplified,
        MotionLevel = RibbonAnimation.GlobalLevel,
        FadeTabContent = MainRibbon.TabContentAnimation == RibbonTabContentAnimation.Fade,
        AccentedTitleBar = ThemeManager.IsAccentedTitleBar,
        QuickAccessIconAppearance = MainRibbon.QuickAccessIconAppearance,
        FrameAppearance = _preferredFrameAppearance,
        UseAccentForAeroFrame = _useAccentForAeroFrame,
        AeroFrameTintIntensity = _aeroFrameTintIntensity,
        BackstageDesign = ShowcaseBackstage.Design,
        BackstageNavigationLayout = ShowcaseBackstage.NavigationItemLayout,
        BackstageNavigationWidth = double.IsNaN(ShowcaseBackstage.NavigationWidth) ? null : ShowcaseBackstage.NavigationWidth,
        BackstageTranslucent = ShowcaseBackstage.Translucent,
        FileSurface = MainRibbon.ApplicationMenu is null
            ? ShowcaseFileSurface.Backstage
            : ShowcaseFileSurface.ApplicationMenu,
        Backdrop = _preferredBackdrop,
        GlassTreatment = _glassTreatmentOverride,
    };

    // Demo: disable a plain button, a split button, and a whole group together so their disabled
    // (greyed, non-interactive) states are visible. Disabling a RibbonGroup cascades IsEnabled to
    // every control inside it — the whole Font group greys out from one flag.
    private void OnToggleDisableSamples(object sender, RoutedEventArgs e)
    {
        bool disabled = (sender as RibbonToggleButton)?.IsChecked == true;
        bool enabled = !disabled;

        if (DemoButtonTarget is not null)
        {
            DemoButtonTarget.IsEnabled = enabled;
        }

        if (DemoSplitTarget is not null)
        {
            DemoSplitTarget.IsEnabled = enabled;
        }

        if (DemoGroupTarget is not null)
        {
            DemoGroupTarget.IsEnabled = enabled;
        }
    }

    private void OnAddMessage(object sender, RoutedEventArgs e)
    {
        RibbonMessage? nextMessage = new[] { ProtectedViewMessage, SecurityNoticeMessage, UnavailableActionMessage }
            .FirstOrDefault(message => !message.IsOpen);

        if (nextMessage is null)
        {
            StatusReady.Content = "All sample messages are already visible";
            return;
        }

        nextMessage.IsOpen = true;
        StatusReady.Content = $"Message added: {nextMessage.Title}";
    }

    private void OnThemeGalleryChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingThemeGallery || ThemeGallery is null
            || GetStyleTag(ThemeGallery.SelectedItem) is not { } tag
            || !Enum.TryParse(tag, out RibbonTheme theme))
            return;

        ApplyTheme(theme);
    }

    private void SyncThemeGallery(RibbonTheme theme)
    {
        _syncingThemeGallery = true;
        try
        {
            ThemeGallery.SelectedItem = ThemeGallery.Items.Cast<object>()
                .FirstOrDefault(item => GetStyleTag(item) == theme.ToString());
        }
        finally { _syncingThemeGallery = false; }
    }

    private void ApplyTheme(RibbonTheme theme)
    {
        _acrylicGlassPresentation?.Apply(false, false);
        ThemeManager.Apply(Application.Current, theme);
        if (theme == RibbonTheme.CrystalLight)
        {
            (_crystalPresentation ??= new CrystalMainWindowPresentation(
                this, MainRibbon, _applicationMenu, ShowcaseBackstage))
                .Apply(true, CrystalTint());
        }
        else
            _crystalPresentation?.Apply(false);
        // Showcase pairs each palette with a starting Backstage design. The
        // File-surface toggle remains independent, and manual layout choices
        // still override this until another theme is selected.
        ShowcaseBackstage.Design = theme switch
        {
            RibbonTheme.CrystalLight => RibbonBackstageDesign.CrystalSidebar,
            RibbonTheme.Office2013 or RibbonTheme.Office2019 or RibbonTheme.Office2021 => RibbonBackstageDesign.Classic,
            RibbonTheme.Office2010 or RibbonTheme.WindowsXpLunaBlue => RibbonBackstageDesign.Classic2010,
            RibbonTheme.Office2007 => RibbonBackstageDesign.Classic2007,
            _ => RibbonBackstageDesign.Modern, // Office 2024 and Office 2024 Flat.
        };
        UpdateDetachedDemoThemes();
        bool supportsDarkMode = ThemeManager.SupportsDarkMode(theme);
        DarkModeToggle.IsEnabled = supportsDarkMode;
        DarkModeToggle.Visibility = supportsDarkMode ? Visibility.Visible : Visibility.Collapsed;

        bool is2007 = theme == RibbonTheme.Office2007;
        bool is2010 = theme == RibbonTheme.Office2010;
        bool luna = theme == RibbonTheme.WindowsXpLunaBlue;
        ApplyFileSampleAppearance(luna);

        AeroFrameGroup.IsEnabled = is2007 || is2010 || luna;
        AeroFrameGroup.Header = luna ? "Window Frame" : "Aero Frame";
        LunaFrameToggle.Visibility = luna ? Visibility.Visible : Visibility.Collapsed;
        LunaFrameToggle.IsEnabled = luna;
        AeroFrameSettingsPanel.Visibility = luna ? Visibility.Collapsed : Visibility.Visible;
        Office2007AeroFrameToggle.Visibility = is2007
            ? Visibility.Visible
            : Visibility.Collapsed;
        Office2010AeroFrameToggle.Visibility = is2010
            ? Visibility.Visible
            : Visibility.Collapsed;
        ApplyFrameAppearancePreference();
        ApplyAeroFrameTintPreference();
        UpdateBackdropSurfaceTransparency();
        SyncGlassTreatmentToggle();
        RefreshGlassTreatment();
        NotifyApplicationSurfaceChanged();
        SyncThemeGallery(theme);
        UpdateDocumentEffects();
        SaveAppearancePreferences();
    }

    private void OnToggleDarkMode(object sender, RoutedEventArgs e)
    {
        bool enabled = (sender as RibbonToggleButton)?.IsChecked == true;
        ThemeManager.SetDarkMode(Application.Current, enabled);
        RefreshCrystalTint();
        SaveAppearancePreferences();
    }

    private void ApplyFileSampleAppearance(bool luna)
    {
        // Keep the existing design and saved File-surface choice across palette changes.
        ApplicationMenuToggle.Header = luna ? "Luna Menu" : "2007 Menu";
        ApplicationMenuToggle.ScreenTipTitle = luna ? "Luna application menu" : "Office 2007 application menu";
        Classic2010Design.Header = luna ? "Luna Backstage" : "2010 Glass";
        Classic2010Design.ToolTip = luna ? "Two panels beneath the blue title bar, with a green Back button."
            : "Glass navigation with a glossy selected marker.";
        SyncBackstageLayoutLabel();

        // Showcase owns the document samples. Wrap the two sections at narrow
        // widths and keep the custom draft command reachable in a short window.
        HomePageScroll.VerticalScrollBarVisibility = luna ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        HomeSections.Orientation = luna ? Orientation.Horizontal : Orientation.Vertical;
        HomeNewSection.Margin = luna ? new Thickness(0, 0, 36, 0) : default;
        HomeTemplates.ItemHeight = luna ? 182 : double.NaN;
        BackstageInfoPage.Icon = luna ? (ImageSource)FindResource("Icon.Backstage") : null;
        if (luna)
            Resources["Showcase.FileDocumentIcon"] = BackstageInfoPage.Icon;
        else
            Resources.Remove("Showcase.FileDocumentIcon");
    }

    // Swap which surface the File button opens. Assigning ApplicationMenu is all it takes: the
    // ribbon routes IsBackstageOpen to whichever surface is set, and the button, the orb's
    // stay-visible rule and the title-bar QAT all follow from there.
    private void OnToggleApplicationMenu(object sender, RoutedEventArgs e)
    {
        bool useMenu = (sender as RibbonToggleButton)?.IsChecked == true;

        MainRibbon.IsBackstageOpen = false; // Never leave one surface up while swapping to the other.
        MainRibbon.ApplicationMenu = useMenu ? _applicationMenu : null;
        NotifyApplicationSurfaceChanged();
        SaveAppearancePreferences();
    }

    // Every command inside the application menu — nav rows, pane rows, recent documents. The menu
    // closes itself on any click it does not deliberately swallow, so there is nothing to do here
    // but the app's own work.
    private void OnApplicationMenuCommand(object sender, RoutedEventArgs e)
    {
        string label = sender switch
        {
            RibbonApplicationMenuItem item => item.Header?.ToString() ?? "?",
            ContentControl content => content.Content?.ToString() ?? "?",
            _ => "?",
        };

        StatusReady.Content = $"Application menu: {label}";
    }

    private void OnBackstageClosed(object? sender, EventArgs e) =>
        StatusReady.Content = "Backstage closed";

    // Ordinary WPF controls inside arbitrary Backstage/application-menu content can opt into the
    // current surface's KeyTip level with rk:KeyTip.Keys; invocation remains the control's native
    // Click/command behavior.
    private void OnCustomSurfaceCommand(object sender, RoutedEventArgs e)
    {
        string label = (sender as ContentControl)?.Content?.ToString() ?? "Custom action";
        StatusReady.Content = $"Custom File-surface action: {label}";
    }

    private void OnToggleAccentTitleBar(object sender, RoutedEventArgs e)
    {
        ThemeManager.SetAccentedTitleBar(
            Application.Current,
            (sender as RibbonToggleButton)?.IsChecked == true);
        RefreshGlassTreatment();
        SaveAppearancePreferences();
    }

    private void OnSelectQatIconAppearance(object sender, RoutedEventArgs e)
    {
        if ((sender as RibbonMenuItem)?.Tag is not RibbonQuickAccessIconAppearance appearance) return;
        MainRibbon.QuickAccessIconAppearance = appearance;
        SyncQatIconAppearanceLabel();
        SaveAppearancePreferences();
    }

    private void SyncQatIconAppearanceLabel() =>
        QatIconAppearanceSelector.Header = MainRibbon.QuickAccessIconAppearance switch
        {
            RibbonQuickAccessIconAppearance.ColorWithGlow => "Color with Glow",
            RibbonQuickAccessIconAppearance.AdaptiveColor => "Adaptive Color",
            RibbonQuickAccessIconAppearance.Original => "Original",
            RibbonQuickAccessIconAppearance.ForegroundTint => "Foreground Tint",
            _ => "White Overlay",
        };

    private void OnAccentGalleryChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AccentGallery is null || GetStyleTag(AccentGallery.SelectedItem) is not { } tag)
        {
            return;
        }

        if (tag == "reset")
        {
            _customAccent = null;
            ThemeManager.ClearAccent(Application.Current);
        }
        else if (ColorConverter.ConvertFromString(tag) is Color color)
        {
            _customAccent = $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
            ThemeManager.SetAccent(Application.Current, color);
        }

        ApplyAeroFrameTintPreference();
        RefreshCrystalTint();
        SaveAppearancePreferences();
    }

    private void ApplyAccentPreference(string? accent)
    {
        _customAccent = ShowcaseAppearancePreferencesSerializer.NormalizeAccent(accent);

        if (_customAccent is null)
        {
            ThemeManager.ClearAccent(Application.Current);
        }
        else if (ColorConverter.ConvertFromString(_customAccent) is Color color)
        {
            ThemeManager.SetAccent(Application.Current, color);
        }

        object? matchingItem = AccentGallery.Items
            .Cast<object>()
            .FirstOrDefault(item =>
            {
                string? tag = GetStyleTag(item);
                return _customAccent is null
                    ? tag == "reset"
                    : ShowcaseAppearancePreferencesSerializer.NormalizeAccent(tag) == _customAccent;
            });
        AccentGallery.SelectedItem = matchingItem;
        ApplyAeroFrameTintPreference();
        RefreshCrystalTint();
    }

    private Color? CrystalTint() => _customAccent is not null
        && ColorConverter.ConvertFromString(_customAccent) is Color color ? color : null;

    private void RefreshCrystalTint()
    {
        _acrylicGlassPresentation?.Apply(false, false);
        if (ThemeManager.CurrentTheme == RibbonTheme.CrystalLight)
            _crystalPresentation?.Apply(true, CrystalTint());
        UpdateDetachedDemoThemes();
        RefreshGlassTreatment();
    }

    private void UpdateDetachedDemoThemes()
    {
        bool crystal = ThemeManager.CurrentTheme == RibbonTheme.CrystalLight;
        Color? tint = crystal ? CrystalTint() : null;
        foreach (MdiDemo demo in _mdiDemos)
            demo.ApplyCrystal(crystal, tint);
        _localizationRtlDemo?.ApplyCrystal(crystal, tint);
    }

    private void OnToggleGlassTreatment(object sender, RoutedEventArgs e)
    {
        if (_glassTreatmentSync || GlassTreatmentToggle is null || !GlassTreatmentToggle.IsEnabled) return;
        _glassTreatmentOverride = GlassTreatmentToggle.IsChecked == true;
        RefreshGlassTreatment();
        SaveAppearancePreferences();
    }

    private void OnSelectDensity(object sender, RoutedEventArgs e)
    {
        if (MainRibbon is null || !MainRibbon.CanUserChangeDensity || sender is not RibbonMenuItem { Tag: RibbonDensity density }) return;
        MainRibbon.SetCurrentValue(Ribbon.DensityProperty, density);
        SaveAppearancePreferences();
    }

    private void OnToggleSimplifiedRibbon(object sender, RoutedEventArgs e)
    {
        if (MainRibbon is null || !MainRibbon.IsSimplifiedRibbonEnabled || !MainRibbon.CanUserChangeLayoutMode || SimplifiedRibbonToggle is null) return;
        MainRibbon.SetCurrentValue(Ribbon.LayoutModeProperty, SimplifiedRibbonToggle.IsChecked == true ? RibbonLayoutMode.Simplified : RibbonLayoutMode.Classic);
    }

    private void SyncGlassTreatmentToggle()
    {
        if (GlassTreatmentToggle is null) return;
        _glassTreatmentSync = true;
        try
        {
            bool supported = SupportsGlassTreatment(ThemeManager.CurrentTheme);
            GlassTreatmentToggle.IsEnabled = supported;
            GlassTreatmentToggle.IsChecked = supported && (_glassTreatmentOverride
                ?? ThemeManager.CurrentTheme == RibbonTheme.CrystalLight);
        }
        finally { _glassTreatmentSync = false; }
    }

    private void RefreshGlassTreatment()
    {
        bool enabled = (ActiveBackdrop is RibbonBackdrop.Mica or RibbonBackdrop.Acrylic)
            && SupportsGlassTreatment(ThemeManager.CurrentTheme)
            && (_glassTreatmentOverride
                ?? ThemeManager.CurrentTheme == RibbonTheme.CrystalLight);
        (_acrylicGlassPresentation ??= new AcrylicGlassPresentation(this, MainRibbon))
            .Apply(enabled, ThemeManager.IsDarkMode);
    }

    // The legacy generations already expose their own optional Aero treatment.
    // Keep the saved modern Glass choice while those themes are active.
    private static bool SupportsGlassTreatment(RibbonTheme? theme) =>
        theme is not (RibbonTheme.Office2007 or RibbonTheme.Office2010 or RibbonTheme.WindowsXpLunaBlue);

    private void OnSelectMotionLevel(object sender, RoutedEventArgs e)
    {
        if (sender is not RibbonMenuItem { Tag: RibbonAnimationLevel level }) return;
        ApplyMotionLevel(level);
        SaveAppearancePreferences();
    }

    private void ApplyMotionLevel(RibbonAnimationLevel level)
    {
        var selected = MotionLevelSelector.Items.OfType<RibbonMenuItem>().Single(item => Equals(item.Tag, level));
        RibbonAnimation.GlobalLevel = level;
        MotionLevelSelector.Header = selected.Header;
        MotionLevelSelector.Icon = selected.Icon;
        MotionLevelSelector.LargeIcon = selected.Icon;
    }

    private void OnToggleTabContentFade(object sender, RoutedEventArgs e)
    {
        if (MainRibbon is null || sender is not RibbonToggleButton toggle) return;
        ApplyTabContentFade(toggle.IsChecked == true);
        SaveAppearancePreferences();
    }

    private void ApplyTabContentFade(bool enabled) =>
        MainRibbon.TabContentAnimation = enabled
            ? RibbonTabContentAnimation.Fade : RibbonTabContentAnimation.SlideDown;

    private void OnToggleRespectSystemMotion(object sender, RoutedEventArgs e) =>
        RibbonAnimation.RespectSystemReduceMotion = (sender as RibbonToggleButton)?.IsChecked == true;

    private void OnSetBackstageNavigationLayout(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string label } && Enum.TryParse(label, out BackstageNavigationItemLayout layout))
        {
            ShowcaseBackstage.NavigationItemLayout = layout;
            SaveAppearancePreferences();
        }
    }

    private void OnSetBackstageNavigationWidth(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string width })
        {
            ShowcaseBackstage.NavigationWidth = width == "Auto" ? double.NaN
                : double.Parse(width, CultureInfo.InvariantCulture);
            SaveAppearancePreferences();
        }
    }

    private void OnSelectBackstageDesign(object sender, RoutedEventArgs e)
    {
        if (ShowcaseBackstage is not null
            && (sender as RibbonMenuItem)?.Tag is string tag
            && Enum.TryParse(tag, out RibbonBackstageDesign design))
        {
            ShowcaseBackstage.Design = design;
            SyncBackstageLayoutLabel();
            NotifyApplicationSurfaceChanged();
            SaveAppearancePreferences();
        }
    }

    private void SyncBackstageLayoutLabel()
    {
        BackstageLayoutSelector.Header = BackstageLayoutSelector.Items
            .OfType<RibbonMenuItem>()
            .FirstOrDefault(item => item.Tag is string tag
                && tag == ShowcaseBackstage.Design.ToString())?.Header ?? "Backstage layout";
    }

    // Frosted-acrylic backstage: turn it semi-transparent and let the Ribbon strongly blur the
    // content behind it. Takes effect the next time the File menu opens.
    private void OnToggleBackstageTranslucent(object sender, RoutedEventArgs e)
    {
        if (ShowcaseBackstage is not null)
        {
            ShowcaseBackstage.Translucent = (sender as RibbonToggleButton)?.IsChecked == true;
            NotifyApplicationSurfaceChanged();
            SaveAppearancePreferences();
        }
    }

    // True while THIS code is flipping a backdrop toggle (undoing a rejected check, or
    // unchecking the other material). The Checked/Unchecked handlers bail out during a
    // programmatic flip so it never cascades into a second apply/teardown.
    private bool _backdropSync;

    private void OnToggleMica(object sender, RoutedEventArgs e) =>
        ToggleBackdrop(
            sender as RibbonToggleButton,
            RibbonBackdrop.Mica,
            ShowcaseBackdropPreference.Mica,
            AcrylicToggle);

    private void OnToggleAcrylic(object sender, RoutedEventArgs e) =>
        ToggleBackdrop(
            sender as RibbonToggleButton,
            RibbonBackdrop.Acrylic,
            ShowcaseBackdropPreference.Acrylic,
            MicaToggle);

    private void OnToggleOffice2007AeroFrame(object sender, RoutedEventArgs e) =>
        SelectFrameAppearance(sender, RibbonWindowFrameAppearance.Office2007Aero);

    private void OnToggleOffice2010AeroFrame(object sender, RoutedEventArgs e) =>
        SelectFrameAppearance(sender, RibbonWindowFrameAppearance.Office2010Aero);

    private void OnToggleLunaFrame(object sender, RoutedEventArgs e) =>
        SelectFrameAppearance(sender, RibbonWindowFrameAppearance.Luna);

    private void SelectFrameAppearance(object sender, RibbonWindowFrameAppearance appearance)
    {
        if (_frameAppearanceSync || sender is not RibbonToggleButton toggle) return;

        _preferredFrameAppearance = toggle.IsChecked == true
            ? appearance
            : RibbonWindowFrameAppearance.Default;
        SyncFrameToggles();
        ApplyFrameAppearancePreference();
        SaveAppearancePreferences();
    }

    private void SyncFrameToggles()
    {
        _frameAppearanceSync = true;
        try
        {
            Office2007AeroFrameToggle.IsChecked = _preferredFrameAppearance == RibbonWindowFrameAppearance.Office2007Aero;
            Office2010AeroFrameToggle.IsChecked = _preferredFrameAppearance == RibbonWindowFrameAppearance.Office2010Aero;
            LunaFrameToggle.IsChecked = _preferredFrameAppearance == RibbonWindowFrameAppearance.Luna;
        }
        finally { _frameAppearanceSync = false; }
    }

    private void OnToggleAeroFrameAccent(object sender, RoutedEventArgs e)
    {
        _useAccentForAeroFrame =
            (sender as RibbonCheckBox)?.IsChecked == true;
        ApplyAeroFrameTintPreference();
        SaveAppearancePreferences();
    }

    private void OnAeroFrameTintIntensityChanged(
        object sender,
        RoutedPropertyChangedEventArgs<double> e)
    {
        _aeroFrameTintIntensity = e.NewValue;
        if (AeroFrameTintIntensityValue is not null)
        {
            AeroFrameTintIntensityValue.Text = e.NewValue.ToString("P0", CultureInfo.CurrentCulture);
        }

        // Value is assigned while InitializeComponent builds the Slider. The named ribbon and
        // persistence surfaces are not ready until the window has completed initialization.
        if (!IsInitialized)
        {
            return;
        }

        ApplyAeroFrameTintPreference();
        SaveAppearancePreferences();
    }

    private void OnResetAeroFrameTintIntensity(object sender, RoutedEventArgs e) =>
        AeroFrameTintIntensitySlider.Value =
            ShowcaseAppearancePreferences.DefaultAeroFrameTintIntensity;

    private void ApplyFrameAppearancePreference()
    {
        RibbonTheme? theme = ThemeManager.CurrentTheme;
        FrameAppearance = _preferredFrameAppearance switch
        {
            RibbonWindowFrameAppearance.Office2007Aero when theme == RibbonTheme.Office2007 =>
                RibbonWindowFrameAppearance.Office2007Aero,
            RibbonWindowFrameAppearance.Office2010Aero when theme == RibbonTheme.Office2010 =>
                RibbonWindowFrameAppearance.Office2010Aero,
            RibbonWindowFrameAppearance.Luna when theme == RibbonTheme.WindowsXpLunaBlue =>
                RibbonWindowFrameAppearance.Luna,
            _ => RibbonWindowFrameAppearance.Default,
        };

        AeroFrameSettingsPanel.IsEnabled =
            FrameAppearance is RibbonWindowFrameAppearance.Office2007Aero or RibbonWindowFrameAppearance.Office2010Aero;
        UpdateBackdropSurfaceTransparency();
    }

    private void ApplyAeroFrameTintPreference()
    {
        AeroFrameTintIntensity = _aeroFrameTintIntensity;

        if (!_useAccentForAeroFrame)
        {
            // Return control to the shared style's DynamicResource so the selected generation and
            // dark palette continue to flow without a stale local brush.
            ClearValue(AeroFrameTintProperty);
            return;
        }

        Color accent = Application.Current.TryFindResource("RibbonKit.Brushes.Accent") is
            SolidColorBrush accentBrush
                ? accentBrush.Color
                : Color.FromRgb(0x2B, 0x57, 0x9A);
        var frameBrush = new SolidColorBrush(Color.FromRgb(accent.R, accent.G, accent.B));
        frameBrush.Freeze();
        AeroFrameTint = frameBrush;
    }

    // Shared Mica/Acrylic plumbing: both are DWM system backdrops applied the same way, and a
    // window has exactly ONE — so checking one material overwrites the DWM attribute and
    // silently unchecks the other toggle (the transparent-window setup below is shared and stays).
    private void ToggleBackdrop(
        RibbonToggleButton? toggle,
        RibbonBackdrop backdrop,
        ShowcaseBackdropPreference preference,
        RibbonToggleButton? other)
    {
        if (_backdropSync || toggle is null)
        {
            return;
        }

        if (toggle.IsChecked == true)
        {
            // Keep the requested preference even when this launch cannot apply it. The settings
            // file is a preference contract; the unchecked toggle is the truthful runtime state.
            _preferredBackdrop = preference;

            // System backdrops need Windows 11 22H2+. If the DWM rejects it, undo the toggle
            // (guarded, so the Unchecked event doesn't run a pointless teardown) and stop.
            if (!MicaHelper.TrySetBackdrop(this, backdrop))
            {
                _backdropSync = true;
                toggle.IsChecked = false;
                _backdropSync = false;
                SaveAppearancePreferences();
                return;
            }

            // One backdrop per window: the TrySetBackdrop above already replaced the other
            // material at the DWM level, so just sync the other toggle's visual state.
            if (other?.IsChecked == true)
            {
                _backdropSync = true;
                other.IsChecked = false;
                _backdropSync = false;
            }

            // The backdrop only composites where the DWM glass reaches: without extending
            // the glass across the client area, a transparent window renders BLACK.
            MicaHelper.ExtendGlassFrame(this, full: true);

            // Strip WS_SYSMENU so the DWM's native min/max/close buttons don't show through a
            // transparent title bar and overlap our custom caption buttons.
            MicaHelper.ShowNativeCaptionButtons(this, false);

            // Let the title bar go transparent so the material shows through it — but only for
            // the 2024 look with a non-colored title bar (ThemeManager enforces that rule and
            // re-derives it across theme/accent changes, so switching themes no longer reverts it).
            ThemeManager.SetTitleBarBackdrop(Application.Current, true);
            UpdateBackdropSurfaceTransparency();

            // Backstage translucency is an independent app preference. Leave its current value
            // alone: false keeps the material in the title/ribbon chrome, while true deliberately
            // lets the library's translucent Backstage treatment reveal it.
        }
        else
        {
            _preferredBackdrop = ShowcaseBackdropPreference.None;
            MicaHelper.TrySetBackdrop(this, RibbonBackdrop.None);

            // Do NOT collapse the glass frame here. The RibbonWindow template keeps
            // GlassFrameThickness="-1" as its resting state, and that extended glass is what
            // gives the window its Windows 11 border and rounded corners (WindowChrome strips
            // the native non-client frame, so the DWM glass is all that renders them).
            // Collapsing it to 0 destroys the border/corners — and there's no black-background
            // risk to avoid, because the visible content is opaque white again below.
            MicaHelper.ShowNativeCaptionButtons(this, true);
            ThemeManager.SetTitleBarBackdrop(Application.Current, false);
            UpdateBackdropSurfaceTransparency();
        }

        RefreshCrystalTint();
        SaveAppearancePreferences();
    }

    private void UpdateBackdropSurfaceTransparency()
    {
        if (ActiveBackdrop == RibbonBackdrop.None || FrameAppearance == RibbonWindowFrameAppearance.Luna)
        {
            SetResourceReference(
                Control.BackgroundProperty,
                "RibbonKit.Brushes.Window.Background");
            MainContentArea.SetResourceReference(
                Panel.BackgroundProperty,
                "RibbonKit.Brushes.Window.Background");
            return;
        }

        Background = Brushes.Transparent;

        // Historical Aero appearances keep material in the authored frame/title/tab composition;
        // the document body and status area remain opaque over Acrylic.
        if (ThemeManager.CurrentTheme == RibbonTheme.Office2007
            || FrameAppearance == RibbonWindowFrameAppearance.Office2010Aero)
        {
            MainContentArea.SetResourceReference(
                Panel.BackgroundProperty,
                "RibbonKit.Brushes.Window.Background");
        }
        else
        {
            MainContentArea.Background = Brushes.Transparent;
        }
    }

    private enum OptionsPageKind
    {
        Editor,
        CustomizeRibbon,
        SimplifiedRibbon,
        QuickAccess,
    }

    private void OnOpenOptions(object sender, RoutedEventArgs e) =>
        OpenOptionsDialog(OptionsPageKind.Editor);

    private void OnOpenMdiDemo(object sender, RoutedEventArgs e)
    {
        var demo = new MdiDemo { Owner = this };
        _mdiDemos.Add(demo);
        demo.Closed += (_, _) => _mdiDemos.Remove(demo);
        demo.ApplyCrystal(ThemeManager.CurrentTheme == RibbonTheme.CrystalLight, CrystalTint());
        demo.Show();
    }

    private void OnOpenLocalizationRtlDemo(object sender, RoutedEventArgs e)
    {
        if (_localizationRtlDemo is { IsVisible: true } existing)
        {
            existing.Activate();
            return;
        }

        var demo = new LocalizationRtlDemo { Owner = this };
        demo.AttachApplicationSurfaceSource(this);
        demo.ApplyCrystal(ThemeManager.CurrentTheme == RibbonTheme.CrystalLight, CrystalTint());
        _localizationRtlDemo = demo;
        demo.Closed += (_, _) => _localizationRtlDemo = null;
        demo.Show();
    }

    private void NotifyApplicationSurfaceChanged() =>
        ApplicationSurfaceChanged?.Invoke(this, EventArgs.Empty);

    // ---- Modal tab (Print Preview) -------------------------------------------------
    // EnterModal hides every other tab plus the File button, blocks minimize and the
    // backstage, and leaves the QAT alone. It returns false when a ModalEntering handler
    // cancels — worth checking only in an app that has a reason to refuse (nothing to
    // print, a job already spooling).
    private void OnEnterPrintPreview(object sender, RoutedEventArgs e) =>
        MainRibbon.EnterModal(PrintPreviewTab);

    // The mode is the ribbon's business; swapping the document for the preview page is the
    // app's. Driving it from ModalEntered/ModalExited rather than from the button means the
    // "Close Print Preview" button — or any future exit path — restores the document with no
    // extra wiring.
    private void OnRibbonModalEntered(object sender, RibbonModalEventArgs e)
    {
        if (ReferenceEquals(e.Tab, PrintPreviewTab))
        {
            PrintPreviewSurface.Visibility = Visibility.Visible;
            StatusReady.Content = "Print Preview";
        }
    }

    private void OnRibbonModalExited(object sender, RibbonModalEventArgs e)
    {
        if (ReferenceEquals(e.Tab, PrintPreviewTab))
        {
            PrintPreviewSurface.Visibility = Visibility.Collapsed;
            StatusReady.Content = "Ready";
        }
    }

    // ---- Tab merging ---------------------------------------------------------------
    // The merge itself is DECLARATIVE and needs no code: in XAML the source's Target points at the
    // ribbon and its IsActive is bound to this toggle, so checking it merges and unchecking
    // unmerges. A real host binds IsActive to whatever "my child is active" means to it — an MDI
    // container's ActiveDocument, a selected chart, a view model flag. Deliberately NOT keyboard
    // focus: focus lands on ribbon buttons constantly and would thrash the merge.
    //
    // Ribbon.Merge / Ribbon.Unmerge remain available for hosts that would rather drive it
    // imperatively. All this handler does is the app-level polish around the merge.
    private void OnSetChartTabPlacement(object sender, RoutedEventArgs e)
    {
        if (sender is RibbonMenuItem { Tag: RibbonContextualTabPlacement placement })
            ChartToolsSource.Tabs[0].SetCurrentValue(RibbonTab.ContextualPlacementProperty, placement);
    }

    private void OnToggleChartToolsMerge(object sender, RoutedEventArgs e)
    {
        if (MergeToggle.IsChecked == true)
        {
            // Checked/Unchecked can precede the IsActive binding. Wait for the declarative
            // merge before jumping to a tool tab, and never jump during deactivation.
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
            {
                if (MergeToggle.IsChecked == true && MainRibbon.IsMerged(ChartToolsSource))
                {
                    MainRibbon.SelectedTab = ChartToolsSource.Tabs.FirstOrDefault();
                    StatusReady.Content = "Chart Tools merged";
                }
            }));
        }
        else
        {
            StatusReady.Content = "Ready";
        }
    }

    // Backstage footer BUTTON items: they run an action instead of switching to a page.
    private void OnBackstageOptions(object sender, RoutedEventArgs e)
    {
        MainRibbon.IsBackstageOpen = false; // leave the backstage, like Word
        OpenOptionsDialog(OptionsPageKind.Editor);
    }

    private void OnBackstageExit(object sender, RoutedEventArgs e) => Close();

    // Raised by the ribbon's right-click "Customize Quick Access Toolbar…" items.
    private void OnCustomizeQuickAccess(object sender, EventArgs e) =>
        OpenOptionsDialog(OptionsPageKind.QuickAccess);

    // Raised by the ribbon's right-click "Customize the Ribbon…" item.
    private void OnCustomizeRibbon(object sender, EventArgs e) =>
        OpenOptionsDialog(OptionsPageKind.CustomizeRibbon);

    /// <summary>
    /// The merged options dialog: an app-provided page ("Editor") next to RibbonKit's
    /// built-in Customize Ribbon and Quick Access Toolbar pages — one dialog, like Word.
    /// </summary>
    private void OpenOptionsDialog(OptionsPageKind select)
    {
        // Remove temporary overflow controls before editing or persisting the real QAT.
        if (_overflowPreviewItems.Count > 0) OnOverflowPreview(this, new RoutedEventArgs());
        if (_scrollPreviewTabs.Count > 0) OnScrollPreview(this, new RoutedEventArgs());
        if (_savedHomeResizing.Count > 0) OnBodyScrollPreview(this, new RoutedEventArgs());
        CreateOptionsDialog(select).ShowDialog();
    }

    internal RibbonOptionsDialog CreateCustomizationDialog(bool quickAccess) =>
        CreateOptionsDialog(quickAccess ? OptionsPageKind.QuickAccess : MainRibbon.LayoutMode == RibbonLayoutMode.Simplified
            ? OptionsPageKind.SimplifiedRibbon : OptionsPageKind.CustomizeRibbon);

    private RibbonOptionsDialog CreateOptionsDialog(OptionsPageKind select)
    {
        var editorPage = new RibbonOptionsPage { Header = "Editor", Content = BuildEditorOptionsContent() };
        var customizePage = new RibbonOptionsPage
        {
            Header = RibbonLocalization.GetString(RibbonString.CustomizeRibbonPage),
            Content = new RibbonCustomizePage { Ribbon = MainRibbon, ResetLayout = _baselineLayout },
        };
        customizePage.SetBinding(IsEnabledProperty, new System.Windows.Data.Binding(nameof(IsEnabled))
            { Source = customizePage.Content });
        var qatPage = new RibbonOptionsPage
        {
            Header = RibbonLocalization.GetString(RibbonString.QuickAccessToolbarPage),
            Content = new RibbonQuickAccessPage { Ribbon = MainRibbon },
        };

        var simplifiedPage = new RibbonOptionsPage
        {
            Header = RibbonLocalization.GetString(RibbonString.CustomizeRibbonPage),
            Content = new RibbonSimplifiedCustomizePage { Ribbon = MainRibbon, ResetLayout = _baselineLayout },
        };

        var dialog = new RibbonOptionsDialog { Title = "Options", Owner = this };
        dialog.Pages.Add(editorPage);
        dialog.Pages.Add(customizePage);
        dialog.Pages.Add(simplifiedPage);
        dialog.Pages.Add(qatPage);
        dialog.SelectedPage = select switch
        {
            OptionsPageKind.CustomizeRibbon => customizePage,
            OptionsPageKind.SimplifiedRibbon => simplifiedPage,
            OptionsPageKind.QuickAccess => qatPage,
            _ => editorPage,
        };

        if (ThemeManager.CurrentTheme == RibbonTheme.CrystalLight
            && _crystalPresentation?.Palette is { } palette)
        {
            dialog.Resources.MergedDictionaries.Add(palette);
            // Retain the dialog's existing readable-accent wash; the main preview
            // uses the raw tint. Shared scrollbar paint/geometry needs no adapter.
            dialog.Resources["RibbonKit.Brushes.ScrollBar.WashAccent"] = dialog.FindResource("RibbonKit.Brushes.Accent");
        }

        // The dialog raises Applied on OK — the app's cue to persist its settings (the
        // customization pages edit the ribbon live). ShowDialog's bool result carries the
        // same decision.
        dialog.Applied += (_, _) =>
        {
            SaveCustomization();
            StatusReady.Content = "Options applied";
        };
        return dialog;
    }

    /// <summary>Stand-in for an application options page — any UserControl works here.</summary>
    private static object BuildEditorOptionsContent()
    {
        var panel = new StackPanel { MaxWidth = 460, HorizontalAlignment = HorizontalAlignment.Left };
        panel.Children.Add(new TextBlock
        {
            Text = "An app-provided page living in the same dialog as RibbonKit's customization pages — add any UserControl as a RibbonOptionsPage's content.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(0x61, 0x61, 0x61)),
            Margin = new Thickness(0, 0, 0, 14),
        });
        panel.Children.Add(new CheckBox { Content = "Check spelling as you type", IsChecked = true, Margin = new Thickness(0, 0, 0, 6) });
        panel.Children.Add(new CheckBox { Content = "Autosave every 10 minutes", IsChecked = true, Margin = new Thickness(0, 0, 0, 6) });
        panel.Children.Add(new CheckBox { Content = "Show formatting marks" });
        return panel;
    }

    // ---- Font dialog (Font group ↘ launcher) -------------------------------------------

    // Raised by the Font group's ↘ dialog launcher (RibbonGroup.DialogLauncherClick). Opens a
    // Word-style Font dialog seeded from the editor's current selection and, on OK, applies the
    // chosen family / style / size back to that selection.
    private void OnFontDialogLauncher(object sender, RoutedEventArgs e)
    {
        TextSelection sel = DocumentEditor.Selection;

        // Seed from the selection's current run properties. A selection that spans mixed values
        // returns UnsetValue for that property, so fall back to the editor's own value.
        FontFamily family = sel.GetPropertyValue(TextElement.FontFamilyProperty) as FontFamily ?? DocumentEditor.FontFamily;
        double sizePx = sel.GetPropertyValue(TextElement.FontSizeProperty) is double sz ? sz : DocumentEditor.FontSize;
        FontWeight weight = sel.GetPropertyValue(TextElement.FontWeightProperty) is FontWeight fw ? fw : FontWeights.Normal;
        FontStyle style = sel.GetPropertyValue(TextElement.FontStyleProperty) is FontStyle fs ? fs : FontStyles.Normal;

        // --- Pickers ---------------------------------------------------------------------
        var families = Fonts.SystemFontFamilies.OrderBy(f => f.Source).ToList();
        var familyBox = new ComboBox
        {
            IsEditable = true,
            IsTextSearchEnabled = true,
            DisplayMemberPath = "Source",
            ItemsSource = families,
            MaxDropDownHeight = 240,
        };
        familyBox.SelectedItem = families.FirstOrDefault(f => f.Source == family.Source);
        if (familyBox.SelectedItem is null)
        {
            familyBox.Text = family.Source;
        }

        var styleBox = new ComboBox { ItemsSource = new[] { "Regular", "Italic", "Bold", "Bold Italic" } };
        styleBox.SelectedItem = DescribeFontStyle(weight, style);

        var sizeBox = new ComboBox
        {
            IsEditable = true,
            ItemsSource = new[] { "8", "9", "10", "11", "12", "14", "16", "18", "20", "24", "28", "36", "48", "72" },
            Text = Math.Round(sizePx * 72.0 / 96.0).ToString(CultureInfo.InvariantCulture),
        };

        var preview = new TextBlock
        {
            Text = "AaBbYyZz  —  The quick brown fox 0123",
            TextTrimming = TextTrimming.CharacterEllipsis,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        void UpdatePreview()
        {
            FontFamily? f = familyBox.SelectedItem as FontFamily ?? SafeFontFamily(familyBox.Text);
            if (f is not null)
            {
                preview.FontFamily = f;
            }

            (FontWeight w, FontStyle st) = ParseFontStyle(styleBox.SelectedItem as string);
            preview.FontWeight = w;
            preview.FontStyle = st;

            if (double.TryParse(sizeBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double pt) && pt > 0)
            {
                preview.FontSize = pt * 96.0 / 72.0;
            }
        }

        familyBox.SelectionChanged += (_, _) => UpdatePreview();
        familyBox.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) => UpdatePreview()));
        styleBox.SelectionChanged += (_, _) => UpdatePreview();
        sizeBox.SelectionChanged += (_, _) => UpdatePreview();
        sizeBox.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) => UpdatePreview()));
        UpdatePreview();

        // --- Layout ----------------------------------------------------------------------
        static StackPanel Labeled(string label, UIElement control)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            sp.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 4) });
            sp.Children.Add(control);
            return sp;
        }

        var pickers = new Grid();
        pickers.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        pickers.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
        pickers.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });
        var familyCell = Labeled("Font:", familyBox);
        var styleCell = Labeled("Font style:", styleBox);
        var sizeCell = Labeled("Size:", sizeBox);
        sizeCell.Margin = new Thickness(0);
        Grid.SetColumn(styleCell, 1);
        Grid.SetColumn(sizeCell, 2);
        pickers.Children.Add(familyCell);
        pickers.Children.Add(styleCell);
        pickers.Children.Add(sizeCell);

        var previewBox = new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xD1, 0xD1, 0xD1)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3),
            Background = new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xFA)),
            Margin = new Thickness(0, 16, 0, 0),
            MinHeight = 96,
            Child = preview,
        };

        var okButton = new Button { Content = "OK", Width = 84, Height = 26, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
        var cancelButton = new Button { Content = "Cancel", Width = 84, Height = 26, IsCancel = true };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0),
        };
        buttons.Children.Add(okButton);
        buttons.Children.Add(cancelButton);

        var root = new Grid { Margin = new Thickness(16) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(previewBox, 1);
        Grid.SetRow(buttons, 2);
        root.Children.Add(pickers);
        root.Children.Add(previewBox);
        root.Children.Add(buttons);

        var win = new Window
        {
            Title = "Font",
            Owner = this,
            Width = 460,
            Height = 340,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            Background = Brushes.White,
            Content = root,
        };
        okButton.Click += (_, _) => win.DialogResult = true;
        cancelButton.Click += (_, _) => win.DialogResult = false;

        if (win.ShowDialog() != true)
        {
            return;
        }

        // --- Apply to the selection ------------------------------------------------------
        FontFamily chosen = familyBox.SelectedItem as FontFamily ?? SafeFontFamily(familyBox.Text) ?? family;
        (FontWeight cw, FontStyle cs) = ParseFontStyle(styleBox.SelectedItem as string);
        double chosenPt = double.TryParse(sizeBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double p) && p > 0
            ? p
            : sizePx * 72.0 / 96.0;

        sel.ApplyPropertyValue(TextElement.FontFamilyProperty, chosen);
        sel.ApplyPropertyValue(TextElement.FontWeightProperty, cw);
        sel.ApplyPropertyValue(TextElement.FontStyleProperty, cs);
        sel.ApplyPropertyValue(TextElement.FontSizeProperty, chosenPt * 96.0 / 72.0);

        DocumentEditor.Focus();
        StatusReady.Content = $"Font: {chosen.Source}, {DescribeFontStyle(cw, cs)}, {chosenPt:0.#} pt";
    }

    // "Bold Italic" / "Bold" / "Italic" / "Regular" from a weight + style pair.
    private static string DescribeFontStyle(FontWeight weight, FontStyle style)
    {
        bool bold = weight.ToOpenTypeWeight() >= FontWeights.Bold.ToOpenTypeWeight();
        bool italic = style != FontStyles.Normal;
        return (bold, italic) switch
        {
            (true, true) => "Bold Italic",
            (true, false) => "Bold",
            (false, true) => "Italic",
            _ => "Regular",
        };
    }

    private static (FontWeight Weight, FontStyle Style) ParseFontStyle(string? name) => name switch
    {
        "Bold Italic" => (FontWeights.Bold, FontStyles.Italic),
        "Bold" => (FontWeights.Bold, FontStyles.Normal),
        "Italic" => (FontWeights.Normal, FontStyles.Italic),
        _ => (FontWeights.Normal, FontStyles.Normal),
    };

    // A typed family name may be blank or invalid; return null rather than throwing.
    private static FontFamily? SafeFontFamily(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        try
        {
            return new FontFamily(name);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void OnPictureSelected(object sender, RoutedEventArgs e)
    {
        if (PictureFormatTab is not null)
        {
            PictureFormatTab.Visibility = Visibility.Visible;
        }
    }

    private void OnEnableEditingMessage(object sender, RoutedEventArgs e)
    {
        if (sender is RibbonMessage message)
        {
            message.Dismiss();
        }

        StatusReady.Content = "Editing enabled";
    }

    private void OnReviewSecurityMessage(object sender, RoutedEventArgs e)
    {
        if (sender is RibbonMessage message)
        {
            message.Dismiss();
        }

        StatusReady.Content = "Security settings reviewed";
    }

    private void OnPictureDeselected(object sender, RoutedEventArgs e)
    {
        if (PictureFormatTab is not null)
        {
            PictureFormatTab.Visibility = Visibility.Collapsed;
        }
    }

    private void OnStylePreview(object sender, RibbonGalleryPreviewEventArgs e)
    {
        if (GetStyleTag(e.PreviewedItem) is { } tag)
        {
            ApplyStyleToSample(tag);
        }
    }

    private void OnStylePreviewCancelled(object sender, RoutedEventArgs e)
    {
        ApplyStyleToSample(_committedStyle);
    }

    private void OnStyleCommitted(object sender, SelectionChangedEventArgs e)
    {
        // SelectionChanged fires during InitializeComponent (SelectedIndex="0" in
        // XAML) — before later-declared elements exist. Guard against that.
        if (StylesGallery is null)
        {
            return;
        }

        if (GetStyleTag(StylesGallery.SelectedItem) is { } tag)
        {
            _committedStyle = tag;
            ApplyStyleToSample(tag);
        }
    }

    private static string? GetStyleTag(object? item) =>
        (item as FrameworkElement)?.Tag as string;

    private void ApplyStyleToSample(string style)
    {
        // Events can fire during XAML parse, before this element is constructed.
        if (StylePreviewText is null)
        {
            return;
        }

        // Reset to the Normal baseline, then apply the style's deltas.
        StylePreviewText.FontSize = 14;
        StylePreviewText.FontWeight = FontWeights.Normal;
        StylePreviewText.FontStyle = FontStyles.Normal;
        StylePreviewText.Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1A));

        switch (style)
        {
            case "Heading 1":
                StylePreviewText.FontSize = 20;
                StylePreviewText.FontWeight = FontWeights.SemiBold;
                StylePreviewText.Foreground = new SolidColorBrush(Color.FromRgb(0x0F, 0x6C, 0xBD));
                break;
            case "Heading 2":
                StylePreviewText.FontSize = 17;
                StylePreviewText.FontWeight = FontWeights.SemiBold;
                StylePreviewText.Foreground = new SolidColorBrush(Color.FromRgb(0x2B, 0x7F, 0xC7));
                break;
            case "Title":
                StylePreviewText.FontSize = 26;
                StylePreviewText.FontWeight = FontWeights.Light;
                break;
            case "Subtitle":
                StylePreviewText.FontSize = 15;
                StylePreviewText.Foreground = new SolidColorBrush(Color.FromRgb(0x61, 0x61, 0x61));
                break;
            case "Quote":
                StylePreviewText.FontStyle = FontStyles.Italic;
                StylePreviewText.Foreground = new SolidColorBrush(Color.FromRgb(0x61, 0x61, 0x61));
                break;
            case "Strong":
                StylePreviewText.FontWeight = FontWeights.Bold;
                break;
            case "Emphasis":
                StylePreviewText.FontStyle = FontStyles.Italic;
                break;
        }
    }
}
