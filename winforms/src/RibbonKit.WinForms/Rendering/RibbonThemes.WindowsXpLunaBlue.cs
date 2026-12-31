namespace RibbonKit.WinForms;

public static partial class RibbonThemes
{
    /// <summary>Gets the light-only Windows XP Luna Blue palette. The optional colored caption stays blue independently of the selection accent.</summary>
    public static RibbonTheme WindowsXpLunaBlue { get; } = CreateWindowsXpLunaBlue();

    private static RibbonTheme CreateWindowsXpLunaBlue()
    {
        static Color C(int rgb) => RibbonIdentityAccentSettings.Rgb(rgb);
        static RibbonFill Ramp(int start, int end, params (double Offset, int Rgb)[] stops) => new(C(start), C(end))
        {
            IntermediateStops = new(stops.Select(s => new RibbonGradientStop(s.Offset, C(s.Rgb))))
        };

        var active = Ramp(0x0058E6, 0x0054E3, (.035, 0x358DFF), (.10, 0x288CFF), (.22, 0x0967F2),
            (.43, 0x0054E3), (.76, 0x0059EB), (.89, 0x0766F3), (.98, 0x0054E3));
        var inactive = Ramp(0x668BCA, 0x7C9FDB, (.10, 0xA4C2F4), (.36, 0x82A6E3), (.88, 0x799CE0), (.98, 0x7C9FDB));
        var body = Ramp(0xF0EFE6, 0xECE9D8, (.18, 0xF0EFE6), (.62, 0xEEECE0)) with { Direction = RibbonGradientDirection.Horizontal };
        var tabHover = Ramp(0xFFFFFF, 0xD5D4CB, (.045, 0xFAF9F5), (.62, 0xF4F3EB), (.92, 0xF0EFE7), (.96, 0xEAE9E1));
        var fileDown = Ramp(0x123F0E, 0x1D6919, (.10, 0x195E15), (.29, 0x298524), (.73, 0x2D8926));
        var hover = Ramp(0xF5F4ED, 0xD5D4CB, (.4, 0xECEBE3));
        var pressed = Ramp(0xD6D5CE, 0xE5E4DD);
        var latch = Ramp(0xE8E8E5, 0xFFFFFF, (.6, 0xFBFBFA));
        var bandHover = Ramp(0x579DF0, 0x0A4692, (.14, 0x2B78D5), (.82, 0x1059B2));
        var bandDown = Ramp(0x042E72, 0x286EC6, (.16, 0x094492), (.78, 0x1154AB));
        var commands = new RibbonCommandAppearanceSettings
        {
            CornerRadius = 2, BorderWidth = 1, Inset = 1, SplitFillUsesPartBounds = true,
            SplitCompanionBackground = new(Color.Transparent), SplitSeparatorWidth = 1, SplitSeparatorColor = C(0xCFCEC4),
            StateChrome = new() { IdleBorderColor = C(0xCFCEC4), HoverBorderColor = C(0xCFCEC4), PressedBorderColor = C(0xA5A397), CheckedBorderColor = C(0x829AA6) },
            Bevel = new(2, 3, new(Color.FromArgb(0, C(0x7F7E75)), Color.FromArgb(70, C(0x7F7E75)))
            {
                Direction = RibbonGradientDirection.Horizontal,
                IntermediateStops = new([new(.4, Color.FromArgb(19, C(0x7F7E75)))])
            }, Ramp(0xFFFFFF, 0xDADADA, (.4, 0xF5F5F5)), Ramp(0xD8D8D8, 0xEFEFEF))
        };
        return new RibbonTheme
        {
            Background = C(0xF0EFE6),
            BackgroundFill = Ramp(0xF0EFE6, 0xECE9D8, (.52, 0xEEEDE0)) with { Direction = RibbonGradientDirection.Horizontal },
            BodyBackground = body,
            QuickAccessBackgroundFill = new(C(0xF0EFE6), C(0xECE9D8)) { Direction = RibbonGradientDirection.Horizontal },
            Surface = Color.White, PopupBackground = Color.White, PopupBorder = C(0xA0A0A0),
            Foreground = C(0x151515), SecondaryText = C(0x45443F), Border = C(0xACA899),
            Accent = C(0x316AC5), TitleBarBackground = C(0xEDECE3),
            FixedColoredCaption = (active, inactive), OpaqueColoredCaptionByDefault = true,
            LunaWindow = new(active.End, inactive.End,
                Ramp(0x91B9FF, 0x083DBB, (.29, 0x5892FB), (.67, 0x2364E7)),
                Ramp(0xABCFFF, 0x1353DD, (.4, 0x5396FF)),
                Ramp(0x0834AC, 0x528FF2, (.32, 0x1253CF)),
                Ramp(0xEE9D82, 0xB3290D, (.30, 0xED7955), (.66, 0xDD4723)),
                Ramp(0xFFB592, 0xE12D08, (.45, 0xFF6940)),
                Ramp(0x8E220D, 0xE76335, (.45, 0xBA3113))),
            HeaderPresentation = RibbonHeaderPresentation.Filled, HeaderFilledCornerRadius = 3,
            HeaderHover = tabHover, HeaderPressed = tabHover, HeaderScrollButtonBackground = new(C(0xECE9D8)),
            HeaderSelectedBackground = Ramp(0xFF9B18, 0xF0EFE6, (.065, 0xFF9B18), (.07, 0xFFFFFF), (.25, 0xF9F9F6)),
            HeaderAppearance = new()
            {
                ConnectSelectedTabToBody = true, MatchSelectedTabFoot = true, FilledTabBottomBorderVisible = false,
                FilledBorderWidth = 1, FilledHoverBorderColor = C(0x9D9D96), FilledPressedBorderColor = C(0x9D9D96),
                ContextualUnselectedOpacity = 1, DetailLuminanceLimit = .14
            },
            BodyMargin = Padding.Empty, BodyBorder = C(0xACA899), BodyCornerRadius = 0, BodyShadowColor = Color.Transparent,
            BodyAppearance = new()
            {
                UseBodyFillWhenMinimized = true, BorderWidth = 1, GroupSeparatorWidth = 0, GroupSeparatorColor = Color.Transparent,
                ShowStandaloneQuickAccessSeparator = true, QuickAccessSeparatorWidth = 1, QuickAccessSeparatorColor = C(0xACA899),
                GroupPanel = new()
                {
                    Inset = 2, BorderWidth = 1, BorderColor = C(0xC8C6BA), CornerRadius = 3,
                    InnerBorderColor = Color.FromArgb(128, Color.White), InnerBorderWidth = 1
                }
            },
            FocusInset = 3, FocusStrokeWidth = 1, FileButtonMinimumWidth = 64,
            FileButtonAppearance = new()
            {
                ContrastFocusWithFace = true, CornerRadius = 4, SquareBottomCorners = true, BorderColor = C(0x286119),
                Background = Ramp(0x30852C, 0x1F6C1A, (.075, 0x74BB65), (.2, 0x57AA48), (.54, 0x3D9C31), (.87, 0x338B2B)),
                HoverBackground = Ramp(0x379732, 0x227C1E, (.08, 0x94D981), (.24, 0x6AC857), (.56, 0x4CB83C), (.88, 0x3EA132)),
                PressedBackground = fileDown, OpenBackground = fileDown, DisabledBackground = new(C(0xE5E4DD)),
                StateChrome = new() { InnerBorderColor = Color.FromArgb(90, C(0xE6FFD2)), InnerBorderWidth = 1 }
            },
            Hover = hover, Pressed = pressed, Checked = latch, CheckedHover = latch, CommandAppearance = commands,
            ColoredCaptionCommands = commands with
            {
                Bevel = null, QuickAccessHoverBackground = bandHover, QuickAccessPressedBackground = bandDown,
                QuickAccessCheckedBackground = bandDown, QuickAccessCheckedHoverBackground = bandDown,
                SplitSeparatorColor = C(0x073575),
                StateChrome = new() { HoverBorderColor = C(0x9BCBFF), PressedBorderColor = C(0x073575), CheckedBorderColor = C(0x073575) }
            },
            BackstageSelectionIndicatorVisible = false, BackstageAppearance = new() { NavigationCornerRadius = 0 },
            QuickAccessBackdropOpacity = 1, SolidItemHighlight = true, PopupCornerRadius = 0,
            GalleryHeadingBackground = body, MenuHeadingBackground = body, MenuHeadingForeground = C(0x151515),
            GalleryAppearance = new() { TileCornerRadius = 0, StripCornerRadius = 0, StripBorderColor = C(0x7F9DB9) },
            EditorAppearance = new() { ChoiceCornerRadius = 0 }
        };
    }
}
