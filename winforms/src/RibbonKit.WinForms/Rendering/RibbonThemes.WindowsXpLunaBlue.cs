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
        static RibbonFill BandEdge(Color ink) => new(ink, Color.FromArgb(0, ink))
        {
            IntermediateStops = new([new(.08, ink), new(.33, Color.FromArgb((int)Math.Round(ink.A * 108 / 255d), ink))])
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
        var action = Ramp(0xF8F8F5, 0xEFEFEC, (.34, 0xF3F3EF));
        var down = Ramp(0xE4E3DB, 0xE1E0DB);
        var disabled = new RibbonFill(C(0xEDECE3));
        var actionBorder = C(0x003C74);
        var actionBevel = new RibbonActionBevel(Ramp(0xC1D2F5, 0x98B5EB), Ramp(0xFFDB92, 0xF5AE35), Ramp(0x99988E, 0xFFFFFF));
        var paper = new RibbonFill(C(0xFFFFE1));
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
                    WrapSimplifiedCommands = true, Inset = 2, BorderWidth = 1, BorderColor = C(0xC8C6BA), CornerRadius = 3,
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
            BackstageStyle = RibbonBackstageStyle.Luna, BackstageFullWidthNavigation = true,
            LunaBackstage = new(
                Ramp(0x0058E6, 0x0054E3, (.035, 0x358DFF), (.10, 0x288CFF), (.22, 0x0967F2), (.53, 0x0054E3)), inactive,
                Ramp(0x0054E3, 0x1259CA, (.06, 0x0054E3), (.50, 0x055CEA), (.94, 0x247BEF)),
                Ramp(0x7C9FDB, 0x6F96D8, (.06, 0x7C9FDB), (.94, 0x8BAEE7)),
                BandEdge(active.End), BandEdge(inactive.End)),
            BackstageNavigationBackground = Color.White, BackstageNavigationForeground = C(0x151515),
            BackstageSelectionIndicatorVisible = false, BackstagePageCornerRadius = 0,
            BackstageAppearance = new() { NavigationCornerRadius = 0, PageBackgroundColor = C(0xD3E5FA), PageBorderColor = C(0x96B5D7) },
            QuickAccessBackdropOpacity = 1, SolidItemHighlight = true, PopupCornerRadius = 0,
            LunaMenu = new(bandHover, bandDown, C(0xC4D9F2), C(0x06316A),
                BandEdge(Color.FromArgb(121, C(0x002A78))),
                Ramp(0xFFE3A2, 0xFFE7AD, (.28, 0xFF991D), (.67, 0xFFAF36)) with { Direction = RibbonGradientDirection.Horizontal }),
            ApplicationMenuWorkAreaInset = 0,
            ApplicationMenuNavigationMinimumRowHeight = 42, ApplicationMenuPaneMinimumRowHeight = 42,
            ApplicationMenuFooterMinimumRowHeight = 42, ApplicationMenuFooterCornerRadius = 3,
            ApplicationMenuContent = new()
            {
                ArrowColumnWidth = 28, LargeIconSize = 32, LargeIconInset = 6, LargeTextInset = 44,
                SmallIconSize = 20, IconTextGap = 6, IconVerticalPadding = 6,
                SeparatorColor = C(0x96B5D7), SeparatorHorizontalPadding = 12, SeparatorHeight = 6
            },
            ApplicationMenuAppearance = new()
            {
                OuterBorderColor = C(0x19468F), SurroundRimColor = C(0x2761A5), SurroundRimInset = 0,
                SurroundBackground = new(C(0x1663BA)),
                TopBandBackground = Ramp(0x83B4F0, 0x1B62B5, (.035, 0x3983DA), (.105, 0x135BB9),
                    (.30, 0x1362C7), (.64, 0x2475D4), (.91, 0x438FEA), (.96, 0x458DE4)),
                FooterSurfaceBackground = Ramp(0x317AD0, 0x0C4C9F, (.055, 0x468FEC),
                    (.28, 0x3C89E5), (.77, 0x1E70CF), (.91, 0x1867C5)),
                NavigationBackground = new(Color.White), NavigationDividerColor = C(0x91B4DA), NavigationDividerInset = 0,
                DefaultPaneBackground = new(C(0xD3E5FA)), ActivePaneBackground = new(C(0xD3E5FA)),
                DefaultHeaderBackground = new(Color.Transparent), ActiveHeaderBackground = new(Color.Transparent),
                HeaderRuleColor = C(0x96B5D7), HeaderCornerRadius = 0, HeadingForeground = C(0x092659),
                Foreground = C(0x202020), SecondaryForeground = C(0x102C56), DisabledForeground = C(0x808080),
                InnerFrameCornerRadius = 0, InnerFrameBorderWidth = 0, RowCornerRadius = 0, RowInset = 0,
                SplitDividerColor = C(0x96B5D7), SplitDividerInset = 4,
                FooterBackground = new(Color.Transparent), FooterIdleBorderColor = Color.Transparent, FooterInset = 3,
                FooterStateChrome = new() { HoverBorderColor = C(0x9BCBFF), PressedBorderColor = C(0x073575), CheckedBorderColor = C(0x073575) }
            },
            GalleryHeadingBackground = body, MenuHeadingBackground = body, MenuHeadingForeground = C(0x151515),
            MenuAppearance = new() { HeaderCornerRadius = 0 },
            GalleryAppearance = new() { HeaderCornerRadius = 0, TileCornerRadius = 0, StripCornerRadius = 0, StripBorderColor = C(0x7F9DB9) },
            EditorBackground = Color.White, DisabledEditorBackground = disabled.Start, EditorBorder = C(0x7F9DB9),
            CommandContent = new() { IndicatorBorderWidth = 1, CheckMarkStrokeWidth = 2 },
            CheckBoxCornerRadius = 1, ComboBoxButtonWidth = 22, ShowHostedScrollButtonsByDefault = true,
            ContentTabs = new(tabHover, Ramp(0xFFFFFF, 0xFFF1D6), C(0x919B9C),
                Ramp(0xFFB442, 0xFFE4A4), C(0xE68B10), CornerRadius: 3, Lift: 2, CapHeight: 3),
            EditorAppearance = new() { CornerRadius = 0, BorderWidth = 1, Inset = 0, ActiveBorderColor = actionBorder,
                ChoiceCornerRadius = 0, ChoiceInset = 0 },
            EditorBevel = new(
                Ramp(0xD7E1FB, 0xB5CCF6, (.26, 0xC9D8FB), (.72, 0xBED2F9)) with { Direction = RibbonGradientDirection.Horizontal },
                Ramp(0xCBD9FB, 0xBAD0F7, (.68, 0xC5D6FA), (.78, 0xC0D3FA)) with { Direction = RibbonGradientDirection.Horizontal },
                Ramp(0xE3F2FF, 0xC6E3FD, (.28, 0xD9EBFF), (.72, 0xD5E9FF)) with { Direction = RibbonGradientDirection.Horizontal },
                Ramp(0x96ADE7, 0x99B6F4, (.22, 0xB1C6FB), (.70, 0xA8C1FA)) with { Direction = RibbonGradientDirection.Horizontal },
                Ramp(0xD7E1FB, 0x7C9ED8), C(0x455A88), C(0xACA899),
                Ramp(0xD8D5C8, 0xFFFFFF, (.32, 0xF3F2EE), (.70, 0xFFFFFF)), C(0x218523), C(0x1C5180), C(0x316AC5), 44, 18),
            TipAppearance = new() { ScreenTipBackground = paper, ScreenTipBorderColor = C(0x535353) },
            KeyTipBackground = paper, KeyTipBorder = C(0x535353), KeyTipForeground = C(0x1E1E1E), KeyTipCornerRadius = 0,
            MessageBackground = paper, MessageBorder = C(0xACA899), MessageSideBordersVisible = false,
            MessageForeground = C(0x1E1E1E), MessageIconForeground = C(0x1E5A9C),
            MessageAppearance = new()
            {
                CornerRadius = 0, CaptionCloseTarget = 30,
                ActionBackground = action, ActionHoverBackground = action, ActionPressedBackground = down,
                ActionBevel = actionBevel, ActionCornerRadius = 3,
                DisabledActionBackground = disabled, DisabledActionStateChrome = new() { IdleBorderColor = C(0xACA899) },
                DefaultActionStateChrome = new() { IdleBorderColor = actionBorder, HoverBorderColor = actionBorder, PressedBorderColor = actionBorder }
            },
            OptionsButtonCornerRadius = 3, OptionsAppearance = new()
            {
                BackgroundColor = C(0xD3E5FA), CaptionBackgroundColor = active.End, CaptionForeground = Color.White,
                NavigationBackgroundColor = Color.White, NavigationSelectionInset = 0, NavigationCornerRadius = 0,
                ListBackgroundColor = Color.White, FooterBackground = new(C(0xECE9D8)),
                RowCornerRadius = 0, TreeCornerRadius = 0, IconPickerCornerRadius = 0,
                FrameCornerRadius = 0, FrameBorderColor = C(0x7F9DB9),
                ButtonBackground = action, ButtonHoverBackground = action, ButtonPressedBackground = down,
                ButtonDisabledBackground = disabled, ButtonDisabledBorderColor = C(0xACA899),
                ButtonBorderColor = actionBorder, ButtonBevel = actionBevel,
                AccentButtonBackground = action, AccentButtonHoverBackground = action, AccentButtonPressedBackground = down,
                AccentButtonForeground = C(0x151515)
            },
            MdiWorkspaceColor = C(0xAEC3DE)
        };
    }
}
