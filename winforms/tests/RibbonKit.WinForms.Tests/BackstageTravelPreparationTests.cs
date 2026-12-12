using System.Runtime.InteropServices;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class BackstageTravelPreparationTests
{
    [Theory]
    [InlineData(RibbonWindowBackdrop.None)]
    [InlineData(RibbonWindowBackdrop.Acrylic)]
    public void Aero_closing_keeps_the_navigation_at_the_left_content_edge_during_native_move(RibbonWindowBackdrop backdrop) => FoundationTests.Sta(() =>
    {
        if ((backdrop != RibbonWindowBackdrop.None && !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621)) || SystemInformation.HighContrast) return;
        using var form = new RibbonForm { ClientSize = new(1050, 680), Backdrop = backdrop, FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero };
        using var ribbon = new RibbonControl { BuiltInTheme = RibbonBuiltInTheme.Office2010Blue, FileMenuMode = RibbonFileMenuMode.Backstage };
        ribbon.FileMenu.Visible = true;
        ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info" });
        form.Controls.Add(ribbon); form.Ribbon = ribbon; form.Show(); Application.DoEvents();
        Assert.Equal(backdrop, form.EffectiveBackdrop);
        int edge = form.AeroContentBounds.Left;
        Assert.True(edge > 0);
        ribbon.IsBackstageOpen = true;
        var surface = ribbon.BackstageSurface!;
        ribbon.Motion.SystemPolicyOverride = true;
        ribbon.AnimationLevel = RibbonAnimationLevel.Expressive;
        ribbon.IsBackstageOpen = false;
        var motion = ribbon.BackstageOpeningMotion!;
        var edges = new List<int>();
        surface.RegionChanged += RecordEdge;
        surface.LocationChanged += RecordEdge;
        foreach (double progress in new[] { .1, .3, .5, .75, .95 })
        {
            motion.SetProgress(progress);
            Assert.Equal(edge, ClippedLeft());
        }
        surface.RegionChanged -= RecordEdge;
        surface.LocationChanged -= RecordEdge;
        Assert.NotEmpty(edges);
        Assert.All(edges, left => Assert.True(left <= edge, $"The pane's clip exposed {left - edge} pixels inside the Aero frame."));
        ribbon.SettleMotion();
        Assert.False(ribbon.IsBackstageOpen);

        int ClippedLeft() => surface.Left + (GetWindowRgnBox(surface.Handle, out var bounds) != 0 ? bounds.Left : 0);
        void RecordEdge(object? sender, EventArgs e) => edges.Add(ClippedLeft());
    });

    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2024Light, RibbonWindowBackdrop.None, false, false)]
    [InlineData(RibbonBuiltInTheme.Office2024Light, RibbonWindowBackdrop.Mica, false, false)]
    [InlineData(RibbonBuiltInTheme.Office2024Light, RibbonWindowBackdrop.Mica, false, true)]
    [InlineData(RibbonBuiltInTheme.Office2024Flat, RibbonWindowBackdrop.Mica, false, false)]
    [InlineData(RibbonBuiltInTheme.Office2024Flat, RibbonWindowBackdrop.Acrylic, false, true)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, RibbonWindowBackdrop.None, false, false)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, RibbonWindowBackdrop.None, true, false)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, RibbonWindowBackdrop.Acrylic, true, false)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, RibbonWindowBackdrop.Acrylic, true, true)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, RibbonWindowBackdrop.None, false, false)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, RibbonWindowBackdrop.None, true, false)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, RibbonWindowBackdrop.Acrylic, false, false)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, RibbonWindowBackdrop.Acrylic, true, false)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, RibbonWindowBackdrop.Acrylic, true, true)]
    public void Opening_seeds_the_native_pane_before_publishing_frame_zero(RibbonBuiltInTheme theme, RibbonWindowBackdrop backdrop, bool aero, bool rtl) => FoundationTests.Sta(() =>
    {
        if ((backdrop != RibbonWindowBackdrop.None && !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621)) || SystemInformation.HighContrast) return;
        Application.EnableVisualStyles();
        using var host = new RibbonForm { Bounds = new(80, 80, 1050, 750), StartPosition = FormStartPosition.Manual, ShowInTaskbar = false,
            Backdrop = backdrop, FrameAppearance = aero ? RibbonWindowFrameAppearance.Office2010Aero : RibbonWindowFrameAppearance.Standard };
        var ribbon = new RibbonControl { BuiltInTheme = theme, FileMenuMode = RibbonFileMenuMode.Backstage, AnimationLevel = RibbonAnimationLevel.Expressive };
        ribbon.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        using var renderer = new PreparationProbe(ribbon); ribbon.Renderer = renderer;
        using var page = new Panel { BackColor = Color.White };
        var field = new FieldProbe { Text = "Retained native field", Bounds = new(350, 160, 200, 30) };
        page.Controls.Add(field);
        ribbon.FileMenu.Visible = true; ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        host.Controls.Add(ribbon); host.Ribbon = ribbon; host.Show(); Application.DoEvents();
        Assert.Equal(backdrop, host.EffectiveBackdrop);
        Assert.Equal(aero, host.AeroFrameSettings is not null);
        ribbon.Motion.SystemPolicyOverride = true;
        ribbon.IsBackstageOpen = true;
        var surface = ribbon.BackstageSurface!; var motion = ribbon.BackstageOpeningMotion!;
        int settled = host.AeroContentBounds.Left;
        int start = settled + (rtl ? 1 : -1) * ribbon.BackstageMotionPolicy.PaneTravel(surface.Width);
        // Office 2007 redirects the whole opaque workspace even when its host
        // uses Acrylic. Its first drawing must fill the entire native pane.
        Assert.Equal(ribbon.UsesMaterialBackstage ? start : settled, renderer.FirstPaintLeft);
        Assert.Equal(1, renderer.FirstPaintAlpha);
        Assert.Equal(start, surface.Left);
        if (motion.BlendsFromOwner)
        {
            // Frame zero protects both ends of the document while showing the
            // pane can still cause a native editor to erase its exposed strip.
            var cover = FindWindowEx(host.Handle, 0, null, "Ribbon Backstage background");
            Assert.True(GetWindowRect(cover, out var bounds));
            var document = host.RectangleToScreen(host.AeroContentBounds);
            Assert.Equal(document.Left, bounds.Left);
            Assert.Equal(document.Right, bounds.Right);
        }
        int movingLeft = surface.Left;
        host.PerformLayout(ribbon, nameof(ribbon.Height));
        Assert.Equal(movingLeft, surface.Left);
        var parent = field.Parent; nint handle = field.Handle;
        field.Select(2, 4); RibbonDrawingHold.UpdatePending(field.Handle); field.Paints = field.Erases = 0;
        foreach (double progress in new[] { .25, .5, .75, 1d }) motion.SetProgress(progress);
        Assert.Equal(0, field.Paints); Assert.Equal(0, field.Erases);
        Assert.Same(parent, field.Parent); Assert.Equal(handle, field.Handle);
        Assert.Equal("Retained native field", field.Text); Assert.Equal(2, field.SelectionStart); Assert.Equal(4, field.SelectionLength);
        ribbon.SettleMotion(); Assert.Equal(settled, surface.Left);
    });

    [Theory]
    [InlineData(RibbonWindowBackdrop.Acrylic, 0f)]
    [InlineData(RibbonWindowBackdrop.Acrylic, 1f)]
    [InlineData(RibbonWindowBackdrop.Mica, 0f)]
    public void Aero_material_travel_fades_seeded_navigation_and_live_page_on_the_same_frame(RibbonWindowBackdrop backdrop, float navigationOpacity) => FoundationTests.Sta(() =>
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast) return;
        using var host = new RibbonForm { Bounds = new(80, 80, 1050, 700), Backdrop = backdrop,
            FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero };
        using var ribbon = new RibbonControl { BuiltInTheme = RibbonBuiltInTheme.Office2010Blue, FileMenuMode = RibbonFileMenuMode.Backstage,
            AnimationLevel = RibbonAnimationLevel.Expressive };
        using var renderer = new PreparationProbe(ribbon);
        using var page = new TextBox { Text = "Retained content" };
        ribbon.Renderer = renderer; ribbon.FileMenu.Visible = true; ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        ribbon.Backstage.NavigationBackgroundOpacity = navigationOpacity;
        var info = new RibbonBackstagePageItem { Text = "Info", Content = page };
        ribbon.Backstage.Items.Add(info);
        host.Controls.Add(ribbon); host.Ribbon = ribbon; host.Show(); Application.DoEvents();
        Assert.Equal(backdrop, host.EffectiveBackdrop);
        ribbon.Motion.SystemPolicyOverride = true;
        ribbon.IsBackstageOpen = true;
        var surface = ribbon.BackstageSurface!;
        nint editor = page.Handle;
        Assert.Equal(navigationOpacity == 0, surface.TransparentNavigation);
        CheckFrames();
        ribbon.IsBackstageOpen = false;
        CheckFrames();
        info.Text = "Updated label";
        ribbon.IsBackstageOpen = true;
        Assert.Equal("Updated label", renderer.LastPageLabel);
        CheckFrames();
        Assert.Equal(editor, page.Handle);

        void CheckFrames()
        {
            var motion = ribbon.BackstageOpeningMotion!;
            Assert.True(surface.RetainsMotionRail);
            Assert.True(renderer.RailPaints > 0 && renderer.EntryPaints > 0);
            int railPaints = renderer.RailPaints, entryPaints = renderer.EntryPaints;
            var entry = surface.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<Button>()).Single(b => b.Text == info.Text);
            using var probe = new EntryPaintProbe(entry, surface);
            (int Left, int Edge)? paintedAtMove = null;
            void RecordMove(object? sender, EventArgs e) => paintedAtMove = probe.LastPaint;
            surface.LocationChanged += RecordMove;
            int ribbonPaints = 0;
            PaintEventHandler countPaint = (_, _) => ribbonPaints++;
            ribbon.Paint += countPaint;
            foreach (double progress in new[] { .25, .5, .75, .95 })
            {
                int left = surface.Left;
                motion.SetProgress(progress);
                // Before a slow location handler runs, the entry must already
                // cover the new position all the way to the Aero frame.
                if (!motion.IsClosing && surface.Left != left)
                    Assert.Equal((surface.Left, host.AeroContentBounds.Left), paintedAtMove);
                Assert.True(GetLayeredWindowAttributes(surface.PageArea.Handle, out _, out byte alpha, out _));
                // With the owner blend, the live page and rail remain fully
                // painted while the original alpha drives the composed frame.
                Assert.Equal(ribbon.BackstageMotionPolicy.PaneOpacity(progress, motion.IsClosing), surface.MotionAlpha);
                Assert.Equal(motion.BlendsFromOwner ? (byte)255 : surface.MotionAlpha, alpha);
            }
            ribbon.Paint -= countPaint;
            surface.LocationChanged -= RecordMove;
            Assert.Equal(railPaints, renderer.RailPaints);
            Assert.Equal(entryPaints, renderer.EntryPaints);
            Assert.Equal(0, ribbonPaints);
            ribbon.SettleMotion();
            Assert.False(surface.RetainsMotionRail);
        }
    });

    private sealed class EntryPaintProbe : NativeWindow, IDisposable
    {
        private readonly Control _surface;
        internal EntryPaintProbe(Control entry, Control surface)
        {
            _surface = surface;
            AssignHandle(entry.Handle);
        }
        internal (int Left, int Edge)? LastPaint { get; private set; }
        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            if (message.Msg != 0x000F) return; // WM_PAINT
            int clip = GetWindowRgnBox(_surface.Handle, out var bounds) != 0 ? bounds.Left : 0;
            LastPaint = (_surface.Left, _surface.Left + clip);
        }
        public void Dispose() => ReleaseHandle();
    }

    [Fact]
    public void Cancelling_motion_from_initial_native_paint_keeps_the_open_pane_at_its_settled_origin() => FoundationTests.Sta(() =>
    {
        Application.EnableVisualStyles();
        using var host = new RibbonForm { Bounds = new(80, 80, 950, 650), StartPosition = FormStartPosition.Manual, ShowInTaskbar = false };
        var ribbon = new RibbonControl { FileMenuMode = RibbonFileMenuMode.Backstage, AnimationLevel = RibbonAnimationLevel.Expressive };
        using var renderer = new PreparationProbe(ribbon) { FirstPainted = () => ribbon.AnimationLevel = RibbonAnimationLevel.None };
        using var page = new TextBox { Text = "Retained content" };
        ribbon.Renderer = renderer; ribbon.FileMenu.Visible = true; ribbon.Tabs.Add(new RibbonTab { Text = "Home" });
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = page });
        host.Controls.Add(ribbon); host.Ribbon = ribbon; host.Show(); Application.DoEvents();
        ribbon.Motion.SystemPolicyOverride = true; ribbon.IsBackstageOpen = true;
        Assert.NotNull(renderer.FirstPaintLeft); Assert.True(ribbon.IsBackstageOpen); Assert.False(ribbon.IsAnimating);
        Assert.Equal(0, ribbon.BackstageSurface!.Left); Assert.Equal(255, ribbon.BackstageSurface.MotionAlpha);
        Assert.Equal("Retained content", page.Text);
    });

    private sealed class PreparationProbe(RibbonControl ribbon) : RibbonOffice2024Renderer
    {
        internal int? FirstPaintLeft, FirstPaintAlpha;
        internal int RailPaints, EntryPaints;
        internal string? LastPageLabel;
        internal Action? FirstPainted;
        public override void DrawBackstageBackground(RibbonPaintContext context, int navigationWidth)
        {
            RailPaints++;
            if (FirstPaintLeft is null && ribbon.BackstageSurface is { Visible: true } surface)
            {
                FirstPaintLeft = surface.Left;
                FirstPaintAlpha = surface.MotionAlpha;
                var painted = FirstPainted; FirstPainted = null; painted?.Invoke();
            }
            base.DrawBackstageBackground(context, navigationWidth);
        }
        public override void DrawBackstageEntry(RibbonPaintContext context, RibbonItem? item, bool selected)
        {
            EntryPaints++;
            if (item is RibbonBackstagePageItem) LastPageLabel = item.Text;
            base.DrawBackstageEntry(context, item, selected);
        }
    }
    private sealed class FieldProbe : TextBox
    {
        internal int Paints, Erases;
        protected override void WndProc(ref Message message)
        {
            if (Visible && message.Msg == 0xF) Paints++;
            if (Visible && message.Msg == 0x14) Erases++;
            base.WndProc(ref message);
        }
    }
    [DllImport("user32.dll")] private static extern bool GetLayeredWindowAttributes(nint window, out uint color, out byte alpha, out uint flags);
    [DllImport("user32.dll")] private static extern int GetWindowRgnBox(nint window, out NativeRectangle bounds);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern nint FindWindowEx(nint parent, nint after, string? className, string title);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out NativeRectangle bounds);
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRectangle { internal int Left, Top, Right, Bottom; }
}
