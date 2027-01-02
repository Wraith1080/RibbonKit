using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class DesignerForm
{
    private RibbonKit.WinForms.Samples.SampleAppearance? _sampleAppearance;
    private IEnumerable<(RibbonGalleryTile Tile, Color Color)> AccentChoices => new[]
    {
        (blueAccentTile, Color.FromArgb(15, 108, 189)), (tealAccentTile, Color.FromArgb(0, 112, 112)),
        (greenAccentTile, Color.FromArgb(33, 115, 70)), (purpleAccentTile, Color.FromArgb(128, 57, 123)),
        (redAccentTile, Color.FromArgb(180, 40, 64)), (orangeAccentTile, Color.FromArgb(168, 75, 0))
    };
    private void ThemeGallery_SelectionCommitted(object? sender, EventArgs e)
    {
        var selected = themeGallery.SelectedItem;
        if (_sampleAppearance is null) return;
        if (ReferenceEquals(selected, windowsXpLunaBlueThemeTile)) _sampleAppearance.SelectTheme(RibbonBuiltInTheme.WindowsXpLunaBlue);
        else if (ReferenceEquals(selected, office2007ThemeTile)) _sampleAppearance.SelectTheme(RibbonBuiltInTheme.Office2007Blue);
        else if (ReferenceEquals(selected, office2010ThemeTile)) _sampleAppearance.SelectTheme(RibbonBuiltInTheme.Office2010Blue);
        else if (ReferenceEquals(selected, office2013ThemeTile)) _sampleAppearance.SelectTheme(RibbonBuiltInTheme.Office2013Light);
        else if (ReferenceEquals(selected, office2019ThemeTile)) _sampleAppearance.SelectTheme(RibbonBuiltInTheme.Office2019Light);
        else if (ReferenceEquals(selected, office2021ThemeTile)) _sampleAppearance.SelectTheme(RibbonBuiltInTheme.Office2021Light);
        else if (ReferenceEquals(selected, office2024ThemeTile)) _sampleAppearance.SelectTheme(RibbonBuiltInTheme.Office2024Light);
        else if (ReferenceEquals(selected, office2024FlatThemeTile)) _sampleAppearance.SelectTheme(RibbonBuiltInTheme.Office2024Flat);
        else if (ReferenceEquals(selected, applicationThemeTile)) _sampleAppearance.SelectTheme(null);
        else return;
        SynchronizeThemeGallery();
        statusLabel.Text = "Theme: " + selected.Text;
    }

    internal void SynchronizeThemeGallery()
    {
        if (themeGallery is null) return; // InitializeComponent can raise selection events.
        _sampleAppearance?.Synchronize();
        var selectedTheme = _sampleAppearance?.SelectedTheme ?? ribbon.BuiltInTheme;
        themeGallery.SelectedItem = selectedTheme switch
        {
            RibbonBuiltInTheme.WindowsXpLunaBlue => windowsXpLunaBlueThemeTile,
            RibbonBuiltInTheme.Office2010Blue => office2010ThemeTile,
            RibbonBuiltInTheme.Office2007Blue => office2007ThemeTile,
            RibbonBuiltInTheme.Office2013Light => office2013ThemeTile,
            RibbonBuiltInTheme.Office2019Light => office2019ThemeTile,
            RibbonBuiltInTheme.Office2021Light => office2021ThemeTile,
            RibbonBuiltInTheme.Office2024Light => office2024ThemeTile,
            RibbonBuiltInTheme.Office2024Flat => office2024FlatThemeTile,
            null => applicationThemeTile,
            // The designer can select a built-in theme without an authored tile.
            _ => null
        };
        if (_sampleAppearance is { } appearance)
        {
            accentGallery.SelectedItem = appearance.AccentOverride is { } accent ? AccentChoices.FirstOrDefault(c => c.Color.ToArgb() == accent.ToArgb()).Tile : defaultAccentTile;
            colorTitleBarToggle.Checked = appearance.ColorTitleBar;
            darkModeToggle.Enabled = appearance.CanSetDarkMode;
            darkModeToggle.Checked = appearance.IsDarkPalette;
            var theme = ribbon.Theme;
            var statusInk = theme.HeaderForeground.IsEmpty ? theme.Foreground : theme.HeaderForeground;
            backdropContent.BackColor = BackColor = appearance.IsDarkPalette ? theme.Background : Color.White;
            statusStrip.BackColor = appearance.IsDarkPalette ? theme.Background : Color.Empty;
            statusStrip.ForeColor = appearance.IsDarkPalette ? statusInk : Color.Empty;
        }
        aeroFrameToggle.Enabled = ribbon.Theme.AeroFrameAppearance is not null;
        lunaFrameToggle.Enabled = selectedTheme == RibbonBuiltInTheme.WindowsXpLunaBlue;
        aeroFrameToggle.Checked = FrameAppearance == RibbonWindowFrameAppearance.Office2010Aero;
        lunaFrameToggle.Checked = FrameAppearance == RibbonWindowFrameAppearance.Luna;
        acrylicBackdropToggle.Checked = Backdrop == RibbonWindowBackdrop.Acrylic;
        micaBackdropToggle.Checked = Backdrop == RibbonWindowBackdrop.Mica;
    }

    private void Ribbon_ThemeGallerySelectedTabChanged(object? sender, EventArgs e)
    {
        if (ReferenceEquals(ribbon.SelectedTab, viewTab)) SynchronizeThemeGallery();
    }

    private void ThemeGallery_DropDownOpening(object? sender, System.ComponentModel.CancelEventArgs e) => SynchronizeThemeGallery();
    private void AccentGallery_SelectionCommitted(object? sender, EventArgs e)
    {
        if (_sampleAppearance is null) return;
        var selected = accentGallery.SelectedItem;
        _sampleAppearance.SelectAccent(ReferenceEquals(selected, defaultAccentTile) ? null : AccentChoices.Single(c => ReferenceEquals(c.Tile, selected)).Color);
        SynchronizeThemeGallery(); statusLabel.Text = "Accent: " + selected?.Text;
    }
    private void ColorTitleBarToggle_Click(object? sender, EventArgs e)
    {
        _sampleAppearance?.SetColorTitleBar(colorTitleBarToggle.Checked);
        SynchronizeThemeGallery();
    }

    private void DarkModeToggle_Click(object? sender, EventArgs e)
    {
        _sampleAppearance?.SetDarkMode(darkModeToggle.Checked);
        SynchronizeThemeGallery();
    }

    private void DesignerForm_FrameAppearanceChanged(object? sender, EventArgs e) => SynchronizeThemeGallery();

    private void AeroFrameToggle_Click(object? sender, EventArgs e) => _sampleAppearance?.SetAeroFrame(aeroFrameToggle.Checked);

    private void LunaFrameToggle_Click(object? sender, EventArgs e) =>
        FrameAppearance = lunaFrameToggle.Checked ? RibbonWindowFrameAppearance.Luna : RibbonWindowFrameAppearance.Standard;

    private void AcrylicBackdropToggle_Click(object? sender, EventArgs e)
    {
        Backdrop = acrylicBackdropToggle.Checked ? RibbonWindowBackdrop.Acrylic : RibbonWindowBackdrop.None;
        SynchronizeThemeGallery();
    }
    private void MicaBackdropToggle_Click(object? sender, EventArgs e)
    {
        Backdrop = micaBackdropToggle.Checked ? RibbonWindowBackdrop.Mica : RibbonWindowBackdrop.None;
        SynchronizeThemeGallery();
    }
}
