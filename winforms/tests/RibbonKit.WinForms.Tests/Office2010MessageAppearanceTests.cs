using System.Drawing.Imaging;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class Office2010MessageAppearanceTests
{
    [Theory]
    [InlineData(96)]
    [InlineData(120)]
    [InlineData(144)]
    [InlineData(192)]
    public void Stacked_rows_repeat_the_gold_gradient_with_full_width_horizontal_rules(int dpi)
    {
        int S(int logical) => RibbonLayoutEngine.Scale(logical, dpi);
        var theme = RibbonThemes.Office2010Blue;
        var fill = theme.MessageBackground;
        Assert.Equal(0xFFFFE4, fill.Start.ToArgb() & 0xFFFFFF);
        Assert.Equal(0xFFF7D2, fill.End.ToArgb() & 0xFFFFFF);
        Assert.Equal(new[] { (.38, 0xFFF8D0), (.72, 0xFFF0B5) },
            fill.IntermediateStops!.Select(stop => (stop.Offset, stop.Color.ToArgb() & 0xFFFFFF)));

        int height = S(34);
        var frame = new Rectangle(4, 4, S(180), height * 3);
        using var bitmap = new Bitmap(frame.Right + 4, frame.Bottom + 4);
        using var graphics = Graphics.FromImage(bitmap);
        using var painter = new RibbonOffice2024Renderer();
        using var message = new RibbonMessage();
        foreach (bool connected in new[] { false, true })
        {
            graphics.Clear(Color.Magenta);
            var context = new RibbonPaintContext(graphics, frame, theme, Control.DefaultFont, dpi) { IsTopEdgeConnected = connected };
            painter.DrawMessageBar(context);
            for (int i = 0; i < 3; i++)
            {
                var row = new Rectangle(frame.Left, frame.Top + i * height, frame.Width, height);
                painter.DrawMessage(context with { Bounds = row, BackgroundBounds = frame }, message,
                    Rectangle.Empty, Rectangle.Empty, Rectangle.Empty, i == 0);
                var rule = i == 0 && connected ? fill.Start : Color.FromArgb(0xD9, 0xB4, 0x51);
                Assert.Equal(rule.ToArgb(), bitmap.GetPixel(frame.Left, row.Top).ToArgb());
                Assert.Equal(rule.ToArgb(), bitmap.GetPixel(frame.Right - 1, row.Top).ToArgb());
                for (int y = 1; y < height - 1; y++)
                {
                    int expected = RibbonFillColors.At(fill, y / (height - 1d)).ToArgb();
                    Assert.Equal(expected, bitmap.GetPixel(frame.Left, row.Top + y).ToArgb());
                    Assert.Equal(expected, bitmap.GetPixel(frame.Right - 1, row.Top + y).ToArgb());
                }
            }
            Assert.Equal(theme.MessageBorder.ToArgb(), bitmap.GetPixel(frame.Right - 1, frame.Bottom - 1).ToArgb());
            Assert.Equal(Color.Magenta.ToArgb(), bitmap.GetPixel(frame.Right, frame.Bottom - 1).ToArgb());
        }
    }

    [Theory]
    [InlineData(96)]
    [InlineData(120)]
    [InlineData(144)]
    [InlineData(192)]
    public void Enabled_action_matches_the_menu_footer_and_disabled_gradient_shows_the_row_color(int dpi)
    {
        int S(int logical) => RibbonLayoutEngine.Scale(logical, dpi);
        var theme = RibbonThemes.Office2010Blue;
        var rowColor = Color.FromArgb(0xFF, 0xF0, 0xB5);
        var outline = Color.FromArgb(0x8D, 0xA5, 0xC4);
        var bounds = new Rectangle(4, 4, S(100), S(26));
        using var image = new Bitmap(bounds.Right + 4, bounds.Bottom + 4);
        using var graphics = Graphics.FromImage(image);
        using var footer = new Bitmap(image.Width, image.Height);
        using var footerGraphics = Graphics.FromImage(footer);
        using var painter = new RibbonOffice2024Renderer();
        using var action = new RibbonButtonItem();
        int centerX = bounds.Left + bounds.Width / 2;
        foreach (int state in new[] { 0, 1, 2, 3 })
        {
            bool enabled = state != 3;
            action.Enabled = enabled;
            graphics.Clear(rowColor);
            var context = new RibbonPaintContext(graphics, bounds, theme, Control.DefaultFont, dpi,
                Hot: state is 1 or 3, Pressed: state == 2, Focused: !enabled);
            painter.DrawMessageAction(context, action);
            if (enabled)
            {
                footerGraphics.Clear(rowColor);
                RibbonApplicationMenuChromeRenderer.DrawItemState(painter,
                    context with { Graphics = footerGraphics, Bounds = Rectangle.Inflate(bounds, 1, 1) }, footer: true, marked: false, open: false);
                for (int y = bounds.Top; y < bounds.Bottom; y++)
                    Assert.Equal(footer.GetPixel(centerX, y), image.GetPixel(centerX, y));
            }
            else
            {
                var fill = theme.ApplicationMenuAppearance!.FooterBackground!.Value;
                Match(Blend(outline), image.GetPixel(centerX, bounds.Top));
                foreach (int offset in new[] { S(5), S(20) })
                    Match(Blend(RibbonFillColors.At(fill, offset / (bounds.Height - 1d))), image.GetPixel(centerX, bounds.Top + offset));
            }

            graphics.Clear(rowColor);
            painter.DrawMessageClose(context, enabled);
            var closeBorder = state is 1 or 2 ? Color.FromArgb(0xA6, 0x79, 0x24) : rowColor;
            Assert.Equal(closeBorder.ToArgb(), image.GetPixel(centerX, bounds.Top).ToArgb());
        }

        Color Blend(Color paint)
        {
            int Channel(int under, int over) => (int)Math.Round(under * .55 + over * .45);
            return Color.FromArgb(Channel(rowColor.R, paint.R), Channel(rowColor.G, paint.G), Channel(rowColor.B, paint.B));
        }
        static void Match(Color expected, Color actual)
        {
            Assert.InRange(Math.Abs(expected.R - actual.R), 0, 1);
            Assert.InRange(Math.Abs(expected.G - actual.G), 0, 1);
            Assert.InRange(Math.Abs(expected.B - actual.B), 0, 1);
        }
    }

    [Fact]
    public void Arriving_row_separator_reaches_both_edges_during_motion() => FoundationTests.Sta(() =>
    {
        using var host = new Form { ClientSize = new(850, 500), ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000) };
        using var ribbon = new RibbonControl { Theme = RibbonThemes.Office2010Blue, AnimationLevel = RibbonAnimationLevel.None };
        ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        host.Controls.Add(ribbon);
        host.Show();
        using var first = new RibbonMessage { Title = "PROTECTED VIEW" };
        using var second = new RibbonMessage { Title = "SECURITY NOTICE" };
        ribbon.MessageBar.Items.Add(first);
        using var before = new RibbonMotionScene(ribbon);
        ribbon.MessageBar.Items.Add(second);
        using var after = new RibbonMotionScene(ribbon);
        var canvas = Rectangle.Union(before.Bounds, after.Bounds);
        using var image = new Bitmap(canvas.Width, canvas.Height);
        using var graphics = Graphics.FromImage(image);
        using var alpha = new ImageAttributes();
        int seam = after.MessageRows[second].Bounds.Top;
        foreach (double progress in new[] { .25, .5, .75 })
        {
            RibbonMotionScene.Render(graphics, canvas, ribbon, before, after, progress, alpha);
            Assert.Equal(ribbon.Theme.MessageBorder.ToArgb(), image.GetPixel(after.Messages.Left, seam).ToArgb());
            Assert.Equal(ribbon.Theme.MessageBorder.ToArgb(), image.GetPixel(after.Messages.Right - 1, seam).ToArgb());
        }
    });
}
