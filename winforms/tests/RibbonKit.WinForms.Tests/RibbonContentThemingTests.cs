using System.Runtime.InteropServices;
using Xunit;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms.Tests;

public sealed class RibbonContentThemingTests
{
    [Theory]
    [InlineData(RibbonWindowBackdrop.Mica, false)]
    [InlineData(RibbonWindowBackdrop.Acrylic, true)]
    public void Material_fields_and_labels_keep_native_content_while_tabs_expose_the_surround(
        RibbonWindowBackdrop backdrop, bool rtl) => FoundationTests.Sta(() =>
    {
        if (SystemInformation.HighContrast || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621)) return;
        using var form = new RibbonForm { StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000), ClientSize = new(540, 300), ShowInTaskbar = false };
        using var group = new GroupBox { Text = "Fields", Bounds = new(16, 48, 490, 223) };
        var direction = rtl ? RightToLeft.Yes : RightToLeft.No;
        using var number = new NumericUpDown { Bounds = new(14, 37, 145, 27), Value = 37, RightToLeft = direction };
        using var label = new Label { Text = "Copies", AutoSize = true, Location = new(14, 77), UseCompatibleTextRendering = false };
        using var link = new LinkLabel { Text = "Open guide", AutoSize = true, Location = new(14, 114), UseCompatibleTextRendering = false };
        using var tabs = new TabControl { Bounds = new(175, 32, 290, 154), RightToLeft = direction, RightToLeftLayout = rtl };
        using var first = new TabPage("First") { UseVisualStyleBackColor = true };
        using var second = new TabPage("Second") { UseVisualStyleBackColor = true };
        tabs.TabPages.AddRange([first, second]);
        var linkEntry = link.Links.Add(rtl ? 5 : 0, rtl ? 5 : link.Text.Length, "guide");
        linkEntry.Visited = true;
        bool originalLinkRendering = link.UseCompatibleTextRendering;
        group.Controls.AddRange(number, label, link, tabs);
        form.Controls.Add(group);
        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat, darkMode: rtl);
        var appearance = new RibbonContentAppearance(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface));
        RibbonContentTheming.ApplyChrome(group, appearance);
        form.Show();
        Application.DoEvents();

        var edit = number.Controls.OfType<TextBox>().Single();
        var arrows = number.Controls.Cast<Control>().Single(child => child != edit);
        nint editHandle = edit.Handle;
        form.Backdrop = backdrop;
        Application.DoEvents();
        Assert.Equal(backdrop, form.EffectiveBackdrop);
        Assert.True(RibbonDrawingHold.HasOpacity(edit.Handle));
        Assert.Equal(37m, number.Value);
        Assert.Equal(editHandle, edit.Handle);
        Assert.True(edit.Left > 0 && arrows.Top > 0 && arrows.Right < number.ClientSize.Width);
        Assert.Equal(rtl, arrows.Left < edit.Left);
        Assert.Equal(Color.Transparent, group.BackColor);
        Assert.Equal(Color.Transparent, label.BackColor);
        Assert.Equal(Color.Transparent, link.BackColor);
        Assert.True(label.UseCompatibleTextRendering);
        Assert.True(link.UseCompatibleTextRendering);
        Assert.Equal(theme.Accent, link.LinkColor);
        Assert.Same(linkEntry, Assert.Single(link.Links.Cast<LinkLabel.Link>()));
        Assert.True(linkEntry.Visited);

        tabs.SelectedTab = second;
        Application.DoEvents();
        using (var buffer = new RibbonBackdropBuffer())
        using (var image = new Bitmap(tabs.Width, tabs.Height))
        using (var destination = Graphics.FromImage(image))
        {
            buffer.Paint(destination, tabs.Size, tabs.Height, Color.Transparent, graphics =>
            {
                nint dc = graphics.GetHdc();
                try { SendMessage(tabs.Handle, 0x318, dc, 4); } // WM_PRINTCLIENT, PRF_CLIENT
                finally { graphics.ReleaseHdc(dc); }
            }, copyToDestination: false);
            Assert.Equal(0, buffer.Image.GetPixel(rtl ? 5 : image.Width - 6, 7).A);
            Assert.Equal(appearance.BackgroundColor.ToArgb(), buffer.Image.GetPixel(image.Width / 2, image.Height / 2).ToArgb());
        }
        Assert.Same(second, tabs.SelectedTab);
        Assert.Equal(appearance.BackgroundColor, second.BackColor);
        Assert.True(RibbonDrawingHold.HasOpacity(second.Handle));

        form.Backdrop = RibbonWindowBackdrop.None;
        Application.DoEvents();
        Assert.False(RibbonDrawingHold.HasOpacity(edit.Handle));
        Assert.False(RibbonDrawingHold.HasOpacity(second.Handle));
        Assert.Equal(editHandle, edit.Handle);
        Assert.False(label.UseCompatibleTextRendering);
        Assert.Equal(originalLinkRendering, link.UseCompatibleTextRendering);
        Assert.Equal(Color.Transparent, group.BackColor);
        using var solid = new Bitmap(tabs.Width, tabs.Height);
        tabs.DrawToBitmap(solid, tabs.ClientRectangle);
        Assert.Equal(form.BackColor.ToArgb(), solid.GetPixel(rtl ? 5 : solid.Width - 6, 7).ToArgb());
    });

    [Fact]
    public void Solid_groups_follow_the_parent_background_and_keep_their_outline() => FoundationTests.Sta(() =>
    {
        if (SystemInformation.HighContrast) return;
        using var form = new RibbonForm { StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000), ClientSize = new(410, 270) };
        using var image = new Bitmap(380, 210);
        using (var canvas = Graphics.FromImage(image))
        {
            canvas.Clear(Color.Beige);
            canvas.FillRectangle(Brushes.Bisque, 155, 0, image.Width - 155, image.Height);
        }
        using var parent = new Panel { Bounds = new(10, 42, image.Width, image.Height), BackgroundImage = image, BackgroundImageLayout = ImageLayout.None };
        using var group = new GroupBox { Text = "Settings", Bounds = new(20, 10, 315, 175) };
        using var label = new Label { Text = "Filter", AutoSize = true, Location = new(12, 27) };
        group.Controls.Add(label);
        parent.Controls.Add(group);
        form.Controls.Add(parent);
        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2010Blue);
        RibbonContentTheming.ApplyChrome(group, new(theme, RibbonContentSurface.OptionsDialog, new(Color.White)));
        form.Show();
        Application.DoEvents();

        Assert.Equal(Color.Transparent, group.BackColor);
        Assert.Equal(Color.Transparent, label.BackColor);
        using var painted = new Bitmap(group.Width, group.Height);
        group.DrawToBitmap(painted, group.ClientRectangle);
        Assert.Equal(Color.Beige.ToArgb(), painted.GetPixel(35, 90).ToArgb());
        Assert.Equal(Color.Bisque.ToArgb(), painted.GetPixel(245, 90).ToArgb());
        var border = theme.ContentGroupBorderColor.IsEmpty ? theme.Border : theme.ContentGroupBorderColor;
        Assert.Equal(border.ToArgb(), painted.GetPixel(245, group.Height - 1).ToArgb());
    });

    [Theory]
    [InlineData(RibbonWindowBackdrop.None, false, 8)]
    [InlineData(RibbonWindowBackdrop.Mica, false, 4)]
    [InlineData(RibbonWindowBackdrop.Acrylic, true, 8)]
    public void Native_collection_corners_keep_the_entire_stroke_with_scrollbars(
        RibbonWindowBackdrop backdrop, bool rtl, int cornerRadius) => FoundationTests.Sta(() =>
    {
        if (SystemInformation.HighContrast ||
            backdrop != RibbonWindowBackdrop.None && !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621)) return;
        using var form = new RibbonForm { StartPosition = FormStartPosition.Manual, Bounds = new(-16000, -16000, 530, 330), ShowInTaskbar = false };
        using var group = new GroupBox { Bounds = new(20, 75, 480, 225) };
        using var list = new ListBox { Bounds = new(10, 12, 205, 92) };
        using var checks = new CheckedListBox { Bounds = new(235, 12, 205, 92) };
        using var tree = new TreeView { Bounds = new(10, 115, 205, 92), RightToLeftLayout = true };
        using var details = new ListView { Bounds = new(235, 115, 205, 92), View = View.Details, ShowGroups = false, RightToLeftLayout = true };
        var views = new Control[] { list, checks, tree, details };
        var items = Enumerable.Range(1, 32).Select(index => $"Row {index}").ToArray();
        list.Items.AddRange(items);
        checks.Items.AddRange(items);
        tree.Nodes.AddRange(items.Select(text => new TreeNode(text)).ToArray());
        details.Columns.Add("Item", 105);
        details.Items.AddRange(items.Select(text => new ListViewItem(text)).ToArray());
        foreach (var view in views) view.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        group.Controls.AddRange(views);
        form.Controls.Add(group);
        form.Show();

        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat, rtl) with
        {
            EditorBorder = Color.Red,
            Accent = Color.Red,
            EditorAppearance = new() { CornerRadius = cornerRadius, ActiveBorderColor = Color.Red }
        };
        form.BackColor = Color.MidnightBlue;
        RibbonContentTheming.ApplyChrome(group, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        form.Backdrop = backdrop;
        Application.DoEvents();
        Assert.Equal(backdrop, form.EffectiveBackdrop);
        using var renderer = new RibbonRenderer();
        using var groupImage = new Bitmap(group.Width, group.Height);
        if (backdrop == RibbonWindowBackdrop.None) group.DrawToBitmap(groupImage, group.ClientRectangle);
        foreach (var view in views)
        {
            Assert.True(view.Width - view.ClientSize.Width > 8, $"Expected a vertical scrollbar on {view.GetType().Name}.");
            var region = Assert.IsType<Region>(view.Region);
            using var reference = new Bitmap(view.Width, view.Height);
            using var graphics = Graphics.FromImage(reference);
            int maximum = RibbonLayoutEngine.Scale(cornerRadius, view.DeviceDpi);
            int radius = Enumerable.Range(2, maximum - 1).First(candidate =>
            {
                using var trial = RoundedPainter.CreateWindowRegion(view.Size, candidate);
                return trial.Equals(region, graphics);
            });
            var bounds = new Rectangle(Point.Empty, view.Size);
            graphics.Clear(view.BackColor);
            renderer.PaintRounded(new(graphics, bounds, theme, view.Font, view.DeviceDpi),
                radius, new(view.BackColor), Color.Red, opaqueWindowEdge: true);
            using var actual = new Bitmap(view.Width, view.Height);
            view.DrawToBitmap(actual, bounds);

            foreach (bool right in new[] { false, true })
            foreach (bool bottom in new[] { false, true })
            {
                int cornerX = right ? view.Width - 1 : 0;
                int cornerY = bottom ? view.Height - 1 : 0;
                Assert.False(region.IsVisible(cornerX, cornerY));
                if (backdrop == RibbonWindowBackdrop.None)
                    Assert.Equal(form.BackColor.ToArgb(), groupImage.GetPixel(view.Left + cornerX, view.Top + cornerY).ToArgb());
                for (int y = 0; y < radius; y++)
                for (int x = 0; x < radius; x++)
                {
                    int pixelX = right ? view.Width - 1 - x : x;
                    int pixelY = bottom ? view.Height - 1 - y : y;
                    var expected = reference.GetPixel(pixelX, pixelY);
                    if (expected.ToArgb() == view.BackColor.ToArgb()) continue;
                    Assert.True(expected.ToArgb() == actual.GetPixel(pixelX, pixelY).ToArgb(),
                        $"The {view.GetType().Name} stroke at {pixelX},{pixelY} was clipped. Expected {expected}, got {actual.GetPixel(pixelX, pixelY)}.");
                }
            }
        }
    });

    [Theory]
    [InlineData(RibbonWindowBackdrop.Mica, false)]
    [InlineData(RibbonWindowBackdrop.Acrylic, true)]
    public void Tree_and_details_views_share_the_list_box_outline_and_material_backing(RibbonWindowBackdrop backdrop, bool rtl) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { StartPosition = FormStartPosition.Manual, Bounds = new(-16000, -16000, 580, 370), ShowInTaskbar = false };
        using var group = new GroupBox { Bounds = new(14, 60, 540, 270), Text = "Native views" };
        using var tree = NewTree();
        using var details = NewDetails();
        using var hostedTree = NewTree();
        using var hostedDetails = NewDetails();
        using var treeHost = new RibbonThemedScrollHost(hostedTree) { Bounds = new(14, 144, 230, 100) };
        using var detailsHost = new RibbonThemedScrollHost(hostedDetails) { Bounds = new(264, 144, 230, 100) };
        tree.Bounds = new(14, 30, 230, 100);
        details.Bounds = new(264, 30, 230, 100);
        group.Controls.AddRange([tree, details, treeHost, detailsHost]);
        form.Controls.Add(group);
        form.Show();
        tree.SelectedNode = tree.Nodes[7];
        tree.TopNode = tree.Nodes[5];
        details.Items[7].Selected = true;
        details.TopItem = details.Items[5];
        var before = (tree.Handle, details.Handle, tree.TopNode, details.TopItem, tree.SelectedNode, details.SelectedItems[0]);

        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat, rtl) with
        {
            EditorBorder = Color.MediumVioletRed,
            EditorAppearance = new() { ActiveBorderColor = Color.MediumVioletRed }
        };
        RibbonContentTheming.ApplyChrome(group, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        form.Backdrop = backdrop;
        Application.DoEvents();
        Assert.Equal(backdrop, form.EffectiveBackdrop);
        foreach (var view in new Control[] { tree, details, hostedTree, hostedDetails })
        {
            Assert.True(RibbonDrawingHold.HasOpacity(view.Handle));
            Assert.Equal(RibbonContentTheming.ListBackground(theme), view.BackColor);
            Assert.Equal(theme.EditorTextColor, view.ForeColor);
        }
        const int extendedStyle = -20, composited = 0x02000000;
        Assert.All(new[] { details, hostedDetails }, view => Assert.Equal(0, GetWindowLong(view.Handle, extendedStyle) & composited));
        foreach (var view in new Control[] { tree, details })
        {
            Assert.False(Assert.IsType<Region>(view.Region).IsVisible(0, 0));
            using var image = new Bitmap(view.Width, view.Height);
            view.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
            Assert.Equal(theme.EditorBorder.ToArgb(), image.GetPixel(view.Width / 2, 0).ToArgb());
        }
        foreach (var host in new[] { treeHost, detailsHost })
        {
            Assert.Null(host.Content.Region);
            Assert.True(host.Controls.Cast<Control>().Single(child => child != host.Content.Parent).Visible);
        }
        form.Backdrop = RibbonWindowBackdrop.None;
        Assert.All(new Control[] { tree, details, hostedTree, hostedDetails }, view => Assert.False(RibbonDrawingHold.HasOpacity(view.Handle)));
        Assert.Equal(before, (tree.Handle, details.Handle, tree.TopNode, details.TopItem, tree.SelectedNode, details.SelectedItems[0]));

        TreeView NewTree()
        {
            var view = new TreeView { RightToLeftLayout = true, RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No };
            view.Nodes.AddRange(Enumerable.Range(1, 30).Select(index => new TreeNode($"Native node {index}")).ToArray());
            return view;
        }

        ListView NewDetails()
        {
            var view = new ListView { View = View.Details, ShowGroups = false, RightToLeftLayout = true, RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No };
            view.Columns.Add("File", 120);
            view.Items.AddRange(Enumerable.Range(1, 30).Select(index => new ListViewItem($"Native item {index}")).ToArray());
            return view;
        }
    });

    [Theory]
    [InlineData(RibbonWindowBackdrop.Mica, false)]
    [InlineData(RibbonWindowBackdrop.Acrylic, true)]
    public void Native_lists_keep_opaque_rows_and_selection_over_material(RibbonWindowBackdrop backdrop, bool rtl) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { StartPosition = FormStartPosition.Manual, Bounds = new(-16000, -16000, 520, 300), ShowInTaskbar = false };
        using var group = new GroupBox { Bounds = new(20, 66, 470, 180), Text = "Native lists" };
        using ListBox list = rtl ? new CheckedListBox() : new ListBox();
        list.Bounds = new(14, 30, 190, 120);
        list.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        using var checks = new CheckedListBox();
        using var host = new RibbonThemedScrollHost(checks) { Bounds = new(220, 30, 200, 120) };
        var items = Enumerable.Range(1, 24).Select(index => $"Native row {index}").ToArray();
        list.Items.AddRange(items);
        if (list is CheckedListBox standaloneChecks) standaloneChecks.SetItemChecked(3, true);
        checks.Items.AddRange(items);
        checks.SetItemChecked(2, true);
        group.Controls.AddRange([list, host]);
        form.Controls.Add(group);
        form.Show();
        list.SelectedIndex = 8;
        list.TopIndex = 5;
        var before = (list.Handle, checks.Handle, list.Bounds, list.TopIndex, list.SelectedIndex);
        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat, darkMode: rtl) with
        {
            EditorBorder = Color.MediumVioletRed,
            EditorAppearance = new() { ActiveBorderColor = Color.MediumVioletRed }
        };

        RibbonContentTheming.ApplyChrome(group, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        form.Backdrop = backdrop;
        Application.DoEvents();
        Assert.Equal(backdrop, form.EffectiveBackdrop);
        Assert.True(RibbonDrawingHold.HasOpacity(list.Handle));
        Assert.True(RibbonDrawingHold.HasOpacity(checks.Handle));
        Assert.Equal(RibbonContentTheming.ListBackground(theme), list.BackColor);
        Assert.Equal(list.BackColor, checks.BackColor);
        Assert.Equal(theme.EditorTextColor, list.ForeColor);
        Assert.Equal(DrawMode.Normal, list.DrawMode);
        Assert.True(checks.GetItemChecked(2));
        if (list is CheckedListBox styledChecks) Assert.True(styledChecks.GetItemChecked(3));
        var region = Assert.IsType<Region>(list.Region);
        Assert.False(region.IsVisible(0, 0));
        Assert.Null(checks.Region);
        using var pixels = new Bitmap(list.Width, list.Height);
        list.DrawToBitmap(pixels, new Rectangle(Point.Empty, pixels.Size));
        Assert.Equal(theme.EditorBorder.ToArgb(), pixels.GetPixel(list.Width / 2, 0).ToArgb());
        form.Backdrop = RibbonWindowBackdrop.None;
        Assert.False(RibbonDrawingHold.HasOpacity(list.Handle));
        Assert.False(RibbonDrawingHold.HasOpacity(checks.Handle));
        Assert.Equal(before, (list.Handle, checks.Handle, list.Bounds, list.TopIndex, list.SelectedIndex));
    });

    [Theory]
    [InlineData(20, 100)]
    [InlineData(160, 20)]
    public void Backstage_editor_recovers_when_docking_leaves_less_space_than_padding(int width, int height) => FoundationTests.Sta(() =>
    {
        if (SystemInformation.HighContrast) return;
        using var page = new Panel { Size = new(160, 100), Padding = new Padding(19) };
        using var editor = new TextBox { Multiline = true, Dock = DockStyle.Fill };
        page.Controls.Add(editor);
        var theme = RibbonThemes.Office2024Light;
        RibbonContentTheming.ApplyChrome(page, new(theme, RibbonContentSurface.BackstagePage, new(theme.BackstagePageColor)));
        Assert.NotNull(editor.Region);

        page.Size = new(width, height);
        Assert.Null(editor.Region);
        page.Size = new(160, 100);
        Assert.NotNull(editor.Region);
    });

    [Fact]
    public void Hosted_native_editors_follow_the_theme_radius_without_replacing_their_windows() => FoundationTests.Sta(() =>
    {
        if (SystemInformation.HighContrast) return;
        using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000), ShowInTaskbar = false };
        using var text = new TextBox { Text = "Native text", Width = 150 };
        using var combo = new ComboBox { Text = "Native choice", Width = 150, Top = 40 };
        using var list = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, Top = 80 };
        using var frame = new RibbonContentFrame { Size = new(160, 40), Top = 120 };
        using var inset = new TextBox { BorderStyle = BorderStyle.None };
        using var custom = new TextBox { Top = 170, Region = new Region(new Rectangle(0, 0, 90, 20)) };
        var appRegion = custom.Region;
        frame.Controls.Add(inset);
        form.Controls.AddRange([text, combo, list, frame, custom]);
        form.Show();
        nint textHandle = text.Handle, comboHandle = combo.Handle;
        text.Select(2, 3);
        combo.Select(2, 3);

        var theme = RibbonThemes.Office2024Flat with
        {
            EditorBackground = Color.White,
            EditorBorder = Color.Red,
            EditorAppearance = (RibbonThemes.Office2024Flat.EditorAppearance ?? new()) with { ActiveBorderColor = Color.Red }
        };
        Apply(theme);
        foreach (var control in new Control[] { text, combo, list })
        {
            var region = Assert.IsType<Region>(control.Region);
            Assert.All(new Point[] { new(0, 0), new(control.Width - 1, 0), new(0, control.Height - 1),
                new(control.Width - 1, control.Height - 1) }, point => Assert.False(region.IsVisible(point)));
            Assert.True(region.IsVisible(control.Width / 2, 0));
            Assert.True(region.IsVisible(control.Width / 2, control.Height / 2));

            int radius = RibbonLayoutEngine.Scale(theme.EditorAppearance.CornerRadius ?? theme.CornerRadius, control.DeviceDpi);
            using var fullyCovered = RoundedPainter.CreateOpaqueRegion(control.Size, radius);
            using var image = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(image, new Rectangle(Point.Empty, control.Size));
            // Each arc needs the ink in the partially covered outer pixels.
            // Checking only symmetry accepts the previous clipped outline.
            int firstTopPixel = Enumerable.Range(0, radius).First(x => region.IsVisible(x, 0));
            var arcPixels = new Point[] { new(firstTopPixel, 0), new(control.Width - 1 - firstTopPixel, 0),
                new(firstTopPixel, control.Height - 1), new(control.Width - 1 - firstTopPixel, control.Height - 1) };
            Assert.All(arcPixels, point =>
            {
                Assert.False(fullyCovered.IsVisible(point));
                Assert.True(region.IsVisible(point));
                Assert.Equal(Color.Red.ToArgb(), image.GetPixel(point.X, point.Y).ToArgb());
            });
        }
        Assert.Null(inset.Region);
        Assert.Same(appRegion, custom.Region);
        nint listHandle = list.Handle;

        text.Width += 25;
        Assert.True(text.Region!.IsVisible(text.Width - 1, text.Height / 2));
        Apply(RibbonThemes.Office2021Light);
        Assert.Null(text.Region);
        Assert.Null(combo.Region);
        Assert.Null(list.Region);
        Assert.Same(appRegion, custom.Region);
        Assert.Equal((textHandle, comboHandle, listHandle), (text.Handle, combo.Handle, list.Handle));
        Assert.Equal(("Native text", 2, 3), (text.Text, text.SelectionStart, text.SelectionLength));
        Assert.Equal(("Native choice", 2, 3), (combo.Text, combo.SelectionStart, combo.SelectionLength));

        void Apply(RibbonTheme theme) =>
            RibbonContentTheming.ApplyChrome(form, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
    });

    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, false, true)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, true, true)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, false, true)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, true, true)]
    [InlineData(RibbonBuiltInTheme.Office2024Flat, false, false)]
    public void Hosted_radio_fills_the_enabled_hover_indicator_in_legacy_palettes(
        RibbonBuiltInTheme family, bool dark, bool filled) => FoundationTests.Sta(() =>
    {
        var theme = RibbonThemes.GetPalette(family, dark);
        using var painter = new RibbonRenderer();
        using var image = new Bitmap(24, 24);
        using var graphics = Graphics.FromImage(image);
        var context = new RibbonPaintContext(graphics, new(2, 2, 20, 20), theme, Control.DefaultFont, 120);
        var idle = Paint(hot: false, enabled: true);
        Assert.Equal(filled, Paint(hot: true, enabled: true) != idle);
        Assert.Equal(idle, Paint(hot: true, enabled: false));

        Color Paint(bool hot, bool enabled)
        {
            graphics.Clear(theme.Surface);
            RibbonContentTheming.DrawRadioIndicator(painter, context with { Hot = hot }, selected: false, enabled: enabled);
            return image.GetPixel(12, 12);
        }
    });

    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2024Light, true)]
    [InlineData(RibbonBuiltInTheme.Office2024Flat, true)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, true)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, true)]
    [InlineData(RibbonBuiltInTheme.Office2021Light, false)]
    [InlineData(RibbonBuiltInTheme.Office2019Light, false)]
    [InlineData(RibbonBuiltInTheme.Office2013Light, false)]
    public void Hosted_checkbox_uses_the_family_corner_shape_and_updates_its_native_check_state(
        RibbonBuiltInTheme family, bool rounded) => FoundationTests.Sta(() =>
    {
        if (SystemInformation.HighContrast) return;
        var theme = RibbonThemes.GetPalette(family, darkMode: false);
        using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000), ShowInTaskbar = false };
        using var check = new CheckBox { Text = "Include notes", Size = new(180, 32), ThreeState = true };
        using var radio = new RadioButton { Text = "Compact", Size = check.Size, Top = check.Bottom };
        form.Controls.AddRange([check, radio]);
        RibbonContentTheming.ApplyChrome(form, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        form.Show();
        nint handle = check.Handle;
        check.RightToLeft = RightToLeft.No;
        int size = RibbonLayoutEngine.Scale(16, check.DeviceDpi);
        int left = RibbonLayoutEngine.Scale(2, check.DeviceDpi), top = (check.Height - size) / 2;
        using var blank = Paint(check);
        Color edge = blank.GetPixel(left + size / 2, top);
        Assert.NotEqual(check.BackColor.ToArgb(), edge.ToArgb());
        Assert.Equal(rounded, blank.GetPixel(left, top) != edge);
        Assert.Equal(blank.GetPixel(left, top), blank.GetPixel(left + size - 1, top));
        Assert.Equal(blank.GetPixel(left, top), blank.GetPixel(left, top + size - 1));
        using var circle = Paint(radio);
        foreach (var indicator in new[] { blank, circle })
        {
            int x = left + size / 2;
            Assert.NotEqual(indicator.GetPixel(x, top - 1), indicator.GetPixel(x, top));
            Assert.NotEqual(indicator.GetPixel(x, top + size), indicator.GetPixel(x, top + size - 1));
        }

        check.CheckState = CheckState.Indeterminate;
        using var mixed = Paint(check);
        Assert.NotEqual(blank.GetPixel(left + size / 2, top + size / 2), mixed.GetPixel(left + size / 2, top + size / 2));
        RibbonContentTheming.ApplyChrome(form, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        Assert.Equal((CheckState.Indeterminate, handle), (check.CheckState, check.Handle));
        check.RightToLeft = RightToLeft.Yes;
        using var mirrored = Paint(check);
        Assert.Equal(mixed.GetPixel(left + size / 2, top + size / 2),
            mirrored.GetPixel(check.Width - 1 - left - size / 2, top + size / 2));

        static Bitmap Paint(Control control)
        {
            var image = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(image, new(Point.Empty, image.Size));
            return image;
        }
    });

    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2024Light, false, false, false, true)]
    [InlineData(RibbonBuiltInTheme.Office2024Flat, true, true, false, true)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, false, true, true, true)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, true, true, true, true)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, false, true, true, true)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, true, true, true, true)]
    [InlineData(RibbonBuiltInTheme.Office2021Light, false, false, false, false)]
    public void Editor_buttons_follow_the_family_radius_outline_and_idle_fill(
        RibbonBuiltInTheme family, bool dark, bool outlined, bool gradient, bool rounded) => FoundationTests.Sta(() =>
    {
        const int dpi = 144;
        var theme = RibbonThemes.GetPalette(family, dark);
        using var painter = new RibbonRenderer();
        using var image = new Bitmap(30, 24);
        using var graphics = Graphics.FromImage(image);
        var context = new RibbonPaintContext(graphics, new(Point.Empty, image.Size), theme, Control.DefaultFont, dpi);
        int inset = rounded ? RibbonLayoutEngine.Scale(1, dpi) : 0;
        int x = image.Width / 2, y = image.Height / 2;
        var background = theme.EditorColor;
        Paint(false);
        Assert.Equal(gradient, image.GetPixel(x, inset + 3) != image.GetPixel(x, image.Height - inset - 4));
        Paint(true);
        var edge = image.GetPixel(inset, y);
        Assert.Equal(outlined, edge != image.GetPixel(x, y));
        Assert.Equal(rounded, image.GetPixel(inset, inset) != image.GetPixel(x, inset));
        Assert.Equal(edge, image.GetPixel(image.Width - inset - 1, y));

        void Paint(bool hot)
        {
            graphics.Clear(background);
            RibbonContentTheming.PaintEditorButton(painter, context with { Hot = hot }, background, theme.EditorTextColor, enabled: true);
        }
    });

    [Fact]
    public void Chrome_applies_to_existing_controls_and_reuses_their_state_when_reapplied() => FoundationTests.Sta(() =>
    {
        using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000), ShowInTaskbar = false };
        using var group = new GroupBox { Dock = DockStyle.Fill };
        using var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Left = 10, Top = 20 };
        using var excluded = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Left = 10, Top = 100 };
        using var number = new NumericUpDown { Left = 10, Top = 60, Value = 7 };
        using var source = new BindingSource { DataSource = new[] { "Draft", "Final" } };
        combo.DataSource = source;
        group.Controls.AddRange([combo, number, excluded]);
        form.Controls.Add(group);
        form.Show();
        combo.SelectedIndex = 1;

        var dark = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Light, darkMode: true);
        var light = RibbonThemes.Office2024Light;
        RibbonContentTheming.ApplyChrome(form, new(dark, RibbonContentSurface.OptionsDialog, new(dark.Surface)), control => control == excluded);
        var handles = (combo.Handle, number.Handle);
        RibbonContentTheming.ApplyChrome(form, new(light, RibbonContentSurface.OptionsDialog, new(light.Surface)), control => control == excluded);

        Assert.Same(group, combo.Parent);
        Assert.Same(source, combo.DataSource);
        Assert.Equal((1, "Final"), (combo.SelectedIndex, combo.Text));
        Assert.Equal(7m, number.Value);
        Assert.Equal(handles, (combo.Handle, number.Handle));
        Assert.Equal(DrawMode.OwnerDrawFixed, combo.DrawMode);
        Assert.Equal(DrawMode.Normal, excluded.DrawMode);
        Assert.Equal(light.EditorColor, combo.BackColor);
        Assert.Equal(light.EditorColor, number.BackColor);
    });

    [Fact]
    public void Hosted_colors_reach_nested_controls_before_handle_creation_and_preserve_authored_exclusions() => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl();
        using var page = new ThemedPage { RightToLeft = RightToLeft.Yes };
        using var table = new TableLayoutPanel { BackColor = Color.Transparent };
        using var flow = new FlowLayoutPanel { BackColor = SystemColors.Control };
        using var group = new GroupBox();
        using var label = new Label();
        using var inherited = new TextBox { Text = "العربية 123" };
        using var explicitLtr = new TextBox { RightToLeft = RightToLeft.No, Text = "A4 العربية" };
        using var choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        using var number = new NumericUpDown { Value = 8 };
        using var excluded = new Panel { BackColor = Color.Navy, ForeColor = Color.Yellow };
        using var artLabel = new Label { ForeColor = Color.Coral };
        using var excludedField = new TextBox { BackColor = Color.Plum };
        excluded.Controls.AddRange(artLabel, excludedField);
        group.Controls.AddRange(label, inherited, explicitLtr, choice, number, excluded);
        flow.Controls.Add(group);
        table.Controls.Add(flow);
        page.Controls.Add(table);
        page.Excluded = excluded;
        ribbon.BeginInit();
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Content = page, Visible = false });
        ribbon.EndInit();

        ribbon.DarkMode = true;
        Assert.Equal(ribbon.Theme.BackstagePageColor, page.BackColor);
        Assert.Equal(Color.Transparent, table.BackColor);
        Assert.Equal(page.BackColor, flow.BackColor);
        Assert.Equal(page.BackColor, group.BackColor);
        Assert.Equal(page.ForeColor, label.ForeColor);
        foreach (var field in new Control[] { inherited, explicitLtr, choice, number })
        {
            Assert.Equal(ribbon.Theme.EditorColor, field.BackColor);
            Assert.Equal(ribbon.Theme.EditorTextColor, field.ForeColor);
            Assert.False(field.IsHandleCreated);
        }

        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2010Blue;
        Assert.True(ribbon.Theme.IsDarkPalette);
        Assert.Equal(ribbon.Theme.BackstagePageColor, page.BackColor);
        Assert.Equal(ribbon.Theme.EditorColor, inherited.BackColor);
        Assert.Equal(ribbon.Theme.EditorTextColor, inherited.ForeColor);
        Assert.Equal(Color.Navy, excluded.BackColor);
        Assert.Equal(Color.Coral, artLabel.ForeColor);
        Assert.Equal(Color.Plum, excludedField.BackColor);
        Assert.Equal(RightToLeft.Yes, inherited.RightToLeft);
        Assert.Equal(RightToLeft.No, explicitLtr.RightToLeft);
        Assert.Equal("العربية 123", inherited.Text);
        Assert.Equal("A4 العربية", explicitLtr.Text);
        Assert.Equal(8m, number.Value);
        Assert.False(page.IsHandleCreated);
    });

    [Fact]
    public void Lists_and_tabs_keep_native_structure_selection_and_scroll_position_through_palette_changes() => FoundationTests.Sta(() =>
    {
        using var form = new Form { StartPosition = FormStartPosition.Manual, Bounds = new(-16000, -16000, 900, 520), ShowInTaskbar = false };
        using var tabs = new TabControl { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes, RightToLeftLayout = true };
        using var visible = new TabPage("Visible") { UseVisualStyleBackColor = true };
        using var hidden = new TabPage("Hidden") { UseVisualStyleBackColor = true };
        using var list = new ListBox { Width = 140, Height = 90, DrawMode = DrawMode.OwnerDrawFixed, HorizontalScrollbar = true };
        using var checks = new CheckedListBox { Left = 150 };
        using var details = new ListView { Left = 300, View = View.Details };
        using var tree = new TreeView();
        tabs.TabPages.AddRange([visible, hidden]);
        visible.Controls.AddRange(list, checks, details);
        hidden.Controls.Add(tree);
        list.Items.AddRange(Enumerable.Range(0, 40).Select(i => $"Item {i}").ToArray());
        list.SelectedIndex = 21;
        checks.Items.Add("Checked", true);
        var item = details.Items.Add("Details");
        item.ForeColor = Color.DarkRed;
        var node = tree.Nodes.Add("Node");
        node.ForeColor = Color.Coral;
        tree.SelectedNode = node;
        form.Controls.Add(tabs);
        form.Show();
        Application.DoEvents();
        list.TopIndex = 18;
        list.Select();
        nint listHandle = list.Handle;
        int top = list.TopIndex;

        foreach (bool dark in new[] { true, false })
        {
            var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Light, dark);
            var appearance = new RibbonContentAppearance(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface));
            RibbonContentTheming.Apply(form, appearance);
            foreach (var control in new Control[] { list, checks, details, tree })
            {
                Assert.Equal(RibbonContentTheming.ListBackground(theme), control.BackColor);
                Assert.Equal(theme.EditorTextColor, control.ForeColor);
            }
            Assert.Equal(appearance.BackgroundColor, visible.BackColor);
            Assert.Equal(appearance.BackgroundColor, hidden.BackColor);
            Assert.False(visible.UseVisualStyleBackColor);
            Assert.Same(visible, tabs.SelectedTab);
            Assert.True(tabs.RightToLeftLayout);
            Assert.Equal(TabDrawMode.Normal, tabs.DrawMode);
            Assert.Equal(DrawMode.OwnerDrawFixed, list.DrawMode);
            Assert.True(list.HorizontalScrollbar);
            Assert.Equal(listHandle, list.Handle);
            Assert.Equal(top, list.TopIndex);
            Assert.Equal(21, list.SelectedIndex);
            Assert.True(checks.GetItemChecked(0));
            Assert.Equal(Color.DarkRed, item.ForeColor);
            Assert.Equal(Color.Coral, node.ForeColor);
            Assert.Same(node, tree.SelectedNode);
            Assert.Same(list, form.ActiveControl);
        }
    });

    [Fact]
    public void Flat_button_appearance_and_live_text_binding_survive_reapplication() => FoundationTests.Sta(() =>
    {
        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Light, darkMode: true);
        using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000), ShowInTaskbar = false };
        using var check = new CheckBox { FlatStyle = FlatStyle.Flat, Top = 30 };
        using var radio = new RadioButton { FlatStyle = FlatStyle.Flat, Top = 58 };
        using var button = new Button { FlatStyle = FlatStyle.Flat, Top = 86, UseVisualStyleBackColor = true };
        using var native = new Button { Top = 114, UseVisualStyleBackColor = true };
        using var field = new TextBox();
        using var source = new Label { Text = "Bound value", ForeColor = Color.Teal };
        var binding = field.DataBindings.Add(nameof(TextBox.Text), source, nameof(Label.Text));
        field.DataBindings.Add(nameof(TextBox.ForeColor), source, nameof(Label.ForeColor), false, DataSourceUpdateMode.OnPropertyChanged);
        form.Controls.AddRange(field, check, radio, button, native);
        form.Show();
        Application.DoEvents();
        field.Select(2, 4);
        nint handle = field.Handle;

        var appearance = new RibbonContentAppearance(theme, RibbonContentSurface.Popup, theme.PopupFill);
        RibbonContentTheming.Apply(form, appearance);
        RibbonContentTheming.Apply(form, appearance);
        Assert.Equal(handle, field.Handle);
        Assert.Equal((2, 4), (field.SelectionStart, field.SelectionLength));
        Assert.Same(binding, field.DataBindings[nameof(TextBox.Text)]);
        Assert.Equal("Bound value", field.Text);
        Assert.Equal(Color.Teal, field.ForeColor);
        Assert.Equal(Color.Teal, source.ForeColor);
        Assert.True(button.UseVisualStyleBackColor);
        Assert.True(native.UseVisualStyleBackColor);
        Assert.Equal(FlatStyle.Standard, native.FlatStyle);
        Assert.Equal(theme.OptionsAppearance!.ButtonBackground!.Value.Start, button.BackColor);
        Assert.Equal(theme.OptionsAppearance.ButtonBorderColor, button.FlatAppearance.BorderColor);
        Assert.Equal(theme.EditorColor, check.FlatAppearance.CheckedBackColor);
        Assert.Equal(theme.EditorColor, radio.FlatAppearance.CheckedBackColor);
    });

    [Theory]
    [InlineData(RibbonWindowBackdrop.None)]
    [InlineData(RibbonWindowBackdrop.Mica)]
    [InlineData(RibbonWindowBackdrop.Acrylic)]
    public void Native_hover_border_clears_outside_the_client_without_repainting_content(RibbonWindowBackdrop backdrop) => FoundationTests.Sta(() =>
    {
        if (SystemInformation.HighContrast ||
            backdrop != RibbonWindowBackdrop.None && !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621)) return;
        using var form = new RibbonForm { StartPosition = FormStartPosition.Manual, Bounds = new(-16000, -16000, 425, 265), ShowInTaskbar = false };
        using var text = new TextBox { Bounds = new(20, 20, 160, 25), Text = "Retained" };
        using var list = new ListBox { Bounds = new(20, 65, 160, 120) };
        using var other = new Button { Bounds = new(215, 20, 130, 40), Text = "Other focus" };
        list.Items.AddRange(Enumerable.Range(0, 20).Select(index => (object)$"Item {index}").ToArray());
        form.Controls.AddRange(text, list, other);
        form.Show();
        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat);
        var appearance = new RibbonContentAppearance(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface));
        RibbonContentTheming.ApplyChrome(text, appearance);
        RibbonContentTheming.ApplyChrome(list, appearance);
        form.Backdrop = backdrop;
        other.Focus();
        Application.DoEvents();
        Assert.Equal(backdrop, form.EffectiveBackdrop);
        const int mouseMove = 0x200, mouseLeave = 0x2A3;

        foreach (var control in new Control[] { text, list })
        {
            control.Update();
            var normal = RibbonContentTheming.FieldBorder(theme, control.ForeColor, focused: false, hot: false);
            var hot = RibbonContentTheming.FieldBorder(theme, control.ForeColor, focused: false, hot: true);

            SendMessage(control.Handle, mouseMove, 0, 8 | 6 << 16);
            // EDIT can independently invalidate its client on native hover.
            if (control is ListBox) Assert.False(GetUpdateRect(control.Handle, 0, false));
            Assert.Equal(hot.ToArgb(), ReadBorder(control));
            SendMessage(control.Handle, mouseMove, 1, 0xfffe | 6 << 16); // Captured pointer moves left of the control.
            Assert.Equal(normal.ToArgb(), ReadBorder(control));
            SendMessage(control.Handle, mouseMove, 0, 8 | 6 << 16);
            SendMessage(control.Handle, mouseLeave, 0, 0);
            Assert.Equal(normal.ToArgb(), ReadBorder(control));
        }

        text.Focus();
        SendMessage(text.Handle, mouseMove, 0, 8 | 6 << 16);
        SendMessage(text.Handle, mouseLeave, 0, 0);
        Assert.True(text.Focused);
        Assert.Equal(RibbonContentTheming.FieldBorder(theme, text.ForeColor, focused: true, hot: false).ToArgb(), ReadBorder(text));

        static int ReadBorder(Control control)
        {
            using var image = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
            return image.GetPixel(image.Width / 2, 0).ToArgb();
        }
    });

    [DllImport("user32.dll")] private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);
    [DllImport("user32.dll")] private static extern bool GetUpdateRect(nint window, nint rectangle, bool erase);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint window, int index);

    private sealed class ThemedPage : UserControl, IRibbonAppearanceAware
    {
        internal Control? Excluded;

        public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance)
            => RibbonContentTheming.Apply(this, appearance, control => ReferenceEquals(control, Excluded));
    }

    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, false, true, 96)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, true, true, 120)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, false, true, 120)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, true, true, 192)]
    [InlineData(RibbonBuiltInTheme.Office2024Light, true, true, 192)]
    [InlineData(RibbonBuiltInTheme.Office2021Light, false, false, 120)]
    public void Helper_paints_matching_corner_pairs_and_applies_the_list_palette(RibbonBuiltInTheme family, bool dark, bool rounded, int dpi) => FoundationTests.Sta(() =>
    {
        var theme = RibbonThemes.GetPalette(family, dark);
        var appearance = new RibbonContentAppearance(theme, RibbonContentSurface.OptionsPage, new(theme.Surface));
        using var renderer = new RibbonRenderer();
        using var image = new Bitmap(65, 31);
        using var graphics = Graphics.FromImage(image);
        graphics.Clear(Color.Yellow);
        RibbonContentTheming.DrawFrame(renderer, new(graphics, new(Point.Empty, image.Size), theme, Control.DefaultFont, dpi), new(Color.White), Color.Red);
        int corner = image.GetPixel(0, 0).ToArgb();
        Assert.Equal(corner, image.GetPixel(image.Width - 1, 0).ToArgb());
        Assert.Equal(corner, image.GetPixel(0, image.Height - 1).ToArgb());
        Assert.Equal(corner, image.GetPixel(image.Width - 1, image.Height - 1).ToArgb());
        Assert.Equal(Color.Red.ToArgb(), image.GetPixel(image.Width / 2, 0).ToArgb());
        Assert.Equal(rounded, corner != Color.Red.ToArgb());

        using var list = new ListBox();
        using var tree = new TreeView();
        using var scrollHost = new RibbonThemedScrollHost(tree);
        RibbonContentTheming.Apply(list, appearance);
        RibbonContentTheming.Apply(scrollHost, appearance);
        Assert.Equal(list.BackColor, tree.BackColor);
        if (rounded && (!dark || family == RibbonBuiltInTheme.Office2024Light))
            Assert.NotEqual(theme.Surface.ToArgb(), list.BackColor.ToArgb());
        if (theme.OptionsAppearance?.ListBackgroundFill is { } fill)
            Assert.Equal(RibbonFillColors.At(fill, .5).ToArgb(), list.BackColor.ToArgb());
        else if (theme.OptionsAppearance is { ListBackgroundColor.IsEmpty: false } options)
            Assert.Equal(options.ListBackgroundColor.ToArgb(), list.BackColor.ToArgb());
    });
}
