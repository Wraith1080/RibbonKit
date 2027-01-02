using System.Diagnostics;
using System.Drawing.Imaging;
using System.Reflection;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class LunaBlueCompanionTests
{
    private static RibbonTheme Luna => RibbonThemes.WindowsXpLunaBlue;
    private static RibbonControl Ribbon() => new()
    {
        BuiltInTheme = RibbonBuiltInTheme.WindowsXpLunaBlue, AnimationLevel = RibbonAnimationLevel.None,
        BindingContext = new BindingContext()
    };

    private static void Show(Form form)
    {
        form.ShowInTaskbar = false;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new(-16000, -16000);
        form.Show();
        Application.DoEvents();
    }

    private static void Save(Bitmap image, string name)
    {
        if (Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_COMPANION_CAPTURE") is not { Length: > 0 } directory) return;
        Directory.CreateDirectory(directory);
        image.Save(Path.Combine(directory, name + ".png"), ImageFormat.Png);
    }

    private static Bitmap Capture(Control control, string name)
    {
        var image = new Bitmap(control.Width, control.Height);
        control.DrawToBitmap(image, new(Point.Empty, control.Size));
        if (control is RibbonMdiChildForm child)
        {
            // PRF_NONCLIENT paints the frame at the window origin. Compose the
            // document's separate client print at the native client offset.
            using var client = new Bitmap(child.ClientSize.Width, child.ClientSize.Height, PixelFormat.Format24bppRgb);
            RibbonMotionScene.PrintClient(child, client);
            var origin = child.Parent!.PointToScreen(child.Location);
            var clientOrigin = child.PointToScreen(Point.Empty);
            using var g = Graphics.FromImage(image);
            g.DrawImageUnscaled(client, clientOrigin.X - origin.X, clientOrigin.Y - origin.Y);
        }
        Save(image, name);
        return image;
    }

    private static bool Contains(Bitmap image, Rectangle area, Func<Color, bool> test)
    {
        for (int y = area.Top; y < area.Bottom; y++)
        for (int x = area.Left; x < area.Right; x++)
            if (test(image.GetPixel(x, y))) return true;
        return false;
    }

    private static bool Green(Color color) => color.G > color.R + 35 && color.G > color.B + 35;
    private static bool Red(Color color) => color.R > color.G + 70 && color.R > color.B + 70;

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Input_faces_grips_and_action_rims_preserve_physical_lighting_and_ink(int dpi) => FoundationTests.Sta(() =>
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
        using var image = new Bitmap(S(546), S(248), PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(image);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Luna.Background);
        using var painter = new RibbonOffice2024Renderer();
        using var rounded = new RoundedPainter();
        using var font = new Font("Segoe UI", S(12), FontStyle.Regular, GraphicsUnit.Pixel);
        using var combo = new RibbonComboBoxItem { ShowLabel = false };
        using var box = new RibbonCheckBoxItem();
        using var radio = new RibbonRadioButtonItem();
        using var button = new Button { Text = "Apply" };
        using var action = new RibbonButtonItem { Text = "Review" };
        combo.Items.Add("Choice");
        var theme = Luna with { Accent = Color.FromArgb(0xFF, 0xEE, 0xA0) };
        for (int row = 0; row < 5; row++)
        {
            bool enabled = row != 4;
            int top = 10 + 48 * row;
            var c = new RibbonPaintContext(g, Rectangle.Empty, theme, font, dpi,
                Hot: row is 1 or 2, Pressed: row == 2, Focused: row == 3);
            RibbonPaintContext At(int x, int w, int h = 26) => c with
            {
                Bounds = new(S(x), S(top + (26 - h) / 2), S(w), S(h))
            };
            combo.Enabled = box.Enabled = radio.Enabled = button.Enabled = action.Enabled = enabled;
            box.CheckState = row == 0 ? CheckState.Unchecked : row == 2 ? CheckState.Indeterminate : CheckState.Checked;
            radio.Checked = row != 0;
            painter.DrawCheckBoxIndicator(At(10, 16, 16), box);
            RibbonCommandContentRenderer.DrawHostedCheck(painter, At(36, 16, 16), box.CheckState, enabled);
            painter.DrawRadioButtonIndicator(At(62, 16, 16), radio);
            foreach (var x in new[] { 10, 36, 62 })
            {
                var well = At(x, 16, 16).Bounds;
                Assert.Equal(enabled && row != 0, Contains(image, well, Green));
                Assert.False(Contains(image, well, color => color.ToArgb() == theme.Accent.ToArgb()));
            }
            var field = At(90, 76);
            painter.DrawComboBox(field, combo, field.Bounds);
            var arrow = RibbonEditorLayout.ComboButton(field.Bounds, dpi, theme: theme);
            var expected = row switch { 1 => 0x316AC5, 2 or 3 => 0x003C74, _ => 0x7F9DB9 };
            Assert.Equal(expected, image.GetPixel(field.Bounds.Left, field.Bounds.Top + S(10)).ToArgb() & 0xffffff);
            int center = arrow.Left + arrow.Width / 2;
            if (enabled)
            {
                // Both separators end in blue. Pressing reverses the lighting.
                int topEdge = arrow.Top + 2 * S(1), bottomEdge = arrow.Bottom - 1 - 2 * S(1);
                Assert.Equal(Color.White.ToArgb(), image.GetPixel(center, topEdge - 1).ToArgb());
                Assert.Equal(Color.White.ToArgb(), image.GetPixel(center, bottomEdge + 1).ToArgb());
                Assert.Equal(row == 2 ? 0x7C9ED8 : 0xD7E1FB, image.GetPixel(center, topEdge).ToArgb() & 0xffffff);
                Assert.Equal(row == 2 ? 0xD7E1FB : 0x7C9ED8, image.GetPixel(center, bottomEdge).ToArgb() & 0xffffff);
            }
            else Assert.False(Contains(image, field.Bounds, color => color.ToArgb() == Color.White.ToArgb()));
            painter.DrawComboBoxItem(At(178, 78), combo, 0, row == 3);
            if (row == 3) Assert.Equal(theme.Accent.ToArgb(), image.GetPixel(S(179), field.Bounds.Top + S(10)).ToArgb());
            var thumb = At(268, 18, 36);
            theme.EditorBevel!.DrawButton(painter, thumb, enabled, thumb: true);
            if (enabled)
            {
                foreach (var bounds in new[] { thumb.Bounds, Rectangle.Intersect(arrow, Rectangle.Inflate(field.Bounds, -S(1), -S(1))) })
                {
                    int y = bounds.Top + S(6);
                    var left = image.GetPixel(bounds.Left + S(1), y);
                    var right = image.GetPixel(bounds.Right - S(1) - 1, y);
                    Assert.Equal(row != 2, left.R > right.R);
                    Assert.NotEqual(left.R, right.R);
                }
            }
            var apply = At(300, 80);
            foreach (bool accent in new[] { true, false })
            {
                RibbonOptionsButtonRenderer.Draw(rounded, apply, button, accent, c.Hot, c.Pressed, true, false, 0, theme.Background);
                var ink = enabled ? theme.OptionsAppearance!.ButtonBorderColor : theme.OptionsAppearance!.ButtonDisabledBorderColor;
                int x = apply.Bounds.Left + apply.Bounds.Width / 2;
                int y = apply.Bounds.Top + apply.Bounds.Height / 2;
                Assert.Equal(ink.ToArgb(), image.GetPixel(x, apply.Bounds.Top).ToArgb());
                Assert.NotEqual(ink.ToArgb(), image.GetPixel(x, apply.Bounds.Top + 1).ToArgb());
                Assert.Equal(ink.ToArgb(), image.GetPixel(apply.Bounds.Left, y).ToArgb());
                Assert.NotEqual(ink.ToArgb(), image.GetPixel(apply.Bounds.Left + 1, y).ToArgb());
            }
            var review = At(392, 92);
            painter.DrawMessageAction(review, action);
            painter.DrawMessageClose(At(500, 30, 30), enabled);
            var face = review.Bounds;
            int mid = face.Left + face.Width / 2;
            var rim = image.GetPixel(mid, face.Top + 1);
            if (row == 1) Assert.True(rim.R > rim.B + 60);
            if (row == 2) Assert.True(rim.R < image.GetPixel(mid, face.Bottom - 2).R);
            if (row == 3) Assert.True(rim.B > rim.R);
            Assert.Equal(enabled, Contains(image, At(500, 30, 30).Bounds, Red));
        }
        Save(image, $"states-{dpi}");
    });

    [Theory]
    [InlineData(RibbonLayoutMode.Simplified, false)]
    [InlineData(RibbonLayoutMode.Simplified, true)]
    [InlineData(RibbonLayoutMode.Classic, false)]
    public void Minimized_tab_preserves_the_body_gradient_behind_editor_labels(RibbonLayoutMode mode, bool rtl) => FoundationTests.Sta(() =>
    {
        using var form = new Form { ClientSize = new(720, 350) };
        using var bar = Ribbon();
        bar.LayoutMode = mode;
        bar.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        var tab = new RibbonTab { Text = "Inputs" };
        var group = new RibbonGroup { Text = "Fields" };
        var zoom = new RibbonComboBoxItem { Text = "Zoom", InputWidth = 160, SimplifiedPlacement = RibbonSimplifiedPlacement.Inline };
        zoom.Items.Add("100%");
        zoom.SelectedIndex = 0;
        group.Items.Add(zoom);
        tab.Groups.Add(group);
        bar.Tabs.Add(tab);
        form.Controls.Add(bar);
        Show(form);

        bar.IsMinimized = true;
        bar.Activate(bar.Snapshot.Targets.Single(t => t.Element == tab));
        var popup = bar.Popups.Top!;
        var editor = bar.Editors.EditorFor(zoom)!;
        var presenter = editor.Parent!;
        Assert.Same(popup, presenter.Parent);
        using var image = new Bitmap(popup.Width, popup.Height, PixelFormat.Format24bppRgb);
        RibbonMotionScene.Capture(bar, popup, image);
        Save(image, $"minimized-{mode}-{rtl}");

        // Luna's horizontal gradient should continue from the top margin through the label.
        int x = rtl ? presenter.Right - 3 : presenter.Left + 2;
        var background = image.GetPixel(x, 0).ToArgb();
        Assert.NotEqual(Color.White.ToArgb(), background);
        Assert.Equal(background, image.GetPixel(x, presenter.Top + 2).ToArgb());
        Assert.Equal(bar.Theme.EditorBackgroundFor(true).ToArgb(), editor.BackColor.ToArgb());
    });

    [Fact]
    public void Disabled_choice_selection_matches_the_field_and_recovers_when_enabled() => FoundationTests.Sta(() =>
    {
        using var form = new Form { ClientSize = new(640, 310) };
        using var bar = Ribbon();
        var tab = new RibbonTab { Text = "Home" };
        var group = new RibbonGroup { Text = "Inputs" };
        var choice = new RibbonComboBoxItem { Text = "Unavailable", InputWidth = 180, Enabled = false };
        choice.Items.Add("Disabled choice");
        choice.SelectedIndex = 0;
        group.Items.Add(choice);
        tab.Groups.Add(group);
        bar.Tabs.Add(tab);
        form.Controls.Add(bar);
        Show(form);
        var editor = Assert.IsAssignableFrom<ComboBox>(bar.Editors.EditorFor(choice));
        foreach (bool enabled in new[] { false, true, false })
        {
            choice.Enabled = enabled;
            Application.DoEvents();
            using var scene = new RibbonMotionScene(bar);
            Save(scene.Image, enabled ? "choice-enabled" : "choice-disabled");
            var origin = bar.PointToClient(editor.PointToScreen(Point.Empty));
            int x = origin.X + editor.Width * 2 / 3, y = origin.Y + editor.Height / 2;
            Assert.Equal(bar.Theme.EditorBackgroundFor(enabled).ToArgb(), scene.Image.GetPixel(x, y).ToArgb());
            Assert.Equal(0, editor.SelectedIndex);
        }
    });

    [Theory]
    [InlineData(false, false)] [InlineData(false, true)] [InlineData(true, false)] [InlineData(true, true)]
    public void Live_combo_reserves_text_and_reverts_or_commits_without_replacing_the_editor(bool editable, bool rtl) => FoundationTests.Sta(() =>
    {
        using var form = new Form { ClientSize = new(640, 310) };
        using var bar = Ribbon();
        bar.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        var tab = new RibbonTab { Text = "Home" };
        var group = new RibbonGroup { Text = "Font" };
        var size = new RibbonComboBoxItem { IsEditable = editable, ShowLabel = false, InputWidth = 48 };
        size.Items.AddRange("10", "12", "14");
        size.SelectedIndex = 0;
        var read = new RibbonTextBoxItem { Text = "Name", Value = "Aptos", ReadOnly = true };
        group.Items.AddRange(size, read, new RibbonCheckBoxItem { Text = "Wrap text", Checked = true });
        tab.Groups.Add(group);
        bar.Tabs.Add(tab);
        form.Controls.Add(bar);
        Show(form);
        var editor = Assert.IsAssignableFrom<ComboBox>(bar.Editors.EditorFor(size));
        var input = Assert.IsAssignableFrom<TextBox>(bar.Editors.EditorFor(read));
        var handle = editor.Handle;
        var ime = editor.ImeMode;
        foreach (var density in new[] { RibbonDensity.Compact, RibbonDensity.Touch })
        {
            bar.Density = density;
            Application.DoEvents();
            using var graphics = editor.CreateGraphics();
            var clip = Rectangle.Round(editor.Region!.GetBounds(graphics));
            var slot = RibbonEditorLayout.ComboButton(editor.ClientRectangle, bar.DeviceDpi, density, bar.Theme);
            Assert.Equal(RibbonLayoutEngine.Scale(density == RibbonDensity.Touch ? 44 : 22, bar.DeviceDpi), slot.Width);
            if (rtl) slot = RibbonDirection.Mirror(slot, editor.ClientRectangle);
            Assert.False(slot.IntersectsWith(clip));
            Assert.True(clip.Width >= TextRenderer.MeasureText("10", editor.Font, Size.Empty, TextFormatFlags.NoPadding).Width);
            Assert.Equal(handle, editor.Handle);
            Assert.Equal("10", editor.Text);
            Assert.True(input.ReadOnly);
            Assert.Equal("Aptos", input.Text);
            // WM_PRINT with PRF_CHILDREN ignores the native combo's text-only region.
            using var scene = new RibbonMotionScene(bar);
            Save(scene.Image, $"fields-{density}-{editable}-{rtl}");
            var point = new Point(slot.Left + slot.Width / 2, slot.Top + slot.Height / 2);
            point = editor.Parent!.PointToClient(editor.PointToScreen(point));
            foreach (string method in new[] { "OnMouseDown", "OnMouseUp" })
                editor.Parent.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(editor.Parent, [new MouseEventArgs(MouseButtons.Left, 1, point.X, point.Y, 0)]);
            Assert.True(size.IsDropDownOpen);
            Assert.True(bar.Editors.ProcessListKey(Keys.Escape));
        }
        size.ShowDropDown();
        Assert.True(bar.Editors.ProcessListKey(Keys.End));
        Assert.True(bar.Editors.ProcessListKey(Keys.Escape));
        Assert.Equal("10", size.Value);
        size.ShowDropDown();
        Assert.True(bar.Editors.ProcessListKey(Keys.End));
        Assert.True(bar.Editors.ProcessListKey(Keys.Enter));
        Assert.Equal("14", size.Value);
        Assert.False(size.IsDropDownOpen);
        Assert.Equal(ime, editor.ImeMode);
        Assert.Equal(handle, editor.Handle);
    });

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void Hosted_rail_keeps_native_range_ownership_repeat_drag_and_end_stops(bool rtl) => FoundationTests.Sta(() =>
    {
        using var form = new Form { ClientSize = new(260, 180) };
        var list = new ListBox { RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No, SelectedIndex = -1 };
        for (int i = 0; i < 80; i++) list.Items.Add($"Item {i}");
        list.SelectedIndex = 2;
        using var host = new RibbonThemedScrollHost(list) { Theme = Luna, Dock = DockStyle.Fill };
        form.Controls.Add(host);
        Show(form);
        var handle = list.Handle;
        var rail = host.Controls.Cast<Control>().Single(c => c != list.Parent);
        int S(int n) => RibbonLayoutEngine.Scale(n, rail.DeviceDpi);
        Assert.Equal(S(18), rail.Width);
        Assert.Equal(list.ClientSize.Width, list.Parent!.Width);
        Assert.Equal(rtl, rail.Left == 0);
        using var resting = Capture(host, $"scroll-{rtl}");
        void Mouse(string method, int y, int delta = 0)
        {
            var args = new MouseEventArgs(delta == 0 ? MouseButtons.Left : MouseButtons.None, 1, rail.Width / 2, y, delta);
            rail.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(rail, [args]);
        }
        Mouse("OnMouseDown", S(8));
        Assert.Equal(0, list.TopIndex);
        Mouse("OnMouseDown", rail.Height - S(8));
        Assert.Equal(1, list.TopIndex);
        var timer = Stopwatch.StartNew();
        while (list.TopIndex == 1 && timer.ElapsedMilliseconds < 2000)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        Assert.True(list.TopIndex > 1);
        rail.Capture = false;
        int position = list.TopIndex;
        Mouse("OnMouseMove", S(5));
        Assert.Equal(position, list.TopIndex);
        Mouse("OnMouseWheel", S(45), -120);
        if (SystemInformation.MouseWheelScrollLines != 0) Assert.True(list.TopIndex > position);
        list.TopIndex = 0;
        Application.DoEvents();
        Mouse("OnMouseDown", S(24));
        Assert.True(rail.Capture);
        Mouse("OnMouseMove", rail.Height + 10);
        using var dragged = Capture(host, $"scroll-drag-{rtl}");
        Mouse("OnMouseUp", rail.Height + 10);
        int last = list.TopIndex;
        Assert.True(last > 60);
        using var atEnd = Capture(rail, $"scroll-at-end-{rtl}");
        int gap = S(1), center = rail.Width / 2;
        Assert.Equal(Color.White.ToArgb(), atEnd.GetPixel(center, gap).ToArgb());
        Assert.Equal(0xD7E1FB, atEnd.GetPixel(center, 2 * gap).ToArgb() & 0xffffff);
        Assert.Equal(0xD7E1FB, atEnd.GetPixel(2 * gap, center).ToArgb() & 0xffffff);
        Assert.Equal(0x7C9ED8, atEnd.GetPixel(rail.Width - 1 - 2 * gap, center).ToArgb() & 0xffffff);
        Mouse("OnMouseDown", rail.Height - S(8));
        Assert.Equal(last, list.TopIndex);
        Assert.False(rail.Capture);
        host.ScrollButtonVisibility = RibbonScrollButtonVisibility.Hidden;
        list.Enabled = false;
        Mouse("OnMouseWheel", 30, 120);
        Mouse("OnMouseDown", 8);
        Assert.Equal(last, list.TopIndex);
        list.Enabled = true;
        host.Theme = RibbonThemes.Office2024Light;
        Application.DoEvents();
        host.Theme = Luna;
        Application.DoEvents();
        Assert.Equal(RibbonScrollButtonVisibility.Hidden, host.ScrollButtonVisibility);
        Assert.Equal(handle, list.Handle);
        Assert.Equal(2, list.SelectedIndex);
        using var hidden = Capture(host, $"scroll-hidden-{rtl}");
        list.HorizontalScrollbar = true;
        list.HorizontalExtent = 520;
        Application.DoEvents();
        Assert.False(rail.Visible);
        using var native = Capture(host, $"native-bars-{rtl}");
    });

    [Theory]
    [InlineData(RibbonDensity.Compact)] [InlineData(RibbonDensity.Touch)]
    public void Stacked_notices_and_tips_leave_other_rows_and_popups_alone(RibbonDensity density) => FoundationTests.Sta(() =>
    {
        using var form = new Form { ClientSize = new(590, 480) };
        using var bar = Ribbon();
        bar.Density = density;
        bar.Tabs.Add(new RibbonTab { Text = "Home", KeyTip = "H" });
        var first = new RibbonMessage { Title = "Protected view", Text = "Only enable editing if you trust the source of this document." };
        first.Action.Text = "Enable editing";
        var second = new RibbonMessage { Title = "Updates", Text = "Updates are available." };
        bar.MessageBar.Items.AddRange(first, second);
        form.Controls.Add(bar);
        Show(form);
        int invoked = 0;
        first.Action.Click += (_, _) => invoked++;
        var rows = bar.Snapshot.Messages;
        Assert.Equal(2, rows.Count);
        Assert.Equal(rows[0].Bounds.Bottom, rows[1].Bounds.Top);
        Assert.Equal(RibbonLayoutEngine.Scale(density == RibbonDensity.Touch ? 44 : 30, bar.DeviceDpi), rows[0].Close.Width);
        Assert.False(rows[0].Action.IntersectsWith(rows[0].Close));
        using var notices = Capture(bar, $"messages-{density}");
        Assert.True(Contains(notices, rows[0].Close, Red));
        Assert.True(Contains(notices, rows[1].Bounds, c => c.ToArgb() == unchecked((int)0xFFFFFFE1)));
        first.Action.PerformClick();
        Assert.Equal(1, invoked);
        first.Close.PerformClick();
        Assert.False(first.IsOpen);
        Assert.Same(second, Assert.Single(bar.Snapshot.Messages).Message);
        using var filter = new RibbonInputFilter(bar);
        form.Activate();
        bar.Focus();
        Application.DoEvents();
        void Key(Keys key)
        {
            var msg = Message.Create(bar.Handle, 0x100, (nint)key, 0);
            Assert.True(filter.PreFilterMessage(ref msg));
        }
        Key(Keys.F10);
        Assert.True(bar.KeyTipsActive);
        using var badges = Capture(bar, $"keytips-{density}");
        Key(Keys.Escape);
        Assert.False(bar.KeyTipsActive);
        using var tips = new Bitmap(260, 84, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(tips);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Luna.Background);
        var c = new RibbonPaintContext(g, new(0, 0, 190, 84), Luna, bar.Font, 96) { IsScreenTip = true };
        bar.Painter.DrawPopupFrame(c);
        bar.Painter.DrawScreenTip(c, "Save", "Save this document.", new(12, 10, 160, 24), new(12, 36, 164, 32));
        bar.Painter.DrawKeyTip(c with { IsScreenTip = false, Bounds = new(210, 23, 34, 28) }, "H");
        Assert.Equal(unchecked((int)0xFFFFFFE1), tips.GetPixel(6, 6).ToArgb());
        Assert.Equal(unchecked((int)0xFFFFFFE1), tips.GetPixel(214, 27).ToArgb());
        Assert.Equal(Color.White.ToArgb(), Luna.PopupBackground.ToArgb());
        Save(tips, "tips");
    });

    [Fact]
    public void Customize_keeps_the_default_button_validation_and_draft_checkpoint() => FoundationTests.Sta(() =>
    {
        using var bar = Ribbon();
        var home = new RibbonTab { Id = "home", Text = "Home" };
        var group = new RibbonGroup { Id = "clipboard", Text = "Clipboard" };
        group.Items.AddRange(new RibbonButtonItem { Id = "copy", Text = "Copy" }, new RibbonButtonItem { Id = "paste", Text = "Paste" });
        home.Groups.Add(group);
        bar.Tabs.Add(home);
        bar.QuickAccessItems.Add(new RibbonButtonItem { Id = "undo", Text = "Undo" });
        bar.CommandCatalog.CaptureDefaults();
        using var dialog = new RibbonQuickAccessCustomizationForm(bar, "test.luna");
        var page = new RibbonOptionsPage { Text = "General" };
        bool valid = false;
        page.Applying += (_, args) => args.Cancel = !valid;
        dialog.Pages.Insert(0, page);
        Show(dialog);
        T Child<T>(string name) where T : Control => Assert.IsAssignableFrom<T>(Assert.Single(dialog.Controls.Find(name, true)));
        Assert.Same(Child<Button>("AcceptCustomization"), dialog.AcceptButton);
        Assert.Same(Child<Button>("CancelCustomization"), dialog.CancelButton);
        Assert.Equal(0xD3E5FA, dialog.BackColor.ToArgb() & 0xffffff);
        dialog.SelectedPage = dialog.Pages.Single(p => p.Name == "QuickAccessOptionsPage");
        var search = Child<TextBox>("CommandSearch");
        search.Text = "Copy";
        Assert.Single(Child<ListBox>("AvailableCommands").Items.Cast<object>());
        Child<Button>("AddCommand").PerformClick();
        Assert.Single(bar.QuickAccessItems);
        Child<Button>("ApplyCustomization").PerformClick();
        Assert.Equal(2, bar.QuickAccessItems.Count);
        using var quick = Capture(dialog, "customize-quick-access");
        dialog.SelectedPage = dialog.ActiveRibbonPage;
        Application.DoEvents();
        using var tree = Capture(dialog, "customize-ribbon");
        dialog.AcceptButton!.PerformClick();
        Assert.True(dialog.Visible);
        Assert.Same(page, dialog.SelectedPage);
        valid = true;
        dialog.CancelButton!.PerformClick();
        Assert.Equal(DialogResult.Cancel, dialog.DialogResult);
        Assert.Equal(2, bar.QuickAccessItems.Count);
    });

    [Fact]
    public void Group_choices_and_icon_selection_keep_the_draft_until_Enter() => FoundationTests.Sta(() =>
    {
        using var ribbon = Ribbon();
        ribbon.AccentColor = Color.FromArgb(0xFF, 0xEE, 0xA0);
        var home = new RibbonTab { Id = "home", Text = "Home" };
        var commands = new RibbonGroup { Id = "commands", Text = "Commands" };
        foreach (string id in new[] { "copy", "open", "save" })
            commands.Items.Add(new RibbonButtonItem { Id = id, Text = id, Icon = RibbonStockIcons.Create(id) });
        home.Groups.Add(commands);
        ribbon.Tabs.Add(home);
        ribbon.CommandCatalog.CaptureDefaults();
        var draft = new RibbonCustomizationGroup { Label = "Original", IconCommandId = "copy" };
        using var dialog = new RibbonCustomizationGroupDialog(ribbon, ribbon, draft, draft.Label, false);
        Show(dialog);
        var icons = Assert.IsAssignableFrom<ListView>(Assert.Single(dialog.Controls.Find("RibbonGroupIcons", true)));
        var choice = Assert.IsType<RibbonOptionsComboBox>(Assert.Single(dialog.Controls.Find("RibbonGroupLayout", true)));
        var name = Assert.IsType<TextBox>(Assert.Single(dialog.Controls.Find("RibbonGroupName", true)));
        Assert.Equal("copy", Assert.Single(icons.SelectedItems.Cast<ListViewItem>()).Tag);
        using var tiles = Capture(icons, "group-icons");
        Assert.True(Contains(tiles, icons.ClientRectangle, c => c.ToArgb() == ribbon.Theme.Accent.ToArgb()));
        var start = choice.SelectedIndex;
        choice.Focus();
        choice.OpenChoice();
        Assert.True(choice.ChoiceOpen);
        var down = Message.Create(choice.Handle, 0x100, (nint)Keys.Down, 0);
        Assert.True(choice.PreFilterMessage(ref down));
        choice.CloseChoice(false, true);
        Assert.Equal(start, choice.SelectedIndex);
        icons.Items["save"]!.Selected = true;
        name.Text = "Shared";
        Assert.Equal("Original", draft.Label);
        Assert.Equal("copy", draft.IconCommandId);
        using var group = Capture(dialog, "customize-group");
        var enter = Message.Create(name.Handle, 0x100, (nint)Keys.Enter, 0);
        Assert.True(name.PreProcessMessage(ref enter));
        Assert.Equal(DialogResult.OK, dialog.DialogResult);
        Assert.Equal("Shared", draft.Label);
        Assert.Equal("save", draft.IconCommandId);
    });

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void Raised_content_tabs_join_the_page_across_selection_changes(bool rtl) => FoundationTests.Sta(() =>
    {
        if (SystemInformation.HighContrast) return;
        using var form = new Form { ClientSize = new(405, 150) };
        using var tabs = new TabControl { Dock = DockStyle.Fill, RightToLeftLayout = rtl,
            RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No };
        tabs.TabPages.AddRange([new("General"), new("View"), new("File Types")]);
        form.Controls.Add(tabs);
        var theme = Luna with { Accent = Color.Purple };
        RibbonContentTheming.ApplyChrome(form, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        Show(form);
        var handle = tabs.Handle;
        foreach (int selected in new[] { 0, 1, 2 })
        {
            tabs.SelectedIndex = selected;
            Application.DoEvents();
            using var image = Capture(tabs, $"content-tabs-{rtl}-{selected}");
            int join = tabs.DisplayRectangle.Top - 3;
            for (int index = 0; index < tabs.TabCount; index++)
            {
                var rect = tabs.GetTabRect(index);
                if (rtl) rect = RibbonDirection.Mirror(rect, tabs.ClientRectangle);
                int x = rect.Left + rect.Width / 2;
                if (index == selected)
                {
                    Assert.True(Contains(image, new(x, 0, 1, rect.Top + 2), Red));
                    for (int y = join - 1; y <= join + 1; y++)
                        Assert.Equal(theme.Surface.ToArgb(), image.GetPixel(x, y).ToArgb());
                }
                else
                {
                    Assert.Equal(0x919B9C, image.GetPixel(x, join).ToArgb() & 0xffffff);
                    Assert.NotEqual(theme.Surface.ToArgb(), image.GetPixel(x, join - 1).ToArgb());
                }
            }
            Assert.Equal(handle, tabs.Handle);
        }
    });

    [Fact]
    public void Opted_in_host_content_survives_switches_without_replacing_controls_or_editing_the_document() => FoundationTests.Sta(() =>
    {
        using var form = new Form { ClientSize = new(405, 145) };
        var page = new Panel { Dock = DockStyle.Fill };
        var text = new TextBox { Text = "Draft", Bounds = new(12, 12, 174, 22) };
        var values = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Bounds = new(202, 12, 165, 22) };
        values.Items.AddRange(["Small", "Large"]);
        values.SelectedIndex = 1;
        var check = new CheckBox { Text = "Mixed", CheckState = CheckState.Indeterminate, Bounds = new(12, 49, 106, 24) };
        var radio = new RadioButton { Text = "Portrait", Checked = true, Bounds = new(132, 49, 120, 24) };
        var count = new NumericUpDown { Value = 42, Bounds = new(266, 49, 100, 24) };
        var button = new Button { Text = "&Print", Bounds = new(12, 92, 90, 30) };
        var excluded = new Panel { BackColor = Color.Salmon, Bounds = new(132, 92, 235, 30) };
        page.Controls.AddRange([text, values, check, radio, count, button, excluded]);
        form.Controls.Add(page);
        void Apply(RibbonTheme theme) => RibbonContentTheming.ApplyChrome(page,
            new(theme, RibbonContentSurface.OptionsPage, new(theme.OptionsAppearance?.BackgroundColor ?? theme.Background)),
            control => control == excluded);
        Apply(Luna);
        Show(form);
        text.Focus();
        text.Select(1, 2);
        var handles = page.Controls.Cast<Control>().Select(c => c.Handle).ToArray();
        Apply(RibbonThemes.Office2024Light);
        Apply(Luna);
        Application.DoEvents();
        Assert.Equal(handles, page.Controls.Cast<Control>().Select(c => c.Handle));
        Assert.True(text.Focused);
        Assert.Equal(("Draft", 1, 2), (text.Text, text.SelectionStart, text.SelectionLength));
        Assert.Equal(1, values.SelectedIndex);
        Assert.Equal(CheckState.Indeterminate, check.CheckState);
        Assert.True(radio.Checked);
        Assert.Equal(42, count.Value);
        Assert.Equal(Color.Salmon, excluded.BackColor);
        using var host = Capture(page, "host-content");
        if (!SystemInformation.HighContrast)
        {
            values.Enabled = false;
            using var disabled = Capture(values, "host-choice-disabled");
            Assert.Equal(Luna.DisabledEditorBackground.ToArgb(), disabled.GetPixel(values.Width / 2, values.Height / 2).ToArgb());
            Assert.Equal(1, values.SelectedIndex);
        }
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Document_caption_faces_meet_at_their_native_hit_boundaries(bool rtl) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { IsMdiContainer = true, ClientSize = new(720, 500) };
        using var bar = Ribbon();
        form.Controls.Add(bar);
        form.Ribbon = bar;
        Show(form);
        using var child = new RibbonMdiChildForm { MdiParent = form, Text = "Notes 1", Size = new(475, 210),
            RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No, RightToLeftLayout = rtl };
        child.Show();
        Application.DoEvents();
        var origin = child.Parent!.PointToScreen(child.Location);
        int row = (child.PointToScreen(Point.Empty).Y - origin.Y) / 2;
        int Hit(int x)
        {
            var point = (nint)(((origin.Y + row) << 16) | ((origin.X + x) & 0xffff));
            var message = Message.Create(child.Handle, 0x84, 0, point); // WM_NCHITTEST
            child.WindowTarget.OnMessage(ref message);
            return (int)message.Result;
        }

        using var image = Capture(child, rtl ? "mdi-buttons-rtl" : "mdi-buttons");
        int side = RibbonLayoutEngine.Scale(20, child.DeviceDpi);
        int[] buttons = rtl ? [20, 9, 8] : [8, 9, 20];
        int left = Enumerable.Range(0, child.Width).First(x => Hit(x) == buttons[0]);
        foreach (int hit in buttons)
        {
            Assert.Equal(hit, Hit(left));
            Assert.Equal(hit, Hit(left + side - 1));
            Assert.Equal(Color.White.ToArgb(), image.GetPixel(left, row).ToArgb());
            Assert.Equal(Color.White.ToArgb(), image.GetPixel(left + side - 1, row).ToArgb());
            Assert.Equal(hit == 20, Red(image.GetPixel(left + side / 5, row)));
            left += side;
        }
        Assert.DoesNotContain(Hit(left), buttons);
        bar.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        Assert.Equal(RibbonLayoutEngine.Scale(34, child.DeviceDpi), Enumerable.Range(0, child.Width).Count(x => Hit(x) == 20));
    });

    [Fact]
    public void Document_activation_and_merge_keep_blue_frames_and_application_content() => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { IsMdiContainer = true, MergeMdiChildCaption = true, ClientSize = new(850, 530) };
        using var bar = Ribbon();
        bar.Tabs.Add(new RibbonTab { Id = "home", Text = "Home" });
        form.Controls.Add(bar);
        form.Ribbon = bar;
        Show(form);
        var workspace = form.Controls.OfType<MdiClient>().Single();
        Assert.Equal(0xAEC3DE, workspace.BackColor.ToArgb() & 0xffffff);
        using var source = new RibbonMergeSource();
        var group = new RibbonGroupContribution { TargetTabId = "home" };
        group.Group.Items.Add(new RibbonButtonItem { Text = "Save" });
        source.Groups.Add(group);
        using var first = new RibbonMdiChildForm { MdiParent = form, Text = "Report", StartPosition = FormStartPosition.Manual,
            Bounds = new(8, 8, 410, 210), BackColor = Color.Linen };
        using var other = new RibbonMdiChildForm { MdiParent = form, Text = "Notes", StartPosition = FormStartPosition.Manual,
            Bounds = new(440, 8, 360, 210) };
        form.SetMdiMergeSource(first, source);
        other.Show();
        first.Show();
        first.Activate();
        Application.DoEvents();
        var handle = first.Handle;
        Assert.Same(bar, source.MergedInto);
        using var active = Capture(first, "mdi-active");
        var band = new Rectangle(0, 0, first.Width, Math.Min(first.Height, RibbonLayoutEngine.Scale(34, first.DeviceDpi)));
        Assert.True(Contains(active, band, Red));
        Assert.Equal(0x0054E3, active.GetPixel(1, first.Height / 2).ToArgb() & 0xffffff);
        bar.AccentColor = Color.Magenta;
        other.Activate();
        Application.DoEvents();
        Assert.Null(source.MergedInto);
        using var inactive = Capture(first, "mdi-inactive");
        Assert.Equal(0x7C9FDB, inactive.GetPixel(1, first.Height / 2).ToArgb() & 0xffffff);
        Assert.Equal(Color.Linen.ToArgb(), inactive.GetPixel(first.Width - 8, first.Height - 8).ToArgb());
        first.Activate();
        first.WindowState = FormWindowState.Maximized;
        Application.DoEvents();
        var buttons = bar.Snapshot.Targets.Where(t => t.Kind == TargetKind.MdiCaption).ToArray();
        Assert.Equal(3, buttons.Length);
        using var merged = Capture(bar, "mdi-merged");
        var ink = bar.HeaderPaintTheme(composited: false, chrome: true).Foreground;
        foreach (var button in buttons)
        {
            Assert.True(Contains(merged, button.Bounds, color => color.ToArgb() == ink.ToArgb()));
            Assert.False(Contains(merged, button.Bounds, color => Red(color) || color.B > color.R + 70));
        }
        bar.MdiCaptionItems.Single(item => item.Action == RibbonMdiAction.Restore).PerformClick();
        Application.DoEvents();
        Assert.Equal(FormWindowState.Normal, first.WindowState);
        Assert.Empty(bar.MdiCaptionItems);
        Assert.Equal(handle, first.Handle);
        Assert.Equal(Color.Linen, first.BackColor);
        workspace.BackColor = Color.Beige;
        bar.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        Assert.Equal(Color.Beige, workspace.BackColor);
    });
}
