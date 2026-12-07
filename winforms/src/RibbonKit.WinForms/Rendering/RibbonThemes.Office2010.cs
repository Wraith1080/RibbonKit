namespace RibbonKit.WinForms;

public static partial class RibbonThemes
{
    /// <summary>Gets normal Office 2010 Blue with dimensional gold states, below-tabs Backstage and Rounded native corner preference.</summary>
    public static RibbonTheme Office2010Blue { get; } = CreateOffice2010Blue();
    private static readonly RibbonTheme Office2010BlackPalette = CreateOffice2010Black(Office2010Blue);
    private static RibbonTheme CreateOffice2010Blue()
    {
        static Color C(int rgb) => RibbonIdentityAccentSettings.Rgb(rgb);
        static RibbonFill Gold(int start, int middle, int lower, int end) => new(C(start), C(end))
        { IntermediateStops = new(new[] { new RibbonGradientStop(.5, C(middle)), new RibbonGradientStop(.9, C(lower)) }) };
        var goldChrome = new RibbonStateChromeSettings
        {
            HoverBorderColor = C(0xE9C25E), PressedBorderColor = C(0xCB9A34), CheckedBorderColor = C(0xE0B24E), CheckedHoverBorderColor = C(0xD39E28),
            InnerBorderColor = Color.FromArgb(136, Color.White), InnerBorderWidth = 1
        };
        var goldHover = Gold(0xFFF7CE, 0xFFDC8C, 0xFFEFB6, 0xFFFFFB);
        var goldPressed = RibbonIdentityAccentSettings.Ramp(0xF3C258, 0xF8CC6A, 0xFCDA86);
        var footerButton = new RibbonFill(C(0xF6FAFE), C(0xDCE9F8));
        const int footerButtonRadius = 3;
        var footerBand = new RibbonFill(C(0xE4EDF7), C(0xCBDAEC));
        // Selected outlines follow Accent; native focus cues remain separate.
        var navigationChrome = goldChrome with { CheckedBorderColor = Color.Empty, CheckedHoverBorderColor = Color.Empty };
        return new()
        {
            WindowCornerPreference = RibbonWindowCornerPreference.Rounded,
            AeroFrameAppearance = new(),
            BackstageStyle = RibbonBackstageStyle.Office2010, BackstageFullWidthNavigation = true,
            BackstageNavigationBackgroundFill = new(C(0xE4EDF7), C(0xCBDAEC)), BackstageSelectedForeground = Color.White,
            BackstagePressedForeground = Color.Gainsboro,
            BackstageNavigationHover = new(C(0xE8F0F9)), BackstageSelectionIndicatorVisible = false, BackstageMonochromeIcons = true,
            BackstageAppearance = new() { NavigationHoverEdgeColor = C(0xF6FAFE), NavigationHoverEdgeWidth = 1 },
            BackstagePageBorderWidth = 0, BackstagePageCornerRadius = 0,
            Accent = C(0x1E5A9C), IdentityAccent = new(), AccentStates = null,
            Background = C(0xCBDAEC), BackgroundFill = new(C(0xD8E5F3), C(0xCBDAEC)),
            TitleBarBackgroundFill = new(C(0xEAF1F9), C(0xD8E5F3)), ExtendTitleBarColorToHeader = false,
            Surface = Color.White, Foreground = C(0x1E1E1E), SecondaryText = C(0x5C6B7F),
            Border = C(0x8DA5C4), PopupBorder = C(0x8DA5C4), EditorBorder = C(0x8DA5C4),
            BodyBackground = new(C(0xF6F9FC), C(0xDAE5F1)), BodyBorder = C(0x8DA5C4),
            BodyCornerRadius = 0, BodyMargin = Padding.Empty, BodyShadowColor = Color.Transparent,
            BodyAppearance = new() { BorderWidth = 1, GroupSeparatorColor = C(0xB4C9E1), QuickAccessSeparatorColor = C(0x8DA5C4) },
            QuickAccessBackgroundFill = new(C(0xDAE5F1)),
            MessageBackground = new(C(0xFFFFE4), C(0xFFF7D2))
            {
                IntermediateStops = new([new(.38, C(0xFFF8D0)), new(.72, C(0xFFF0B5))])
            },
            MessageBorder = C(0xD9B451), MessageSideBordersVisible = false,
            MessageForeground = C(0x1E1E1E), MessageIconForeground = C(0x1E5A9C),
            MessageAppearance = new()
            {
                BackgroundPerRow = true, CornerRadius = 0, TitleBold = false, ShowDefaultIconExclamation = true,
                ActionBackground = footerButton, ActionCornerRadius = footerButtonRadius, ActionStateChrome = goldChrome,
                // Let the gold row show through the disabled button's gradient and outline.
                DisabledActionBackground = RibbonFillColors.Map(footerButton, color => Color.FromArgb(115, color)),
                DisabledActionStateChrome = new() { IdleBorderColor = Color.FromArgb(115, C(0x8DA5C4)) },
                DisabledActionForeground = C(0x9A9577),
                CloseCornerRadius = 2, CloseBorderWidth = 1,
                CloseStateChrome = new() { HoverBorderColor = C(0xA67924), PressedBorderColor = C(0xA67924) }
            },
            HeaderPresentation = RibbonHeaderPresentation.Filled, HeaderFilledCornerRadius = 3, FileButtonMinimumWidth = 64,
            HeaderForeground = C(0x15428B), HeaderSelectedForeground = C(0x15428B),
            HeaderSelectedBackground = new(C(0xFCFDFF), C(0xF6F9FC)),
            HeaderHover = new(Color.FromArgb(168, C(0xFFF7DF)), Color.FromArgb(168, C(0xFBE9B0))),
            HeaderPressed = RibbonIdentityAccentSettings.Ramp(0xF3C258, 0xF8CC6A, 0xFCDA86),
            HeaderAppearance = new() { ConnectSelectedTabToBody = true, FilledTabBottomBorderVisible = false, FilledHoverBorderColor = C(0xD39E28), FilledPressedBorderColor = C(0xCB9A34),
                UtilityHoverBackground = Gold(0xFFF7CE, 0xFFDC8C, 0xFFEFB6, 0xFFFFFB), UtilityPressedBackground = RibbonIdentityAccentSettings.Ramp(0xF3C258, 0xF8CC6A, 0xFCDA86), UtilityStateChrome = goldChrome },
            Hover = goldHover,
            Pressed = goldPressed,
            Checked = Gold(0xFFEFB2, 0xFFD880, 0xFFE8A4, 0xFFF7D8), CheckedHover = Gold(0xFFEAA2, 0xFFD074, 0xFFE196, 0xFFF2C6),
            CommandAppearance = new() { StateChrome = goldChrome, SplitCompanionBackground = new(Color.Transparent), SplitSeparatorColor = C(0xE9C25E) },
            FileButtonAppearance = new()
            {
                SquareBottomCorners = true, DisabledForeground = C(0xBECBD9),
                StateChrome = new() { InnerBorderColor = Color.FromArgb(70, Color.White), InnerBorderWidth = 1 }
            },
            CornerRadius = 3, PopupCornerRadius = 3, FocusCornerRadius = 2, CheckBoxCornerRadius = 2,
            OptionsButtonCornerRadius = 3, OutlineContentEditorButtons = true, KeyTipCornerRadius = 2,
            FillHostedRadioOnHover = true,
            ShowHostedScrollButtonsByDefault = true,
            PopupBackgroundFill = new(C(0xF6F9FC), C(0xDAE5F1)),
            ApplicationMenuFooterCornerRadius = footerButtonRadius,
            ApplicationMenuAppearance = new()
            {
                SurroundBackground = new(C(0xEDF3FA), C(0xD9E5F2)), FooterSurfaceBackground = footerBand,
                SurroundRimColor = Color.White, SurroundRimWidth = 1, SurroundRimInset = 1,
                NavigationBackground = new(C(0xFAFAFA)), DefaultPaneBackground = new(C(0xECEFF4)), ActivePaneBackground = new(Color.White),
                InnerFrameCornerRadius = 0, NavigationDividerColor = C(0xC3CFDF),
                DefaultHeaderBackground = new(Color.Transparent), ActiveHeaderBackground = new(C(0xDCE6F2)), HeaderRuleColor = C(0xC3CFDF),
                RowCornerRadius = 3, RowBorderWidth = 1, RowStateChrome = goldChrome,
                OpenBackground = goldHover, SelectedPrimaryBackground = RibbonFillColors.Map(goldHover, c => Color.FromArgb(89, c)),
                SplitDividerWidth = 2, SplitDividerColor = C(0xE9C25E), SplitDividerHighlightColor = Color.FromArgb(136, Color.White), SplitDividerHighlightWidth = 1,
                FooterBackground = footerButton, FooterStateChrome = goldChrome
            },
            OptionsAppearance = new()
            {
                BackgroundColor = C(0xF4F8FC), NavigationBackgroundColor = C(0xF4F4F4), ListBackgroundColor = C(0xEAF1F8), FooterBackground = footerBand, LabelForeground = C(0x5C6B7F),
                NavigationSelectedBackground = goldHover, NavigationHoverBackground = goldHover, NavigationCornerRadius = 3, NavigationStateChrome = navigationChrome,
                RowSelectedBackground = goldHover, RowHoverBackground = goldHover, RowCornerRadius = 0, RowStateChrome = navigationChrome,
                TreeSelectedBackground = goldHover, TreeHoverBackground = goldHover, TreeCornerRadius = 0, TreeStateChrome = navigationChrome,
                FrameCornerRadius = 0, IconPickerSelectedBackground = goldHover,
                ButtonBackground = footerButton, ButtonHoverBackground = goldHover, ButtonPressedBackground = goldPressed,
                StateChrome = goldChrome, ButtonIdleStateChrome = goldChrome, ButtonDisabledBackground = new(C(0xEDF3FA), C(0xDDE7F2)), ButtonDisabledBorderColor = C(0xBCCBDF),
                AccentButtonGradientStrength = 1, AccentButtonForeground = Color.White,
                AccentButtonStateChrome = new() { InnerBorderColor = Color.FromArgb(136, Color.White), InnerBorderWidth = 1 }, HeadingBold = false
            },
            GalleryHeadingBackground = new(C(0xDBE7F3)), GalleryHeadingForeground = C(0x1E1E1E),
            MenuHeadingBackground = new(C(0xDBE7F3)), MenuHeadingForeground = C(0x174F90),
            GalleryAppearance = new() { StateChrome = goldChrome, UtilityStateChrome = goldChrome, TileCornerRadius = 3, StripCornerRadius = 3, UtilityCornerRadius = 2 },
            CaptionButtonAppearance = new()
            {
                StateInset = 2, CornerRadius = 3,
                HoverBackground = Gold(0xEAF7FF, 0x92C5E8, 0xB3DCF5, 0xE8F8FF),
                PressedBackground = RibbonIdentityAccentSettings.Ramp(0x6599C3, 0xA4D1EC, 0x82BBDD),
                CloseHoverBackground = Gold(0xFFB5AE, 0xD94438, 0xED6654, 0xFFB6A8),
                ClosePressedBackground = RibbonIdentityAccentSettings.Ramp(0xA62B22, 0xD85545, 0xB8372C),
                StateChrome = new() { HoverBorderColor = C(0x6B98B9), PressedBorderColor = C(0x3C6C91), InnerBorderColor = Color.FromArgb(180, Color.White), InnerBorderWidth = 1 },
                CloseStateChrome = new() { HoverBorderColor = C(0xA43128), PressedBorderColor = C(0x7D231C), InnerBorderColor = Color.FromArgb(160, Color.White), InnerBorderWidth = 1 }
            },
            EditorAppearance = new() { StateChrome = goldChrome, CornerRadius = 3, ChoiceCornerRadius = 3 }
        };
    }
}
