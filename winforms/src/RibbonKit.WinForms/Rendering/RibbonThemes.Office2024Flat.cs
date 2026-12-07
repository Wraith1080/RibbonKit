namespace RibbonKit.WinForms;

public static partial class RibbonThemes
{
    private static RibbonTheme CreateOffice2024Flat(RibbonTheme office2024)
    {
        bool dark = office2024.IsDarkPalette;
        var surfaceBorder = Gray(dark ? 0x92 : 0xA6);
        var popupBorder = Gray(dark ? 0x92 : 0x75);
        var activeBorder = Gray(dark ? 0xB0 : 0x8A);
        var innerMenuBorder = dark ? Gray(0x70) : surfaceBorder;
        var pageBorder = dark ? Gray(0x55) : surfaceBorder;
        var stateChrome = new RibbonStateChromeSettings
        {
            HoverBorderColor = Color.Transparent,
            PressedBorderColor = activeBorder,
            CheckedBorderColor = activeBorder
        };
        return office2024 with
        {
            OutlineContentEditorButtons = true,
            ContentGroupBorderColor = dark ? Color.Empty : surfaceBorder,
            BodyBorder = surfaceBorder,
            BodyShadowColor = Color.FromArgb(16, Color.Black),
            PopupBorder = popupBorder,
            PopupShadowEnabled = false,
            TipAppearance = (office2024.TipAppearance ?? new()) with { ScreenTipBorderColor = popupBorder },
            MessageAppearance = (office2024.MessageAppearance ?? new()) with
            {
                DefaultActionStateChrome = new() { IdleBorderColor = surfaceBorder, HoverBorderColor = surfaceBorder, PressedBorderColor = activeBorder }
            },
            HeaderAppearance = (office2024.HeaderAppearance ?? new()) with { UtilityStateChrome = stateChrome },
            CommandAppearance = (office2024.CommandAppearance ?? new()) with
            {
                StateChrome = stateChrome,
                DropDownHoverBorderColor = surfaceBorder,
                SplitCompanionBackground = new(Color.Transparent),
                SplitSeparatorColor = surfaceBorder
            },
            ApplicationMenuAppearance = (office2024.ApplicationMenuAppearance ?? new()) with
            {
                InnerFrameBorderColor = innerMenuBorder,
                NavigationDividerColor = innerMenuBorder,
                HeaderRuleColor = innerMenuBorder,
                RowCornerRadius = 0,
                RowStateChrome = stateChrome with { HoverBorderColor = surfaceBorder },
                SplitDividerColor = innerMenuBorder
            },
            BackstagePageCornerRadius = 4,
            BackstageAppearance = (office2024.BackstageAppearance ?? new()) with
            {
                NavigationSelectedBorderColor = activeBorder,
                PageBorderColor = pageBorder
            }
        };

        static Color Gray(int value) => Color.FromArgb(value, value, value);
    }
}
