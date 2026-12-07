using System.ComponentModel;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class HostedContentAppearanceTests
{
    [Fact]
    public void Retained_content_receives_initial_dark_and_tinted_palettes_without_opening() => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl();
        using var borrowed = new Body();
        var page = new RibbonBackstagePageItem { Text = "Hidden", Visible = false, ContentType = typeof(Body) };
        var menu = new RibbonSplitButtonItem { Content = borrowed };
        var group = new RibbonGroup();
        group.Items.Add(menu);
        var tab = new RibbonTab { Text = "Home" };
        tab.Groups.Add(group);
        ribbon.BeginInit();
        ribbon.Backstage.Items.Add(page);
        ribbon.Tabs.Add(tab);
        Assert.Empty(borrowed.Appearances);
        ribbon.EndInit();

        var owned = Assert.IsType<Body>(page.Content);
        Assert.Equal(RibbonContentSurface.BackstagePage, Assert.Single(owned.Appearances).Surface);
        Assert.Equal(RibbonContentSurface.Popup, Assert.Single(borrowed.Appearances).Surface);
        Assert.False(borrowed.IsHandleCreated);
        Assert.False(owned.IsHandleCreated);

        ribbon.DarkMode = true;
        Assert.True(borrowed.Appearances[^1].IsDarkPalette);
        Assert.True(owned.Appearances[^1].IsDarkBackground);
        Assert.Equal(ribbon.Theme.PopupFill, borrowed.Appearances[^1].Background);
        Assert.Equal(ribbon.Theme.BackstagePageColor.ToArgb(), owned.BackColor.ToArgb());

        ribbon.BeginUpdate();
        ribbon.DarkMode = false;
        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2010Blue;
        Assert.Equal(2, borrowed.Appearances.Count);
        ribbon.EndUpdate();
        Assert.Equal(3, borrowed.Appearances.Count);
        Assert.Equal(3, owned.Appearances.Count);
        var blue = borrowed.Appearances[^1];
        Assert.Same(RibbonThemes.Office2010Blue, blue.Theme);
        Assert.NotEqual(blue.Background.Start, blue.Background.End);
        Assert.NotEqual(Color.White.ToArgb(), blue.BackgroundColor.ToArgb());
        Assert.False(blue.IsDarkPalette);

        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2007Blue;
        Assert.Equal(RibbonThemes.Office2007Blue.PopupFill, borrowed.Appearances[^1].Background);
        tab.Text = "Commands";
        Assert.Equal(4, borrowed.Appearances.Count);
        Assert.Equal(4, owned.Appearances.Count);

        menu.Content = null;
        menu.Content = borrowed;
        Assert.Equal(5, borrowed.Appearances.Count);
        menu.Content = null;
        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        Assert.Equal(5, borrowed.Appearances.Count);
        Assert.False(borrowed.IsDisposed);
        Assert.Same(owned, page.Content);
    });

    [Fact]
    public void Custom_gallery_presenters_keep_their_colors_and_receive_the_current_palette() => FoundationTests.Sta(() =>
    {
        using var form = new Form { StartPosition = FormStartPosition.Manual, Bounds = new(-16000, -16000, 1100, 540), ShowInTaskbar = false };
        using var ribbon = new RibbonControl();
        var gallery = new RibbonGalleryItem { Text = "Styles", IsInRibbon = true };
        var inline = new List<GalleryBody>();
        var expanded = new List<GalleryBody>();
        gallery.InRibbonPresenterFactory = () => Create(inline);
        gallery.DropDownPresenterFactory = () => Create(expanded);
        gallery.Items.Add(new RibbonGalleryTile { Text = "Default" });
        var group = new RibbonGroup { Text = "Styles" };
        group.Items.Add(gallery);
        var home = new RibbonTab { Text = "Home" };
        home.Groups.Add(group);
        var other = new RibbonTab { Text = "Other" };
        ribbon.Tabs.AddRange(home, other);
        form.Controls.Add(ribbon);
        form.Show();
        Application.DoEvents();

        var strip = Assert.Single(inline);
        Assert.Equal(RibbonContentSurface.InlineGallery, Assert.Single(strip.Appearances).Surface);
        Assert.Equal(Color.Plum, strip.BackColor);
        ribbon.SelectedTab = other;
        ribbon.DarkMode = true;
        Assert.True(strip.Appearances[^1].IsDarkPalette);
        Assert.Empty(expanded);
        ribbon.SelectedTab = home;
        Assert.Equal(2, strip.Appearances.Count);
        Assert.Equal(Color.Plum, strip.BackColor);

        gallery.ShowDropDown();
        var first = Assert.Single(expanded);
        Assert.True(Assert.Single(first.Appearances).IsDarkBackground);
        Assert.Equal(Color.Plum, first.BackColor);
        ribbon.DarkMode = false;
        Assert.False(first.Appearances[^1].IsDarkPalette);
        Assert.Equal(2, first.Appearances.Count);
        Assert.True(first.IsDisposed);
        gallery.ShowDropDown();
        var reopened = expanded[^1];
        Assert.NotSame(first, reopened);
        Assert.False(Assert.Single(reopened.Appearances).IsDarkBackground);

        static GalleryBody Create(List<GalleryBody> views)
        {
            var view = new GalleryBody();
            views.Add(view);
            return view;
        }
    });

    [Fact]
    public void Application_menu_panes_and_designer_initialization_follow_their_own_context() => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl { BuiltInTheme = RibbonBuiltInTheme.Office2010Blue };
        using var pane = new Body();
        var authored = ribbon.ApplicationMenu.DefaultPane;
        ribbon.Site = new DesignSite(ribbon);
        ribbon.BeginInit();
        authored.Content = pane;
        ribbon.EndInit();
        Assert.Empty(pane.Appearances);
        ribbon.Site = null;
        ribbon.BeginInit();
        ribbon.EndInit();
        var appearance = Assert.Single(pane.Appearances);
        Assert.Equal(RibbonContentSurface.ApplicationMenuPane, appearance.Surface);
        Assert.Equal(ribbon.Theme.ApplicationMenuAppearance!.DefaultPaneBackground, appearance.Background);
    });

    [Fact]
    public void Custom_options_pages_follow_the_live_customize_dialog_without_losing_edits() => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl();
        using var dialog = new RibbonQuickAccessCustomizationForm(ribbon, "test.appearance");
        using var page = new OptionsPage { Text = "Editor" };
        using var field = new TextBox { Text = "Pending edit" };
        page.Controls.Add(field);
        var selection = dialog.SelectedPage;
        dialog.Pages.Add(page);

        Assert.Equal(RibbonContentSurface.OptionsPage, Assert.Single(page.Appearances).Surface);
        Assert.False(page.IsHandleCreated);
        Assert.Same(selection, dialog.SelectedPage);

        ribbon.DarkMode = true;
        Assert.True(page.Appearances[^1].IsDarkBackground);
        Assert.Equal(page.Appearances[^1].BackgroundColor.ToArgb(), dialog.BackColor.ToArgb());
        Assert.Equal(ribbon.Theme.Foreground, dialog.Editor.ForeColor);
        Assert.Equal(ribbon.Theme.Foreground, dialog.RibbonEditor.ForeColor);

        ribbon.BeginUpdate();
        ribbon.DarkMode = false;
        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2007Blue;
        Assert.Equal(2, page.Appearances.Count);
        ribbon.EndUpdate();
        var blue = page.Appearances[^1];
        Assert.Equal(3, page.Appearances.Count);
        Assert.Equal(ribbon.Theme.OptionsAppearance!.BackgroundFill, blue.Background);
        Assert.NotEqual(blue.Background.Start, blue.Background.End);
        Assert.Equal("Pending edit", field.Text);
        Assert.Same(selection, dialog.SelectedPage);

        dialog.Pages.Remove(page);
        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2010Blue;
        Assert.Equal(3, page.Appearances.Count);
        dialog.Pages.Add(page);
        Assert.Same(RibbonThemes.Office2010Blue, page.Appearances[^1].Theme);
    });

    [Fact]
    public void A_custom_dialog_and_its_page_receive_colors_on_the_same_window_across_palette_changes() => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl();
        using var dialog = new OptionsDialog(ribbon) { StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000) };
        using var page = new OptionsPage { Text = "Editor" };
        var input = new TextBox { Text = "Unsaved draft" };
        page.Controls.Add(input);
        dialog.Pages.Add(page);
        Assert.Empty(dialog.Appearances);
        dialog.Show();
        Application.DoEvents();

        Assert.Equal(RibbonContentSurface.OptionsDialog, Assert.Single(dialog.Appearances).Surface);
        nint handle = input.Handle;
        ribbon.DarkMode = true;
        Assert.True(dialog.Appearances[^1].IsDarkPalette);
        Assert.True(page.Appearances[^1].IsDarkPalette);
        Assert.Equal(handle, input.Handle);
        Assert.Equal("Unsaved draft", input.Text);
        Assert.Same(page, dialog.SelectedPage);
        dialog.Close();
        ribbon.DarkMode = false;
        Assert.Equal(2, dialog.Appearances.Count);
        Assert.Equal(2, page.Appearances.Count);
    });

    private sealed class OptionsDialog(RibbonControl ribbon) : RibbonOptionsDialog(ribbon), IRibbonAppearanceAware
    {
        internal List<RibbonContentAppearance> Appearances { get; } = [];
        public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance) => Appearances.Add(appearance);
    }

    private sealed class OptionsPage : RibbonOptionsPage, IRibbonAppearanceAware
    {
        internal List<RibbonContentAppearance> Appearances { get; } = [];
        public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance) => Appearances.Add(appearance);
    }

    public class Body : UserControl, IRibbonAppearanceAware
    {
        internal List<RibbonContentAppearance> Appearances { get; } = [];
        public virtual void OnRibbonAppearanceChanged(RibbonContentAppearance appearance)
        {
            Appearances.Add(appearance);
            BackColor = appearance.BackgroundColor;
            ForeColor = appearance.Foreground;
        }
    }

    private sealed class GalleryBody : Body, IRibbonGalleryPresenter
    {
        public override void OnRibbonAppearanceChanged(RibbonContentAppearance appearance)
        {
            base.OnRibbonAppearanceChanged(appearance);
            BackColor = Color.Plum;
        }
        public void Synchronize(RibbonGalleryPresenterContext context) { }
        public override Size GetPreferredSize(Size proposedSize) => new(180, 85);
        public Rectangle GetItemBounds(RibbonGalleryTile item) => new(0, 0, 40, 20);
        public RibbonGalleryTile? HitTest(Point location) => null;
        public RibbonGalleryTile? Navigate(RibbonGalleryTile? current, Keys key) => null;
        public void Reveal(RibbonGalleryTile item) { }
        public bool CanScrollBackward => false;
        public bool CanScrollForward => false;
        public void ScrollView(RibbonGalleryScroll amount) { }
    }

    private sealed class DesignSite(IComponent component) : ISite
    {
        public IComponent Component => component;
        public IContainer? Container => null;
        public bool DesignMode => true;
        public string? Name { get; set; }
        public object? GetService(Type serviceType) => null;
    }
}
