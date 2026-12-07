namespace RibbonKit.WinForms;

public static partial class RibbonThemes
{
    /// <summary>Gets Office 2007 Blue with valley surfaces, creased gold states, framed groups, an Orb, Application Menu, framed Backstage, Options and companion surfaces. File routing, the optional Aero frame, window material and explicit application-button shape remain host choices.</summary>
    public static RibbonTheme Office2007Blue { get; } = CreateOffice2007Blue();
    private static readonly RibbonTheme Office2007BlackPalette = CreateOffice2007Black(Office2007Blue);

    private static RibbonTheme CreateOffice2007Blue()
    {
        static Color C(int rgb) => RibbonIdentityAccentSettings.Rgb(rgb);
        static RibbonFill Ramp(int start, int end, params (double Offset, int Rgb)[] stops) => new(C(start), C(end))
        { IntermediateStops = RibbonGradientStops.WithHardTransitions(stops.Select(s => new RibbonGradientStop(s.Offset, C(s.Rgb)))) };
        var hover = Ramp(0xFFFFF7, 0xFFE89F, (.38, 0xFFE798), (.38, 0xFFD758), (.48, 0xFFD350));
        var pressed = Ramp(0xFEB96C, 0xFEBE63, (.40, 0xFDA461), (.40, 0xFC8F3D), (.63, 0xFC973D));
        var goldChrome = new RibbonStateChromeSettings
        {
            HoverBorderColor = C(0xC1A877), PressedBorderColor = C(0xB6A892), CheckedBorderColor = C(0xC19A4B),
            InnerBorderColor = Color.FromArgb(170, Color.White), InnerBorderWidth = 1
        };
        var body = Ramp(0xDBE6F4, 0xE3F4FF, (.17, 0xC8D9ED));
        var menuSurround = C(0xBED3EC);
        var menuFooter = Ramp(0xBDD3EF, 0xC9EEFF, (.47, 0xBFD5F1), (.47, 0xB1CAEA), (.96, 0xCFE0F6));
        var footerButton = Ramp(0xF4F9FE, 0xE8F2FD, (.45, 0xE2EDFB), (.45, 0xD3E4F8));
        var footerButtonBorder = C(0x7793B9);
        const int footerButtonRadius = 3, footerButtonBorderWidth = 1;
        var selected = Ramp(0xFFF3D2, 0xFFDC8A, (.38, 0xFFDE84), (.38, 0xFFCB43), (.48, 0xFFC739));
        var primary = Ramp(0x6FB4E4, 0x4C93CD, (.45, 0x3585C6), (.45, 0x1F63A6));
        var action = Ramp(0xFBFDFF, 0xE9F2FB, (.48, 0xE1EDF9), (.54, 0xBCD3EA));
        static RibbonFill Wash(RibbonFill fill, Color wash, double opacity) => RibbonFillColors.Map(fill, color => Color.FromArgb(color.A,
            (int)Math.Round(color.R + (wash.R - color.R) * opacity), (int)Math.Round(color.G + (wash.G - color.G) * opacity), (int)Math.Round(color.B + (wash.B - color.B) * opacity)));
        var orbIdle = Ramp(0xFFFFFF, 0xF7FBFF, (.14, 0xF4F9FE), (.40, 0xDCE9F6), (.40, 0xBACFE3), (.63, 0xBCCFE1), (.84, 0xDEEBF7));
        var orbHover = Ramp(0xFFFFF8, 0xFFF0B4, (.13, 0xFFFADE), (.40, 0xFFE396), (.40, 0xF7BA3C), (.62, 0xEDA51F), (.85, 0xFFD56F));
        var orbPressed = Ramp(0xFFE6AA, 0xFFD782, (.14, 0xFFD785), (.40, 0xF3BC56), (.40, 0xD78A1B), (.64, 0xCB831C), (.83, 0xEBAB35));
        return new()
        {
            Accent = C(0x1E5A9C), AccentStates = null,
            AeroFrameAppearance = new()
            {
                SeparateTabBand = true,
                RestoredFrameThickness = 6,
                ActiveBackground = new(C(0x9BBBE3)),
                InactiveBackground = new(C(0xBCC8D6)),
                TintColor = C(0x1A78A5),
                ActiveBorderColor = C(0x587BA4),
                InactiveBorderColor = C(0x8096B0)
            },
            BackstageStyle = RibbonBackstageStyle.Office2007, BackstageFullWidthNavigation = true,
            BackstageNavigationBackgroundFill = body, BackstageNavigationHover = hover, BackstageNavigationSelected = selected,
            BackstageNavigationForeground = C(0x15428B), BackstageSelectedForeground = C(0x15428B), BackstagePressedForeground = C(0x15428B),
            BackstageSelectionIndicatorVisible = false, BackstagePageBorderWidth = 0, BackstagePageCornerRadius = 0,
            BackstageAppearance = new()
            {
                BackButtonVisible = false, NavigationCornerRadius = 3, CaptionTintEnabled = false,
                Workspace = new() { BorderColor = C(0x8DB2E3), InnerBorderColor = Color.White, NavigationStateChrome = goldChrome }
            },
            IdentityAccent = new()
            {
                FileBackground = Ramp(0x6FB4E4, 0x4C93CD, (.45, 0x3585C6), (.45, 0x1F63A6)),
                FileHoverBackground = Ramp(0x8ACBF2, 0x63A9DD, (.45, 0x4A9AD6), (.45, 0x2C77BA)),
                FilePressedBackground = Ramp(0x3D86C4, 0x2C71AC, (.45, 0x1F63A6), (.45, 0x14487E)),
                FileOpenBackground = new(C(0x1E5A9C)), FileBorderColor = C(0x17578F),
                CaptionBackground = Ramp(0x6FB4E4, 0x4C93CD, (.45, 0x3585C6), (.45, 0x1F63A6))
            },
            WindowCornerPreference = RibbonWindowCornerPreference.Rounded,
            Background = C(0xBFDBFF), TitleBarBackgroundFill = Ramp(0xE4EBF6, 0xE4EFFD, (.14, 0xD5E5FA), (.28, 0xCADEF7)),
            TitleBarForeground = C(0x15428B), ExtendTitleBarColorToHeader = false,
            Surface = Color.White, Foreground = C(0x1E1E1E), SecondaryText = C(0x15428B),
            PopupBackground = menuSurround,
            PopupBackgroundFill = body,
            Border = C(0x8DB2E3), PopupBorder = C(0x8DB2E3), EditorBorder = C(0x8DB2E3),
            EditorBackground = Color.White, EditorForeground = C(0x1E1E1E),
            BodyBackground = body, BodyBorder = C(0x8DB2E3), BodyCornerRadius = 0, BodyMargin = Padding.Empty, BodyShadowColor = Color.Transparent,
            QuickAccessBackgroundFill = body,
            BodyAppearance = new()
            {
                BorderWidth = 1, GroupSeparatorColor = C(0xA8BFD4), QuickAccessSeparatorColor = C(0x8DB2E3),
                GroupPanel = new()
                {
                    ShowInSimplified = false,
                    Background = Ramp(0xDEE8F5, 0xD9E8F6, (.16, 0xC7D8ED)), BorderColor = C(0xA8BFD4),
                    BorderWidth = 1, CornerRadius = 3, Inset = 2,
                    InnerBorderColor = C(0xE4ECF5), InnerBorderWidth = 1,
                    LabelBackground = new(C(0xC1D9F1)), LabelForeground = C(0x15428B)
                }
            },
            HeaderPresentation = RibbonHeaderPresentation.Filled, HeaderFilledCornerRadius = 3, FileButtonMinimumWidth = 64,
            HeaderForeground = C(0x15428B), HeaderSelectedForeground = C(0x15428B),
            HeaderSelectedBackground = Ramp(0xF0F6FF, 0xDBE6F5, (.08, 0xF6FAFF), (.15, 0xEBF3FE)),
            HeaderHover = Ramp(0xFFFDF0, 0xFFF0BE, (.38, 0xFFF0BC), (.38, 0xFFE388)), HeaderPressed = pressed,
            HeaderAppearance = new()
            {
                ConnectSelectedTabToBody = true, FilledTabBottomBorderVisible = false, FilledBorderWidth = 1,
                FilledHoverBorderColor = C(0xC1A877), FilledPressedBorderColor = C(0xB6A892), ContextualUnselectedOpacity = 1,
                UtilityHoverBackground = new(C(0xF0F8FF), C(0xD5E8FF)),
                UtilityPressedBackground = Ramp(0xB7D2F0, 0xE4F0FD, (.45, 0xA6C6EB), (.45, 0xC3DCF7))
            },
            Hover = hover, Pressed = pressed,
            MessageBackground = Ramp(0xFFFFE6, 0xFFF2C0, (.45, 0xFFF6C7), (.46, 0xFFEAA0)),
            MessageBorder = C(0xD69A2D), MessageForeground = C(0x1E1E1E), MessageIconForeground = C(0x1E5A9C),
            MessageAppearance = new()
            {
                BackgroundPerRow = true, CornerRadius = 3, TitleBold = false, ShowDefaultIconExclamation = true,
                ActionBackground = footerButton, ActionCornerRadius = footerButtonRadius, ActionBorderWidth = footerButtonBorderWidth,
                ActionStateChrome = goldChrome with { IdleBorderColor = footerButtonBorder },
                CloseCornerRadius = 3, CloseStateChrome = new() { HoverBorderColor = C(0xA97F2A), PressedBorderColor = C(0xA97F2A) }
            },
            Checked = selected,
            CheckedHover = Ramp(0xFFEEC0, 0xFFD478, (.38, 0xFFD670), (.38, 0xFFC12E), (.48, 0xFFBD26)),
            QuickAccessBackdropOpacity = 1,
            CommandAppearance = new() { StateChrome = goldChrome, SplitCompanionBackground = new(Color.Transparent), SplitSeparatorColor = C(0xC1A877), SplitFillUsesPartBounds = true,
                QuickAccessHoverBackground = hover, QuickAccessPressedBackground = pressed, QuickAccessCheckedBackground = selected,
                QuickAccessCheckedHoverBackground = Ramp(0xFFEEC0, 0xFFD478, (.38, 0xFFD670), (.38, 0xFFC12E), (.48, 0xFFBD26)) },
            ApplicationButtonShape = RibbonApplicationButtonShape.Orb,
            ApplicationButtonAppearance = new()
            {
                CurvedHighlight = true,
                Background = orbIdle, HoverBackground = orbHover,
                PressedBackground = orbPressed, OpenBackground = orbPressed,
                BorderColor = C(0xA2B8CF), HoverBorderColor = C(0xC88C27), PressedBorderColor = C(0xA76B20), OpenBorderColor = C(0xA76B20),
                GlyphColor = C(0x15428B), ShadowColor = Color.FromArgb(128, C(0x2E4257)), ShadowBlur = 2
            },
            FileButtonAppearance = new() { SquareBottomCorners = true, DisabledForeground = C(0xBECBD9) },
            ApplicationMenuFooterCornerRadius = footerButtonRadius,
            ApplicationMenuContent = new() { SeparatorColor = C(0xC5C5C5) },
            ApplicationMenuAppearance = new()
            {
                OuterBorderColor = C(0x9BAFCA), SurroundBackground = new(menuSurround),
                TopBandBackground = Ramp(0xD7E5F7, 0xB7CBE6, (.44, 0xD5E2F3), (.44, 0xC6D7EE)),
                FooterSurfaceBackground = menuFooter,
                SurroundRimColor = Color.White, SurroundRimWidth = 1, SurroundRimInset = 1,
                NavigationBackground = new(C(0xFAFAFA)), DefaultPaneBackground = new(C(0xE9EAEE)), ActivePaneBackground = new(C(0xFAFAFA)),
                InnerFrameCornerRadius = 2, InnerFrameBorderWidth = 1, InnerFrameBorderColor = C(0x9F9F9F),
                NavigationDividerColor = C(0x9F9F9F), NavigationDividerWidth = 1,
                DefaultHeaderBackground = new(Color.Transparent), ActiveHeaderBackground = new(C(0xDDE7EE)), HeaderRuleColor = C(0xC5C5C5),
                RowCornerRadius = 3, RowBorderWidth = 1, RowStateChrome = goldChrome, OpenBackground = hover,
                SelectedPrimaryBackground = RibbonFillColors.Map(hover, color => Color.FromArgb(82, color)),
                SplitDividerWidth = 2, SplitDividerColor = C(0xC1A877), SplitDividerHighlightColor = Color.FromArgb(204, C(0xFFEDC2)), SplitDividerHighlightWidth = 1,
                FooterBackground = footerButton, FooterIdleBorderColor = footerButtonBorder,
                FooterBorderWidth = footerButtonBorderWidth, FooterStateChrome = goldChrome
            },
            CornerRadius = 3, PopupCornerRadius = 3, FocusCornerRadius = 2, CheckBoxCornerRadius = 2, KeyTipCornerRadius = 2,
            KeyTipBackground = new(C(0xFDFEFF), C(0xDDE9F8)), KeyTipBorder = C(0x8DB2E3),
            TipAppearance = new() { ScreenTipBackground = new(C(0xFBFDFF)), ScreenTipBorderColor = C(0x8DB2E3), KeyTipBorderWidth = 1 },
            OptionsButtonCornerRadius = 3, OutlineContentEditorButtons = true,
            FillHostedRadioOnHover = true,
            ShowHostedScrollButtonsByDefault = true,
            OptionsAppearance = new()
            {
                BackgroundColor = menuSurround, BackgroundFill = body, NavigationBackgroundColor = C(0xF5F4F3), ListBackgroundColor = Color.White, ListBackgroundFill = body, LabelForeground = C(0x1E1E1E), FooterBackground = menuFooter,
                NavigationSelectedBackground = selected, NavigationHoverBackground = hover, NavigationCornerRadius = 3, NavigationStateChrome = goldChrome,
                RowSelectedBackground = selected, RowHoverBackground = hover, RowCornerRadius = 0, RowStateChrome = goldChrome,
                TreeSelectedBackground = selected, TreeHoverBackground = hover, TreeCornerRadius = 0, TreeStateChrome = goldChrome,
                FrameCornerRadius = 0, FrameBorderColor = C(0x8DB2E3), DividerColor = C(0x8DB2E3),
                IconPickerCornerRadius = 3, IconPickerSelectedBackground = selected, IconPickerBorderColor = C(0xC19A4B),
                ButtonBackground = action, ButtonHoverBackground = hover, ButtonPressedBackground = pressed, StateChrome = goldChrome,
                ButtonIdleStateChrome = goldChrome with { IdleBorderColor = C(0x7D9EC0), InnerBorderWidth = 0 },
                ButtonDisabledBackground = Wash(action, Color.White, .6), ButtonDisabledBorderColor = C(0xB8C9DE),
                AccentButtonBackground = primary, AccentButtonHoverBackground = Wash(primary, Color.White, .22), AccentButtonPressedBackground = Wash(primary, Color.Black, .16), AccentButtonForeground = Color.White,
                AccentButtonStateChrome = new() { IdleBorderColor = C(0x17578F), HoverBorderColor = C(0x17578F), PressedBorderColor = C(0x17578F) },
                HeadingBold = false
            },
            EditorAppearance = new() { StateChrome = goldChrome, BorderWidth = 1, CornerRadius = 3, ChoiceCornerRadius = 3, ChoiceBorderWidth = 1 },
            MenuAppearance = new() { HeaderCornerRadius = 0, SeparatorColor = C(0x9EBED9), OverflowBackground = body, OverflowCornerRadius = 3 },
            GalleryAppearance = new() { StateChrome = goldChrome, UtilityStateChrome = goldChrome, TileCornerRadius = 3, TileBorderWidth = 1, StripCornerRadius = 3,
                StripBackground = new(Color.White), StripBorderColor = C(0x8DB2E3), StripBorderWidth = 1, UtilityCornerRadius = 2, UtilityBorderWidth = 1 },
            GalleryHeadingBackground = new(C(0xDBE7F3)), GalleryHeadingForeground = C(0x1E1E1E),
            MenuHeadingBackground = new(C(0xDBE7F3)), MenuHeadingForeground = C(0x15428B),
            CaptionButtonAppearance = new()
            {
                StateInset = 2, CornerRadius = 3,
                StateChrome = new() { HoverBorderColor = C(0x7B9FCA), PressedBorderColor = C(0x4A6F9E) },
                CloseStateChrome = new() { HoverBorderColor = C(0xA93342), PressedBorderColor = C(0xB34F5A) },
                HoverBackground = Ramp(0xEAF3FD, 0xD7E7F9, (.45, 0xCFE2F7), (.45, 0xAFCDEE)),
                PressedBackground = Ramp(0x9CBDE2, 0xD2E4F8, (.45, 0x8FB3DC), (.45, 0xAECBEB)),
                CloseHoverBackground = Ramp(0xF58089, 0xE85560, (.45, 0xE9333F), (.45, 0xC60E1B)),
                ClosePressedBackground = Ramp(0xFAB4BA, 0xF59AA2, (.45, 0xF27A84), (.45, 0xE2505C))
            }
        };
    }
}
