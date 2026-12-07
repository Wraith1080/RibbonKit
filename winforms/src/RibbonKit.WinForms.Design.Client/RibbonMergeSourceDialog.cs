using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using RibbonKit.WinForms.Design.Protocol;
using Timer = System.Windows.Forms.Timer;

namespace RibbonKit.WinForms.Design.Client;

internal sealed class RibbonMergeSourceDialog : Form
{
    private readonly RibbonMergeSourceSnapshot _draft;
    private readonly Func<RibbonMergeSourceSnapshot, string?> _commit;
    private readonly Func<RibbonMergeSourceSnapshot, string> _render;
    private readonly IContainer _components = new Container();
    private readonly TreeView _tree = new() { Name = "StructureTree", AccessibleName = "Merge source structure", HideSelection = false, Dock = DockStyle.Fill };
    private readonly TreeNode _tabs = new("Contributed tabs");
    private readonly TreeNode _groups = new("Group contributions");
    private readonly PropertyGrid _properties = new() { Name = "ComponentProperties", AccessibleName = "Selected component properties", Dock = DockStyle.Fill };
    private readonly TextBox _choices = new() { Name = "ComboChoices", AccessibleName = "ComboBox choices, one per line", Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };
    private readonly GroupBox _choiceBox = new() { Text = "Choices (one per line)", Dock = DockStyle.Fill, Height = 85 };
    private readonly Panel _previewPanel = new() { Name = "RibbonPreview", Dock = DockStyle.Fill, AutoScroll = true, BorderStyle = BorderStyle.FixedSingle };
    private readonly PictureBox _picture = new() { Name = "RibbonPreviewImage", AccessibleName = "Ribbon preview", Location = Point.Empty };
    private readonly Label _status = new() { Name = "PreviewStatus", AutoSize = true, Dock = DockStyle.Fill };
    private readonly ToolStripDropDownButton _add = new("&Add") { Name = "Add" };
    private readonly ToolStripButton _remove = new("&Remove") { Name = "Remove" };
    private readonly ToolStripButton _up = new("Move &up") { Name = "MoveUp" };
    private readonly ToolStripButton _down = new("Move &down") { Name = "MoveDown" };
    private readonly Button _icon = new() { Text = "Choose &icon…", AutoSize = true };
    private readonly Button _clearIcon = new() { Text = "Clear icon", AutoSize = true };
    private readonly Button _editEvent = new() { Name = "EditDefaultEvent", AutoSize = true, Visible = false };
    private readonly Timer _timer;
    private bool _showing;
    internal string? AcceptedComponentId { get; private set; }
    internal bool EditDefaultEventRequested { get; private set; }

    internal RibbonMergeSourceDialog(RibbonMergeSourceSnapshot draft, bool groups,
        Func<RibbonMergeSourceSnapshot, string?> commit, Func<RibbonMergeSourceSnapshot, string> render)
    {
        _draft = draft;
        _commit = commit;
        _render = render;
        _timer = new Timer(_components) { Interval = 160 };
        Text = "Edit Merge Source";
        StartPosition = FormStartPosition.CenterParent;
        Font = SystemFonts.MessageBoxFont;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(960, 690);
        MinimumSize = new Size(680, 540);
        MinimizeBox = false;
        ShowInTaskbar = false;
        Padding = new Padding(12);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 63));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 37));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var tools = new ToolStrip { Name = "StructureTools", Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden };
        tools.Items.AddRange(new ToolStripItem[] { _add, _remove, new ToolStripSeparator(), _up, _down });
        layout.Controls.Add(tools, 0, 0);
        var split = new SplitContainer { Dock = DockStyle.Fill, Size = new Size(900, 350), SplitterDistance = 285, FixedPanel = FixedPanel.Panel1 };
        split.Panel1.Controls.Add(_tree);
        var details = new TableLayoutPanel { ColumnCount = 1, RowCount = 3, Dock = DockStyle.Fill };
        details.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        details.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        details.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        details.Controls.Add(_properties, 0, 0);
        _choiceBox.Controls.Add(_choices);
        details.Controls.Add(_choiceBox, 0, 1);
        var componentActions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        componentActions.Controls.AddRange(new Control[] { _icon, _clearIcon, _editEvent });
        details.Controls.Add(componentActions, 0, 2);
        split.Panel2.Controls.Add(details);
        layout.Controls.Add(split, 0, 1);
        var caption = new Label { Text = "Ribbon preview", AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 3) };
        var previewHeader = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        previewHeader.Controls.Add(caption);
        var simplified = new CheckBox { Name = "PreviewSimplified", Text = "Simplified", AccessibleName = "Preview in Simplified mode",
            AutoSize = true, Checked = draft.PreviewSimplified, Margin = new Padding(8, 6, 3, 0) };
        simplified.CheckedChanged += (_, _) =>
        {
            _draft.PreviewSimplified = simplified.Checked;
            QueuePreview();
        };
        previewHeader.Controls.Add(simplified);
        previewHeader.Controls.Add(_status);
        _status.Padding = new Padding(6, 8, 0, 3);
        layout.Controls.Add(previewHeader, 0, 2);
        _previewPanel.Controls.Add(_picture);
        layout.Controls.Add(_previewPanel, 0, 3);
        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        var cancel = new Button { Text = "Cancel", AutoSize = true, MinimumSize = new Size(88, 30), DialogResult = DialogResult.Cancel };
        var ok = new Button { Text = "OK", AutoSize = true, MinimumSize = new Size(88, 30) };
        footer.Controls.AddRange(new Control[] { cancel, ok });
        layout.Controls.Add(footer, 0, 4);
        Controls.Add(layout);
        AcceptButton = ok;
        CancelButton = cancel;

        foreach (var tab in draft.Tabs) _tabs.Nodes.Add(Tree(tab));
        foreach (var contribution in draft.Contributions) _groups.Nodes.Add(Tree(contribution));
        _tree.Nodes.AddRange(new[] { _tabs, _groups });
        _tree.ExpandAll();
        _tree.AfterSelect += (_, _) => ShowSelection();
        _tree.SelectedNode = Descendants(_tree.Nodes).FirstOrDefault(node => (node.Tag as RibbonDesignNode)?.Key == draft.SelectionKey)
            ?? (groups ? _groups : _tabs);
        _properties.PropertyValueChanged += (_, _) =>
        {
            if (_tree.SelectedNode?.Tag is RibbonDesignNode row) _tree.SelectedNode.Text = Caption(row);
            QueuePreview();
        };
        _choices.TextChanged += (_, _) =>
        {
            if (_showing || _tree.SelectedNode?.Tag is not RibbonDesignNode { Kind: "ComboBox" } row) return;
            row.Choices = _choices.TextLength == 0 ? new List<string>() : _choices.Text.Replace("\r", "").Split('\n').ToList();
            QueuePreview();
        };
        _remove.Click += (_, _) => Remove();
        _up.Click += (_, _) => MoveNode(-1);
        _down.Click += (_, _) => MoveNode(1);
        _tree.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete && e.Modifiers == Keys.None) Remove();
            else if (e.Control && e.KeyCode is Keys.Up or Keys.Down) MoveNode(e.KeyCode == Keys.Up ? -1 : 1);
            else return;
            e.SuppressKeyPress = true;
        };
        _icon.Click += (_, _) =>
        {
            if (SelectedModel() is not { } row) return;
            using var picker = new RibbonIconPickerDialog(_draft.Nodes.Select(node => node.Icon), row.Icon);
            if (picker.ShowDialog(this) == DialogResult.OK && picker.Selection is { } choice) { row.Icon = choice; QueuePreview(); }
        };
        _clearIcon.Click += (_, _) =>
        {
            if (SelectedModel() is not { } row) return;
            row.Icon = new RibbonDesignIcon();
            QueuePreview();
        };
        _editEvent.Click += (_, _) => AcceptDraft(editDefaultEvent: true);
        _timer.Tick += (_, _) => { _timer.Stop(); RefreshPreview(); };
        _previewPanel.SizeChanged += (_, _) => QueuePreview();
        Shown += (_, _) => QueuePreview();
        ok.Click += (_, _) => AcceptDraft();
    }

    private static IEnumerable<TreeNode> Descendants(TreeNodeCollection trees) =>
        trees.Cast<TreeNode>().SelectMany(tree => Descendants(tree.Nodes).Prepend(tree));
    private static bool IsContribution(RibbonDesignNode row) => row.Kind == "Contribution";
    private static RibbonDesignNode Model(RibbonDesignNode row) => IsContribution(row) ? row.Children.Single() : row;
    private RibbonDesignNode? SelectedModel() => _tree.SelectedNode?.Tag is RibbonDesignNode row ? Model(row) : null;
    private static string Caption(RibbonDesignNode row)
    {
        var model = Model(row);
        string caption = string.IsNullOrWhiteSpace(model.Caption) ? row.ComponentName : model.Caption;
        if (IsContribution(row))
        {
            string target = RibbonMergeSourceSnapshot.TargetKey(row);
            return caption + " → " + (target.Length == 0 ? "Unassigned" : target);
        }
        return string.IsNullOrWhiteSpace(caption) ? model.Kind : caption;
    }
    private static TreeNode Tree(RibbonDesignNode row)
    {
        var tree = new TreeNode(Caption(row)) { Tag = row };
        tree.Nodes.AddRange(Model(row).Children.Select(Tree).ToArray());
        return tree;
    }
    private List<RibbonDesignNode> Children(TreeNode node)
    {
        if (node == _tabs) return _draft.Tabs;
        if (node == _groups) return _draft.Contributions;
        if (node.Tag is RibbonDesignNode row) return Model(row).Children;
        throw new InvalidOperationException("Select a tab, group or command container.");
    }

    private void ShowSelection()
    {
        _showing = true;
        try
        {
            var tree = _tree.SelectedNode;
            var row = tree?.Tag as RibbonDesignNode;
            var model = row is null ? null : Model(row);
            _properties.SelectedObject = row is null || model is null ? null : new RibbonEditorDialog.DraftProperties(model,
                extra: IsContribution(row) ? row.Properties.Where(property => property.Category == "Merge target") : null,
                showContextual: true, nameOwner: row);
            _choiceBox.Visible = model?.Kind == "ComboBox";
            _choices.Lines = model?.Choices.ToArray() ?? Array.Empty<string>();
            _icon.Visible = _clearIcon.Visible = model is not null && model.Kind is not ("Tab" or "Separator");
            string? eventName = model is not null && _draft.DefaultEvents.TryGetValue(model.Kind, out var name) ? name : null;
            _editEvent.Visible = eventName is not null;
            if (eventName is not null) _editEvent.Text = "Apply and Edit " + eventName + " Handler…";
            _remove.Enabled = row is not null;
            _up.Enabled = row is not null && tree!.PrevNode is not null;
            _down.Enabled = row is not null && tree!.NextNode is not null;
            _add.DropDownItems.Clear();
            if (tree is not null)
            {
                string[] kinds = tree == _tabs ? new[] { "Tab" } : tree == _groups ? new[] { "Contribution" }
                    : RibbonDesignSnapshot.ChildKinds(model!.Kind);
                foreach (string kind in kinds.Where(kind => model is null || RibbonDesignSnapshot.CanAddChild(model, kind)))
                {
                    string caption = kind == "Contribution" ? "Group contribution" : RibbonEditorDialog.KindLabel(kind);
                    _add.DropDownItems.Add(caption, null, (_, _) => Add(tree, kind));
                }
            }
            _add.Enabled = _add.DropDownItems.Count != 0;
            _draft.SelectionKey = row?.Key ?? (tree == _groups ? _draft.Contributions.FirstOrDefault()?.Key ?? "" : "");
        }
        finally { _showing = false; }
        QueuePreview();
    }

    private void Add(TreeNode parent, string kind)
    {
        var row = Create(kind, owned: false);
        if (IsContribution(row)) row.Children.Add(Create("Group", owned: true));
        Children(parent).Add(row);
        var tree = Tree(row);
        parent.Nodes.Add(tree);
        parent.Expand();
        _tree.SelectedNode = tree;
    }
    private RibbonDesignNode Create(string kind, bool owned)
    {
        var template = _draft.Templates.Single(item => item.Kind == kind);
        var row = RibbonBackstageSnapshot.FromJson<RibbonDesignNode>(RibbonBackstageSnapshot.Json(template));
        row.Key = "new:" + Guid.NewGuid().ToString("N");
        row.Properties.Single(property => property.Name == "Id").Value = "rk:" + Guid.NewGuid().ToString("N");
        if (kind != "DialogLauncher" && row.Properties.FirstOrDefault(property => property.Name == "Text") is { } text)
            text.Value = "New " + kind.ToLowerInvariant();
        if (!owned)
        {
            var used = new HashSet<string>(_draft.Nodes.Select(node => node.ComponentName).Concat(_draft.ReservedNames), StringComparer.OrdinalIgnoreCase);
            string stem = kind == "Contribution" ? "groupContribution" : char.ToLowerInvariant(kind[0]) + kind.Substring(1);
            int suffix = 1;
            do { row.ComponentName = stem + suffix++; } while (!used.Add(row.ComponentName));
        }
        return row;
    }

    private void Remove()
    {
        var tree = _tree.SelectedNode;
        if (tree?.Tag is not RibbonDesignNode row || tree.Parent is not { } parent) return;
        var next = tree.NextNode ?? tree.PrevNode ?? parent;
        Children(parent).Remove(row);
        tree.Remove();
        _tree.SelectedNode = next;
        ShowSelection();
    }
    private void MoveNode(int delta)
    {
        var tree = _tree.SelectedNode;
        if (tree?.Tag is not RibbonDesignNode row || tree.Parent is not { } parent) return;
        int index = tree.Index + delta;
        if (index < 0 || index >= parent.Nodes.Count) return;
        var rows = Children(parent);
        rows.Remove(row);
        rows.Insert(index, row);
        tree.Remove();
        parent.Nodes.Insert(index, tree);
        _tree.SelectedNode = tree;
        ShowSelection();
    }
    private void QueuePreview()
    {
        if (IsDisposed || Disposing) return;
        _timer.Stop();
        _timer.Start();
    }
    internal void RefreshPreview()
    {
        try
        {
            _draft.PreviewWidth = _previewPanel.ClientSize.Width;
            if (_draft.Tabs.Count == 0 && _draft.Contributions.Count == 0)
            {
                SetImage(null);
                _status.Text = "Add a tab or group contribution to preview it.";
                return;
            }
            string png = _render(_draft);
            using var stream = new MemoryStream(Convert.FromBase64String(png));
            using var image = Image.FromStream(stream);
            SetImage(new Bitmap(image));
            var conflict = _draft.Contributions.GroupBy(RibbonMergeSourceSnapshot.TargetKey, StringComparer.Ordinal)
                .FirstOrDefault(target => target.Key.Length != 0 && target.Select(RibbonMergeSourceSnapshot.Label)
                    .Where(label => !string.IsNullOrWhiteSpace(label)).Distinct(StringComparer.Ordinal).Skip(1).Any());
            _status.Text = conflict is null ? "" : "Conflicting preview labels for " + conflict.Key + ". Using the first label.";
        }
        catch (Exception error) { _status.Text = error.Message; }
    }
    private void SetImage(Image? image)
    {
        var previous = _picture.Image;
        _picture.Image = image;
        _picture.Size = image?.Size ?? Size.Empty;
        previous?.Dispose();
    }
    internal void AcceptDraft(bool editDefaultEvent = false)
    {
        try
        {
            if (_commit(_draft) is { } error) { _status.Text = error; return; }
            AcceptedComponentId = (_tree.SelectedNode?.Tag as RibbonDesignNode)?.Properties
                .FirstOrDefault(property => property.Name == "Id")?.Value;
            EditDefaultEventRequested = editDefaultEvent;
            DialogResult = DialogResult.OK;
        }
        catch (Exception error) { _status.Text = error.Message; }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { _components.Dispose(); SetImage(null); }
        base.Dispose(disposing);
    }
}
