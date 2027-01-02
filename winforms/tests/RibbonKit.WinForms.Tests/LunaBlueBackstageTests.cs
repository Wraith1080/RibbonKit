using System.ComponentModel;
using System.Drawing.Imaging;
using RibbonKit.WinForms.Accessibility;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class LunaBlueBackstageTests
{
    private sealed class Window : RibbonForm
    {
        internal void ActivateCaption(bool active)
        {
            var message = Message.Create(Handle, 0x86, active ? 1 : 0, 0);
            WndProc(ref message);
        }
    }

    private static RibbonControl Create(Form form, bool rtl = false)
    {
        form.ShowInTaskbar = false;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new(-16000, -16000);
        form.Text = "Field report";
        form.ClientSize = new(843, 487);
        var bar = new RibbonControl
        {
            BuiltInTheme = RibbonBuiltInTheme.WindowsXpLunaBlue, FileMenuMode = RibbonFileMenuMode.Backstage,
            QuickAccessVisible = true, QuickAccessPosition = RibbonQuickAccessPosition.TitleBar,
            RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No, AnimationLevel = RibbonAnimationLevel.None
        };
        bar.FileMenu.Visible = true;
        bar.Tabs.AddRange(new RibbonTab { Text = "Home" }, new RibbonTab { Text = "View" });
        bar.QuickAccessItems.Add(new RibbonButtonItem { Text = "Save", Icon = RibbonStockIcons.Create("save") });
        bar.Backstage.Items.AddRange(new RibbonBackstagePageItem { Text = "Information", KeyTip = "I" },
            new RibbonBackstagePageItem { Text = "Print", KeyTip = "P" });
        bar.Backstage.FooterItems.Add(new RibbonButtonItem { Text = "Application Menu" });
        form.Controls.Add(bar);
        if (form is RibbonForm host) host.Ribbon = bar;
        return bar;
    }

    private static void Save(Bitmap image, string name)
    {
        if (Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_BACKSTAGE_CAPTURE") is not { Length: > 0 } directory) return;
        Directory.CreateDirectory(directory);
        image.Save(Path.Combine(directory, name + ".png"), ImageFormat.Png);
    }

    private static Bitmap Print(Control control, string name)
    {
        var image = new Bitmap(control.Width, control.Height, PixelFormat.Format24bppRgb);
        control.DrawToBitmap(image, new(Point.Empty, image.Size));
        Save(image, name);
        return image;
    }

    [Theory]
    [InlineData(96)] [InlineData(120)] [InlineData(144)] [InlineData(192)]
    public void Banner_back_and_base_use_the_measured_pane_in_both_directions(int dpi) => FoundationTests.Sta(() =>
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
        using var form = new Form();
        using var bar = Create(form);
        using var painter = new RibbonRenderer();
        Assert.Equal(4, (int)bar.Theme.BackstageStyle);
        Assert.False(bar.BackstageKeepsHeaders);
        foreach (bool rtl in new[] { false, true })
        {
            bar.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
            bar.Density = rtl ? RibbonDensity.Touch : RibbonDensity.Compact;
            var size = new Size(S(516) + (rtl ? 1 : 0), S(264));
            var layout = RibbonBackstageLayout.Build(size, bar.Font, dpi, bar.Backstage);
            Assert.Equal(new Rectangle(0, 0, size.Width, S(52)), layout.Header);
            Assert.Equal(new Rectangle(rtl ? size.Width - S(52) : 0, 0, S(52), S(52)), layout.Back);
            Assert.Equal(layout.Header.Bottom, layout.Navigation.Top);
            Assert.Equal(layout.Navigation.Top, layout.Page.Top);
            Assert.Equal(size.Height - S(7), layout.Page.Bottom);
            Assert.Equal(S(26), layout.PageContentBounds().Left - layout.Page.Left);
            Assert.Equal(S(18), layout.PageContentBounds().Top - layout.Page.Top);
            using var image = new Bitmap(size.Width, size.Height);
            using var g = Graphics.FromImage(image);
            var c = new RibbonPaintContext(g, new(Point.Empty, size), bar.Theme, bar.Font, dpi)
                { RightToLeft = rtl, Density = bar.Density, BackstageWorkspaceHeaderHeight = layout.Header.Height };
            painter.DrawBackstageBackground(c, layout.Navigation.Width);
            var header = c with { Bounds = layout.Header, BackgroundBounds = layout.Header, BackstageInactive = rtl };
            painter.DrawBackstageHeader(header, bar.FileMenu, Rectangle.Empty);
            painter.DrawBackstageEntry(header with { Bounds = layout.Back }, null, false);
            int mid = image.Width / 2;
            Assert.Equal(rtl ? 0x7C9FDB : 0x0054E3, image.GetPixel(mid, 0).ToArgb() & 0xffffff);
            // The Back child repaints one end of the banner. Both ends must
            // meet the caption and stay flush with the rails down to the rule.
            var join = image.GetPixel(mid, 0);
            for (int y = 0; y < layout.Header.Bottom; y++)
            {
                Assert.Equal(join, image.GetPixel(0, y));
                Assert.Equal(join, image.GetPixel(image.Width - 1, y));
            }
            Assert.Equal(0xD3E5FA, image.GetPixel(mid, layout.Page.Top).ToArgb() & 0xffffff);
            Assert.Equal(Color.White.ToArgb(), image.GetPixel(layout.Navigation.Left + 2, layout.Navigation.Top).ToArgb());
            Assert.Equal(0x317AD0, image.GetPixel(mid, layout.Page.Bottom).ToArgb() & 0xffffff);
            Assert.Equal(0x0C4C9F, image.GetPixel(mid, image.Height - 1).ToArgb() & 0xffffff);
            int center = layout.Back.Left + layout.Back.Width / 2;
            Assert.Equal(Color.White.ToArgb(), image.GetPixel(center, layout.Back.Height / 2).ToArgb());
            var green = image.GetPixel(center, layout.Back.Height / 2 + S(13));
            Assert.True(green.G > green.B);
            Save(image, $"bands-{dpi}-{rtl}");
        }
        bar.Theme = bar.Theme with { BackstageAppearance = new() { BackButtonVisible = false } };
        Assert.True(RibbonBackstageLayout.Build(new(320, 280), bar.Font, dpi, bar.Backstage).Back.IsEmpty);
    });

    [Fact]
    public void Navigation_preserves_color_icons_except_on_the_solid_highlight() => FoundationTests.Sta(() =>
    {
        using var painter = new RibbonRenderer();
        using var icon = new Bitmap(18, 18);
        using (var g = Graphics.FromImage(icon)) g.Clear(Color.RoyalBlue);
        using var item = new RibbonButtonItem { Text = "Info", Image = icon };
        using var image = new Bitmap(180, 42);
        using var graphics = Graphics.FromImage(image);
        var theme = RibbonThemes.WindowsXpLunaBlue;
        var row = new RibbonPaintContext(graphics, new(Point.Empty, image.Size), theme, Control.DefaultFont, 96);
        painter.DrawBackstageEntry(row, item, true);
        Assert.Equal(Color.White.ToArgb(), image.GetPixel(23, 21).ToArgb());
        painter.DrawBackstageEntry(row with { Theme = theme with { Accent = Color.Yellow }, Hot = true }, item, false);
        Assert.Equal(Color.Black.ToArgb(), image.GetPixel(23, 21).ToArgb());
        painter.DrawBackstageEntry(row, item, false);
        Assert.Equal(Color.RoyalBlue.ToArgb(), image.GetPixel(23, 21).ToArgb());
    });

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void Plain_host_hides_covered_targets_and_keeps_Back_More_and_the_selected_page(bool rtl) => FoundationTests.Sta(() =>
    {
        using var form = new Form();
        using var bar = Create(form, rtl);
        using var first = new TextBox { Text = "Info" };
        ((RibbonBackstagePageItem)bar.Backstage.Items[0]).Content = first;
        using var editor = new TextBox { Text = "Retained" };
        var last = new RibbonBackstagePageItem { Text = "Export a long document name", Content = editor };
        for (int i = 0; i < 5; i++) bar.Backstage.Items.Add(new RibbonButtonItem { Text = $"Command {i}" });
        bar.Backstage.Items.Add(last);
        bar.IsMinimized = true;
        form.Show(); Application.DoEvents();
        var initial = bar.SelectedTab;
        var automation = new RibbonAutomationRoot(bar);
        Assert.Contains(automation.Targets, t => t.Kind == TargetKind.FileMenu);
        bar.IsBackstageOpen = true;
        Assert.Empty(automation.Targets);
        Assert.True(first.Visible);
        Assert.False(editor.Visible);
        var pane = bar.BackstageSurface!;
        Assert.Equal(form.ClientRectangle, pane.Bounds);
        Assert.False(bar.HasFullHeightBackstage);
        Assert.False(bar.UsesMaterialBackstage);
        var handle = editor.Handle;
        var parent = editor.Parent;
        var more = Assert.IsAssignableFrom<Button>(Assert.Single(pane.Controls.Find("ribbon.backstage.more", true)));
        form.ClientSize = new(360, 238); Application.DoEvents();
        Assert.True(more.Visible);
        bar.Activate(bar.Snapshot.Targets.First(t => t.Kind == TargetKind.Tab && t.Element != initial));
        Assert.Same(initial, bar.SelectedTab);
        Assert.True(bar.ProcessBackstageKey(Keys.F10));
        Assert.True(pane.ShowsKeyTips);
        Assert.True(bar.ProcessBackstageKey(Keys.M));
        Assert.IsType<RibbonBackstageOverflow>(bar.Popups.Top!.OwnerElement);
        bar.Popups.Top.FocusElement(last);
        Assert.True(bar.ProcessBackstageKey(Keys.Enter));
        Assert.Same(last, bar.Backstage.SelectedPage);
        Assert.False(first.Visible);
        Assert.True(editor.Visible);
        form.ClientSize = new(1540, 680); Application.DoEvents();
        Assert.False(more.Visible);
        Assert.Equal(handle, editor.Handle);
        Assert.Same(parent, editor.Parent);
        Assert.Equal("Retained", editor.Text);
        pane.HideKeyTips();
        bar.ProcessBackstageKey(Keys.F10);
        bar.ProcessBackstageKey(Keys.B);
        Assert.False(bar.IsBackstageOpen);
        Assert.True(bar.IsMinimized);
        Assert.Contains(automation.Targets, t => t.Kind == TargetKind.Tab);
    });

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)] [InlineData(false, true)] [InlineData(true, true)]
    public void Motion_hands_off_one_caption_and_restores_preferences_on_close_or_reversal(bool rtl, bool colored) => FoundationTests.Sta(() =>
    {
        using var form = new Window { FrameAppearance = RibbonWindowFrameAppearance.Luna };
        using var bar = Create(form, rtl);
        bar.IsTitleBarAccented = colored;
        if (rtl && !colored) form.TitleBarColor = Color.MistyRose;
        var authored = form.TitleBarColor;
        using var editor = new TextBox { Text = "Retained" };
        ((RibbonBackstagePageItem)bar.Backstage.Items[0]).Content = editor;
        form.Show(); Application.DoEvents();
        form.ActivateCaption(true);
        bar.Motion.SystemPolicyOverride = true;
        bar.AnimationLevel = RibbonAnimationLevel.Subtle;
        var normal = form.CaptionTextBounds(bar);
        var toolbar = bar.Snapshot.QuickAccessBounds;
        Assert.True(toolbar.Width > 0);
        var events = new List<string>();
        bar.Backstage.Opened += (_, _) => events.Add("open");
        bar.Backstage.Closed += (_, _) => events.Add("close");
        bar.IsBackstageOpen = true;
        var pane = bar.BackstageSurface!;
        var handle = editor.Handle;
        var opening = Assert.IsType<RibbonBackstageMotion>(bar.BackstageOpeningMotion);
        Assert.Equal(toolbar, opening.TitleToolbarBounds);
        Assert.Equal(form.CaptionHostBounds.Bottom, pane.Top);
        Assert.Equal(form.FrameContentBounds.Bottom, pane.Bottom);
        Assert.False(bar.HasBackstageCaption);
        Assert.True(bar.BackstageCaptionTintBounds.IsEmpty);
        var name = $"caption-{rtl}-{colored}";
        foreach (double progress in new[] { 0, .5, .75, 1 })
        {
            opening.SetProgress(progress);
            Assert.Equal(opening.Opacity, bar.LunaBackstageAlpha);
            Assert.Equal(opening.Origin.X + (rtl ? 1 : -1) * (pane.Width - opening.VisibleWidth), pane.Left);
            using var image = Print(bar, $"{name}-open-{progress * 100:0}");
            if (progress == 1) Assert.Equal(0x0054E3, image.GetPixel(bar.Width / 2, form.CaptionHeight - 1).ToArgb() & 0xffffff);
        }
        bar.SettleMotion();
        Assert.False(bar.ShowQuickAccess);
        Assert.Equal(255, bar.LunaBackstageAlpha);
        Assert.True(form.CaptionTextBounds(bar).Width > normal.Width);
        Assert.Equal(authored, form.TitleBarColor);
        Assert.Equal(colored, bar.IsTitleBarAccented);
        Assert.Equal(RibbonQuickAccessPosition.TitleBar, bar.QuickAccessPosition);
        CancelEventHandler veto = (_, e) => e.Cancel = true;
        editor.Validating += veto;
        bar.IsBackstageOpen = false;
        Assert.True(bar.IsBackstageOpen);
        Assert.False(bar.RestoringLunaCaption);
        editor.Validating -= veto;
        bar.Backstage.Closing += veto;
        bar.IsBackstageOpen = false;
        Assert.False(bar.RestoringLunaCaption);
        bar.Backstage.Closing -= veto;
        bar.IsBackstageOpen = false;
        var closing = Assert.IsType<RibbonBackstageMotion>(bar.BackstageOpeningMotion);
        Assert.True(closing.IsClosing && bar.IsBackstageOpen && bar.ShowQuickAccess);
        Assert.Equal(normal, form.CaptionTextBounds(bar));
        Assert.Equal(toolbar, closing.TitleToolbarBounds);
        closing.SetProgress(.5);
        using var half = Print(bar, $"{name}-closing");
        Assert.Equal(128, bar.LunaBackstageAlpha);
        bar.IsBackstageOpen = true;
        Assert.False(closing.IsRunning);
        Assert.Equal(255, bar.LunaBackstageAlpha);
        Assert.False(bar.ShowQuickAccess);
        Assert.Equal(["open"], events);
        Assert.Equal(handle, editor.Handle);
        bar.IsBackstageOpen = false;
        bar.SettleMotion();
        Assert.Equal(["open", "close"], events);
        Assert.Equal(0, bar.LunaBackstageAlpha);
        Assert.Equal(normal, form.CaptionTextBounds(bar));
        Assert.Equal(authored, form.TitleBarColor);
        Assert.Equal(colored, bar.IsTitleBarAccented);
        Assert.Equal(toolbar, bar.Snapshot.QuickAccessBounds);
        using var restored = Print(bar, $"{name}-closed");
    });

    [Fact]
    public void Restored_rails_replace_the_lower_band_and_activation_recolors_only_this_window() => FoundationTests.Sta(() =>
    {
        using var form = new Window { Opacity = 0, FrameAppearance = RibbonWindowFrameAppearance.Luna };
        using var bar = Create(form);
        using var other = new Window();
        using var peer = Create(other);
        using var editor = new TextBox { Text = "Keep me" };
        ((RibbonBackstagePageItem)bar.Backstage.Items[0]).Content = editor;
        bar.LayoutMode = RibbonLayoutMode.Simplified;
        bar.Density = RibbonDensity.Touch;
        bar.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
        bar.IsTitleBarAccented = true;
        form.Show(); other.Show(); Application.DoEvents();
        bar.IsBackstageOpen = true;
        var pane = bar.BackstageSurface!;
        var handle = editor.Handle;
        foreach (bool active in new[] { true, false })
        {
            form.ActivateCaption(active);
            using var caption = Print(bar, $"rail-caption-{active}");
            using var image = Print(pane, $"rail-pane-{active}");
            int mid = pane.Width / 2;
            int expected = active ? 0x0054E3 : 0x7C9FDB;
            Assert.Equal(expected, caption.GetPixel(mid, form.CaptionHeight - 1).ToArgb() & 0xffffff);
            Assert.Equal(expected, image.GetPixel(mid, 0).ToArgb() & 0xffffff);
            Assert.Equal(image.GetPixel(mid, 0), image.GetPixel(0, 0));
            Assert.Equal(image.GetPixel(mid, 0), image.GetPixel(pane.Width - 1, 0));
            Assert.Equal(0xD3E5FA, image.GetPixel(mid, pane.Height - 1).ToArgb() & 0xffffff);
            Assert.Equal(0, peer.LunaBackstageAlpha);
            Assert.True(peer.ShowQuickAccess);
        }
        form.WindowState = FormWindowState.Maximized; Application.DoEvents();
        Assert.False(form.HasRestoredLunaRails);
        using (var image = Print(pane, "maximized"))
            Assert.Equal(0x0C4C9F, image.GetPixel(pane.Width / 2, pane.Height - 1).ToArgb() & 0xffffff);
        form.WindowState = FormWindowState.Normal; Application.DoEvents();
        Assert.True(form.HasRestoredLunaRails);
        Assert.Equal(form.CaptionHostBounds.Bottom, pane.Top);
        Assert.Equal(handle, editor.Handle);
        var back = Assert.IsAssignableFrom<Button>(Assert.Single(pane.Controls.Find("ribbon.backstage.back", true)));
        back.PerformClick();
        Assert.False(bar.IsBackstageOpen);
        Assert.True(bar.IsTitleBarAccented);
        Assert.Equal(RibbonQuickAccessPosition.BelowRibbon, bar.QuickAccessPosition);
    });

    [Fact]
    public void Opening_veto_ink_threshold_resize_and_immediate_close_keep_the_live_pane() => FoundationTests.Sta(() =>
    {
        using var form = new Window();
        using var bar = Create(form);
        bar.QuickAccessPosition = RibbonQuickAccessPosition.TabRow;
        form.Show(); Application.DoEvents();
        form.ActivateCaption(true);
        bar.Motion.SystemPolicyOverride = true;
        bar.AnimationLevel = RibbonAnimationLevel.Expressive;
        CancelEventHandler cancel = (_, e) => e.Cancel = true;
        bar.Backstage.Opening += cancel;
        bar.IsBackstageOpen = true;
        Assert.False(bar.IsBackstageOpen);
        Assert.Equal(0, bar.LunaBackstageAlpha);
        bar.Backstage.Opening -= cancel;
        bar.IsBackstageOpen = true;
        var pane = bar.BackstageSurface!;
        var opening = bar.BackstageOpeningMotion!;
        var handle = pane.Handle;
        foreach (byte alpha in new byte[] { 191, 192 })
        {
            pane.SetMotionAlpha(alpha);
            using var image = Print(bar, $"threshold-{alpha}");
            var box = form.CaptionTitleDrawingBounds(bar);
            bool white = false;
            for (int y = Math.Max(0, box.Top); y < box.Bottom; y++)
            for (int x = box.Left; x < box.Right; x++)
                white |= image.GetPixel(x, y).R > 245;
            Assert.Equal(alpha == 192, white);
        }
        opening.SetProgress(.25);
        bar.IsBackstageOpen = false;
        Assert.False(opening.IsRunning);
        Assert.True(bar.BackstageOpeningMotion!.IsClosing);
        bar.IsBackstageOpen = true;
        Assert.Equal(handle, pane.Handle);
        Assert.Equal(255, bar.LunaBackstageAlpha);
        bar.IsBackstageOpen = false;
        form.ClientSize = new(491, 326);
        Application.DoEvents();
        Assert.False(bar.IsBackstageOpen);
        Assert.Equal(0, bar.LunaBackstageAlpha);
        Assert.Equal(RibbonQuickAccessPosition.TabRow, bar.QuickAccessPosition);
    });
}
