using System.CodeDom;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using RibbonKit.WinForms.Design;
using RibbonKit.WinForms.Design.Client;
using RibbonKit.WinForms.Design.Protocol;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class GroupLauncherTests
{
    [Theory]
    [InlineData(96)]
    [InlineData(120)]
    [InlineData(144)]
    [InlineData(192)]
    public void Launcher_glyph_uses_the_active_palette_at_rest_and_in_command_states(int dpi) => FoundationTests.Sta(() =>
    {
        using var renderer = new RibbonOffice2024Renderer();
        using var launcher = new RibbonGroupLauncherItem();
        int side = RibbonLayoutEngine.Scale(24, dpi);
        using var image = new Bitmap(side, side);
        using var graphics = Graphics.FromImage(image);
        foreach (var preset in Enum.GetValues<RibbonBuiltInTheme>())
        foreach (bool dark in new[] { false, true })
        {
            var theme = RibbonThemes.GetPalette(preset, dark);
            var caption = theme.BodyAppearance?.GroupPanel is { LabelForeground.IsEmpty: false } panel ? panel.LabelForeground : theme.SecondaryText;
            var context = new RibbonPaintContext(graphics, new(Point.Empty, image.Size), theme, SystemFonts.MessageBoxFont!, dpi);
            launcher.Enabled = true;
            Verify(context, caption);
            Verify(context with { Hot = true }, theme.Foreground);
            Verify(context with { Pressed = true }, theme.Foreground);
            launcher.Enabled = false;
            Verify(context with { Hot = true }, theme.DisabledColor);
        }

        void Verify(RibbonPaintContext context, Color expected)
        {
            graphics.Clear(context.Theme.Surface);
            renderer.DrawItem(context, launcher, RibbonItemSize.Small, menu: false);
            int diagonalInterior = side / 2 + 1;
            Assert.Equal(expected.ToArgb(), image.GetPixel(diagonalInterior, diagonalInterior).ToArgb());
        }
    });

    [Fact]
    public void Launcher_svg_can_follow_the_group_caption_or_keep_its_authored_color() => FoundationTests.Sta(() =>
    {
        const string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 12 12\"><rect width=\"12\" height=\"12\" fill=\"#FF0000\"/></svg>";
        var theme = RibbonThemes.Office2024Light with { BodyAppearance = new() { GroupPanel = new() { LabelForeground = Color.Teal } } };
        using var renderer = new RibbonOffice2024Renderer();
        using var launcher = new RibbonGroupLauncherItem();
        using var image = new Bitmap(24, 24);
        using var graphics = Graphics.FromImage(image);
        var context = new RibbonPaintContext(graphics, new(Point.Empty, image.Size), theme, SystemFonts.MessageBoxFont!, 96);
        launcher.Icon = new RibbonSvgIcon(svg, true);
        renderer.DrawItem(context, launcher, RibbonItemSize.Small, menu: false);
        Assert.Equal(Color.Teal.ToArgb(), image.GetPixel(12, 12).ToArgb());
        launcher.Icon = new RibbonSvgIcon(svg, false);
        renderer.DrawItem(context, launcher, RibbonItemSize.Small, menu: false);
        Assert.Equal(Color.Red.ToArgb(), image.GetPixel(12, 12).ToArgb());
    });

    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2024Light)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue)]
    public void Launcher_tracks_the_caption_alignment_direction_and_group_state(RibbonBuiltInTheme theme) => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl { Width = 900, BuiltInTheme = theme };
        var tab = new RibbonTab();
        var group = new RibbonGroup { Text = "Formatting" };
        var command = new RibbonButtonItem { Text = "Bold" };
        var launcher = new RibbonGroupLauncherItem { KeyTip = "FO" };
        group.Items.Add(command); tab.Groups.Add(group); ribbon.Tabs.Add(tab);
        int clicks = 0; launcher.Click += (_, _) => clicks++;
        Assert.Throws<ArgumentException>(() => group.Items.Add(launcher));
        group.DialogLauncher = launcher;
        Assert.Throws<InvalidOperationException>(() => new RibbonGroup().DialogLauncher = launcher);
        var leftToRight = Target();
        Assert.Equal(RibbonLocalization.GetString("GroupDialogLauncher"), RibbonScreenTipLayout.TitleFor(launcher));
        var slot = ribbon.Snapshot.Groups.Single();
        var caption = RibbonGroupPanelMetrics.CaptionBounds(slot.Bounds, ribbon.Font, ribbon.DeviceDpi);
        using var bitmap = new Bitmap(slot.Frame.Right, slot.Frame.Bottom);
        using var graphics = Graphics.FromImage(bitmap);
        using var painter = new CaptionRecordingRenderer();
        painter.DrawGroup(new(graphics, slot.Bounds, ribbon.Theme, ribbon.Font, ribbon.DeviceDpi)
            { GroupFrameBounds = slot.Frame, GroupCaptionBounds = caption }, group, collapsed: false);
        Assert.False(painter.Label.IsEmpty);
        Assert.InRange((leftToRight.Bounds.Top + leftToRight.Bounds.Bottom) - (painter.Label.Top + painter.Label.Bottom), -1, 1);
        Assert.True(caption.Contains(leftToRight.Bounds));
        Assert.False(leftToRight.Bounds.IntersectsWith(ribbon.Snapshot.Targets.Single(target => target.Element == command).Bounds));
        Assert.True(leftToRight.Bounds.Left >= slot.Bounds.Left + slot.Bounds.Width / 2);
        Assert.Equal("FO", leftToRight.PreferredKeyTip);
        ribbon.RightToLeft = RightToLeft.Yes;
        Assert.Equal(RibbonDirection.Mirror(leftToRight.Bounds, ribbon.ClientRectangle), Target().Bounds);
        ribbon.Activate(Target()); Assert.Equal(1, clicks);
        group.Enabled = false;
        Assert.False(Target().Enabled);
        ribbon.Activate(Target()); Assert.Equal(1, clicks);
        launcher.Visible = false;
        Assert.DoesNotContain(ribbon.Snapshot.Targets, target => target.Element == launcher);
        launcher.Dispose(); Assert.Null(group.DialogLauncher);

        RibbonTarget Target() => ribbon.Snapshot.Targets.Single(target => target.Element == launcher);
    });

    [Theory]
    [InlineData(RibbonLayoutMode.Classic)]
    [InlineData(RibbonLayoutMode.Simplified)]
    public void A_full_group_surface_exposes_the_same_launcher_below_its_commands(RibbonLayoutMode mode) => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl { LayoutMode = mode, Width = 240 };
        var tab = new RibbonTab();
        var launcher = new RibbonGroupLauncherItem();
        var group = new RibbonGroup { Text = "Formatting", DialogLauncher = launcher };
        var button = new RibbonButtonItem { Text = "Bold" };
        group.Items.AddRange(button, new RibbonButtonItem(), new RibbonButtonItem(), new RibbonButtonItem(), new RibbonButtonItem());
        tab.Groups.Add(group); ribbon.Tabs.Add(tab);
        Assert.DoesNotContain(ribbon.Snapshot.Targets, target => target.Element == launcher);
        using var popup = new RibbonPopupSurface(ribbon, group, new(1200, 800));
        var target = Assert.Single(popup.KeyTipTargets(), target => target.Element == launcher);
        Assert.True(target.Bounds.Top >= popup.Targets.Where(t => t.Element != launcher).Max(t => t.Bounds.Bottom));
        Assert.False(target.VisibleBounds.IsEmpty);
        int clicks = 0; launcher.Click += (_, _) => clicks++;
        ribbon.Activate(target, popup);
        Assert.Equal(1, clicks);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_designer_commits_and_undoes_a_named_selectable_click_component(bool remove) => FoundationTests.Sta(() =>
    {
        using var surface = new DesignSurface(typeof(Form));
        var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
        var ribbon = (RibbonControl)host.CreateComponent(typeof(RibbonControl), "ribbon");
        ribbon.Width = 800;
        var tab = (RibbonTab)host.CreateComponent(typeof(RibbonTab), "homeTab"); ribbon.Tabs.Add(tab);
        var group = (RibbonGroup)host.CreateComponent(typeof(RibbonGroup), "formatGroup"); tab.Groups.Add(group);
        group.Text = "Formatting";
        var selection = (ISelectionService)surface.GetService(typeof(ISelectionService))!;
        using var picking = new RibbonDesignSelection(ribbon, selection);
        const string name = "ribbonDialogLauncher1";
        if (remove) group.DialogLauncher = (RibbonGroupLauncherItem)host.CreateComponent(typeof(RibbonGroupLauncherItem), name);
        ((IServiceContainer)surface.GetService(typeof(IServiceContainer))!).AddService(typeof(ComponentSerializationService), new CodeDomComponentSerializationService(host));
        using var undo = new Recorder(host);
        selection.SetSelectedComponents(new[] { group });
        var draft = RibbonDesignCommitter.Read(ribbon, host);
        if (remove) draft.Nodes.Single(node => node.Kind == "Group").Children.Clear();
        else
        {
            using var dialog = new RibbonEditorDialog(draft, _ => null);
            var tree = (TreeView)dialog.Controls.Find("StructureTree", true).Single(); _ = tree.Handle;
            var tools = (ToolStrip)dialog.Controls.Find("StructureTools", true).Single();
            var add = (ToolStripDropDownButton)tools.Items["Add"]!;
            add.DropDownItems["AddDialogLauncher"]!.PerformClick();
            Assert.Null(add.DropDownItems["AddDialogLauncher"]);
            Assert.Null(group.DialogLauncher);
        }
        Assert.True(RibbonDesignCommitter.Apply(ribbon, host, draft));
        Verify(!remove);
        undo.Toggle(); Verify(remove);
        undo.Toggle(); Verify(!remove);

        void Verify(bool exists)
        {
            if (!exists) { Assert.Null(group.DialogLauncher); Assert.Null(host.Container.Components[name]); return; }
            var launcher = Assert.IsType<RibbonGroupLauncherItem>(host.Container.Components[name]);
            Assert.Same(launcher, group.DialogLauncher);
            if (!remove) { picking.SelectDraft(draft); Assert.Same(launcher, selection.PrimarySelection); }
            int clicks = 0; EventHandler handler = (_, _) => clicks++;
            launcher.Click += handler;
            var target = Assert.Single(ribbon.Snapshot.Targets, target => target.Element == launcher);
            Assert.True(picking.SelectAt(new(target.Bounds.Left + 2, target.Bounds.Top + 2)));
            Assert.Same(launcher, selection.PrimarySelection);
            Assert.Equal(target.VisibleBounds, picking.SelectionBounds(launcher));
            Assert.Equal(nameof(launcher.Click), TypeDescriptor.GetDefaultEvent(launcher)!.Name);
            Assert.Equal(0, clicks); launcher.Click -= handler;

            var serializerManager = new DesignerSerializationManager(host);
            using var session = serializerManager.CreateSession();
            var manager = (IDesignerSerializationManager)serializerManager;
            manager.Context.Push(new CodeTypeDeclaration("LauncherForm"));
            manager.Context.Push(new RootContext(new CodeThisReferenceExpression(), host.RootComponent));
            manager.SetName(group, "formatGroup"); manager.SetName(launcher, name);
            var serializer = (CodeDomSerializer)manager.GetSerializer(typeof(RibbonGroup), typeof(CodeDomSerializer))!;
            var assignment = Assert.Single(serializer.SerializeMember(manager, group, TypeDescriptor.GetProperties(group)[nameof(group.DialogLauncher)]!)
                .OfType<CodeAssignStatement>(), statement => statement.Left is CodePropertyReferenceExpression { PropertyName: nameof(group.DialogLauncher) });
            Assert.Equal(name, Assert.IsType<CodeFieldReferenceExpression>(assignment.Right).FieldName);
            Assert.Empty(serializerManager.Errors.Cast<object>());
        }
    });

    private sealed class CaptionRecordingRenderer : RibbonOffice2024Renderer
    {
        internal Rectangle Label { get; private set; }
        public override void DrawText(RibbonPaintContext context, string text, Color color, TextFormatFlags flags) => Label = context.Bounds;
    }

    private sealed class Recorder(IServiceProvider services) : UndoEngine(services)
    {
        private readonly List<UndoUnit> _units = [];
        internal void Toggle() => Assert.Single(_units).Undo();
        protected override void AddUndoUnit(UndoUnit unit) => _units.Add(unit);
    }
}
