using System.Globalization;

namespace RibbonKit.WinForms;

/// <summary>Receives language and layout direction changes for application content hosted by a ribbon.</summary>
public interface IRibbonLocalizationAware
{
    /// <summary>Applies the current locale and direction on the ribbon's UI thread. The control can be hidden or unattached.</summary>
    void OnRibbonLocalizationChanged(RibbonContentLocalization localization);
}

/// <summary>The current locale, direction and surface for hosted application content.</summary>
public sealed class RibbonContentLocalization
{
    internal RibbonContentLocalization(CultureInfo culture, bool rtl, RibbonContentSurface surface)
    {
        UICulture = culture;
        RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        Surface = surface;
    }

    /// <summary>Gets the ribbon UI culture. Use it to resolve application-owned strings.</summary>
    public CultureInfo UICulture { get; }

    /// <summary>Gets the effective ribbon direction. The host chooses how its own controls follow this direction.</summary>
    public RightToLeft RightToLeft { get; }

    /// <summary>Gets the ribbon surface hosting this content.</summary>
    public RibbonContentSurface Surface { get; }
}
