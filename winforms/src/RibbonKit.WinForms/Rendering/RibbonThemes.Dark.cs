namespace RibbonKit.WinForms;

public static partial class RibbonThemes
{
    /// <summary>Gets whether this built-in ribbon theme supports the dark palette.</summary>
    public static bool SupportsDarkMode(RibbonBuiltInTheme theme) => theme is RibbonBuiltInTheme.Office2007Blue
        or RibbonBuiltInTheme.Office2010Blue or RibbonBuiltInTheme.Office2013Light or RibbonBuiltInTheme.Office2019Light
        or RibbonBuiltInTheme.Office2021Light or RibbonBuiltInTheme.Office2024Light or RibbonBuiltInTheme.Office2024Flat;

    /// <summary>Gets the effective palette for a built-in theme. An optional opaque application accent is adapted for use on dark surfaces. Themes without a dark palette retain their regular palette.</summary>
    public static RibbonTheme GetPalette(RibbonBuiltInTheme theme, bool darkMode = false, Color? accent = null)
    {
        if (accent is { A: not 255 }) throw new ArgumentException("Choose an opaque accent.", nameof(accent));
        darkMode = darkMode && SupportsDarkMode(theme);
        var palette = theme switch
        {
            RibbonBuiltInTheme.Office2024Light => darkMode ? Office2024DarkPalette : Office2024Light,
            RibbonBuiltInTheme.Office2019Light => darkMode ? Office2019DarkPalette : Office2019Light,
            RibbonBuiltInTheme.Office2013Light => darkMode ? Office2013DarkPalette : Office2013Light,
            RibbonBuiltInTheme.Office2010Blue => darkMode ? Office2010BlackPalette : Office2010Blue,
            RibbonBuiltInTheme.Office2007Blue => darkMode ? Office2007BlackPalette : Office2007Blue,
            RibbonBuiltInTheme.Office2024Flat => darkMode ? Office2024FlatDarkPalette : Office2024Flat,
            RibbonBuiltInTheme.Office2021Light => darkMode ? Office2021DarkPalette : Office2021Light,
            RibbonBuiltInTheme.WindowsXpLunaBlue => WindowsXpLunaBlue,
            _ => throw new ArgumentOutOfRangeException(nameof(theme))
        };
        if (accent is not { } color) return palette;
        if (darkMode && palette.IdentityAccent is null)
            color = RibbonAccentStateSettings.Wash(Color.White, color, .55).Start;
        return palette with { Accent = color };
    }

    private static Color DarkColor(int rgb) => Color.FromArgb(unchecked((int)0xFF000000) | rgb);

    private static RibbonTheme CreateOffice2024Dark(RibbonTheme light) =>
        ApplyOfficeDarkColors(light, DarkColor(0x181818), DarkColor(0x202020), DarkColor(0x3A3A3A), DarkColor(0x555555), DarkColor(0x262626));

    private static RibbonTheme CreateClassicOfficeDark(RibbonTheme light)
    {
        var header = DarkColor(0x252525);
        var surface = DarkColor(0x1E1E1E);
        var border = DarkColor(0x454545);
        var palette = ApplyOfficeDarkColors(light, header, surface, border, DarkColor(0x585858), header);
        bool underlined = light.HeaderPresentation == RibbonHeaderPresentation.Underline;
        var body = underlined ? header : surface;
        return palette with
        {
            TitleBarBackground = underlined ? surface : light.TitleBarBackground,
            HeaderHover = new(DarkColor(0x343434)),
            HeaderPressed = new(DarkColor(0x424242)),
            HeaderScrollButtonBackground = new(body),
            BodyBackground = new(body),
            QuickAccessBackgroundFill = new(body),
            BodyAppearance = palette.BodyAppearance! with { GroupSeparatorColor = border, QuickAccessSeparatorColor = border },
            BackstageNavigationUsesAccent = false,
            BackstageNavigationForeground = palette.Foreground,
            BackstageDisabledForeground = palette.DisabledForeground,
            BackstageNavigationSelected = new(DarkColor(0x3A3A3A)),
            BackstageAppearance = (palette.BackstageAppearance ?? new()) with { NavigationSelectedBorderColor = DarkColor(0x686868) }
        };
    }

    private static RibbonTheme CreateOffice2013Dark(RibbonTheme light)
    {
        var caption = DarkColor(0x292929);
        var header = DarkColor(0x333333);
        var surface = DarkColor(0x3B3B3B);
        var control = DarkColor(0x444444);
        var border = DarkColor(0x737373);
        var popupBorder = DarkColor(0x777777);
        var separator = DarkColor(0x666666);
        var hover = new RibbonFill(DarkColor(0x4A4A4A));
        var headerHover = new RibbonFill(DarkColor(0x484848));
        var headerPressed = new RibbonFill(DarkColor(0x575757));
        var palette = ApplyOfficeDarkColors(light, header, surface, border, popupBorder, header);
        return palette with
        {
            TitleBarBackground = caption,
            BodyBorder = border,
            BodyAppearance = palette.BodyAppearance! with { GroupSeparatorColor = separator, QuickAccessSeparatorColor = border },
            SecondaryText = DarkColor(0xCCCCCC),
            AccentStates = palette.AccentStates! with { HoverBackground = hover, PressedBackground = new(DarkColor(0x555555)) },
            HeaderHover = headerHover,
            HeaderPressed = headerPressed,
            HeaderSelectedUsesAccent = false,
            HeaderScrollButtonBackground = new(surface),
            HeaderAppearance = light.HeaderAppearance! with { UtilityHoverBackground = headerHover, UtilityPressedBackground = headerPressed },
            FileButtonAppearance = light.FileButtonAppearance! with
            {
                Foreground = Color.Empty, UseContrastingForeground = true,
                DisabledBackground = new(control), DisabledForeground = palette.DisabledForeground
            },
            EditorBackground = control,
            CommandAppearance = palette.CommandAppearance! with { SplitCompanionBackground = new(DarkColor(0x464646)) },
            BackstageNavigationUsesAccent = false,
            BackstageNavigationForeground = palette.Foreground,
            BackstageDisabledForeground = palette.DisabledForeground,
            BackstageNavigationHover = headerHover,
            BackstageNavigationSelected = new(DarkColor(0x525252)),
            BackstageAppearance = (palette.BackstageAppearance ?? new()) with { NavigationSelectedBorderColor = popupBorder },
            GalleryHeadingBackground = new(control),
            KeyTipBackground = hover, KeyTipBorder = DarkColor(0x858585), KeyTipForeground = Color.White,
            TipAppearance = palette.TipAppearance! with { ScreenTipBackground = new(control) },
            MessageAppearance = palette.MessageAppearance! with { ActionBackground = new(control) },
            OptionsAppearance = palette.OptionsAppearance! with
            {
                CaptionBackgroundColor = caption, NavigationBackgroundColor = header,
                NavigationHoverBackground = hover, ButtonBackground = new(control), ButtonBorderColor = popupBorder,
                ButtonHoverBackground = hover, ButtonPressedBackground = headerPressed
            }
        };
    }

    private static RibbonTheme ApplyOfficeDarkColors(RibbonTheme light, Color surround, Color surface, Color border, Color popupBorder, Color rail)
    {
        static Color C(int rgb) => DarkColor(rgb);
        var elevated = C(0x2B2B2B);
        var foreground = C(0xF2F2F2);
        var secondary = C(0xB8B8B8);
        var hover = new RibbonFill(C(0x333333));
        var pressed = new RibbonFill(C(0x404040));
        var accent = C(0x75B6E8);
        return light with
        {
            IsDarkPalette = true,
            MdiInactiveFrame = C(0x404040),
            Background = surround, Surface = surface, BodyBackground = new(surface),
            PopupBackground = surface, QuickAccessBackgroundFill = new(surface),
            Border = border, PopupBorder = popupBorder, Foreground = foreground,
            SecondaryText = secondary, DisabledForeground = C(0x929292), Accent = accent,
            AccentStates = new() { HoverBackground = hover, PressedBackground = pressed, CheckedOpacity = .25, CheckedHoverOpacity = .33 },
            HeaderIndicatorHoverColor = C(0x858585),
            BackdropHeaderTint = Color.FromArgb(220, surround),
            BackdropHover = new(Color.FromArgb(24, Color.White)), BackdropPressed = new(Color.FromArgb(40, Color.White)),
            BodyAppearance = (light.BodyAppearance ?? new()) with { GroupSeparatorColor = C(0x404040) },
            CommandAppearance = (light.CommandAppearance ?? new()) with { SplitCompanionBackground = new(C(0x2A2A2A)) },
            EditorBackground = surface, EditorBorder = popupBorder, DisabledEditorBackground = C(0x141414),
            BackstageNavigationBackground = rail, BackstageNavigationHover = hover,
            BackstageNavigationSelected = new(border), BackstageSelectedForeground = foreground,
            GalleryHeadingBackground = new(elevated), GalleryHeadingForeground = foreground,
            MenuHeadingBackground = new(C(0x303030)), MenuHeadingForeground = accent,
            ApplicationMenuAppearance = (light.ApplicationMenuAppearance ?? new()) with
            {
                DefaultHeaderBackground = light.ApplicationMenuAppearance?.DefaultHeaderBackground ?? new(Color.Transparent)
            },
            KeyTipBackground = new(C(0x383838)), KeyTipForeground = foreground, KeyTipBorder = C(0x707070),
            TipAppearance = (light.TipAppearance ?? new()) with { ScreenTipBackground = new(elevated) },
            MessageBackground = new(C(0x433A19)), MessageBorder = C(0x7A681F),
            MessageForeground = C(0xF5F5F5), MessageIconForeground = C(0x75BFFF),
            MessageAppearance = (light.MessageAppearance ?? new()) with { ActionBackground = new(elevated) },
            OptionsAppearance = (light.OptionsAppearance ?? new()) with
            {
                CaptionBackgroundColor = surround, NavigationBackgroundColor = C(0x262626), NavigationHoverBackground = hover,
                ButtonBackground = new(elevated), ButtonBorderColor = C(0x666666),
                ButtonHoverBackground = hover, ButtonPressedBackground = pressed,
                AccentButtonForeground = surround, AccentButtonHoverDarkening = .05, AccentButtonPressedDarkening = .10
            }
        };
    }
}
