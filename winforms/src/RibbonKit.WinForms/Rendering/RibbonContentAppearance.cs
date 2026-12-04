namespace RibbonKit.WinForms;

/// <summary>Identifies the ribbon surface surrounding an application control.</summary>
public enum RibbonContentSurface
{
    /// <summary>A native Backstage page.</summary>
    BackstagePage,
    /// <summary>A custom gallery strip in a ribbon or group flyout.</summary>
    InlineGallery,
    /// <summary>A custom dropdown, split-button body or expanded gallery.</summary>
    Popup,
    /// <summary>A native pane inside the File Application Menu.</summary>
    ApplicationMenuPane,
    /// <summary>A custom Options or Customize dialog.</summary>
    OptionsDialog,
    /// <summary>An application page inside an Options or Customize dialog.</summary>
    OptionsPage,
    /// <summary>A native MDI document inside the ribbon window.</summary>
    MdiDocument
}

/// <summary>Opt-in appearance notification for application controls hosted by the ribbon or its options dialog.</summary>
public interface IRibbonAppearanceAware
{
    /// <summary>Applies the current appearance on the ribbon's UI thread. This can run before the control has a window handle or parent. The application owns its own colors and painting.</summary>
    void OnRibbonAppearanceChanged(RibbonContentAppearance appearance);
}

/// <summary>The effective ribbon palette and surrounding surface colors supplied to an application control.</summary>
public sealed class RibbonContentAppearance
{
    /// <summary>Creates an appearance for application-owned content using an effective ribbon palette and surface fill.</summary>
    public RibbonContentAppearance(RibbonTheme theme, RibbonContentSurface surface, RibbonFill background)
    {
        ArgumentNullException.ThrowIfNull(theme);
        Theme = theme;
        Surface = surface;
        Background = background;
        var middle = RibbonFillColors.At(background, .5);
        BackgroundColor = middle.A == 255 ? middle : RibbonAccentStateSettings.Wash(middle, Color.FromArgb(255, theme.PopupColor), 1).Start;
        IsDarkBackground = RibbonFillColors.RelativeLuminance(BackgroundColor) <= .179;
    }

    /// <summary>Gets the effective palette, including the current accent and state colors.</summary>
    public RibbonTheme Theme { get; }
    /// <summary>Gets the kind of surface hosting the control.</summary>
    public RibbonContentSurface Surface { get; }
    /// <summary>Gets the surrounding background recipe, including gradient stops.</summary>
    public RibbonFill Background { get; }
    /// <summary>Gets an opaque representative background color for standard native controls.</summary>
    public Color BackgroundColor { get; }
    /// <summary>Gets the ordinary text and icon color for this surface.</summary>
    public Color Foreground => Surface == RibbonContentSurface.ApplicationMenuPane && Theme.ApplicationMenuAppearance is { Foreground.IsEmpty: false } menu
        ? menu.Foreground : Theme.Foreground;
    /// <summary>Gets whether the effective theme uses a built-in dark palette, including per-application accent overrides of that palette.</summary>
    public bool IsDarkPalette => Theme.IsDarkPalette;
    /// <summary>Gets whether light text has higher contrast on the representative background color.</summary>
    public bool IsDarkBackground { get; }
}
