using System.Drawing.Imaging;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class LunaBlueRibbonTests
{
    private static RibbonTheme Luna => RibbonThemes.WindowsXpLunaBlue;
    private static void Save(Bitmap image, string name)
    {
        if (Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_CAPTURE") is not { Length: > 0 } directory) return;
        Directory.CreateDirectory(directory);
        image.Save(Path.Combine(directory, name + ".png"), ImageFormat.Png);
    }

    private static Bitmap Render(Control control, string name)
    {
        var image = new Bitmap(control.Width, control.Height);
        control.DrawToBitmap(image, new(Point.Empty, image.Size));
        Save(image, name);
        return image;
    }

    private static RibbonControl CreateRibbon(int width)
    {
        var bar = new RibbonControl
        {
            Width = width, BuiltInTheme = RibbonBuiltInTheme.WindowsXpLunaBlue,
            AnimationLevel = RibbonAnimationLevel.None, QuickAccessVisible = true
        };
        bar.FileMenu.Visible = true;
        bar.FileMenu.Items.Add(new RibbonButtonItem { Text = "Open" });
        bar.QuickAccessItems.Add(new RibbonButtonItem { Text = "Save", Icon = RibbonStockIcons.Create("save") });
        var home = new RibbonTab { Text = "Home" };
        var clipboard = new RibbonGroup { Text = "Clipboard", DialogLauncher = new RibbonGroupLauncherItem() };
        var paste = new RibbonSplitButtonItem { Text = "Paste", Icon = RibbonStockIcons.Create("copy"), Layout = RibbonSplitButtonLayout.Vertical };
        paste.Items.Add(new RibbonButtonItem { Text = "Paste special" });
        clipboard.Items.AddRange(paste, new RibbonButtonItem { Text = "Copy", Icon = RibbonStockIcons.Create("copy") });
        var format = new RibbonGroup { Text = "Formatting" };
        format.Items.AddRange(new RibbonToggleItem { Text = "Bold", Icon = RibbonStockIcons.Create("bold"), Checked = true },
            new RibbonButtonItem { Text = "Details", Icon = RibbonStockIcons.Create("info") });
        home.Groups.AddRange(clipboard, format);
        foreach (var item in home.Groups.SelectMany(group => group.Items)) item.SimplifiedPlacement = RibbonSimplifiedPlacement.Inline;
        bar.Tabs.Add(home);
        foreach (string title in new[] { "Insert", "Page Layout", "References", "Mailings", "Review", "View", "Picture Tools" })
            bar.Tabs.Add(new RibbonTab { Text = title, IsContextual = title == "Picture Tools", ContextualColor = Color.LemonChiffon });
        return bar;
    }

    [Fact]
    public void Header_body_gap_tracks_the_visible_selection_in_both_layouts_and_densities() => FoundationTests.Sta(() =>
    {
        using var bar = CreateRibbon(1540);
        foreach (var mode in Enum.GetValues<RibbonLayoutMode>())
        foreach (var density in Enum.GetValues<RibbonDensity>())
        foreach (int width in new[] { 1540, 360, 1540 })
        {
            bar.Width = width;
            bar.LayoutMode = mode;
            bar.Density = density;
            bar.SelectedTab = bar.Tabs[0];
            bar.Scroll(true, int.MinValue);
            if (width == 1540)
            {
                using var populated = Render(bar, $"{mode}-{density}-{width}");
                bar.SelectedTab = bar.Tabs[^1];
            }
            bar.Scroll(true, width == 1540 ? int.MaxValue : int.MinValue);
            if (width == 360) bar.Scroll(true, 16);
            var layout = bar.Snapshot;
            var target = layout.Targets.Single(t => t.Element == bar.SelectedTab);
            var visible = Rectangle.Intersect(layout.TabViewport, target.Bounds);
            Assert.True(visible.Width > 8);
            if (width == 360) Assert.True(visible.Width < target.Bounds.Width);
            Assert.Equal(layout.BodyBounds.Top, visible.Bottom);
            int x = visible.Left + visible.Width / 2;
            using var image = Render(bar, width == 1540 ? $"far-tab-{mode}-{density}" : $"{mode}-{density}-{width}");
            var foot = Color.FromArgb(240, 239, 230);
            Assert.Equal(foot, image.GetPixel(x, visible.Bottom - 1));
            Assert.Equal(foot, image.GetPixel(x, visible.Bottom));
            Assert.Equal(Luna.BodyBorder, image.GetPixel(10, visible.Bottom));
            Assert.Contains(Enumerable.Range(visible.Top, visible.Height / 4), y => image.GetPixel(x, y) is { R: > 248, G: < 195, B: < 100 });
            if (width == 360) Assert.Contains(layout.Targets, t => t.Kind == TargetKind.Item);
        }
        bar.ApplicationButtonShape = RibbonApplicationButtonShape.Orb;
        Assert.Equal(bar.Snapshot.TabViewport.Bottom, bar.Snapshot.Targets.Single(t => t.Kind == TargetKind.FileMenu).Bounds.Bottom);
    });

    private sealed class CommandStates : RibbonOffice2024Renderer
    {
        internal bool Hot, Pressed;
        public override void DrawItem(RibbonPaintContext context, RibbonItem item, RibbonItemSize size, bool menu) =>
            base.DrawItem(context with { Hot = Hot, Pressed = Pressed }, item, size, menu);
        public override void DrawSplitItem(RibbonPaintContext primary, RibbonPaintContext dropDown, RibbonSplitButtonItem item, RibbonItemSize size, bool menu) =>
            base.DrawSplitItem(primary, dropDown with { Hot = Hot, Pressed = Pressed }, item, size, menu);
    }

    [Theory]
    [InlineData(false, RibbonDensity.Compact, false)]
    [InlineData(true, RibbonDensity.Touch, false)]
    [InlineData(false, RibbonDensity.Compact, true)]
    public void Simplified_command_states_stay_inside_both_group_rims(bool rtl, RibbonDensity density, bool minimized) => FoundationTests.Sta(() =>
    {
        using var painter = new CommandStates();
        using var bar = new RibbonControl { Width = 1050, Renderer = painter, BuiltInTheme = RibbonBuiltInTheme.WindowsXpLunaBlue,
            AnimationLevel = RibbonAnimationLevel.None, LayoutMode = RibbonLayoutMode.Simplified, Density = density,
            RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No };
        var tab = new RibbonTab { Text = "View" };
        var group = new RibbonGroup { Text = "Themes" };
        var toggle = new RibbonToggleItem { Text = "Luna frame", SimplifiedPlacement = RibbonSimplifiedPlacement.Inline };
        var split = new RibbonSplitButtonItem { Text = "Paste", SimplifiedPlacement = RibbonSimplifiedPlacement.Inline };
        split.Items.Add(new RibbonButtonItem { Text = "Paste special" });
        group.Items.AddRange(toggle, split);
        tab.Groups.Add(group);
        bar.Tabs.Add(tab);
        bar.IsMinimized = minimized;
        using var popup = minimized ? new RibbonPopupSurface(bar, tab, new(1100, 500)) : null;
        Control surface = minimized ? popup! : bar;
        var targets = (popup?.Targets ?? bar.Snapshot.Targets).Where(t => t.Element == toggle || t.Element == split).ToArray();
        Assert.Equal(3, targets.Length);
        var run = targets.Select(t => t.Bounds).Aggregate(Rectangle.Union);
        int rim = 2 * RibbonLayoutEngine.Scale(1, surface.DeviceDpi);
        var inside = Rectangle.Inflate(run, -rim, -rim);
        var command = targets.Single(t => t.Element == toggle).Bounds;
        int center = command.Left + command.Width / 2;
        string prefix = minimized ? "group-minimized" : $"group-{density}";
        using var idle = Render(surface, $"{prefix}-idle");
        var border = Luna.BodyAppearance!.GroupPanel!.BorderColor;
        Assert.Equal(border, idle.GetPixel(rtl ? run.Left : run.Right - 1, run.Top + run.Height / 2));
        foreach (var (state, hot, pressed, check) in new[] { ("hover", true, false, false), ("pressed", true, true, false),
            ("checked", false, false, true), ("checked-hover", true, false, true) })
        {
            painter.Hot = hot;
            painter.Pressed = pressed;
            toggle.Checked = check;
            using var image = Render(surface, $"{prefix}-{state}");
            Assert.NotEqual(idle.GetPixel(center, run.Top + run.Height / 4), image.GetPixel(center, run.Top + run.Height / 4));
            Assert.Equal(border, image.GetPixel(center, run.Top));
            for (int y = run.Top; y < run.Bottom; y++)
            for (int x = run.Left; x < run.Right; x++)
                if (!inside.Contains(x, y)) Assert.Equal(idle.GetPixel(x, y), image.GetPixel(x, y));
        }
    });

    [Fact]
    public void Minimized_tabs_overlay_rows_and_collapsed_groups_borrow_white_popup_content() => FoundationTests.Sta(() =>
    {
        using var form = new Form { StartPosition = FormStartPosition.Manual, Bounds = new(30, 30, 740, 420), Opacity = 0, ShowInTaskbar = false };
        var bar = CreateRibbon(700);
        var document = new Panel { Dock = DockStyle.Fill };
        form.Controls.Add(document);
        form.Controls.Add(bar);
        bar.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
        bar.MessageBar.Items.Add(new RibbonMessage { Title = "Notice", Text = "Saved locally" });
        form.Show();
        Application.DoEvents();
        var group = bar.Tabs[0].Groups[0];
        var reference = new RibbonQuickAccessGroupReference { Source = group };
        bar.QuickAccessItems.Add(reference);
        foreach (var entry in new RibbonElement[] { group, reference })
        {
            bar.Activate(bar.Snapshot.Targets.Single(t => t.Element == entry));
            var surface = bar.Popups.Top!;
            Assert.Same(group, surface.GroupSource);
            using var image = Render(surface, entry == group ? "collapsed-group" : "quick-access-group");
            Assert.Equal(Color.White.ToArgb(), image.GetPixel(0, 0).ToArgb());
            bar.Popups.CloseAll(false);
        }
        bar.QuickAccessItems.Remove(reference);
        reference.Dispose();
        var expanded = document.Bounds;
        bar.IsMinimized = true;
        var before = document.Bounds;
        var layout = bar.Snapshot;
        var qat = layout.QuickAccessBounds;
        Assert.False(qat.IsEmpty);
        Assert.True(bar.MessageBar.HasOpenMessages);
        using var minimized = Render(bar, "minimized");
        Assert.Equal(Luna.BodyBorder, minimized.GetPixel(qat.Left + qat.Width / 2, qat.Top));
        var tab = layout.Targets.Single(t => t.Element == bar.SelectedTab);
        bar.Activate(tab);
        var popup = bar.Popups.Top!;
        Assert.Equal(bar.PointToScreen(new(0, tab.Bounds.Bottom)).Y, popup.TopLevelControl!.Top);
        bar.Popups.Reposition();
        Assert.Equal(bar.PointToScreen(new(0, tab.Bounds.Bottom)).Y, popup.TopLevelControl!.Top);
        using var body = Render(popup, "minimized-body");
        Assert.Equal(Luna.BodyFill.Start, body.GetPixel(0, 0));
        Assert.Equal(before, document.Bounds);
        bar.Popups.CloseAll(false);
        Assert.Equal(before, document.Bounds);
        Assert.Equal(qat, bar.Snapshot.QuickAccessBounds);
        Assert.True(bar.MessageBar.HasOpenMessages);
        bar.IsMinimized = false;
        Assert.Equal(expanded, document.Bounds);
        using var restored = Render(bar, "restored");
    });

    private sealed class Recorder : RibbonOffice2024Renderer
    {
        internal readonly Dictionary<string, Color> Text = [];
        internal Color Focus;
        public override void DrawText(RibbonPaintContext context, string text, Color color, TextFormatFlags flags)
        {
            Text[text] = color;
            base.DrawText(context, text, color, flags);
        }
        public override void DrawFocus(RibbonPaintContext context)
        {
            Focus = context.Theme.Accent;
            base.DrawFocus(context);
        }
    }

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void File_faces_and_contextual_ink_keep_their_own_contrast(int dpi) => FoundationTests.Sta(() =>
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
        using var painter = new Recorder();
        using var file = new RibbonDropDownItem { Text = "File" };
        using var tab = new RibbonTab { Text = "Tools", IsContextual = true };
        using var image = new Bitmap(S(480), S(80), PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(image);
        g.Clear(Luna.Background);
        var theme = Luna with { Accent = Color.LemonChiffon };
        using var font = new Font("Segoe UI", S(12), GraphicsUnit.Pixel);
        var c = new RibbonPaintContext(g, new(0, 0, S(88), S(32)), theme, font, dpi);
        var a = theme.FileButtonAppearance!;
        RibbonFill?[] fills = [a.Background, a.HoverBackground, a.PressedBackground, a.OpenBackground];
        foreach (bool rtl in new[] { false, true })
        {
            for (int i = 0; i < fills.Length; i++)
            {
                var face = c with { Bounds = c.Bounds with { X = S(4 + i * 96), Y = S(rtl ? 44 : 4) },
                    RightToLeft = rtl, Hot = i != 0, Pressed = i == 2, FileMenuPreviewOpen = i == 3, Focused = true };
                painter.DrawFileButton(face, file);
                Assert.Equal(Color.White, painter.Text["File"]);
                var fill = fills[i]!.Value;
                Assert.All(fill.IntermediateStops!.Select(s => s.Color).Append(fill.Start).Append(fill.End),
                    stop => Assert.True(Contrast(painter.Focus, stop) >= 3));
                var b = face.Bounds;
                Assert.Equal(Luna.Background, image.GetPixel(b.Left, b.Top));
                Assert.Equal(Luna.Background, image.GetPixel(b.Right - 1, b.Top));
                Assert.Equal(a.BorderColor, image.GetPixel(b.Left, b.Bottom - 1));
                Assert.Equal(a.BorderColor, image.GetPixel(b.Right - 1, b.Bottom - 1));
            }
        }
        c = c with { Bounds = c.Bounds with { X = S(388), Y = S(4) } };
        painter.DrawTab(c, tab, true);
        Assert.InRange(RibbonFillColors.RelativeLuminance(painter.Text["Tools"]), 0, .143);
        painter.DrawTab(c with { Bounds = c.Bounds with { Y = S(44) }, Theme = theme with { HeaderSelectedForeground = Color.Maroon } }, tab, true);
        Assert.Equal(Color.Maroon, painter.Text["Tools"]);
        Save(image, $"file-{dpi}");
        using var bar = new RibbonControl { Theme = theme };
        Assert.Throws<ArgumentOutOfRangeException>(() => bar.Theme = theme with { FileButtonAppearance = a with { CornerRadius = 65 } });
        Assert.Same(theme, bar.Theme);
    });

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Explorer_depth_split_seams_and_flyout_roles_are_independent_of_command_size(int dpi) => FoundationTests.Sta(() =>
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
        using var image = new Bitmap(S(648), S(188), PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(image);
        g.Clear(Luna.Background);
        using var painter = new Recorder();
        using var command = new RibbonToggleItem { Text = "Review" };
        using var split = new RibbonSplitButtonItem { Text = "Paste", Icon = RibbonStockIcons.Create("copy") };
        using var font = new Font("Segoe UI", S(12), GraphicsUnit.Pixel);
        RibbonPaintContext Cell(int col, int y, int h) => new(g, new(S(4 + col * 107), S(y), S(104), S(h)), Luna, font, dpi);
        Color Sample(RibbonPaintContext c, int x, int y) => image.GetPixel(c.Bounds.Left + S(x), c.Bounds.Top + S(y));
        void Draw(RibbonPaintContext c) => painter.DrawItem(c, command, RibbonItemSize.Medium, false);
        var hot = Cell(0, 4, 36) with { Hot = true };
        Draw(hot);
        Assert.Equal(Luna.Hover.Start, Sample(hot, 8, 26));
        Assert.True(Sample(hot, 8, 33).R < Luna.Hover.Start.R);
        Assert.True(image.GetPixel(hot.Bounds.Right - 2 * S(1) - 1, hot.Bounds.Top + S(8)).R < Luna.Hover.Start.R);
        var down = Cell(1, 4, 36) with { Hot = true, Pressed = true };
        Draw(down);
        Assert.True(Sample(down, 8, 2).R < Luna.Pressed.End.R);
        Assert.Equal(Luna.Pressed.End, Sample(down, 8, 7));
        Assert.True(Contrast(painter.Text["Review"], Luna.Pressed.End) >= 4.5);
        // Reference comparison only. Keep the same face and change just label ink.
        Draw(Cell(2, 4, 36) with { Pressed = true, Theme = Luna with { Foreground = Color.White } });
        Assert.True(Contrast(painter.Text["Review"], Luna.Pressed.End) < 1.3);
        command.Checked = true;
        foreach (int column in new[] { 3, 4 })
        {
            var latch = Cell(column, 4, 36) with { Hot = column == 4 };
            Draw(latch);
            Assert.Equal(Color.White.ToArgb(), Sample(latch, 8, 8).ToArgb());
        }
        command.Checked = false;
        command.Enabled = false;
        var disabled = Cell(5, 4, 36) with { Hot = true, Pressed = true };
        Draw(disabled);
        Assert.Equal(Luna.Background, Sample(disabled, 8, 8));
        command.Enabled = true;
        foreach (bool vertical in new[] { false, true })
        for (int state = 0; state < 3; state++)
        {
            split.Layout = vertical ? RibbonSplitButtonLayout.Vertical : RibbonSplitButtonLayout.Horizontal;
            var cell = Cell((vertical ? 3 : 0) + state, 44, 92);
            var b = cell.Bounds;
            var main = vertical ? b with { Height = S(46) } : b with { Width = S(76) };
            var arrow = vertical ? Rectangle.FromLTRB(b.Left, main.Bottom, b.Right, b.Bottom)
                : Rectangle.FromLTRB(main.Right, b.Top, b.Right, b.Bottom);
            painter.DrawSplitItem(cell with { Bounds = main, Hot = state == 0 },
                cell with { Bounds = arrow, Hot = state == 1, Pressed = state == 2 }, split,
                vertical ? RibbonItemSize.Large : RibbonItemSize.Medium, false);
            Assert.Equal(state == 0 ? Luna.Hover.Start : Luna.Background, Sample(cell, 7, 8));
            Assert.Equal(state == 0 ? Luna.Background : state == 1 ? Luna.Hover.Start : Luna.Pressed.End,
                image.GetPixel(arrow.Left + S(8), arrow.Top + S(8)));
            Assert.Equal(Luna.CommandAppearance!.SplitSeparatorColor,
                image.GetPixel(arrow.Left + (vertical ? S(8) : 0), arrow.Top + (vertical ? 0 : S(8))));
        }
        g.FillRectangle(Brushes.White, 0, S(140), image.Width, S(48));
        var flyout = Cell(0, 146, 36) with { Hot = true, IsGroupFlyout = true };
        Draw(flyout);
        Assert.Equal(Color.White.ToArgb(), Sample(flyout, 8, 8).ToArgb());
        flyout = Cell(1, 146, 36) with { Pressed = true, IsGroupFlyout = true };
        Draw(flyout);
        Assert.Equal(Color.FromArgb(239, 239, 239), Sample(flyout, 8, 8));
        Draw(Cell(2, 146, 36));
        Assert.Equal(Luna.Foreground, painter.Text["Review"]);
        Save(image, $"commands-{dpi}");
    });

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Popup_headings_fill_all_four_corners_inside_the_existing_inset(int dpi) => FoundationTests.Sta(() =>
    {
        using var painter = new RibbonOffice2024Renderer();
        using var image = new Bitmap(RibbonLayoutEngine.Scale(272, dpi), RibbonLayoutEngine.Scale(28, dpi));
        using var g = Graphics.FromImage(image);
        var context = new RibbonPaintContext(g, new(Point.Empty, image.Size), Luna, Control.DefaultFont, dpi);
        foreach (var draw in new Action<RibbonPaintContext, string>[] { painter.DrawMenuHeader, painter.DrawGalleryHeading })
        {
            g.Clear(Luna.PopupBackground);
            draw(context, "Paste options");
            foreach (int x in new[] { 1, image.Width - 2 })
            {
                var edge = image.GetPixel(x, image.Height / 2);
                Assert.NotEqual(Luna.PopupBackground.ToArgb(), edge.ToArgb());
                Assert.Equal(edge, image.GetPixel(x, 1));
                Assert.Equal(edge, image.GetPixel(x, image.Height - 2));
                Assert.Equal(Luna.PopupBackground.ToArgb(), image.GetPixel(x, 0).ToArgb());
            }
        }
    });

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Gallery_buttons_use_Explorer_edges_only_while_active_and_respect_overrides(int dpi) => FoundationTests.Sta(() =>
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
        using var image = new Bitmap(S(120), S(90), PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(image);
        using var painter = new RibbonOffice2024Renderer();
        g.Clear(Luna.Surface);
        var custom = Luna with { GalleryAppearance = Luna.GalleryAppearance! with { UtilityBorderColor = Color.Magenta, UtilityInset = 0 } };
        foreach (var button in Enum.GetValues<RibbonGalleryStripButton>())
        {
            Rectangle Draw(int column, bool hot, bool pressed, bool enabled = true, RibbonTheme? theme = null)
            {
                var b = new Rectangle(S(2 + column * 24), S(2 + (int)button * 30), S(20), S(26));
                painter.DrawGalleryStripButton(new(g, b, theme ?? Luna, Control.DefaultFont, dpi, Hot: hot, Pressed: pressed), button, enabled);
                return b;
            }
            Color Edge(Rectangle b) => image.GetPixel(b.Left + b.Width / 2, b.Top + S(1));
            Assert.Equal(Luna.Surface.ToArgb(), Edge(Draw(0, false, false)).ToArgb());
            var hover = Draw(1, true, false);
            Assert.Equal(Luna.CommandAppearance!.StateChrome!.HoverBorderColor, Edge(hover));
            Assert.Equal(Luna.Hover.Start, image.GetPixel(hover.Left + S(5), hover.Bottom - S(7)));
            Assert.True(image.GetPixel(hover.Right - 2 * S(1) - 1, hover.Top + S(6)).R < Luna.Hover.Start.R);
            Assert.True(image.GetPixel(hover.Left + S(5), hover.Bottom - 2 * S(1) - 1).R < Luna.Hover.Start.R);
            var press = Draw(2, true, true);
            Assert.Equal(Luna.CommandAppearance.StateChrome.PressedBorderColor, Edge(press));
            var inner = Rectangle.Inflate(press, -2 * S(1), -2 * S(1));
            int x = inner.Left + inner.Width / 2, y = inner.Top + inner.Height / 2;
            Assert.Equal(Luna.Pressed.Start, image.GetPixel(x, inner.Top));
            Assert.Equal(Luna.Pressed.Start, image.GetPixel(inner.Left, y));
            Assert.InRange(image.GetPixel(inner.Left + 1, y).R, Luna.Pressed.Start.R + 1, Luna.Pressed.End.R - 1);
            Assert.Equal(Luna.Pressed.End, image.GetPixel(inner.Right - 1, y));
            Assert.Equal(Luna.Pressed.End, image.GetPixel(x, inner.Bottom - 1));
            Assert.Equal(Luna.Surface.ToArgb(), Edge(Draw(3, true, true, enabled: false)).ToArgb());
            var authored = Draw(4, true, false, theme: custom);
            Assert.Equal(Color.Magenta.ToArgb(), image.GetPixel(authored.Left + authored.Width / 2, authored.Top).ToArgb());
        }
        Save(image, $"gallery-buttons-{dpi}");
    });

    [Fact]
    public void Menu_gallery_combo_and_navigation_selection_use_exact_accent_and_contrasting_ink() => FoundationTests.Sta(() =>
    {
        using var image = new Bitmap(900, 204, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(image);
        g.Clear(Color.White);
        using var painter = new Recorder();
        using var item = new RibbonToggleItem { Text = "Review", Checked = true, MenuDescription = "Show comments" };
        using var bar = new RibbonControl();
        bar.QuickAccessItems.Add(item);
        using var tile = new RibbonGalleryTile { Text = "Heading" };
        using var combo = new RibbonComboBoxItem();
        combo.Items.Add("Choice");
        int row = 0;
        foreach (var accent in new[] { Luna.Accent, Color.MidnightBlue, Color.LemonChiffon })
        {
            var theme = Luna with { Accent = accent };
            var ink = RibbonForm.Contrast(accent);
            Assert.True(Contrast(ink, accent) >= 4.5);
            void Check(int column, Action<RibbonPaintContext> draw)
            {
                var b = new Rectangle(4 + column * 150, 4 + row * 68, 142, 60);
                painter.Text.Clear();
                draw(new(g, b, theme, Control.DefaultFont, 96));
                Assert.Equal(accent.ToArgb(), image.GetPixel(b.Right - 18, b.Top + 12).ToArgb());
                Assert.NotEmpty(painter.Text);
                Assert.All(painter.Text.Values, color => Assert.Equal(ink, color));
            }
            Check(0, c => painter.DrawItem(c, item, RibbonItemSize.Medium, true));
            Assert.Contains(item.MenuDescription, painter.Text.Keys);
            Check(1, c => painter.DrawComboBoxItem(c, combo, 0, true));
            Check(2, c => painter.DrawGalleryTile(c with { Hot = true }, tile, false));
            Check(3, c => painter.DrawItem(c with { ApplicationMenuPart = RibbonApplicationMenuPart.Navigation }, item, RibbonItemSize.Medium, true));
            Check(4, c => painter.DrawBackstageEntry(c, item, true));
            Check(5, c => painter.DrawQuickAccessItem(c with { Hot = true }, item, true));
            row++;
        }
        Save(image, "selections");
    });

    [Fact]
    public void Caption_quick_access_changes_skin_only_on_the_blue_band() => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Bounds = new(-16000, -16000, 800, 420) };
        var bar = CreateRibbon(800);
        form.Controls.Add(bar);
        form.Ribbon = bar;
        bar.QuickAccessPosition = RibbonQuickAccessPosition.TitleBar;
        var toggle = new RibbonToggleItem { Text = "Bold", Icon = RibbonStockIcons.Create("bold"), Checked = true };
        bar.QuickAccessItems.Add(toggle);
        form.Show();
        Application.DoEvents();
        foreach (bool blue in new[] { false, true })
        {
            bar.IsTitleBarAccented = blue;
            bar.AccentColor = Color.LemonChiffon;
            Assert.Equal(RibbonQuickAccessPosition.TitleBar, bar.EffectiveQuickAccessPosition);
            var bounds = bar.Snapshot.Targets.Single(t => t.Element == toggle).Bounds;
            using var image = Render(bar, blue ? "title-blue" : "title-neutral");
            var face = image.GetPixel(bounds.Left + 5, bounds.Top + bounds.Height / 2);
            if (blue) Assert.True(face.B > face.R + 80);
            else Assert.Equal(Color.White.ToArgb(), face.ToArgb());
            var theme = form.CaptionTheme(bar.Theme, false);
            Assert.Equal(blue, theme.CommandAppearance!.Bevel is null);
            Assert.Equal(Luna.CommandAppearance, bar.Theme.CommandAppearance);
        }
        bar.Theme = bar.Theme with { ApplicationButtonAppearance = new() { Diameter = 96, TouchDiameter = 96 } };
        bar.ApplicationButtonShape = RibbonApplicationButtonShape.Orb;
        var orb = bar.Snapshot.Targets.Single(t => t.Kind == TargetKind.FileMenu);
        Assert.True(orb.Bounds.Top < bar.Snapshot.TabViewport.Top);
        Assert.Equal(bar.Snapshot.TabViewport.Bottom, orb.Bounds.Bottom);
        using var orbImage = Render(bar, "title-orb");
        bar.ApplicationButtonShape = null;
        Assert.Equal(RibbonApplicationButtonShape.Rectangular, bar.EffectiveApplicationButtonShape);
        foreach (var placement in new[] { RibbonQuickAccessPosition.TabRow, RibbonQuickAccessPosition.BelowRibbon })
        {
            bar.QuickAccessPosition = placement;
            var bounds = bar.Snapshot.Targets.Single(t => t.Element == toggle).Bounds;
            using var image = Render(bar, $"qat-{placement}");
            Assert.Equal(Color.White.ToArgb(), image.GetPixel(bounds.Left + 5, bounds.Top + bounds.Height / 2).ToArgb());
        }
    });

    [Fact]
    public void Live_split_open_restores_both_halves_on_Escape_and_disabled_activation() => FoundationTests.Sta(() =>
    {
        using var host = new Form { StartPosition = FormStartPosition.Manual, Bounds = new(30, 30, 760, 420), ShowInTaskbar = false, Opacity = 0 };
        var bar = CreateRibbon(700);
        host.Controls.Add(bar);
        host.Show();
        Application.DoEvents();
        var split = (RibbonSplitButtonItem)bar.Tabs[0].Groups[0].Items[0];
        int clicks = 0;
        split.Click += (_, _) => clicks++;
        var main = bar.Snapshot.Targets.Single(t => t.Element == split && !t.DropDownPart);
        var arrow = bar.Snapshot.Targets.Single(t => t.Element == split && t.DropDownPart);
        bar.Activate(main);
        Assert.Equal(1, clicks);
        Assert.False(split.IsDropDownOpen);
        bar.Activate(arrow);
        Assert.True(split.IsDropDownOpen);
        var menu = bar.Popups.Top!;
        Assert.Null(menu.GroupSource);
        menu.FocusFirst();
        using var open = Render(bar, "split-open");
        using var popup = Render(menu, "split-menu");
        Assert.Equal(Color.White.ToArgb(), popup.GetPixel(0, 0).ToArgb());
        int x = arrow.Bounds.Left + 8, y = arrow.Bounds.Bottom - 9;
        Assert.Equal(Luna.Pressed.End, open.GetPixel(x, y));
        Assert.True(menu.ProcessPopupKey(Keys.Escape));
        Assert.False(split.IsDropDownOpen);
        Assert.False(bar.Popups.HasOpen);
        using var closed = Render(bar, "split-closed");
        Assert.NotEqual(Luna.Pressed.End, closed.GetPixel(x, y));
        split.Enabled = false;
        split.ShowDropDown();
        split.PerformClick();
        Assert.False(bar.Popups.HasOpen);
        Assert.Equal(1, clicks);
    });

    [Fact]
    public void Options_navigation_list_and_tree_share_the_highlight_without_changing_command_ink() => FoundationTests.Sta(() =>
    {
        using var image = new Bitmap(540, 90, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(image);
        using var painter = new Recorder();
        using var rounded = new RoundedPainter();
        using var check = new RibbonCheckBoxItem();
        int row = 0;
        foreach (var theme in new[] { Luna, Luna with { Accent = Color.LemonChiffon } })
        {
            var c = new RibbonPaintContext(g, new(0, row * 45, 180, 45), theme, Control.DefaultFont, 96);
            RibbonOptionsRenderer.DrawNavigation(painter, rounded, c, "Preferences", true, false);
            RibbonOptionsRowRenderer.Draw(rounded, c with { Bounds = c.Bounds with { X = 180 }, Hot = true }, null, "Command", false);
            var tree = c with { Bounds = c.Bounds with { X = 360 } };
            var slots = new RibbonOptionsTreeSlots(new(360, c.Bounds.Top, 24, 45), new(384, c.Bounds.Top, 24, 45),
                Rectangle.Empty, new(416, c.Bounds.Top, 124, 45));
            RibbonOptionsTreeRenderer.Draw(painter, rounded, tree, slots, "Home", true, true, true, 1, true, false, check, null);
            foreach (int x in new[] { 150, 330, 510 })
                Assert.Equal(theme.Accent.ToArgb(), image.GetPixel(x, c.Bounds.Top + 20).ToArgb());
            Assert.Equal(Luna.Foreground, theme.Foreground);
            row++;
        }
        Save(image, "options-rows");
    });

    [Fact]
    public void File_radius_resets_to_the_tab_radius_and_beveled_commands_keep_custom_rims() => FoundationTests.Sta(() =>
    {
        using var image = new Bitmap(96, 40);
        using var g = Graphics.FromImage(image);
        using var painter = new Recorder();
        using var file = new RibbonDropDownItem { Text = "File" };
        using var button = new RibbonButtonItem();
        var c = new RibbonPaintContext(g, new(Point.Empty, image.Size), Luna, Control.DefaultFont, 96);
        Assert.Null(new RibbonFileButtonAppearanceSettings().CornerRadius);
        Assert.Equal(4, Luna.FileButtonAppearance!.CornerRadius);
        Assert.Equal(3, Luna.HeaderFilledCornerRadius);
        var custom = Luna with { HeaderFilledCornerRadius = 0, FileButtonAppearance = Luna.FileButtonAppearance with { CornerRadius = null } };
        painter.DrawFileButton(c with { Theme = custom }, file);
        Assert.Equal(custom.FileButtonAppearance.BorderColor, image.GetPixel(0, 0));
        var style = Luna.CommandAppearance!;
        var theme = Luna with { CommandAppearance = style with
        {
            StateChrome = style.StateChrome! with { InnerBorderColor = Color.Magenta, InnerBorderWidth = 1 }
        } };
        painter.DrawItem(c with { Theme = theme, Hot = true }, button, RibbonItemSize.Medium, false);
        Assert.Equal(Color.Magenta.ToArgb(), image.GetPixel(20, 2).ToArgb());
    });

    private static double Contrast(Color first, Color second)
    {
        double a = RibbonFillColors.RelativeLuminance(first), b = RibbonFillColors.RelativeLuminance(second);
        return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
    }
}
