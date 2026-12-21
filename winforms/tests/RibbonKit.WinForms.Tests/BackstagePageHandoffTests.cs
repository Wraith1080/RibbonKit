using System.Runtime.InteropServices;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class BackstagePageHandoffTests
{
    [Theory]
    [InlineData(RibbonWindowBackdrop.None, false)]
    [InlineData(RibbonWindowBackdrop.Mica, false)]
    [InlineData(RibbonWindowBackdrop.Acrylic, false)]
    [InlineData(RibbonWindowBackdrop.None, true)]
    [InlineData(RibbonWindowBackdrop.Mica, true)]
    [InlineData(RibbonWindowBackdrop.Acrylic, true)]
    public void Final_slide_frame_is_in_the_viewport_before_the_slot_loses_its_layer(RibbonWindowBackdrop backdrop, bool closeDuringSlide) => FoundationTests.Sta(() =>
    {
        if (backdrop != RibbonWindowBackdrop.None && (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast)) return;
        using var host = new RibbonForm { StartPosition = FormStartPosition.Manual, Bounds = new(-16000, -16000, 950, 600), ShowInTaskbar = false, Backdrop = backdrop };
        using var ribbon = new RibbonControl { FileMenuMode = RibbonFileMenuMode.Backstage, BuiltInTheme = RibbonBuiltInTheme.Office2024Flat,
            AnimationLevel = RibbonAnimationLevel.Expressive, TabContentAnimation = RibbonTabContentAnimation.SlideDown };
        using var outgoing = new Panel();
        using var incoming = new Panel();
        var field = new TextBox { Bounds = new(20, 40, 300, 28), BackColor = Color.LightBlue, Text = "Document" };
        incoming.Controls.Add(field);
        var first = new RibbonBackstagePageItem { Text = "Print", Content = outgoing };
        var second = new RibbonBackstagePageItem { Text = "Info", Content = incoming };
        ribbon.FileMenu.Visible = true; ribbon.Tabs.Add(new RibbonTab { Text = "Home" }); ribbon.Backstage.Items.AddRange(first, second);
        host.Controls.Add(ribbon); host.Ribbon = ribbon; host.Show(); Application.DoEvents(); ribbon.Motion.SystemPolicyOverride = true;
        ribbon.IsBackstageOpen = true; ribbon.SettleMotion(); Application.DoEvents();
        ribbon.Backstage.SelectedPage = second;
        var motion = Assert.IsType<RibbonBackstagePageMotion>(ribbon.BackstageSurface!.PageMotion);
        motion.SetProgress(closeDuringSlide ? .25 : 1);
        var slot = motion.Target;
        var probe = new ReleaseProbe(slot.Parent!.Handle, new(field.Right - 20, field.Top + field.Height / 2));
        probe.AssignHandle(slot.Handle);
        try
        {
            if (closeDuringSlide) ribbon.IsBackstageOpen = false;
            else ribbon.SettleMotion();
        }
        finally { probe.ReleaseHandle(); }
        Assert.Equal((uint)ColorTranslator.ToWin32(field.BackColor), probe.Pixel);
        Assert.False(RibbonDrawingHold.HasOpacity(slot.Handle));
        if (closeDuringSlide)
        {
            Assert.True(ribbon.BackstageOpeningMotion!.IsClosing);
            ribbon.SettleMotion();
            Assert.False(ribbon.IsBackstageOpen);
        }
    });

    // Observe the backing layer at WM_STYLECHANGING. Checking after SettleMotion
    // would only see the subsequent live repaint and miss a one-frame blank.
    private sealed class ReleaseProbe(nint viewport, Point sample) : NativeWindow
    {
        internal uint? Pixel;
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x7C && message.WParam == -20 && (Marshal.ReadInt32(message.LParam, 4) & 0x80000) == 0)
            {
                var dc = GetDCEx(viewport, 0, 2);
                try { Pixel = GetPixel(dc, sample.X, sample.Y); }
                finally { if (dc != 0) ReleaseDC(viewport, dc); }
            }
            base.WndProc(ref message);
        }
        [DllImport("user32.dll")] private static extern nint GetDCEx(nint window, nint region, uint flags);
        [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint dc);
        [DllImport("gdi32.dll")] private static extern uint GetPixel(nint dc, int x, int y);
    }

    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2019Light, RibbonAnimationLevel.Expressive, RibbonWindowBackdrop.None)]
    [InlineData(RibbonBuiltInTheme.Office2024Light, RibbonAnimationLevel.Expressive, RibbonWindowBackdrop.None)]
    [InlineData(RibbonBuiltInTheme.Office2019Light, RibbonAnimationLevel.None, RibbonWindowBackdrop.None)]
    [InlineData(RibbonBuiltInTheme.Office2024Light, RibbonAnimationLevel.None, RibbonWindowBackdrop.None)]
    [InlineData(RibbonBuiltInTheme.Office2024Flat, RibbonAnimationLevel.Expressive, RibbonWindowBackdrop.Mica)]
    [InlineData(RibbonBuiltInTheme.Office2024Flat, RibbonAnimationLevel.Expressive, RibbonWindowBackdrop.Acrylic)]
    public void Incoming_opaque_page_paints_before_outgoing_page_is_hidden(RibbonBuiltInTheme theme, RibbonAnimationLevel level,
        RibbonWindowBackdrop backdrop) => FoundationTests.Sta(() =>
    {
        if (backdrop != RibbonWindowBackdrop.None && (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) || SystemInformation.HighContrast)) return;
        using var host = new RibbonForm { StartPosition = FormStartPosition.Manual, Bounds = new(-16000, -16000, 950, 600), ShowInTaskbar = false, Backdrop = backdrop };
        using var ribbon = new RibbonControl { BuiltInTheme = theme, FileMenuMode = RibbonFileMenuMode.Backstage,
            AnimationLevel = RibbonAnimationLevel.Expressive, TabContentAnimation = RibbonTabContentAnimation.SlideDown };
        using var outgoing = new Panel(); using var incoming = new PageProbe();
        var field = new TextBox { Text = "Retained outgoing field" }; outgoing.Controls.Add(field);
        var first = new RibbonBackstagePageItem { Text = "Info", Content = outgoing };
        var second = new RibbonBackstagePageItem { Text = "Print", Content = incoming };
        ribbon.FileMenu.Visible = true; ribbon.Tabs.Add(new RibbonTab { Text = "Home" }); ribbon.Backstage.Items.AddRange(first, second);
        host.Controls.Add(ribbon); host.Ribbon = ribbon; host.Show(); Application.DoEvents(); ribbon.Motion.SystemPolicyOverride = true;
        ribbon.IsBackstageOpen = true; ribbon.SettleMotion(); Application.DoEvents();
        nint handle = field.Handle; var parent = outgoing.Parent;
        ribbon.AnimationLevel = level;
        bool painted = false, outgoingVisibleAtPaint = false, outgoingSlotLayered = false;
        byte? incomingOpacityAtPaint = null;
        incoming.FirstVisiblePaint = () =>
        {
            painted = true; outgoingVisibleAtPaint = outgoing.Visible;
            outgoingSlotLayered = (GetWindowLong(parent!.Handle, -20) & 0x80000) != 0;
            if (incoming.Parent is { } slot && GetLayeredWindowAttributes(slot.Handle, 0, out byte alpha, out _))
                incomingOpacityAtPaint = alpha;
        };
        ribbon.Backstage.SelectedPage = second;
        if (backdrop != RibbonWindowBackdrop.None)
        {
            Assert.Equal(backdrop, host.EffectiveBackdrop);
            Assert.True(RibbonDrawingHold.HasOpacity(ribbon.BackstageSurface!.PageArea.Handle));
            incoming.CheckSlideBackground(retainCoveredPixels: true);
            ribbon.BackstageSurface.PageMotion!.SetProgress(.25);
            incoming.CheckSlideBackground(retainCoveredPixels: false);
        }
        Application.DoEvents();
        Assert.True(painted, "The visible incoming page must have a native drawing.");
        Assert.True(outgoingVisibleAtPaint, "Hiding the outgoing page before drawing its replacement exposes the empty page viewport.");
        Assert.Equal(level != RibbonAnimationLevel.None && backdrop == RibbonWindowBackdrop.None, outgoingSlotLayered);
        Assert.Equal(level == RibbonAnimationLevel.None ? (byte?)null : 1, incomingOpacityAtPaint);
        Assert.Equal(255, ((RibbonBackstageSurface.PageSlot)incoming.Parent!).PageOpacity);
        Assert.False(outgoing.Visible); Assert.True(incoming.Visible); Assert.Same(second, ribbon.Backstage.SelectedPage);
        Assert.Equal(handle, field.Handle); Assert.Same(parent, outgoing.Parent); Assert.Equal("Retained outgoing field", field.Text);
        ribbon.SettleMotion(); Assert.False(ribbon.IsAnimating);
    });

    private sealed class PageProbe : Panel
    {
        internal Action? FirstVisiblePaint;
        internal void CheckSlideBackground(bool retainCoveredPixels)
        {
            var slot = Parent!;
            var viewport = slot.Parent!;
            Assert.True(slot.Top < 0);
            using var pixels = new Bitmap(viewport.Width, viewport.Height);
            using var graphics = Graphics.FromImage(pixels);
            graphics.Clear(Color.Magenta);
            using var paint = new PaintEventArgs(graphics, viewport.ClientRectangle);
            InvokePaintBackground(viewport, paint);
            var expected = retainCoveredPixels ? Color.Magenta : viewport.BackColor;
            Assert.Equal(expected.ToArgb(), pixels.GetPixel(10, slot.Bottom - 1).ToArgb());
            Assert.Equal(viewport.BackColor.ToArgb(), pixels.GetPixel(10, slot.Bottom).ToArgb());
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Visible && FirstVisiblePaint is { } observe) { FirstVisiblePaint = null; observe(); }
            base.OnPaint(e);
        }
    }
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint window, int index);
    [DllImport("user32.dll")] private static extern bool GetLayeredWindowAttributes(nint window, nint key, out byte alpha, out uint flags);
}
