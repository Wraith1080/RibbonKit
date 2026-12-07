namespace RibbonKit.WinForms;

public static partial class RibbonThemes
{
    private static RibbonFill BlackRamp(int start, int end, params (double Offset, int Rgb)[] stops) =>
        new(DarkColor(start), DarkColor(end))
        {
            IntermediateStops = RibbonGradientStops.WithHardTransitions(stops.Select(stop => new RibbonGradientStop(stop.Offset, DarkColor(stop.Rgb))))
        };

    private static RibbonTheme CreateOffice2010Black(RibbonTheme blue)
    {
        var header = BlackRamp(0x686868, 0x585858);
        var body = BlackRamp(0xD5D7D8, 0xB5B8BA);
        var rail = BlackRamp(0xE2E2E2, 0xC6C6C6);
        var border = DarkColor(0x565656);
        var palette = ApplyLegacyBlackColors(blue, header, body, DarkColor(0xF4F4F4), border, DarkColor(0x686868));
        var hover = BlackRamp(0x777777, 0x606060);
        var pressed = BlackRamp(0x565656, 0x6D6D6D);
        return palette with
        {
            TitleBarBackgroundFill = BlackRamp(0x777777, 0x686868),
            HeaderSelectedBackground = BlackRamp(0xF2F2F2, 0xD5D7D8), HeaderHover = hover, HeaderPressed = pressed,
            HeaderAppearance = palette.HeaderAppearance! with { UtilityHoverBackground = hover, UtilityPressedBackground = pressed },
            BodyAppearance = palette.BodyAppearance! with { GroupSeparatorColor = DarkColor(0x858585) },
            QuickAccessBackgroundFill = new(body.End),
            AeroFrameAppearance = blue.AeroFrameAppearance! with
            {
                ActiveBackground = new(DarkColor(0x4E5962)), InactiveBackground = new(DarkColor(0x656B70)),
                TintColor = DarkColor(0x57788D), ActiveBorderColor = DarkColor(0x5E5E5E), InactiveBorderColor = DarkColor(0x797979)
            },
            BackstageNavigationBackgroundFill = rail,
            BackstageNavigationHover = new(DarkColor(0xB5B5B5)), BackstageNavigationSelected = new(DarkColor(0x565656)),
            BackstageAppearance = palette.BackstageAppearance! with { PageBackgroundColor = DarkColor(0xF0F0F0), NavigationHoverEdgeColor = DarkColor(0x808080) },
            FileButtonAppearance = palette.FileButtonAppearance! with { KeepLightForegroundOnDarkAccent = true },
            IdentityAccent = blue.IdentityAccent! with
            {
                // Retain the Blue hover highlights at both edges, with a deeper blue behind the white label.
                FileHoverBackground = RibbonIdentityAccentSettings.Office2010FileRamp(0x63A9DD, 0x3177B5, 0x246AA7, 0x3478B6, 0x4E96CE),
                NavigationStrength = 0, NavigationBorderColor = DarkColor(0x4A4A4A)
            },
            MessageBackground = BlackRamp(0xFFF2C5, 0xEED996, (.38, 0xF3DFA0), (.72, 0xE5C979)), MessageBorder = DarkColor(0xB89535),
            ApplicationMenuAppearance = LegacyBlackApplicationMenu(blue, DarkColor(0x484848), DarkColor(0x595959),
                BlackRamp(0x777777, 0x5B5B5B), BlackRamp(0x686868, 0x4F4F4F), BlackRamp(0x686868, 0x4C4C4C),
                DarkColor(0x303030), DarkColor(0x3B3B3B), DarkColor(0x464646), DarkColor(0x666666), DarkColor(0x747474)),
            CaptionButtonAppearance = blue.CaptionButtonAppearance! with
            {
                HoverBackground = BlackRamp(0x8D8D8D, 0x696969), PressedBackground = BlackRamp(0x4D4D4D, 0x696969),
                StateChrome = blue.CaptionButtonAppearance.StateChrome! with { HoverBorderColor = DarkColor(0xA0A0A0), PressedBorderColor = border }
            }
        };
    }

    private static RibbonTheme CreateOffice2007Black(RibbonTheme blue)
    {
        var header = new RibbonFill(DarkColor(0x5B5B5B));
        var body = BlackRamp(0xD0D2D3, 0xCACCCD, (.17, 0xB4B7B9));
        var workspaceHeader = BlackRamp(0x666666, 0x5B5B5B, (.45, 0x555555), (.45, 0x444444));
        var border = DarkColor(0x4F4F4F);
        var palette = ApplyLegacyBlackColors(blue, header, body, DarkColor(0xF2F2F2), border, DarkColor(0x606060));
        var hover = BlackRamp(0x858585, 0x747474, (.45, 0x6D6D6D), (.45, 0x5D5D5D));
        var pressed = BlackRamp(0x555555, 0x606060, (.45, 0x454545), (.45, 0x3B3B3B));
        return palette with
        {
            TitleBarBackgroundFill = BlackRamp(0x6B6B6B, 0x5F5F5F, (.32, 0x4D4D4D)),
            HeaderSelectedBackground = BlackRamp(0xF0F0F0, 0xD0D2D3, (.17, 0xD5D6D7)), HeaderHover = hover, HeaderPressed = pressed,
            HeaderAppearance = palette.HeaderAppearance! with { UtilityHoverBackground = hover, UtilityPressedBackground = pressed },
            BodyAppearance = palette.BodyAppearance! with
            {
                GroupSeparatorColor = DarkColor(0x777777),
                GroupPanel = blue.BodyAppearance!.GroupPanel! with
                {
                    Background = BlackRamp(0xD7D9DA, 0xC9CBCC, (.20, 0xC0C3C5)), BorderColor = DarkColor(0x767676),
                    InnerBorderColor = DarkColor(0xE5E5E5), LabelBackground = new(DarkColor(0xB7B9BA)), LabelForeground = palette.Foreground
                }
            },
            AeroFrameAppearance = blue.AeroFrameAppearance! with
            {
                ActiveBackground = new(DarkColor(0x505A62)), InactiveBackground = new(DarkColor(0x656A6E)),
                TintColor = DarkColor(0x5B7788), ActiveBorderColor = DarkColor(0x555555), InactiveBorderColor = DarkColor(0x797979)
            },
            BackstageNavigationBackgroundFill = BlackRamp(0xE4E4E4, 0xD2D2D2, (.45, 0xCCCCCC), (.45, 0xB8B8B8)),
            BackstageNavigationHover = blue.BackstageNavigationHover, BackstageNavigationSelected = blue.BackstageNavigationSelected,
            BackstageSelectedForeground = palette.Foreground, BackstagePressedForeground = palette.Foreground,
            BackstageAppearance = palette.BackstageAppearance! with
            {
                PageBackgroundColor = DarkColor(0xEEEEEE),
                Workspace = blue.BackstageAppearance!.Workspace! with { BorderColor = border, InnerBorderColor = DarkColor(0xE5E5E5) }
            },
            // The same reference ramp keeps the optional colored caption and Backstage header joined.
            IdentityAccent = blue.IdentityAccent! with
            {
                FileBackground = workspaceHeader, FileHoverBackground = hover, FilePressedBackground = pressed, FileOpenBackground = pressed,
                FileBorderColor = DarkColor(0x414141), CaptionBackground = workspaceHeader, FileStrength = .45, CaptionStrength = .45
            },
            ApplicationButtonAppearance = blue.ApplicationButtonAppearance! with
            {
                Background = BlackRamp(0xFAFAFA, 0xEEEEEE, (.14, 0xF0F0F0), (.40, 0xDCDCDC), (.40, 0xAAAAAA), (.63, 0xB4B4B4), (.85, 0xD8D8D8)),
                GlyphColor = palette.Foreground, BorderColor = DarkColor(0x8C8C8C), ShadowColor = Color.FromArgb(128, Color.Black)
            },
            ApplicationMenuAppearance = LegacyBlackApplicationMenu(blue, DarkColor(0x363636), DarkColor(0x4D4D4D),
                BlackRamp(0x747474, 0x575757, (.44, 0x666666), (.44, 0x4A4A4A)),
                BlackRamp(0x666666, 0x525252, (.47, 0x595959), (.47, 0x444444)),
                BlackRamp(0x6E6E6E, 0x5A5A5A, (.45, 0x5C5C5C), (.45, 0x474747)),
                DarkColor(0x2F2F2F), DarkColor(0x3A3A3A), DarkColor(0x444444), DarkColor(0x686868), DarkColor(0x7A7A7A)),
            GalleryAppearance = blue.GalleryAppearance! with { StripBackground = new(palette.Surface), StripBorderColor = DarkColor(0x606060) },
            CaptionButtonAppearance = blue.CaptionButtonAppearance! with
            {
                HoverBackground = hover, PressedBackground = pressed,
                StateChrome = blue.CaptionButtonAppearance.StateChrome! with { HoverBorderColor = DarkColor(0xA0A0A0), PressedBorderColor = border }
            }
        };
    }

    private static RibbonTheme ApplyLegacyBlackColors(RibbonTheme blue, RibbonFill header, RibbonFill body, Color surface, Color border, Color popupBorder)
    {
        var ink = DarkColor(0x202020);
        var secondary = DarkColor(0x474747);
        var lightInk = DarkColor(0xF2F2F2);
        var button = BlackRamp(0xFAFAFA, 0xE8E8E8, (.48, 0xE2E2E2), (.54, 0xBEBEBE));
        var buttonBorder = DarkColor(0x797979);
        var options = blue.OptionsAppearance!;
        var message = blue.MessageAppearance!;
        return blue with
        {
            IsDarkPalette = true,
            Background = header.End, BackgroundFill = header, TitleBarForeground = lightInk,
            HeaderForeground = lightInk, HeaderSelectedForeground = ink,
            HeaderScrollButtonBackground = header, HeaderScrollButtonBorder = border,
            Surface = surface, Foreground = ink, SecondaryText = secondary,
            Border = border, BodyBorder = border, PopupBorder = popupBorder,
            BodyBackground = body, QuickAccessBackgroundFill = body,
            BodyAppearance = blue.BodyAppearance! with { QuickAccessSeparatorColor = border },
            PopupBackground = body.End, PopupBackgroundFill = body,
            EditorBackground = surface, DisabledEditorBackground = DarkColor(0xE4E4E4), EditorForeground = ink, EditorBorder = popupBorder,
            BackstageNavigationForeground = ink, BackstageSelectedForeground = lightInk, BackstagePressedForeground = lightInk,
            FileButtonAppearance = blue.FileButtonAppearance! with { Foreground = Color.Empty, UseContrastingForeground = true, DisabledForeground = DarkColor(0xD0D0D0) },
            KeyTipBackground = new(surface), KeyTipBorder = popupBorder, KeyTipForeground = ink,
            TipAppearance = (blue.TipAppearance ?? new()) with { ScreenTipBackground = new(surface), ScreenTipBorderColor = popupBorder },
            GalleryHeadingBackground = new(body.Start), GalleryHeadingForeground = ink,
            MenuHeadingBackground = new(body.Start), MenuHeadingForeground = secondary,
            MenuAppearance = (blue.MenuAppearance ?? new()) with { SeparatorColor = border, OverflowBackground = body },
            MessageForeground = ink,
            MessageAppearance = message with
            {
                ActionBackground = button, ActionStateChrome = (message.ActionStateChrome ?? new()) with { IdleBorderColor = buttonBorder },
                DisabledActionBackground = new RibbonFill(Color.FromArgb(115, surface)),
                DisabledActionStateChrome = new() { IdleBorderColor = Color.FromArgb(115, buttonBorder) }
            },
            OptionsAppearance = options with
            {
                BackgroundColor = DarkColor(0xEEEEEE), BackgroundFill = body, NavigationBackgroundColor = surface,
                ListBackgroundColor = surface, ListBackgroundFill = new(surface), FooterBackground = new(body.End), LabelForeground = secondary,
                FrameBorderColor = popupBorder, DividerColor = popupBorder,
                ButtonBackground = button, ButtonBorderColor = buttonBorder,
                ButtonIdleStateChrome = (options.ButtonIdleStateChrome ?? new()) with { IdleBorderColor = buttonBorder },
                ButtonDisabledBackground = new(DarkColor(0xE2E2E2)), ButtonDisabledBorderColor = DarkColor(0xA0A0A0)
            },
            ApplicationMenuContent = (blue.ApplicationMenuContent ?? new()) with { SeparatorColor = border }
        };
    }

    private static RibbonApplicationMenuAppearanceSettings LegacyBlackApplicationMenu(RibbonTheme blue, Color outerBorder, Color surround,
        RibbonFill top, RibbonFill footer, RibbonFill footerButton, Color navigation, Color pane, Color heading, Color divider, Color buttonBorder)
        => blue.ApplicationMenuAppearance! with
        {
            Foreground = DarkColor(0xF2F2F2), SecondaryForeground = DarkColor(0xD0D0D0), DisabledForeground = DarkColor(0xA0A0A0),
            HeadingForeground = DarkColor(0x8CC8FF), OuterBorderColor = outerBorder, SurroundBackground = new(surround),
            SurroundRimColor = DarkColor(0x777777), TopBandBackground = top, FooterSurfaceBackground = footer,
            NavigationBackground = new(navigation), DefaultPaneBackground = new(pane), ActivePaneBackground = new(navigation),
            InnerFrameBorderColor = divider, NavigationDividerColor = divider, ActiveHeaderBackground = new(heading), HeaderRuleColor = outerBorder,
            FooterBackground = footerButton, FooterIdleBorderColor = buttonBorder, SelectedPrimaryBackground = blue.Checked
        };
}
