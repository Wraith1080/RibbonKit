using System.ComponentModel;

namespace RibbonKit.WinForms;

public partial class RibbonForm
{
    private Color _titleBarColor = Color.Empty;
    private float? _titleBarTintOpacity;
    private RibbonTheme? _captionThemeSource, _captionTheme;
    private Color _captionThemeColor;
    private float _captionThemeOpacity;
    private bool _captionThemeComposited, _captionThemeAero;

    /// <summary>Gets or sets the caption color. Empty follows the ribbon theme. A selected color is solid without a backdrop and tints Mica/Acrylic using TitleBarTintOpacity. Themes opting into ExtendTitleBarColorToHeader also color the associated ribbon's tab band. Must be opaque or Empty. Application content is unaffected.</summary>
    [Category("Appearance"), DefaultValue(typeof(Color), ""), Description("Caption color. Reset follows the ribbon theme. Tints Mica/Acrylic without replacing the backdrop.")]
    public Color TitleBarColor
    {
        get => _titleBarColor;
        set
        {
            _ribbon?.VerifyAccess();
            if (!value.IsEmpty && value.A != 255) throw new ArgumentException("Choose an opaque caption color or reset to Empty.", nameof(value));
            if (_titleBarColor == value) return;
            if (EffectiveFrameAppearance != RibbonWindowFrameAppearance.Standard || _ribbon?.Theme.ExtendTitleBarColorToHeader == true) _ribbon?.SettleMotion();
            _titleBarColor = value; _captionThemeSource = null;
            if (HasLunaFrame) { RefreshFrameChildClipping(); Invalidate(); _ribbon?.Invalidate(); }
            InvalidateCaption(); TitleBarColorChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Occurs after TitleBarColor changes.</summary>
    public event EventHandler? TitleBarColorChanged;

    /// <summary>Gets or sets caption-color coverage over Mica/Acrylic, from zero to one. Luna Blue and the Office 2013, 2019 and 2024 palettes default to 1. Other palettes default to .6. Has no effect on solid windows or an unset caption color.</summary>
    [Category("Appearance"), Description("Caption color coverage over Mica/Acrylic, from 0 to 1. Reset follows the ribbon theme.")]
    public float TitleBarTintOpacity
    {
        get => CaptionTintOpacity(_ribbon?.Theme);
        set
        {
            _ribbon?.VerifyAccess();
            if (!float.IsFinite(value) || value < 0 || value > 1) throw new ArgumentOutOfRangeException(nameof(value));
            SetTitleBarTintOpacity(value);
        }
    }
    /// <summary>Occurs after TitleBarTintOpacity changes.</summary>
    public event EventHandler? TitleBarTintOpacityChanged;

    private float CaptionTintOpacity(RibbonTheme? theme) => _titleBarTintOpacity ?? (theme?.OpaqueColoredCaptionByDefault == true ? 1f : .6f);
    private bool ShouldSerializeTitleBarTintOpacity() => _titleBarTintOpacity.HasValue;
    private void ResetTitleBarTintOpacity() => SetTitleBarTintOpacity(null);
    private void SetTitleBarTintOpacity(float? value)
    {
        _ribbon?.VerifyAccess();
        if (_titleBarTintOpacity == value) return;
        float before = TitleBarTintOpacity;
        _titleBarTintOpacity = value;
        if (before == TitleBarTintOpacity) return;
        if (_ribbon?.Theme.ExtendTitleBarColorToHeader == true) _ribbon.SettleMotion();
        InvalidateCaption(); TitleBarTintOpacityChanged?.Invoke(this, EventArgs.Empty);
    }

    internal Color CaptionColor(RibbonTheme theme, bool composited)
    {
        if (CaptionFill(theme, composited) is { } fill) return RibbonFillColors.At(fill, .5);
        var color = TitleBarColor.IsEmpty ? theme.TitleBarBackground : TitleBarColor;
        if (color.IsEmpty)
            return composited ? theme.BackdropHeaderTint.IsEmpty ? Color.Transparent : theme.BackdropHeaderTint : theme.Background;
        return composited ? Color.FromArgb((int)Math.Round(255 * CaptionTintOpacity(theme)), color) : color;
    }
    private RibbonFill? CurrentCaptionFill(RibbonTheme theme) =>
        !_captionActive && theme.InactiveTitleBarBackgroundFill is { } inactive ? inactive : theme.TitleBarBackgroundFill;

    internal RibbonTheme CaptionTheme(RibbonTheme theme, bool composited)
    {
        var frame = AeroFrameSettings;
        var color = frame is not null ? AeroCaptionContrastColor(frame, theme, composited)
            : TitleBarColor.IsEmpty ? theme.TitleBarBackground : TitleBarColor;
        if (frame is null && TitleBarColor.IsEmpty && CurrentCaptionFill(theme) is { } fill) color = RibbonFillColors.At(fill, .5);
        if (color.IsEmpty && theme.TitleBarForeground.IsEmpty) return theme;
        float opacity = CaptionTintOpacity(theme);
        if (ReferenceEquals(theme, _captionThemeSource) && color == _captionThemeColor &&
            _captionThemeOpacity == opacity && _captionThemeComposited == composited && _captionThemeAero == (frame is not null)) return _captionTheme!;
        var background = color.IsEmpty ? theme.Background : composited && frame is null ? Blend(color, theme.Background, opacity) : color;
        bool fixedCaption = frame is null && TitleBarColor.IsEmpty && theme.InactiveTitleBarBackgroundFill is not null;
        var foreground = frame is not null ? Contrast(background) : !theme.TitleBarForeground.IsEmpty ? theme.TitleBarForeground
            : fixedCaption ? Color.White : Contrast(background);
        _captionThemeSource = theme; _captionThemeColor = color; _captionThemeOpacity = opacity; _captionThemeComposited = composited;
        _captionThemeAero = frame is not null;
        return _captionTheme = theme with
        {
            Background = Color.Transparent, BackgroundFill = frame is null ? theme.BackgroundFill : null, Surface = Color.Transparent,
            Foreground = foreground, SecondaryText = fixedCaption ? foreground : Blend(foreground, background, .65f),
            DisabledForeground = Blend(foreground, background, .45f), Accent = foreground,
            Border = Color.FromArgb(40, foreground),
            CommandAppearance = fixedCaption ? theme.ColoredCaptionCommands ?? theme.CommandAppearance : theme.CommandAppearance,
            Hover = theme.CommandAppearance?.Bevel is not null ? theme.Hover : new(Color.FromArgb(24, foreground)),
            Pressed = theme.CommandAppearance?.Bevel is not null ? theme.Pressed : new(Color.FromArgb(40, foreground)),
            Checked = theme.CommandAppearance?.Bevel is not null ? theme.Checked : new(Color.FromArgb(50, foreground)),
            BackdropHover = new(Color.FromArgb(24, foreground)), BackdropPressed = new(Color.FromArgb(40, foreground))
        };
    }
    internal RibbonFill? CaptionFill(RibbonTheme theme, bool composited)
    {
        if (!TitleBarColor.IsEmpty) return null;
        var fill = CurrentCaptionFill(theme) ?? (!composited && theme.TitleBarBackground.IsEmpty ? theme.BackgroundFill : null);
        return fill is { } value && composited ? RibbonFillColors.Map(value, color => Color.FromArgb((int)Math.Round(color.A * CaptionTintOpacity(theme)), color)) : fill;
    }
    internal RibbonTheme BackstageNavigationCaptionTheme(RibbonControl ribbon, RibbonTheme normal, bool composited)
    {
        var theme = ribbon.Theme;
        var navigation = theme.BackstageCaptionTheme;
        int alpha = ribbon.BackstageSurface?.MotionAlpha ?? 255;
        if (ribbon.HasWindowBackdrop) alpha = (int)Math.Round(alpha * ribbon.Backstage.NavigationBackgroundOpacity);
        // The title plane stays opaque while the live surface fades beneath it.
        // Compare its two existing inks against that same frame's blended fill.
        // Material uses the normal theme backing as its contrast estimate, as
        // ordinary authored caption colors do; no desktop sampling is required.
        var background = Blend(theme.BackstageNavigationColor, CaptionContrastBackground(theme, composited), alpha / 255f);
        var foreground = ReadableCaptionInk(navigation.Foreground, normal.Foreground, background);
        var secondary = ReadableCaptionInk(navigation.SecondaryText, normal.SecondaryText, background);
        return foreground == navigation.Foreground && secondary == navigation.SecondaryText ? navigation
            : navigation with { Foreground = foreground, SecondaryText = secondary };
    }
    internal RibbonTheme BackstageTintCaptionTheme(RibbonControl ribbon, RibbonTheme normal, bool composited)
    {
        if (!ribbon.Theme.TitleBarForeground.IsEmpty) return normal;
        var tint = ribbon.CaptionBackground(composited);
        var background = Blend(tint, CaptionContrastBackground(ribbon.Theme, composited), tint.A / 255f);
        var foreground = ReadableCaptionInk(normal.Foreground, Contrast(background), background);
        // Preserve the ordinary inactive ink whenever it is already readable.
        var secondary = ReadableCaptionInk(normal.SecondaryText, Contrast(background), background);
        return foreground == normal.Foreground && secondary == normal.SecondaryText ? normal
            : normal with { Foreground = foreground, SecondaryText = secondary };
    }
    internal Color QuickAccessIconBackground(RibbonTheme theme, bool composited)
    {
        if (AeroFrameSettings is { } frame && (!AeroFrameTint.IsEmpty || _ribbon?.IsTitleBarAccented == true))
            return AeroCaptionContrastColor(frame, theme, composited);
        if (TitleBarColor.IsEmpty && theme.TitleBarBackground.IsEmpty && theme.TitleBarBackgroundFill is null)
            return Color.Empty;
        var color = CaptionColor(theme, composited);
        return color.A == 0 ? Color.Empty : Blend(color, theme.Background, color.A / 255f);
    }

    private Color CaptionContrastBackground(RibbonTheme theme, bool composited)
    {
        var color = TitleBarColor.IsEmpty ? theme.TitleBarBackground : TitleBarColor;
        return color.IsEmpty ? theme.Background : composited ? Blend(color, theme.Background, CaptionTintOpacity(theme)) : color;
    }
    internal static Color ReadableCaptionInk(Color preferred, Color fallback, Color background)
    {
        double Ratio(Color color)
        {
            double a = RibbonFillColors.RelativeLuminance(color), b = RibbonFillColors.RelativeLuminance(background);
            return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
        }
        // Retain authored/family ink if readable; use the existing alternate ink
        // when fading would otherwise leave light text over the light caption.
        return Ratio(preferred) >= 4.5 || Ratio(preferred) >= Ratio(fallback) ? preferred : fallback;
    }
    private static Color Blend(Color foreground, Color background, float coverage) => Color.FromArgb(
        (int)Math.Round(foreground.R * coverage + background.R * (1 - coverage)),
        (int)Math.Round(foreground.G * coverage + background.G * (1 - coverage)),
        (int)Math.Round(foreground.B * coverage + background.B * (1 - coverage)));
    internal static Color Contrast(Color background)
        => RibbonFillColors.RelativeLuminance(background) > .179 ? Color.Black : Color.White;
}
