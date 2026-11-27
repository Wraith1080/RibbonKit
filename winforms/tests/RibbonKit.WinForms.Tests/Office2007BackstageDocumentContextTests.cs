using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class Office2007BackstageDocumentContextTests
{
    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Document_slots_scale_beside_the_orb_and_status_yields_at_narrow_widths(int dpi)
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
        var theme = RibbonThemes.Office2007Blue;
        using var painter = new HeaderProbe();
        using var file = new RibbonDropDownItem { Text = "File commands" };
        using var font = new Font("Segoe UI", S(12), GraphicsUnit.Pixel);
        using var image = new Bitmap(S(640), S(80));
        using var graphics = Graphics.FromImage(image);
        foreach (var density in new[] { RibbonDensity.Compact, RibbonDensity.Touch })
        {
            var presentation = RibbonPresentationResolver.Backstage(theme);
            var compact = presentation.ResolveMetrics(theme, density);
            var contextual = presentation.ResolveMetrics(theme, density, hasDocumentContext: true);
            Assert.Equal(density == RibbonDensity.Touch ? 44 : 36, compact.WorkspaceHeaderHeight);
            Assert.Equal(48, contextual.WorkspaceHeaderHeight);
            var orb = new Rectangle(S(6), -S(18), S(46), S(46));
            var canvas = new Rectangle(0, 0, image.Width, S(48));
            var c = new RibbonPaintContext(graphics, canvas, theme, font, dpi)
            {
                BackgroundBounds = canvas, Density = density, BackstageDocumentName = "Quarterly report & appendices",
                BackstageDocumentStatus = "Unsaved changes"
            };
            painter.DrawBackstageHeader(c, file, orb);
            Assert.Equal(2, painter.Text.Count);
            var status = painter.Text.Single(call => call.Text == c.BackstageDocumentStatus);
            var name = painter.Text.Single(call => call.Text == c.BackstageDocumentName);
            Assert.Equal(orb.Right + S(8), name.Bounds.Left);
            Assert.Equal(canvas.Right - S(16), status.Bounds.Right);
            Assert.Equal(S(12), status.Bounds.Left - name.Bounds.Right);
            Assert.True(name.Bold && !status.Bold);
            Assert.True(status.Flags.HasFlag(TextFormatFlags.Right));
            Assert.True(name.Flags.HasFlag(TextFormatFlags.EndEllipsis) && name.Flags.HasFlag(TextFormatFlags.NoPrefix));

            painter.Text.Clear();
            var narrow = canvas with { Width = orb.Right + S(95) };
            painter.DrawBackstageHeader(c with { Bounds = narrow, BackgroundBounds = narrow }, file, orb);
            Assert.Equal(c.BackstageDocumentName, Assert.Single(painter.Text).Text);

            painter.Text.Clear();
            painter.DrawBackstageHeader(c with { BackstageDocumentName = null, BackstageDocumentStatus = " " }, file, orb);
            var fallback = Assert.Single(painter.Text);
            Assert.Equal(file.Text, fallback.Text);
            Assert.Equal(orb.Right + S(8), fallback.Bounds.Left);
            Assert.False(fallback.Flags.HasFlag(TextFormatFlags.Right));
            painter.Text.Clear();
        }
    }

    [Fact]
    public void Live_document_updates_keep_the_native_page_and_joined_caption_and_return_tip() => FoundationTests.Sta(() =>
    {
        using var host = new RibbonForm { StartPosition = FormStartPosition.Manual, Bounds = new(-16000, -16000, 950, 670), ShowInTaskbar = false };
        var theme = RibbonThemes.Office2007Blue;
        using var ribbon = new RibbonControl
        {
            Theme = theme with { TitleBarBackgroundFill = theme.IdentityAccent!.CreateCaptionFill(theme.Accent) },
            AnimationLevel = RibbonAnimationLevel.None, FileMenuMode = RibbonFileMenuMode.Backstage
        };
        using var painter = new HeaderProbe();
        ribbon.Renderer = painter;
        ribbon.FileMenu.Visible = true;
        ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        using var page = new Panel();
        using var field = new TextBox { Text = "Native", Bounds = new(10, 10, 120, 25) };
        page.Controls.Add(field);
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        host.Controls.Add(ribbon);
        host.Ribbon = ribbon;
        host.Show();
        Application.DoEvents();
        ribbon.IsBackstageOpen = true;

        var surface = ribbon.BackstageSurface!;
        int compact = surface.HeaderBounds.Height;
        var handle = field.Handle;
        var parent = page.Parent;
        int validations = 0;
        field.Validating += (_, _) => validations++;
        ribbon.Backstage.DocumentName = "Quarterly report";
        ribbon.Backstage.DocumentStatus = "Read-only";
        Assert.True(surface.HeaderBounds.Height > compact);
        Assert.True(ribbon.TryGetBackstageHeaderJoin(false, out _, out var canvas));
        Assert.Equal(host.CaptionHeight + surface.HeaderBounds.Height, canvas.Height);
        Assert.Equal("Quarterly report" + Environment.NewLine + "Read-only", surface.AccessibilityObject.Description);
        var pane = surface.PageArea.Bounds;
        ribbon.Backstage.DocumentStatus = "Unsaved changes";
        Assert.Equal(pane, surface.PageArea.Bounds);
        Assert.Equal(handle, field.Handle);
        Assert.Same(parent, page.Parent);
        Assert.Equal("Native", field.Text);
        Assert.Equal(0, validations);

        var orb = ribbon.RectangleToScreen(ribbon.ApplicationButtonBounds);
        int x = orb.Left + orb.Width / 2;
        var tip = ribbon.ScreenTips.FindTarget(new(x, orb.Bottom - 4));
        Assert.Same(surface, tip?.Surface);
        Assert.Same(ribbon.FileMenu, tip?.Item);
        Assert.Same(ribbon, ribbon.ScreenTips.FindTarget(new(x, orb.Top + 4))?.Surface);
        Assert.Null(ribbon.ScreenTips.FindTarget(new(orb.Right + 30, orb.Bottom - 4)));
        surface.ToggleKeyTips();
        Assert.Null(ribbon.ScreenTips.FindTarget(new(x, orb.Bottom - 4)));
        surface.HideKeyTips();

        ribbon.Backstage.DocumentName = "";
        ribbon.Backstage.DocumentStatus = " ";
        Assert.Equal(compact, surface.HeaderBounds.Height);
        Assert.Null(surface.AccessibilityObject.Description);
        Assert.True(ribbon.IsBackstageOpen);
    });

    private sealed class HeaderProbe : RibbonOffice2024Renderer
    {
        internal List<(string Text, Rectangle Bounds, bool Bold, TextFormatFlags Flags)> Text { get; } = [];
        public override void DrawText(RibbonPaintContext context, string text, Color color, TextFormatFlags flags) =>
            Text.Add((text, context.Bounds, context.Font.Bold, flags));
    }
}
