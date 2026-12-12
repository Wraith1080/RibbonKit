using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class BackstageSolidFrameTests
{
    private sealed class NotesProbe : TextBox
    {
        internal int Erases;
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x14) Erases++;
            base.WndProc(ref message);
        }
    }

    [Theory]
    [InlineData(RibbonWindowBackdrop.Mica)]
    [InlineData(RibbonWindowBackdrop.Acrylic)]
    public void First_material_open_paints_the_page_and_its_labels_before_motion_starts(RibbonWindowBackdrop backdrop) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var host = new RibbonForm { Bounds = new(180, 120, 950, 650), Backdrop = backdrop };
        var ribbon = new RibbonControl
        {
            BuiltInTheme = RibbonBuiltInTheme.Office2024Flat, FileMenuMode = RibbonFileMenuMode.Backstage,
            AnimationLevel = RibbonAnimationLevel.Expressive, TabContentAnimation = RibbonTabContentAnimation.SlideDown
        };
        ribbon.FileMenu.Visible = true;
        ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        ribbon.Backstage.NavigationBackgroundOpacity = 0;
        using var page = new Panel { BackColor = Color.White };
        var label = new Label { Text = "Document information", AutoSize = true, Location = new(24, 24) };
        page.Controls.AddRange(label, new TextBox { Multiline = true, Bounds = new(24, 95, 320, 90) });
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        host.Controls.Add(ribbon); host.Ribbon = ribbon;
        host.Show(); Application.DoEvents();
        Assert.Equal(backdrop, host.EffectiveBackdrop);
        ribbon.Motion.SystemPolicyOverride = true;
        int pagePaints = 0, labelPaints = 0;
        page.Paint += (_, _) => pagePaints++;
        label.Paint += (_, _) => labelPaints++;

        ribbon.IsBackstageOpen = true;
        Assert.True(ribbon.IsAnimating);
        Assert.True(pagePaints > 0, "The first frame must include the opaque page background.");
        Assert.True(labelPaints > 0, "The first frame must include the page's child controls.");
        ribbon.SettleMotion();
    });

    [Theory]
    [InlineData(RibbonWindowBackdrop.None)]
    [InlineData(RibbonWindowBackdrop.Mica)]
    [InlineData(RibbonWindowBackdrop.Acrylic)]
    public void Closing_reuses_the_painted_page_without_erasing_native_fields(RibbonWindowBackdrop backdrop) => FoundationTests.Sta(() =>
    {
        if (backdrop != RibbonWindowBackdrop.None && (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast)) return;
        using var host = new RibbonForm { Bounds = new(180, 120, 950, 650), Backdrop = backdrop };
        using var ribbon = new RibbonControl { FileMenuMode = RibbonFileMenuMode.Backstage, BuiltInTheme = RibbonBuiltInTheme.Office2024Flat,
            AnimationLevel = RibbonAnimationLevel.Expressive };
        ribbon.FileMenu.Visible = true; ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        using var page = new Panel();
        var field = new NotesProbe { Multiline = true, Text = "Keep visible", Bounds = new(60, 95, 300, 90) };
        page.Controls.Add(field);
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        host.Controls.Add(ribbon); host.Ribbon = ribbon; host.Show(); Application.DoEvents();
        ribbon.Motion.SystemPolicyOverride = true;
        ribbon.IsBackstageOpen = true; ribbon.SettleMotion(); Application.DoEvents();
        int paints = 0;
        page.Paint += (_, _) => paints++;
        field.Erases = 0;
        ribbon.IsBackstageOpen = false;
        var closing = Assert.IsType<RibbonBackstageMotion>(ribbon.BackstageOpeningMotion);
        Assert.True(closing.IsClosing);
        Assert.Equal(0, paints);
        Assert.Equal(0, field.Erases);
        ribbon.SettleMotion();
    });

    [Theory] [InlineData(RibbonWindowBackdrop.Mica, 0f)] [InlineData(RibbonWindowBackdrop.Mica, 1f)]
    [InlineData(RibbonWindowBackdrop.Acrylic, 0f)] [InlineData(RibbonWindowBackdrop.Acrylic, 1f)]
    public void Material_slide_does_not_erase_unchanged_multiline_editors_each_step(RibbonWindowBackdrop material, float opacity) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var host = new RibbonForm { Bounds = new(180, 120, 950, 650), Backdrop = material };
        var ribbon = new RibbonControl { FileMenuMode = RibbonFileMenuMode.Backstage, AnimationLevel = RibbonAnimationLevel.Expressive };
        ribbon.FileMenu.Visible = true; ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        using var page = new Panel();
        var notes = new NotesProbe { Multiline = true, ScrollBars = ScrollBars.Vertical, Bounds = new(35, 120, 400, 160), Text = "Retained notes\r\nSecond line" };
        page.Controls.Add(notes); ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        host.Controls.Add(ribbon); host.Ribbon = ribbon; host.Show(); Application.DoEvents();
        ribbon.Backstage.NavigationBackgroundOpacity = opacity; ribbon.Motion.SystemPolicyOverride = true;
        ribbon.IsBackstageOpen = true; nint handle = notes.Handle; var parent = notes.Parent;
        notes.Select(3, 5);
        foreach (bool closing in new[] { false, true })
        {
            if (closing) ribbon.IsBackstageOpen = false;
            notes.Erases = 0;
            foreach (double progress in new[] { .25, .5, .75, .95 }) ribbon.BackstageOpeningMotion!.SetProgress(progress);
            Assert.Equal(0, notes.Erases); Assert.Equal(handle, notes.Handle); Assert.Same(parent, notes.Parent);
            Assert.Equal("Retained notes\r\nSecond line", notes.Text); Assert.Equal(3, notes.SelectionStart); Assert.Equal(5, notes.SelectionLength);
            ribbon.SettleMotion();
            if (!closing) Assert.Equal(0, notes.Erases);
        }
    });

    [Theory] [InlineData(RibbonWindowBackdrop.Mica)] [InlineData(RibbonWindowBackdrop.Acrylic)]
    public void Material_rail_opacity_changes_keep_one_native_page_layer_during_opening_and_closing(RibbonWindowBackdrop material) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var host = new RibbonForm { Bounds = new(180, 120, 950, 650) };
        var ribbon = new RibbonControl { FileMenuMode = RibbonFileMenuMode.Backstage, AnimationLevel = RibbonAnimationLevel.Expressive };
        ribbon.FileMenu.Visible = true; ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        using var page = new Panel(); var field = new TextBox { Text = "Retained native text" }; page.Controls.Add(field);
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        host.Controls.Add(ribbon); host.Ribbon = ribbon; host.Show(); Application.DoEvents(); host.Backdrop = material;
        Assert.Equal(material, host.EffectiveBackdrop); ribbon.Motion.SystemPolicyOverride = true;
        nint fieldHandle = field.Handle;
        foreach (float opacity in new[] { 1f, 0f, 1f, .65f })
        {
            ribbon.Backstage.NavigationBackgroundOpacity = opacity; ribbon.IsBackstageOpen = true;
            var surface = ribbon.BackstageSurface!; var pageHandle = surface.PageArea.Handle;
            Assert.False(RibbonDrawingHold.HasOpacity(surface.Handle)); Assert.True(RibbonDrawingHold.HasOpacity(pageHandle));
            ribbon.BackstageOpeningMotion!.SetProgress(.5);
            Assert.InRange(surface.MotionAlpha, 127, 128);
            ribbon.SettleMotion();
            ribbon.Backstage.NavigationBackgroundOpacity = 1 - opacity;
            Assert.Equal(pageHandle, surface.PageArea.Handle); Assert.False(RibbonDrawingHold.HasOpacity(surface.Handle));
            Assert.True(RibbonDrawingHold.HasOpacity(pageHandle));
            ribbon.IsBackstageOpen = false; ribbon.BackstageOpeningMotion!.SetProgress(.5);
            Assert.InRange(surface.MotionAlpha, 127, 128); Assert.Equal(fieldHandle, field.Handle);
            Assert.Equal("Retained native text", field.Text); ribbon.SettleMotion();
            Assert.False(RibbonDrawingHold.HasOpacity(pageHandle));
        }
    });

    [Theory] [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Solid_and_material_pages_share_flush_borders_and_only_the_top_left_corner_is_rounded(int dpi) => FoundationTests.Sta(() =>
    {
        using var renderer = new RibbonOffice2024Renderer();
        foreach (int extra in new[] { 0, 1 })
        foreach (bool material in new[] { false, true })
        {
            int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
            var theme = RibbonThemes.Office2024Light; var bounds = new Rectangle(4, 4, S(360) + extra, S(180) + extra);
            int nav = S(160), x = bounds.Left + nav, y = bounds.Top;
            var page = new Rectangle(x, y, bounds.Width - nav, bounds.Height);
            int radius = RibbonBackstageLayout.PageCornerRadius(renderer, theme, dpi, page.Size);
            int stroke = RibbonBackstageLayout.PageBorderWidth(renderer, theme, dpi, page.Size);
            using var image = new Bitmap(bounds.Right + 4, bounds.Bottom + 4); using var graphics = Graphics.FromImage(image); graphics.Clear(Color.Magenta);
            renderer.DrawBackstageBackground(new(graphics, bounds, theme, SystemFonts.MessageBoxFont!, dpi) { WindowBackdrop = material }, nav);
            Assert.Equal(1, stroke);
            Assert.Equal(theme.BackstageNavigationBackground.ToArgb(), image.GetPixel(x, y).ToArgb());
            Assert.Equal(theme.Border.ToArgb(), image.GetPixel(page.Right - 1, y).ToArgb());
            Assert.Equal(theme.Border.ToArgb(), image.GetPixel(x, page.Bottom - 1).ToArgb());
            Assert.Equal(theme.Surface.ToArgb(), image.GetPixel(page.Right - 1, page.Bottom - 1).ToArgb());
            for (int px = x + radius; px < page.Right; px++)
            {
                Assert.Equal(theme.Border.ToArgb(), image.GetPixel(px, y).ToArgb());
                Assert.Equal(theme.Surface.ToArgb(), image.GetPixel(px, y + stroke).ToArgb());
            }
            Assert.Equal(Color.Magenta.ToArgb(), image.GetPixel(x + radius, y - 1).ToArgb());
            Assert.Equal(Color.Magenta.ToArgb(), image.GetPixel(page.Right, y + radius).ToArgb());
            Assert.Equal(Color.Magenta.ToArgb(), image.GetPixel(x + radius, page.Bottom).ToArgb());

            int innerRadius = radius - stroke; var inner = new Size(page.Width - stroke, page.Height - stroke);
            using var clip = RoundedPainter.CreateOpaqueRegion(new(inner.Width + innerRadius, inner.Height + innerRadius), innerRadius);
            clip.Intersect(new Rectangle(Point.Empty, inner));
            Assert.False(clip.IsVisible(0, 0)); Assert.True(clip.IsVisible(inner.Width - 1, 0));
            Assert.True(clip.IsVisible(0, inner.Height - 1)); Assert.True(clip.IsVisible(inner.Width - 1, inner.Height - 1));
            for (int py = 0; py < radius + 2; py++) for (int px = 0; px < radius + 2; px++)
                if (clip.IsVisible(px, py)) Assert.Equal(theme.Surface.ToArgb(), image.GetPixel(x + stroke + px, y + stroke + py).ToArgb());
            string directory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "solid-backstage-frame-20261030", "raster"));
            Directory.CreateDirectory(directory); image.Save(Path.Combine(directory, $"border-{material}-{dpi}-{extra}.png"));
        }
    });

    [Fact]
    public void Open_page_keeps_the_same_border_clip_across_material_changes_without_recreating_native_fields() => FoundationTests.Sta(() =>
    {
        using var host = new RibbonForm { StartPosition = FormStartPosition.Manual, Bounds = new(180, 120, 950, 650) };
        var ribbon = new RibbonControl { FileMenuMode = RibbonFileMenuMode.Backstage }; ribbon.FileMenu.Visible = true; ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        using var page = new Panel(); var field = new TextBox { Text = "Retained document", Bounds = new(30, 30, 300, 30) }; page.Controls.Add(field);
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        host.Controls.Add(ribbon); host.Ribbon = ribbon; host.Show(); Application.DoEvents(); ribbon.IsBackstageOpen = true;
        var area = ribbon.BackstageSurface!.PageArea; nint handle = field.Handle; var parent = field.Parent;
        Assert.Equal(1, area.Top); Assert.NotNull(area.Region); Assert.False(area.Region.IsVisible(0, 0));
        foreach (var material in new[] { RibbonWindowBackdrop.Mica, RibbonWindowBackdrop.Acrylic, RibbonWindowBackdrop.None })
        {
            host.Backdrop = material;
            Assert.Equal(1, area.Top); Assert.NotNull(area.Region); Assert.False(area.Region.IsVisible(0, 0));
            Assert.Equal(handle, field.Handle); Assert.Same(parent, field.Parent); Assert.Equal("Retained document", field.Text);
        }
    });
}
