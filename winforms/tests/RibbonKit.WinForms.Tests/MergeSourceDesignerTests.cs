using System.CodeDom;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using RibbonKit.WinForms.Design;
using RibbonKit.WinForms.Design.Client;
using RibbonKit.WinForms.Design.Protocol;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class MergeSourceDesignerTests
{
    [Fact]
    public void Standalone_draft_groups_exact_targets_and_selects_the_nested_commands_tab() => FoundationTests.Sta(() =>
    {
        using var host = new DesignerAuthoringTests.Host();
        using var source = new RibbonMergeSource();
        source.Tabs.Add(new RibbonTab { Id = "mdi.window", Text = "Document" });
        var notes = AddGroup(source, "Notes", "mdi.window", "Window", 2);
        var review = AddGroup(source, "Review", "mdi.window", "", -1);
        AddGroup(source, "Other case", "MDI.window", "", 0);
        AddGroup(source, "Draft group", "", "", 0);
        var command = new RibbonButtonItem { Text = "Review note", Icon = new RibbonSvgIcon("stock:note", true) };
        review.Group.Items.Add(command);
        int clicks = 0;
        command.Click += (_, _) => clicks++;
        var draft = RibbonMergeSourceSnapshot.Deserialize(RibbonMergeSourceCommitter.Read(source, host, artwork: true).Serialize());
        draft.SelectionKey = draft.Contributions[1].Children[0].Children[0].Key;
        var artwork = new List<Image>();
        using var probe = RibbonMergeSourcePreviewRenderer.Build(draft, artwork);
        Assert.Equal(new[] { "Document", "Window", "MDI.window", "Unassigned" }, probe.Tabs.Select(tab => tab.Text));
        Assert.Equal(new[] { "Review", "Notes" }, probe.Tabs[1].Groups.Select(group => group.Text));
        Assert.Same(probe.Tabs[1], probe.DesignPreviewTab);
        var previewCommand = (RibbonButtonItem)Assert.Single(probe.Tabs[1].Groups[0].Items);
        Assert.NotSame(command, previewCommand);
        Assert.IsType<RibbonSvgIcon>(previewCommand.Icon);
        previewCommand.PerformClick();
        Assert.Equal(0, clicks);
        Assert.Empty(artwork);

        Set(draft.Contributions[1], "TargetTabId", "");
        using var moved = RibbonMergeSourcePreviewRenderer.Build(draft, artwork);
        Assert.Equal("Unassigned", moved.DesignPreviewTab!.Text);
        Assert.Contains(moved.DesignPreviewTab.Groups, group => group.Text == "Review");
        Assert.Equal("mdi.window", review.TargetTabId);
        Assert.Equal("Window", notes.PreviewTabLabel);
        Assert.StartsWith("iVBOR", RibbonMergeSourcePreviewRenderer.Render(draft));
    });

    [Fact]
    public void Cancel_noop_and_stale_drafts_leave_the_source_and_its_bindings_intact() => FoundationTests.Sta(() =>
    {
        using var host = new DesignerAuthoringTests.Host();
        using var source = new RibbonMergeSource();
        var contribution = AddGroup(source, "Notes", "mdi.window", "Window", 0);
        var command = new RibbonButtonItem { Text = "Append" };
        contribution.Group.Items.Add(command);
        using var input = new TextBox();
        var binding = new Binding("Enabled", input, "Enabled");
        command.DataBindings.Add(binding);
        var draft = RibbonMergeSourceCommitter.Read(source, host);
        Assert.False(RibbonMergeSourceCommitter.Apply(source, host, draft));
        using var dialog = new RibbonMergeSourceDialog(draft, true, _ => throw new InvalidOperationException("Cancel must not apply"), _ => "");
        Set(draft.Contributions[0].Children[0], "Text", "Draft only");
        dialog.DialogResult = DialogResult.Cancel;
        Assert.Equal(0, host.Transactions);
        Assert.Equal("Notes", contribution.Group.Text);
        contribution.Order = 1;
        Assert.Throws<ArgumentException>(() => RibbonMergeSourceCommitter.Apply(source, host, draft));
        Assert.Same(binding, command.DataBindings[0]);
        Assert.Equal(0, host.Transactions);
    });

    [Fact]
    public void Dialog_adds_and_reorders_contributions_and_selects_the_preview_from_a_command() => FoundationTests.Sta(() =>
    {
        using var host = new DesignerAuthoringTests.Host();
        using var source = new RibbonMergeSource();
        AddGroup(source, "Notes", "mdi.window", "Window", 0);
        var draft = RibbonMergeSourceCommitter.Read(source, host, artwork: true);
        using var dialog = new RibbonMergeSourceDialog(draft, true, _ => throw new InvalidOperationException("Cancel must not apply"),
            RibbonMergeSourcePreviewRenderer.Render);
        var tree = (TreeView)dialog.Controls.Find("StructureTree", true).Single();
        var tools = (ToolStrip)dialog.Controls.Find("StructureTools", true).Single();
        var properties = (PropertyGrid)dialog.Controls.Find("ComponentProperties", true).Single();
        var add = (ToolStripDropDownButton)tools.Items["Add"]!;
        _ = tree.Handle;
        tree.SelectedNode = tree.Nodes[1];
        add.DropDownItems.Cast<ToolStripItem>().Single(item => item.Text == "Group contribution").PerformClick();
        var review = draft.Contributions[1];
        var selected = properties.SelectedObject!;
        var descriptors = TypeDescriptor.GetProperties(selected);
        descriptors["TargetTabId"]!.SetValue(selected, "mdi.window");
        descriptors["Text"]!.SetValue(selected, "Review");
        tools.Items["MoveUp"]!.PerformClick();
        Assert.Same(review, draft.Contributions[0]);
        add.DropDownItems.Cast<ToolStripItem>().Single(item => item.Text == "Button").PerformClick();
        Assert.Equal(review.Children[0].Children[0].Key, draft.SelectionKey);
        dialog.RefreshPreview();
        var picture = (PictureBox)dialog.Controls.Find("RibbonPreviewImage", true).Single();
        Assert.NotNull(picture.Image);
        tools.Items["Remove"]!.PerformClick();
        Assert.Empty(review.Children[0].Children);
        dialog.DialogResult = DialogResult.Cancel;
        Assert.Equal("Notes", Assert.Single(source.Groups).Group.Text);
        Assert.Equal(0, host.Transactions);
    });

    [Fact]
    public void One_undo_redo_round_trips_owned_group_and_retains_command_binding_and_handler() => FoundationTests.Sta(() =>
    {
        using var surface = new DesignSurface(typeof(Form));
        var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
        var source = (RibbonMergeSource)host.CreateComponent(typeof(RibbonMergeSource), "mergeSource");
        var notes = (RibbonGroupContribution)host.CreateComponent(typeof(RibbonGroupContribution), "notes");
        var review = (RibbonGroupContribution)host.CreateComponent(typeof(RibbonGroupContribution), "review");
        notes.TargetTabId = review.TargetTabId = "mdi.window";
        notes.Group.Text = "Notes";
        review.Group.Text = "Review";
        source.Groups.AddRange(notes, review);
        RibbonMergeSourceCommitter.SiteOwnedGroup(notes);
        RibbonMergeSourceCommitter.SiteOwnedGroup(review);
        var command = (RibbonButtonItem)host.CreateComponent(typeof(RibbonButtonItem), "append");
        command.Text = "Append";
        notes.Group.Items.Add(command);
        var input = (TextBox)host.CreateComponent(typeof(TextBox), "input");
        ((Form)host.RootComponent).Controls.Add(input);
        var binding = new Binding("Enabled", input, "Enabled");
        command.DataBindings.Add(binding);
        int clicks = 0;
        command.Click += (_, _) => clicks++;

        ((IServiceContainer)surface.GetService(typeof(IServiceContainer))!).AddService(typeof(ComponentSerializationService),
            new CodeDomComponentSerializationService(host));
        using var undo = new Recorder(host);
        var draft = RibbonMergeSourceCommitter.Read(source, host);
        var row = draft.Contributions[0];
        var group = row.Children.Single();
        Set(row, "PreviewTabLabel", "Window");
        Set(group, "Text", "Edited notes");
        var button = RibbonBackstageSnapshot.FromJson<RibbonDesignNode>(
            RibbonBackstageSnapshot.Json(draft.Templates.Single(template => template.Kind == "Button")));
        button.Key = "new:extra";
        button.ComponentName = "extraCommand";
        Set(button, "Id", "designer:extra");
        Set(button, "Text", "Extra");
        group.Children.Add(button);
        draft.Contributions.Remove(row);
        draft.Contributions.Add(row);
        Assert.True(RibbonMergeSourceCommitter.Apply(source, host, draft));
        Assert.Equal(1, undo.Count);
        var owned = notes.Group;
        Verify(edited: true);
        undo.Toggle();
        Verify(edited: false);
        undo.Toggle();
        Verify(edited: true);
        using (var runtime = new RibbonControl())
        {
            runtime.Tabs.Add(new RibbonTab { Id = "mdi.window", Text = "Window" });
            Assert.True(runtime.Merge(source));
            command.PerformClick();
            Assert.Equal(1, clicks);
            Assert.True(runtime.Unmerge(source));
        }

        var serialization = new DesignerSerializationManager(host);
        using var session = serialization.CreateSession();
        var manager = (IDesignerSerializationManager)serialization;
        foreach (IComponent component in host.Container.Components)
            if (component.Site?.Name is { } name) manager.SetName(component, name);
        var serializer = (CodeDomSerializer)manager.GetSerializer(typeof(RibbonGroupContribution), typeof(CodeDomSerializer))!;
        var statements = serializer.SerializeMember(manager, notes, TypeDescriptor.GetProperties(notes)[nameof(notes.Group)]!);
        using var provider = System.CodeDom.Compiler.CodeDomProvider.CreateProvider("CSharp");
        using var code = new StringWriter();
        foreach (CodeStatement statement in statements) provider.GenerateCodeFromStatement(statement, code, new());
        Assert.Contains(".Group.Text", code.ToString());
        Assert.Contains(".Group.Items", code.ToString());
        Assert.Empty(serialization.Errors.Cast<object>());

        void Verify(bool edited)
        {
            Assert.Equal(edited ? new[] { review, notes } : new[] { notes, review }, source.Groups);
            Assert.Same(owned, notes.Group);
            Assert.Equal(edited ? "Edited notes" : "Notes", owned.Text);
            Assert.Equal(edited ? "Window" : "", notes.PreviewTabLabel);
            Assert.Equal(edited ? 2 : 1, owned.Items.Count);
            Assert.Same(command, owned.Items[0]);
            Assert.Same(binding, command.DataBindings[0]);
        }
    });

    [Fact]
    public void Adding_and_removing_contribution_subtrees_undoes_and_redoes_in_one_step() => FoundationTests.Sta(() =>
    {
        using var surface = new DesignSurface(typeof(Form));
        var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
        var changes = (IComponentChangeService)host.GetService(typeof(IComponentChangeService))!;
        // Exercise the designer's owned-group siting hook when CodeDom recreates components.
        changes.ComponentAdded += (_, args) =>
        {
            if (args.Component is RibbonGroupContribution row) RibbonMergeSourceCommitter.SiteOwnedGroup(row);
        };
        var source = (RibbonMergeSource)host.CreateComponent(typeof(RibbonMergeSource), "mergeSource");
        var old = (RibbonGroupContribution)host.CreateComponent(typeof(RibbonGroupContribution), "notes");
        old.TargetTabId = "mdi.window";
        old.Group.Text = "Notes";
        source.Groups.Add(old);
        var oldButton = (RibbonButtonItem)host.CreateComponent(typeof(RibbonButtonItem), "appendNote");
        oldButton.Text = "Append";
        old.Group.Items.Add(oldButton);

        ((IServiceContainer)surface.GetService(typeof(IServiceContainer))!).AddService(typeof(ComponentSerializationService),
            new CodeDomComponentSerializationService(host));
        using var undo = new Recorder(host);
        var draft = RibbonMergeSourceCommitter.Read(source, host);
        var contribution = New("Contribution", "review");
        var group = New("Group", "");
        var command = New("Button", "reviewNote");
        Set(contribution, "TargetTabId", "mdi.window");
        Set(group, "Text", "Review");
        Set(command, "Text", "Review note");
        group.Children.Add(command);
        contribution.Children.Add(group);
        draft.Contributions.Clear();
        draft.Contributions.Add(contribution);
        Assert.True(RibbonMergeSourceCommitter.Apply(source, host, draft));
        Assert.Equal(1, undo.Count);
        Verify("review", "Review", "reviewNote", "Review note", "notes");
        undo.Toggle();
        Verify("notes", "Notes", "appendNote", "Append", "review");
        undo.Toggle();
        Verify("review", "Review", "reviewNote", "Review note", "notes");

        RibbonDesignNode New(string kind, string name)
        {
            var node = RibbonBackstageSnapshot.FromJson<RibbonDesignNode>(
                RibbonBackstageSnapshot.Json(draft.Templates.Single(template => template.Kind == kind)));
            node.Key = "new:" + kind;
            node.ComponentName = name;
            Set(node, "Id", "designer:new:" + kind);
            return node;
        }
        void Verify(string name, string caption, string itemName, string itemCaption, string absent)
        {
            var row = Assert.Single(source.Groups);
            Assert.Same(row, host.Container.Components[name]);
            Assert.Equal("mdi.window", row.TargetTabId);
            Assert.Equal(caption, row.Group.Text);
            var item = Assert.Single(row.Group.Items);
            Assert.Same(item, host.Container.Components[itemName]);
            Assert.Equal(itemCaption, item.Text);
            Assert.Null(host.Container.Components[absent]);
        }
    });

    private static RibbonGroupContribution AddGroup(RibbonMergeSource source, string caption, string target, string label, int order)
    {
        var contribution = new RibbonGroupContribution { TargetTabId = target, PreviewTabLabel = label, Order = order };
        contribution.Group.Text = caption;
        source.Groups.Add(contribution);
        return contribution;
    }
    private static void Set(RibbonDesignNode node, string name, string value) =>
        node.Properties.Single(property => property.Name == name).Value = value;

    private sealed class Recorder(IServiceProvider services) : UndoEngine(services)
    {
        private readonly List<UndoUnit> _units = [];
        internal int Count => _units.Count;
        internal void Toggle() => Assert.Single(_units).Undo();
        protected override void AddUndoUnit(UndoUnit unit) => _units.Add(unit);
    }
}
