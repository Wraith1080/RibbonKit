namespace RibbonKit.WinForms;

public static partial class RibbonThemes
{
    private static RibbonTheme CreateOffice2021Light(RibbonTheme office2019)
    {
        var ribbonFill = Color.FromArgb(244, 244, 244);
        var separator = Color.FromArgb(200, 198, 196);
        return office2019 with
        {
            Background = ribbonFill,
            BodyBackground = new(ribbonFill),
            QuickAccessBackgroundFill = new(ribbonFill),
            TitleBarBackground = Color.FromArgb(237, 237, 237),
            ExtendTitleBarColorToHeader = false,
            HeaderPresentation = RibbonHeaderPresentation.Underline,
            HeaderIndicatorHoverColor = Color.FromArgb(184, 184, 184),
            HeaderScrollButtonBackground = new(ribbonFill),
            BodyShadowColor = Office2024Light.BodyShadowColor,
            BodyAppearance = new()
            {
                BorderWidth = 0,
                ShadowBelowRibbonOnly = true,
                GroupSeparatorColor = separator,
                QuickAccessSeparatorColor = separator,
                QuickAccessSeparatorWidth = 1,
                ShowStandaloneQuickAccessSeparator = true,
                MessageBorderWidth = 1
            },
            MessageAppearance = new() { ShowConnectedTopBorder = true },
            BackstageAppearance = new() { PageBackgroundColor = Color.FromArgb(240, 240, 240) }
        };
    }
}
