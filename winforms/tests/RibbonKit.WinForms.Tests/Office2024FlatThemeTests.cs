using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public class Office2024FlatThemeTests
{
    [Theory]
    [InlineData(96, false)] [InlineData(96, true)]
    [InlineData(120, false)] [InlineData(120, true)]
    [InlineData(144, false)] [InlineData(144, true)]
    [InlineData(192, false)] [InlineData(192, true)]
    public void Command_outlines_distinguish_dropdowns_from_ordinary_hover_and_keep_one_split_seam(int dpi, bool dark)
    {
        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat, dark);
        var surfaceBorder = Gray(dark ? 0x92 : 0xA6);
        var activeBorder = Gray(dark ? 0xB0 : 0x8A);
        using var painter = new RibbonOffice2024Renderer();
        using var bitmap = new Bitmap(206, 156);
        using var graphics = Graphics.FromImage(bitmap);
        using var button = new RibbonButtonItem();
        using var dropDown = new RibbonDropDownItem();
        using var toggle = new RibbonToggleItem { Checked = true };
        var bounds = new Rectangle(4, 4, 190, 140);
        var context = new RibbonPaintContext(graphics, bounds, theme, Control.DefaultFont, dpi, Hot: true);
        int center = bounds.Left + bounds.Width / 2;
        int top = bounds.Top + 1;

        painter.DrawItem(context, button, RibbonItemSize.Large, false);
        Assert.Equal(theme.Hover.Start.ToArgb(), bitmap.GetPixel(center, top).ToArgb());
        painter.DrawItem(context, dropDown, RibbonItemSize.Large, false);
        Assert.Equal(surfaceBorder.ToArgb(), bitmap.GetPixel(center, top).ToArgb());
        painter.DrawItem(context with { Pressed = true }, dropDown, RibbonItemSize.Large, false);
        Assert.Equal(activeBorder.ToArgb(), bitmap.GetPixel(center, top).ToArgb());
        painter.DrawItem(context, toggle, RibbonItemSize.Large, false);
        Assert.Equal(activeBorder.ToArgb(), bitmap.GetPixel(center, top).ToArgb());

        using var split = new RibbonSplitButtonItem { Layout = RibbonSplitButtonLayout.Horizontal };
        var (primary, arrow) = RibbonSplitLayout.Calculate(bounds, split, RibbonItemSize.Large, false, dpi);
        int middle = bounds.Top + bounds.Height / 2 - 15;
        foreach (bool arrowHot in new[] { false, true })
        {
            graphics.Clear(Color.Magenta);
            painter.DrawSplitItem(context with { Bounds = primary, Hot = !arrowHot }, context with { Bounds = arrow, Hot = arrowHot }, split, RibbonItemSize.Large, false);
            Assert.Equal(surfaceBorder.ToArgb(), bitmap.GetPixel(arrow.Left, middle).ToArgb());
            Assert.NotEqual(surfaceBorder.ToArgb(), bitmap.GetPixel(arrow.Left - 1, middle).ToArgb());
            Assert.NotEqual(surfaceBorder.ToArgb(), bitmap.GetPixel(arrow.Left + 1, middle).ToArgb());
        }
    }

    [Theory]
    [InlineData(96, false)] [InlineData(96, true)]
    [InlineData(120, false)] [InlineData(120, true)]
    [InlineData(144, false)] [InlineData(144, true)]
    [InlineData(192, false)] [InlineData(192, true)]
    public void Message_actions_use_flat_surface_and_pressed_outlines(int dpi, bool dark)
    {
        var flat = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat, dark);
        using var painter = new RibbonOffice2024Renderer();
        using var action = new RibbonButtonItem();
        using var image = new Bitmap(210, 64);
        using var graphics = Graphics.FromImage(image);
        var bounds = new Rectangle(4, 4, 200, 54);
        int x = bounds.Left + bounds.Width / 2, y = bounds.Top + bounds.Height / 2;
        var outline = dark ? bounds : Rectangle.Inflate(bounds, -1, -1);
        Point[] edges = [new(x, outline.Top), new(x, outline.Bottom - 1), new(outline.Left, y), new(outline.Right - 1, y)];
        var context = new RibbonPaintContext(graphics, bounds, flat, Control.DefaultFont, dpi);
        foreach (var (hot, pressed) in new[] { (false, false), (true, false), (true, true) })
        {
            graphics.Clear(Color.Magenta);
            painter.DrawMessageAction(context with { Hot = hot, Pressed = pressed }, action);
            int expected = Gray(pressed ? dark ? 0xB0 : 0x8A : dark ? 0x92 : 0xA6).ToArgb();
            Assert.All(edges, point => Assert.Equal(expected, image.GetPixel(point.X, point.Y).ToArgb()));
            Assert.Equal(Color.Magenta.ToArgb(), image.GetPixel(x, outline.Top - 1).ToArgb());
        }
        painter.DrawMessageAction(context, action);
        Assert.Equal((dark ? Gray(0x2B) : flat.Surface).ToArgb(), image.GetPixel(x, y).ToArgb());
        var standard = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Light, dark);
        graphics.Clear(Color.Magenta);
        painter.DrawMessageAction(context with { Theme = standard }, action);
        Assert.All(edges, point => Assert.Equal(standard.Border.ToArgb(), image.GetPixel(point.X, point.Y).ToArgb()));
    }

    [Theory]
    [InlineData(96, false)] [InlineData(96, true)]
    [InlineData(120, false)] [InlineData(120, true)]
    [InlineData(144, false)] [InlineData(144, true)]
    [InlineData(192, false)] [InlineData(192, true)]
    public void Header_utilities_use_the_flat_outline_only_while_pressed(int dpi, bool dark)
    {
        var flat = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat, dark);
        int border = Gray(dark ? 0xB0 : 0x8A).ToArgb();
        using var painter = new RibbonOffice2024Renderer();
        int S(int value) => RibbonLayoutEngine.Scale(value, dpi);

        foreach (bool modal in new[] { false, true })
        {
            using var bitmap = new Bitmap(S(modal ? 120 : 28), S(32));
            using var graphics = Graphics.FromImage(bitmap);
            var slot = new Rectangle(Point.Empty, bitmap.Size);
            var outline = Rectangle.Inflate(RibbonHeaderButtonLayout.PaintBounds(slot, flat, dpi, square: !modal), -1, -1);
            int x = outline.Left + outline.Width / 2, y = outline.Top + outline.Height / 2;
            Point[] edges = [new(x, outline.Top), new(x, outline.Bottom - 1), new(outline.Left, y), new(outline.Right - 1, y)];

            Paint(flat, hot: false, pressed: false);
            Assert.All(edges, edge => Assert.NotEqual(border, Pixel(edge)));
            Paint(flat, hot: true, pressed: false);
            Assert.All(edges, edge => Assert.Equal(flat.Hover.Start.ToArgb(), Pixel(edge)));
            Paint(flat, hot: true, pressed: true);
            Assert.All(edges, edge => Assert.Equal(border, Pixel(edge)));
            var corner = Pixel(outline.Location);
            Assert.NotEqual(border, corner);
            Assert.Equal(corner, Pixel(new(outline.Right - 1, outline.Top)));
            Assert.Equal(corner, Pixel(new(outline.Left, outline.Bottom - 1)));
            Assert.Equal(corner, Pixel(new(outline.Right - 1, outline.Bottom - 1)));
            Paint(RibbonThemes.Office2024Light, hot: true, pressed: true);
            Assert.All(edges, edge => Assert.NotEqual(border, Pixel(edge)));

            int Pixel(Point point) => bitmap.GetPixel(point.X, point.Y).ToArgb();
            void Paint(RibbonTheme theme, bool hot, bool pressed)
            {
                graphics.Clear(theme.Background);
                var context = new RibbonPaintContext(graphics, slot, theme, Control.DefaultFont, dpi, Hot: hot, Pressed: pressed);
                if (modal) painter.DrawModalClose(context, "Close Preview");
                else painter.DrawMinimizeButton(context, minimized: false);
            }
        }
    }

    [Theory]
    [InlineData(96, false)] [InlineData(96, true)]
    [InlineData(120, false)] [InlineData(120, true)]
    [InlineData(144, false)] [InlineData(144, true)]
    [InlineData(192, false)] [InlineData(192, true)]
    public void Shared_surfaces_distinguish_popup_body_and_backstage_ink_without_changing_panel_geometry(int dpi, bool dark)
    {
        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat, dark);
        var standard = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Light, dark);
        using var painter = new RibbonOffice2024Renderer();
        using var bitmap = new Bitmap(206, 156);
        using var graphics = Graphics.FromImage(bitmap);
        using var page = new RibbonBackstagePageItem();
        var bounds = new Rectangle(4, 4, 190, 140);
        var context = new RibbonPaintContext(graphics, bounds, theme, Control.DefaultFont, dpi);
        int center = bounds.Left + bounds.Width / 2;

        Assert.Equal(painter.GetBodyCornerRadius(standard, dpi), painter.GetBodyCornerRadius(theme, dpi));
        Assert.Equal(painter.GetPopupCornerRadius(standard, dpi), painter.GetPopupCornerRadius(theme, dpi));
        Assert.Equal(painter.GetPopupBorderWidth(standard, dpi), painter.GetPopupBorderWidth(theme, dpi));
        Assert.True(theme.BodyShadowColor.A < standard.BodyShadowColor.A);
        Assert.False(theme.PopupShadowEnabled);
        painter.DrawBody(context);
        Assert.Equal(Gray(dark ? 0x92 : 0xA6).ToArgb(), bitmap.GetPixel(center, bounds.Top).ToArgb());
        foreach (bool screenTip in new[] { false, true })
        {
            painter.DrawPopupFrame(context with { IsScreenTip = screenTip });
            Assert.Equal(Gray(dark ? 0x92 : 0x75).ToArgb(), bitmap.GetPixel(center, bounds.Top).ToArgb());
        }
        painter.DrawBackstageBackground(context, 70);
        var pageBorder = Gray(dark ? 0x55 : 0xA6).ToArgb();
        Assert.Equal(pageBorder, bitmap.GetPixel(bounds.Left + 70, 40).ToArgb());
        Assert.Equal(pageBorder, bitmap.GetPixel(center, bounds.Top).ToArgb());
        painter.DrawBackstageEntry(context with { Hot = true }, page, selected: false);
        Assert.Equal(theme.Hover.Start.ToArgb(), bitmap.GetPixel(center, bounds.Top + 1).ToArgb());
        painter.DrawBackstageEntry(context, page, selected: true);
        Assert.Equal(Gray(dark ? 0xB0 : 0x8A).ToArgb(), bitmap.GetPixel(center, bounds.Top + 1).ToArgb());
    }

    [Theory]
    [InlineData(RibbonLayoutMode.Classic)]
    [InlineData(RibbonLayoutMode.Simplified)]
    public void Switching_to_flat_preserves_the_header_body_gap_and_joined_quick_access_bounds(RibbonLayoutMode mode) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { Bounds = new(-16000, -16000, 1100, 650), StartPosition = FormStartPosition.Manual, ShowInTaskbar = false };
        using var ribbon = new RibbonControl { LayoutMode = mode, AnimationLevel = RibbonAnimationLevel.None, QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon };
        using var command = new RibbonButtonItem { Text = "Open", SimplifiedPlacement = RibbonSimplifiedPlacement.Inline };
        using var group = new RibbonGroup { Text = "Editing" };
        using var tab = new RibbonTab { Text = "Home" };
        group.Items.Add(command);
        tab.Groups.Add(group);
        ribbon.Tabs.Add(tab);
        ribbon.QuickAccessItems.Add(new RibbonQuickAccessReference { Source = command });
        form.Controls.Add(ribbon);
        form.Ribbon = ribbon;
        form.Show();
        Application.DoEvents();

        var standard = ribbon.Snapshot;
        int standardHeight = ribbon.Height;
        Assert.False(standard.BodyBounds.IsEmpty);
        Assert.False(standard.QuickAccessBounds.IsEmpty);
        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Flat;
        var flat = ribbon.Snapshot;
        Assert.Equal(standard.TabViewport, flat.TabViewport);
        Assert.Equal(standard.BodyBounds, flat.BodyBounds);
        Assert.Equal(standard.QuickAccessBounds, flat.QuickAccessBounds);
        Assert.Equal(standardHeight, ribbon.Height);

        ribbon.DarkMode = true;
        Assert.Equal(RibbonBuiltInTheme.Office2024Flat, ribbon.BuiltInTheme);
        Assert.Same(RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat, darkMode: true), ribbon.Theme);
        Assert.Equal(flat.TabViewport, ribbon.Snapshot.TabViewport);
        Assert.Equal(flat.BodyBounds, ribbon.Snapshot.BodyBounds);
        Assert.Equal(flat.QuickAccessBounds, ribbon.Snapshot.QuickAccessBounds);
        Assert.Equal(standardHeight, ribbon.Height);
        ribbon.DarkMode = false;
        Assert.Same(RibbonThemes.Office2024Flat, ribbon.Theme);

        foreach (int dpi in new[] { 96, 120, 144, 192 })
            Assert.Equal(RibbonThemes.Office2024Light.BodyMargin, new RibbonFrameMetrics(ribbon.Theme).LayoutMargin(ribbon.Painter, dpi));
    });

    private static Color Gray(int value) => Color.FromArgb(value, value, value);
}
