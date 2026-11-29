using RibbonKit.WinForms;

namespace RibbonKit.WinForms.Samples;

// Host preference glue only. All rendering, theme validation and window behavior
// stay in RibbonKit's existing public APIs. No controls/models are owned here.
internal sealed class SampleAppearance(RibbonControl ribbon, RibbonForm form)
{
    private RibbonTheme _applicationTheme = ribbon.BuiltInTheme is null ? ribbon.Theme : RibbonThemes.Office2024Light;
    private RibbonTheme _appliedTheme = ribbon.Theme;
    private RibbonBuiltInTheme? _appliedBuiltIn = ribbon.BuiltInTheme;
    private Color _uncoloredTitle = form.TitleBarColor;
    internal RibbonTheme BaseTheme { get; private set; } = ribbon.Theme;
    internal RibbonBuiltInTheme? SelectedTheme { get; private set; } = ribbon.BuiltInTheme;
    internal Color? AccentOverride { get; private set; }
    internal bool ColorTitleBar { get; private set; }
    internal Color EffectiveAccent => AccentOverride ?? BaseTheme.Accent;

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
        if (!ColorTitleBar) _uncoloredTitle = form.TitleBarColor;
        if (ReferenceEquals(ribbon.Theme, _appliedTheme) && ribbon.BuiltInTheme == _appliedBuiltIn) return;
        var incoming = ribbon.Theme;
        if (ColorTitleBar && incoming.TitleBarForeground == Color.White) incoming = incoming with { TitleBarForeground = BaseTheme.TitleBarForeground };
        if (AccentOverride is { } accent && incoming.Accent == accent) incoming = incoming with { Accent = BaseTheme.Accent };
        else AccentOverride = null;
        BaseTheme = incoming; SelectedTheme = ribbon.BuiltInTheme;
        if (SelectedTheme is null) _applicationTheme = incoming;
        _appliedTheme = ribbon.Theme; _appliedBuiltIn = ribbon.BuiltInTheme;
    }

    internal void SelectTheme(RibbonBuiltInTheme? selected)
    {
        Synchronize();
        BaseTheme = selected switch
        {
            RibbonBuiltInTheme.Office2013Light => RibbonThemes.Office2013Light,
            RibbonBuiltInTheme.Office2010Blue => RibbonThemes.Office2010Blue,
            RibbonBuiltInTheme.Office2007Blue => RibbonThemes.Office2007Blue,
            RibbonBuiltInTheme.Office2019Light => RibbonThemes.Office2019Light,
            RibbonBuiltInTheme.Office2024Light => RibbonThemes.Office2024Light,
            RibbonBuiltInTheme.Office2024Flat => RibbonThemes.Office2024Flat,
            RibbonBuiltInTheme.Office2021Light => RibbonThemes.Office2021Light,
            null => _applicationTheme,
            _ => throw new ArgumentOutOfRangeException(nameof(selected))
        };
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

    internal void SetAeroFrame(bool enabled)
    {
        Synchronize();
        UpdateAeroTint();
        form.FrameAppearance = enabled ? RibbonWindowFrameAppearance.Office2010Aero : RibbonWindowFrameAppearance.Standard;
    }

    private void UpdateAeroTint() => form.AeroFrameTint = ColorTitleBar ? EffectiveAccent : Color.Empty;

    private void Apply()
    {
        ribbon.BeginUpdate();
        try
        {
            if (AccentOverride is null && !ColorTitleBar && SelectedTheme is { } selected)
            {
                ribbon.Theme = _applicationTheme;
                ribbon.BuiltInTheme = selected;
            }
            else
            {
                var next = AccentOverride is { } accent ? BaseTheme with { Accent = accent } : BaseTheme;
                if (ColorTitleBar)
                {
                    next = next with { TitleBarForeground = Color.White };
                    if (next.IdentityAccent is { } recipe) next = next with { TitleBarBackgroundFill = recipe.CreateCaptionFill(next.Accent) };
                }
                ribbon.Theme = next;
            }
            form.TitleBarColor = ColorTitleBar ? BaseTheme.IdentityAccent is null ? EffectiveAccent : Color.Empty : _uncoloredTitle;
            UpdateAeroTint();
        }
        finally { ribbon.EndUpdate(); }
        _appliedTheme = ribbon.Theme; _appliedBuiltIn = ribbon.BuiltInTheme;
    }
}
