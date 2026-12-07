namespace RibbonKit.WinForms;

/// <summary>Chooses how icons are painted on a colored Quick Access Toolbar.</summary>
public enum RibbonQuickAccessIconAppearance
{
    /// <summary>Use each icon's normal color behavior.</summary>
    Original,
    /// <summary>Tint the icon's silhouette with the toolbar foreground.</summary>
    ForegroundTint,
    /// <summary>Use a white silhouette.</summary>
    WhiteOverlay,
    /// <summary>Use the icon's colors with a soft white halo.</summary>
    ColorWithGlow,
    /// <summary>Adjust icon colors for contrast with the toolbar surface.</summary>
    AdaptiveColor
}
