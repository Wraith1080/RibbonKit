using System.ComponentModel;
using RibbonKit.WinForms.Layout;
using RibbonKit.WinForms.Samples;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class DarkModeTests
{
    [Fact]
    public void Dark_preference_keeps_the_builtin_identity_and_preserves_custom_theme_reset() => FoundationTests.Sta(() =>
    {
        using var first = new RibbonControl();
        using var second = new RibbonControl();
        var dark = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Light, darkMode: true);
        var property = TypeDescriptor.GetProperties(first)[nameof(RibbonControl.DarkMode)]!;
        int changes = 0;
        first.DarkModeChanged += (_, _) => changes++;
        Assert.False(property.ShouldSerializeValue(first));
        first.DarkMode = true;
        Assert.True(property.ShouldSerializeValue(first));
        Assert.Null(first.BuiltInTheme);
        Assert.Same(dark, first.Theme);
        Assert.Same(RibbonThemes.Office2024Light, second.Theme);

        var custom = RibbonThemes.Office2024Light with { Background = Color.Beige };
        first.Theme = custom;
        Assert.Same(custom, first.Theme);
        first.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        Assert.Same(dark, first.Theme);
        first.BuiltInTheme = RibbonBuiltInTheme.Office2010Blue;
        Assert.True(first.DarkMode);
        Assert.Same(RibbonThemes.Office2010Blue, first.Theme);
        first.BuiltInTheme = RibbonBuiltInTheme.Office2013Light;
        Assert.Same(RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2013Light, true), first.Theme);
        first.BuiltInTheme = RibbonBuiltInTheme.Office2021Light;
        Assert.Same(RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2021Light, true), first.Theme);
        first.BuiltInTheme = RibbonBuiltInTheme.Office2024Flat;
        Assert.Same(RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat, true), first.Theme);
        Assert.True(first.Theme.IsDarkPalette);
        Assert.False(first.Theme.PopupShadowEnabled);
        first.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        Assert.Same(dark, first.Theme);
        property.ResetValue(first);
        Assert.Same(RibbonThemes.Office2024Light, first.Theme);
        Assert.Equal(RibbonBuiltInTheme.Office2024Light, first.BuiltInTheme);
        first.BuiltInTheme = null;
        Assert.Same(custom, first.Theme);
        Assert.Equal(2, changes);
    });

    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2024Light)]
    [InlineData(RibbonBuiltInTheme.Office2024Flat)]
    [InlineData(RibbonBuiltInTheme.Office2019Light)]
    [InlineData(RibbonBuiltInTheme.Office2021Light)]
    [InlineData(RibbonBuiltInTheme.Office2013Light)]
    public void Sample_toggle_keeps_explicit_accent_caption_material_and_qat_preferences(RibbonBuiltInTheme family) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { Backdrop = RibbonWindowBackdrop.Mica };
        using var ribbon = new RibbonControl { QuickAccessIconAppearance = RibbonQuickAccessIconAppearance.AdaptiveColor };
        form.Controls.Add(ribbon);
        form.Ribbon = ribbon;
        var appearance = new SampleAppearance(ribbon, form);
        Assert.True(appearance.CanSetDarkMode);
        appearance.SelectTheme(family);
        appearance.SelectAccent(Color.Purple);
        appearance.SetColorTitleBar(true);
        appearance.SetDarkMode(true);
        Assert.True(appearance.IsDarkPalette);
        Assert.Equal(family, appearance.SelectedTheme);
        Assert.Equal(Color.Purple, appearance.AccentOverride);
        Assert.Equal(Color.Purple, form.TitleBarColor);
        Assert.Equal(RibbonWindowBackdrop.Mica, form.Backdrop);
        Assert.Equal(RibbonQuickAccessIconAppearance.AdaptiveColor, ribbon.QuickAccessIconAppearance);
        Assert.Equal(RibbonThemes.GetPalette(family, true, Color.Purple).Accent, ribbon.Theme.Accent);
        appearance.SetDarkMode(false);
        Assert.Equal(Color.Purple, ribbon.Theme.Accent);
        Assert.Equal(Color.Purple, form.TitleBarColor);
    });

    [Theory]
    [InlineData(96)]
    [InlineData(120)]
    [InlineData(144)]
    [InlineData(192)]
    public void Library_owned_surfaces_paint_dark_and_retain_2024_frame_geometry(int dpi)
    {
        var light = RibbonThemes.Office2024Light;
        var dark = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Light, darkMode: true);
        int S(int value) => RibbonLayoutEngine.Scale(value, dpi);
        using var painter = new RibbonOffice2024Renderer();
        using var image = new Bitmap(S(240), S(100));
        using var graphics = Graphics.FromImage(image);
        var bounds = new Rectangle(S(12), S(12), S(210), S(70));
        var context = new RibbonPaintContext(graphics, bounds, dark, Control.DefaultFont, dpi);
        Assert.Equal(painter.GetBodyCornerRadius(light, dpi), painter.GetBodyCornerRadius(dark, dpi));
        Assert.Equal(painter.GetBodyShadowPadding(light, dpi), painter.GetBodyShadowPadding(dark, dpi));
        Assert.Equal(painter.GetPopupCornerRadius(light, dpi), painter.GetPopupCornerRadius(dark, dpi));
        painter.DrawSurface(context, popup: false);
        AssertPixel(0x181818);
        painter.DrawBody(context);
        AssertPixel(0x202020);
        painter.DrawSurface(context, popup: true);
        AssertPixel(0x202020);
        painter.DrawMessageBar(context);
        AssertPixel(0x433A19);
        painter.DrawBackstageBackground(context, S(70));
        AssertPixel(0x202020);
        Assert.Equal(dark.BackstageNavigationBackground.ToArgb(), image.GetPixel(bounds.Left + S(10), bounds.Top + S(20)).ToArgb());
        using var rounded = new RoundedPainter();
        RibbonOptionsFieldRenderer.DrawFrame(rounded, context, fallbackRadius: 0);
        AssertPixel(0x202020);

        void AssertPixel(int rgb) => Assert.Equal(unchecked((int)0xFF000000) | rgb, image.GetPixel(bounds.Left + S(110), bounds.Top + S(20)).ToArgb());
    }

    [Theory]
    [InlineData(RibbonWindowBackdrop.None, RibbonBuiltInTheme.Office2024Light)]
    [InlineData(RibbonWindowBackdrop.Mica, RibbonBuiltInTheme.Office2024Light)]
    [InlineData(RibbonWindowBackdrop.Acrylic, RibbonBuiltInTheme.Office2024Light)]
    [InlineData(RibbonWindowBackdrop.None, RibbonBuiltInTheme.Office2024Flat)]
    [InlineData(RibbonWindowBackdrop.Mica, RibbonBuiltInTheme.Office2024Flat)]
    [InlineData(RibbonWindowBackdrop.Acrylic, RibbonBuiltInTheme.Office2024Flat)]
    [InlineData(RibbonWindowBackdrop.None, RibbonBuiltInTheme.Office2019Light)]
    [InlineData(RibbonWindowBackdrop.Mica, RibbonBuiltInTheme.Office2019Light)]
    [InlineData(RibbonWindowBackdrop.Acrylic, RibbonBuiltInTheme.Office2019Light)]
    [InlineData(RibbonWindowBackdrop.None, RibbonBuiltInTheme.Office2021Light)]
    [InlineData(RibbonWindowBackdrop.Mica, RibbonBuiltInTheme.Office2021Light)]
    [InlineData(RibbonWindowBackdrop.Acrylic, RibbonBuiltInTheme.Office2021Light)]
    [InlineData(RibbonWindowBackdrop.None, RibbonBuiltInTheme.Office2013Light)]
    [InlineData(RibbonWindowBackdrop.Mica, RibbonBuiltInTheme.Office2013Light)]
    [InlineData(RibbonWindowBackdrop.Acrylic, RibbonBuiltInTheme.Office2013Light)]
    public void Native_editors_keep_handles_selection_and_disabled_background_through_palette_switch(RibbonWindowBackdrop backdrop, RibbonBuiltInTheme family) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { StartPosition = FormStartPosition.Manual, Bounds = new(-16000, -16000, 850, 500), ShowInTaskbar = false, Backdrop = backdrop };
        using var ribbon = new RibbonControl { BuiltInTheme = family };
        var tab = new RibbonTab { Text = "Home" };
        var group = new RibbonGroup { Text = "Fields", CanResize = false };
        var text = new RibbonTextBoxItem { Text = "Name", Value = "Retained text", ReadOnly = true };
        var combo = new RibbonComboBoxItem { Text = "Font", IsEditable = true, Value = "Retained choice", Enabled = false };
        group.Items.AddRange(text, combo);
        tab.Groups.Add(group);
        ribbon.Tabs.Add(tab);
        form.Controls.Add(ribbon);
        form.Ribbon = ribbon;
        form.Show();
        Application.DoEvents();
        var editor = Assert.IsAssignableFrom<TextBox>(ribbon.Editors.EditorFor(text));
        var choice = Assert.IsAssignableFrom<ComboBox>(ribbon.Editors.EditorFor(combo));
        editor.Select(2, 4);
        nint textHandle = editor.Handle, choiceHandle = choice.Handle;
        var before = ribbon.Snapshot.BodyBounds;
        var effectiveBackdrop = form.EffectiveBackdrop;
        ribbon.DarkMode = true;
        Application.DoEvents();
        Assert.Equal(before, ribbon.Snapshot.BodyBounds);
        Assert.Equal(backdrop, form.Backdrop);
        Assert.Equal(effectiveBackdrop, form.EffectiveBackdrop);
        Assert.True(editor.ReadOnly);
        Assert.Equal(textHandle, editor.Handle);
        Assert.Equal(choiceHandle, choice.Handle);
        Assert.Equal((2, 4), (editor.SelectionStart, editor.SelectionLength));
        Assert.Equal("Retained text", editor.Text);
        Assert.Equal("Retained choice", combo.Value);
        Assert.Equal(ribbon.Theme.EditorBackground.ToArgb(), editor.BackColor.ToArgb());
        Assert.Equal(ribbon.Theme.DisabledEditorBackground.ToArgb(), choice.BackColor.ToArgb());
        Assert.Equal(SystemColors.GrayText, choice.ForeColor);
        Assert.False(choice.Enabled);
        var expectedCaption = ribbon.Theme.TitleBarBackground.IsEmpty ? ribbon.Theme.BackdropHeaderTint : ribbon.Theme.TitleBarBackground;
        var actualCaption = form.CaptionColor(ribbon.Theme, composited: true);
        Assert.Equal(expectedCaption.ToArgb() & 0xFFFFFF, actualCaption.ToArgb() & 0xFFFFFF);
        if (effectiveBackdrop != RibbonWindowBackdrop.None)
            Assert.Equal(ribbon.Theme.BackdropHeaderTint, ribbon.WindowPaintTheme.Background);
        ribbon.DarkMode = false;
        Assert.Equal(RibbonThemes.GetPalette(family).Surface.ToArgb(), choice.BackColor.ToArgb());
        Assert.Equal(textHandle, editor.Handle);
    });
}
