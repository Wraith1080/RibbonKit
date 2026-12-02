using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class BackstageSquareNavigationTests
{
    [Theory] [InlineData(96, false)] [InlineData(120, true)] [InlineData(192, false)]
    public void Individual_entries_override_both_rail_defaults_and_reset_to_auto(int dpi, bool rtl) => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl { RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No };
        var backstage = ribbon.Backstage;
        backstage.NavigationWidth = 137;
        backstage.MinimumNavigationWidth = 80;
        var page = new RibbonBackstagePageItem { Text = "Info", Icon = new RecordingIcon() };
        var square = new RibbonButtonItem { Text = "Text tile", BackstageNavigationLayout = RibbonBackstageEntryLayout.IconAboveText };
        var exit = new RibbonButtonItem { Text = "Exit", Icon = new RecordingIcon(), BackstageNavigationLayout = RibbonBackstageEntryLayout.Row };
        var divider = new RibbonMenuSeparatorItem { BackstageNavigationLayout = RibbonBackstageEntryLayout.IconAboveText };
        backstage.Items.AddRange(page, divider, square); backstage.FooterItems.Add(exit);
        int S(int value) => RibbonLayoutEngine.Scale(value, dpi);
        var size = new Size(S(900), S(800));
        RibbonBackstageLayout Measure() => RibbonBackstageLayout.Build(size, ribbon.Font, dpi, backstage);
        foreach (var rail in Enum.GetValues<RibbonBackstageNavigationItemLayout>())
        {
            backstage.NavigationItemLayout = rail;
            var layout = Measure();
            var entries = layout.Arrange(backstage).ToDictionary(slot => slot.Item);
            Assert.Equal(rail == RibbonBackstageNavigationItemLayout.Row ? layout.RowHeight : layout.TileModeEntryWidth, entries[page].Bounds.Height);
            Assert.Equal(entries[square].Bounds.Width, entries[square].Bounds.Height);
            Assert.Equal(layout.SeparatorHeight, entries[divider].Bounds.Height);
            Assert.Equal(layout.RowHeight, entries[exit].Bounds.Height);
            Assert.Equal(rtl, layout.IsRtl);
            Assert.True(entries[exit].Clip.Contains(entries[exit].Bounds));
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => exit.BackstageNavigationLayout = (RibbonBackstageEntryLayout)42);
        var property = System.ComponentModel.TypeDescriptor.GetProperties(exit)[nameof(exit.BackstageNavigationLayout)]!;
        Assert.True(property.ShouldSerializeValue(exit));
        property.ResetValue(exit);
        Assert.False(property.ShouldSerializeValue(exit));
        Assert.Equal(RibbonBackstageEntryLayout.Auto, exit.BackstageNavigationLayout);
        var reset = Measure().Arrange(backstage).Single(slot => slot.Item == exit).Bounds;
        Assert.Equal(reset.Width, reset.Height);

        page.BackstageNavigationLayout = exit.BackstageNavigationLayout = RibbonBackstageEntryLayout.Row;
        square.BackstageNavigationLayout = RibbonBackstageEntryLayout.Auto;
        var rowsOnly = Measure();
        Assert.Null(rowsOnly.TileModeEntryWidth);
        Assert.False(rowsOnly.CompactNavigation);
    });

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Square_entries_follow_the_rail_while_text_rows_and_separators_keep_their_heights(int dpi) => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl();
        using var image = new Bitmap(24, 24);
        var backstage = ribbon.Backstage;
        var main = new RibbonBackstagePageItem { Text = "Home", Icon = new RecordingIcon() };
        var command = new RibbonButtonItem { Text = "Open", LargeImage = image };
        var rule = new RibbonMenuSeparatorItem { Image = image };
        var text = new RibbonButtonItem { Text = "Settings" };
        backstage.Items.AddRange(main, command, rule);
        backstage.FooterItems.AddRange(new RibbonBackstagePageItem { Text = "Account", Image = image }, text);
        backstage.MinimumNavigationWidth = 80;
        int S(int value) => RibbonLayoutEngine.Scale(value, dpi);

        foreach (var style in Enum.GetValues<RibbonBackstageStyle>())
        {
            ribbon.Theme = RibbonThemes.Office2024Light with { BackstageStyle = style };
            backstage.NavigationWidth = 110;
            var roomy = new Size(S(950), S(720));
            backstage.NavigationItemLayout = RibbonBackstageNavigationItemLayout.Row;
            var row = RibbonBackstageLayout.Build(roomy, ribbon.Font, dpi, backstage);
            backstage.NavigationItemLayout = RibbonBackstageNavigationItemLayout.IconAboveText;
            var tiles = RibbonBackstageLayout.Build(roomy, ribbon.Font, dpi, backstage);
            var slots = tiles.Arrange(backstage);
            Assert.Equal(row.Page, tiles.Page);
            Assert.Equal(row.Back, tiles.Back);
            Assert.False(tiles.FooterInline);
            Assert.Equal(tiles.Navigation.Width - 2 * tiles.Inset, slots[0].Bounds.Width);
            Assert.All(new[] { slots[0], slots[1], slots[3] }, slot => Assert.Equal(slot.Bounds.Width, slot.Bounds.Height));
            Assert.Equal(row.SeparatorHeight, slots[2].Bounds.Height);
            Assert.Equal(row.RowHeight, slots[4].Bounds.Height);
            Assert.Equal(slots[3].Bounds, tiles.Arrange(backstage, S(20))[3].Bounds);

            backstage.NavigationWidth = 132;
            var wider = RibbonBackstageLayout.Build(roomy, ribbon.Font, dpi, backstage).Arrange(backstage);
            Assert.Equal(wider[0].Bounds.Width, wider[0].Bounds.Height);
            Assert.True(wider[0].Bounds.Width > slots[0].Bounds.Width);

            var narrow = RibbonBackstageLayout.Build(new(S(210), S(720)), ribbon.Font, dpi, backstage);
            Assert.True(narrow.TileModeEntryWidth < wider[0].Bounds.Width);
            Assert.False(narrow.HasNavigationOverflow);

            var shortRail = RibbonBackstageLayout.Build(new(S(950), S(160)), ribbon.Font, dpi, backstage);
            Assert.True(shortRail.FooterInline);
            var arrangement = shortRail.ArrangeNavigation(backstage);
            Assert.True(shortRail.HasNavigationOverflow);
            Assert.Null(shortRail.TileModeEntryWidth);
            Assert.Contains(arrangement.Overflow, item => ReferenceEquals(item, text));
            Assert.IsNotType<RibbonMenuSeparatorItem>(arrangement.Overflow[0]);
            Assert.IsNotType<RibbonMenuSeparatorItem>(arrangement.Overflow[^1]);
            Assert.True(shortRail.Navigation.Contains(arrangement.MoreBounds));
            Assert.All(arrangement.Entries, slot => Assert.True(slot.Bounds.Bottom <= arrangement.MoreBounds.Top));
            Assert.Equal(backstage.NavigationItems.Where(item => item is not RibbonMenuSeparatorItem),
                arrangement.Entries.Select(slot => slot.Item).Concat(arrangement.Overflow).Where(item => item is not RibbonMenuSeparatorItem));
        }
    });

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void More_keeps_tiles_until_the_configured_minimum_no_longer_fits(int dpi) => FoundationTests.Sta(() =>
    {
        int S(int value) => RibbonLayoutEngine.Scale(value, dpi);
        using var ribbon = new RibbonControl { Theme = RibbonThemes.Office2024Light };
        var backstage = ribbon.Backstage;
        backstage.MinimumNavigationWidth = 80;
        backstage.NavigationWidth = 112;
        backstage.NavigationItemLayout = RibbonBackstageNavigationItemLayout.IconAboveText;
        var icon = new RecordingIcon();
        var pages = Enumerable.Range(1, 5).Select(index => new RibbonBackstagePageItem { Text = $"Page {index}", Icon = icon }).ToArray();
        using var separatorImage = new Bitmap(1, 1);
        backstage.Items.AddRange(pages);
        backstage.Items.Insert(1, new RibbonMenuSeparatorItem { Image = separatorImage });
        backstage.FooterItems.Add(new RibbonButtonItem { Text = "Text-only settings" });
        int width = S(950);
        var roomy = RibbonBackstageLayout.Build(new(width, S(900)), ribbon.Font, dpi, backstage);
        int tile = roomy.TileModeEntryWidth!.Value;
        Assert.Equal(2, backstage.MinimumVisibleSquareItems);
        Assert.Throws<ArgumentOutOfRangeException>(() => backstage.MinimumVisibleSquareItems = 0);
        foreach (int minimum in new[] { 2, 3 })
        {
            backstage.MinimumVisibleSquareItems = minimum;
            backstage.SelectedPage = pages[0];
            int height = roomy.Navigation.Top + minimum * tile + roomy.SeparatorHeight + roomy.RowHeight;
            var fitting = RibbonBackstageLayout.Build(new(width, height), ribbon.Font, dpi, backstage);
            var visible = fitting.ArrangeNavigation(backstage);
            Assert.Equal(tile, fitting.TileModeEntryWidth);
            Assert.Equal(minimum, visible.Entries.Count(entry => entry.Item is RibbonBackstagePageItem));
            Assert.Contains(pages[^1], visible.Overflow);
            Assert.Equal(roomy.RowHeight, visible.MoreBounds.Height);

            var shorter = RibbonBackstageLayout.Build(new(width, height - 1), ribbon.Font, dpi, backstage);
            Assert.Null(shorter.TileModeEntryWidth);
            Assert.All(shorter.Arrange(backstage).Where(entry => entry.Item is RibbonBackstagePageItem),
                entry => Assert.Equal(shorter.RowHeight, entry.Bounds.Height));

            backstage.SelectedPage = pages[^1];
            var promoted = RibbonBackstageLayout.Build(new(width, height), ribbon.Font, dpi, backstage).ArrangeNavigation(backstage);
            Assert.Equal(minimum, promoted.Entries.Count(entry => entry.Item is RibbonBackstagePageItem));
            Assert.Same(pages[^1], promoted.Entries[^1].Item);
            Assert.Equal(tile, promoted.Entries[^1].Bounds.Height);
            Assert.Equal(promoted.Entries[^1].Bounds.Bottom, promoted.MoreBounds.Top);
            Assert.DoesNotContain(pages[^1], promoted.Overflow);
        }
    });

    [Fact]
    public void Adaptive_navigation_keeps_handles_and_uses_the_original_pages_and_commands() => FoundationTests.Sta(() =>
    {
        using var form = new Form { ClientSize = new(880, 285), StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000), ShowInTaskbar = false };
        using var painter = new TextProbe();
        using var ribbon = new RibbonControl { FileMenuMode = RibbonFileMenuMode.Backstage, AnimationLevel = RibbonAnimationLevel.None, Renderer = painter };
        using var editor = new TextBox { Text = "Retained document" };
        using var otherEditor = new TextBox();
        form.Controls.Add(ribbon);
        ribbon.FileMenu.Visible = true;
        var backstage = ribbon.Backstage;
        backstage.NavigationWidth = 118;
        backstage.MinimumNavigationWidth = 80;
        var icon = new RecordingIcon();
        var home = new RibbonBackstagePageItem { Text = "Home", Icon = icon, Content = editor };
        var open = new RibbonBackstagePageItem { Text = "Open", Icon = icon, Content = otherEditor };
        var options = new RibbonButtonItem { Text = "Options", KeyTip = "O" };
        bool invoked = false;
        options.Click += (_, _) => invoked = !ribbon.IsBackstageOpen;
        backstage.Items.AddRange(home, open, new RibbonButtonItem { Text = "Save", Icon = icon, Enabled = false });
        backstage.FooterItems.Add(options);
        int changed = 0;
        backstage.NavigationItemLayoutChanged += (_, _) => changed++;
        Assert.Equal(RibbonBackstageNavigationItemLayout.Row, backstage.NavigationItemLayout);
        Assert.Throws<ArgumentOutOfRangeException>(() => backstage.NavigationItemLayout = (RibbonBackstageNavigationItemLayout)42);
        form.Show(); ribbon.IsBackstageOpen = true; Application.DoEvents();
        var surface = ribbon.BackstageSurface!;
        var button = surface.Controls.OfType<ScrollableControl>().SelectMany(control => control.Controls.OfType<Button>())
            .Single(control => control.Text == "Home");
        var navigation = Assert.IsAssignableFrom<ScrollableControl>(button.Parent);
        int rowHeight = button.Height;
        nint buttonHandle = button.Handle, editorHandle = editor.Handle;
        var editorParent = editor.Parent;
        editor.Select(2, 4);

        backstage.NavigationItemLayout = RibbonBackstageNavigationItemLayout.IconAboveText;
        Application.DoEvents();
        Assert.False(navigation.VerticalScroll.Visible);
        Assert.False(navigation.HorizontalScroll.Visible);
        Assert.Equal(rowHeight, button.Height);
        Assert.True(button.Right <= navigation.ClientSize.Width);
        var more = navigation.Controls.OfType<Button>().Single(control => control.Text == "More…");
        Assert.False(more.Visible);
        button.Focus();
        Assert.True(ribbon.ProcessBackstageKey(Keys.End));
        Assert.Equal("Options", RibbonControl.FocusedControl(surface)?.Text);

        form.ClientSize = new(880, 195);
        Application.DoEvents();
        Assert.True(more.Visible);
        Assert.False(navigation.AutoScroll);
        Assert.False(navigation.VerticalScroll.Visible);
        AssertMorePressed(false);
        more.Focus();
        more.PerformClick();
        var popup = Assert.IsType<RibbonPopupSurface>(ribbon.Popups.Top);
        Assert.IsType<RibbonBackstageOverflow>(popup.OwnerElement);
        Assert.Contains(popup.Targets, target => ReferenceEquals(target.Element, open));
        Assert.Contains(popup.Targets, target => target.Element?.Text == "Save" && !target.Enabled);
        Assert.Same(backstage.SectionDivider, Assert.Single(popup.Targets, target => target.Element is RibbonMenuSeparatorItem).Element);
        using (var pixels = new Bitmap(popup.Width, popup.Height)) popup.DrawToBitmap(pixels, popup.ClientRectangle);
        Assert.False(painter.TextFlags[options.Text].HasFlag(TextFormatFlags.HorizontalCenter));
        Assert.Same(home, backstage.SelectedPage);
        AssertMorePressed(true);
        Assert.True(ribbon.ProcessBackstageKey(Keys.Escape));
        Assert.True(ribbon.IsBackstageOpen);
        Assert.True(more.Focused);
        AssertMorePressed(false);
        more.PerformClick();
        ribbon.Popups.Top!.FocusElement(open);
        Assert.True(ribbon.ProcessBackstageKey(Keys.Enter));
        Assert.Same(open, backstage.SelectedPage);
        Assert.False(ribbon.Popups.HasOpen);
        Assert.True(ribbon.IsBackstageOpen);
        var chosen = navigation.Controls.OfType<Button>().Single(control => control.Text == "Open");
        Assert.True(chosen.Visible);
        Assert.True(chosen.Focused);
        Assert.Equal(more.Top, chosen.Bottom);
        AssertMorePressed(false);

        more.PerformClick();
        Assert.DoesNotContain(ribbon.Popups.Top!.Targets, target => ReferenceEquals(target.Element, open));
        form.ClientSize = new(880, 620);
        Application.DoEvents();
        Assert.False(ribbon.Popups.HasOpen);
        Assert.False(more.Visible);
        Assert.Equal(button.Width, button.Height);
        Assert.True(button.Top < chosen.Top);
        form.ClientSize = new(880, navigation.Top + 2 * button.Width + rowHeight);
        Application.DoEvents();
        Assert.True(more.Visible);
        Assert.Equal(chosen.Width, chosen.Height);
        more.PerformClick();
        AssertMorePressed(true);
        more.PerformClick();
        AssertMorePressed(false);
        form.ClientSize = new(880, 620);
        Application.DoEvents();
        backstage.SelectedPage = home;
        home.Icon = null;
        Application.DoEvents();
        Assert.Equal(rowHeight, button.Height);
        home.Icon = icon;
        backstage.NavigationWidth = 126;
        Application.DoEvents();
        Assert.Equal(button.Width, button.Height);
        home.BackstageNavigationLayout = RibbonBackstageEntryLayout.Row;
        Assert.Equal(rowHeight, button.Height);
        home.BackstageNavigationLayout = RibbonBackstageEntryLayout.Auto;
        Assert.Equal(button.Width, button.Height);
        Assert.Equal(buttonHandle, button.Handle);
        Assert.Equal(editorHandle, editor.Handle);
        Assert.Same(editorParent, editor.Parent);
        Assert.Equal("Retained document", editor.Text);
        Assert.Equal((2, 4), (editor.SelectionStart, editor.SelectionLength));
        backstage.NavigationItemLayout = RibbonBackstageNavigationItemLayout.Row;
        Application.DoEvents();
        Assert.Equal(rowHeight, button.Height);
        Assert.Equal(2, changed);
        form.ClientSize = new(880, 195);
        Application.DoEvents();
        Assert.True(more.Visible);
        Assert.Equal(rowHeight, button.Height);
        more.PerformClick();
        ribbon.Popups.Top!.FocusElement(open);
        Assert.True(ribbon.ProcessBackstageKey(Keys.Enter));
        Assert.Same(open, backstage.SelectedPage);
        Assert.Equal(more.Top, chosen.Bottom);
        more.PerformClick();
        ribbon.Popups.Top!.FocusElement(options);
        Assert.True(ribbon.ProcessBackstageKey(Keys.Enter));
        Assert.True(invoked);

        void AssertMorePressed(bool pressed)
        {
            painter.MoreState = null;
            using var pixels = new Bitmap(more.Width, more.Height);
            more.DrawToBitmap(pixels, more.ClientRectangle);
            Assert.Equal((pressed, false), painter.MoreState);
        }
    });

    [Theory]
    [InlineData(96, 67)] [InlineData(120, 84)] [InlineData(144, 100)]
    public void Renderer_scales_and_centers_tile_artwork_and_more(int dpi, int mediumTileIconSize) => FoundationTests.Sta(() =>
    {
        int S(int value) => RibbonLayoutEngine.Scale(value, dpi);
        using var ribbon = new RibbonControl { Theme = RibbonThemes.Office2024Light };
        using var painter = new TextProbe();
        using var canvas = new Bitmap(S(340), S(340));
        using var graphics = Graphics.FromImage(canvas);
        var icon = new RecordingIcon();
        var page = new RibbonBackstagePageItem { Text = "Home", Icon = icon };
        ribbon.Backstage.Items.Add(page);
        ribbon.Backstage.NavigationItemLayout = RibbonBackstageNavigationItemLayout.IconAboveText;
        var context = new RibbonPaintContext(graphics, new(5, 7, S(224), S(224)), ribbon.Theme, ribbon.Font, dpi);
        foreach (var (width, expectedIconSize) in new[] { (88, S(32)), (224, mediumTileIconSize), (320, S(80)) })
        {
            var tile = context with { Bounds = new(5, 7, S(width), S(width)) };
            painter.DrawBackstageEntry(tile, page, selected: true);
            Assert.Equal(new Size(expectedIconSize, expectedIconSize), icon.Bounds.Size);
            Assert.InRange(Math.Abs(2 * icon.Bounds.Left + icon.Bounds.Width - 2 * tile.Bounds.Left - tile.Bounds.Width), 0, 1);
            Assert.True(icon.Bounds.Bottom < painter.Label.Top);
            Assert.True(painter.Flags.HasFlag(TextFormatFlags.HorizontalCenter));
        }
        painter.DrawBackstageEntry(context with { Theme = context.Theme with { BackstageNavigationIconSize = 24 } }, page, selected: true);
        Assert.Equal(S(24), icon.Bounds.Width);

        var row = context with { Bounds = new(5, 7, S(120), S(42)) };
        using var more = new RibbonBackstageOverflow();
        painter.DrawBackstageEntry(row, more, selected: false);
        Assert.True(painter.Flags.HasFlag(TextFormatFlags.HorizontalCenter));
        Assert.Equal(painter.Label.Left - row.Bounds.Left, row.Bounds.Right - painter.Label.Right);
        Assert.Equal(row.Bounds.Height, painter.Label.Height);
        painter.DrawBackstageEntry(row with { BackstageCompactNavigation = true }, more, selected: false);
        Assert.False(painter.Flags.HasFlag(TextFormatFlags.HorizontalCenter));
        Assert.True(painter.Label.Left - row.Bounds.Left > row.Bounds.Right - painter.Label.Right);

        painter.DrawBackstageEntry(row with { BackstageCompactNavigation = true }, page, selected: false);
        Assert.Equal(S(16), icon.Bounds.Width);
        Assert.True(icon.Bounds.Right <= painter.Label.Left);
        ribbon.Backstage.NavigationItemLayout = RibbonBackstageNavigationItemLayout.Row;
        painter.DrawBackstageEntry(row, page, selected: false);
        Assert.Equal(S(16), icon.Bounds.Width);
        ribbon.Backstage.NavigationItemLayout = RibbonBackstageNavigationItemLayout.IconAboveText;
        page.Icon = null;
        painter.DrawBackstageEntry(row, page, selected: false);
        Assert.Equal(row.Bounds.Top, painter.Label.Top);
        Assert.True(painter.Flags.HasFlag(TextFormatFlags.HorizontalCenter));
        Assert.Equal(painter.Label.Left - row.Bounds.Left, row.Bounds.Right - painter.Label.Right);

        page.Icon = icon;
        page.BackstageNavigationLayout = RibbonBackstageEntryLayout.Row;
        foreach (bool rtl in new[] { false, true })
        {
            painter.DrawBackstageEntry(row with { RightToLeft = rtl }, page, selected: false);
            Assert.True(painter.Flags.HasFlag(TextFormatFlags.HorizontalCenter));
            Assert.Equal(painter.Label.Left - row.Bounds.Left, row.Bounds.Right - painter.Label.Right);
            Assert.Equal(row.Bounds.Height, painter.Label.Height);
            Assert.False(icon.Bounds.IsEmpty);
            Assert.True(rtl ? icon.Bounds.Left >= painter.Label.Right : icon.Bounds.Right <= painter.Label.Left);
        }
    });

    private sealed class RecordingIcon : IRibbonIcon
    {
        internal Rectangle Bounds;
        public void Draw(Graphics graphics, Rectangle bounds, RibbonIconContext context) => Bounds = bounds;
    }

    private sealed class TextProbe : RibbonOffice2024Renderer
    {
        internal Rectangle Label;
        internal TextFormatFlags Flags;
        internal readonly Dictionary<string, TextFormatFlags> TextFlags = [];
        internal (bool Pressed, bool Selected)? MoreState;
        public override void DrawBackstageEntry(RibbonPaintContext context, RibbonItem? item, bool selected)
        {
            if (item is RibbonBackstageOverflow) MoreState = (context.Pressed, selected);
            base.DrawBackstageEntry(context, item, selected);
        }
        public override void DrawText(RibbonPaintContext context, string text, Color color, TextFormatFlags flags)
        {
            Label = context.Bounds;
            Flags = flags;
            TextFlags[text] = flags;
            base.DrawText(context, text, color, flags);
        }
    }
}
