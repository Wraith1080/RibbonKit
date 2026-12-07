using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class AeroFrameTests
{
    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, RibbonWindowBackdrop.None)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, RibbonWindowBackdrop.Acrylic)]
    public void Aero_resize_clips_native_children_to_the_frame_and_restores_their_shape(RibbonBuiltInTheme theme, RibbonWindowBackdrop backdrop) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000), ShowInTaskbar = false,
            ClientSize = new(640, 540), FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero, Backdrop = backdrop };
        using var ribbon = new RibbonControl { BuiltInTheme = theme };
        using var group = new GroupBox { Bounds = new(24, 210, 360, 230) };
        using var editor = new TextBox { Bounds = new(6, 85, 210, 24), Text = "Native child" };
        group.Controls.Add(editor);
        form.Controls.Add(group);
        form.Controls.Add(ribbon);
        form.Ribbon = ribbon;
        form.Show();
        Application.DoEvents();
        if (SystemInformation.HighContrast) return;
        Assert.Null(group.Region);
        Assert.Equal(Rectangle.Empty, RegionBounds(group));
        nint originalEditor = editor.Handle;

        form.ClientSize = new(220, 320);
        Assert.Equal(ClipInGroup(), RegionBounds(group));
        Assert.Equal(originalEditor, editor.Handle);
        Assert.Equal(new Rectangle(24, 210, 360, 230), group.Bounds);
        Assert.Null(group.Region);

        group.Left = -12;
        Assert.Equal(ClipInGroup(), RegionBounds(group));
        Assert.True(ClipInGroup().Left > 0);
        Assert.True(ClipInGroup().Right < group.Width);
        Assert.True(ClipInGroup().Bottom < group.Height);

        var shape = new Region(new Rectangle(22, 0, group.Width - 22, group.Height));
        shape.Exclude(new Rectangle(45, 20, 13, 40));
        group.Region = shape;
        using (var clipped = new WindowRegion(group.Handle))
        {
            Assert.Equal(22, clipped.Bounds.Left);
            Assert.False(clipped.Contains(50, 35));
            Assert.True(clipped.Contains(64, 35));
        }
        form.FrameAppearance = RibbonWindowFrameAppearance.Standard;
        Assert.Same(shape, group.Region);
        using (var restored = new WindowRegion(group.Handle))
        {
            Assert.Equal(new Rectangle(22, 0, group.Width - 22, group.Height), restored.Bounds);
            Assert.False(restored.Contains(50, 35));
        }
        form.FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero;
        Assert.True(RegionBounds(group).Height < group.Height);
        form.ClientSize = new(640, 540);
        group.Left = 24;
        Assert.Equal(new Rectangle(22, 0, group.Width - 22, group.Height), RegionBounds(group));
        form.ClientSize = new(220, 320);
        form.Controls.Remove(group);
        Assert.Equal(new Rectangle(22, 0, group.Width - 22, group.Height), RegionBounds(group));

        Rectangle ClipInGroup()
        {
            var box = Rectangle.Intersect(form.AeroContentBounds, group.Bounds);
            box.Offset(-group.Left, -group.Top);
            return box;
        }
    });

    [Theory]
    [InlineData(96, RibbonBuiltInTheme.Office2010Blue)]
    [InlineData(120, RibbonBuiltInTheme.Office2010Blue)]
    [InlineData(144, RibbonBuiltInTheme.Office2010Blue)]
    [InlineData(192, RibbonBuiltInTheme.Office2010Blue)]
    [InlineData(96, RibbonBuiltInTheme.Office2007Blue)]
    [InlineData(120, RibbonBuiltInTheme.Office2007Blue)]
    [InlineData(144, RibbonBuiltInTheme.Office2007Blue)]
    [InlineData(192, RibbonBuiltInTheme.Office2007Blue)]
    public void Split_frame_paint_matches_one_gradient_at_each_dpi(int dpi, RibbonBuiltInTheme theme) => FoundationTests.Sta(() =>
    {
        int Scale(int value) => RibbonLayoutEngine.Scale(value, dpi);
        foreach (bool dark in new[] { false, true })
        {
            using var form = new RibbonForm();
            using var ribbon = new RibbonControl { BuiltInTheme = theme, DarkMode = dark };
            form.Controls.Add(ribbon);
            form.Ribbon = ribbon;
            SendMessage(form.Handle, 0x86, 1, 0);
            var frame = ribbon.Theme.AeroFrameAppearance!;
            var band = new Rectangle(0, 0, Scale(320), Scale(36) + (frame.SeparateTabBand ? 0 : Scale(ribbon.Theme.TabHeight)));
            using var whole = new Bitmap(band.Width, band.Height);
            using var parts = new Bitmap(band.Width, band.Height);
            using var wholeGraphics = Graphics.FromImage(whole);
            using var partGraphics = Graphics.FromImage(parts);
            var context = new RibbonPaintContext(wholeGraphics, band, ribbon.Theme, ribbon.Font, dpi);
            form.PaintAeroFrameBand(context, band, frame);
            int join = frame.SeparateTabBand ? band.Height / 2 : Scale(36);
            form.PaintAeroFrameBand(context with { Graphics = partGraphics, Bounds = band with { Height = join } }, band, frame);
            form.PaintAeroFrameBand(context with { Graphics = partGraphics, Bounds = Rectangle.FromLTRB(0, join, band.Right, band.Bottom) }, band, frame);
            for (int y = 0; y < band.Height; y++)
                Assert.Equal(whole.GetPixel(band.Width / 2, y), parts.GetPixel(band.Width / 2, y));
        }
    });

    [Fact]
    public void Frame_preferences_reset_and_invalid_palettes_are_atomic() => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm();
        using var ribbon = new RibbonControl { BuiltInTheme = RibbonBuiltInTheme.Office2010Blue };
        form.Controls.Add(ribbon);
        form.Ribbon = ribbon;
        var properties = TypeDescriptor.GetProperties(form);
        var appearance = properties[nameof(form.FrameAppearance)]!;
        var tint = properties[nameof(form.AeroFrameTint)]!;
        var intensity = properties[nameof(form.AeroFrameTintIntensity)]!;
        Assert.False(appearance.ShouldSerializeValue(form));
        Assert.False(tint.ShouldSerializeValue(form));
        Assert.False(intensity.ShouldSerializeValue(form));
        int events = 0;
        form.FrameAppearanceChanged += (_, _) => events++;
        form.FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero;
        form.AeroFrameTint = Color.MediumPurple;
        form.AeroFrameTintIntensity = .45f;
        Assert.True(appearance.ShouldSerializeValue(form));
        Assert.True(tint.ShouldSerializeValue(form));
        Assert.True(intensity.ShouldSerializeValue(form));

        Assert.Throws<ArgumentOutOfRangeException>(() => form.FrameAppearance = (RibbonWindowFrameAppearance)10);
        Assert.Throws<ArgumentOutOfRangeException>(() => form.AeroFrameTintIntensity = float.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => form.AeroFrameTintIntensity = 1.1f);
        Assert.Throws<ArgumentException>(() => form.AeroFrameTint = Color.Transparent);
        Assert.Equal(.45f, form.AeroFrameTintIntensity);
        Assert.Equal(Color.MediumPurple, form.AeroFrameTint);
        var accepted = ribbon.Theme;
        Assert.Throws<ArgumentException>(() => ribbon.Theme = accepted with
            { AeroFrameAppearance = accepted.AeroFrameAppearance! with { ActiveBackground = new(Color.Transparent) } });
        Assert.Same(accepted, ribbon.Theme);

        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        Assert.Equal(RibbonWindowFrameAppearance.Standard, form.EffectiveFrameAppearance);
        Assert.Equal(RibbonWindowFrameAppearance.Office2010Aero, form.FrameAppearance);
        appearance.ResetValue(form);
        tint.ResetValue(form);
        intensity.ResetValue(form);
        Assert.Equal(RibbonWindowFrameAppearance.Standard, form.FrameAppearance);
        Assert.Equal(Color.Empty, form.AeroFrameTint);
        Assert.Equal(.16f, form.AeroFrameTintIntensity);
        Assert.Equal(2, events);
    });

    [Fact]
    public void A_custom_theme_can_supply_a_different_frame_width_without_requiring_the_2010_backstage() => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { Bounds = new(-16000, -16000, 900, 640), FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero };
        using var ribbon = new RibbonControl { AnimationLevel = RibbonAnimationLevel.None };
        ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        form.Controls.Add(ribbon);
        form.Ribbon = ribbon;
        form.Show();
        if (SystemInformation.HighContrast) return;
        Assert.Equal(form.ClientRectangle, form.DisplayRectangle);

        var palette = new RibbonAeroFrameAppearanceSettings { RestoredFrameThickness = 10, TintColor = Color.Teal };
        var custom = RibbonThemes.Office2019Light with { AeroFrameAppearance = palette };
        ribbon.Theme = custom;
        Assert.Equal(RibbonLayoutEngine.Scale(10, form.DeviceDpi), ribbon.Left);
        Assert.Equal(ribbon.Left, form.ClientSize.Height - form.DisplayRectangle.Bottom);
        Assert.Equal(RibbonBackstageStyle.Classic, ribbon.Theme.BackstageStyle);
        Assert.Throws<ArgumentOutOfRangeException>(() => ribbon.Theme = custom with { AeroFrameAppearance = palette with { RestoredFrameThickness = 65 } });
        Assert.Same(custom, ribbon.Theme);

        ribbon.Theme = custom with { AeroFrameAppearance = palette with { RestoredFrameThickness = 0 } };
        Assert.Equal(form.ClientRectangle, form.DisplayRectangle);
        Assert.Equal(RibbonWindowFrameAppearance.Office2010Aero, form.EffectiveFrameAppearance);
        ribbon.Theme = RibbonThemes.Office2019Light;
        Assert.Equal(RibbonWindowFrameAppearance.Standard, form.EffectiveFrameAppearance);
        Assert.Equal(RibbonWindowFrameAppearance.Office2010Aero, form.FrameAppearance);
    });

    [Theory]
    [InlineData(RibbonDensity.Compact, RibbonQuickAccessPosition.TitleBar)]
    [InlineData(RibbonDensity.Touch, RibbonQuickAccessPosition.TabRow)]
    [InlineData(RibbonDensity.Compact, RibbonQuickAccessPosition.BelowRibbon)]
    public void Opaque_frame_is_one_band_and_retains_window_and_backstage_owners(RibbonDensity density, RibbonQuickAccessPosition qat) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { Bounds = new(-16000, -16000, 920, 680) };
        using var ribbon = new RibbonControl { BuiltInTheme = RibbonBuiltInTheme.Office2010Blue,
            Density = density, QuickAccessPosition = qat, FileMenuMode = RibbonFileMenuMode.Backstage };
        using var notes = new TextBox { Text = "Retained", Dock = DockStyle.Top };
        var page = new RibbonBackstagePageItem { Text = "Info", Content = notes };
        using var document = new RibbonBackdropPanel { Dock = DockStyle.Fill, BackColor = Color.White };
        ribbon.FileMenu.Visible = true;
        ribbon.Backstage.Items.Add(page);
        ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        ribbon.QuickAccessItems.Add(new RibbonButtonItem { Text = "Save" });
        form.Controls.Add(document);
        form.Controls.Add(ribbon);
        form.Ribbon = ribbon;
        form.Show(); Application.DoEvents();
        nint hwnd = form.Handle, ribbonHandle = ribbon.Handle;
        var before = form.Caption;
        int maxHit = form.CaptionHitTest(Center(before.Targets.Single(target => target.Hit == 9).Bounds));
        SendMessage(hwnd, 0x86, 1, 0); // WM_NCACTIVATE
        using var standard = Paint(ribbon);
        form.FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero;
        if (SystemInformation.HighContrast) { Assert.Null(form.AeroFrameSettings); return; }
        using var aero = Paint(ribbon);
        int x = aero.Width / 2, join = ribbon.WindowCaptionHeight;
        Color above = aero.GetPixel(x, join - 1), below = aero.GetPixel(x, join);
        Assert.True(Difference(above, below) <= 4, $"Frame joined with a seam at y={join}: {above} / {below}.");
        Assert.NotEqual(aero.GetPixel(x, 5), aero.GetPixel(x, ribbon.BackdropHeaderHeight - 2));
        Assert.Equal(255, above.A);
        for (int y = 5; y < ribbon.BackdropHeaderHeight - 2; y++)
            Assert.True(Difference(standard.GetPixel(x, y), aero.GetPixel(x, y)) <= 12);
        Assert.Equal(standard.GetPixel(x, aero.Height - 2), aero.GetPixel(x, aero.Height - 2));
        int inset = RibbonLayoutEngine.Scale(6, form.DeviceDpi);
        var content = new Rectangle(inset, 0, form.ClientSize.Width - 2 * inset, form.ClientSize.Height - inset);
        Assert.Equal(content, form.DisplayRectangle);
        Assert.Equal(content.Left, ribbon.Left);
        Assert.Equal(content.Right, ribbon.Right);
        Assert.Equal(Rectangle.FromLTRB(content.Left, ribbon.Bottom, content.Right, content.Bottom), document.Bounds);
        Assert.Equal(before.Buttons with { X = before.Buttons.X - 2 * inset }, form.Caption.Buttons);
        Assert.Equal(9, maxHit);
        var maxPoint = Center(form.Caption.Targets.Single(target => target.Hit == 9).Bounds);
        maxPoint.Offset(inset, 0);
        Assert.Equal(maxHit, form.CaptionHitTest(maxPoint));
        if (qat == RibbonQuickAccessPosition.TitleBar)
        {
            var quickAccess = Center(ribbon.Snapshot.QuickAccessBounds);
            quickAccess.Offset(inset, 0);
            Assert.Equal(1, form.CaptionHitTest(quickAccess));
        }
        Assert.Equal(10, form.CaptionHitTest(new(1, form.ClientSize.Height / 2)));
        Assert.Equal(11, form.CaptionHitTest(new(form.ClientSize.Width - 2, form.ClientSize.Height / 2)));
        Assert.Equal(15, form.CaptionHitTest(new(form.ClientSize.Width / 2, form.ClientSize.Height - 2)));

        form.AeroFrameTint = Color.Purple;
        form.AeroFrameTintIntensity = 1;
        using var tinted = Paint(ribbon);
        using var activeFrame = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
        RibbonMotionScene.PrintClient(form, activeFrame);
        SendMessage(hwnd, 0x86, 0, 0);
        using var inactive = Paint(ribbon);
        using var inactiveFrame = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
        RibbonMotionScene.PrintClient(form, inactiveFrame);
        for (int y = 0; y < ribbon.BackdropHeaderHeight - 1; y++)
        {
            Assert.Equal(inactive.GetPixel(x, y), aero.GetPixel(x, y));
            Assert.Equal(inactive.GetPixel(x, y), tinted.GetPixel(x, y));
        }
        int midY = form.ClientSize.Height / 2;
        int bottomY = form.ClientSize.Height - 1 - inset / 2;
        var edge = ribbon.Theme.AeroFrameAppearance!.InactiveBackground.End.ToArgb();
        foreach (var point in new Point[] { new(inset / 2, midY), new(form.ClientSize.Width - 1 - inset / 2, midY), new(form.ClientSize.Width / 2, bottomY) })
        {
            Assert.Equal(edge, activeFrame.GetPixel(point.X, point.Y).ToArgb());
            Assert.Equal(activeFrame.GetPixel(point.X, point.Y), inactiveFrame.GetPixel(point.X, point.Y));
        }
        SendMessage(hwnd, 0x86, 1, 0);

        ribbon.IsBackstageOpen = true;
        var surface = ribbon.BackstageSurface!;
        Assert.Equal(Rectangle.FromLTRB(content.Left, ribbon.BackdropHeaderHeight, content.Right, content.Bottom), surface.Bounds);
        var origin = surface.Location;
        surface.MoveForMotion(new(origin.X - 12, origin.Y));
        Assert.False(surface.Region!.IsVisible(11, 0));
        Assert.True(surface.Region.IsVisible(12, 0));
        surface.MoveForMotion(origin, clipFrame: false);
        Assert.Null(surface.Region);
        nint editorHandle = notes.Handle;
        var editorParent = notes.Parent;
        ribbon.IsBackstageOpen = false;
        form.FrameAppearance = RibbonWindowFrameAppearance.Standard;
        Assert.Equal(0, ribbon.Left);
        Assert.Equal(form.ClientSize.Height, document.Bottom);
        using var reset = Paint(ribbon);
        Assert.Equal(standard.GetPixel(x, join - 1), reset.GetPixel(x, join - 1));
        Assert.Equal(standard.GetPixel(x, join), reset.GetPixel(x, join));
        Assert.Equal(hwnd, form.Handle);
        Assert.Equal(ribbonHandle, ribbon.Handle);
        Assert.Equal(editorHandle, notes.Handle);
        Assert.Same(editorParent, notes.Parent);
        Assert.Equal("Retained", notes.Text);
    });

    [Theory]
    [InlineData(false, RibbonDensity.Compact, false)]
    [InlineData(true, RibbonDensity.Compact, false)]
    [InlineData(true, RibbonDensity.Compact, true)]
    [InlineData(true, RibbonDensity.Touch, true)]
    public void Office_2007_solid_frame_continues_the_title_fill_and_uses_the_backstage_outline(bool colorTitleBar, RibbonDensity density, bool documentContext) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { Bounds = new(-16000, -16000, 900, 640),
            FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero };
        using var ribbon = new RibbonControl { BuiltInTheme = RibbonBuiltInTheme.Office2007Blue,
            Density = density, AnimationLevel = RibbonAnimationLevel.None, FileMenuMode = RibbonFileMenuMode.Backstage };
        ribbon.FileMenu.Visible = true;
        if (documentContext) ribbon.Backstage.DocumentName = "Untitled document";
        using var page = new Panel();
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        form.Controls.Add(ribbon); form.Ribbon = ribbon;
        form.Show(); Application.DoEvents();
        if (SystemInformation.HighContrast) { Assert.Null(form.AeroFrameSettings); return; }
        // A layered window is ineligible for material, but can still use the Aero palette.
        form.Opacity = .95;
        form.Backdrop = RibbonWindowBackdrop.Acrylic;
        Assert.Equal(RibbonWindowBackdrop.None, form.EffectiveBackdrop);
        Assert.Equal(RibbonWindowBackdrop.Acrylic, form.Backdrop);
        form.AeroFrameTint = Color.Purple;
        form.AeroFrameTintIntensity = 1;
        var neutral = ribbon.Theme.BackstageAppearance!.Workspace!.BorderColor;
        Assert.Equal(Color.FromArgb(0x8D, 0xB2, 0xE3), neutral);
        var accent = Color.SeaGreen;
        var identity = ribbon.Theme.IdentityAccent!;
        ribbon.Theme = ribbon.Theme with { Accent = accent };
        var plainTitleFill = ribbon.Theme.TitleBarBackgroundFill!.Value;
        var border = neutral;
        if (colorTitleBar)
        {
            ribbon.Theme = ribbon.Theme with { TitleBarBackgroundFill = identity.CreateCaptionFill(accent) };
            border = identity.AdaptFill(new(neutral), accent, identity.CaptionStrength).Start;
            Assert.NotEqual(neutral, border);
        }
        var titleFill = ribbon.Theme.TitleBarBackgroundFill!.Value;
        Assert.Equal(colorTitleBar, ribbon.TryGetBackstageHeaderJoin(false, out var joined, out var canvas));
        var frameFill = colorTitleBar ? joined : titleFill;
        foreach (int active in new[] { 1, 0 })
        {
            SendMessage(form.Handle, 0x86, active, 0);
            VerifyPaint(frameFill, border, canvas.Height);
        }

        ribbon.IsBackstageOpen = true;
        Assert.True(ribbon.IsBackstageOpen);
        var backstage = ribbon.BackstageSurface!;
        Assert.Equal(ribbon.WindowCaptionHeight, backstage.Top);
        if (colorTitleBar)
        {
            Assert.Equal(ribbon.WindowCaptionHeight + backstage.HeaderBounds.Height, canvas.Height);
            using var image = new Bitmap(backstage.Width, backstage.Height);
            backstage.DrawToBitmap(image, new(Point.Empty, image.Size));
            int x = image.Width / 2;
            int last = backstage.HeaderBounds.Height - 1;
            foreach (int y in new[] { 0, last / 2, last })
            {
                var expected = RibbonFillColors.At(joined, (ribbon.WindowCaptionHeight + y) / (double)(canvas.Height - 1));
                Assert.Equal(expected.ToArgb(), image.GetPixel(x, y).ToArgb());
            }
            foreach (int borderX in new[] { 0, x, image.Width - 1 })
                Assert.Equal(border.ToArgb(), image.GetPixel(borderX, backstage.HeaderBounds.Bottom).ToArgb());
        }
        VerifyPaint(frameFill, border, canvas.Height);
        // Travel only moves the pane horizontally. The separator stays in the
        // stationary caption above both the settled and travelling HWND.
        var origin = backstage.Location;
        backstage.MoveForMotion(new(origin.X - 12, origin.Y));
        Assert.Equal(ribbon.WindowCaptionHeight, backstage.Top);
        VerifyPaint(frameFill, border, canvas.Height);
        backstage.MoveForMotion(origin, clipFrame: false);
        ribbon.IsBackstageOpen = false;
        VerifyPaint(frameFill, border, canvas.Height);
        form.TitleBarColor = Color.DarkSlateBlue;
        VerifyPaint(new(Color.DarkSlateBlue), identity.AdaptFill(new(neutral), Color.DarkSlateBlue).Start);
        form.TitleBarColor = Color.Empty;
        ribbon.Theme = ribbon.Theme with { TitleBarBackgroundFill = plainTitleFill };
        VerifyPaint(plainTitleFill, neutral);

        void VerifyPaint(RibbonFill fill, Color borderColor, int gradientHeight = 0)
        {
            using var image = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
            RibbonMotionScene.PrintClient(form, image);
            using var header = Paint(ribbon);
            int right = image.Width - 1, bottom = image.Height - 1;
            int x = header.Width / 2, y = ribbon.WindowCaptionHeight;
            int bandHeight = gradientHeight > 0 ? gradientHeight : y;
            Color FrameColorAt(int row) => RibbonFillColors.At(fill, Math.Min(1, row / (double)(bandHeight - 1)));
            bool joinedBackstage = gradientHeight > 0 && ribbon.IsBackstageOpen;
            int separatorY = joinedBackstage ? gradientHeight : y - 1;
            Assert.Equal(fill.Start.ToArgb(), image.GetPixel(0, 0).ToArgb());
            Assert.Equal(fill.Start.ToArgb(), image.GetPixel(right, 0).ToArgb());
            Assert.Equal(fill.Start.ToArgb(), header.GetPixel(x, 0).ToArgb());
            Assert.Equal((joinedBackstage ? FrameColorAt(y - 1) : borderColor).ToArgb(), header.GetPixel(x, y - 1).ToArgb());
            Assert.Equal(header.GetPixel(x, y - 2).ToArgb(), image.GetPixel(0, y - 2).ToArgb());
            Assert.Equal(header.GetPixel(x, y / 2).ToArgb(), image.GetPixel(0, y / 2).ToArgb());
            Assert.Equal(ribbon.Theme.Background.ToArgb(), header.GetPixel(x, y).ToArgb());
            int sample = y + 5;
            var sideColor = FrameColorAt(sample).ToArgb();
            Assert.Equal(sideColor, image.GetPixel(0, sample).ToArgb());
            Assert.Equal(sideColor, image.GetPixel(right, sample).ToArgb());
            Assert.Equal(fill.End.ToArgb(), image.GetPixel(0, bottom / 2).ToArgb());
            Assert.Equal(fill.End.ToArgb(), image.GetPixel(right, bottom / 2).ToArgb());
            Assert.Equal(fill.End.ToArgb(), image.GetPixel(0, bottom).ToArgb());
            Assert.Equal(fill.End.ToArgb(), image.GetPixel(right, bottom).ToArgb());
            Assert.Equal(fill.End.ToArgb(), image.GetPixel(right / 2, bottom).ToArgb());
            var content = form.AeroContentBounds;
            Assert.Equal(FrameColorAt(separatorY - 1).ToArgb(), image.GetPixel(content.Left - 1, separatorY - 1).ToArgb());
            Assert.Equal(FrameColorAt(separatorY - 1).ToArgb(), image.GetPixel(content.Right, separatorY - 1).ToArgb());
            Assert.Equal(borderColor.ToArgb(), image.GetPixel(content.Left - 1, separatorY).ToArgb());
            Assert.Equal(borderColor.ToArgb(), image.GetPixel(content.Right, separatorY).ToArgb());
            Assert.Equal(borderColor.ToArgb(), image.GetPixel(content.Left - 1, content.Bottom).ToArgb());
            Assert.Equal(borderColor.ToArgb(), image.GetPixel(content.Right, content.Bottom).ToArgb());
            Assert.Equal(borderColor.ToArgb(), image.GetPixel(right / 2, content.Bottom).ToArgb());
        }
    });

    [Theory]
    [InlineData(RibbonWindowBackdrop.Mica)]
    [InlineData(RibbonWindowBackdrop.Acrylic)]
    public void Active_material_follows_the_effective_palette_in_place(RibbonWindowBackdrop backdrop) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { Bounds = new(-16000, -16000, 900, 680), Backdrop = backdrop };
        using var ribbon = new RibbonControl { BuiltInTheme = RibbonBuiltInTheme.Office2024Light, DarkMode = true, FileMenuMode = RibbonFileMenuMode.Backstage };
        using var page = new TextBox { Text = "Retained page" };
        ribbon.FileMenu.Visible = true;
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        form.Controls.Add(ribbon); form.Ribbon = ribbon;
        form.Show(); Application.DoEvents();
        Assert.Equal(backdrop, form.EffectiveBackdrop);
        nint host = form.Handle;
        AssertBackdropDark(1);
        ribbon.IsBackstageOpen = true;
        nint editor = page.Handle;
        ribbon.DarkMode = false;
        AssertBackdropDark(0);
        ribbon.DarkMode = true;
        AssertBackdropDark(1);
        Assert.True(ribbon.IsBackstageOpen);
        Assert.Equal(host, form.Handle);
        Assert.Equal(editor, page.Handle);
        Assert.Equal(backdrop, form.EffectiveBackdrop);
        form.Backdrop = RibbonWindowBackdrop.None;
        AssertBackdropDark(0);

        void AssertBackdropDark(int expected)
        {
            const int useImmersiveDarkMode = 20;
            Assert.Equal(0, DwmGetWindowAttribute(host, useImmersiveDarkMode, out int actual, sizeof(int)));
            Assert.Equal(expected, actual);
        }
    });

    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint window, int attribute, out int value, int size);

    [Theory]
    [InlineData(RibbonWindowBackdrop.Acrylic, RibbonBuiltInTheme.Office2010Blue)]
    [InlineData(RibbonWindowBackdrop.Mica, RibbonBuiltInTheme.Office2010Blue)]
    [InlineData(RibbonWindowBackdrop.Acrylic, RibbonBuiltInTheme.Office2007Blue)]
    [InlineData(RibbonWindowBackdrop.Mica, RibbonBuiltInTheme.Office2007Blue)]
    public void Material_replaces_one_active_band_and_leaves_body_opaque(RibbonWindowBackdrop backdrop, RibbonBuiltInTheme theme) => FoundationTests.Sta(() =>
    {
        using var form = new FramePaintForm { Bounds = new(-16000, -16000, 900, 680), Backdrop = backdrop,
            FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero, AeroFrameTintIntensity = .25f };
        using var ribbon = new RibbonControl { BuiltInTheme = theme };
        bool separate = theme == RibbonBuiltInTheme.Office2007Blue;
        var tab = new RibbonTab { Text = "Home" };
        tab.Groups.Add(new RibbonGroup { Text = "Commands" });
        ribbon.Tabs.Add(tab);
        form.Controls.Add(ribbon); form.Ribbon = ribbon;
        form.Show(); Application.DoEvents();
        SendMessage(form.Handle, 0x86, 1, 0);
        if (form.EffectiveBackdrop == RibbonWindowBackdrop.None)
        {
            using var opaque = Paint(ribbon);
            Assert.Equal(backdrop, form.Backdrop);
            Assert.Equal(255, opaque.GetPixel(opaque.Width / 2, ribbon.WindowCaptionHeight).A);
            return;
        }
        using var material = new Bitmap(ribbon.Width, ribbon.Height, PixelFormat.Format32bppPArgb);
        ribbon.Refresh();
        ribbon.CopyBackdropSnapshot(material);
        int x = material.Width / 2, seam = ribbon.WindowCaptionHeight - 1, y = separate ? seam - 1 : seam;
        Assert.InRange(material.GetPixel(x, y).A, 63, 65);
        if (separate)
        {
            Assert.Equal(Color.White.ToArgb(), material.GetPixel(x, seam).ToArgb());
            Assert.Equal(ribbon.Theme.Background.ToArgb(), material.GetPixel(x, seam + 1).ToArgb());
            VerifyMaterialBorder(frameAlpha: 64);
        }
        else Assert.Equal(material.GetPixel(x, y), material.GetPixel(x, seam + 1));
        Assert.Equal(255, material.GetPixel(x, material.Height - 2).A);
        form.AeroFrameTintIntensity = 1;
        ribbon.Refresh(); ribbon.CopyBackdropSnapshot(material);
        Assert.Equal(ribbon.Theme.AeroFrameAppearance!.TintColor.ToArgb(), material.GetPixel(x, y).ToArgb());
        form.TitleBarColor = Color.Teal;
        ribbon.Refresh(); ribbon.CopyBackdropSnapshot(material);
        Assert.Equal(Color.Teal.ToArgb(), material.GetPixel(x, y).ToArgb());
        form.AeroFrameTint = Color.Purple;
        form.AeroFrameTintIntensity = .25f;
        ribbon.Refresh(); ribbon.CopyBackdropSnapshot(material);
        Assert.InRange(material.GetPixel(x, y).A, 63, 65);
        Assert.True(Difference(Color.Purple, material.GetPixel(x, y)) <= 2);
        TypeDescriptor.GetProperties(form)[nameof(form.AeroFrameTint)]!.ResetValue(form);
        form.TitleBarColor = Color.Empty;
        TypeDescriptor.GetProperties(form)[nameof(form.AeroFrameTintIntensity)]!.ResetValue(form);
        ribbon.Refresh(); ribbon.CopyBackdropSnapshot(material);
        Assert.InRange(material.GetPixel(x, y).A, 40, 42);
        SendMessage(form.Handle, 0x86, 0, 0);
        ribbon.Refresh(); ribbon.CopyBackdropSnapshot(material);
        var inactive = material.GetPixel(x, y);
        Assert.Equal(255, inactive.A);
        if (separate)
            Assert.Equal(ribbon.Theme.AeroFrameAppearance!.InactiveBackground.Start.ToArgb(), inactive.ToArgb());
        Assert.Equal(backdrop, form.EffectiveBackdrop);
        if (separate)
        {
            ribbon.AnimationLevel = RibbonAnimationLevel.None;
            ribbon.FileMenu.Visible = true;
            ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
            using var page = new Panel();
            ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
            ribbon.IsBackstageOpen = true;
            Assert.True(ribbon.IsBackstageOpen);
            Assert.Equal(seam + 1, ribbon.BackstageSurface!.Top);
            VerifyMaterialBorder(frameAlpha: 255);
            ribbon.IsBackstageOpen = false;
            VerifyMaterialBorder(frameAlpha: 255);
        }
        form.Backdrop = RibbonWindowBackdrop.None;
        SendMessage(form.Handle, 0x86, 1, 0);
        using (var solid = Paint(ribbon))
        {
            if (separate) Assert.Equal(ribbon.Theme.BackstageAppearance!.Workspace!.BorderColor.ToArgb(), solid.GetPixel(x, seam).ToArgb());
            else Assert.Equal(inactive.ToArgb(), solid.GetPixel(x, y).ToArgb());
        }
        form.Backdrop = backdrop;
        form.FrameAppearance = RibbonWindowFrameAppearance.Standard;
        Assert.Equal(backdrop, form.Backdrop);
        Assert.Equal(backdrop, form.EffectiveBackdrop);

        void VerifyMaterialBorder(int frameAlpha)
        {
            ribbon.Refresh(); ribbon.CopyBackdropSnapshot(material);
            Assert.Equal(Color.White.ToArgb(), material.GetPixel(x, seam).ToArgb());
            // WM_PRINT into a GDI+ bitmap flattens the window's alpha. Read
            // the same background paint into a DIB before that conversion.
            using var buffer = new RibbonBackdropBuffer();
            using var destination = Graphics.FromHwnd(form.Handle);
            buffer.Paint(destination, form.ClientSize, form.ClientSize.Height, Color.Transparent,
                form.PaintFrameBackground, copyToDestination: false);
            var frame = buffer.Image;
            var content = form.AeroContentBounds;
            int left = content.Left - 1, right = content.Right, bottom = content.Bottom;
            Assert.True(left >= 0 && right < frame.Width && bottom < frame.Height);
            foreach (var point in new Point[]
            {
                new(left, seam), new(right, seam), new(left, bottom / 2), new(right, bottom / 2),
                new(left, bottom), new(right, bottom), new(content.Width / 2, bottom)
            })
                Assert.Equal(Color.White.ToArgb(), frame.GetPixel(point.X, point.Y).ToArgb());
            Assert.NotEqual(Color.White.ToArgb(), frame.GetPixel(left, seam - 1).ToArgb());
            Assert.NotEqual(Color.White.ToArgb(), frame.GetPixel(right, seam - 1).ToArgb());
            Assert.Equal(frameAlpha, frame.GetPixel(0, seam).A);
            Assert.Equal(frameAlpha, frame.GetPixel(frame.Width - 1, seam).A);
            Assert.Equal(frameAlpha, frame.GetPixel(content.Width / 2, frame.Height - 1).A);
        }
    });

    private sealed class FramePaintForm : RibbonForm
    {
        internal void PaintFrameBackground(Graphics graphics) => OnPaintBackground(new(graphics, ClientRectangle));
    }

    private static Bitmap Paint(RibbonControl ribbon)
    {
        var image = new Bitmap(ribbon.Width, ribbon.Height);
        ribbon.DrawToBitmap(image, ribbon.ClientRectangle);
        return image;
    }

    private static Point Center(Rectangle bounds) => new(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
    private static int Difference(Color a, Color b) => Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));

    private static Rectangle RegionBounds(Control control)
    {
        using var region = new WindowRegion(control.Handle);
        return region.Bounds;
    }

    private sealed class WindowRegion : IDisposable
    {
        private readonly nint _region = CreateRectRgn(0, 0, 0, 0);
        internal Rectangle Bounds { get; }
        internal WindowRegion(nint window)
        {
            if (GetWindowRgn(window, _region) == 0) return;
            GetRgnBox(_region, out var bounds);
            Bounds = Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
        }
        internal bool Contains(int x, int y) => PtInRegion(_region, x, y);
        public void Dispose() => DeleteObject(_region);
    }

    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { internal int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] private static extern int GetWindowRgn(nint window, nint region);
    [DllImport("gdi32.dll")] private static extern nint CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("gdi32.dll")] private static extern int GetRgnBox(nint region, out NativeRect bounds);
    [DllImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool PtInRegion(nint region, int x, int y);
    [DllImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool DeleteObject(nint region);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nint parameter, nint flags);
}
