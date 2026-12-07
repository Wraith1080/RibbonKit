using System.ComponentModel;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class BackstageNavigationTests
{
    [Fact]
    public void Empty_footer_preserves_layout_and_owned_component_contracts() => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl(); var backstage = ribbon.Backstage;
        Assert.Empty(backstage.FooterItems);
        Assert.Equal(DesignerSerializationVisibility.Content, TypeDescriptor.GetProperties(backstage)[nameof(backstage.FooterItems)]!.SerializationVisibility);
        var before = RibbonBackstageLayout.Build(new(900, 500), ribbon.Font, 96);
        var after = RibbonBackstageLayout.Build(new(900, 500), ribbon.Font, 96, backstage);
        Assert.Equal(before, after);
        var separator = new RibbonMenuSeparatorItem { Id = "separator" }; backstage.FooterItems.Add(separator);
        Assert.Same(backstage, separator.Parent); Assert.Contains(separator, ribbon.AllElements);
        Assert.Throws<InvalidOperationException>(() => backstage.Items.Add(separator));
        Assert.Throws<ArgumentException>(() => backstage.Items.Add(new RibbonButtonItem { Id = separator.Id }));
        separator.Dispose(); Assert.Empty(backstage.FooterItems);
        var command = new RibbonButtonItem(); backstage.FooterItems.Add(command); ribbon.Dispose(); Assert.True(command.IsDisposed);
    });

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Footer_is_pinned_when_rows_fit_and_the_selected_page_can_move_above_more(int dpi) => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl(); var backstage = ribbon.Backstage;
        for (int i = 0; i < 15; i++) backstage.Items.Add(new RibbonButtonItem { Text = "Command " + i });
        var mainRule = new RibbonMenuSeparatorItem(); backstage.Items.Insert(1, mainRule);
        var rule = new RibbonMenuSeparatorItem(); var page = new RibbonBackstagePageItem { Text = "Options" };
        backstage.FooterItems.AddRange(rule, page, new RibbonButtonItem { Visible = false, Text = "Hidden" });
        var layout = RibbonBackstageLayout.Build(new(1200, RibbonLayoutEngine.Scale(1000, dpi)), ribbon.Font, dpi, backstage);
        Assert.False(layout.FooterInline); Assert.Equal(layout.Navigation.Bottom, layout.Footer.Top);
        Assert.False(layout.HasNavigationOverflow);
        var first = layout.Arrange(backstage);
        Assert.Equal(RibbonLayoutEngine.Scale(9, dpi), first.Single(slot => slot.Item == mainRule).Bounds.Height);
        Assert.Equal(layout.Footer.Bottom - layout.Inset, first.Single(slot => slot.Item == page).Bounds.Bottom);
        Assert.DoesNotContain(first, slot => !slot.Item.Visible);
        var shortLayout = RibbonBackstageLayout.Build(new(1200, layout.Navigation.Top + 2 * layout.RowHeight), ribbon.Font, dpi, backstage);
        var arrangement = shortLayout.ArrangeNavigation(backstage);
        Assert.True(shortLayout.HasNavigationOverflow); Assert.True(shortLayout.Footer.IsEmpty);
        var promoted = Assert.Single(arrangement.Entries);
        Assert.Same(page, promoted.Item);
        Assert.Equal(arrangement.MoreBounds.Top, promoted.Bounds.Bottom);
        Assert.True(shortLayout.Navigation.Contains(arrangement.MoreBounds));
        Assert.Equal(15, arrangement.Overflow.Count(item => item is not RibbonMenuSeparatorItem));
        Assert.DoesNotContain(arrangement.Overflow, item => item == page || !item.Visible);
    });

    [Fact]
    public void Main_and_bottom_entries_share_one_section_divider_in_the_rail_and_more() => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl();
        var backstage = ribbon.Backstage;
        var info = new RibbonBackstagePageItem { Text = "Info" };
        var save = new RibbonButtonItem { Text = "Save" };
        var options = new RibbonButtonItem { Text = "Options" };
        backstage.Items.AddRange(info, save);
        backstage.FooterItems.Add(options);

        RibbonBackstageLayout Build(int height) => RibbonBackstageLayout.Build(new(900, height), ribbon.Font, 96, backstage);
        var roomy = Build(600);
        var rail = roomy.ArrangeNavigation(backstage);
        var divider = Assert.Single(rail.Entries, entry => entry.Item is RibbonMenuSeparatorItem);
        Assert.True(divider.Footer);
        Assert.Equal(roomy.Footer.Top, divider.Bounds.Top);
        Assert.Equal(rail.Entries[^1].Bounds.Top, divider.Bounds.Bottom);
        Assert.DoesNotContain(divider.Item, backstage.NavigationItems);

        int shortHeight = roomy.Navigation.Top + 2 * roomy.RowHeight;
        var more = Build(shortHeight).ArrangeNavigation(backstage);
        Assert.Equal(new[] { save, divider.Item, options }, more.Overflow);

        var authored = new RibbonMenuSeparatorItem();
        backstage.FooterItems.Insert(0, authored);
        Assert.Same(authored, Assert.Single(Build(600).Arrange(backstage), entry => entry.Item is RibbonMenuSeparatorItem).Item);
        Assert.Equal(new RibbonItem[] { save, authored, options }, Build(shortHeight).ArrangeNavigation(backstage).Overflow);
        save.Visible = false;
        Assert.Equal(new[] { options }, Build(shortHeight).ArrangeNavigation(backstage).Overflow);
        options.Visible = false;
        authored.Visible = false;
        Assert.Single(Build(600).Arrange(backstage));
    });

    [Fact]
    public void Footer_caption_affects_auto_width_and_selection_fallback_crosses_sections() => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl(); var backstage = ribbon.Backstage;
        var main = new RibbonBackstagePageItem(); var footer = new RibbonBackstagePageItem { Text = new string('W', 100) };
        backstage.Items.Add(main); var narrow = RibbonBackstageLayout.Build(new(1000, 500), ribbon.Font, 96, backstage);
        backstage.FooterItems.Add(footer); var wide = RibbonBackstageLayout.Build(new(1000, 500), ribbon.Font, 96, backstage);
        Assert.True(wide.Page.Left > narrow.Page.Left); Assert.Same(main, backstage.SelectedPage);
        main.Visible = false; Assert.Same(footer, backstage.SelectedPage);
        main.Visible = true; footer.Dispose(); Assert.Same(main, backstage.SelectedPage); Assert.Empty(backstage.FooterItems);
    });

    [Fact]
    public void Footer_content_types_initialize_at_end_init_and_remain_owned() => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl(); ribbon.BeginInit();
        var page = new RibbonBackstagePageItem { ContentType = typeof(BackstageContentInitializationTests.Body), Visible = false };
        ribbon.Backstage.FooterItems.Add(page); Assert.Null(page.Content); ribbon.EndInit();
        var body = Assert.IsType<BackstageContentInitializationTests.Body>(page.Content);
        Assert.False(ribbon.IsBackstageOpen); ribbon.Dispose(); Assert.True(body.IsDisposed);
    });

    [Fact]
    public void Native_footer_keyboard_separators_and_resize_keep_live_page_handles_and_state() => FoundationTests.Sta(() =>
    {
        using var form = new Form { ClientSize = new(900, 600) };
        using var content = new TextBox { Text = "Native notes" };
        var ribbon = new RibbonControl { FileMenuMode = RibbonFileMenuMode.Backstage, AnimationLevel = RibbonAnimationLevel.None }; form.Controls.Add(ribbon); ribbon.FileMenu.Visible = true;
        var main = new RibbonBackstagePageItem { Text = "Info" };
        var footer = new RibbonBackstagePageItem { Text = "Options", KeyTip = "O", Content = content };
        var separator = new RibbonMenuSeparatorItem { KeyTip = "X" }; int clicks = 0;
        var command = new RibbonButtonItem { Text = "Exit", KeyTip = "E" }; command.Click += (_, _) => clicks++;
        ribbon.Backstage.Items.Add(main); ribbon.Backstage.FooterItems.AddRange(separator, footer, command);
        form.Show(); ribbon.IsBackstageOpen = true; Application.DoEvents();
        var surface = ribbon.BackstageSurface!; var all = Descendants(surface).ToArray();
        var rule = all.Single(control => control.AccessibleRole == AccessibleRole.Separator);
        Assert.False(rule.CanSelect); Assert.False(rule.TabStop);
        var option = all.Single(control => control is IButtonControl && control.Text == "Options");
        var exit = all.Single(control => control is IButtonControl && control.Text == "Exit");
        Assert.NotSame(option.Parent, all.Single(control => control is IButtonControl && control.Text == "Info").Parent);
        ribbon.ProcessBackstageKey(Keys.End); Assert.True(exit.Focused);
        ribbon.ProcessBackstageKey(Keys.Up); Assert.True(option.Focused);
        ribbon.ProcessBackstageKey(Keys.Up); Assert.Equal("Info", RibbonControl.FocusedControl(surface)!.Text);
        ribbon.ActivateBackstage(separator); separator.PerformClick(); Assert.True(ribbon.IsBackstageOpen); Assert.Equal(0, clicks);
        surface.ToggleKeyTips(); ribbon.ProcessBackstageKey(Keys.X); Assert.Equal(0, clicks); Assert.Same(main, ribbon.Backstage.SelectedPage);
        ribbon.ProcessBackstageKey(Keys.O); Assert.Same(footer, ribbon.Backstage.SelectedPage);
        var parent = content.Parent; var handle = content.Handle; content.Select(2, 4);
        var info = all.Single(control => control is IButtonControl && control.Text == "Info");
        form.ClientSize = new(900, info.Parent!.Top + 2 * option.Height); Application.DoEvents();
        var more = all.OfType<Button>().Single(control => control.Text == "More…");
        Assert.Same(option.Parent, info.Parent);
        var navigation = Assert.IsAssignableFrom<ScrollableControl>(option.Parent);
        Assert.False(navigation.VerticalScroll.Visible);
        Assert.True(option.Visible);
        Assert.Equal(more.Top, option.Bottom);
        Assert.False(exit.Visible);
        more.PerformClick();
        var popup = Assert.IsType<RibbonPopupSurface>(ribbon.Popups.Top);
        Assert.True(ribbon.ProcessBackstageKey(Keys.End));
        Assert.Same(command, popup.FocusedElement);
        Assert.True(ribbon.ProcessBackstageKey(Keys.Escape));
        Assert.True(more.Focused);
        form.ClientSize = new(900, 600); Application.DoEvents();
        Assert.False(more.Visible);
        Assert.Same(parent, content.Parent); Assert.Equal(handle, content.Handle); Assert.Equal("Native notes", content.Text);
        Assert.Equal(2, content.SelectionStart); Assert.Equal(4, content.SelectionLength);
        surface.ToggleKeyTips(); ribbon.ProcessBackstageKey(Keys.E); Assert.Equal(1, clicks); Assert.False(ribbon.IsBackstageOpen);
    });

    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2007Blue)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue)]
    [InlineData(RibbonBuiltInTheme.Office2024Light)]
    public void More_popup_displays_and_routes_keytips_in_its_own_scope(RibbonBuiltInTheme theme) => FoundationTests.Sta(() =>
    {
        using var form = new Form { ClientSize = new(880, 290), ShowInTaskbar = false };
        using var painter = new KeyTipProbe();
        var ribbon = new RibbonControl { Renderer = painter, BuiltInTheme = theme, FileMenuMode = RibbonFileMenuMode.Backstage, AnimationLevel = RibbonAnimationLevel.None };
        ribbon.FileMenu.Visible = true;
        form.Controls.Add(ribbon);
        var info = new RibbonBackstagePageItem { Text = "Info", KeyTip = "I" };
        ribbon.Backstage.Items.Add(info);
        for (int i = 0; i < 8; i++) ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Page " + i });
        var page = new RibbonBackstagePageItem { Text = "Last page", KeyTip = "ZZ" };
        var action = new RibbonButtonItem { Text = "Run Action", KeyTip = "ZY" };
        int clicks = 0;
        action.Click += (_, _) => clicks++;
        ribbon.Backstage.Items.AddRange(page, action);

        form.Show(); ribbon.IsBackstageOpen = true; Application.DoEvents();
        var surface = ribbon.BackstageSurface!;
        var more = Descendants(surface).OfType<Button>().Single(button => button.Text == "More…");
        using var filter = new RibbonInputFilter(ribbon);
        Assert.True(more.Visible);
        Assert.False(Filter(surface, Keys.Menu, 0x104));
        Assert.True(Filter(surface, Keys.Menu, 0x105));
        Assert.True(Filter(surface, Keys.M));
        var popup = Assert.IsType<RibbonPopupSurface>(ribbon.Popups.Top);
        Assert.Contains("ZZ", Badges(popup));
        var allBadges = painter.Tips.Count;
        Assert.Contains("ZY", painter.Tips);

        Assert.True(Filter(popup, Keys.Z));
        Assert.Equal(new[] { "ZZ", "ZY" }, Badges(popup));
        Assert.True(allBadges > painter.Tips.Count);
        Assert.True(Filter(popup, Keys.Escape));
        Assert.Null(ribbon.Popups.Top);
        Assert.True(ribbon.IsBackstageOpen);
        Assert.True(more.Focused);

        Assert.True(ribbon.ProcessBackstageKey(Keys.M));
        Assert.True(ribbon.ProcessBackstageKey(Keys.Z));
        Assert.True(ribbon.ProcessBackstageKey(Keys.Z));
        Assert.Same(page, ribbon.Backstage.SelectedPage);
        Assert.Null(ribbon.Popups.Top);

        more.PerformClick();
        popup = Assert.IsType<RibbonPopupSurface>(ribbon.Popups.Top);
        Assert.Empty(Badges(popup));
        Assert.True(Filter(popup, Keys.F10));
        Assert.True(popup.Focused);
        Assert.Contains("ZY", Badges(popup));
        ribbon.ExitKeyTips(false);
        Assert.Empty(Badges(popup));
        Assert.True(Filter(popup, Keys.F10));
        Assert.True(Filter(popup, Keys.Z));
        Assert.True(Filter(popup, Keys.Y));
        Assert.Equal(1, clicks);
        Assert.False(ribbon.IsBackstageOpen);

        bool Filter(Control origin, Keys key, int messageId = 0x100)
        {
            var message = Message.Create(origin.Handle, messageId, (nint)key, 0);
            return filter.PreFilterMessage(ref message);
        }

        List<string> Badges(RibbonPopupSurface menu)
        {
            painter.Tips.Clear();
            using var image = new Bitmap(menu.Width, menu.Height);
            menu.DrawToBitmap(image, menu.ClientRectangle);
            return painter.Tips;
        }
    });

    private sealed class KeyTipProbe : RibbonOffice2024Renderer
    {
        internal readonly List<string> Tips = [];

        public override void DrawKeyTip(RibbonPaintContext context, string keys)
        {
            Tips.Add(keys);
            base.DrawKeyTip(context, keys);
        }
    }

    private static IEnumerable<Control> Descendants(Control parent) => parent.Controls.Cast<Control>().SelectMany(control => new[] { control }.Concat(Descendants(control)));
}
