using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class RibbonScrollInputTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Horizontal_wheel_targets_the_region_under_the_pointer_without_moving_document_focus(bool rtl) => FoundationTests.Sta(() =>
    {
        using var fixture = new Fixture(rtl);
        var ribbon = fixture.Ribbon;
        var document = new TextBox { Dock = DockStyle.Bottom };
        fixture.Form.Controls.Add(document);
        document.Focus();
        using var filter = new RibbonInputFilter(ribbon);

        var tab = Center(ribbon.Snapshot.TabViewport);
        var body = Center(ribbon.Snapshot.BodyViewport);
        int originalTab = fixture.TabX, originalBody = fixture.CommandX;
        int forward = rtl ? -7 : 7;
        int pixels = RibbonLayoutEngine.Scale(forward, ribbon.DeviceDpi);

        // Resolve the synthetic screen point inside this form even when another
        // desktop window covers it. Keep native child hit testing and routing.
        ribbon.WheelWindowFromPointOverride = screen =>
            fixture.Form.GetChildAtPoint(fixture.Form.PointToClient(screen))?.Handle ?? 0;

        var fromDocument = Wheel(document, ribbon.PointToScreen(tab), forward, RibbonScrollInput.MouseHorizontalWheel);
        Assert.True(filter.PreFilterMessage(ref fromDocument));
        Assert.Equal(originalTab - pixels, fixture.TabX);
        Assert.Equal(originalBody, fixture.CommandX);

        var overBody = Wheel(document, ribbon.PointToScreen(body), forward, RibbonScrollInput.PointerHorizontalWheel);
        Assert.True(filter.PreFilterMessage(ref overBody));
        Assert.Equal(originalTab - pixels, fixture.TabX);
        Assert.Equal(originalBody - pixels, fixture.CommandX);
        Assert.Same(document, fixture.Form.ActiveControl);
        Assert.Same(fixture.Home, ribbon.SelectedTab);

        var backward = Wheel(ribbon, ribbon.PointToScreen(body), -forward, RibbonScrollInput.MouseHorizontalWheel);
        SendMessage(ribbon.Handle, backward.Msg, backward.WParam, backward.LParam);
        Assert.Equal(originalBody, fixture.CommandX);
        var outside = Wheel(document, document.PointToScreen(Center(document.ClientRectangle)), forward, RibbonScrollInput.MouseHorizontalWheel);
        Assert.False(filter.PreFilterMessage(ref outside));
        Assert.Equal(originalTab - pixels, fixture.TabX);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Pan_keeps_its_origin_region_and_clears_a_pressed_command_before_release(bool rtl) => FoundationTests.Sta(() =>
    {
        using var fixture = new Fixture(rtl);
        var ribbon = fixture.Ribbon;
        int calls = 0;
        fixture.Command.Click += (_, _) => calls++;
        var command = ribbon.Snapshot.Targets.Single(t => ReferenceEquals(t.Element, fixture.Command));
        var at = Center(command.VisibleBounds);
        int movement = rtl ? 32 : -32;
        int originalTab = fixture.TabX, originalBody = fixture.CommandX;
        SendMessage(ribbon.Handle, 0x201, 1, Packed(at));
        Assert.True(ribbon.TouchPan.Start(ribbon.PointToScreen(at)));
        ribbon.TouchPan.Move(ribbon.PointToScreen(new(at.X + movement, at.Y)));
        SendMessage(ribbon.Handle, 0x202, 0, Packed(new(at.X + movement, at.Y)));
        Assert.Equal(0, calls);

        ribbon.TouchPan.Move(ribbon.PointToScreen(new(at.X + 2 * movement, fixture.Ribbon.Snapshot.TabViewport.Top)));
        Assert.Equal(originalTab, fixture.TabX);
        Assert.Equal(originalBody + 2 * movement, fixture.CommandX);
        ribbon.TouchPan.Reset();

        var tab = Center(ribbon.Snapshot.TabViewport);
        Assert.True(ribbon.TouchPan.Start(ribbon.PointToScreen(tab)));
        ribbon.TouchPan.Move(ribbon.PointToScreen(new(tab.X + movement, at.Y)));
        Assert.Equal(originalTab + movement, fixture.TabX);
        Assert.Equal(originalBody + 2 * movement, fixture.CommandX);
        ribbon.TouchPan.Reset();

        at = Center(ribbon.Snapshot.Targets.Single(t => ReferenceEquals(t.Element, fixture.Command)).VisibleBounds);
        SendMessage(ribbon.Handle, 0x201, 1, Packed(at));
        SendMessage(ribbon.Handle, 0x202, 0, Packed(at));
        Assert.Equal(1, calls);
    });

    [Fact]
    public void Minimized_tab_body_handles_horizontal_wheel_and_touch_pan_in_its_own_viewport() => FoundationTests.Sta(() =>
    {
        using var fixture = new Fixture();
        var ribbon = fixture.Ribbon;
        ribbon.IsMinimized = true;
        ribbon.Activate(ribbon.Snapshot.Targets.Single(t => ReferenceEquals(t.Element, fixture.Home)));
        var popup = Assert.IsType<RibbonPopupSurface>(ribbon.Popups.Top);
        int X() => popup.Targets.Single(t => ReferenceEquals(t.Element, fixture.Command)).Bounds.X;
        int original = X();
        int header = fixture.TabX;
        var screen = popup.PointToScreen(Center(popup.BodyLayout!.BodyViewport));
        var wheel = Wheel(popup, screen, 15, RibbonScrollInput.MouseHorizontalWheel);
        SendMessage(popup.Handle, wheel.Msg, wheel.WParam, wheel.LParam);
        int afterWheel = original - RibbonLayoutEngine.Scale(15, ribbon.DeviceDpi);
        Assert.Equal(afterWheel, X());
        Assert.True(popup.TouchPan.Start(screen));
        popup.TouchPan.Move(new(screen.X - 26, screen.Y));
        Assert.Equal(afterWheel - 26, X());
        Assert.Equal(header, fixture.TabX);
        Assert.Same(popup, ribbon.Popups.Top);
        Assert.True(ribbon.IsMinimized);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Tall_command_and_quick_access_menus_pan_vertically_by_pixels(bool quickAccess) => FoundationTests.Sta(() =>
    {
        using var fixture = new Fixture();
        var ribbon = fixture.Ribbon;
        ribbon.QuickAccessVisible = quickAccess;
        ribbon.QuickAccessMaxWidth = RibbonQuickAccess.ButtonWidth;
        using var menu = new RibbonDropDownItem();
        for (int index = 0; index < 28; index++)
        {
            var item = new RibbonButtonItem { Text = $"Command {index}" };
            if (quickAccess) ribbon.QuickAccessItems.Add(item);
            else menu.Items.Add(item);
        }
        var owner = quickAccess ? (RibbonElement)ribbon.QuickAccessOverflow : menu;
        using var popup = new RibbonPopupSurface(ribbon, owner, new(275, 220)) { Location = new(2, 230) };
        fixture.Form.Controls.Add(popup);
        Application.DoEvents();
        var viewport = quickAccess ? popup.OverflowViewport : popup.ClientRectangle;
        var screen = popup.PointToScreen(Center(viewport));
        int before = popup.Targets[0].Bounds.Top;
        Assert.True(popup.TouchPan.Start(screen));
        popup.TouchPan.Move(new(screen.X + 22, screen.Y - 35));
        Assert.Equal(before - 35, popup.Targets[0].Bounds.Top);
        popup.TouchPan.Move(new(screen.X + 22, screen.Y + 48));
        Assert.Equal(before, popup.Targets[0].Bounds.Top);
    });

    private sealed class Fixture : IDisposable
    {
        internal Form Form { get; } = new()
        {
            ClientSize = new(430, 570), TopMost = true, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual
        };
        internal RibbonControl Ribbon { get; }
        internal RibbonTab Home { get; } = new() { Text = "A wide Home tab" };
        internal RibbonButtonItem Command { get; } = new() { Text = "First wide command", SizePolicy = RibbonSizePolicy.Fixed(RibbonItemSize.Large) };
        internal int TabX => Ribbon.Snapshot.Targets.Single(t => ReferenceEquals(t.Element, Home)).Bounds.X;
        internal int CommandX => Ribbon.Snapshot.Targets.Single(t => ReferenceEquals(t.Element, Command)).Bounds.X;

        internal Fixture(bool rtl = false)
        {
            Ribbon = new RibbonControl { Dock = DockStyle.Top, QuickAccessVisible = false, RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No };
            Ribbon.Tabs.Add(Home);
            for (int index = 0; index < 12; index++)
            {
                Ribbon.Tabs.Add(new RibbonTab { Text = $"An overflowing ribbon tab {index}" });
                var group = new RibbonGroup { Text = $"Group {index}", CanResize = false };
                group.Items.Add(index == 0 ? Command : new RibbonButtonItem { Text = $"A wide command in group {index}" });
                Home.Groups.Add(group);
            }
            Form.Controls.Add(Ribbon);
            var work = Screen.FromPoint(Point.Empty).WorkingArea;
            Form.Location = new(Math.Max(work.Left, work.Right - Form.Width - 24), Math.Max(work.Top, work.Bottom - Form.Height - 24));
            Form.Show();
            Form.Activate();
            Application.DoEvents();
        }

        public void Dispose() => Form.Dispose();
    }

    private static Message Wheel(Control recipient, Point screen, int delta, int message) =>
        Message.Create(recipient.Handle, message, (nint)(delta << 16), Packed(screen));
    private static Point Center(Rectangle bounds) => new(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
    private static nint Packed(Point point) => (nint)((point.Y << 16) | (point.X & 0xffff));
    [DllImport("user32.dll")] private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);
}
