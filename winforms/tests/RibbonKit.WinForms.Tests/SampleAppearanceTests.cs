using RibbonKit.WinForms.Samples;
using RibbonKit.WinForms.Showcase.Persistence;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class SampleAppearanceTests
{
    [Fact]
    public void Sample_controls_start_from_the_designer_accent_and_can_change_or_clear_it() => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm();
        using var ribbon = new RibbonControl { AccentColor = Color.Teal, IsTitleBarAccented = true };
        form.Controls.Add(ribbon); form.Ribbon = ribbon;
        var appearance = new SampleAppearance(ribbon, form);
        Assert.Equal(Color.Teal, appearance.AccentOverride);
        Assert.True(appearance.ColorTitleBar);
        appearance.SelectAccent(Color.Maroon);
        appearance.SetDarkMode(true);
        Assert.Equal(Color.Maroon, form.CaptionColor(ribbon.Theme, false));
        appearance.SetColorTitleBar(false);
        appearance.SelectAccent(null);
        appearance.SetDarkMode(false);
        Assert.True(ribbon.AccentColor.IsEmpty);
        Assert.False(ribbon.IsTitleBarAccented);
        Assert.Same(RibbonThemes.Office2024Light, ribbon.Theme);
    });

    [Theory] [InlineData(RibbonBuiltInTheme.Office2013Light)] [InlineData(RibbonBuiltInTheme.Office2019Light)] [InlineData(RibbonBuiltInTheme.Office2024Light)]
    public void Accent_and_colored_title_reset_independently_and_recover_authored_application_roles(RibbonBuiltInTheme family) => FoundationTests.Sta(() =>
    {
        var authored = RibbonThemes.Office2024Light with { Accent = Color.DarkRed, TitleBarForeground = Color.Navy, Hover = new(Color.Pink) };
        using var form = new RibbonForm { TitleBarColor = Color.Beige }; using var ribbon = new RibbonControl { Theme = authored };
        form.Controls.Add(ribbon); form.Ribbon = ribbon; var selection = new SampleAppearance(ribbon, form);
        selection.SelectTheme(family); var familyTheme = ribbon.Theme;
        selection.SelectAccent(Color.Teal); selection.SetColorTitleBar(true);
        Assert.Equal(family, selection.SelectedTheme); Assert.Equal(Color.Teal, ribbon.Theme.Accent); Assert.Equal(Color.Teal, form.TitleBarColor);
        Assert.Equal(Color.White, ribbon.Theme.TitleBarForeground); Assert.Equal(Color.White, form.CaptionTheme(ribbon.Theme, false).Foreground);
        selection.SelectAccent(Color.Purple); Assert.Equal(Color.Purple, form.TitleBarColor);
        selection.SetColorTitleBar(false);
        Assert.Equal(Color.Beige, form.TitleBarColor); Assert.Equal(familyTheme.TitleBarForeground, ribbon.Theme.TitleBarForeground); Assert.Equal(Color.Purple, ribbon.Theme.Accent);
        selection.SelectAccent(null); Assert.Equal(family, ribbon.BuiltInTheme); Assert.Same(familyTheme, ribbon.Theme);
        selection.SelectTheme(null); Assert.Same(authored, ribbon.Theme); Assert.Equal(Color.Beige, form.TitleBarColor);
        selection.SetColorTitleBar(true); selection.SetColorTitleBar(false);
        Assert.Equal(Color.Navy, ribbon.Theme.TitleBarForeground); Assert.Equal(Color.Pink, ribbon.Theme.Hover.Start);
        Assert.False(form.IsHandleCreated);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Luna_selection_and_restored_preferences_use_the_same_caption_in_both_sample_paths(bool authored) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm();
        using var ribbon = new RibbonControl { AccentColor = authored ? Color.Teal : Color.Empty };
        form.Controls.Add(ribbon);
        form.Ribbon = ribbon;
        var selection = new SampleAppearance(ribbon, form);
        selection.SelectAccent(Color.Purple);
        selection.SetColorTitleBar(true);
        var saved = ShowcasePreferences.FromJson(new ShowcasePreferences
        {
            BuiltInTheme = RibbonBuiltInTheme.WindowsXpLunaBlue, DarkMode = true,
            AccentArgb = Color.LemonChiffon.ToArgb(), ColorTitleBar = true
        }.ToJson());
        selection.SelectTheme(saved.BuiltInTheme);
        Assert.Null(selection.AccentOverride);
        Assert.True(form.TitleBarColor.IsEmpty);
        Assert.Equal(RibbonThemes.WindowsXpLunaBlue.Accent, ribbon.Theme.Accent);
        selection.SelectAccent(Color.FromArgb(saved.AccentArgb!.Value));
        selection.SetColorTitleBar(saved.ColorTitleBar);
        selection.SetDarkMode(saved.DarkMode);
        Assert.Equal(saved.BuiltInTheme, selection.SelectedTheme);
        Assert.True(selection.DarkMode);
        Assert.False(selection.CanSetDarkMode);
        Assert.False(selection.IsDarkPalette);
        Assert.Equal(saved.AccentArgb, ribbon.Theme.Accent.ToArgb());
        Assert.Equal(Color.FromArgb(0, 84, 227), ribbon.Theme.TitleBarBackgroundFill!.Value.End);
        selection.SelectTheme(RibbonBuiltInTheme.Office2024Light);
        Assert.True(selection.IsDarkPalette);
        Assert.True(ribbon.Theme.IsDarkPalette);
        Assert.Equal(RibbonThemes.Office2024Light.Accent, form.CaptionColor(ribbon.Theme, false));
        Assert.Null(ribbon.Theme.InactiveTitleBarBackgroundFill);
        selection.SetColorTitleBar(false);
        form.TitleBarColor = Color.Beige;
        selection.SelectTheme(RibbonBuiltInTheme.WindowsXpLunaBlue);
        selection.SetColorTitleBar(true);
        selection.SelectAccent(Color.Crimson);
        Assert.Equal(Color.Beige, form.CaptionColor(ribbon.Theme, false));
        form.TitleBarColor = Color.Navy;
        selection.SelectAccent(Color.Gold);
        Assert.Equal(Color.Navy, form.CaptionColor(ribbon.Theme, false));
        form.TitleBarColor = Color.Empty;
        selection.SelectAccent(null);
        Assert.Equal(Color.FromArgb(0, 84, 227), ribbon.Theme.TitleBarBackgroundFill!.Value.End);
        Assert.True(form.TitleBarColor.IsEmpty);
    });

    [Fact]
    public void Appearance_preferences_roundtrip_and_old_preferences_keep_default_choices()
    {
        var preferences = new ShowcasePreferences { BuiltInTheme = RibbonBuiltInTheme.Office2013Light, AccentArgb = Color.Teal.ToArgb(), ColorTitleBar = true, DarkMode = true };
        var read = ShowcasePreferences.FromJson(preferences.ToJson());
        Assert.Equal(preferences.BuiltInTheme, read.BuiltInTheme); Assert.Equal(preferences.AccentArgb, read.AccentArgb); Assert.True(read.ColorTitleBar); Assert.True(read.DarkMode);
        var old = ShowcasePreferences.FromJson("{\"format\":\"RibbonKit.WinForms.Showcase.Preferences\",\"version\":1}");
        Assert.Null(old.AccentArgb); Assert.False(old.ColorTitleBar); Assert.False(old.DarkMode);
        Assert.ThrowsAny<Exception>(() => ShowcasePreferences.FromJson("{\"format\":\"RibbonKit.WinForms.Showcase.Preferences\",\"version\":1,\"accentArgb\":0}"));
    }
}
