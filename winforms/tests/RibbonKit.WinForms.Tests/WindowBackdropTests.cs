using System.ComponentModel;
using System.Runtime.InteropServices;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class WindowBackdropTests
{
    [Theory]
    [InlineData(RibbonWindowBackdrop.Mica, "Form")]
    [InlineData(RibbonWindowBackdrop.Acrylic, "Form")]
    [InlineData(RibbonWindowBackdrop.Mica, "Transparent panel")]
    [InlineData(RibbonWindowBackdrop.Mica, "Opaque panel")]
    public void Themed_group_exposes_material_through_its_interior(RibbonWindowBackdrop backdrop, string host) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Size = new(500, 300), Backdrop = backdrop };
        using Panel panel = host == "Opaque panel" ? new RibbonBackdropPanel() : new Panel();
        panel.Dock = DockStyle.Fill;
        using var group = new GroupBox { Text = "Details", Bounds = new(24, 70, 210, 95) };
        bool direct = host == "Form";
        bool transparent = host != "Opaque panel";
        if (!direct) form.Controls.Add(panel);
        Control parent = direct ? form : panel;
        parent.Controls.Add(group);
        var theme = RibbonThemes.Office2024Flat;
        RibbonContentTheming.ApplyChrome(direct ? group : panel, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        form.Show();
        Assert.Equal(backdrop, form.EffectiveBackdrop);

        using var output = new Bitmap(1, 1);
        using var destination = Graphics.FromImage(output);
        using var buffer = new RibbonBackdropBuffer();
        buffer.Paint(destination, group.Size, group.Height, Color.Transparent, graphics =>
        {
            var dc = graphics.GetHdc();
            try { SendMessage(group.Handle, 0x0318, dc, 0); } // WM_PRINTCLIENT
            finally { graphics.ReleaseHdc(dc); }
        }, copyToDestination: false);

        var image = buffer.Image;
        int top = group.Font.Height / 2, right = image.Width - 1, bottom = image.Height - 1;
        Assert.Equal(transparent ? 0 : 255, image.GetPixel(image.Width / 2, top - 1).A);
        foreach (var corner in new Point[] { new(0, top), new(right, top), new(0, bottom), new(right, bottom) })
            Assert.Equal(transparent ? 0 : 255, image.GetPixel(corner.X, corner.Y).A);
        Assert.Equal(transparent ? 0 : theme.Surface.ToArgb(), image.GetPixel(image.Width / 2, image.Height / 2).ToArgb());
        Assert.Equal(theme.BodyBorder.ToArgb(), image.GetPixel(image.Width / 2, bottom).ToArgb());
        Assert.True(CountOpaqueInk(image, new(8, 1, 60, group.Font.Height - 1)) > 20, "The caption must retain its ink over material.");
    });

    [Theory]
    [InlineData("Panel")]
    [InlineData("FlowLayoutPanel")]
    [InlineData("TableLayoutPanel")]
    public void Themed_layout_panels_follow_effective_backdrop_and_keep_custom_paint(string kind) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Size = new(500, 300) };
        using Panel panel = kind switch
        {
            "FlowLayoutPanel" => new FlowLayoutPanel(),
            "TableLayoutPanel" => new TableLayoutPanel(),
            _ => new Panel()
        };
        panel.Bounds = new(24, 70, 210, 95);
        form.Controls.Add(panel);
        panel.Paint += (_, e) => e.Graphics.FillRectangle(Brushes.Lime, 12, 12, 18, 18);
        var theme = RibbonThemes.Office2024Flat;
        RibbonContentTheming.ApplyChrome(panel, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        form.Show();
        Assert.Equal(theme.Surface.ToArgb(), panel.BackColor.ToArgb());

        foreach (var material in new[] { RibbonWindowBackdrop.Mica, RibbonWindowBackdrop.Acrylic })
        {
            form.Backdrop = material;
            Assert.Equal(material, form.EffectiveBackdrop);
            Assert.Equal(0, panel.BackColor.A);
            using var output = new Bitmap(1, 1);
            using var destination = Graphics.FromImage(output);
            using var buffer = new RibbonBackdropBuffer();
            buffer.Paint(destination, panel.Size, 0, Color.Magenta, graphics =>
            {
                var dc = graphics.GetHdc();
                try { SendMessage(panel.Handle, 0x0318, dc, 0); } // WM_PRINTCLIENT
                finally { graphics.ReleaseHdc(dc); }
            }, copyToDestination: false);
            Assert.Equal(0, buffer.Image.GetPixel(panel.Width / 2, panel.Height / 2).A);
            Assert.Equal(Color.Lime.ToArgb(), buffer.Image.GetPixel(16, 16).ToArgb());
        }
        form.Backdrop = RibbonWindowBackdrop.None;
        Assert.Equal(theme.Surface.ToArgb(), panel.BackColor.ToArgb());
    });

    [Theory]
    [InlineData(RibbonWindowBackdrop.Mica, "Button")]
    [InlineData(RibbonWindowBackdrop.Acrylic, "Button")]
    [InlineData(RibbonWindowBackdrop.Mica, "CheckBox")]
    [InlineData(RibbonWindowBackdrop.Mica, "RadioButton")]
    public void Themed_controls_over_material_keep_their_labels_opaque(RibbonWindowBackdrop backdrop, string controlType) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Size = new(500, 300), Backdrop = backdrop };
        using ButtonBase button = controlType switch
        {
            "CheckBox" => new CheckBox(),
            "RadioButton" => new RadioButton(),
            _ => new Button()
        };
        button.Text = "Save changes";
        button.Bounds = new(24, 70, 160, 44);
        form.Controls.Add(button);
        var theme = RibbonThemes.Office2024Flat;
        RibbonContentTheming.ApplyChrome(button, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        form.Show();
        Assert.Equal(backdrop, form.EffectiveBackdrop);

        using var output = new Bitmap(1, 1);
        using var destination = Graphics.FromImage(output);
        using var buffer = new RibbonBackdropBuffer();
        buffer.Paint(destination, button.Size, button.Height, Color.Transparent, graphics =>
        {
            var dc = graphics.GetHdc();
            try { SendMessage(button.Handle, 0x0318, dc, 0); } // WM_PRINTCLIENT
            finally { graphics.ReleaseHdc(dc); }
        }, copyToDestination: false);

        Assert.True(CountOpaqueInk(buffer.Image, new(34, 8, 86, 28)) > 20, "The control label must survive the material alpha channel.");
        if (button is CheckBox or RadioButton)
        {
            int center = (int)Math.Round(10 * button.DeviceDpi / 96d);
            Assert.Equal(0, buffer.Image.GetPixel(center, button.Height / 2).A);
        }
    });

    [Theory]
    [InlineData(RibbonWindowBackdrop.Mica)]
    [InlineData(RibbonWindowBackdrop.Acrylic)]
    public void ApplyChrome_themes_native_editors_in_place_and_retains_the_edit_session(RibbonWindowBackdrop backdrop) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Size = new(500, 300) };
        using var group = new GroupBox { Bounds = new(20, 68, 380, 120), Text = "Native editors" };
        using var edit = new TextBox { Text = "Retained text", Location = new(15, 40), Width = 150 };
        using var combo = new ComboBox { Text = "Retained choice", Location = new(180, 40), Width = 150 };
        combo.Items.AddRange(["First", "Second"]);
        group.Controls.AddRange([edit, combo]);
        form.Controls.Add(group);
        form.Show();
        nint editHandle = edit.Handle, comboHandle = combo.Handle;
        var editBounds = edit.Bounds;
        var comboBounds = combo.Bounds;
        edit.Select(2, 5);
        combo.Select(2, 5);

        var theme = RibbonThemes.Office2024Flat with { EditorBorder = Color.DarkGreen, EditorAppearance = new() { ActiveBorderColor = Color.DarkGreen } };
        RibbonContentTheming.ApplyChrome(group, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        form.Backdrop = backdrop;
        Assert.Equal(backdrop, form.EffectiveBackdrop);
        Assert.True(RibbonDrawingHold.HasOpacity(edit.Handle));
        Assert.True(RibbonDrawingHold.HasOpacity(combo.Handle));
        Assert.Equal((editHandle, comboHandle), (edit.Handle, combo.Handle));
        Assert.Equal((editBounds, comboBounds), (edit.Bounds, combo.Bounds));
        Assert.Equal(("Retained text", "Retained choice"), (edit.Text, combo.Text));
        Assert.Equal((2, 5), (edit.SelectionStart, edit.SelectionLength));
        Assert.Equal((2, 5), (combo.SelectionStart, combo.SelectionLength));
        Assert.Equal(ComboBoxStyle.DropDown, combo.DropDownStyle);
        Assert.Equal(DrawMode.Normal, combo.DrawMode);
        AssertBorder(edit);
        AssertBorder(combo);

        form.Backdrop = RibbonWindowBackdrop.None;
        Assert.False(RibbonDrawingHold.HasOpacity(edit.Handle));
        Assert.False(RibbonDrawingHold.HasOpacity(combo.Handle));
        Assert.Equal((editHandle, comboHandle), (edit.Handle, combo.Handle));

        void AssertBorder(Control control)
        {
            using var image = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
            Assert.Equal(theme.EditorBorder.ToArgb(), image.GetPixel(control.Width / 2, 0).ToArgb());
        }
    });

    [Fact]
    public void Themed_combo_direct_selection_paint_keeps_its_text_opaque() => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Size = new(500, 300), Backdrop = RibbonWindowBackdrop.Mica };
        using var combo = new MaterialComboProbe { DropDownStyle = ComboBoxStyle.DropDownList, Location = new(24, 70), Width = 160 };
        combo.Items.Add("Selected value");
        combo.SelectedIndex = 0;
        form.Controls.Add(combo);
        var theme = RibbonThemes.Office2024Flat;
        RibbonContentTheming.ApplyChrome(combo, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        form.Show();
        Assert.Equal(RibbonWindowBackdrop.Mica, form.EffectiveBackdrop);
        using var output = new Bitmap(1, 1);
        using var destination = Graphics.FromImage(output);
        using var buffer = new RibbonBackdropBuffer();
        buffer.Paint(destination, combo.Size, combo.Height, Color.Transparent, combo.PaintSelection, copyToDestination: false);
        Assert.True(CountOpaqueInk(buffer.Image, new(8, 2, 88, combo.Height - 4)) > 20);
        Assert.Equal(0, buffer.Image.GetPixel(0, 0).A);
    });

    private sealed class MaterialComboProbe : ComboBox
    {
        internal void PaintSelection(Graphics graphics) =>
            OnDrawItem(new(graphics, Font, new(2, 2, Width - 20, Height - 4), SelectedIndex, DrawItemState.ComboBoxEdit));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ribbon_text_is_opaque_over_material_with_or_without_caption_association(bool associate) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Size = new(500, 300), Backdrop = RibbonWindowBackdrop.Mica };
        using var ribbon = new MaterialPaintProbe { BuiltInTheme = RibbonBuiltInTheme.Office2024Flat };
        using var button = new Button { Text = "Save", Bounds = new(24, 190, 160, 44) };
        var tab = new RibbonTab { Text = "Home" };
        var group = new RibbonGroup { Text = "Data" };
        var command = new RibbonButtonItem { Text = "Save" };
        group.Items.Add(command);
        tab.Groups.Add(group);
        ribbon.Tabs.Add(tab);
        form.Controls.AddRange([ribbon, button]);
        if (associate) form.Ribbon = ribbon;
        RibbonContentTheming.ApplyChrome(button, new(ribbon.Theme, RibbonContentSurface.OptionsDialog, new(ribbon.Theme.Surface)));
        form.Show();
        Assert.Equal(RibbonWindowBackdrop.Mica, form.EffectiveBackdrop);

        using var output = new Bitmap(1, 1);
        using var destination = Graphics.FromImage(output);
        using var buffer = new RibbonBackdropBuffer();
        buffer.Paint(destination, ribbon.Size, ribbon.Height, Color.Transparent, ribbon.PaintTo, copyToDestination: false);
        var bounds = ribbon.Snapshot.Targets.Single(t => ReferenceEquals(t.Element, command)).VisibleBounds;
        Assert.True(CountOpaqueInk(buffer.Image, Rectangle.Inflate(bounds, -3, -3)) > 20, "The command label must survive the material alpha channel.");
    });

    private static int CountOpaqueInk(Bitmap image, Rectangle bounds)
    {
        int count = 0;
        for (int y = bounds.Top; y < bounds.Bottom; y++)
        for (int x = bounds.Left; x < bounds.Right; x++)
        {
            var pixel = image.GetPixel(x, y);
            if (pixel.A >= 200 && pixel.R < 110 && pixel.G < 110 && pixel.B < 110) count++;
        }
        return count;
    }

    private sealed class MaterialPaintProbe : RibbonControl
    {
        internal void PaintTo(Graphics graphics) => base.OnPaint(new(graphics, ClientRectangle));
    }

    [Fact]
    public void Opaque_material_surface_keeps_GDI_artwork_and_gallery_label_ink_opaque() => FoundationTests.Sta(() =>
    {
        using var output = new Bitmap(220, 90); using var graphics = Graphics.FromImage(output);
        using var buffer = new RibbonBackdropBuffer(); using var renderer = new RibbonRenderer();
        using var font = new Font("Segoe UI", 12); using var tile = new RibbonGalleryTile { Text = "Gallery label" };
        buffer.Paint(graphics, output.Size, 0, Color.White, canvas =>
        {
            TextRenderer.DrawText(canvas, "Aa", font, new Rectangle(10, 5, 80, 25), Color.Black, TextFormatFlags.NoPadding);
            renderer.DrawGalleryTile(new(canvas, new(0, 30, 210, 60), RibbonThemes.Office2024Light, font, 96), tile, false);
        }, opaque: true);
        int artworkInk = 0, labelInk = 0;
        for (int y = 0; y < output.Height; y++) for (int x = 0; x < output.Width; x++)
        {
            var pixel = buffer.Image.GetPixel(x, y); Assert.Equal(255, pixel.A);
            if (pixel.R < 100 && pixel.G < 100 && pixel.B < 100) { if (y < 30) artworkInk++; else labelInk++; }
        }
        Assert.True(artworkInk > 20); Assert.True(labelInk > 20);
    });
    [Theory] [InlineData(RibbonWindowBackdrop.None)] [InlineData(RibbonWindowBackdrop.Acrylic)]
    public void Caption_pointer_tracking_does_not_invalidate_document_or_repeat_unchanged_hover(RibbonWindowBackdrop backdrop) => FoundationTests.Sta(() =>
    {
        using var form = new CaptionProbe { Width = 900, Height = 550, Backdrop = backdrop }; using var ribbon = new RibbonControl();
        ribbon.Tabs.Add(new RibbonTab { Text = "Home" }); form.Controls.Add(ribbon); form.Ribbon = ribbon; form.Show(); Application.DoEvents();
        List<Rectangle> host = [], header = []; form.Invalidated += (_, e) => host.Add(e.InvalidRect); ribbon.Invalidated += (_, e) => header.Add(e.InvalidRect);
        form.CaptionMove(2); form.CaptionMove(2); Assert.Empty(host); Assert.Empty(header);
        form.CaptionMove(8); form.CaptionMove(8);
        Assert.Single(host); Assert.Single(header);
        Assert.All(host, bounds => Assert.True(bounds.Bottom <= form.CaptionHeight, "Caption hover invalidated the document area."));
        Assert.All(header, bounds => Assert.True(bounds.Bottom <= ribbon.WindowCaptionHeight, "Caption hover invalidated command/document geometry."));
    });
    private sealed class CaptionProbe : RibbonForm
    { internal void CaptionMove(int hit) { var message = Message.Create(Handle, 0xA0, hit, 0); WndProc(ref message); } }
    [Theory]
    [InlineData(0, true)] [InlineData(1, false)] [InlineData(2, false)] [InlineData(4, false)]
    [InlineData(8, false)] [InlineData(16, false)] [InlineData(32, false)] [InlineData(64, false)]
    public void Unsafe_backdrop_policy_uses_solid_fallback(int reason, bool expected) => Assert.Equal(expected,
        RibbonForm.CanUseBackdrop(reason != 1, reason == 2, reason != 4, reason != 8, reason == 16 ? .9 : 1, reason == 32 ? Color.Magenta : Color.Empty, reason == 64));

    [Fact]
    public void Preference_does_not_create_a_handle_and_effective_value_is_not_serialized() => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { Backdrop = RibbonWindowBackdrop.Mica };
        Assert.False(form.IsHandleCreated); Assert.Equal(RibbonWindowBackdrop.None, form.EffectiveBackdrop);
        Assert.Throws<ArgumentOutOfRangeException>(() => form.Backdrop = (RibbonWindowBackdrop)99);
        Assert.Equal(RibbonWindowBackdrop.None, ((DefaultValueAttribute)TypeDescriptor.GetProperties(form)[nameof(form.Backdrop)]!.Attributes[typeof(DefaultValueAttribute)]!).Value);
        Assert.Equal(DesignerSerializationVisibility.Hidden, ((DesignerSerializationVisibilityAttribute)TypeDescriptor.GetProperties(form)[nameof(form.EffectiveBackdrop)]!.Attributes[typeof(DesignerSerializationVisibilityAttribute)]!).Visibility);
    });

    [Fact]
    public void Material_header_has_transparent_background_and_upright_opaque_black_glyphs() => FoundationTests.Sta(() =>
    {
        using var output = new Bitmap(160, 110); using var graphics = Graphics.FromImage(output); using var buffer = new RibbonBackdropBuffer();
        using var font = new Font("Segoe UI", 24, FontStyle.Regular, GraphicsUnit.Pixel);
        buffer.Paint(graphics, output.Size, 70, Color.White, canvas => RibbonBackdropBuffer.DrawText(
            new(canvas, new(10, 6, 100, 50), RibbonThemes.Office2024Light, font, 96), "F", Color.Black, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine));
        Assert.Equal(0, buffer.Image.GetPixel(140, 5).A); Assert.Equal(Color.White.ToArgb(), buffer.Image.GetPixel(140, 90).ToArgb());
        var ink = new List<Point>();
        for (int y = 0; y < 60; y++) for (int x = 0; x < 100; x++) if (buffer.Image.GetPixel(x, y).A > 200) ink.Add(new(x, y));
        Assert.True(ink.Count > 30);
        int top = ink.Min(p => p.Y), bottom = ink.Max(p => p.Y), right = ink.Max(p => p.X);
        Assert.True(ink.Count(p => p.Y < top + 4 && p.X >= right - 4) > ink.Count(p => p.Y > bottom - 4 && p.X >= right - 4), "The top bar of F must remain at the top of the top-down DIB.");
        Assert.All(ink, p => Assert.Equal(0, buffer.Image.GetPixel(p.X, p.Y).R));
    });

    [Fact]
    public void Material_motion_keeps_native_header_live_and_does_not_layer_the_ribbon() => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Width = 900, Height = 550, Backdrop = RibbonWindowBackdrop.Mica };
        using var ribbon = new RibbonControl { AnimationLevel = RibbonAnimationLevel.Expressive };
        ribbon.Tabs.AddRange(new RibbonTab { Text = "Home" }, new RibbonTab { Text = "View" });
        form.Controls.Add(ribbon); form.Ribbon = ribbon; form.Show(); Application.DoEvents();
        Assert.Equal(RibbonWindowBackdrop.Mica, form.EffectiveBackdrop);
        var authored = ribbon.Theme; var bounds = ribbon.Snapshot.Targets.Select(t => t.Bounds).ToArray();
        foreach (var value in new[] { RibbonWindowBackdrop.Acrylic, RibbonWindowBackdrop.None, RibbonWindowBackdrop.Mica })
        {
            form.Backdrop = value; Application.DoEvents();
            Assert.Same(authored, ribbon.Theme); Assert.Equal(bounds, ribbon.Snapshot.Targets.Select(t => t.Bounds).ToArray());
            Assert.Equal(0, DwmGetWindowAttribute(form.Handle, 38, out int native, sizeof(int)));
            Assert.Equal(value == RibbonWindowBackdrop.Mica ? 2 : value == RibbonWindowBackdrop.Acrylic ? 3 : 1, native);
        }
        ribbon.Motion.SystemPolicyOverride = true;
        ribbon.SelectedTab = ribbon.Tabs[1]; Assert.True(ribbon.IsAnimating);
        Assert.False(RibbonDrawingHold.HasOpacity(ribbon.Handle));
        using (var frame = ribbon.Motion.CaptureFrame()) Assert.Equal(0, frame!.GetPixel(20, 10).A);
        ribbon.SettleMotion(); form.Backdrop = RibbonWindowBackdrop.None;
        ribbon.SelectedTab = ribbon.Tabs[0];
        Assert.True(ribbon.IsAnimating, ribbon.Motion.LastSkipReason);
        Assert.True(ribbon.Motion.KeepsBodyFrame);
        Assert.False(RibbonDrawingHold.HasOpacity(ribbon.Handle));
        ribbon.SettleMotion();
    });
    [Fact]
    public void Standalone_material_caption_preserves_application_client_paint() => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { Width = 500, Height = 300, Backdrop = RibbonWindowBackdrop.Mica };
        form.Paint += (_, e) => e.Graphics.FillRectangle(Brushes.Lime, 30, form.CaptionHeight + 20, 30, 30);
        form.Show(); Application.DoEvents(); using var image = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
        form.DrawToBitmap(image, form.ClientRectangle);
        Assert.Equal(Color.Lime.ToArgb(), image.GetPixel(40, form.CaptionHeight + 30).ToArgb());
    });

    [Fact]
    public void Full_window_material_exposes_ribbon_background_but_keeps_main_body_opaque() => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Width = 900, Height = 550, Backdrop = RibbonWindowBackdrop.Acrylic };
        using var ribbon = new RibbonControl(); ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        form.Controls.Add(ribbon); form.Ribbon = ribbon; form.Show(); Application.DoEvents();
        using var scene = new RibbonMotionScene(ribbon); var body = ribbon.Snapshot.BodyFrameBounds;
        Assert.Equal(Color.White.ToArgb(), scene.Image.GetPixel(body.Right - 30, body.Top + 30).ToArgb());
        Assert.True(scene.Image.GetPixel(1, body.Top + body.Height / 2).A < 100, "The surrounding ribbon background must expose the native material.");
        Assert.Equal(Color.White, ribbon.Theme.Background); Assert.Equal(Color.White, ribbon.Theme.Surface);
    });

    [Fact]
    public void Enabling_material_on_an_open_backstage_keeps_opaque_gdi_composition_owned_by_the_surface() => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Width = 900, Height = 550 }; using var ribbon = new RibbonControl { FileMenuMode = RibbonFileMenuMode.Backstage }; ribbon.FileMenu.Visible = true;
        var page = new Panel(); page.Controls.Add(new TextBox { Text = "Retained native page", Width = 300 });
        ribbon.Backstage.Visible = true; ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        form.Controls.Add(ribbon); form.Ribbon = ribbon; form.Show(); ribbon.IsBackstageOpen = true; Application.DoEvents();
        Assert.True(ribbon.IsBackstageOpen); var surface = ribbon.BackstageSurface!; nint child = page.Controls[0].Handle;
        form.Backdrop = RibbonWindowBackdrop.Mica; Application.DoEvents();
        Assert.Equal(RibbonWindowBackdrop.Mica, form.EffectiveBackdrop);
        Assert.False(RibbonDrawingHold.HasOpacity(surface.Handle));
        Assert.True(RibbonDrawingHold.HasOpacity(surface.PageArea.Handle));
        Assert.Equal(child, page.Controls[0].Handle);
        Assert.Equal("Retained native page", page.Controls[0].Text);
        ribbon.IsBackstageOpen = false; form.Backdrop = RibbonWindowBackdrop.None;
    });

    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint window, int attribute, out int value, int size);

    [Fact]
    public void Composition_restart_reapplies_native_setting_even_when_preference_is_unchanged() => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Width = 500, Height = 300, Backdrop = RibbonWindowBackdrop.Mica }; form.Show(); Application.DoEvents();
        int none = 1; Assert.Equal(0, DwmSetWindowAttribute(form.Handle, 38, ref none, sizeof(int)));
        SendMessage(form.Handle, 0x31E, 0, 0);
        Assert.Equal(0, DwmGetWindowAttribute(form.Handle, 38, out int applied, sizeof(int))); Assert.Equal(2, applied);
        Assert.Equal(RibbonWindowBackdrop.Mica, form.Backdrop); Assert.Equal(RibbonWindowBackdrop.Mica, form.EffectiveBackdrop);
    });

    [Fact]
    public void Taller_material_header_is_not_copied_into_the_body_during_density_motion() => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Width = 1000, Height = 600, Backdrop = RibbonWindowBackdrop.Mica };
        using var ribbon = new RibbonControl { Density = RibbonDensity.Touch };
        ribbon.Tabs.Add(new RibbonTab { Text = "Home" }); form.Controls.Add(ribbon); form.Ribbon = ribbon; form.Show(); Application.DoEvents();
        using var from = new RibbonMotionScene(ribbon); ribbon.Density = RibbonDensity.Compact; using var to = new RibbonMotionScene(ribbon);
        Assert.True(from.Header.Bottom > to.Header.Bottom);
        var bounds = Rectangle.Union(from.Bounds, to.Bounds);
        using var image = new Bitmap(bounds.Width, bounds.Height); using var graphics = Graphics.FromImage(image); using var alpha = new System.Drawing.Imaging.ImageAttributes();
        RibbonMotionScene.Render(graphics, bounds, ribbon, from, to, 0, alpha);
        for (int y = to.Header.Bottom + 1; y < from.Header.Bottom; y++)
        {
            var pixel = image.GetPixel(image.Width - 150, y);
            Assert.True(pixel.A < 100 || pixel.R > 80 && pixel.G > 80 && pixel.B > 80, $"Captured material header leaked opaque black into body row {y}: {pixel}.");
        }
    });
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
    [DllImport("user32.dll")] private static extern nint SendMessage(nint window, int message, nint wparam, nint lparam);

    [Theory]
    [InlineData(RibbonWindowBackdrop.Mica, RibbonDensity.Compact)] [InlineData(RibbonWindowBackdrop.Mica, RibbonDensity.Touch)]
    [InlineData(RibbonWindowBackdrop.Acrylic, RibbonDensity.Compact)] [InlineData(RibbonWindowBackdrop.Acrylic, RibbonDensity.Touch)]
    public void Material_width_changes_keep_group_motion_and_native_editor_identity(RibbonWindowBackdrop material, RibbonDensity density) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { Width = 1200, Height = 650, Backdrop = material };
        using var ribbon = new RibbonControl { Density = density, AnimationLevel = RibbonAnimationLevel.Expressive };
        var field = new RibbonComboBoxItem { Text = "Font", IsEditable = true, Value = "Retained" };
        var tab = new RibbonTab { Text = "Home" }; var fields = new RibbonGroup { Text = "Fields" }; fields.Items.AddRange(field, new RibbonButtonItem { Text = "Copy" });
        var other = new RibbonGroup { Text = "Other", CanResize = false }; other.Items.Add(new RibbonButtonItem { Text = "Another command" });
        tab.Groups.AddRange(fields, other); ribbon.Tabs.Add(tab); form.Controls.Add(ribbon); form.Ribbon = ribbon; form.Show(); Application.DoEvents();
        ribbon.Motion.SystemPolicyOverride = true; ribbon.GroupMotion.ActiveOwnerOverride = true; nint editor = ribbon.Editors.EditorFor(field)!.Handle;
        form.Width = 250; Assert.True(ribbon.GroupMotion.IsRunning, ribbon.GroupMotion.LastSkipReason); ribbon.GroupMotion.Settle();
        form.Width = 1200; Assert.True(ribbon.GroupMotion.IsRunning, ribbon.GroupMotion.LastSkipReason); ribbon.GroupMotion.Settle();
        Assert.Equal(editor, ribbon.Editors.EditorFor(field)!.Handle); Assert.Equal("Retained", field.Value);
    });
}
