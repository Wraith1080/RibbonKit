namespace RibbonKit.WinForms;

public static partial class RibbonThemes
{
    private static RibbonTheme CreateOffice2024Flat(RibbonTheme office2024)
    {
        var surfaceBorder = Color.FromArgb(166, 166, 166);
        var popupBorder = Color.FromArgb(117, 117, 117);
        var activeBorder = Color.FromArgb(138, 138, 138);
        var stateChrome = new RibbonStateChromeSettings
        {
            HoverBorderColor = Color.Transparent,
            PressedBorderColor = activeBorder,
            CheckedBorderColor = activeBorder
        };
        return office2024 with
        {
            BodyBorder = surfaceBorder,
            BodyShadowColor = Color.FromArgb(16, Color.Black),
            PopupBorder = popupBorder,
            PopupShadowEnabled = false,
            TipAppearance = new() { ScreenTipBorderColor = popupBorder },
            MessageAppearance = new()
            {
                DefaultActionStateChrome = new() { IdleBorderColor = surfaceBorder, HoverBorderColor = surfaceBorder, PressedBorderColor = activeBorder }
            },
            HeaderAppearance = (office2024.HeaderAppearance ?? new()) with { UtilityStateChrome = stateChrome },
            CommandAppearance = new()
            {
                StateChrome = stateChrome,
                DropDownHoverBorderColor = surfaceBorder,
                SplitCompanionBackground = new(Color.Transparent),
                SplitSeparatorColor = surfaceBorder
            },
            ApplicationMenuAppearance = new()
            {
                InnerFrameBorderColor = surfaceBorder,
                NavigationDividerColor = surfaceBorder,
                HeaderRuleColor = surfaceBorder,
                RowCornerRadius = 0,
                RowStateChrome = stateChrome with { HoverBorderColor = surfaceBorder },
                SplitDividerColor = surfaceBorder
            },
            BackstagePageCornerRadius = 4,
            BackstageAppearance = new()
            {
                NavigationSelectedBorderColor = activeBorder,
                PageBorderColor = surfaceBorder
            }
        };
    }
}
