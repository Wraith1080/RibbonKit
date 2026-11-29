namespace RibbonKit.WinForms;

public static partial class RibbonThemes
{
    /// <summary>Gets whether this built-in ribbon theme supports the dark palette.</summary>
    public static bool SupportsDarkMode(RibbonBuiltInTheme theme) => theme is RibbonBuiltInTheme.Office2024Light or RibbonBuiltInTheme.Office2024Flat;

    /// <summary>Gets the effective palette for a built-in theme. An optional opaque application accent is adapted for use on dark surfaces. Themes without a dark palette retain their regular palette.</summary>
    public static RibbonTheme GetPalette(RibbonBuiltInTheme theme, bool darkMode = false, Color? accent = null)
    {
        if (accent is { A: not 255 }) throw new ArgumentException("Choose an opaque accent.", nameof(accent));
        var palette = theme switch
        {
            RibbonBuiltInTheme.Office2024Light => darkMode ? Office2024DarkPalette : Office2024Light,
            RibbonBuiltInTheme.Office2019Light => Office2019Light,
            RibbonBuiltInTheme.Office2013Light => Office2013Light,
            RibbonBuiltInTheme.Office2010Blue => Office2010Blue,
            RibbonBuiltInTheme.Office2007Blue => Office2007Blue,
            RibbonBuiltInTheme.Office2024Flat => darkMode ? Office2024FlatDarkPalette : Office2024Flat,
            RibbonBuiltInTheme.Office2021Light => Office2021Light,
            _ => throw new ArgumentOutOfRangeException(nameof(theme))
        };
        if (accent is not { } color) return palette;
        if (darkMode && SupportsDarkMode(theme))
            color = RibbonAccentStateSettings.Wash(Color.White, color, .55).Start;
        return palette with { Accent = color };
    }

    private static RibbonTheme CreateOffice2024Dark(RibbonTheme light)
    {
        static Color C(int rgb) => Color.FromArgb(unchecked((int)0xFF000000) | rgb);
        var surround = C(0x181818);
        var surface = C(0x202020);
        var rail = C(0x262626);
        var elevated = C(0x2B2B2B);
        var foreground = C(0xF2F2F2);
        var secondary = C(0xB8B8B8);
        var border = C(0x3A3A3A);
        var popupBorder = C(0x555555);
        var hover = new RibbonFill(C(0x333333));
        var pressed = new RibbonFill(C(0x404040));
        var accent = C(0x75B6E8);
        return light with
        {
            IsDarkPalette = true,
            Background = surround, Surface = surface, BodyBackground = new(surface),
            PopupBackground = surface, QuickAccessBackgroundFill = new(surface),
            Border = border, PopupBorder = popupBorder, Foreground = foreground,
            SecondaryText = secondary, DisabledForeground = C(0x929292), Accent = accent,
            AccentStates = new() { HoverBackground = hover, PressedBackground = pressed, CheckedOpacity = .25, CheckedHoverOpacity = .33 },
            HeaderIndicatorHoverColor = C(0x858585),
            BackdropHeaderTint = Color.FromArgb(220, surround),
            BackdropHover = new(Color.FromArgb(24, Color.White)), BackdropPressed = new(Color.FromArgb(40, Color.White)),
            BodyAppearance = new() { GroupSeparatorColor = C(0x404040) },
            CommandAppearance = new() { SplitCompanionBackground = new(C(0x2A2A2A)) },
            EditorBackground = surface, EditorBorder = popupBorder, DisabledEditorBackground = C(0x141414),
            BackstageNavigationBackground = rail, BackstageNavigationHover = hover,
            BackstageNavigationSelected = new(border), BackstageSelectedForeground = foreground,
            GalleryHeadingBackground = new(elevated), GalleryHeadingForeground = foreground,
            MenuHeadingBackground = new(C(0x303030)), MenuHeadingForeground = accent,
            KeyTipBackground = new(C(0x383838)), KeyTipForeground = foreground, KeyTipBorder = C(0x707070),
            TipAppearance = new() { ScreenTipBackground = new(elevated) },
            MessageBackground = new(C(0x433A19)), MessageBorder = C(0x7A681F),
            MessageForeground = C(0xF5F5F5), MessageIconForeground = C(0x75BFFF),
            MessageAppearance = new() { ActionBackground = new(elevated) },
            OptionsAppearance = new()
            {
                CaptionBackgroundColor = surround, NavigationBackgroundColor = rail, NavigationHoverBackground = hover,
                ButtonBackground = new(elevated), ButtonBorderColor = C(0x666666),
                ButtonHoverBackground = hover, ButtonPressedBackground = pressed,
                AccentButtonForeground = surround, AccentButtonHoverDarkening = .05, AccentButtonPressedDarkening = .10
            }
        };
    }
}
