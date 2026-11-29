using System.Drawing.Imaging;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class QuickAccessIconAppearanceTests
{
    [Theory]
    [InlineData(RibbonQuickAccessIconAppearance.Original, 0xCB3842)]
    [InlineData(RibbonQuickAccessIconAppearance.ForegroundTint, 0x48D6C9)]
    [InlineData(RibbonQuickAccessIconAppearance.WhiteOverlay, 0xFFFFFF)]
    [InlineData(RibbonQuickAccessIconAppearance.ColorWithGlow, 0xCB3842)]
    public void Effects_preserve_icon_coverage_and_glow_stays_behind_the_icon(RibbonQuickAccessIconAppearance mode, int rgb) => FoundationTests.Sta(() =>
    {
        using var renderer = new RibbonOffice2024Renderer();
        using var image = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(image);
        using var ribbon = new RibbonControl();
        var button = new RibbonButtonItem { Icon = new FixedColorIcon() };
        ribbon.QuickAccessItems.Add(button);
        var theme = RibbonThemes.Office2024Light with { Foreground = Color.FromArgb(72, 214, 201) };
        renderer.DrawQuickAccessItem(new(g, new Rectangle(0, 0, 32, 32), theme, SystemFonts.DefaultFont, 96)
        { QuickAccessIconAppearance = mode, QuickAccessIconBackground = Color.Navy }, button, false);

        Assert.Equal(unchecked((int)0xFF000000) | rgb, image.GetPixel(16, 16).ToArgb());
        var adjacent = image.GetPixel(11, 16);
        if (mode == RibbonQuickAccessIconAppearance.ColorWithGlow)
        {
            Assert.InRange(adjacent.A, 1, 254);
            Assert.Equal(0xFFFFFF, adjacent.ToArgb() & 0xFFFFFF);
        }
        else Assert.Equal(0, adjacent.A);
    });

    [Theory]
    [InlineData(96)]
    [InlineData(144)]
    public void Adaptive_svg_checks_underlying_layers_and_opens_cutouts(int dpi) => FoundationTests.Sta(() =>
    {
        const string artwork = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 16 16'><g transform='translate(1 1)'><rect width='14' height='14' fill='#333333'/><rect x='5' y='5' width='4' height='4' fill='#eeeeee'/><rect x='1' y='1' width='2' height='2' fill='#0055ff'/></g></svg>";
        using var renderer = new RibbonOffice2024Renderer();
        using var ribbon = new RibbonControl();
        var button = new RibbonButtonItem { Icon = new RibbonSvgIcon(artwork) };
        ribbon.QuickAccessItems.Add(button);
        int side = RibbonLayoutEngine.Scale(32, dpi);
        using var image = new Bitmap(side, side, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(image);
        var context = new RibbonPaintContext(graphics, new Rectangle(0, 0, side, side), RibbonThemes.Office2024Light, SystemFonts.DefaultFont, dpi)
        { QuickAccessIconAppearance = RibbonQuickAccessIconAppearance.AdaptiveColor, QuickAccessIconBackground = Color.FromArgb(29, 38, 49) };
        renderer.DrawQuickAccessItem(context, button, false);
        Color Pixel(int x, int y) => image.GetPixel(RibbonLayoutEngine.Scale(x, dpi), RibbonLayoutEngine.Scale(y, dpi));
        Assert.Equal(Color.White.ToArgb(), Pixel(11, 15).ToArgb());
        var cutout = Pixel(16, 16);
        Assert.InRange(cutout.A, 62, 65);
        // GDI+ rounds the color channels when compositing the quarter-alpha pixel.
        Assert.InRange(cutout.R, 237, 239);
        Assert.Equal(cutout.R, cutout.G);
        Assert.Equal(cutout.R, cutout.B);
        var accent = Pixel(10, 10);
        Assert.Equal(255, accent.A);
        Assert.True(accent.B > accent.R);

        graphics.Clear(Color.Transparent);
        renderer.DrawQuickAccessItem(context with { QuickAccessIconAppearance = RibbonQuickAccessIconAppearance.Original }, button, false);
        Assert.Equal(Color.FromArgb(51, 51, 51).ToArgb(), Pixel(11, 15).ToArgb());
        Assert.Equal(Color.FromArgb(238, 238, 238).ToArgb(), Pixel(16, 16).ToArgb());
    });

    [Fact]
    public void Adaptive_svg_keeps_unsupported_paints_and_source_icons_intact() => FoundationTests.Sta(() =>
    {
        const string artwork = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 16 16'><defs><linearGradient id='ink'><stop offset='0' stop-color='#333'/><stop offset='1' stop-color='#555'/></linearGradient></defs><rect width='16' height='16' fill='url(#ink)'/></svg>";
        using var ribbon = new RibbonControl();
        var icon = new RibbonSvgIcon(artwork);
        var button = new RibbonButtonItem { Icon = icon };
        ribbon.QuickAccessItems.Add(button);
        using var renderer = new RibbonOffice2024Renderer();
        using var image = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(image);
        var context = new RibbonPaintContext(graphics, new Rectangle(0, 0, 32, 32), RibbonThemes.Office2024Light, SystemFonts.DefaultFont, 96)
        { QuickAccessIconBackground = Color.Black };
        renderer.DrawQuickAccessItem(context, button, false);
        int[] original = QuickAccessIconEffects.ReadPixels(image);
        graphics.Clear(Color.Transparent);
        renderer.DrawQuickAccessItem(context with { QuickAccessIconAppearance = RibbonQuickAccessIconAppearance.AdaptiveColor }, button, false);
        Assert.Equal(original, QuickAccessIconEffects.ReadPixels(image));
        Assert.Same(icon, button.Icon);
    });

    [Theory]
    [InlineData(RibbonQuickAccessPosition.TitleBar, true, true)]
    [InlineData(RibbonQuickAccessPosition.TitleBar, false, false)]
    [InlineData(RibbonQuickAccessPosition.TabRow, true, true)]
    [InlineData(RibbonQuickAccessPosition.BelowRibbon, true, false)]
    public void Motion_capture_uses_the_same_colored_placement_policy(RibbonQuickAccessPosition position, bool colored, bool recolored) => FoundationTests.Sta(() =>
    {
        if (SystemInformation.HighContrast) return;
        using var form = new RibbonForm { ClientSize = new(560, 360), StartPosition = FormStartPosition.Manual, Location = new Point(-16000, -16000), ShowInTaskbar = false };
        using var ribbon = new RibbonControl { QuickAccessPosition = position, Theme = RibbonThemes.Office2024Light with { ExtendTitleBarColorToHeader = true } };
        var button = new RibbonButtonItem { Text = "Command", Icon = new FixedColorIcon() };
        ribbon.QuickAccessItems.Add(button);
        ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        form.Controls.Add(ribbon);
        form.Ribbon = ribbon;
        if (colored) form.TitleBarColor = Color.Navy;
        form.Show();
        Application.DoEvents();
        Assert.Equal(position, ribbon.EffectiveQuickAccessPosition);
        ribbon.QuickAccessIconAppearance = RibbonQuickAccessIconAppearance.WhiteOverlay;
        var slot = ribbon.Snapshot.Targets.Single(t => ReferenceEquals(t.Element, button));
        using var capture = ribbon.CaptureQuickAccessMotion(slot.VisibleBounds);
        var center = capture.GetPixel(capture.Width / 2, capture.Height / 2);
        Assert.Equal(recolored ? Color.White.ToArgb() : FixedColorIcon.Ink.ToArgb(), center.ToArgb());
    });

    private sealed class FixedColorIcon : IRibbonIcon
    {
        internal static readonly Color Ink = Color.FromArgb(203, 56, 66);

        public void Draw(Graphics graphics, Rectangle bounds, RibbonIconContext context)
        {
            using var brush = new SolidBrush(Ink);
            int inset = bounds.Width / 4;
            graphics.FillRectangle(brush, Rectangle.Inflate(bounds, -inset, -inset));
        }
    }
}
