using RibbonKit.WinForms;

namespace RibbonKit.WinForms.Samples;

// Host preference glue only. All rendering, theme validation and window behavior
// stay in RibbonKit's existing public APIs. No controls/models are owned here.
internal sealed class SampleAppearance(RibbonControl ribbon, RibbonForm form)
{
    // Keep designer-authored colors editable by the sample galleries without layering a second override.
    private readonly bool _usesRibbonColors = !ribbon.AccentColor.IsEmpty || ribbon.IsTitleBarAccented;
    private RibbonTheme _applicationTheme = ribbon.BuiltInTheme is null ? ReadBasePalette(ribbon) : RibbonThemes.Office2024Light;
    private RibbonTheme _appliedTheme = ribbon.Theme;
    private RibbonBuiltInTheme? _appliedBuiltIn = ribbon.BuiltInTheme;
    private Color _uncoloredTitle = form.TitleBarColor;
    internal RibbonTheme BaseTheme { get; private set; } = ReadBasePalette(ribbon);
    internal RibbonBuiltInTheme? SelectedTheme { get; private set; } = ribbon.BuiltInTheme;
    internal Color? AccentOverride { get; private set; } = ribbon.AccentColor.IsEmpty ? null : ribbon.AccentColor;
    internal bool ColorTitleBar { get; private set; } = ribbon.IsTitleBarAccented;
    internal bool DarkMode { get; private set; } = ribbon.DarkMode;
    private RibbonBuiltInTheme? PaletteTheme => SelectedTheme ?? (ReferenceEquals(BaseTheme, RibbonThemes.Office2024Light) ? RibbonBuiltInTheme.Office2024Light : null);
    internal bool CanSetDarkMode => PaletteTheme is { } theme && RibbonThemes.SupportsDarkMode(theme);
    internal bool IsDarkPalette => DarkMode && CanSetDarkMode;
    internal Color EffectiveAccent => AccentOverride ?? BaseTheme.Accent;

    private static RibbonTheme ReadBasePalette(RibbonControl ribbon)
    {
        if (ribbon.BuiltInTheme is { } selected) return RibbonThemes.GetPalette(selected);
        if (!ribbon.AccentColor.IsEmpty || ribbon.IsTitleBarAccented) return RibbonThemes.Office2024Light;
        var palette = ribbon.Theme;
        return ribbon.DarkMode && ReferenceEquals(palette, RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Light, true))
            ? RibbonThemes.Office2024Light : palette;
    }

    internal static void ConfigureQuickAccessIconSelector(RibbonControl ribbon, RibbonDropDownItem selector)
    {
        (RibbonQuickAccessIconAppearance Mode, string Text, string KeyTip)[] choices =
        [
            (RibbonQuickAccessIconAppearance.Original, "No recolor", "N"),
            (RibbonQuickAccessIconAppearance.ForegroundTint, "Foreground Tint", "F"),
            (RibbonQuickAccessIconAppearance.WhiteOverlay, "White Overlay", "W"),
            (RibbonQuickAccessIconAppearance.ColorWithGlow, "Color with Glow", "G"),
            (RibbonQuickAccessIconAppearance.AdaptiveColor, "Adaptive Color", "A")
        ];
        foreach (var (mode, text, keyTip) in choices)
        {
            var item = new RibbonRadioButtonItem { Id = selector.Id + "." + mode, Text = text, KeyTip = keyTip, GroupName = selector.Id };
            item.Click += (_, _) => ribbon.QuickAccessIconAppearance = mode;
            selector.Items.Add(item);
            void Sync() => item.Checked = ribbon.QuickAccessIconAppearance == mode;
            ribbon.QuickAccessIconAppearanceChanged += (_, _) => Sync();
            Sync();
        }
    }

    internal void Synchronize()
    {
        if (!ColorTitleBar || SelectedTheme == RibbonBuiltInTheme.WindowsXpLunaBlue) _uncoloredTitle = form.TitleBarColor;
        if (ReferenceEquals(ribbon.Theme, _appliedTheme) && ribbon.BuiltInTheme == _appliedBuiltIn) return;
        var incoming = ReadBasePalette(ribbon);
        if (ColorTitleBar && incoming.TitleBarForeground == Color.White) incoming = incoming with { TitleBarForeground = BaseTheme.TitleBarForeground };
        if (AccentOverride is { } accent && incoming.Accent == accent) incoming = incoming with { Accent = BaseTheme.Accent };
        else AccentOverride = null;
        BaseTheme = incoming; SelectedTheme = ribbon.BuiltInTheme;
        if (CanSetDarkMode) DarkMode = ribbon.DarkMode;
        if (SelectedTheme is null) _applicationTheme = incoming;
        _appliedTheme = ribbon.Theme; _appliedBuiltIn = ribbon.BuiltInTheme;
    }

    internal void SelectTheme(RibbonBuiltInTheme? selected)
    {
        Synchronize();
        BaseTheme = selected is { } theme ? RibbonThemes.GetPalette(theme) : _applicationTheme;
        SelectedTheme = selected; AccentOverride = null; Apply();
    }

    internal void SelectAccent(Color? accent)
    {
        if (accent is { A: not 255 }) throw new ArgumentException("Choose an opaque accent.", nameof(accent));
        Synchronize(); AccentOverride = accent; Apply();
    }

    internal void SetColorTitleBar(bool enabled)
    {
        Synchronize();
        if (ColorTitleBar == enabled) return;
        ColorTitleBar = enabled; Apply();
    }

    internal void SetDarkMode(bool enabled)
    {
        Synchronize();
        if (DarkMode == enabled) return;
        DarkMode = enabled;
        Apply();
    }

    internal void SetAeroFrame(bool enabled)
    {
        Synchronize();
        if (!_usesRibbonColors) UpdateAeroTint();
        form.FrameAppearance = enabled ? RibbonWindowFrameAppearance.Office2010Aero : RibbonWindowFrameAppearance.Standard;
    }

    private void UpdateAeroTint() => form.AeroFrameTint = ColorTitleBar ? EffectiveAccent : Color.Empty;

    private void Apply()
    {
        ribbon.BeginUpdate();
        try
        {
            ribbon.DarkMode = DarkMode && PaletteTheme is not null;
            if (_usesRibbonColors)
            {
                ribbon.BuiltInTheme = SelectedTheme;
                ribbon.AccentColor = AccentOverride ?? Color.Empty;
                ribbon.IsTitleBarAccented = ColorTitleBar;
                _appliedTheme = ribbon.Theme;
                _appliedBuiltIn = ribbon.BuiltInTheme;
                return;
            }
            // Let the runtime resolve Luna's active/inactive blues. Restore any
            // host color hidden by the sample's previous Office accent override.
            bool fixedCaption = SelectedTheme == RibbonBuiltInTheme.WindowsXpLunaBlue;
            ribbon.IsTitleBarAccented = fixedCaption && ColorTitleBar;
            bool useSampleCaption = ColorTitleBar && !fixedCaption;
            if (AccentOverride is null && !useSampleCaption)
            {
                ribbon.Theme = _applicationTheme;
                ribbon.BuiltInTheme = SelectedTheme;
            }
            else
            {
                var next = PaletteTheme is { } theme ? RibbonThemes.GetPalette(theme, DarkMode, AccentOverride)
                    : AccentOverride is { } accent ? BaseTheme with { Accent = accent } : BaseTheme;
                if (useSampleCaption)
                {
                    next = next with { TitleBarForeground = Color.White };
                    if (next.IdentityAccent is { } recipe) next = next with { TitleBarBackgroundFill = recipe.CreateCaptionFill(next.Accent) };
                }
                ribbon.Theme = next;
            }
            form.TitleBarColor = useSampleCaption ? BaseTheme.IdentityAccent is null ? EffectiveAccent : Color.Empty : _uncoloredTitle;
            UpdateAeroTint();
        }
        finally { ribbon.EndUpdate(); }
        _appliedTheme = ribbon.Theme; _appliedBuiltIn = ribbon.BuiltInTheme;
    }
}
