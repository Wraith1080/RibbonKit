using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class LunaBlueWindowTests
{
    private sealed class Window : RibbonForm
    {
        internal RibbonControl Bar { get; } = new()
        {
            BuiltInTheme = RibbonBuiltInTheme.WindowsXpLunaBlue, AnimationLevel = RibbonAnimationLevel.None,
            QuickAccessVisible = true, QuickAccessPosition = RibbonQuickAccessPosition.TitleBar
        };
        internal Panel Document { get; } = new() { Dock = DockStyle.Fill, BackColor = Color.White };
        internal Window()
        {
            Text = "Quarterly report";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new(-16000, -16000);
            ClientSize = new(720, 280);
            Bar.FileMenu.Visible = true;
            var tab = new RibbonTab { Text = "Home" };
            var group = new RibbonGroup { Text = "Document" };
            group.Items.AddRange(new RibbonButtonItem { Text = "Open", Icon = RibbonStockIcons.Create("open") },
                new RibbonButtonItem { Text = "Copy", Icon = RibbonStockIcons.Create("copy") });
            tab.Groups.Add(group);
            Bar.Tabs.AddRange(tab, new RibbonTab { Text = "Insert" }, new RibbonTab { Text = "View" });
            Bar.QuickAccessItems.Add(new RibbonButtonItem { Text = "Save", Icon = RibbonStockIcons.Create("save") });
            Controls.Add(Document);
            Controls.Add(Bar);
            Ribbon = Bar;
        }

        internal void ActivateCaption(bool active)
        {
            var message = Message.Create(Handle, 0x86, active ? 1 : 0, 0);
            WndProc(ref message);
        }

        internal Rectangle Outer(Rectangle bounds) => bounds with { X = bounds.X + Bar.Left, Y = bounds.Y + Bar.Top };
        internal Rectangle Face(int hit) =>
            Outer(LunaCaption!.Value.Face(Caption.Targets.Single(t => t.Hit == hit).Bounds, hit == 20, CaptionIsRtl));

        internal Bitmap Render(string name, Bitmap? motion = null)
        {
            var result = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format24bppRgb);
            RibbonMotionScene.PrintClient(this, result);
            using var g = Graphics.FromImage(result);
            foreach (var child in new Control[] { Document, Bar })
            {
                using var image = new Bitmap(child.Width, child.Height, PixelFormat.Format24bppRgb);
                child.DrawToBitmap(image, child.ClientRectangle);
                using var visible = NativeRegion(child);
                visible.Translate(child.Left, child.Top);
                g.SetClip(visible, System.Drawing.Drawing2D.CombineMode.Replace);
                g.DrawImageUnscaled(image, child.Location);
            }
            if (motion is not null)
            {
                // The motion window is a sibling, outside the live ribbon's clip.
                g.ResetClip();
                g.DrawImageUnscaled(motion, Bar.Location);
            }
            Save(result, name);
            return result;
        }
    }

    private static void Save(Bitmap image, string name)
    {
        if (Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_WINDOW_CAPTURE") is not { Length: > 0 } directory) return;
        Directory.CreateDirectory(directory);
        image.Save(Path.Combine(directory, name + ".png"), ImageFormat.Png);
    }

    private static Region NativeRegion(Control child)
    {
        var native = CreateRectRgn(0, 0, 0, 0);
        try { return GetWindowRgn(child.Handle, native) == 0 ? new Region(child.ClientRectangle) : Region.FromHrgn(native); }
        finally { DeleteObject(native); }
    }
    [DllImport("gdi32.dll")] private static extern nint CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("user32.dll")] private static extern int GetWindowRgn(nint window, nint region);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint value);

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Square_faces_keep_outside_spacing_white_rims_and_reversed_bevels(int dpi) => FoundationTests.Sta(() =>
    {
        int S(int value) => RibbonLayoutEngine.Scale(value, dpi);
        using var painter = new RibbonLunaCaptionRenderer();
        var palette = RibbonThemes.WindowsXpLunaBlue.LunaWindow!;
        using var image = new Bitmap(S(164), S(112));
        using var g = Graphics.FromImage(image);
        g.Clear(Color.FromArgb(237, 236, 227));
        foreach (bool touch in new[] { false, true })
        foreach (int rail in new[] { 0, S(4) })
        foreach (bool rtl in new[] { false, true })
        {
            var metrics = new RibbonLunaCaptionMetrics(dpi, touch, rail);
            int width = S(400) - 2 * rail;
            var geometry = RibbonCaptionGeometry.Measure(width, metrics.Height, dpi, true, true, true, true, luna: metrics);
            if (rtl) geometry = geometry.Mirror(width);
            foreach (var (target, hit) in geometry.Targets)
            {
                var face = metrics.Face(target, hit == 20, rtl);
                Assert.True(target.Contains(face));
                Assert.Equal(new Size(S(26), S(26)), face.Size);
                if (hit == 20) Assert.Equal(S(5), rail + (rtl ? face.Left : width - face.Right));
                if (!touch)
                {
                    Assert.Equal(S(5), face.Top + rail);
                    Assert.Equal(S(5), metrics.Height - face.Bottom);
                }
                else Assert.InRange(Math.Abs(face.Top + rail - (metrics.Height - face.Bottom)), 0, 1);
            }
        }
        for (int row = 0; row < 3; row++)
        for (int column = 0; column < 4; column++)
        {
            int hit = column == 0 ? 8 : column == 3 ? 20 : 9;
            var face = new Rectangle(S(6 + column * 40), S(6 + row * 36), S(26), S(26));
            painter.Draw(g, face, palette, null, dpi, hit, column == 2, row > 0, row == 2);
            int x = face.Left, y = face.Top, side = face.Width;
            for (int p = S(3); p < side - S(3); p++)
            {
                Assert.Equal(Color.White.ToArgb(), image.GetPixel(x + p, y).ToArgb());
                Assert.Equal(Color.White.ToArgb(), image.GetPixel(x + p, face.Bottom - 1).ToArgb());
                Assert.Equal(Color.White.ToArgb(), image.GetPixel(x, y + p).ToArgb());
                Assert.Equal(Color.White.ToArgb(), image.GetPixel(face.Right - 1, y + p).ToArgb());
            }
            var a = image.GetPixel(x + S(3), y + S(3));
            var b = image.GetPixel(face.Right - S(3) - 1, face.Bottom - S(3) - 1);
            Assert.Equal(row < 2, a.G > b.G);
            Assert.Equal(hit == 20, a.R > a.B);
            if (column == 1)
            {
                var white = Enumerable.Range(x + S(3), side - 2 * S(3))
                    .Where(i => image.GetPixel(i, y + side / 2).ToArgb() == Color.White.ToArgb()).ToArray();
                Assert.Equal(2 * RibbonLayoutEngine.Scale(1.8, dpi), white.Length);
                Assert.InRange(Math.Abs(white.First() - x - (face.Right - 1 - white.Last())), 0, 1);
            }
        }
        Save(image, $"faces-{dpi}");
    });

    [Theory]
    [InlineData(false, RibbonDensity.Compact)] [InlineData(true, RibbonDensity.Compact)]
    [InlineData(false, RibbonDensity.Touch)] [InlineData(true, RibbonDensity.Touch)]
    public void Frame_and_color_preserve_caption_identity_hits_and_native_ownership(bool rtl, RibbonDensity density) => FoundationTests.Sta(() =>
    {
        using var form = new Window();
        var bar = form.Bar;
        bar.Density = density;
        bar.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        form.Show();
        Application.DoEvents();
        if (SystemInformation.HighContrast) { Assert.Null(form.LunaCaption); return; }
        var handle = bar.Handle;
        var client = form.ClientRectangle;
        var positions = Identity();
        foreach (bool framed in new[] { false, true, false })
        foreach (bool colored in new[] { false, true })
        {
            form.FrameAppearance = framed ? RibbonWindowFrameAppearance.Luna : RibbonWindowFrameAppearance.Standard;
            bar.IsTitleBarAccented = colored;
            bar.AccentColor = Color.LemonChiffon;
            Application.DoEvents();
            var bounds = form.FrameContentBounds;
            int inset = framed ? RibbonLayoutEngine.Scale(4, bar.DeviceDpi) : 0;
            Assert.Equal(Rectangle.Inflate(client, -inset, -inset), bounds);
            Assert.Equal(bounds, form.DisplayRectangle);
            Assert.Equal(bounds.Location, bar.Location);
            Assert.Equal(bar.Bottom, form.Document.Top);
            Assert.Equal(bounds.Bottom, form.Document.Bottom);
            Assert.Equal(positions, Identity());
            Assert.Equal(handle, bar.Handle);
            Assert.Null(form.Region);
            Assert.Null(form.AeroFrameSettings);
            Assert.Equal(form.FrameAppearance, form.EffectiveFrameAppearance);
            Assert.Equal(1, form.CaptionHitTest(Center(positions[1])));
            Assert.Equal(3, form.CaptionHitTest(Center(positions[0])));
            Assert.Equal(2, form.CaptionHitTest(Center(positions[2])));
            foreach (int hit in new[] { 8, 9, 20 }) Assert.Equal(hit, form.CaptionHitTest(Center(form.Face(hit))));
            int edgeX = rtl ? 0 : client.Right - 1;
            Assert.Equal(framed ? rtl ? 10 : 11 : 20, form.CaptionHitTest(new(edgeX, form.Face(20).Top + 8)));
            Assert.Equal(framed ? 12 : 20, form.CaptionHitTest(new(Center(form.Face(20)).X, 0)));
            Assert.Equal(15, form.CaptionHitTest(new(client.Width / 2, client.Bottom - 1)));
            if (!framed && (density == RibbonDensity.Touch || rtl)) continue;
            foreach (bool active in new[] { true, false })
            {
                form.ActivateCaption(active);
                string name = $"{density}-{(rtl ? "rtl" : "ltr")}-{(framed ? "frame" : "plain")}-{(colored ? "blue" : "neutral")}-{(active ? "active" : "inactive")}";
                using var image = form.Render(name);
                if (framed) CheckEdges(image, form, colored, active);
            }
        }

        Rectangle[] Identity() => [form.Outer(form.Caption.Icon), form.Outer(bar.Snapshot.Targets.Single(t => t.Kind == TargetKind.QuickAccess).Bounds),
            form.Outer(form.CaptionTitleDrawingBounds(bar)), form.Face(20), form.Face(9), form.Face(8)];
    });

    [Fact]
    public void Frame_request_survives_incompatible_themes_and_releases_original_child_regions() => FoundationTests.Sta(() =>
    {
        using var form = new Window();
        var bar = form.Bar;
        var property = TypeDescriptor.GetProperties(form)[nameof(form.FrameAppearance)]!;
        Assert.False(property.ShouldSerializeValue(form));
        int changes = 0;
        form.FrameAppearanceChanged += (_, _) => changes++;
        form.FrameAppearance = RibbonWindowFrameAppearance.Luna;
        form.Show();
        Application.DoEvents();
        Assert.Throws<ArgumentOutOfRangeException>(() => form.FrameAppearance = (RibbonWindowFrameAppearance)3);
        if (SystemInformation.HighContrast) { Assert.Equal(RibbonWindowFrameAppearance.Standard, form.EffectiveFrameAppearance); return; }
        var handle = form.Handle;
        var document = form.Document;
        var region = new Region(new Rectangle(0, 0, 1000, 500));
        region.Exclude(new Rectangle(20, 20, 30, 30));
        document.Region = region;
        using (var clipped = NativeRegion(document))
        {
            Assert.False(clipped.IsVisible(0, document.Height - 1));
            Assert.False(clipped.IsVisible(22, 22));
            Assert.True(clipped.IsVisible(52, 52));
        }
        Assert.Same(region, document.Region);
        bar.BuiltInTheme = RibbonBuiltInTheme.Office2010Blue;
        Assert.Equal(RibbonWindowFrameAppearance.Standard, form.EffectiveFrameAppearance);
        Assert.Equal(RibbonWindowFrameAppearance.Luna, form.FrameAppearance);
        Assert.Equal(form.ClientRectangle, form.DisplayRectangle);
        Assert.Null(form.AeroFrameSettings);
        using (var restored = NativeRegion(document))
        {
            Assert.True(restored.IsVisible(0, document.Height - 1));
            Assert.False(restored.IsVisible(22, 22));
        }
        bar.Theme = RibbonThemes.WindowsXpLunaBlue with { SecondaryText = Color.Navy };
        Assert.Equal(RibbonWindowFrameAppearance.Luna, form.EffectiveFrameAppearance);
        Assert.Equal(1, changes);
        bar.IsTitleBarAccented = true;
        form.TitleBarColor = Color.Maroon;
        Assert.Equal(0, form.FrameOpening.SquareHeader);
        using (var custom = form.Render("custom-caption"))
            Assert.Equal(Color.Maroon.ToArgb(), custom.GetPixel(custom.Width / 2, form.CaptionHostBounds.Bottom - 1).ToArgb());
        form.TitleBarColor = Color.Empty;
        Assert.True(form.FrameOpening.SquareHeader > 0);
        form.Ribbon = null;
        Assert.Null(form.LunaCaption);
        Assert.Equal(RibbonWindowFrameAppearance.Standard, form.EffectiveFrameAppearance);
        form.Ribbon = bar;
        Assert.Equal(RibbonWindowFrameAppearance.Luna, form.EffectiveFrameAppearance);
        property.ResetValue(form);
        Assert.Equal(2, changes);
        Assert.Equal(RibbonWindowFrameAppearance.Standard, form.FrameAppearance);
        Assert.Same(region, document.Region);
        Assert.Equal(handle, form.Handle);
        using var ordinary = new Form();
        using var plain = new RibbonControl { Theme = RibbonThemes.WindowsXpLunaBlue, QuickAccessPosition = RibbonQuickAccessPosition.TitleBar };
        ordinary.Controls.Add(plain);
        Assert.Equal(0, plain.WindowCaptionHeight);
        Assert.Equal(RibbonQuickAccessPosition.TabRow, plain.EffectiveQuickAccessPosition);
    });

    [Theory]
    [InlineData(true, RibbonTabContentAnimation.SlideDown)]
    [InlineData(true, RibbonTabContentAnimation.Fade)]
    [InlineData(false, RibbonTabContentAnimation.SlideDown)]
    [InlineData(false, RibbonTabContentAnimation.Fade)]
    public void Tab_motion_matches_the_native_inner_corners(bool blue, RibbonTabContentAnimation style) => FoundationTests.Sta(() =>
    {
        if (SystemInformation.HighContrast) return;
        using var form = new Window { FrameAppearance = RibbonWindowFrameAppearance.Luna };
        var bar = form.Bar;
        bar.IsTitleBarAccented = blue;
        bar.TabContentAnimation = style;
        bar.SelectedTab = bar.Tabs[1];
        if (style == RibbonTabContentAnimation.SlideDown) form.Width++;
        form.Show();
        Application.DoEvents();
        form.ActivateCaption(true);
        bar.Motion.SystemPolicyOverride = true;
        bar.AnimationLevel = RibbonAnimationLevel.Expressive;
        using var visible = NativeRegion(bar);
        int top = blue ? bar.WindowCaptionHeight : 0;
        Assert.False(visible.IsVisible(0, top));
        Assert.False(visible.IsVisible(bar.Width - 1, top));

        using var from = new RibbonMotionScene(bar);
        bar.SelectedTab = bar.Tabs[0];
        Assert.True(bar.IsAnimating, bar.Motion.LastSkipReason);
        using var first = bar.Motion.CaptureFrame();
        Assert.NotNull(first);
        CheckCorners(first);
        using var to = new RibbonMotionScene(bar);
        using var frame = new Bitmap(bar.Width, bar.Height, PixelFormat.Format32bppPArgb);
        using var graphics = Graphics.FromImage(frame);
        using var alpha = new ImageAttributes();
        foreach (double progress in new[] { .25, .5, .75, 1d })
        {
            RibbonMotionScene.Render(graphics, to.Bounds, bar, from, to, progress, alpha);
            CheckCorners(frame);
            if (progress == .5)
            {
                using var composite = form.Render($"tab-{(blue ? "blue" : "neutral")}-{style}", frame);
                CheckEdges(composite, form, blue, active: true);
            }
        }
        bar.SettleMotion();

        void CheckCorners(Bitmap image)
        {
            int radius = form.FrameOpening.Radius;
            for (int y = Math.Max(0, top - 1); y <= top + radius; y++)
            for (int x = 0; x <= radius; x++)
            foreach (int column in new[] { x, bar.Width - 1 - x })
                Assert.Equal(visible.IsVisible(column, y) ? 255 : 0, image.GetPixel(column, y).A);
        }
    });

    [Fact]
    public void Maximize_removes_the_frame_and_restore_recovers_the_same_client_and_close_target() => FoundationTests.Sta(() =>
    {
        using var form = new Window { Opacity = 0, FrameAppearance = RibbonWindowFrameAppearance.Luna };
        form.Bar.IsTitleBarAccented = true;
        form.Show();
        Application.DoEvents();
        if (SystemInformation.HighContrast) return;
        var before = form.FrameContentBounds;
        var face = form.Face(20);
        var hwnd = form.Handle;
        form.WindowState = FormWindowState.Maximized;
        Application.DoEvents();
        Assert.Equal(FormWindowState.Maximized, form.WindowState);
        Assert.Equal(RibbonWindowFrameAppearance.Luna, form.EffectiveFrameAppearance);
        Assert.Equal(form.ClientRectangle, form.FrameContentBounds);
        Assert.Equal(0, form.FrameOpening.Radius);
        Assert.Equal(Point.Empty, form.Bar.Location);
        Assert.Equal(20, form.CaptionHitTest(new(form.ClientSize.Width - 1, 0)));
        using (var maximized = form.Render("maximized"))
            Assert.True(maximized.Width > 0);
        form.WindowState = FormWindowState.Normal;
        Application.DoEvents();
        Assert.Equal(before, form.FrameContentBounds);
        Assert.Equal(face, form.Face(20));
        Assert.Equal(hwnd, form.Handle);
        Assert.Equal(form.FrameContentBounds.Location, form.Bar.Location);
        Assert.NotEqual(0, form.FrameOpening.Radius);
    });

    [Theory]
    [InlineData(RibbonWindowBackdrop.None)]
    [InlineData(RibbonWindowBackdrop.Mica)]
    public void Frame_bounds_hold_during_backstage_and_material_fallback(RibbonWindowBackdrop backdrop) => FoundationTests.Sta(() =>
    {
        using var form = new Window { Backdrop = backdrop, FrameAppearance = RibbonWindowFrameAppearance.Luna };
        var bar = form.Bar;
        bar.IsTitleBarAccented = true;
        bar.FileMenuMode = RibbonFileMenuMode.Backstage;
        using var page = new Panel();
        bar.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        form.Show();
        Application.DoEvents();
        if (SystemInformation.HighContrast) return;
        Assert.Equal(backdrop, form.Backdrop);
        var handle = bar.Handle;
        var document = form.Document.Bounds;
        bar.IsBackstageOpen = true;
        Application.DoEvents();
        var surface = bar.BackstageSurface!;
        Assert.True(form.FrameContentBounds.Contains(surface.Bounds));
        Assert.Equal(form.FrameContentBounds.Bottom, surface.Bottom);
        Assert.Equal(form.FrameContentBounds.Left, surface.Left);
        Assert.Equal(form.FrameContentBounds.Right, surface.Right);
        using var visible = NativeRegion(surface);
        Assert.False(visible.IsVisible(0, surface.Height - 1));
        Assert.False(visible.IsVisible(surface.Width - 1, surface.Height - 1));
        foreach (bool active in new[] { true, false })
        {
            form.ActivateCaption(active);
            using var frame = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
            RibbonMotionScene.PrintClient(form, frame);
            var rail = active ? Color.FromArgb(0, 84, 227) : Color.FromArgb(124, 159, 219);
            Assert.Equal(rail.ToArgb(), frame.GetPixel(1, frame.Height / 2).ToArgb());
            Assert.Equal(rail.ToArgb(), frame.GetPixel(frame.Width - 2, frame.Height / 2).ToArgb());
            Assert.Equal(rail.ToArgb(), frame.GetPixel(frame.Width / 2, frame.Height - 1).ToArgb());
        }
        bar.IsBackstageOpen = false;
        Assert.Equal(document, form.Document.Bounds);
        Assert.Equal(handle, bar.Handle);
        Assert.Equal(backdrop, form.Backdrop);
    });

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Blue_caption_samples_the_same_rows_as_the_rails_and_limits_its_lip_to_the_client(int dpi) => FoundationTests.Sta(() =>
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
        var theme = RibbonThemes.WindowsXpLunaBlue;
        var appearance = theme.LunaWindow!;
        int rail = S(4);
        int height = new RibbonLunaCaptionMetrics(dpi, false, rail).Height;
        int width = S(280);
        var client = new Rectangle(rail, rail, width - 2 * rail, height + S(20));
        var opening = RibbonFrameOpening.Rounded(client, height, dpi);
        using var interior = opening.CreateRegion();
        using var renderer = new RibbonOffice2024Renderer();
        using var image = new Bitmap(width, client.Bottom + rail);
        using var g = Graphics.FromImage(image);
        foreach (bool active in new[] { true, false })
        {
            var colors = theme.FixedColoredCaption!.Value;
            var fill = active ? colors.Active : colors.Inactive;
            var band = new Rectangle(0, 0, width, rail + height);
            g.Clear(active ? appearance.Active : appearance.Inactive);
            g.ExcludeClip(interior);
            appearance.PaintBand(renderer, new(g, band, theme, Control.DefaultFont, dpi), fill, 0, lip: false);
            g.SetClip(interior, System.Drawing.Drawing2D.CombineMode.Replace);
            g.FillRectangle(Brushes.White, client);
            appearance.PaintBand(renderer, new(g, client with { Height = height }, theme, Control.DefaultFont, dpi), fill, rail, lip: true);
            g.ResetClip();
            for (int y = 0; y < band.Bottom; y++)
            {
                var expected = RibbonFillColors.At(fill, y / (band.Height - 1d));
                Assert.Equal(expected, image.GetPixel(rail - 1, y));
                Assert.Equal(expected, image.GetPixel(client.Right, y));
                if (y < band.Bottom - S(2)) Assert.Equal(expected, image.GetPixel(width / 2, y));
            }
            Assert.NotEqual(fill.End, image.GetPixel(width / 2, band.Bottom - 1));
            foreach (int x in new[] { client.Left, client.Right - 1 })
            foreach (int y in new[] { band.Bottom, client.Bottom - 1 })
                Assert.Equal(fill.End, image.GetPixel(x, y));
            Save(image, $"join-{dpi}-{(active ? "active" : "inactive")}");
        }
    });

    [Fact]
    public void Native_mdi_workspace_stays_inside_the_restored_opening() => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm
        {
            IsMdiContainer = true, StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000),
            ShowInTaskbar = false, ClientSize = new(720, 420)
        };
        var bar = new RibbonControl { Theme = RibbonThemes.WindowsXpLunaBlue, AnimationLevel = RibbonAnimationLevel.None };
        bar.Tabs.Add(new RibbonTab { Text = "Home" });
        form.Controls.Add(bar);
        form.Ribbon = bar;
        form.Show();
        Application.DoEvents();
        var workspace = form.Controls.OfType<MdiClient>().Single();
        var original = workspace.Bounds;
        var hwnd = workspace.Handle;
        form.FrameAppearance = RibbonWindowFrameAppearance.Luna;
        Application.DoEvents();
        Assert.Equal(Rectangle.FromLTRB(form.FrameContentBounds.Left, bar.Bottom, form.FrameContentBounds.Right, form.FrameContentBounds.Bottom), workspace.Bounds);
        form.FrameAppearance = RibbonWindowFrameAppearance.Standard;
        Assert.Equal(original, workspace.Bounds);
        Assert.Equal(hwnd, workspace.Handle);
    });

    private static Point Center(Rectangle bounds) => new(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);

    private static void CheckEdges(Bitmap image, Window form, bool colored, bool active)
    {
        var rail = active ? Color.FromArgb(0, 84, 227) : Color.FromArgb(124, 159, 219);
        var b = form.FrameContentBounds;
        int band = form.CaptionHostBounds.Bottom;
        int top = colored ? band : b.Top;
        for (int y = top; y < image.Height; y++)
        {
            Assert.Equal(rail, image.GetPixel(0, y));
            Assert.Equal(rail, image.GetPixel(image.Width - 1, y));
        }
        Assert.Equal(rail, image.GetPixel(b.Left, top));
        Assert.Equal(rail, image.GetPixel(b.Right - 1, top));
        Assert.Equal(rail, image.GetPixel(b.Left, b.Bottom - 1));
        Assert.Equal(rail, image.GetPixel(b.Right - 1, b.Bottom - 1));
        Assert.NotEqual(rail, image.GetPixel(b.Left + 6, top));
        Assert.NotEqual(rail, image.GetPixel(b.Right - 7, b.Bottom - 1));
        if (colored)
        {
            for (int y = b.Top; y < band - RibbonLayoutEngine.Scale(2, form.DeviceDpi); y++)
            {
                Assert.Equal(image.GetPixel(0, y), image.GetPixel(b.Width / 2, y));
                Assert.Equal(image.GetPixel(image.Width - 1, y), image.GetPixel(b.Width / 2, y));
            }
            Assert.Equal(rail, image.GetPixel(0, band - 1));
            Assert.NotEqual(rail, image.GetPixel(b.Width / 2, band - 1));
        }
        else Assert.Equal(rail, image.GetPixel(b.Width / 2, 0));
    }
}
