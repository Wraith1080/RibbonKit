using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public class Office2021ThemeTests
{
    [Theory]
    [InlineData(96, false)] [InlineData(96, true)]
    [InlineData(120, false)] [InlineData(120, true)]
    [InlineData(144, false)] [InlineData(144, true)]
    [InlineData(192, false)] [InlineData(192, true)]
    public void Shadow_is_clipped_to_the_lower_edge_and_uses_the_native_2024_profile(int dpi, bool dark)
    {
        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2021Light, dark);
        using var painter = new RibbonOffice2024Renderer();
        using var bitmap = new Bitmap(150, 90);
        using var graphics = Graphics.FromImage(bitmap);
        var bounds = new Rectangle(15, 14, 120, 40);
        var context = new RibbonPaintContext(graphics, bounds, theme, Control.DefaultFont, dpi);
        var regular = painter.GetBodyShadowPadding(RibbonThemes.Office2024Light, dpi);
        Assert.Equal(new Padding(0, 0, 0, regular.Bottom), painter.GetBodyShadowPadding(theme, dpi));
        Assert.Equal(RibbonThemes.Office2024Light.BodyShadowColor, theme.BodyShadowColor);

        graphics.Clear(Color.White);
        Assert.True(painter.PaintRibbonEdgeShadow(context, bounds.Bottom));
        Assert.Equal(Color.White.ToArgb(), bitmap.GetPixel(75, bounds.Bottom - 1).ToArgb());
        Assert.Equal(Color.White.ToArgb(), bitmap.GetPixel(bounds.Left - 1, bounds.Bottom).ToArgb());
        Assert.Equal(Color.White.ToArgb(), bitmap.GetPixel(bounds.Right, bounds.Bottom).ToArgb());
        Assert.Equal(Color.White.ToArgb(), bitmap.GetPixel(75, bounds.Bottom + regular.Bottom).ToArgb());
        Assert.True(bitmap.GetPixel(75, bounds.Bottom).R < 255);
    }

    [Theory]
    [InlineData(RibbonLayoutMode.Classic, false, false)]
    [InlineData(RibbonLayoutMode.Classic, true, false)]
    [InlineData(RibbonLayoutMode.Simplified, false, false)]
    [InlineData(RibbonLayoutMode.Simplified, true, false)]
    [InlineData(RibbonLayoutMode.Classic, false, true)]
    [InlineData(RibbonLayoutMode.Classic, true, true)]
    [InlineData(RibbonLayoutMode.Simplified, false, true)]
    [InlineData(RibbonLayoutMode.Simplified, true, true)]
    public void Full_width_ribbon_and_joined_edges_paint_in_both_layouts(RibbonLayoutMode layout, bool minimized, bool dark) => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl { Width = 600, BuiltInTheme = RibbonBuiltInTheme.Office2021Light, LayoutMode = layout, DarkMode = dark };
        ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        ribbon.SelectedTab = ribbon.Tabs[0];
        ribbon.QuickAccessItems.Add(new RibbonButtonItem { Text = "Save" });
        ribbon.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
        ribbon.QuickAccessVisible = true;
        ribbon.IsMinimized = minimized;
        var theme = ribbon.Theme;
        var qat = ribbon.Snapshot.QuickAccessBounds;
        Assert.Equal(ribbon.ClientSize.Width, qat.Width);
        Assert.Equal(ribbon.BackdropHeaderHeight, minimized ? qat.Top : ribbon.Snapshot.BodyBounds.Top);
        if (!minimized) Assert.Equal(ribbon.ClientSize.Width, ribbon.Snapshot.BodyBounds.Width);
        Assert.True(ribbon.Height > qat.Bottom);

        int x = qat.Right - 24;
        using (var image = Capture(ribbon))
        {
            Assert.Equal(theme.Border.ToArgb(), image.GetPixel(x, qat.Top).ToArgb());
            Assert.Equal(theme.Background.ToArgb(), image.GetPixel(x, qat.Bottom - 1).ToArgb());
            Assert.True(image.GetPixel(x, qat.Bottom).R < theme.Background.R);
        }

        var message = new RibbonMessage { Title = "Notice", Text = "Review the document." };
        ribbon.MessageBar.Items.Add(message);
        var panel = ribbon.Snapshot.MessageBounds;
        Assert.Equal(qat.Bottom, panel.Top);
        using (var image = Capture(ribbon))
        {
            Assert.Equal(theme.MessageBorder.ToArgb(), image.GetPixel(x, panel.Top).ToArgb());
            Assert.Equal(theme.MessageBorder.ToArgb(), image.GetPixel(x, panel.Bottom - 1).ToArgb());
        }
        message.IsOpen = false;
        Assert.Empty(ribbon.Snapshot.Messages);
        using var dismissed = Capture(ribbon);
        Assert.NotEqual(theme.MessageBorder.ToArgb(), dismissed.GetPixel(x, qat.Bottom).ToArgb());

        ribbon.QuickAccessVisible = false;
        if (minimized)
        {
            Assert.True(ribbon.Height > ribbon.BackdropHeaderHeight);
            using var headerOnly = Capture(ribbon);
            Assert.True(headerOnly.GetPixel(x, ribbon.BackdropHeaderHeight).R < theme.Background.R);
        }
    });

    [Theory] [InlineData(false)] [InlineData(true)]
    public void Underlined_headers_follow_the_accent_and_classic_backstage_uses_its_palette(bool dark) => FoundationTests.Sta(() =>
    {
        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2021Light, dark, Color.DarkGreen);
        Assert.Equal(RibbonHeaderPresentation.Underline, theme.HeaderPresentation);
        Assert.Equal(RibbonBackstageStyle.Classic, theme.BackstageStyle);
        Assert.False(theme.ExtendTitleBarColorToHeader);
        using var painter = new RibbonOffice2024Renderer();
        using var tab = new RibbonTab { Text = "Home" };
        using var file = new RibbonDropDownItem { Text = "File" };
        using var image = new Bitmap(200, 80);
        using var graphics = Graphics.FromImage(image);
        var context = new RibbonPaintContext(graphics, new Rectangle(0, 0, 120, 34), theme, Control.DefaultFont, 96);
        var mark = painter.GetTabIndicatorBounds(context, tab);
        painter.DrawTab(context, tab, selected: true);
        Assert.Equal(theme.Accent.ToArgb(), image.GetPixel(mark.Left + mark.Width / 2, mark.Top).ToArgb());
        graphics.Clear(theme.Background);
        painter.DrawFileButton(context with { Hot = true }, file);
        Assert.Equal(theme.HeaderIndicatorHoverColor.ToArgb(), image.GetPixel(60, mark.Top).ToArgb());
        painter.DrawBackstageBackground(context with { Bounds = new Rectangle(0, 0, image.Width, image.Height) }, 70);
        Assert.Equal((dark ? Color.FromArgb(37, 37, 37) : theme.Accent).ToArgb(), image.GetPixel(10, 50).ToArgb());
        Assert.Equal((dark ? Color.FromArgb(30, 30, 30) : Color.White).ToArgb(), image.GetPixel(150, 50).ToArgb());
    });

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)]
    [InlineData(false, true)] [InlineData(true, true)]
    public void Backstage_caption_continues_the_page_in_both_palettes(bool accentedTitle, bool dark) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm
        {
            StartPosition = FormStartPosition.Manual,
            Bounds = new(-16000, -16000, 920, 640),
            ShowInTaskbar = false,
            TitleBarColor = accentedTitle ? Color.DarkGreen : Color.Empty
        };
        using var ribbon = new RibbonControl
        {
            BuiltInTheme = RibbonBuiltInTheme.Office2021Light,
            FileMenuMode = RibbonFileMenuMode.Backstage,
            AnimationLevel = RibbonAnimationLevel.None,
            DarkMode = dark
        };
        using var page = new Panel { BackColor = dark ? Color.FromArgb(30, 30, 30) : Color.White };
        ribbon.FileMenu.Visible = true;
        ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        form.Controls.Add(ribbon);
        form.Ribbon = ribbon;
        form.Show();
        Application.DoEvents();

        ribbon.IsBackstageOpen = true;
        Application.DoEvents();
        var surface = Assert.IsType<RibbonBackstageSurface>(ribbon.BackstageSurface);
        Assert.True(surface.PageArea.Top < form.CaptionHeight);
        using var image = new Bitmap(surface.Width, surface.Height);
        surface.DrawToBitmap(image, surface.ClientRectangle);
        int x = surface.PageArea.Left + surface.PageArea.Width / 2;
        int captionY = form.CaptionHeight / 2;
        Assert.Equal(page.BackColor.ToArgb(), image.GetPixel(x, captionY).ToArgb());
        Assert.Equal(page.BackColor.ToArgb(), image.GetPixel(x, form.CaptionHeight + 8).ToArgb());
        Assert.Equal(ribbon.Theme.BackstageNavigationColor.ToArgb(), image.GetPixel(1, captionY).ToArgb());

        ribbon.IsBackstageOpen = false;
        var expected = accentedTitle ? Color.DarkGreen : dark ? Color.FromArgb(30, 30, 30) : Color.FromArgb(237, 237, 237);
        Assert.Equal(expected.ToArgb(), ribbon.CaptionBackground(false).ToArgb());
    });

    private static Bitmap Capture(RibbonControl ribbon)
    {
        var bitmap = new Bitmap(ribbon.Width, ribbon.Height);
        ribbon.DrawToBitmap(bitmap, ribbon.ClientRectangle);
        return bitmap;
    }
}
