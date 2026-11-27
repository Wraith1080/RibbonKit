using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class Office2007BackstageFrameRimTests
{
    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Outer_blue_and_inner_white_share_corner_coverage(int dpi) => FoundationTests.Sta(() =>
    {
        var preset = RibbonThemes.Office2007Blue;
        var appearance = preset.BackstageAppearance!;
        using var background = new Bitmap(360, 280);
        using var graphics = Graphics.FromImage(background);
        foreach (bool office in new[] { false, true })
        {
            using RibbonRenderer painter = office ? new RibbonOffice2024Renderer() : new RibbonRenderer();
            foreach (var (radius, outerWidth, innerWidth, outerInk, innerInk) in new[]
            {
                (3, (int?)null, (int?)null, Color.Blue, Color.White),
                (8, (int?)2, (int?)1, Color.FromArgb(192, Color.Blue), Color.FromArgb(160, Color.White)),
                (8, (int?)0, (int?)2, Color.Blue, Color.White),
                (8, (int?)2, (int?)0, Color.Blue, Color.White)
            })
            {
                var theme = preset with
                {
                    BackstageNavigationBackgroundFill = new(Color.Black), Surface = Color.Black,
                    BackstageAppearance = appearance with { Workspace = appearance.Workspace! with
                    {
                        CornerRadius = radius, BorderWidth = outerWidth, InnerBorderWidth = innerWidth,
                        BorderColor = outerInk, InnerBorderColor = innerInk
                    } }
                };
                var bounds = new Rectangle(7, 11, 340, 255);
                var metrics = RibbonPresentationResolver.Backstage(theme).ResolveMetrics(theme, RibbonDensity.Compact);
                var frame = RibbonBackstageWorkspaceGeometry.Measure(bounds, dpi, metrics);
                graphics.Clear(Color.Black);
                painter.DrawBackstageBackground(new(graphics, bounds, theme, Control.DefaultFont, dpi), bounds.Width / 2);

                int corner = Math.Max(frame.Radius, frame.Border + frame.InnerBorder) + 1;
                for (int y = 0; y < corner; y++)
                    for (int x = 0; x < corner; x++)
                    {
                        var topLeft = background.GetPixel(frame.Frame.Left + x, frame.Frame.Top + y);
                        Assert.Equal(topLeft, background.GetPixel(frame.Frame.Right - 1 - x, frame.Frame.Top + y));
                        Assert.Equal(topLeft, background.GetPixel(frame.Frame.Left + x, frame.Frame.Bottom - 1 - y));
                        Assert.Equal(topLeft, background.GetPixel(frame.Frame.Right - 1 - x, frame.Frame.Bottom - 1 - y));

                        // Sample the geometric bands independently. Each point
                        // belongs to exactly one ink or the black backing.
                        var expected = SampleCorner(x, y, frame, outerInk, innerInk);
                        Assert.True(Math.Abs(expected.R - topLeft.R) <= 1 && Math.Abs(expected.G - topLeft.G) <= 1 && Math.Abs(expected.B - topLeft.B) <= 1,
                            $"DPI {dpi}, radius {radius}, pixel ({x}, {y}): expected {expected}, actual {topLeft}");
                    }
                if (outerWidth is null && innerWidth is null)
                {
                    int divider = bounds.Left + bounds.Width / 2 - 1;
                    Assert.Equal(outerInk.ToArgb(), background.GetPixel(divider, frame.Interior.Top).ToArgb());
                    Assert.Equal(outerInk.ToArgb(), background.GetPixel(divider, frame.Interior.Bottom - 1).ToArgb());
                    Assert.Equal(innerInk.ToArgb(), background.GetPixel(divider, frame.Interior.Top - 1).ToArgb());
                    Assert.Equal(innerInk.ToArgb(), background.GetPixel(divider, frame.Interior.Bottom).ToArgb());
                }
                using var original = (Bitmap)background.Clone();
                var clip = new Rectangle(frame.Frame.Right - corner, frame.Frame.Bottom - corner, corner - 1, corner);
                using var previous = graphics.Clip;
                graphics.SetClip(clip);
                graphics.FillRectangle(Brushes.Magenta, clip);
                painter.DrawBackstageBackground(new(graphics, bounds, theme, Control.DefaultFont, dpi), bounds.Width / 2);
                Assert.Equal(clip, Rectangle.Round(graphics.ClipBounds));
                graphics.Clip = previous;
                for (int y = clip.Top; y < clip.Bottom; y++)
                    for (int x = clip.Left; x <= clip.Right; x++)
                        Assert.Equal(original.GetPixel(x, y), background.GetPixel(x, y));
            }
        }
    });

    private static Color SampleCorner(int x, int y, RibbonBackstageWorkspaceGeometry frame, Color outerInk, Color innerInk)
    {
        double r = 0, g = 0, b = 0;
        for (int sy = 0; sy < 4; sy++)
            for (int sx = 0; sx < 4; sx++)
            {
                double px = x + (sx + .5) / 4, py = y + (sy + .5) / 4;
                if (!Inside(px, py, 0, frame.Radius)) continue;
                var ink = !Inside(px, py, frame.Border, frame.Radius) ? outerInk
                    : !Inside(px, py, frame.Border + frame.InnerBorder, frame.Radius) ? innerInk : Color.Black;
                double weight = ink.A / (255d * 16);
                r += ink.R * weight;
                g += ink.G * weight;
                b += ink.B * weight;
            }
        return Color.FromArgb((int)Math.Round(r), (int)Math.Round(g), (int)Math.Round(b));
    }

    private static bool Inside(double x, double y, int inset, int outerRadius)
    {
        if (x < inset || y < inset) return false;
        double dx = Math.Max(0, outerRadius - x), dy = Math.Max(0, outerRadius - y);
        int radius = Math.Max(0, outerRadius - inset);
        return dx * dx + dy * dy <= radius * radius || inset >= outerRadius;
    }
}
