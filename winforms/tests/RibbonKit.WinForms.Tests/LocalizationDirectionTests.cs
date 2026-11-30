using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class LocalizationDirectionTests
{
    [Fact]
    public void Culture_and_provider_remeasure_the_default_and_preserve_authored_file_text() => FoundationTests.Sta(() =>
    {
        var original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            using var ribbon = new RibbonControl { Width = 800 };
            ribbon.FileMenu.Visible = true;
            var id = ribbon.FileMenu.Id;
            var file = TypeDescriptor.GetProperties(ribbon.FileMenu)[nameof(RibbonElement.Text)]!;
            int Width() => ribbon.Snapshot.Targets.Single(t => t.Kind == TargetKind.FileMenu).Bounds.Width;
            EqualText("File");
            int english = Width();
            using var options = new RibbonOptionsDialog(ribbon);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar-SA");
            RibbonLocalization.Refresh();
            EqualText("ملف");
            Assert.Equal("خيارات", options.Text);
            Assert.Equal(RightToLeft.No, ribbon.RightToLeft);
            using var translated = new RibbonControl { RightToLeft = RightToLeft.Yes };
            Assert.Equal("ملف", translated.FileMenu.Text);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("id-ID");
            RibbonLocalization.Refresh();
            EqualText("File");
            Assert.Equal("Options", options.Text);
            Assert.Equal(english, Width());

            RibbonLocalization.Provider = new WideFileProvider();
            Assert.True(Width() > english);
            Assert.Equal("Options", options.Text);
            ribbon.FileMenu.Text = "File";
            RibbonLocalization.Provider = null;
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar");
            RibbonLocalization.Refresh();
            EqualText("File");
            Assert.True(file.ShouldSerializeValue(ribbon.FileMenu));
            file.ResetValue(ribbon.FileMenu);
            EqualText("ملف");
            Assert.False(file.ShouldSerializeValue(ribbon.FileMenu));

            void EqualText(string expected)
            {
                Assert.Equal(expected, ribbon.FileMenu.Text);
                Assert.Equal(id, ribbon.FileMenu.Id);
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
            RibbonLocalization.Provider = null;
        }
    });

    [Fact]
    public void Header_body_quick_access_and_split_targets_mirror_for_every_palette() => FoundationTests.Sta(() =>
    {
        using var ribbon = CreateRibbon(out _, out _);
        ribbon.FileMenu.Visible = true;
        ribbon.QuickAccessVisible = true;
        ribbon.QuickAccessPosition = RibbonQuickAccessPosition.TabRow;
        ribbon.QuickAccessItems.Add(new RibbonButtonItem { Text = "Save" });
        ribbon.QuickAccessMaxWidth = 90;
        for (int i = 0; i < 12; i++)
            ribbon.Tabs.Add(new RibbonTab { Text = "Long tab label " + i });
        var split = new RibbonSplitButtonItem { Text = "Open", Layout = RibbonSplitButtonLayout.Horizontal };
        ribbon.Tabs[0].Groups[0].Items.Add(split);
        foreach (var theme in Enum.GetValues<RibbonBuiltInTheme>())
        foreach (bool dark in new[] { false, true })
        foreach (var mode in Enum.GetValues<RibbonLayoutMode>())
        {
            ribbon.BuiltInTheme = theme;
            ribbon.DarkMode = dark;
            ribbon.LayoutMode = mode;
            ribbon.RightToLeft = RightToLeft.No;
            var ltr = ribbon.Snapshot;
            Assert.Contains(ltr.Targets, t => t.Kind == TargetKind.TabNext);
            ribbon.RightToLeft = RightToLeft.Yes;
            var rtl = ribbon.Snapshot;
            Assert.Equal(ltr.Targets.Count, rtl.Targets.Count);
            var axis = ribbon.ClientRectangle;
            Assert.Equal(RibbonDirection.Mirror(ltr.BodyViewport, axis), rtl.BodyViewport);
            Assert.Equal(RibbonDirection.Mirror(ltr.QuickAccessBounds, axis), rtl.QuickAccessBounds);
            for (int i = 0; i < ltr.Targets.Count; i++)
            {
                Assert.Equal(RibbonDirection.Mirror(ltr.Targets[i], axis), rtl.Targets[i]);
                var visible = rtl.Targets[i].VisibleBounds;
                if (visible.Width > 2 && visible.Height > 2)
                    Assert.True(rtl.Targets[i].Contains(new(visible.X + visible.Width / 2, visible.Y + visible.Height / 2)));
            }
            using var bitmap = new Bitmap(ribbon.Width, ribbon.Height);
            ribbon.DrawToBitmap(bitmap, new(Point.Empty, bitmap.Size));
        }
    });

    [Fact]
    public void Owned_popup_and_mixed_direction_editors_keep_their_state() => FoundationTests.Sta(() =>
    {
        using var form = new Form { Width = 900, Height = 480, RightToLeft = RightToLeft.Yes };
        using var ribbon = CreateRibbon(out var dropdown, out var input);
        using var page = new Panel { Dock = DockStyle.Fill };
        var inherited = new TextBox { Text = "تقرير 32" };
        var explicitLeft = new TextBox { Top = 30, RightToLeft = RightToLeft.No, Text = "ID-32 تقرير" };
        page.Controls.AddRange([inherited, explicitLeft]);
        form.Controls.AddRange([page, ribbon]);
        form.Show();
        Application.DoEvents();

        var editor = Assert.IsAssignableFrom<TextBox>(ribbon.Editors.EditorFor(input));
        var handles = new[] { inherited.Handle, explicitLeft.Handle, editor.Handle };
        Assert.Equal(RightToLeft.Yes, inherited.RightToLeft);
        Assert.Equal(RightToLeft.No, explicitLeft.RightToLeft);
        explicitLeft.Select(2, 4);
        editor.Select(1, 3);
        dropdown.ShowDropDown();
        var popup = Assert.Single(ribbon.Popups.Surfaces);
        var popupHandle = popup.Handle;
        ribbon.RightToLeft = RightToLeft.Yes;
        RibbonLocalization.Refresh();
        Assert.Same(popup, Assert.Single(ribbon.Popups.Surfaces));
        Assert.Equal(popupHandle, popup.Handle);
        Assert.Equal(handles, new[] { inherited.Handle, explicitLeft.Handle, editor.Handle });
        Assert.Equal((2, 4), (explicitLeft.SelectionStart, explicitLeft.SelectionLength));
        Assert.Equal((1, 3), (editor.SelectionStart, editor.SelectionLength));
        Assert.Equal("Report تقرير", input.Value);
        dropdown.CloseDropDown();
        Assert.Empty(ribbon.Popups.Surfaces);
    });

    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2007Blue)]
    [InlineData(RibbonBuiltInTheme.Office2024Light)]
    public void Live_file_surfaces_mirror_panes_and_keep_backstage_page_handles(RibbonBuiltInTheme theme) => FoundationTests.Sta(() =>
    {
        using var form = new Form { Width = 980, Height = 580 };
        using var ribbon = CreateRibbon(out _, out _);
        ribbon.BuiltInTheme = theme;
        ribbon.FileMenu.Visible = true;
        ribbon.FileMenu.Items.Add(new RibbonButtonItem { Text = "Recent documents" });
        ribbon.ApplicationMenu.DefaultPane.Items.Add(new RibbonButtonItem { Text = "A document" });
        ribbon.ApplicationMenu.FooterItems.Add(new RibbonButtonItem { Text = "Close" });
        var page = new RibbonBackstagePageItem { Text = "Information" };
        var content = new UserControl { Size = new(200, 120) };
        var editor = new TextBox { Text = "Quarter 3 — تقرير", RightToLeft = RightToLeft.No };
        content.Controls.Add(editor);
        page.Content = content;
        ribbon.Backstage.Items.Add(page);
        form.Controls.Add(ribbon);
        form.Show();
        Application.DoEvents();

        ribbon.FileMenu.ShowDropDown();
        var popup = Assert.Single(ribbon.Popups.Surfaces);
        var ltr = popup.ApplicationLayout!;
        Assert.True(ltr.Navigation.Right < ltr.Pane.Right);
        ribbon.RightToLeft = RightToLeft.Yes;
        Assert.Same(popup, Assert.Single(ribbon.Popups.Surfaces));
        var rtl = popup.ApplicationLayout!;
        var axis = new Rectangle(Point.Empty, rtl.Size);
        Assert.Equal(RibbonDirection.Mirror(ltr.Navigation, axis), rtl.Navigation);
        Assert.Equal(RibbonDirection.Mirror(ltr.Pane, axis), rtl.Pane);
        Assert.True(Screen.FromControl(popup).WorkingArea.Contains(popup.PointToScreen(Point.Empty)));
        ribbon.FileMenu.CloseDropDown();

        ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
        ribbon.IsBackstageOpen = true;
        Assert.True(ribbon.IsBackstageOpen);
        var surface = Assert.IsType<RibbonBackstageSurface>(ribbon.BackstageSurface);
        var right = surface.NavigationBounds;
        Assert.True(right.Left >= surface.PageArea.Right);
        var handle = editor.Handle;
        editor.Select(2, 5);
        ribbon.RightToLeft = RightToLeft.No;
        Assert.Same(surface, ribbon.BackstageSurface);
        Assert.True(ribbon.IsBackstageOpen);
        Assert.Equal(handle, editor.Handle);
        Assert.Equal((2, 5), (editor.SelectionStart, editor.SelectionLength));
        Assert.Equal(RibbonDirection.Mirror(right, surface.ClientRectangle), surface.NavigationBounds);
        ribbon.IsBackstageOpen = false;
        Assert.False(ribbon.IsBackstageOpen);
    });

    [Fact]
    public void Rtl_arrow_order_and_explicit_keytip_activate_the_same_tab() => FoundationTests.Sta(() =>
    {
        using var form = new Form { Width = 800, Height = 400 };
        using var ribbon = CreateRibbon(out _, out _);
        var second = new RibbonTab { Text = "إدراج", KeyTip = "I" };
        ribbon.Tabs.Add(second);
        form.Controls.Add(ribbon);
        form.Show();
        Application.DoEvents();
        ribbon.RightToLeft = RightToLeft.Yes;
        ribbon.FocusElement(ribbon.Tabs[0]);
        Assert.True(ribbon.ProcessRibbonKey(Keys.Left));
        Assert.Same(second, ribbon.SelectedTab);
        Assert.True(ribbon.ProcessRibbonKey(Keys.Right));
        Assert.Same(ribbon.Tabs[0], ribbon.SelectedTab);
        ribbon.ToggleKeyTips();
        Assert.True(ribbon.ProcessRibbonKey(Keys.I));
        Assert.Same(second, ribbon.SelectedTab);
    });

    [Fact]
    public void Custom_content_receives_direction_and_culture_while_hidden_or_open() => FoundationTests.Sta(() =>
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            using var form = new Form { Width = 900, Height = 500 };
            using var ribbon = CreateRibbon(out var dropdown, out _);
            using var dropdownContent = new LocalizedContent();
            using var backstageContent = new LocalizedContent();
            dropdown.Content = dropdownContent;
            ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Content = backstageContent });
            var presenter = new LocalizedPresenter();
            var gallery = new RibbonGalleryItem { Text = "Styles", DropDownPresenterFactory = () => presenter };
            gallery.Items.Add(new RibbonGalleryTile { Text = "Heading" });
            ribbon.Tabs[0].Groups[0].Items.Add(gallery);
            using var options = new RibbonOptionsDialog(ribbon);
            var page = new LocalizedOptionsPage();
            options.Pages.Add(new RibbonOptionsPage());
            options.Pages.Add(page);
            form.Controls.Add(ribbon);
            form.Show();
            Application.DoEvents();
            dropdown.ShowDropDown();
            var popupHandle = Assert.Single(ribbon.Popups.Surfaces).Handle;

            ribbon.RightToLeft = RightToLeft.Yes;
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar");
            RibbonLocalization.Refresh();
            Assert.Equal(popupHandle, Assert.Single(ribbon.Popups.Surfaces).Handle);
            Check(dropdownContent.Current, RibbonContentSurface.Popup, "ar", RightToLeft.Yes);
            Check(backstageContent.Current, RibbonContentSurface.BackstagePage, "ar", RightToLeft.Yes);
            Check(page.Current, RibbonContentSurface.OptionsPage, "ar", RightToLeft.Yes);

            dropdown.CloseDropDown();
            gallery.ShowDropDown();
            Check(presenter.Current, RibbonContentSurface.Popup, "ar", RightToLeft.Yes);
            Assert.Equal(RightToLeft.Yes, presenter.Context!.RightToLeft);
            ribbon.RightToLeft = RightToLeft.No;
            Check(presenter.Current, RibbonContentSurface.Popup, "ar", RightToLeft.No);
            Assert.Equal(RightToLeft.No, presenter.Context.RightToLeft);
            Assert.Equal("ar", presenter.Context.UICulture.Name);
            Assert.Same(presenter, Assert.Single(ribbon.Popups.Surfaces).Controls.Cast<Control>().SelectMany(control => control.Controls.Cast<Control>()).OfType<LocalizedPresenter>().Single());
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
            RibbonLocalization.Refresh();
        }

        static void Check(RibbonContentLocalization? snapshot, RibbonContentSurface surface, string culture, RightToLeft direction)
        {
            Assert.NotNull(snapshot);
            Assert.Equal(surface, snapshot.Surface);
            Assert.Equal(culture, snapshot.UICulture.Name);
            Assert.Equal(direction, snapshot.RightToLeft);
        }
    });

    [Fact]
    public void Inline_editors_apply_native_rtl_styles_without_replacing_their_handles() => FoundationTests.Sta(() =>
    {
        using var form = new Form { Width = 900, Height = 480 };
        using var ribbon = CreateRibbon(out _, out var textItem);
        var comboItem = new RibbonComboBoxItem { Text = "Font", IsEditable = true, Value = "Sample" };
        ribbon.Tabs[0].Groups[0].Items.Add(comboItem);
        form.Controls.Add(ribbon);
        form.Show();
        Application.DoEvents();
        var text = ribbon.Editors.EditorFor(textItem)!;
        var combo = ribbon.Editors.EditorFor(comboItem)!;
        var edit = GetWindow(combo.Handle, 5); // GW_CHILD
        var handles = (text.Handle, combo.Handle, edit);
        Assert.NotEqual(0, edit);
        combo.Select(1, 2);
        ribbon.RightToLeft = RightToLeft.Yes;
        Assert.Equal(handles, (text.Handle, combo.Handle, GetWindow(combo.Handle, 5)));
        Assert.Equal(RightToLeft.Yes, text.RightToLeft);
        Assert.Equal(RightToLeft.Yes, combo.RightToLeft);
        Assert.Equal(2, GetWindowLong(text.Handle, -16) & 3); // ES_RIGHT
        Assert.Equal(2, GetWindowLong(edit, -16) & 3);
        Assert.NotEqual(0, GetWindowLong(edit, -20) & 0x2000); // WS_EX_RTLREADING
        Assert.Equal("Sample", combo.Text);
        Assert.Equal((1, 2), (combo.SelectionStart, combo.SelectionLength));
        ribbon.RightToLeft = RightToLeft.No;
        Assert.Equal(0, GetWindowLong(edit, -16) & 3);
    });

    [Fact]
    public void Caption_and_orb_reflect_and_native_hit_codes_follow_caption_buttons() => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { Width = 980, Height = 540 };
        using var ribbon = CreateRibbon(out _, out _);
        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2007Blue;
        ribbon.FileMenu.Visible = true;
        form.Controls.Add(ribbon);
        form.Ribbon = ribbon;
        form.Show();
        Application.DoEvents();
        var ltr = form.Caption;
        var orb = ribbon.ApplicationButtonBounds;
        var axis = new Rectangle(Point.Empty, ribbon.ClientSize);
        ribbon.RightToLeft = RightToLeft.Yes;
        var rtl = form.Caption;
        Assert.Equal(RibbonDirection.Mirror(ltr.Buttons, axis), rtl.Buttons);
        Assert.Equal(RibbonDirection.Mirror(orb, axis), ribbon.ApplicationButtonBounds);
        Assert.False(rtl.Buttons.IntersectsWith(ribbon.ApplicationButtonBounds));
        foreach (var (bounds, hit) in rtl.Targets)
            Assert.Equal(hit, form.CaptionHitTest(new(form.CaptionHostBounds.Left + bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2)));
        Assert.Equal(13, form.CaptionHitTest(Point.Empty));
    });

    [Fact]
    public void Built_in_gallery_and_both_customization_columns_follow_ribbon_direction() => FoundationTests.Sta(() =>
    {
        using var ribbon = CreateRibbon(out _, out _);
        var gallery = new RibbonGalleryItem { InRibbonColumnCount = 2 };
        gallery.Items.Add(new RibbonGalleryTile { Text = "First" });
        gallery.Items.Add(new RibbonGalleryTile { Text = "Second" });
        ribbon.Tabs[0].Groups[0].Items.Add(gallery);
        var size = new Size(200, 70);
        var ltr = RibbonGalleryStripLayout.Build(gallery, size, 96, 0);
        using var options = new RibbonQuickAccessCustomizationForm(ribbon, "RTL verification");
        ribbon.RightToLeft = RightToLeft.Yes;
        var rtl = RibbonGalleryStripLayout.Build(gallery, size, 96, 0);
        var axis = new Rectangle(Point.Empty, size);
        Assert.Equal(RibbonDirection.Mirror(ltr.Expand, axis), rtl.Expand);
        Assert.Equal(RibbonDirection.Mirror(ltr.Tiles[0].Bounds, axis), rtl.Tiles[0].Bounds);
        foreach (var editor in new Control[] { options.Editor, options.RibbonEditor, options.SimplifiedEditor })
        {
            var columns = Descendants(editor).OfType<RibbonCustomizationColumns>().Single();
            columns.Size = new(700, 340);
            columns.PerformLayout();
            Assert.Equal(RightToLeft.Yes, columns.RightToLeft);
            Assert.True(columns.GetControlFromPosition(0, 0)!.Left > columns.GetControlFromPosition(2, 0)!.Left);
        }

        static IEnumerable<Control> Descendants(Control root) =>
            root.Controls.Cast<Control>().SelectMany(control => Descendants(control).Prepend(control));
    });

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint handle, int index);

    [DllImport("user32.dll")]
    private static extern nint GetWindow(nint handle, int command);

    private class LocalizedContent : UserControl, IRibbonLocalizationAware
    {
        internal RibbonContentLocalization? Current { get; private set; }
        public void OnRibbonLocalizationChanged(RibbonContentLocalization localization) => Current = localization;
    }

    private sealed class LocalizedOptionsPage : RibbonOptionsPage, IRibbonLocalizationAware
    {
        internal RibbonContentLocalization? Current { get; private set; }
        public void OnRibbonLocalizationChanged(RibbonContentLocalization localization) => Current = localization;
    }

    private sealed class LocalizedPresenter : LocalizedContent, IRibbonGalleryPresenter
    {
        internal RibbonGalleryPresenterContext? Context { get; private set; }
        public void Synchronize(RibbonGalleryPresenterContext context) => Context = context;
        public Rectangle GetItemBounds(RibbonGalleryTile item) => new(0, 0, 30, 24);
        public RibbonGalleryTile? HitTest(Point location) => null;
        public RibbonGalleryTile? Navigate(RibbonGalleryTile? current, Keys key) => null;
        public void Reveal(RibbonGalleryTile item) { }
        public bool CanScrollBackward => false;
        public bool CanScrollForward => false;
        public void ScrollView(RibbonGalleryScroll amount) { }
    }

    [Fact]
    public void Submenu_prefers_logical_trailing_side_with_an_edge_fallback()
    {
        var work = new Rectangle(-1000, 0, 1000, 650);
        var anchor = new Rectangle(-570, 50, 90, 32);
        var size = new Size(180, 200);
        var rtl = RibbonPopupManager.CalculateBounds(anchor, work, size, true, 96, rtl: true);
        Assert.True(rtl.Right < anchor.Left);
        var edge = anchor with { X = work.Left + 8 };
        rtl = RibbonPopupManager.CalculateBounds(edge, work, size, true, 96, rtl: true);
        Assert.True(rtl.Left > edge.Right);
        Assert.True(work.Contains(rtl));
        var root = RibbonPopupManager.CalculateBounds(anchor, work, size, false, 96, rtl: true);
        Assert.Equal(anchor.Right, root.Right);
    }

    private static RibbonControl CreateRibbon(out RibbonDropDownItem dropdown, out RibbonTextBoxItem input)
    {
        var ribbon = new RibbonControl { Width = 780, RightToLeft = RightToLeft.No, AnimationLevel = RibbonAnimationLevel.None };
        var tab = new RibbonTab { Text = "Home" };
        var group = new RibbonGroup { Text = "Editing" };
        input = new RibbonTextBoxItem { Text = "Document title", Value = "Report تقرير" };
        dropdown = new RibbonDropDownItem { Text = "Documents" };
        dropdown.Items.Add(new RibbonButtonItem { Text = "Recent" });
        group.Items.AddRange(dropdown, input);
        tab.Groups.Add(group);
        ribbon.Tabs.Add(tab);
        return ribbon;
    }

    private sealed class WideFileProvider : IRibbonLocalizationProvider
    {
        public string? GetString(string key, CultureInfo culture) =>
            key == "File" && culture.Name == "id-ID" ? "Open the document management workspace" : null;
    }
}
