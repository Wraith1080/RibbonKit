using System.Drawing.Imaging;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class LunaBlueApplicationMenuTests
{
    private sealed class Painter : RibbonOffice2024Renderer
    {
        internal readonly List<(string Text, Rectangle Bounds, TextFormatFlags Flags)> Titles = [];
        public override void DrawText(RibbonPaintContext context, string text, Color color, TextFormatFlags flags)
        {
            if (context.IsApplicationMenu && color == Color.White && context.ApplicationMenuPart == RibbonApplicationMenuPart.None)
                Titles.Add((text, context.Bounds, flags));
            base.DrawText(context, text, color, flags);
        }
    }

    private static RibbonControl CreateRibbon()
    {
        var bar = new RibbonControl { BuiltInTheme = RibbonBuiltInTheme.WindowsXpLunaBlue, AnimationLevel = RibbonAnimationLevel.None };
        bar.FileMenu.Visible = true;
        bar.Tabs.Add(new RibbonTab { Text = "Home" });
        bar.ApplicationMenu.DefaultPane.DropDownHeader = "Recent Documents";
        bar.ApplicationMenu.DefaultPane.Items.Add(new RibbonButtonItem { Text = "Quarterly report" });
        return bar;
    }

    private static void Save(Bitmap image, string name)
    {
        if (Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_MENU_CAPTURE") is not { Length: > 0 } path) return;
        Directory.CreateDirectory(path);
        image.Save(Path.Combine(path, name + ".png"), ImageFormat.Png);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Title_and_badge_use_only_the_measured_banner_and_allow_missing_identity(bool rtl) => FoundationTests.Sta(() =>
    {
        using var form = new Form { Icon = SystemIcons.Information, Text = string.Concat(Enumerable.Repeat("Budget & forecasts — ", 18)) };
        using var painter = new Painter();
        using var bar = CreateRibbon();
        bar.Renderer = painter;
        bar.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        form.Controls.Add(bar);
        for (int i = 0; i < 9; i++) bar.FileMenu.Items.Add(new RibbonButtonItem { Text = $"Command {i}" });
        bar.ApplicationMenu.FooterItems.Add(new RibbonButtonItem { Text = "Options" });
        int S(int n) => RibbonLayoutEngine.Scale(n, bar.DeviceDpi);
        using var surface = new RibbonPopupSurface(bar, bar.FileMenu, new(1200, 1200));
        var layout = surface.ApplicationLayout!;
        Assert.Equal(S(52), layout.Banner.Height);
        Assert.Equal(layout.Frame.Width - 2, layout.Banner.Width);
        Assert.Equal(layout.Frame.Top, layout.Banner.Bottom);
        Assert.Equal(S(174), layout.Navigation.Width);
        Assert.Equal(S(284), layout.Frame.Width - layout.Navigation.Width - 3);
        Assert.Equal(S(42), layout.Footer.Height);
        Assert.Equal(layout.NavigationExtent, layout.Navigation.Height);
        Assert.Empty(surface.Controls.OfType<VScrollBar>());
        Assert.All(surface.Targets, t => Assert.False(t.VisibleBounds.IntersectsWith(layout.Banner)));
        var withIcon = Render("long", form.Text);
        Assert.True(withIcon.Width < TextRenderer.MeasureText(form.Text, bar.Font).Width);
        form.ShowIcon = false;
        var noIcon = Render("no-icon", form.Text);
        Assert.Equal(S(40) + S(8), noIcon.Width - withIcon.Width);
        Assert.Equal(rtl ? noIcon.Left : noIcon.Right, rtl ? withIcon.Left : withIcon.Right);
        form.Text = "";
        Assert.Equal(noIcon, Render("fallback", RibbonLocalization.GetString("File")));
        Assert.Equal(layout.Size, RibbonApplicationMenuLayout.Build(bar, bar.ApplicationMenu.DefaultPane, new(1200, 1200)).Size);

        Rectangle Render(string name, string title)
        {
            painter.Titles.Clear();
            using var image = new Bitmap(surface.Width, surface.Height);
            surface.DrawToBitmap(image, surface.ClientRectangle);
            Save(image, $"identity-{name}-{(rtl ? "rtl" : "ltr")}");
            var text = painter.Titles.Last();
            Assert.Equal(title, text.Text);
            Assert.True(layout.Banner.Contains(text.Bounds));
            Assert.True(text.Flags.HasFlag(TextFormatFlags.EndEllipsis));
            Assert.Equal(Color.FromArgb(211, 229, 250), image.GetPixel(layout.Header.Right - 2, layout.Header.Top + 1));
            return text.Bounds;
        }
    });

    [Theory]
    [InlineData(false, RibbonDensity.Compact)]
    [InlineData(true, RibbonDensity.Touch)]
    public void Constrained_menu_preserves_three_scroll_positions_and_split_targets(bool rtl, RibbonDensity density) => FoundationTests.Sta(() =>
    {
        using var bar = CreateRibbon();
        bar.Density = density;
        bar.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        using var font = new Font("Segoe UI", 15);
        bar.Font = font;
        for (int i = 0; i < 22; i++)
        {
            bar.FileMenu.Items.Add(new RibbonSplitButtonItem { Text = "Save a copy " + i });
            bar.ApplicationMenu.DefaultPane.Items.Add(new RibbonButtonItem { Text = "Document " + i });
            if (i < 9) bar.ApplicationMenu.FooterItems.Add(new RibbonButtonItem { Text = "Footer " + i });
        }
        using var surface = new RibbonPopupSurface(bar, bar.FileMenu, new(360, 305));
        var menu = surface.ApplicationLayout!;
        Assert.True(menu.Size.Width <= 360 && menu.Size.Height <= 305);
        Assert.True(menu.Header.Top >= menu.Banner.Bottom && menu.Header.Bottom <= menu.Pane.Top);
        Assert.True(menu.Pane.Bottom <= menu.Footer.Top && menu.Navigation.Bottom <= menu.Footer.Top);
        Assert.Equal(3, surface.Controls.OfType<VScrollBar>().Count());
        var split = bar.FileMenu.Items[0];
        var primary = surface.Targets.Single(t => t.Element == split && !t.DropDownPart);
        var arrow = surface.Targets.Single(t => t.Element == split && t.DropDownPart);
        Assert.Equal(rtl, arrow.Bounds.Left < primary.Bounds.Left);
        Assert.Equal(menu.Navigation.Width, primary.Bounds.Width + arrow.Bounds.Width);
        Assert.Equal(RibbonApplicationMenuMetrics.ArrowWidth(bar.DeviceDpi, density, bar.Theme), arrow.Bounds.Width);
        Assert.Equal(0, Rectangle.Intersect(primary.Bounds, arrow.Bounds).Width);
        surface.FocusElement(bar.FileMenu.Items[^1]);
        surface.FocusElement(bar.ApplicationMenu.DefaultPane.Items[^1]);
        surface.FocusElement(bar.ApplicationMenu.FooterItems[^1]);
        Assert.All(surface.Controls.OfType<VScrollBar>(), scroll =>
        {
            Assert.True(scroll.Value > 0);
            Assert.True(surface.ClientRectangle.Contains(scroll.Bounds));
        });
        Assert.All(new[] { bar.FileMenu.Items[^1], bar.ApplicationMenu.DefaultPane.Items[^1], bar.ApplicationMenu.FooterItems[^1] },
            item => Assert.Contains(surface.Targets, t => t.Element == item && t.VisibleBounds.Height > 0));
        using var image = new Bitmap(surface.Width, surface.Height);
        surface.DrawToBitmap(image, surface.ClientRectangle);
        Save(image, $"narrow-{density}");
    });

    [Theory]
    [InlineData(false, RibbonApplicationButtonShape.Rectangular)]
    [InlineData(true, RibbonApplicationButtonShape.Rectangular)]
    [InlineData(false, RibbonApplicationButtonShape.Orb)]
    [InlineData(true, RibbonApplicationButtonShape.Orb)]
    public void Native_menu_clips_the_root_and_keeps_keyboard_hosted_content_and_reopen(bool rtl, RibbonApplicationButtonShape shape) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { Text = "Test window", StartPosition = FormStartPosition.Manual,
            Location = new(90, 30), ClientSize = new(840, 530), ShowInTaskbar = false };
        using var content = new UserControl { Size = new(440, 520) };
        using var painter = new Painter();
        using var bar = CreateRibbon();
        bar.Renderer = painter;
        bar.ApplicationButtonShape = shape;
        bar.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        var split = new RibbonSplitButtonItem { Text = "Save As", DropDownHeader = "Choose a format" };
        var child = new RibbonButtonItem { Text = "Save a copy" };
        split.Items.Add(child);
        int saved = 0;
        split.Click += (_, _) => saved++;
        var host = new RibbonDropDownItem { Text = "Tools", Content = content };
        bar.FileMenu.Items.AddRange(split, host);
        form.Controls.Add(bar);
        form.Ribbon = bar;
        form.Show();
        Application.DoEvents();
        bar.Motion.SystemPolicyOverride = true;
        bar.AnimationLevel = RibbonAnimationLevel.Expressive;
        bar.FileMenu.ShowDropDown();
        var surface = bar.Popups.Top!;
        var popup = Assert.IsType<RibbonPopupWindow>(surface.Parent);
        var size = popup.Size;
        var anchor = bar.RectangleToScreen(bar.Snapshot.Targets.Single(t => t.Kind == TargetKind.FileMenu).Bounds);
        Assert.True(Screen.FromRectangle(anchor).WorkingArea.Contains(popup.Bounds));
        if (shape == RibbonApplicationButtonShape.Rectangular)
        {
            Assert.Equal(anchor.Bottom, popup.Top);
            Assert.True(popup.Region!.IsVisible(0, 0) && popup.Region.IsVisible(popup.Width - 1, 0));
            Assert.True(surface.Region!.IsVisible(0, 0) && surface.Region.IsVisible(surface.Width - 1, 0));
            using var cover = popup.OpeningMotion?.CaptureFrame();
            Assert.NotNull(cover);
            Assert.Equal(255, cover.GetPixel(0, 0).A);
            Assert.Equal(255, cover.GetPixel(cover.Width - 1, 0).A);
            Assert.Equal(0, cover.GetPixel(0, cover.Height - 1).A);
            Assert.Equal(0, cover.GetPixel(cover.Width - 1, cover.Height - 1).A);
            popup.SettleMotion();
        }
        else
        {
            var composition = popup.ApplicationComposition;
            var orb = composition.Orb;
            Assert.False(orb.IsEmpty);
            var point = new Point(orb.Left + orb.Width / 2, Math.Max(popup.Top + 3, orb.Top + orb.Height / 2));
            Assert.True(orb.Contains(point));
            Assert.False(popup.Region!.IsVisible(popup.PointToClient(point)));
            Assert.False(surface.Region!.IsVisible(surface.PointToClient(point)));
            surface.Refresh();
            Assert.False(orb.IntersectsWith(surface.RectangleToScreen(painter.Titles.Last().Bounds)));
        }
        foreach (Control c in new Control[] { popup, surface })
        {
            Assert.False(c.Region!.IsVisible(0, c.Height - 1));
            Assert.False(c.Region.IsVisible(c.Width - 1, c.Height - 1));
            Assert.True(c.Region.IsVisible(c.Width / 2, c.Height - 1));
        }
        form.Text = "The updated document title";
        surface.Update();
        Assert.Equal(form.Text, painter.Titles.Last().Text);
        surface.FocusElement(split);
        Assert.True(surface.ProcessPopupKey(rtl ? Keys.Left : Keys.Right));
        Assert.Same(split, surface.ApplicationPane);
        Assert.Same(child, surface.FocusedElement);
        using (var active = new Bitmap(surface.Width, surface.Height))
        {
            surface.DrawToBitmap(active, surface.ClientRectangle);
            var heading = surface.ApplicationLayout!.Header;
            Assert.Equal(Color.FromArgb(211, 229, 250), active.GetPixel(heading.Left + heading.Width / 2, heading.Top + 1));
        }
        Assert.True(surface.ProcessPopupKey(rtl ? Keys.Right : Keys.Left));
        Assert.Same(split, surface.FocusedElement);
        Assert.True(surface.SelectApplicationPane(host));
        Assert.Equal(size, popup.Size);
        Assert.Equal(surface.ApplicationLayout!.Pane, content.Parent!.Bounds);
        Assert.True(Assert.IsType<Panel>(content.Parent).AutoScroll);
        Assert.True(surface.SelectApplicationPane(split));
        Assert.Null(content.Parent);
        Assert.False(content.IsDisposed);
        bar.Activate(surface.Targets.Single(t => t.Element == split && !t.DropDownPart), surface);
        Assert.Equal(1, saved);
        Assert.False(bar.Popups.HasOpen);
        form.Width = 420;
        bar.FileMenu.ShowDropDown();
        var reopened = bar.Popups.Top!;
        Assert.Same(bar.ApplicationMenu.DefaultPane, reopened.ApplicationPane);
        var again = Assert.IsType<RibbonPopupWindow>(reopened.Parent);
        Assert.Equal(size, again.Size);
        again.SettleMotion();
        bar.Popups.OutsidePress(new(again.Right - 1, again.Bottom - 1));
        Assert.False(bar.Popups.HasOpen);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Maximized_menu_meets_the_leading_edge_of_File(bool rtl) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { ShowInTaskbar = false, WindowState = FormWindowState.Maximized,
            FrameAppearance = RibbonWindowFrameAppearance.Luna, Opacity = 0 };
        using var bar = CreateRibbon();
        bar.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        bar.FileMenu.Items.Add(new RibbonButtonItem { Text = "Open" });
        form.Controls.Add(bar);
        form.Ribbon = bar;
        form.Show();
        Application.DoEvents();
        bar.FileMenu.ShowDropDown();
        var popup = Assert.IsType<RibbonPopupWindow>(bar.Popups.Top!.Parent);
        var file = bar.RectangleToScreen(bar.Snapshot.Targets.Single(t => t.Kind == TargetKind.FileMenu).Bounds);
        Assert.Equal(file.Bottom, popup.Top);
        Assert.Equal(rtl ? file.Right : file.Left, rtl ? popup.Right : popup.Left);
        Assert.True(Screen.FromRectangle(file).WorkingArea.Contains(popup.Bounds));
        bar.FileMenu.CloseDropDown();
    });

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Only_the_root_rounds_its_lower_corners_and_shades_both_bands(int dpi) => FoundationTests.Sta(() =>
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
        var theme = RibbonThemes.WindowsXpLunaBlue;
        using var painter = new RibbonOffice2024Renderer();
        int radius = painter.PopupRadius(theme, dpi, true);
        Assert.Equal(S(8), radius);
        Assert.Equal(0, painter.PopupRadius(theme, dpi, false));
        int inner = RibbonPopupFrameMetrics.InnerRadius(radius, 1, dpi, true);
        Assert.Equal(S(7), inner);
        foreach (int extra in new[] { 0, 1 })
        {
            int w = S(280) + extra, h = S(176) + extra;
            var bounds = new Rectangle(0, 0, w, h);
            using var bitmap = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using var g = Graphics.FromImage(bitmap);
            var c = new RibbonPaintContext(g, bounds, theme, Control.DefaultFont, dpi) { IsApplicationMenu = true };
            painter.DrawPopupFrame(c);
            using var root = RoundedPainter.CreateOpaqueRegion(bounds.Size, radius, squareTop: true);
            for (int y = 0; y < radius; y++)
            for (int x = 0; x < radius; x++)
            {
                int opposite = w - 1 - x, bottom = h - 1 - y;
                Assert.Equal(255, bitmap.GetPixel(x, y).A);
                Assert.Equal(bitmap.GetPixel(x, y), bitmap.GetPixel(opposite, y));
                Assert.Equal(bitmap.GetPixel(x, bottom), bitmap.GetPixel(opposite, bottom));
                Assert.True(root.IsVisible(x, y) && root.IsVisible(opposite, y));
                Assert.Equal(root.IsVisible(x, bottom), root.IsVisible(opposite, bottom));
                if (root.IsVisible(x, bottom)) Assert.Equal(255, bitmap.GetPixel(x, bottom).A);
            }
            Assert.Equal(0, bitmap.GetPixel(0, h - 1).A);
            Assert.False(root.IsVisible(0, h - 1));
            var surface = Rectangle.Inflate(bounds, -1, -1);
            using var child = RoundedPainter.CreateOpaqueRegion(surface.Size, inner, squareTop: true);
            child.Translate(1, 1);
            var state = g.Save();
            g.SetClip(child, System.Drawing.Drawing2D.CombineMode.Intersect);
            int footerTop = surface.Bottom - 1 - S(42);
            var nav = Rectangle.FromLTRB(2, 3 + S(52), S(110), footerTop - 1);
            var pane = Rectangle.FromLTRB(nav.Right + 1 + S(10), nav.Top, surface.Right - S(10), nav.Bottom);
            var footer = Rectangle.FromLTRB(2, footerTop, w - 2, surface.Bottom - 1);
            painter.DrawApplicationMenuBackground(c with { Bounds = surface }, nav, pane, footer);
            g.Restore(state);
            foreach (int y in new[] { S(24), footerTop + S(20) })
            {
                Assert.NotEqual(bitmap.GetPixel(2, y), bitmap.GetPixel(w / 2, y));
                Assert.Equal(bitmap.GetPixel(2 + S(12), y), bitmap.GetPixel(w / 2, y));
                for (int x = 1; x <= S(12); x++) Assert.Equal(bitmap.GetPixel(x, y), bitmap.GetPixel(w - 1 - x, y));
            }
            Assert.Equal(Color.White.ToArgb(), bitmap.GetPixel(S(30), nav.Top + 3).ToArgb());
            Assert.Equal(Color.FromArgb(211, 229, 250), bitmap.GetPixel(pane.Left, nav.Top - 1));
            Assert.Equal(bitmap.GetPixel(pane.Left, nav.Top), bitmap.GetPixel(pane.Left, footerTop - 1));
            for (int y = h - radius; y < h; y++)
            for (int x = 0; x < radius; x++)
                Assert.Equal(bitmap.GetPixel(x, y), bitmap.GetPixel(w - 1 - x, y));
            Save(bitmap, $"frame-{dpi}-{extra}");
            g.Clear(Color.Transparent);
            var shadow = theme with { PopupShadowVerticalOffset = 0, PopupShadowBlur = 4, PopupShadowColor = Color.Black,
                PopupAppearance = new() { ShadowHorizontalOffset = 0 } };
            painter.DrawPopupShadow(c with { Theme = shadow, Bounds = Rectangle.Inflate(bounds, -S(8), -S(8)) });
            int left = S(8), last = h - 1 - left;
            Assert.Equal(bitmap.GetPixel(left, left), bitmap.GetPixel(w - 1 - left, left));
            Assert.Equal(bitmap.GetPixel(left, last), bitmap.GetPixel(w - 1 - left, last));
            Assert.True(bitmap.GetPixel(left, left).A > bitmap.GetPixel(left, last).A);
            g.Clear(Color.Transparent);
            painter.DrawPopupFrame(c with { IsApplicationMenu = false });
            Assert.Equal(theme.PopupBorder.ToArgb(), bitmap.GetPixel(0, h - 1).ToArgb());
        }
    });

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Footer_actions_keep_their_blue_ink_while_split_rows_follow_the_accent(int dpi) => FoundationTests.Sta(() =>
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
        var theme = RibbonThemes.WindowsXpLunaBlue with { Accent = Color.Purple };
        using var painter = new RibbonOffice2024Renderer();
        using var image = new Bitmap(S(360), S(84));
        using var g = Graphics.FromImage(image);
        g.Clear(Color.FromArgb(34, 115, 211));
        using var action = new RibbonButtonItem { Text = "Options" };
        var bounds = new Rectangle(0, 0, S(120), S(42));
        var context = new RibbonPaintContext(g, bounds, theme, Control.DefaultFont, dpi)
            { IsApplicationMenu = true, ApplicationMenuPart = RibbonApplicationMenuPart.Footer };
        for (int i = 0; i < 3; i++)
        {
            var button = bounds with { X = S(120 * i) };
            painter.DrawItem(context with { Bounds = button, Hot = i > 0, Pressed = i == 2 }, action, RibbonItemSize.Medium, true);
            var expected = i == 0 ? Color.FromArgb(34, 115, 211) : i == 1 ? Color.FromArgb(155, 203, 255) : Color.FromArgb(7, 53, 117);
            Assert.Equal(expected, image.GetPixel(button.Left + S(3), button.Height / 2));
        }
        using var split = new RibbonSplitButtonItem { Text = "Save As" };
        var primary = context with { ApplicationMenuPart = RibbonApplicationMenuPart.Navigation, Bounds = new(0, S(42), S(146), S(42)) };
        var arrow = primary with { Bounds = new(S(146), S(42), S(28), S(42)), Hot = true };
        painter.DrawSplitItem(primary, arrow, split, RibbonItemSize.Medium, true);
        foreach (int x in new[] { S(2), S(171) }) Assert.Equal(theme.Accent.ToArgb(), image.GetPixel(x, S(60)).ToArgb());
        Save(image, $"actions-{dpi}");
    });

    [Fact]
    public void File_opens_above_a_low_anchor_and_keeps_the_custom_content_route_square() => FoundationTests.Sta(() =>
    {
        var work = Screen.PrimaryScreen!.WorkingArea;
        using var body = new Panel { Size = new(200, 100) };
        using var form = new Form { StartPosition = FormStartPosition.Manual, FormBorderStyle = FormBorderStyle.None,
            Bounds = new(work.Left + 24, work.Bottom - 124, 650, 120), ShowInTaskbar = false };
        using var bar = CreateRibbon();
        bar.FileMenu.Items.Add(new RibbonButtonItem { Text = "Open" });
        form.Controls.Add(bar);
        form.Show();
        Application.DoEvents();
        bar.FileMenu.ShowDropDown();
        var window = Assert.IsType<RibbonPopupWindow>(bar.Popups.Top!.Parent);
        var file = bar.RectangleToScreen(bar.Snapshot.Targets.Single(t => t.Kind == TargetKind.FileMenu).Bounds);
        Assert.Equal(file.Top, window.Bottom);
        Assert.True(work.Contains(window.Bounds));
        bar.FileMenu.CloseDropDown();
        bar.FileMenu.Content = body;
        bar.FileMenu.ShowDropDown();
        var custom = bar.Popups.Top!;
        Assert.False(custom.IsApplicationMenu);
        Assert.Null(custom.Region);
        Assert.Null(custom.Parent!.Region);
        bar.FileMenu.CloseDropDown();
        Assert.Null(body.Parent);
        Assert.False(body.IsDisposed);
    });
}
