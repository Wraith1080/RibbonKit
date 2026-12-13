using RibbonKit.WinForms.Accessibility;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class AccessibilityParityTests
{
    private sealed class Host : Form
    {
        internal readonly RibbonControl Ribbon = new() { AnimationLevel = RibbonAnimationLevel.None, Dock = DockStyle.Top };
        internal readonly RibbonTab Tab = new() { Text = "Home" };
        internal readonly RibbonGroup Group = new() { Text = "Tools" };
        internal RibbonAutomationRoot Root => Ribbon.AutomationRoot;
        internal Host(params RibbonItem[] items)
        {
            ShowInTaskbar = false;
            Width = 1100;
            Group.Items.AddRange(items);
            Tab.Groups.Add(Group);
            Ribbon.Tabs.Add(Tab);
            Controls.Add(Ribbon);
            Show();
            Application.DoEvents();
        }
    }

    [Fact]
    public void Options_and_split_use_real_actions_and_reject_inactive_commands() => FoundationTests.Sta(() =>
    {
        var check = new RibbonCheckBoxItem { Text = "Check", ThreeState = true, AccessibleName = "Label", AccessibleDescription = "Help" };
        var first = new RibbonRadioButtonItem { Text = "First", Checked = true };
        var second = new RibbonRadioButtonItem { Text = "Second" };
        var split = new RibbonSplitButtonItem { Text = "Split", CheckOnClick = true };
        split.Items.Add(new RibbonButtonItem { Text = "Child" });
        using var host = new Host(check, first, second, split);
        var node = host.Root.Node(check);
        Assert.Equal(50002, node.GetPropertyValue(30003));
        Assert.Equal("Label", node.GetPropertyValue(30005));
        Assert.Equal("Help", node.GetPropertyValue(30013));
        Assert.Null(node.GetPatternProvider(10000));
        Assert.Same(node, node.GetPatternProvider(10015));
        int clicks = 0;
        check.Click += (_, _) => clicks++;
        node.Toggle();
        node.Toggle();
        Assert.Equal(2, clicks);
        Assert.Equal(2, node.GetPropertyValue(30086));
        var radio = host.Root.Node(second);
        Assert.Equal(50013, radio.GetPropertyValue(30003));
        Assert.Same(radio, radio.GetPatternProvider(10010));
        radio.Select();
        Assert.True(radio.IsSelected);
        Assert.False(first.Checked);
        var primary = host.Root.Node(split);
        foreach (int pattern in new[] { 10000, 10005, 10015 }) Assert.Same(primary, primary.GetPatternProvider(pattern));
        primary.Invoke();
        Assert.True(split.Checked);
        Assert.Equal(0, primary.ExpandCollapseState);
        primary.Expand();
        Assert.Equal(1, primary.ExpandCollapseState);
        primary.Collapse();
        Assert.True(split.Checked);
        host.Group.Enabled = false;
        Assert.Equal(RibbonNativeProvider.Disabled, radio.NativeProvider.Select());
        host.Group.Enabled = true;
        var other = new RibbonTab { Text = "Other" };
        host.Ribbon.Tabs.Add(other);
        host.Ribbon.SelectedTab = other;
        Assert.Equal(RibbonNativeProvider.Disabled, node.NativeProvider.Toggle());
        Assert.Equal(2, clicks);
    });

    [Fact]
    public void Live_presentations_have_consistent_parents_and_respect_permissions() => FoundationTests.Sta(() =>
    {
        var item = new RibbonCheckBoxItem { Text = "Check", SimplifiedPlacement = RibbonSimplifiedPlacement.Inline };
        using var host = new Host(item);
        var ribbon = host.Ribbon;
        var root = host.Root;
        var copy = new RibbonQuickAccessReference { Source = item, Id = "qat.check" };
        ribbon.QuickAccessItems.Add(copy);
        ribbon.QuickAccessVisible = true;
        ribbon.CanUserCustomizeQuickAccess = false;
        var qat = Assert.Single(root.Children, n => n == root.QuickAccessNode);
        var entry = Assert.Single(qat.Children);
        Assert.Equal("qat.check", entry.GetPropertyValue(30011));
        Assert.Equal("Check", entry.GetPropertyValue(30005));
        Assert.Same(qat, entry.Parent);
        entry.Toggle();
        Assert.True(item.Checked);
        item.Enabled = false;
        Assert.Equal(RibbonNativeProvider.Disabled, entry.NativeProvider.Toggle());
        item.Enabled = true;
        ribbon.QuickAccessVisible = false;
        Assert.DoesNotContain(qat, root.Children);
        Assert.Equal(RibbonNativeProvider.Disabled, entry.NativeProvider.Toggle());
        ribbon.LayoutMode = RibbonLayoutMode.Simplified;
        var tab = root.Node(host.Tab);
        Assert.Same(root.SimplifiedNode, Assert.Single(tab.Children));
        Assert.Contains(root.Node(item), root.SimplifiedNode.Children);
        Assert.Same(root.SimplifiedNode, root.Node(item).Parent);
        var more = root.Node(ribbon.Simplified.More);
        more.Expand();
        Assert.Equal(1, more.ExpandCollapseState);
        ribbon.IsSimplifiedRibbonEnabled = false;
        Assert.Null(ribbon.Popups.Top);
        Assert.Equal(RibbonNativeProvider.Disabled, more.NativeProvider.Expand());
        Assert.Same(root.Node(host.Group), Assert.Single(tab.Children));
        var minimize = root.MinimizeNode;
        Assert.Contains(minimize, root.Children);
        minimize.Toggle();
        Assert.True(ribbon.IsMinimized);
        Assert.Empty(tab.Children);
        tab.Expand();
        var popup = Assert.IsType<RibbonPopupSurface>(ribbon.Popups.Top);
        Assert.Contains(popup.AutomationRoot.Children, child => child.Element == item);
        tab.Collapse();
        Assert.Null(ribbon.Popups.Top);
        ribbon.CanUserMinimizeRibbon = false;
        Assert.DoesNotContain(minimize, root.Children);
        Assert.Equal(RibbonNativeProvider.Disabled, minimize.NativeProvider.Toggle());
        Assert.True(ribbon.IsMinimized);
    });

    [Fact]
    public void Modal_and_contextual_changes_remove_unavailable_providers() => FoundationTests.Sta(() =>
    {
        using var host = new Host(new RibbonButtonItem { Text = "Action" });
        var tab = new RibbonTab { Text = "Review", IsModal = true, CanClose = true };
        var contextual = new RibbonTab { Text = "Context", IsContextual = true, Visible = false };
        host.Ribbon.Tabs.AddRange(tab, contextual);
        var root = host.Root;
        Assert.DoesNotContain(root.Node(contextual), root.TabsNode.Children);
        contextual.Visible = true;
        root.Node(contextual).Select();
        Assert.True(root.Node(contextual).IsSelected);
        Assert.True(host.Ribbon.EnterModal(tab));
        Assert.Same(tab, Assert.Single(root.TabsNode.Children).Element);
        Assert.Equal(RibbonNativeProvider.Disabled, root.Node(contextual).NativeProvider.Select());
        Assert.Single(root.Children, n => n.Target?.Kind == TargetKind.ModalClose).Invoke();
        Assert.False(host.Ribbon.IsModal);
    });

    [Fact]
    public void Value_uses_live_editor_and_honors_limits_read_only_and_disabled() => FoundationTests.Sta(() =>
    {
        var text = new RibbonTextBoxItem { Text = "Name", MaxLength = 5 };
        var combo = new RibbonComboBoxItem { Text = "Type", IsEditable = true };
        combo.Items.AddRange("One", "Two");
        using var host = new Host(text, combo);
        var node = host.Root.Node(text);
        Assert.Same(node, node.GetPatternProvider(10002));
        Assert.Equal(0, node.NativeProvider.SetValue("abc"));
        Assert.Equal("abc", text.Value);
        Assert.Equal("abc", host.Ribbon.Editors.EditorFor(text)!.Text);
        Assert.Equal(RibbonNativeProvider.InvalidArgument, node.NativeProvider.SetValue("123456"));
        text.ReadOnly = true;
        Assert.Equal(RibbonNativeProvider.InvalidOperation, node.NativeProvider.SetValue("x"));
        Assert.Equal("abc", node.GetPropertyValue(30045));
        var chooser = host.Root.Node(combo);
        Assert.Equal(0, chooser.NativeProvider.SetValue("Other"));
        Assert.Equal("Other", combo.Value);
        chooser.Expand();
        Assert.True(combo.IsDropDownOpen);
        chooser.Collapse();
        Assert.False(combo.IsDropDownOpen);
        combo.IsEditable = false;
        Assert.Equal(true, chooser.GetPropertyValue(30046));
        combo.Enabled = false;
        Assert.Equal(RibbonNativeProvider.Disabled, chooser.NativeProvider.SetValue("One"));
    });

    [Fact]
    public void Header_and_body_scroll_independently_and_clamp_percent() => FoundationTests.Sta(() =>
    {
        using var host = new Host(Enumerable.Range(0, 18).Select(i => new RibbonButtonItem { Text = "Command " + i }).ToArray());
        host.Group.CanResize = false;
        for (int i = 0; i < 12; i++) host.Ribbon.Tabs.Add(new RibbonTab { Text = "Extra tab " + i });
        host.Width = 420;
        var header = host.Root.TabsNode;
        Assert.Same(header, header.GetPatternProvider(10004));
        Assert.Same(host.Root, host.Root.GetPatternProvider(10004));
        var previous = Assert.Single(host.Root.Children, n => n.ScrollButton == TargetKind.TabBack);
        var next = Assert.Single(host.Root.Children, n => n.ScrollButton == TargetKind.TabNext);
        Assert.False(previous.Enabled);
        Assert.True(next.Enabled);
        Assert.Equal(0, header.NativeProvider.SetScrollPercent(100, -1));
        Assert.True(previous.Enabled);
        Assert.False(next.Enabled);
        Assert.Equal(100d, header.GetPropertyValue(30053));
        Assert.Equal(0d, host.Root.GetPropertyValue(30053));
        Assert.Equal(0, host.Root.NativeProvider.Scroll(3, 2));
        Assert.True(host.Root.ScrollRange.Offset > 0);
        Assert.Equal(RibbonNativeProvider.InvalidArgument, header.NativeProvider.SetScrollPercent(101, -1));
        Assert.Equal(RibbonNativeProvider.InvalidOperation, header.NativeProvider.Scroll(2, 3));
        Assert.Equal(100d, header.GetPropertyValue(30053));
    });

    [Fact]
    public void Gallery_selection_uses_the_current_fragment_and_commits_once() => FoundationTests.Sta(() =>
    {
        var gallery = new RibbonGalleryItem { Text = "Colors", IsInRibbon = true, InRibbonColumnCount = 2 };
        var tiles = Enumerable.Range(0, 6).Select(i => new RibbonGalleryTile { Text = "Tile " + i }).ToArray();
        gallery.Items.AddRange(tiles);
        using var host = new Host(gallery);
        int commits = 0;
        gallery.SelectionCommitted += (_, _) => commits++;
        var list = host.Root.Node(gallery);
        Assert.Same(list, list.GetPatternProvider(10001));
        Assert.Equal(6, list.Children.Count);
        var tile = list.Children.Last();
        Assert.Same(list, tile.SelectionContainer);
        Assert.Equal(0, list.NativeProvider.SetScrollPercent(-1, 100));
        tile.SetFocus();
        Assert.False(tile.ScreenBounds.IsEmpty);
        Assert.Same(tile, host.Root.GetFocus());
        tile.Select();
        Assert.Same(tile, Assert.Single(list.GetSelection()));
        list.Expand();
        var popup = Assert.IsType<RibbonPopupSurface>(host.Ribbon.Popups.Top).AutomationRoot;
        var choice = popup.Node(tiles[0]);
        Assert.Contains(choice, popup.Children);
        Assert.Same(popup, choice.SelectionContainer);
        Assert.Same(popup.Node(tiles[^1]), Assert.Single(popup.GetSelection()));
        Assert.Equal(RibbonNativeProvider.Disabled, tile.NativeProvider.Select());
        choice.Select();
        Assert.Equal(2, commits);
        Assert.Null(host.Ribbon.Popups.Top);
        Assert.Same(tiles[0], gallery.SelectedItem);
        Assert.Equal(RibbonNativeProvider.InvalidOperation, tile.NativeProvider.AddToSelection());
        Assert.Equal(0, list.Children[0].NativeProvider.RemoveFromSelection());
        Assert.Empty(list.GetSelection());
        Assert.Equal(RibbonNativeProvider.Unavailable, choice.NativeProvider.Select());
    });

    [Fact]
    public void Quick_access_overflow_preserves_split_state_and_stale_rows_cannot_execute() => FoundationTests.Sta(() =>
    {
        var split = new RibbonSplitButtonItem { Text = "Pin", CheckOnClick = true };
        split.Items.Add(new RibbonButtonItem { Text = "Option" });
        using var host = new Host(split);
        var ribbon = host.Ribbon;
        ribbon.QuickAccessVisible = true;
        ribbon.QuickAccessMaxWidth = 28;
        var reference = new RibbonQuickAccessDropDownReference { Source = split };
        ribbon.QuickAccessItems.Add(reference);
        var overflow = Assert.Single(host.Root.QuickAccessNode.Children);
        Assert.Equal("ribbon.qat.more", overflow.GetPropertyValue(30011));
        Assert.Equal(0, overflow.NativeProvider.Expand());
        var popup = Assert.IsType<RibbonPopupSurface>(ribbon.Popups.Top);
        var row = Assert.Single(popup.AutomationRoot.Children);
        Assert.Same(reference, row.Element);
        row.Toggle();
        Assert.True(split.Checked);
        Assert.Same(popup, ribbon.Popups.Top);
        row.Expand();
        Assert.True(reference.IsDropDownOpen);
        Assert.True(split.Checked);
        row.Collapse();
        Assert.Same(row, popup.AutomationRoot.GetFocus());
        overflow.Collapse();
        Assert.Equal(RibbonNativeProvider.Unavailable, row.NativeProvider.Invoke());
        Assert.True(split.Checked);
    });

    [Fact]
    public void Application_menu_mixed_state_and_disabled_action_use_the_native_bridge() => FoundationTests.Sta(() =>
    {
        using var host = new Host();
        var ribbon = host.Ribbon;
        ribbon.FileMenu.Visible = true;
        var item = new RibbonCheckBoxItem { Text = "Check", AccessibleName = "Setting", AccessibleDescription = "Details",
            CheckState = CheckState.Indeterminate, Enabled = false };
        ribbon.FileMenu.Items.Add(item);
        host.Root.Node(ribbon.FileMenu).Expand();
        var popup = Assert.IsType<RibbonPopupSurface>(ribbon.Popups.Top);
        var row = popup.AccessibilityObject.GetChild(0)!;
        Assert.Equal("Setting", row.Name);
        Assert.Equal("Details", row.Description);
        Assert.True(row.State.HasFlag(AccessibleStates.Mixed | AccessibleStates.Unavailable));
        row.DoDefaultAction();
        Assert.Equal(CheckState.Indeterminate, item.CheckState);
    });
}
