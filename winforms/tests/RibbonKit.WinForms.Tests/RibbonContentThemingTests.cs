using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class RibbonContentThemingTests
{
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
