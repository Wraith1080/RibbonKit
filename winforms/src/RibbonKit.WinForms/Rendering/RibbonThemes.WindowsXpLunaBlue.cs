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
        return new RibbonTheme
        {
            Background = C(0xF0EFE6),
            BackgroundFill = Ramp(0xF0EFE6, 0xECE9D8, (.52, 0xEEEDE0)) with { Direction = RibbonGradientDirection.Horizontal },
            BodyBackground = Ramp(0xF0EFE6, 0xECE9D8, (.18, 0xF0EFE6), (.62, 0xEEECE0)) with { Direction = RibbonGradientDirection.Horizontal },
            QuickAccessBackgroundFill = new(C(0xF0EFE6), C(0xECE9D8)) { Direction = RibbonGradientDirection.Horizontal },
            Surface = Color.White, PopupBackground = Color.White, PopupBorder = C(0xA0A0A0),
            Foreground = C(0x151515), SecondaryText = C(0x45443F), Border = C(0xACA899),
            Accent = C(0x316AC5), TitleBarBackground = C(0xEDECE3),
            FixedColoredCaption = (active, inactive), OpaqueColoredCaptionByDefault = true,
            FileButtonMinimumWidth = 64
        };
    }
}
