using System.Windows;
using System.Windows.Media;

namespace RibbonKit.Theming;

/// <summary>The visual themes RibbonKit can apply to its shared control templates.</summary>
public enum RibbonTheme
{
    /// <summary>The modern Office look (light). Default theme.</summary>
    Office2024,

    /// <summary>Office 2019 (colorful): blue tab strip, white tab text, flat chrome.</summary>
    Office2019,

    /// <summary>Office 2013 ("White"): flat, white tab strip, blue title bar, solid File button.</summary>
    Office2013,

    /// <summary>
    /// Office 2010 ("Blue"): the first non-flat theme — gradient silver-blue chrome, dark-blue
    /// tab labels, amber/gold glossy button highlights, a connected (outlined) selected tab, and
    /// a solid blue gradient File button.
    /// </summary>
    Office2010,

    /// <summary>
    /// Office 2007 ("Blue"): the glossiest generation — hard-crease glass gels on every hot
    /// state (gold on hover, saturated orange when pressed), a "valley" gradient on both the
    /// title bar and the ribbon body, a flat light-blue tab strip, dark-blue tab labels, and a
    /// connected selected tab. The round Office orb is the theme default; override it via
    /// <see cref="RibbonKit.Controls.Ribbon"/>'s application-button shape; see
    /// docs/07-OFFICE-2007-THEME-PLAN.md.
    /// </summary>
    Office2007,

    /// <summary>
    /// Crystal: cool glass-inspired light and dark palettes for the shared templates. Host-owned
    /// backdrop blur and document underlay are separate opt-in presentation effects.
    /// </summary>
    CrystalLight,

    /// <summary>Office 2024 with stronger one-DIP borders and soft shadows behind connected ribbon surfaces.</summary>
    Office2024Flat,

    /// <summary>A square, full-width ribbon with modern tab indicators and Classic Backstage colors.</summary>
    Office2021,

    /// <summary>Windows XP Luna Blue with Explorer toolbar buttons and a green File tab. Light only.</summary>
    WindowsXpLunaBlue,
}

/// <summary>
/// Applies a RibbonKit theme at runtime by swapping the active token dictionary in
/// <see cref="Application.Resources"/>. The shared control templates reference tokens
/// via <c>DynamicResource</c>, so replacing the token dictionary re-colors every
/// control instantly — no template is duplicated per theme. Use
/// <see cref="SupportsDarkMode"/> to check whether a theme has a dark token overlay.
/// </summary>
/// <remarks>
/// A token dictionary must be present for controls to render correctly. Either merge
/// one in App.xaml (for example <c>Themes/Tokens.Office2024.xaml</c>) or call
/// <see cref="Apply"/> once at startup. A custom <see cref="SetAccent"/> and the
/// <see cref="SetAccentedTitleBar"/> and <see cref="SetDarkMode"/> toggles survive theme
/// switches, re-deriving their colors for whichever theme is active.
/// </remarks>
public static class ThemeManager
{
    // A fresh identity lets DynamicResource consumers re-derive authored overrides
    // even when a host swaps two palettes of the same theme with different accents.
    internal sealed class ScopedPalette(RibbonTheme theme, bool dark)
    {
        internal RibbonTheme Theme { get; } = theme;
        internal bool Dark { get; } = dark;
    }

    internal const string ScopedPaletteKey = "RibbonKit.Internal.ScopedPalette";

    /// <summary>Creates the optional glass paint overlay from a scope's effective theme and accent.</summary>
    /// <param name="scope">The resource scope whose current brushes should be cloned.</param>
    /// <param name="dark">Whether to use the quieter dark-theme hover washes.</param>
    /// <returns>A fresh dictionary for the host to merge, replace and remove in that scope.</returns>
    /// <remarks>
    /// This changes no resources or native window backdrop. The host chooses whether to use it,
    /// typically after Mica or Acrylic activation succeeds. Remove an earlier overlay before creating its
    /// replacement after theme, accent or palette changes, to avoid compounding opacity.
    /// Direct resources on the scope and resources on child controls keep WPF precedence.
    /// </remarks>
    public static ResourceDictionary CreateGlassOverlay(FrameworkElement scope, bool dark = false)
    {
        ArgumentNullException.ThrowIfNull(scope);
        scope.VerifyAccess();
        return GlassOverlayBuilder.Create(scope, dark);
    }

    /// <summary>Creates an independent theme palette for a window or control resource scope.</summary>
    /// <param name="theme">The theme whose shared token palette is created.</param>
    /// <param name="accent">An optional accent. Office uses its normal accent treatment;
    /// Crystal tints the whole glass material while preserving readable text and notice colors.</param>
    /// <param name="dark">Whether to include the theme's dark or black overlay.</param>
    /// <returns>A fresh dictionary to merge into the owning resource scope.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The theme value is not defined.</exception>
    /// <remarks>
    /// Creation does not change application resources, active theme, global preferences
    /// or other palettes. Replace or remove this dictionary to update or clear a scoped
    /// palette. Local values and nearer resource overrides retain WPF precedence.
    /// Title-bar accent/backdrop preferences and captured host effects are not included.
    /// </remarks>
    public static ResourceDictionary CreatePalette(RibbonTheme theme, Color? accent = null, bool dark = false)
    {
        if (!Enum.IsDefined(theme)) throw new ArgumentOutOfRangeException(nameof(theme));
        bool effectiveDark = dark && SupportsDarkMode(theme);
        ResourceDictionary palette;
        if (theme == RibbonTheme.CrystalLight)
            palette = CrystalPaletteBuilder.Create(accent ?? CrystalPaletteBuilder.Blue, effectiveDark);
        else
        {
            palette = new ResourceDictionary();
            palette.MergedDictionaries.Add(new ResourceDictionary { Source = TokenDictionaryUri(theme) });
            if (effectiveDark)
                palette.MergedDictionaries.Add(new ResourceDictionary
                { Source = new Uri($"/RibbonKit;component/Themes/Tokens.{theme}.Dark.xaml", UriKind.Relative) });
            ApplyAccentOverrides(palette, theme, effectiveDark, accent);
        }
        palette[ScopedPaletteKey] = new ScopedPalette(theme, effectiveDark);
        return palette;
    }

    private const string AccentKey = "RibbonKit.Brushes.Accent";
    private const string HighlightForegroundKey = "RibbonKit.Brushes.Item.HighlightForeground";
    private const string InputFocusBorderKey = "RibbonKit.Brushes.Input.FocusBorder";
    private const string OptionSelectedSurfaceKey = "RibbonKit.Brushes.Option.SelectedSurface";
    private const string OptionSelectedBorderKey = "RibbonKit.Brushes.Option.SelectedBorder";
    private const string OptionChromeFocusBorderKey = "RibbonKit.Brushes.Option.ChromeFocusBorder";
    private const string OptionsNavigationSelectedBackgroundKey = "RibbonKit.Brushes.OptionsDialog.NavigationSelectedBackground";
    private const string OptionsNavigationSelectedForegroundKey = "RibbonKit.Brushes.OptionsDialog.NavigationSelectedForeground";
    private const string OptionsPrimaryFocusBorderKey = "RibbonKit.Brushes.OptionsDialog.PrimaryFocusBorder";
    private const string CheckedKey = "RibbonKit.Brushes.Control.CheckedBackground";
    private const string CheckedHoverKey = "RibbonKit.Brushes.Control.CheckedHoverBackground";
    private const string BackstageHoverKey = "RibbonKit.Brushes.Backstage.ItemHoverBackground";
    private const string BackstageSelectedKey = "RibbonKit.Brushes.Backstage.ItemSelectedBackground";
    private const string BackstageClassicNavKey = "RibbonKit.Brushes.Backstage.Classic.NavBackground";
    private const string BackstageSelectedBorderKey = "RibbonKit.Brushes.Backstage.ItemSelectedBorder";
    private const string SelectedUnderlineKey = "RibbonKit.Brushes.Tab.SelectedUnderline";
    private const string SelectedForegroundKey = "RibbonKit.Brushes.Tab.SelectedForeground";
    private const string AppButtonBackgroundKey = "RibbonKit.Brushes.ApplicationButton.Background";
    private const string AppButtonHoverKey = "RibbonKit.Brushes.ApplicationButton.HoverBackground";
    private const string AppButtonPressedKey = "RibbonKit.Brushes.ApplicationButton.PressedBackground";
    private const string AppButtonBorderKey = "RibbonKit.Brushes.ApplicationButton.Border";
    private const string AppButtonMenuOpenBackgroundKey = "RibbonKit.Brushes.ApplicationButton.MenuOpenBackground";
    private const string AppButtonMenuOpenBottomKey = "RibbonKit.Brushes.ApplicationButton.MenuOpenBottom";
    private const string AppButtonMenuOpenForegroundKey = "RibbonKit.Brushes.ApplicationButton.MenuOpenForeground";
    private const string ApplicationMenuFrameBandKey = "RibbonKit.Brushes.ApplicationMenu.FrameBand";
    private const string TextPrimaryKey = "RibbonKit.Brushes.Text.Primary";
    private const string BackstageSelectedGlassKey = "RibbonKit.Brushes.Backstage.ItemSelectedGlass";
    private const string DialogPrimaryBackgroundKey = "RibbonKit.Brushes.Dialog.PrimaryBackground";
    private const string DialogPrimaryBorderKey = "RibbonKit.Brushes.Dialog.PrimaryBorder";
    private const string MdiActiveCaptionKey = "RibbonKit.Brushes.MdiChild.ActiveCaptionBackground";
    private const string MdiActiveBorderKey = "RibbonKit.Brushes.MdiChild.ActiveBorder";
    private const string TitleBarBackgroundKey = "RibbonKit.Brushes.TitleBar.Background";
    private const string TitleBarForegroundKey = "RibbonKit.Brushes.TitleBar.Foreground";
    internal const string CaptionHoverKey = "RibbonKit.Brushes.CaptionButton.HoverBackground";
    internal const string CaptionPressedKey = "RibbonKit.Brushes.CaptionButton.PressedBackground";

    // "Colorful" themes (Office 2019) extend the accent title bar into the tab-strip band
    // behind the headers, so the title bar and strip read as one colored band.
    private const string RibbonBackgroundKey = "RibbonKit.Brushes.Ribbon.Background";
    private const string TabStripForegroundKey = "RibbonKit.Brushes.TabStrip.Foreground";
    private const string AppButtonForegroundKey = "RibbonKit.Brushes.ApplicationButton.Foreground";
    private const string TabHoverKey = "RibbonKit.Brushes.Tab.HoverBackground";
    private const string TabStripControlHoverKey = "RibbonKit.Brushes.TabStrip.ControlHoverBackground";
    private const string TabStripControlPressedKey = "RibbonKit.Brushes.TabStrip.ControlPressedBackground";
    private const string QatTitleBarColoredKey = "RibbonKit.Metrics.QatTitleBarColored";
    private const string QatTabRowColoredKey = "RibbonKit.Metrics.QatTabRowColored";
    private const string QatUseBackdropBrushesKey = "RibbonKit.Metrics.QatUseBackdropBrushes";

    // Hover/press washes for the small chrome buttons (minimize chevron, modal-tab close, merged
    // caption buttons, QAT overflow, scroll chevrons, caption buttons, the pressed File button)
    // while a DWM backdrop is showing through. They must be TRANSLUCENT, not solid: Mica and
    // Acrylic composite beneath the window, so a solid #E6E6E6 chip reads as an opaque sticker
    // floating on the material. Black at low alpha darkens whatever the backdrop is showing,
    // which is what a real Fluent surface does.
    private static readonly SolidColorBrush BackdropControlHover = Frozen(Color.FromArgb(0x1F, 0, 0, 0));
    private static readonly SolidColorBrush BackdropControlPressed = Frozen(Color.FromArgb(0x33, 0, 0, 0));
    private static readonly SolidColorBrush DarkBackdropControlHover = Frozen(Color.FromArgb(0x24, 255, 255, 255));
    private static readonly SolidColorBrush DarkBackdropControlPressed = Frozen(Color.FromArgb(0x3D, 255, 255, 255));

    // Every key the accent system may override, so a theme switch can clear the previous
    // theme's accent overrides before re-deriving for the new one.
    private static readonly string[] AccentOverrideKeys =
    {
        AccentKey, HighlightForegroundKey, InputFocusBorderKey, OptionSelectedSurfaceKey, OptionSelectedBorderKey,
        OptionChromeFocusBorderKey, OptionsNavigationSelectedBackgroundKey,
        OptionsNavigationSelectedForegroundKey, OptionsPrimaryFocusBorderKey,
        CheckedKey, CheckedHoverKey, BackstageHoverKey, BackstageSelectedKey,
        BackstageClassicNavKey, BackstageSelectedBorderKey,
        SelectedUnderlineKey, SelectedForegroundKey, AppButtonBackgroundKey, AppButtonHoverKey,
        AppButtonPressedKey, AppButtonBorderKey, BackstageSelectedGlassKey, DialogPrimaryBackgroundKey,
        DialogPrimaryBorderKey, MdiActiveCaptionKey, MdiActiveBorderKey,
    };

    // Last-resort fallback when no theme Accent brush is resolvable. Office blue #2B579A —
    // the shared default of the 2024/2019/2013 token palettes (2024 was Fluent #0F6CBD until
    // its default was aligned with the older generations; keep this constant in step with
    // the token files if the default ever changes again).
    private static readonly Color DefaultAccent = Color.FromRgb(0x2B, 0x57, 0x9A);

    private static ResourceDictionary? _current;
    private static ResourceDictionary? _currentVariant;
    private static Color? _accent;
    private static bool _accentTitleBar;
    private static bool _titleBarBackdrop;
    private static bool _darkMode;

    // Crystal's palette name carries its light variant; the Office themes use
    // the enum name directly. Design-time preview uses the same URI mapping.
    internal static Uri TokenDictionaryUri(RibbonTheme theme)
    {
        string file = theme == RibbonTheme.CrystalLight ? "Crystal.Light" : theme.ToString();
        return new Uri(
            $"pack://application:,,,/RibbonKit;component/Themes/Tokens.{file}.xaml",
            UriKind.Absolute);
    }

    /// <summary>The theme most recently applied via <see cref="Apply"/>, if any.</summary>
    public static RibbonTheme? CurrentTheme { get; private set; }

    /// <summary>Whether the accent title bar (<see cref="SetAccentedTitleBar"/>) is on.</summary>
    public static bool IsAccentedTitleBar => _accentTitleBar;

    /// <summary>Whether the transparent title bar (<see cref="SetTitleBarBackdrop"/>) is on.</summary>
    public static bool IsTitleBarBackdrop => _titleBarBackdrop;

    /// <summary>
    /// Whether the active generation's dark/black palette has been requested through
    /// <see cref="SetDarkMode"/>. The preference survives theme switches.
    /// </summary>
    public static bool IsDarkMode => _darkMode;

    /// <summary>
    /// Raised whenever the theme, dark-mode, accent, or accent-title-bar configuration changes, so
    /// dependent visuals (e.g. the ribbon's quick-access icons) can re-evaluate.
    /// </summary>
    public static event EventHandler? Changed;

    // Caption coloring and native-backdrop changes still notify consumers, but
    // only palette/accent changes request the ribbon's theme-switch opacity settle.
    internal static bool ShouldAnimateRibbon { get; private set; } = true;

    private static void RaiseChanged(bool animateRibbon = true)
    {
        bool previous = ShouldAnimateRibbon;
        ShouldAnimateRibbon = animateRibbon;
        try { Changed?.Invoke(null, EventArgs.Empty); }
        finally { ShouldAnimateRibbon = previous; }
    }

    /// <summary>
    /// Applies <paramref name="theme"/> application-wide, replacing any token
    /// dictionary previously applied by this manager (and, on first call, any token
    /// dictionary merged manually in App.xaml). Any custom accent (<see cref="SetAccent"/>)
    /// and the title-bar accent toggle are re-derived for the new theme.
    /// </summary>
    public static void Apply(Application application, RibbonTheme theme)
    {
        ArgumentNullException.ThrowIfNull(application);

        var dictionary = new ResourceDictionary
        {
            Source = TokenDictionaryUri(theme),
        };

        // Resource changes synchronously re-evaluate style setters and their callbacks.
        // Keep a complete palette available when a QAT callback reads another selector
        // during startup or a live switch. The last merged dictionary takes precedence.
        application.Resources.MergedDictionaries.Add(dictionary);

        // Remove the dictionaries we added last time...
        if (_currentVariant is not null)
        {
            application.Resources.MergedDictionaries.Remove(_currentVariant);
            _currentVariant = null;
        }

        if (_current is not null)
        {
            application.Resources.MergedDictionaries.Remove(_current);
        }
        else
        {
            // ...or, on the first call, remove whatever token dictionary the app
            // merged manually (identified by a known token key) so we don't stack two.
            RemoveExistingTokenDictionaries(application, dictionary);
        }

        _current = dictionary;
        CurrentTheme = theme;
        ApplyDarkModeDictionary(application);

        // Re-derive customizations for the freshly-applied theme.
        ApplyAccentOverrides(application);
        ApplyTitleBarOverride(application);
        RaiseChanged();
    }

    /// <summary>
    /// Enables or disables the active theme's dark/black palette when available. Office 2007
    /// and 2010 use their historical hybrid Black schemes; Office 2013 uses Dark Gray;
    /// Office 2019, 2021 and 2024 use fully dark palettes. Crystal uses a dark glass palette.
    /// The preference survives <see cref="Apply"/> calls.
    /// </summary>
    public static void SetDarkMode(Application application, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(application);

        _darkMode = enabled;
        ApplyDarkModeDictionary(application);
        ApplyAccentOverrides(application);
        ApplyTitleBarOverride(application);
        RaiseChanged();
    }

    /// <summary>Returns whether <paramref name="theme"/> has a RibbonKit dark palette.</summary>
    public static bool SupportsDarkMode(RibbonTheme theme) =>
        theme is RibbonTheme.Office2007
            or RibbonTheme.Office2010
            or RibbonTheme.Office2013
            or RibbonTheme.Office2019
            or RibbonTheme.Office2021
            or RibbonTheme.Office2024
            or RibbonTheme.Office2024Flat
            or RibbonTheme.CrystalLight;

    private static void ApplyDarkModeDictionary(Application application)
    {
        if (_currentVariant is not null)
        {
            application.Resources.MergedDictionaries.Remove(_currentVariant);
            _currentVariant = null;
        }

        RibbonTheme theme = CurrentTheme ?? RibbonTheme.Office2024;
        if (!_darkMode || !SupportsDarkMode(theme))
        {
            return;
        }

        string file = theme == RibbonTheme.CrystalLight ? "Crystal" : theme.ToString();
        var dictionary = new ResourceDictionary
        {
            Source = new Uri(
                $"pack://application:,,,/RibbonKit;component/Themes/Tokens.{file}.Dark.xaml",
                UriKind.Absolute),
        };
        application.Resources.MergedDictionaries.Add(dictionary);
        _currentVariant = dictionary;
    }

    /// <summary>
    /// Sets the accent color used across the current theme — the selection highlight,
    /// toggled-button fills, light-palette backstage highlights, the 2021 and 2024 selected-tab underline/text,
    /// and the 2013 File button. Crystal Light keeps its reflective marker and checked
    /// material while updating semantic accent and selected-tab text. The preference persists
    /// across <see cref="Apply"/> calls, re-deriving per theme (for example, the flat
    /// 2019/2013 themes never gain a selection underline).
    /// </summary>
    public static void SetAccent(Application application, Color accent)
    {
        ArgumentNullException.ThrowIfNull(application);
        _accent = accent;
        ApplyAccentOverrides(application);
        ApplyTitleBarOverride(application); // an accented title bar tracks the accent
        RaiseChanged();
    }

    /// <summary>Clears a custom accent set via <see cref="SetAccent"/>, reverting to the
    /// active theme's own accent colors.</summary>
    public static void ClearAccent(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);
        _accent = null;
        ApplyAccentOverrides(application);
        ApplyTitleBarOverride(application);
        RaiseChanged();
    }

    /// <summary>
    /// Toggles an accent-colored title bar (white caption text/glyphs over the accent),
    /// à la Office 2024's colored title bar option. Uses the custom accent when one is
    /// set, otherwise the current theme's accent. Luna always uses its blue caption gradient.
    /// Persists across <see cref="Apply"/>.
    /// </summary>
    public static void SetAccentedTitleBar(Application application, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(application);
        _accentTitleBar = enabled;
        // Re-establish the accent baseline first (it owns the File-button hover on 2013),
        // then layer the title-bar/strip colors on top.
        ApplyAccentOverrides(application);
        ApplyTitleBarOverride(application);
        RaiseChanged(animateRibbon: false);
    }

    /// <summary>
    /// Toggles a transparent title bar so a window system backdrop (Mica/Acrylic) shows through
    /// it. The transparency is applied <b>only</b> for the Office 2024 look with a non-colored
    /// title bar; other themes keep their light band, and a colored title bar
    /// (<see cref="SetAccentedTitleBar"/>) keeps its accent — matching where a solid title bar is
    /// expected. The Office 2024 ribbon background remains transparent with either title-bar
    /// choice, so coloring the caption does not cover the backdrop behind the ribbon.
    /// In that transparent mode the hover/press washes of the caption buttons, the
    /// tab-strip chrome buttons and the File button also go translucent, so they tint the
    /// backdrop instead of covering it. Persists across <see cref="Apply"/>, so switching themes
    /// re-derives it correctly
    /// (a non-2024 theme reverts to its solid band instead of leaking the transparent override).
    /// The caller is still responsible for the actual DWM backdrop and glass frame (see
    /// <see cref="RibbonKit.Interop.MicaHelper"/>).
    /// </summary>
    public static void SetTitleBarBackdrop(Application application, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(application);
        _titleBarBackdrop = enabled;
        // Re-establish the accent baseline first, exactly as SetAccentedTitleBar does: the
        // backdrop branch layers onto ApplicationButton.PressedBackground, a key the accent
        // system also writes, so the two passes must always run in that order.
        ApplyAccentOverrides(application);
        ApplyTitleBarOverride(application);
        RaiseChanged(animateRibbon: false);
    }

    private static void ApplyAccentOverrides(Application application) =>
        ApplyAccentOverrides(application.Resources, CurrentTheme ?? RibbonTheme.Office2024,
            _darkMode && SupportsDarkMode(CurrentTheme ?? RibbonTheme.Office2024), _accent);

    private static void ApplyAccentOverrides(ResourceDictionary resources, RibbonTheme theme, bool dark, Color? requestedAccent)
    {


        // Clear any prior accent overrides first so switching themes never leaks a
        // theme-specific accent token (e.g. a 2024 underline onto flat 2019).
        foreach (string key in AccentOverrideKeys)
        {
            resources.Remove(key);
        }

        if (requestedAccent is not Color accent)
        {
            return;
        }

        if (theme == RibbonTheme.WindowsXpLunaBlue)
        {
            // XP list selections are opaque, including when a host supplies an alpha channel.
            accent = Color.FromRgb(accent.R, accent.G, accent.B);
            resources[HighlightForegroundKey] = UseBlackInk(accent) ? Brushes.Black : Brushes.White;
        }

        // Crystal uses the accent as text on dark glass; keep that semantic brush readable.
        Color displayAccent = theme == RibbonTheme.CrystalLight && dark
            ? Mix(accent, Colors.White, 0.45) : accent;
        resources[AccentKey] = Frozen(displayAccent);
        resources[InputFocusBorderKey] = resources[AccentKey];
        if (theme == RibbonTheme.WindowsXpLunaBlue)
        {
            // Selection fills can be pale. Thin focus outlines still need contrast on white.
            resources[InputFocusBorderKey] = resources[OptionChromeFocusBorderKey] = LunaDetailBrush(accent);
        }
        else if (theme != RibbonTheme.CrystalLight)
        {
            resources[OptionSelectedSurfaceKey] = resources[AccentKey];
            resources[OptionSelectedBorderKey] = resources[AccentKey];
            resources[OptionChromeFocusBorderKey] = resources[AccentKey];
        }
        // Classic Backstage rails follow the accent only in light palettes. Dark/Black palettes
        // deliberately keep their generation-specific neutral rail and selection tokens; otherwise
        // a custom (or previously selected) accent reintroduces the colored slab those palettes
        // are meant to replace.
        if (!dark)
        {
            resources[BackstageClassicNavKey] = Frozen(accent);
            resources[BackstageHoverKey] = Frozen(Mix(accent, Colors.White, 0.22));
            resources[BackstageSelectedKey] = Frozen(Mix(accent, Colors.Black, 0.28));
            resources[BackstageSelectedBorderKey] = Frozen(Mix(accent, Colors.Black, 0.30));
            resources[BackstageSelectedGlassKey] = theme == RibbonTheme.WindowsXpLunaBlue
                ? Frozen(Mix(accent, Colors.Black, 0.28)) : Gel(accent);
        }
        // The Luna dialog default button and MDI caption use fixed system colors.
        // Its selected navigation rows consume Accent and HighlightForeground directly.
        if (theme == RibbonTheme.WindowsXpLunaBlue) return;

        // In light palettes the Classic2010 selected marker tracks the accent (only visible when
        // that backstage design is active, harmless otherwise). Office 2010 replaces this baseline
        // gel with its lower-center radial glow below. The dialog primary (OK) button is flat accent by default;
        // the Office 2010 case swaps it for a glass gel.
        if (theme != RibbonTheme.CrystalLight)
        {
            resources[DialogPrimaryBackgroundKey] = Frozen(accent);
            resources[DialogPrimaryBorderKey] = Frozen(accent);
        }

        // An MDI child's ACTIVE caption and border are the accent, like a real window's title bar —
        // without this they stay at the theme's baked-in blue and an app with a custom accent gets
        // blue child windows inside an otherwise recolored ribbon. Office 2010 overrides both below
        // with its gradient treatment. (The caption FOREGROUND stays the theme's white: the accent
        // system assumes a reasonably dark accent throughout, as the dialog primary button does.)
        resources[MdiActiveCaptionKey] = Frozen(accent);
        resources[MdiActiveBorderKey] = Frozen(accent);

        // Preserve the command faces of Office 2007 and Office 2010, and Crystal's
        // own glass washes, when an application supplies a custom accent.
        if (theme is not (RibbonTheme.Office2010 or RibbonTheme.Office2007 or RibbonTheme.CrystalLight))
        {
            resources[CheckedKey] = Frozen(Mix(accent, dark ? Colors.Black : Colors.White, dark ? 0.52 : 0.82));
            resources[CheckedHoverKey] = Frozen(Mix(accent, dark ? Colors.Black : Colors.White, dark ? 0.40 : 0.72));
        }

        // Theme-specific accent tokens: only where that theme actually uses the accent,
        // so the flat themes keep their fill/outline selection untouched.
        switch (theme)
        {
            case RibbonTheme.CrystalLight:
                // The accepted marker and checked washes are drawn glass brushes. Keep their
                // geometry when the application's accent changes; only the readable tab label
                // and shared semantic accent tokens follow that accent in this base theme.
                resources[SelectedForegroundKey] = Frozen(displayAccent);
                break;
            case RibbonTheme.Office2024:
            case RibbonTheme.Office2024Flat:
                resources[SelectedUnderlineKey] = Frozen(accent);
                resources[SelectedForegroundKey] = Frozen(accent);
                break;
            case RibbonTheme.Office2021:
                Color tabAccent = dark ? Mix(accent, Colors.White, 0.45) : accent;
                resources[SelectedUnderlineKey] = Frozen(tabAccent);
                resources[SelectedForegroundKey] = resources[SelectedUnderlineKey];
                break;
            case RibbonTheme.Office2013:
                resources[SelectedForegroundKey] = Frozen(accent);
                resources[AppButtonBackgroundKey] = Frozen(accent);
                resources[AppButtonHoverKey] = Frozen(Mix(accent, Colors.Black, 0.22));
                resources[AppButtonPressedKey] = Frozen(Mix(accent, Colors.Black, 0.38));
                break;
            case RibbonTheme.Office2010:
                // The File button tracks the accent — but as a GRADIENT (a smooth blue-style
                // gel in the accent hue) with a matching border, NOT a flat solid. Its separate
                // radial inner-rim token provides the lower-center bloom, so these body ramps do
                // not end in Gel's uniform bright foot. The connected selected tab keeps its dark
                // label (SelectedForeground left at the theme default).
                resources[AppButtonBackgroundKey] = ApplicationButtonGel(accent);
                resources[AppButtonHoverKey] = ApplicationButtonGel(Mix(accent, Colors.White, 0.18));
                resources[AppButtonPressedKey] = PressedGel(Mix(accent, Colors.Black, 0.22));
                resources[AppButtonBorderKey] = Frozen(Mix(accent, Colors.Black, 0.30));
                if (!dark)
                {
                    resources[BackstageSelectedGlassKey] = BackstageSelectionGlow(accent);
                }
                // The OK button borrows the same glass gel + border in 2010.
                resources[DialogPrimaryBackgroundKey] = Gel(accent);
                resources[DialogPrimaryBorderKey] = Frozen(Mix(accent, Colors.Black, 0.30));
                // MDI child captions in 2010 are a title-bar RAMP, not a button gel — see
                // CaptionGlass for why the two gradients differ.
                resources[MdiActiveCaptionKey] = CaptionGlass(accent);
                resources[MdiActiveBorderKey] = Frozen(Mix(accent, Colors.Black, 0.30));
                break;
            case RibbonTheme.Office2007:
                // Same shape as the 2010 case, but every derived gradient is a hard-crease GLASS
                // gel rather than 2010's smooth one — that crease is the whole difference between
                // the two generations, so an accent that flattened it would stop reading as 2007.
                // The ORB is deliberately untouched: it carries a logo, not a themeable surface.
                resources[AppButtonBackgroundKey] = Glass(accent);
                resources[AppButtonHoverKey] = Glass(Mix(accent, Colors.White, 0.18));
                resources[AppButtonPressedKey] = Glass(Mix(accent, Colors.Black, 0.22));
                resources[AppButtonBorderKey] = Frozen(Mix(accent, Colors.Black, 0.30));
                resources[DialogPrimaryBackgroundKey] = Glass(accent);
                resources[DialogPrimaryBorderKey] = Frozen(Mix(accent, Colors.Black, 0.30));
                if (!dark)
                {
                    resources[BackstageSelectedGlassKey] = Glass(accent);
                }
                resources[MdiActiveCaptionKey] = CaptionGlass(accent);
                resources[MdiActiveBorderKey] = Frozen(Mix(accent, Colors.Black, 0.30));
                // SelectedForeground stays the theme's dark blue, as in 2010: a custom accent
                // should not tint the label on a light connected tab.
                break;
        }
        resources[OptionsNavigationSelectedForegroundKey] = theme == RibbonTheme.CrystalLight
            ? resources[SelectedForegroundKey]
            : resources[AccentKey];
        resources[OptionsPrimaryFocusBorderKey] = theme == RibbonTheme.CrystalLight
            ? resources[AccentKey]
            : resources[DialogPrimaryBorderKey];
        if (theme != RibbonTheme.CrystalLight && resources.Contains(CheckedKey))
        {
            resources[OptionsNavigationSelectedBackgroundKey] = resources[CheckedKey];
        }
    }

    /// <summary>
    /// Builds the Office 2007 "glass" gradient for <paramref name="baseColor"/>: a pale top half,
    /// a HARD CREASE at the midpoint, then a richer lower half easing to a specular foot.
    /// </summary>
    /// <remarks>
    /// Deliberately not <see cref="Gel"/>. The crease is two <see cref="GradientStop"/>s sharing one
    /// offset, which paints an instant colour step — the aggressive gloss of Office 2007. Office
    /// 2010 softened exactly this into a smooth ramp, so the two helpers must stay separate: reusing
    /// one for both would erase the difference between the generations.
    /// </remarks>
    private static LinearGradientBrush Glass(Color baseColor)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
        };
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.45), 0.0));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.10), 0.45));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.Black, 0.15), 0.45));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.22), 1.0));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Builds a smooth 4-stop vertical "gel" gradient centered on <paramref name="baseColor"/>
    /// (lighter top, matte middle, bright bottom foot) — the Office 2010 glossy-block look, derived so
    /// a custom accent keeps its gradient instead of flattening to a solid.
    /// </summary>
    private static LinearGradientBrush Gel(Color baseColor)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
        };
        // Light top, a slightly darker matte middle, then a LIGHTER bottom — the
        // strong bottom inner glow of a 2010 glass button.
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.38), 0.0));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.Black, 0.10), 0.5));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.20), 0.9));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.72), 1.0));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Builds the smooth Office 2010 File-button body. Its lower bloom is rendered by the
    /// application-button-specific radial inner rim, so this ramp deliberately has no white foot.
    /// </summary>
    private static LinearGradientBrush ApplicationButtonGel(Color baseColor)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
        };
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.38), 0.0));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.Black, 0.10), 0.5));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.20), 1.0));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Builds the Office 2010 Backstage selected-row glow: brightest below center, then easing
    /// toward darker side edges. This is intentionally radial rather than a button-style vertical gel.
    /// </summary>
    private static RadialGradientBrush BackstageSelectionGlow(Color baseColor)
    {
        var brush = new RadialGradientBrush
        {
            Center = new Point(0.43, 0.78),
            GradientOrigin = new Point(0.43, 0.78),
            RadiusX = 0.78,
            RadiusY = 1.05,
        };
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.40), 0.0));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.18), 0.45));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.Black, 0.08), 0.78));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.Black, 0.25), 1.0));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Builds the recessed Office 2010 button state. Unlike <see cref="Gel"/>, it ends on the
    /// lower-face color and deliberately has no bright bottom foot while the button is pressed.
    /// </summary>
    private static LinearGradientBrush PressedGel(Color baseColor)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
        };
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.20), 0.0));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.Black, 0.12), 0.5));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.10), 1.0));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Builds the Office 2010 title-bar glass for <paramref name="baseColor"/>: a broad upper
    /// reflection, a smooth accent-coloured face, and a restrained lower sheen.
    /// </summary>
    /// <remarks>
    /// Deliberately smoother than <see cref="Glass"/>: Office 2007 owns the hard crease. The 2010
    /// caption keeps every stop at or above the base accent, so the glass depth never recreates the
    /// dark lower half that made the full-width colored title bar look like a two-tone stripe.
    /// </remarks>
    private static LinearGradientBrush CaptionGlass(Color baseColor)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
        };
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.34), 0.0));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.22), 0.18));
        brush.GradientStops.Add(new GradientStop(baseColor, 0.52));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.03), 0.72));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.12), 1.0));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Builds the Office 2007 title-bar "valley" for <paramref name="baseColor"/>: a light lip at
    /// the very top, deepening to the base colour about a third of the way down, then brightening
    /// again to a specular foot.
    /// </summary>
    /// <remarks>
    /// Deliberately neither <see cref="CaptionGlass"/> nor <see cref="Glass"/>. The 2010 glass has
    /// a smooth lower sheen rather than 2007's deeper valley and bright bottom edge;
    /// <see cref="Glass"/> carries the hard crease that belongs on a BUTTON, not on a caption
    /// spanning the window. The white mixes stay modest (≤ 0.30) on
    /// purpose: the accented caption draws white text and glyphs over this, and a lighter band
    /// would swallow them.
    /// </remarks>
    private static LinearGradientBrush CaptionValley(Color baseColor)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
        };
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.26), 0.0));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.10), 0.14));
        brush.GradientStops.Add(new GradientStop(baseColor, 0.28));
        brush.GradientStops.Add(new GradientStop(Mix(baseColor, Colors.White, 0.22), 1.0));
        brush.Freeze();
        return brush;
    }

    private static void ApplyTitleBarOverride(Application application) =>
        ApplyTitleBarOverride(application.Resources, CurrentTheme ?? RibbonTheme.Office2024,
            _accent, _accentTitleBar, _darkMode, application.TryFindResource);

    // Supply only derived brushes and chrome flags. Leave application tokens and host resources intact.
    internal static ResourceDictionary CreateRibbonOverrides(FrameworkElement owner, ScopedPalette? scope,
        Color? accent, bool colorTitleBar)
    {
        var theme = scope?.Theme ?? CurrentTheme ?? RibbonTheme.Office2024;
        bool dark = scope?.Dark ?? (_darkMode && SupportsDarkMode(theme));
        var overrides = new ResourceDictionary();
        ApplyAccentOverrides(overrides, theme, dark, accent);
        ApplyTitleBarOverride(overrides, theme, accent ?? (scope is null ? _accent : null),
            colorTitleBar || _accentTitleBar, dark, owner.TryFindResource);
        // The editor accepts arbitrary colors, including white. Compare the contrast of black
        // and white ink using WPF's linear scRGB channels for a solid colored band.
        if ((colorTitleBar || _accentTitleBar) && overrides[TitleBarBackgroundKey] is SolidColorBrush band)
        {
            if (UseBlackInk(band.Color))
            {
                overrides[TitleBarForegroundKey] = Brushes.Black;
                if (theme == RibbonTheme.Office2019)
                    overrides[TabStripForegroundKey] = overrides[AppButtonForegroundKey] = Brushes.Black;
            }
        }
        return overrides;
    }

    // Limit luminance on the light Luna strip without changing the requested
    // accent used for item selection. Preserve the hue of contextual labels.
    internal static SolidColorBrush LunaDetailBrush(Color color)
    {
        float luminance = .2126f * color.ScR + .7152f * color.ScG + .0722f * color.ScB;
        if (luminance <= .14f) return Frozen(Color.FromRgb(color.R, color.G, color.B));
        float factor = .14f / luminance;
        return Frozen(Color.FromScRgb(1, color.ScR * factor, color.ScG * factor, color.ScB * factor));
    }

    // Crossover of black/white text contrast in linear scRGB.
    private static bool UseBlackInk(Color color) =>
        .2126 * color.ScR + .7152 * color.ScG + .0722 * color.ScB > .179;

    private static void ApplyTitleBarOverride(ResourceDictionary resources, RibbonTheme theme,
        Color? requestedAccent, bool accented, bool dark, Func<object, object?> lookup)
    {

        // Always clear first, then re-derive — so toggling off, or switching to a theme
        // whose strip shouldn't be colored, never leaks a previous colored-band override.
        resources.Remove(TitleBarBackgroundKey);
        resources.Remove(TitleBarForegroundKey);
        resources.Remove(CaptionHoverKey);
        resources.Remove(CaptionPressedKey);
        resources.Remove(RibbonBackgroundKey);
        resources.Remove(TabStripForegroundKey);
        resources.Remove(AppButtonForegroundKey);
        resources.Remove(TabHoverKey);
        resources.Remove(TabStripControlHoverKey);
        resources.Remove(TabStripControlPressedKey);
        resources.Remove(AppButtonMenuOpenBackgroundKey);
        resources.Remove(AppButtonMenuOpenBottomKey);
        resources.Remove(AppButtonMenuOpenForegroundKey);
        resources.Remove(QatTitleBarColoredKey);
        resources.Remove(QatTabRowColoredKey);
        resources.Remove(QatUseBackdropBrushesKey);
        // Menu-open tokens normally preserve the old checked-state contract: accent fill and
        // white text, including when a custom accent is active. Office 2010 keeps its smooth
        // gel rather than flattening the open File tab; the Office 2019 colored-band branch
        // below replaces this baseline with the menu's neutral frame surface.
        if (requestedAccent is Color customAccent && theme is not (RibbonTheme.CrystalLight or RibbonTheme.WindowsXpLunaBlue))
        {
            if (theme == RibbonTheme.Office2010)
            {
                Color openBase = Mix(customAccent, Colors.Black, 0.10);
                resources[AppButtonMenuOpenBackgroundKey] = ApplicationButtonGel(openBase);
                resources[AppButtonMenuOpenBottomKey] = Frozen(Mix(openBase, Colors.White, 0.20));
            }
            else
            {
                resources[AppButtonMenuOpenBackgroundKey] = Frozen(customAccent);
                resources[AppButtonMenuOpenBottomKey] = Frozen(customAccent);
            }
            resources[AppButtonMenuOpenForegroundKey] = Frozen(Colors.White);
        }
        // Note: the ApplicationButton hover/pressed keys are NOT cleared wholesale — they are
        // owned by the accent system (which runs first and re-establishes its baseline: 2013
        // gets flat mixes, 2010/2007 a gel), and a blind Remove here would delete the value it
        // just derived. The backdrop branch below is the only other writer of PressedBackground,
        // so clear it ONLY when the live value is that override, identified by reference.
        if (ReferenceEquals(resources[AppButtonPressedKey], BackdropControlPressed)
            || ReferenceEquals(resources[AppButtonPressedKey], DarkBackdropControlPressed))
        {
            resources.Remove(AppButtonPressedKey);
        }

        // The ribbon's material underlay is independent of caption coloring. In dark
        // 2024 palettes, clearing this override restores an opaque ribbon-wide fill.
        bool ribbonBackdrop = _titleBarBackdrop
            && theme is RibbonTheme.Office2024 or RibbonTheme.Office2024Flat;
        if (ribbonBackdrop) resources[RibbonBackgroundKey] = Brushes.Transparent;

        // Transparent title bar so a window backdrop (Mica) shows through — but ONLY for the
        // Office 2024 look with a NON-colored title bar. A colored title bar falls through to
        // the accent branch below (opaque accent); any other theme with a non-colored title bar
        // returns with no override, keeping that theme's solid light band. The caption
        // foreground stays at the active light/dark theme default. Hover/press use translucent
        // black washes in light mode and white washes in dark mode, so both tint the material.
        if (ribbonBackdrop && !accented)
        {
            resources[TitleBarBackgroundKey] = Brushes.Transparent;
            Brush backdropHover = dark ? DarkBackdropControlHover : BackdropControlHover;
            Brush backdropPressed = dark ? DarkBackdropControlPressed : BackdropControlPressed;
            // Every hover/press chip that sits on a surface the backdrop shows through has to
            // go translucent with it. The caption buttons sit directly on the now-transparent
            // title bar; the tab-strip chrome buttons and the pressed File button sit on the
            // strip, which is transparent too under Mica. Leaving them solid was the "ugly
            // opaque square on the material" case.
            resources[CaptionHoverKey] = backdropHover;
            resources[CaptionPressedKey] = backdropPressed;
            resources[TabStripControlHoverKey] = backdropHover;
            resources[TabStripControlPressedKey] = backdropPressed;
            resources[AppButtonPressedKey] = backdropPressed;
            resources[QatUseBackdropBrushesKey] = true;
            return;
        }

        if (!accented)
        {
            return;
        }

        if (theme == RibbonTheme.WindowsXpLunaBlue)
        {
            // The classic blue caption is independent of the list selection color.
            resources[TitleBarBackgroundKey] = lookup("RibbonKit.Brushes.TitleBar.ColoredBackground");
            resources[TitleBarForegroundKey] = Brushes.White;
            resources[QatTitleBarColoredKey] = true;
            return;
        }

        Color accent = requestedAccent ?? (lookup(AccentKey) as SolidColorBrush)?.Color ?? DefaultAccent;

        // A flat accent band is right for 2024/2019/2013 — those generations paint a flat caption
        // to begin with. It is WRONG for 2010 and 2007, whose uncolored title bars are glass:
        // colouring them flat turned the top 34px into 2013 and broke the illusion for the whole
        // window. Each therefore keeps its own gradient SHAPE, re-hued to the accent — 2010 a
        // smooth glass face with a restrained lower sheen (CaptionGlass), 2007 the "valley": a light lip, a
        // deeper band about a third of the way down, then a bright specular foot.
        //
        // Typed as Brush deliberately: the arms return LinearGradientBrush and SolidColorBrush,
        // which have no common type between them, so an untyped switch expression would only
        // compile by target-typing to object through the resource indexer. Spelling it out keeps
        // the intent obvious and the compiler honest.
        Brush titleBar = theme switch
        {
            RibbonTheme.Office2010 => CaptionGlass(accent),
            RibbonTheme.Office2007 => CaptionValley(accent),
            _ => Frozen(accent),
        };
        resources[TitleBarBackgroundKey] = titleBar;
        resources[TitleBarForegroundKey] = Frozen(Colors.White);
        resources[QatTitleBarColoredKey] = true;

        // The caption buttons follow the band they sit on: flat chips on a glass caption were
        // exactly the mismatch the glass treatment was added to remove. Gel for 2010, the
        // hard-creased Glass for 2007 — the same split the File button and the dialog primary
        // button already make between those two generations.
        Color captionHover = Mix(accent, Colors.White, 0.20);
        Color captionPressed = Mix(accent, Colors.Black, 0.15);
        Brush captionHoverBrush = theme switch
        {
            RibbonTheme.Office2010 => Gel(captionHover),
            RibbonTheme.Office2007 => Glass(captionHover),
            _ => Frozen(captionHover),
        };
        Brush captionPressedBrush = theme switch
        {
            RibbonTheme.Office2010 => PressedGel(captionPressed),
            RibbonTheme.Office2007 => Glass(captionPressed),
            _ => Frozen(captionPressed),
        };
        resources[CaptionHoverKey] = captionHoverBrush;
        resources[CaptionPressedKey] = captionPressedBrush;

        // Office 2019's tab-strip band tracks the title bar: color it (and its text) too,
        // so the whole top reads as one accent band. The chrome buttons that sit on the
        // strip (File button, minimize toggle) get the same accent-tinted hover as the
        // tabs. Other themes keep a neutral strip.
        if (theme == RibbonTheme.Office2019)
        {
            resources[QatTabRowColoredKey] = true;
            Color stripHover = Mix(accent, Colors.White, 0.18);
            Color stripPressed = Mix(accent, Colors.Black, 0.15);
            resources[RibbonBackgroundKey] = Frozen(accent);
            resources[TabStripForegroundKey] = Frozen(Colors.White);
            resources[AppButtonForegroundKey] = Frozen(Colors.White);
            resources[TabHoverKey] = Frozen(stripHover);
            resources[TabStripControlHoverKey] = Frozen(stripHover);
            resources[AppButtonHoverKey] = Frozen(stripHover);
            resources[AppButtonPressedKey] = Frozen(stripPressed);

            // The application menu is a neutral surface, unlike Backstage. Once it opens, make
            // the File tab its visual continuation instead of leaving an accent-on-accent patch
            // that disappears into the colored strip. Resolve the theme brushes themselves so
            // custom accents still change only the band, not the menu palette.
            if (lookup(ApplicationMenuFrameBandKey) is Brush menuFrameBand)
            {
                resources[AppButtonMenuOpenBackgroundKey] = menuFrameBand;
                resources[AppButtonMenuOpenBottomKey] = menuFrameBand;
            }

            if (lookup(TextPrimaryKey) is Brush menuForeground)
            {
                resources[AppButtonMenuOpenForegroundKey] = menuForeground;
            }
        }
    }

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Color Mix(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        byte Channel(byte x, byte y) => (byte)Math.Round(x + ((y - x) * t));
        return Color.FromArgb(255, Channel(a.R, b.R), Channel(a.G, b.G), Channel(a.B, b.B));
    }

    private static void RemoveExistingTokenDictionaries(Application application, ResourceDictionary replacement)
    {
        for (int i = application.Resources.MergedDictionaries.Count - 1; i >= 0; i--)
        {
            if (!ReferenceEquals(application.Resources.MergedDictionaries[i], replacement)
                && application.Resources.MergedDictionaries[i].Contains(AccentKey))
            {
                application.Resources.MergedDictionaries.RemoveAt(i);
            }
        }
    }
}
