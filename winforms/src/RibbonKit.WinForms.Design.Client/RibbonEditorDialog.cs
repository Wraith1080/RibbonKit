using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using RibbonKit.WinForms.Design.Protocol;

namespace RibbonKit.WinForms.Design.Client;

internal sealed partial class RibbonEditorDialog : Form
{
    private readonly RibbonDesignSnapshot _draft;
    private readonly Func<RibbonDesignSnapshot, string?> _commit;
    private readonly Func<RibbonDesignSnapshot, RibbonThemePreview>? _render;
    private readonly GroupBox _themeBox = new() { Name = "RibbonTheme", Text = "Ribbon settings", AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(8), Margin = new Padding(0, 0, 0, 8) };
    private readonly ComboBox _themeChoice = new() { Name = "BuiltInTheme", DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, AccessibleName = "Built-in ribbon theme" };
    private readonly CheckBox _darkMode = new() { Name = "DarkMode", Text = "&Dark mode", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly ComboBox _animationChoice = new() { Name = "AnimationLevel", DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, AccessibleName = "Ribbon animation level" };
    private readonly ComboBox _contentAnimationChoice = new() { Name = "TabContentAnimation", DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, AccessibleName = "Tab content animation" };
    private readonly ComboBox _backdropChoice = new() { Name = "Backdrop", DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, AccessibleName = "Window backdrop" };
    private readonly CheckBox _aeroFrame = new() { Name = "AeroFrame", Text = "Aero &frame", AutoSize = true, Anchor = AnchorStyles.Left, AccessibleDescription = "Applies at runtime with Office 2007 Blue, Office 2010 Blue, or a custom Aero frame palette." };
    private readonly CheckBox _transparentBackstage = new() { Name = "TransparentBackstage", Text = "Transparent &Backstage navigation", AutoSize = true, Dock = DockStyle.Top, AccessibleName = "Transparent Backstage navigation" };
    private readonly TreeView _tree = new() { Dock = DockStyle.Fill, HideSelection = false, AccessibleName = "Ribbon structure" };
    private readonly TreeNode _root = new("Ribbon") { Name = "RibbonRoot" };
    private readonly TreeNode _qatRoot = new("Quick Access Toolbar") { Name = "QuickAccessRoot" };
    private readonly TreeNode _qatEntries = new("Toolbar entries") { Name = "QuickAccessEntries" };
    private readonly TreeNode _qatCommands = new("Commands without a tab") { Name = "QuickAccessCommands" };
    private readonly HashSet<string> _initialCommandKeys;
    private readonly GroupBox _qatBox = new() { Name = "QuickAccessHelp", Text = "Quick Access Toolbar", AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(8), Margin = new Padding(0, 0, 0, 8) };
    private readonly Label _qatSource = new() { Name = "QuickAccessSource", AutoSize = true, Dock = DockStyle.Fill };
    private readonly Button _editQatSource = new() { Name = "EditQatSource", Text = "Edit source", AutoSize = true };
    private readonly Button _changeQatSource = new() { Name = "ChangeQatSource", Text = "Change source…", AutoSize = true };
    private readonly PropertyGrid _properties = new() { Dock = DockStyle.Fill, HelpVisible = true, AccessibleName = "Selected component properties" };
    private readonly IContainer _components = new Container();
    private readonly ToolStrip _tools = new() { Name = "StructureTools", Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden, CanOverflow = true, Padding = new Padding(0, 4, 0, 4) };
    private readonly ToolStripDropDownButton _add = new("&Add") { Name = "Add", DisplayStyle = ToolStripItemDisplayStyle.Text };
    private readonly ToolStripButton _up = new("Move &up") { Name = "MoveUp", DisplayStyle = ToolStripItemDisplayStyle.Text };
    private readonly ToolStripButton _down = new("Move &down") { Name = "MoveDown", DisplayStyle = ToolStripItemDisplayStyle.Text };
    private readonly ToolStripButton _moveTo = new("Move &to…") { Name = "MoveTo", DisplayStyle = ToolStripItemDisplayStyle.Text };
    private readonly ToolStripButton _remove = new("&Remove") { Name = "Remove", DisplayStyle = ToolStripItemDisplayStyle.Text };
    private readonly SplitContainer _split = new() { Name = "StructureSplit", Dock = DockStyle.Fill, Size = new Size(936, 480), SplitterDistance = 270, FixedPanel = FixedPanel.Panel1 };
    private readonly Label _selection = new() { Name = "SelectionCaption", AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(0, 0, 0, 6) };
    private readonly GroupBox _tabHeader = new() { Name = "TabHeader", Text = "Tab header", AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(8), Margin = new Padding(0, 0, 0, 8) };
    private readonly CheckBox _contextual = new() { Name = "ContextualTab", Text = "&Contextual tab", AutoSize = true };
    private readonly Button _color = new() { Name = "HeaderColor", Text = "Header &color…", AutoSize = true };
    private readonly Button _resetColor = new() { Name = "UseThemeAccent", Text = "Use theme &accent", AutoSize = true };
    private readonly Panel _swatch = new() { Name = "HeaderColorSwatch", Size = new Size(22, 22), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(4) };
    private readonly Label _colorValue = new() { Name = "HeaderColorValue", AutoSize = true, Dock = DockStyle.Fill };
    private readonly GroupBox _iconBox = new() { Name = "CommandIcon", Text = "Icon", AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(8), Margin = new Padding(0, 0, 0, 8) };
    private readonly Label _iconName = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly TextBox _choices = new() { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true, AccessibleName = "ComboBox choices, one per line" };
    private readonly GroupBox _choiceBox = new() { Text = "Choices (one per line)", Dock = DockStyle.Fill, Height = 130, Padding = new Padding(8), Margin = new Padding(0, 8, 0, 0) };
    private readonly ContextMenuStrip _contextMenu;
    private bool _showing, _sizing;
    private int _metricsDpi = 96;

    internal RibbonEditorDialog(RibbonDesignSnapshot draft, Func<RibbonDesignSnapshot, string?> commit, Func<RibbonDesignSnapshot, RibbonThemePreview>? render = null)
    {
        SuspendLayout();
        _draft = draft; _commit = commit; _render = render; _contextMenu = new ContextMenuStrip(_components) { ShowImageMargin = false };
        _initialCommandKeys = new HashSet<string>(draft.CommandNodes.Select(node => node.Key), StringComparer.Ordinal);
        Text = "Edit Ribbon"; Name = "RibbonEditorDialog"; StartPosition = FormStartPosition.CenterParent;
        Font = SystemFonts.MessageBoxFont; AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(780, 520); ClientSize = new Size(960, 640); MinimizeBox = false; MaximizeBox = false;
        ShowInTaskbar = false; Padding = new Padding(12);
        var layout = ColumnLayout(); layout.RowCount = 4;
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = "Arrange tabs, groups and commands.", AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) }, 0, 0);
        ((ToolStripDropDownMenu)_add.DropDown).ShowImageMargin = false;
        _tools.Items.AddRange(new ToolStripItem[] { _add, new ToolStripSeparator(), _up, _down, _moveTo, new ToolStripSeparator(), _remove, new ToolStripSeparator(), _previewPopup });
        layout.Controls.Add(_tools, 0, 1); layout.Controls.Add(_split, 0, 2);
        var structure = ColumnLayout(); structure.RowCount = 2;
        structure.RowStyles.Add(new RowStyle(SizeType.AutoSize)); structure.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        structure.Padding = new Padding(0, 6, 6, 0);
        structure.Controls.Add(new Label { Text = "Ribbon structure", AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(0, 0, 0, 6) }, 0, 0);
        _tree.Name = "StructureTree"; _tree.ContextMenuStrip = _contextMenu; structure.Controls.Add(_tree, 0, 1); _split.Panel1.Controls.Add(structure);
        var details = ColumnLayout(); details.RowCount = 6; details.Padding = new Padding(6, 6, 0, 0);
        details.RowStyles.Add(new RowStyle(SizeType.AutoSize)); details.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        details.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        details.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        details.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); details.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        details.Controls.Add(_selection, 0, 0);
        var header = ColumnLayout(); header.AutoSize = true; header.Dock = DockStyle.Top; header.RowCount = 3;
        header.Controls.Add(_contextual, 0, 0);
        var headerActions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Margin = new Padding(0) };
        headerActions.Controls.AddRange(new Control[] { _color, _resetColor, _swatch });
        header.Controls.Add(headerActions, 0, 1); header.Controls.Add(_colorValue, 0, 2); _tabHeader.Controls.Add(header);
        details.Controls.Add(_tabHeader, 0, 1);
        var iconActions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = true, Margin = new Padding(0) };
        var chooseIcon = new Button { Name = "ChooseIcon", Text = "Choose &icon…", AutoSize = true };
        var clearIcon = new Button { Name = "ClearIcon", Text = "Clear vector icon", AutoSize = true };
        iconActions.Controls.AddRange(new Control[] { chooseIcon, clearIcon, _iconName }); _iconBox.Controls.Add(iconActions); details.Controls.Add(_iconBox, 0, 2);
        chooseIcon.Click += (_, _) =>
        {
            if (SelectedModel() is not { } node) return;
            using var picker = new RibbonIconPickerDialog(_draft.CommandNodes.Select(entry => entry.Icon), node.Icon);
            if (picker.ShowDialog(this) == DialogResult.OK && picker.Selection is { } selection) SetIcon(selection);
        };
        clearIcon.Click += (_, _) => SetIcon(new RibbonDesignIcon());
        var themes = ColumnLayout(); themes.AutoSize = true; themes.Dock = DockStyle.Top; themes.RowCount = 11;
        themes.Controls.Add(new Label { AutoSize = true, Dock = DockStyle.Fill, Text = "Application theme: " + draft.ApplicationTheme }, 0, 0);
        _themeChoice.Items.Add("(Application theme)"); _themeChoice.Items.AddRange(draft.ThemeChoices.Cast<object>().ToArray());
        var palette = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
        palette.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        palette.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        palette.Controls.Add(_themeChoice, 0, 0);
        palette.Controls.Add(_darkMode, 1, 0);
        themes.Controls.Add(palette, 0, 1);
        themes.Controls.Add(new Label { Text = "Animation", AutoSize = true, Dock = DockStyle.Fill }, 0, 2);
        _animationChoice.Items.AddRange(draft.AnimationChoices.Cast<object>().ToArray());
        themes.Controls.Add(_animationChoice, 0, 3);
        themes.Controls.Add(new Label { Text = "Tab content animation (tabs, headers, groups and Backstage pages)", AutoSize = true, Dock = DockStyle.Fill }, 0, 4);
        _contentAnimationChoice.Items.AddRange(draft.TabContentAnimationChoices.Cast<object>().ToArray());
        themes.Controls.Add(_contentAnimationChoice, 0, 5);
        themes.Controls.Add(new Label { Text = draft.CanSetBackdrop ? "Window backdrop (shown at runtime)" : "Window backdrop (requires an editable RibbonForm)", AutoSize = true, Dock = DockStyle.Fill }, 0, 6);
        _backdropChoice.Items.AddRange(draft.BackdropChoices.Cast<object>().ToArray());
        _backdropChoice.Enabled = draft.CanSetBackdrop;
        var window = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
        window.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        window.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        window.Controls.Add(_backdropChoice, 0, 0);
        window.Controls.Add(_aeroFrame, 1, 0);
        themes.Controls.Add(window, 0, 7);
        themes.Controls.Add(_transparentBackstage, 0, 8);
        themes.Controls.Add(new Label { Text = "Uses Mica or Acrylic; page content stays opaque.", AutoSize = true, Dock = DockStyle.Fill }, 0, 9);
        var preview = new Button { Name = "PreviewTheme", Text = "Preview ribbon and Backstage…", AutoSize = true, Enabled = render != null };
        themes.Controls.Add(preview, 0, 10); _themeBox.Controls.Add(themes); details.Controls.Add(_themeBox, 0, 3);
        _themeChoice.SelectedIndexChanged += (_, _) =>
        {
            var selected = _themeChoice.SelectedIndex <= 0 ? "" : _themeChoice.SelectedItem?.ToString() ?? "";
            if (!_showing) _draft.BuiltInTheme = selected;
            _darkMode.Text = selected == "WindowsXpLunaBlue" ? "&Dark mode (saved)" : "&Dark mode";
        };
        _darkMode.CheckedChanged += (_, _) => { if (!_showing) _draft.DarkMode = _darkMode.Checked; };
        _animationChoice.SelectedIndexChanged += (_, _) => { if (!_showing && _animationChoice.SelectedItem is string animation) _draft.AnimationLevel = animation; };
        _contentAnimationChoice.SelectedIndexChanged += (_, _) => { if (!_showing && _contentAnimationChoice.SelectedItem is string animation) _draft.TabContentAnimation = animation; };
        _backdropChoice.SelectedIndexChanged += (_, _) => { if (!_showing && _backdropChoice.Enabled && _backdropChoice.SelectedItem is string backdrop) _draft.Backdrop = backdrop; };
        _aeroFrame.CheckedChanged += (_, _) => { if (!_showing && _aeroFrame.Enabled) _draft.AeroFrame = _aeroFrame.Checked; };
        _transparentBackstage.CheckedChanged += (_, _) => { if (!_showing) _draft.NavigationBackgroundOpacity = _transparentBackstage.Checked ? 0 : 1; };
        var qatLayout = ColumnLayout(); qatLayout.AutoSize = true; qatLayout.Dock = DockStyle.Top;
        qatLayout.Controls.Add(new Label { Text = "Add a shared command or create one without a tab. Removing a toolbar entry keeps its command.", AutoSize = true, Dock = DockStyle.Fill });
        var qatActions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Margin = new Padding(0) };
        var addExisting = new Button { Name = "AddQatExisting", Text = "Add existing command…", AutoSize = true };
        var newButton = new Button { Name = "NewQatButton", Text = "New QAT-only button", AutoSize = true };
        var newToggle = new Button { Name = "NewQatToggle", Text = "New QAT-only toggle", AutoSize = true };
        addExisting.Click += (_, _) => { using var picker = CreateQuickAccessPicker(); picker.ShowDialog(this); };
        newButton.Click += (_, _) => AddQuickAccessCommand(false); newToggle.Click += (_, _) => AddQuickAccessCommand(true);
        _editQatSource.Click += (_, _) => EditQuickAccessSource();
        _changeQatSource.Click += (_, _) => { if (_tree.SelectedNode?.Tag is RibbonDesignNode entry) { using var picker = CreateQuickAccessPicker(entry.Key); picker.ShowDialog(this); } };
        qatActions.Controls.AddRange(new Control[] { addExisting, newButton, newToggle, _editQatSource, _changeQatSource });
        qatLayout.Controls.Add(qatActions); qatLayout.Controls.Add(_qatSource); _qatBox.Controls.Add(qatLayout); details.Controls.Add(_qatBox, 0, 3);
        preview.Click += (_, _) => PreviewTheme();
        _properties.Name = "ComponentProperties"; details.Controls.Add(InitializePopupPreview(), 0, 4);
        _choiceBox.Controls.Add(_choices); details.Controls.Add(_choiceBox, 0, 5); _split.Panel2.Controls.Add(details);
        var footer = new TableLayoutPanel { Name = "DialogFooter", ColumnCount = 3, RowCount = 1, AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(0, 12, 0, 0), Margin = new Padding(0) };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var ok = new Button { Name = "AcceptDraft", Text = "OK", AutoSize = true, MinimumSize = new Size(88, 30), Padding = new Padding(8, 2, 8, 2), Margin = new Padding(8, 0, 0, 0) };
        var cancel = new Button { Name = "CancelDraft", Text = "Cancel", AutoSize = true, MinimumSize = new Size(88, 30), Padding = new Padding(8, 2, 8, 2), Margin = new Padding(8, 0, 0, 0), DialogResult = DialogResult.Cancel };
        footer.Controls.Add(new Label { Text = "Changes apply when you choose OK.", AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        footer.Controls.Add(ok, 1, 0); footer.Controls.Add(cancel, 2, 0); AcceptButton = ok; CancelButton = cancel;
        layout.Controls.Add(footer, 0, 3); Controls.Add(layout);
        _up.Click += (_, _) => MoveNode(-1); _down.Click += (_, _) => MoveNode(1); _remove.Click += (_, _) => Remove(); ok.Click += (_, _) => AcceptDraft();
        _moveTo.Click += (_, _) => { using var move = CreateMoveDialog(); move.ShowDialog(this); };
        _tree.AfterSelect += (_, _) => ShowSelection();
        _tree.NodeMouseClick += (_, e) => { if (e.Button == MouseButtons.Right) _tree.SelectedNode = e.Node; };
        _tree.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete && e.Modifiers == Keys.None) { Remove(); e.SuppressKeyPress = true; }
            else if (e.Control && e.KeyCode is Keys.Up or Keys.Down) { MoveNode(e.KeyCode == Keys.Up ? -1 : 1); e.SuppressKeyPress = true; }
        };
        _properties.PropertyValueChanged += (_, _) => RefreshSelection();
        _contextual.CheckedChanged += (_, _) =>
        {
            if (!_showing && _tree.SelectedNode?.Tag is RibbonDesignNode node)
            { node.Properties.Single(property => property.Name == "IsContextual").Value = _contextual.Checked ? "True" : "False"; RefreshSelection(); }
        };
        _color.Click += (_, _) =>
        {
            if (_tree.SelectedNode?.Tag is not RibbonDesignNode node) return;
            var current = HeaderColor(node);
            using var picker = new ColorDialog { Color = current.IsEmpty ? SystemColors.Highlight : current, FullOpen = true, AnyColor = true };
            if (picker.ShowDialog(this) == DialogResult.OK) SetHeaderColor(picker.Color);
        };
        _resetColor.Click += (_, _) => SetHeaderColor(Color.Empty);
        _choices.TextChanged += (_, _) =>
        {
            if (!_showing && _tree.SelectedNode?.Tag is RibbonDesignNode node && node.Kind == "ComboBox")
            { node.Choices = _choices.Text.Length == 0 ? new List<string>() : _choices.Text.Replace("\r", "").Split('\n').ToList(); RefreshPopupPreview(); }
        };
        _split.SizeChanged += (_, _) => UpdateSplitterConstraints();
        _tree.Nodes.Add(_root);
        foreach (var tab in draft.Tabs) _root.Nodes.Add(CreateTree(tab));
        _qatRoot.Nodes.AddRange(new[] { _qatEntries, _qatCommands }); _root.Nodes.Add(_qatRoot); RebuildQuickAccessTree();
        _tree.ExpandAll();
        _tree.SelectedNode = draft.SelectionKey == "qat:root" ? _qatRoot : Descendants(_root).FirstOrDefault(tree => tree.Tag is RibbonDesignNode node && node.Key == draft.SelectionKey) ?? _root;
        ShowSelection();
        ResumeLayout(true);
        Shown += (_, _) => { if (PopupOwnerForSelection() is not null && _render is not null) TryPreviewPopup(); };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { ClosePopupPreview(); _components.Dispose(); }
        base.Dispose(disposing);
    }
    private static TableLayoutPanel ColumnLayout() => new() { ColumnCount = 1, Dock = DockStyle.Fill, Margin = new Padding(0), ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) } };
    protected override void OnLoad(EventArgs e) { base.OnLoad(e); ApplyDpiConstraints(DeviceDpi); }
    protected override void OnDpiChanged(DpiChangedEventArgs e) { base.OnDpiChanged(e); ApplyDpiConstraints(e.DeviceDpiNew); }
    private void ApplyDpiConstraints(int dpi)
    {
        _metricsDpi = dpi;
        var area = Screen.FromControl(this).WorkingArea;
        MinimumSize = new Size(Math.Min(ScaleMetric(780), area.Width), Math.Min(ScaleMetric(520), area.Height));
        Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
        _split.SplitterWidth = ScaleMetric(5); UpdateSplitterConstraints();
    }
    private int ScaleMetric(int value) => (int)Math.Round(value * _metricsDpi / 96d);
    private void UpdateSplitterConstraints()
    {
        if (_sizing || _split.Width < 40) return;
        _sizing = true;
        try
        {
            int available = _split.ClientSize.Width - _split.SplitterWidth;
            int left = Math.Min(ScaleMetric(210), available / 3), right = Math.Min(ScaleMetric(320), available - left);
            int distance = Math.Max(left, Math.Min(_split.SplitterDistance, available - right));
            _split.Panel1MinSize = 0; _split.Panel2MinSize = 0;
            _split.Panel1MinSize = left; _split.Panel2MinSize = right; _split.SplitterDistance = distance;
        }
        finally { _sizing = false; }
    }
    internal static string KindLabel(string kind) => kind switch { "CheckBox" => "Check box", "RadioButton" => "Radio button", "DropDown" => "Drop-down", "SplitButton" => "Split button", "TextBox" => "Text box", "ComboBox" => "Combo box", "GalleryTile" => "Gallery tile", "DialogLauncher" => "Dialog launcher", _ => kind };
    private static bool IsContextual(RibbonDesignNode node) => node.Kind == "Tab" && node.Properties.Single(property => property.Name == "IsContextual").Value == "True";
    private static string Label(RibbonDesignNode node) => (string.IsNullOrWhiteSpace(node.Caption) ? node.ComponentName : node.Caption) + "  [" + (IsContextual(node) ? "Contextual tab" : KindLabel(node.Kind)) + "]";
    private static TreeNode CreateTree(RibbonDesignNode node)
    {
        var tree = new TreeNode(Label(node)) { Tag = node };
        foreach (var child in node.Children) tree.Nodes.Add(CreateTree(child)); return tree;
    }
    private static IEnumerable<TreeNode> Descendants(TreeNode tree)
    {
        foreach (TreeNode child in tree.Nodes)
        { yield return child; foreach (var descendant in Descendants(child)) yield return descendant; }
    }
    private TreeNode? ParentFor(string kind)
    {
        for (var parent = _tree.SelectedNode; parent != null; parent = parent.Parent)
            if (parent.Tag is RibbonDesignNode owner && RibbonDesignSnapshot.CanAddChild(owner, kind)) return parent;
        return null;
    }
    private List<RibbonDesignNode> Children(TreeNode? parent) => ReferenceEquals(parent, _qatEntries) ? _draft.QuickAccessItems
        : ReferenceEquals(parent, _qatCommands) ? _draft.CatalogCommands : parent?.Tag is RibbonDesignNode node ? node.Children : _draft.Tabs;
    private RibbonDesignNode? SelectedModel() => _tree.SelectedNode?.Tag is RibbonDesignNode { Kind: "OwnedQat" } owned
        ? _draft.CatalogCommands.FirstOrDefault(node => node.Key == owned.SourceKey) : _tree.SelectedNode?.Tag as RibbonDesignNode;
    private bool InQuickAccess(TreeNode? tree) { for (; tree != null; tree = tree.Parent) if (ReferenceEquals(tree, _qatRoot)) return true; return false; }
    private bool IsToolbarEntry(TreeNode? tree) => tree != null && ReferenceEquals(tree.Parent, _qatEntries);
    private bool IsCommandDeclaration(TreeNode? tree) { for (; tree != null; tree = tree.Parent) if (ReferenceEquals(tree, _qatCommands)) return true; return false; }
    private void ShowSelection()
    {
        var node = SelectedModel();
        _draft.SelectionKey = (_tree.SelectedNode?.Tag as RibbonDesignNode)?.Key ?? (InQuickAccess(_tree.SelectedNode) ? "qat:root" : "");
        _showing = true;
        try
        {
            _properties.SelectedObject = ReferenceEquals(_tree.SelectedNode, _root) ? new RibbonRootProperties(_draft)
                : ReferenceEquals(_tree.SelectedNode, _qatRoot) || ReferenceEquals(_tree.SelectedNode, _qatEntries) ? new QuickAccessRootProperties(_draft)
                : node == null ? null : new DraftProperties(node);
            _themeBox.Visible = ReferenceEquals(_tree.SelectedNode, _root);
            _qatBox.Visible = InQuickAccess(_tree.SelectedNode);
            _themeChoice.SelectedIndex = _draft.BuiltInTheme.Length == 0 ? 0 : _themeChoice.Items.IndexOf(_draft.BuiltInTheme);
            _darkMode.Checked = _draft.DarkMode == true;
            _animationChoice.SelectedItem = _draft.AnimationLevel;
            _contentAnimationChoice.SelectedItem = _draft.TabContentAnimation;
            _backdropChoice.SelectedItem = _draft.Backdrop;
            _aeroFrame.Enabled = _draft.AeroFrame is not null;
            _aeroFrame.Checked = _draft.AeroFrame == true;
            _transparentBackstage.Checked = _draft.NavigationBackgroundOpacity < 1;
            _choiceBox.Visible = node?.Kind == "ComboBox"; _choices.Text = node == null ? "" : string.Join(Environment.NewLine, node.Choices);
        }
        finally { _showing = false; }
        RefreshSelection();
    }
    private void RefreshSelection()
    {
        var node = SelectedModel(); var entry = IsToolbarEntry(_tree.SelectedNode) ? _tree.SelectedNode!.Tag as RibbonDesignNode : null;
        _showing = true;
        try
        {
            _selection.Text = ReferenceEquals(_tree.SelectedNode, _root) ? "Ribbon — root" : InQuickAccess(_tree.SelectedNode) && node == null ? "Quick Access Toolbar"
                : node == null ? "Properties — select a component" : entry != null ? QuickAccessLabel(entry) : node.Caption + " — " + KindLabel(node.Kind);
            _tabHeader.Visible = node?.Kind == "Tab";
            _iconBox.Visible = node != null && node.Kind is not ("Tab" or "Separator") && !RibbonDesignSnapshot.IsQuickAccessReference(node.Kind);
            _iconName.Text = node?.Icon.Kind switch { "Svg" => node.Icon.Name, "Custom" => "Custom provider (preserved)", _ => node?.Icon.HasRasterImage == true ? "Existing raster images retained" : "None" };
            if (node?.Kind == "Tab")
            {
                _contextual.Checked = IsContextual(node); var color = HeaderColor(node);
                _color.Enabled = _resetColor.Enabled = _contextual.Checked;
                _swatch.BackColor = color.IsEmpty ? SystemColors.Control : color;
                _swatch.Visible = _contextual.Checked && !color.IsEmpty;
                _colorValue.Text = (color.IsEmpty ? "Theme accent" : TypeDescriptor.GetConverter(typeof(Color)).ConvertToInvariantString(color)) + " · header text and indicator";
                _colorValue.Enabled = _contextual.Checked;
            }
            foreach (var tree in Descendants(_root))
                if (tree.Tag is RibbonDesignNode declaration) tree.Text = IsToolbarEntry(tree) ? QuickAccessLabel(declaration) : Label(declaration);
            bool sourceUsed = node != null && !IsToolbarEntry(_tree.SelectedNode) && _draft.QuickAccessItems.Any(row => RibbonDesignSnapshot.Flatten(new[] { node }).Any(source => source.Key == row.SourceKey));
            _qatSource.Text = entry != null ? "Source: " + SourceCaption(entry.SourceKey)
                : sourceUsed ? "Remove this command's toolbar entries before deleting it." : "Toolbar visibility and placement are available on the Quick Access Toolbar branch.";
            _editQatSource.Enabled = entry != null && _draft.CommandNodes.Any(source => source.Key == entry.SourceKey);
            _changeQatSource.Enabled = entry != null && RibbonDesignSnapshot.IsQuickAccessReference(entry.Kind);
            _properties.Refresh();
            _remove.Enabled = node != null && !sourceUsed;
            _remove.Text = entry != null ? "Remove from QAT" : IsCommandDeclaration(_tree.SelectedNode) ? "Delete command" : "Remove";
            _remove.ToolTipText = sourceUsed ? "Remove its QAT entries before deleting the command." : _remove.Text;
            _up.Enabled = _tree.SelectedNode?.Tag is RibbonDesignNode && _tree.SelectedNode is { Index: > 0 };
            _down.Enabled = node != null && _tree.SelectedNode is { } current && current.Index < Children(current.Parent).Count - 1;
            _moveTo.Enabled = MoveDestinations().Any();
            PopulateAddMenu(_add.DropDownItems); ClearMenu(_contextMenu.Items);
            var add = new ToolStripMenuItem("Add") { Name = "Add" }; ((ToolStripDropDownMenu)add.DropDown).ShowImageMargin = false;
            PopulateAddMenu(add.DropDownItems); _contextMenu.Items.Add(add); _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add(MenuAction("Move up", "MoveUp", () => MoveNode(-1), _up.Enabled));
            _contextMenu.Items.Add(MenuAction("Move down", "MoveDown", () => MoveNode(1), _down.Enabled));
            _contextMenu.Items.Add(MenuAction("Move to…", "MoveTo", () => { using var move = CreateMoveDialog(); move.ShowDialog(this); }, _moveTo.Enabled));
            _contextMenu.Items.Add(new ToolStripSeparator()); _contextMenu.Items.Add(MenuAction(_remove.Text, "Remove", Remove, _remove.Enabled));
            UpdatePopupPreviewSelection();
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add(MenuAction("Preview popup…", "PreviewPopup", TryPreviewPopup, _previewPopup.Enabled));
        }
        finally { _showing = false; }
    }
    private static void ClearMenu(ToolStripItemCollection items) { while (items.Count != 0) { var item = items[0]; items.RemoveAt(0); item.Dispose(); } }
    private static ToolStripMenuItem MenuAction(string text, string name, Action action, bool enabled = true)
    {
        var item = new ToolStripMenuItem(text) { Name = name, Enabled = enabled }; item.Click += (_, _) => action(); return item;
    }
    private void PopulateAddMenu(ToolStripItemCollection items)
    {
        ClearMenu(items);
        if (InQuickAccess(_tree.SelectedNode))
        {
            items.Add(MenuAction("Add existing command…", "AddQatExisting", () => { using var picker = CreateQuickAccessPicker(); picker.ShowDialog(this); }));
            items.Add(MenuAction("New QAT-only button", "NewQatButton", () => AddQuickAccessCommand(false)));
            items.Add(MenuAction("New QAT-only toggle", "NewQatToggle", () => AddQuickAccessCommand(true)));
            if (_tree.SelectedNode?.Tag is RibbonDesignNode owner && !IsToolbarEntry(_tree.SelectedNode))
                foreach (string kind in RibbonDesignSnapshot.ChildKinds(owner.Kind)) items.Add(MenuAction(KindLabel(kind), "Add" + kind, () => Add(kind)));
            return;
        }
        items.Add(MenuAction("&Tab", "AddTab", () => Add("Tab")));
        items.Add(MenuAction("&Contextual tab", "AddContextualTab", () => Add("Tab", true)));
        items.Add(MenuAction("&Group", "AddGroup", () => Add("Group"), ParentFor("Group") != null));
        items.Add(new ToolStripSeparator());
        var kinds = RibbonDesignSnapshot.ChildKinds("Group").Concat(new[] { "GalleryTile" }).Where(kind => ParentFor(kind) != null).ToArray();
        foreach (var kind in kinds) items.Add(MenuAction(KindLabel(kind), "Add" + kind, () => Add(kind)));
        if (kinds.Length == 0) items.Add(new ToolStripMenuItem("Select a group to add commands") { Enabled = false });
    }
    private static Color HeaderColor(RibbonDesignNode node) => (Color)TypeDescriptor.GetConverter(typeof(Color)).ConvertFromInvariantString(node.Properties.Single(property => property.Name == "ContextualColor").Value)!;
    internal void SetHeaderColor(Color color)
    {
        if (_tree.SelectedNode?.Tag is not RibbonDesignNode { Kind: "Tab" } node) return;
        node.Properties.Single(property => property.Name == "ContextualColor").Value = TypeDescriptor.GetConverter(typeof(Color)).ConvertToInvariantString(color) ?? "";
        RefreshSelection();
    }
    internal void SetIcon(RibbonDesignIcon icon)
    {
        if (SelectedModel() is not { } node || node.Kind is "Tab" or "Separator" || RibbonDesignSnapshot.IsQuickAccessReference(node.Kind)) return;
        icon.HasRasterImage = node.Icon.HasRasterImage; node.Icon = icon; RefreshSelection();
    }
    private void Add(string kind, bool contextual = false)
    {
        var parent = kind == "Tab" ? _root : ParentFor(kind); if (parent == null) return;
        var created = CreateNode(kind, contextual);
        Children(parent).Add(created); var tree = CreateTree(created); parent.Nodes.Insert(Children(parent).Count - 1, tree);
        parent.Expand(); _tree.SelectedNode = tree;
    }
    private RibbonDesignNode CreateNode(string kind, bool contextual = false)
    {
        var template = _draft.Templates.Single(node => node.Kind == kind);
        var usedNames = new HashSet<string>(_draft.ReservedNames.Concat(_draft.AllNodes.Select(node => node.ComponentName)), StringComparer.OrdinalIgnoreCase);
        string name; int suffix = 1; do { name = "ribbon" + (contextual ? "ContextualTab" : kind) + suffix++; } while (usedNames.Contains(name));
        var created = new RibbonDesignNode { Key = "new:" + Guid.NewGuid().ToString("N"), Kind = kind, ComponentName = name,
            Properties = template.Properties.Select(property => new RibbonDesignProperty { Name = property.Name, Category = property.Category, Description = property.Description, Type = property.Type, Value = property.Value, Options = property.Options.ToArray() }).ToList(),
            Choices = template.Choices.ToList() };
        created.Properties.Single(property => property.Name == "Id").Value = "rk:" + Guid.NewGuid().ToString("N");
        var caption = created.Properties.FirstOrDefault(property => property.Name == "Text"); if (caption != null && kind != "DialogLauncher") caption.Value = RibbonDesignSnapshot.IsQuickAccessReference(kind) ? "" : contextual ? "Contextual tab" : "New " + KindLabel(kind).ToLowerInvariant();
        if (contextual) created.Properties.Single(property => property.Name == "IsContextual").Value = "True";
        return created;
    }
    private void Remove()
    {
        if (!_remove.Enabled || _tree.SelectedNode is not { Tag: RibbonDesignNode } selected) return;
        var parent = selected.Parent; int index = selected.Index; var siblings = Children(parent); siblings.RemoveAt(index); selected.Remove();
        var trees = parent?.Nodes ?? _tree.Nodes;
        _tree.SelectedNode = siblings.Count == 0 ? parent : trees[Math.Min(index, siblings.Count - 1)]; ShowSelection();
    }
    private void MoveNode(int offset)
    {
        if (_tree.SelectedNode is not { Tag: RibbonDesignNode } selected) return;
        var siblings = Children(selected.Parent); int from = selected.Index, to = from + offset;
        if (to < 0 || to >= siblings.Count) return;
        var trees = selected.Parent?.Nodes ?? _tree.Nodes; var model = siblings[from]; siblings.RemoveAt(from); siblings.Insert(to, model);
        selected.Remove(); trees.Insert(to, selected); _tree.SelectedNode = selected;
    }
    private IEnumerable<TreeNode> MoveDestinations()
    {
        if (_tree.SelectedNode is not { Tag: RibbonDesignNode model } selected || InQuickAccess(selected) || model.Kind == "Tab") yield break;
        var excluded = new HashSet<string>(RibbonDesignSnapshot.Flatten(new[] { model }).Select(node => node.Key), StringComparer.Ordinal);
        foreach (var tree in Descendants(_root))
            if (!InQuickAccess(tree) && tree.Tag is RibbonDesignNode parent && !excluded.Contains(parent.Key)
                && RibbonDesignSnapshot.CanAddChild(parent, model.Kind)) yield return tree;
    }
    internal bool MoveSelectionTo(string parentKey, string? row = null)
    {
        var destination = MoveDestinations().FirstOrDefault(tree => tree.Tag is RibbonDesignNode parent && parent.Key == parentKey);
        if (destination?.Tag is not RibbonDesignNode parent || _tree.SelectedNode is not { Tag: RibbonDesignNode model } selected) return false;
        var layout = parent.Properties.FirstOrDefault(property => property.Name == "Layout")?.Value;
        if (parent.Kind == "Group" && layout is "TwoRows" or "ThreeRows")
        {
            var property = model.Properties.FirstOrDefault(value => value.Name == "Row");
            if (property != null)
            {
                row ??= property.Value;
                if (row is not ("First" or "Second" or "Third")) return false;
                property.Value = layout == "TwoRows" && row == "Third" ? "Second" : row;
            }
        }
        Children(selected.Parent).Remove(model); parent.Children.Add(model);
        selected.Remove(); destination.Nodes.Add(selected); destination.Expand(); _tree.SelectedNode = selected; selected.EnsureVisible(); ShowSelection();
        return true;
    }
    internal Form CreateMoveDialog()
    {
        var dialog = new Form { Text = "Move item", Name = "MoveItemDialog", StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(560, 250), MinimumSize = new Size(480, 280), ShowInTaskbar = false, MinimizeBox = false,
            MaximizeBox = false, Font = Font, AutoScaleMode = AutoScaleMode.Dpi, Padding = new Padding(12) };
        var layout = ColumnLayout(); layout.RowCount = 6;
        var destination = new ComboBox { Name = "MoveDestination", DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        foreach (var tree in MoveDestinations()) destination.Items.Add(new MoveDestination(tree));
        var row = new ComboBox { Name = "MoveRow", DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        var explanation = new Label { Name = "MoveExplanation", Text = "Size policy is preserved. Large commands span all rows; use Medium or Small to place a command within one row.", AutoSize = true, Dock = DockStyle.Fill, MaximumSize = new Size(520, 0) };
        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var accept = new Button { Name = "AcceptMove", Text = "Move", AutoSize = true, Enabled = destination.Items.Count > 0 };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        void RefreshRow()
        {
            row.Items.Clear();
            var parent = (destination.SelectedItem as MoveDestination)?.Tree.Tag as RibbonDesignNode;
            var mode = parent?.Properties.FirstOrDefault(value => value.Name == "Layout")?.Value;
            row.Enabled = parent?.Kind == "Group" && (mode is "TwoRows" or "ThreeRows") && SelectedModel()?.Properties.Any(value => value.Name == "Row") == true;
            row.Items.AddRange(mode == "ThreeRows" ? new object[] { "First", "Second", "Third" } : new object[] { "First", "Second" });
            string current = SelectedModel()?.Properties.FirstOrDefault(value => value.Name == "Row")?.Value ?? "First";
            row.SelectedItem = row.Items.Contains(current) ? current : "Second";
        }
        destination.SelectedIndexChanged += (_, _) => RefreshRow();
        if (destination.Items.Count > 0) destination.SelectedIndex = 0;
        accept.Click += (_, _) =>
        {
            if (destination.SelectedItem is MoveDestination target && target.Tree.Tag is RibbonDesignNode parent && MoveSelectionTo(parent.Key, row.Enabled ? row.SelectedItem?.ToString() : null)) dialog.DialogResult = DialogResult.OK;
        };
        actions.Controls.Add(cancel); actions.Controls.Add(accept);
        layout.Controls.Add(new Label { Text = "Destination tab, group or menu", AutoSize = true }, 0, 0); layout.Controls.Add(destination, 0, 1);
        layout.Controls.Add(new Label { Text = "Row in destination group", AutoSize = true }, 0, 2); layout.Controls.Add(row, 0, 3);
        layout.Controls.Add(explanation, 0, 4); layout.Controls.Add(actions, 0, 5); dialog.Controls.Add(layout);
        dialog.AcceptButton = accept; dialog.CancelButton = cancel;
        return dialog;
    }
    private sealed class MoveDestination(TreeNode tree)
    {
        internal TreeNode Tree { get; } = tree;
        public override string ToString() => Tree.FullPath + " (" + (Tree.Tag as RibbonDesignNode)?.ComponentName + ")";
    }
    private string SourceCaption(string key) => _draft.CommandNodes.FirstOrDefault(node => node.Key == key) is { } command
        ? string.IsNullOrWhiteSpace(command.Caption) ? command.ComponentName : command.Caption
        : _draft.QuickAccessSources.FirstOrDefault(source => source.Key == key)?.Caption ?? "(No source)";
    private string QuickAccessLabel(RibbonDesignNode entry)
    {
        string alias = entry.Properties.FirstOrDefault(property => property.Name == "Text")?.Value ?? "";
        return (alias.Length == 0 ? SourceCaption(entry.SourceKey) : alias) + (entry.Kind == "OwnedQat" ? "  [Owned command]" : "  [Reference]");
    }
    private void RebuildQuickAccessTree(string? selectKey = null)
    {
        _qatEntries.Nodes.Clear(); _qatCommands.Nodes.Clear();
        foreach (var entry in _draft.QuickAccessItems) _qatEntries.Nodes.Add(new TreeNode(QuickAccessLabel(entry)) { Tag = entry });
        foreach (var command in _draft.CatalogCommands) _qatCommands.Nodes.Add(CreateTree(command));
        _qatRoot.Expand(); _qatEntries.Expand(); _qatCommands.Expand();
        if (selectKey != null)
        {
            _tree.SelectedNode = Descendants(_qatRoot).FirstOrDefault(tree => tree.Tag is RibbonDesignNode node && node.Key == selectKey) ?? _qatEntries;
            ShowSelection();
        }
    }
    private IEnumerable<RibbonDesignSource> AvailableQuickAccessSources()
    {
        var declarations = _draft.CatalogCommands.Select(node => new RibbonDesignSource { Key = node.Key, Kind = node.Kind, Caption = node.Caption, Category = "Commands without a tab" })
            .Concat(_draft.Tabs.SelectMany(tab => tab.Children.SelectMany(group => new[] { group }.Concat(group.Children)).Select(node =>
                new RibbonDesignSource { Key = node.Key, Kind = node.Kind, Caption = node.Caption, Category = tab.Caption })));
        var currentKeys = new HashSet<string>(_draft.CommandNodes.Select(node => node.Key), StringComparer.Ordinal);
        return declarations.Concat(_draft.QuickAccessSources.Where(source => !_initialCommandKeys.Contains(source.Key) || currentKeys.Contains(source.Key)))
            .Where(source => RibbonDesignSnapshot.QuickAccessKind(source.Kind).Length != 0).GroupBy(source => source.Key, StringComparer.Ordinal).Select(group => group.First());
    }
    internal void AddQuickAccessReference(string sourceKey)
    {
        var source = AvailableQuickAccessSources().FirstOrDefault(entry => entry.Key == sourceKey) ?? throw new ArgumentException("Choose an available QAT command.");
        var reference = CreateNode(RibbonDesignSnapshot.QuickAccessKind(source.Kind)); reference.SourceKey = source.Key;
        _draft.QuickAccessItems.Add(reference); RebuildQuickAccessTree(reference.Key);
    }
    internal void AddQuickAccessCommand(bool toggle)
    {
        var source = CreateNode(toggle ? "Toggle" : "Button"); _draft.CatalogCommands.Add(source);
        AddQuickAccessReference(source.Key); RebuildQuickAccessTree(source.Key);
    }
    internal void ChangeQuickAccessSource(string entryKey, string sourceKey)
    {
        var entry = _draft.QuickAccessItems.Single(node => node.Key == entryKey);
        var source = AvailableQuickAccessSources().FirstOrDefault(item => item.Key == sourceKey) ?? throw new ArgumentException("Choose an available QAT source.");
        if (RibbonDesignSnapshot.QuickAccessKind(source.Kind) != entry.Kind) throw new ArgumentException("Choose a compatible source for this QAT entry.");
        entry.SourceKey = source.Key; RebuildQuickAccessTree(entry.Key);
    }
    private void EditQuickAccessSource()
    {
        if (_tree.SelectedNode?.Tag is not RibbonDesignNode entry || !IsToolbarEntry(_tree.SelectedNode)) return;
        var source = Descendants(_root).FirstOrDefault(tree => !IsToolbarEntry(tree) && tree.Tag is RibbonDesignNode node && node.Key == entry.SourceKey);
        if (source != null) { _tree.SelectedNode = source; source.EnsureVisible(); }
    }
    internal Form CreateQuickAccessPicker(string? entryKey = null)
    {
        var picker = new Form { Name = "QuickAccessSourcePicker", Text = "Add command to Quick Access Toolbar", StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(520, 400), MinimumSize = new Size(380, 300), Font = Font, AutoScaleMode = AutoScaleMode.Dpi, ShowInTaskbar = false, MinimizeBox = false, MaximizeBox = false, Padding = new Padding(12) };
        var layout = ColumnLayout(); layout.RowCount = 4;
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var search = new TextBox { Name = "QatSourceSearch", Dock = DockStyle.Fill, AccessibleName = "Search available QAT commands" };
        var list = new ListBox { Name = "QatSourceChoices", Dock = DockStyle.Fill, IntegralHeight = false, AccessibleName = "Available QAT commands" };
        var target = entryKey == null ? null : _draft.QuickAccessItems.Single(entry => entry.Key == entryKey);
        var choices = AvailableQuickAccessSources().Where(source => target == null || RibbonDesignSnapshot.QuickAccessKind(source.Kind) == target.Kind).Select(source => new QuickAccessChoice(source)).ToArray();
        void Filter()
        {
            list.Items.Clear(); foreach (var choice in choices.Where(choice => choice.ToString().IndexOf(search.Text, StringComparison.CurrentCultureIgnoreCase) >= 0)) list.Items.Add(choice);
            if (list.Items.Count != 0) list.SelectedIndex = 0;
        }
        search.TextChanged += (_, _) => Filter(); Filter();
        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
        var add = new Button { Name = "AcceptQatSource", Text = target == null ? "Add" : "Change", AutoSize = true, Enabled = list.SelectedItem != null };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        list.SelectedIndexChanged += (_, _) => add.Enabled = list.SelectedItem != null;
        void Accept()
        {
            if (list.SelectedItem is not QuickAccessChoice choice) return;
            if (target == null) AddQuickAccessReference(choice.Source.Key); else ChangeQuickAccessSource(target.Key, choice.Source.Key);
            picker.DialogResult = DialogResult.OK;
        }
        add.Click += (_, _) => Accept(); list.DoubleClick += (_, _) => Accept();
        actions.Controls.Add(cancel); actions.Controls.Add(add); picker.AcceptButton = add; picker.CancelButton = cancel;
        layout.Controls.Add(new Label { Text = "Choose an existing command or group. Its state and handlers are shared.", AutoSize = true, Dock = DockStyle.Fill }, 0, 0);
        layout.Controls.Add(search, 0, 1); layout.Controls.Add(list, 0, 2); layout.Controls.Add(actions, 0, 3); picker.Controls.Add(layout);
        return picker;
    }
    private sealed class QuickAccessChoice(RibbonDesignSource source)
    {
        internal RibbonDesignSource Source { get; } = source;
        public override string ToString() => (string.IsNullOrWhiteSpace(Source.Caption) ? Source.Key : Source.Caption) + " — " + Source.Category;
    }
    internal void AcceptDraft()
    {
        try
        {
            if (!ValidateChildren()) return;
            _draft.Validate(); var error = _commit(_draft);
            if (error != null) { MessageBox.Show(this, error, "Edit Ribbon", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
            DialogResult = DialogResult.OK;
        }
        catch (Exception error) { MessageBox.Show(this, error.Message, "Edit Ribbon", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void PreviewTheme()
    {
        if (_render == null) return;
        try
        {
            using var dialog = CreateThemePreview();
            dialog.ShowDialog(this);
        }
        catch (Exception error) { MessageBox.Show(this, error.Message, "Theme preview", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    internal Form CreateThemePreview()
    {
        var render = _render ?? throw new InvalidOperationException("Theme preview is unavailable.");
        var dialog = new Form { Text = "Ribbon theme preview", StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(1120, 680), MinimumSize = new Size(660, 420), ShowInTaskbar = false, MinimizeBox = false,
            Font = Font, AutoScaleDimensions = new SizeF(96, 96), AutoScaleMode = AutoScaleMode.Dpi };
        try
        {
            var rtl = new CheckBox { Name = "ThemePreviewRtl", Text = "Preview right-to-left", AutoSize = true,
                Checked = _draft.PreviewRightToLeft == true, Margin = new Padding(10, 6, 6, 6) };
            var tools = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
            tools.Controls.Add(rtl);
            var views = new TabControl { Name = "ThemePreviewTabs", Dock = DockStyle.Fill };
            PictureBox Add(string caption)
            {
                var picture = new PictureBox { SizeMode = PictureBoxSizeMode.Normal };
                picture.Disposed += (_, _) => picture.Image?.Dispose();
                var page = new TabPage(caption) { AutoScroll = true }; page.Controls.Add(picture); views.TabPages.Add(page);
                return picture;
            }
            var ribbon = Add("Ribbon"); var backstage = Add("Backstage");
            void UpdatePreview()
            {
                bool? originalDirection = _draft.PreviewRightToLeft;
                try
                {
                    _draft.PreviewRightToLeft = rtl.Checked;
                    var result = render(_draft);
                    UpdateImage(ribbon, result.RibbonPng); UpdateImage(backstage, result.BackstagePng);
                }
                finally { _draft.PreviewRightToLeft = originalDirection; }
            }
            static void UpdateImage(PictureBox picture, string png)
            {
                using var stream = new MemoryStream(Convert.FromBase64String(png)); using var decoded = Image.FromStream(stream);
                var old = picture.Image; picture.Image = new Bitmap(decoded); picture.Size = picture.Image.Size; old?.Dispose();
            }
            UpdatePreview();
            rtl.CheckedChanged += (_, _) =>
            {
                try { UpdatePreview(); }
                catch (Exception error) { MessageBox.Show(dialog, error.Message, dialog.Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            dialog.Controls.Add(views);
            dialog.Controls.Add(tools);
            dialog.Controls.Add(new Label { Text = "Static draft preview. Native page content keeps its application styling.", Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) });
            dialog.Load += (_, _) =>
            {
                var area = Screen.FromControl(this).WorkingArea;
                dialog.MinimumSize = new Size(Math.Min(dialog.MinimumSize.Width, area.Width), Math.Min(dialog.MinimumSize.Height, area.Height));
                dialog.Size = new Size(Math.Min(dialog.Width, area.Width), Math.Min(dialog.Height, area.Height));
            };
            return dialog;
        }
        catch { dialog.Dispose(); throw; }
    }

    private sealed class RibbonRootProperties(RibbonDesignSnapshot draft)
    {
        [Category("Design"), DisplayName("(Name)"), Description("The programmatic component name used in generated code. Displayed text and stable Id are separate.")]
        public string Name { get => draft.ComponentName; set => draft.ComponentName = value; }
        [Category("Structure"), Description("The number of authored tabs in this ribbon."), ReadOnly(true)]
        public int Tabs => draft.Tabs.Count;
        [Category("Appearance"), DisplayName("Accent color"), DefaultValue(typeof(Color), ""),
            Description("Select an opaque color or reset to use the theme accent.")]
        public Color AccentColor
        {
            get => (Color)TypeDescriptor.GetConverter(typeof(Color)).ConvertFromInvariantString(draft.AccentColor ?? "")!;
            set
            {
                if (!value.IsEmpty && value.A != 255) throw new ArgumentException("Choose an opaque accent or reset to Empty.");
                draft.AccentColor = TypeDescriptor.GetConverter(typeof(Color)).ConvertToInvariantString(value);
            }
        }
        [Category("Appearance"), DisplayName("Color title bar"), DefaultValue(false),
            Description("Use the theme's colored caption or ribbon accent. Explicit form colors take precedence.")]
        public bool IsTitleBarAccented { get => draft.IsTitleBarAccented ?? false; set => draft.IsTitleBarAccented = value; }
        [Category("Feature availability"), DisplayName("Enable Simplified Ribbon"), Description("Turn off to show Classic while retaining the requested layout and Simplified settings.")]
        public bool IsSimplifiedRibbonEnabled { get => draft.IsSimplifiedRibbonEnabled ?? true; set => draft.IsSimplifiedRibbonEnabled = value; }
        [Category("Feature availability"), DisplayName("Allow Ribbon customization"), Description("Allow users to customize tabs, groups and commands.")]
        public bool CanUserCustomizeRibbon { get => draft.CanUserCustomizeRibbon ?? true; set => draft.CanUserCustomizeRibbon = value; }
        [Category("Feature availability"), DisplayName("Allow QAT customization"), Description("Allow users to add, remove and reorder toolbar commands.")]
        public bool CanUserCustomizeQuickAccess { get => draft.CanUserCustomizeQuickAccess ?? true; set => draft.CanUserCustomizeQuickAccess = value; }
        [Category("Feature availability"), DisplayName("Allow QAT positioning"), Description("Allow users to move the Quick Access Toolbar.")]
        public bool CanUserRepositionQuickAccess { get => draft.CanUserRepositionQuickAccess ?? true; set => draft.CanUserRepositionQuickAccess = value; }
        [Category("Feature availability"), DisplayName("Allow QAT show/hide"), Description("Allow users to show or hide the Quick Access Toolbar.")]
        public bool CanUserToggleQuickAccessVisibility { get => draft.CanUserToggleQuickAccessVisibility ?? true; set => draft.CanUserToggleQuickAccessVisibility = value; }
        [Category("Feature availability"), DisplayName("Allow user minimize/restore"), Description("Allow users to minimize and restore the ribbon.")]
        public bool CanUserMinimizeRibbon { get => draft.CanUserMinimizeRibbon ?? true; set => draft.CanUserMinimizeRibbon = value; }
        [Category("Feature availability"), DisplayName("Allow layout switching"), Description("Allow users to switch between Classic and Simplified when available.")]
        public bool CanUserChangeLayoutMode { get => draft.CanUserChangeLayoutMode ?? true; set => draft.CanUserChangeLayoutMode = value; }
        [Category("Feature availability"), DisplayName("Allow density switching"), Description("Allow user-facing density selectors in the application.")]
        public bool CanUserChangeDensity { get => draft.CanUserChangeDensity ?? true; set => draft.CanUserChangeDensity = value; }
    }
    private sealed class QuickAccessRootProperties(RibbonDesignSnapshot draft)
    {
        public enum Placement { TabRow, BelowRibbon, TitleBar }
        public enum Appearance { Original, ForegroundTint, WhiteOverlay, ColorWithGlow, AdaptiveColor }
        [Category("Toolbar"), DisplayName("Icon appearance"), Description("How icons look on a colored title bar or tab strip. Overflow menus retain their original artwork.")]
        public Appearance IconAppearance
        {
            get => (Appearance)Enum.Parse(typeof(Appearance), draft.QuickAccessIconAppearance ?? nameof(Appearance.Original));
            set => draft.QuickAccessIconAppearance = value.ToString();
        }
        [Category("Toolbar"), Description("Show the toolbar without discarding its commands.")]
        public bool Visible { get => draft.QuickAccessVisible; set => draft.QuickAccessVisible = value; }
        [Category("Toolbar"), Description("TitleBar uses the associated RibbonForm caption, with the existing TabRow fallback when unavailable.")]
        public Placement Position { get => (Placement)Enum.Parse(typeof(Placement), draft.QuickAccessPosition); set => draft.QuickAccessPosition = value.ToString(); }
        [Category("Toolbar"), ReadOnly(true)] public int Entries => draft.QuickAccessItems.Count;
    }
    internal sealed class DraftProperties(RibbonDesignNode node, bool named = true,
        IEnumerable<RibbonDesignProperty>? extra = null, bool showContextual = false, RibbonDesignNode? nameOwner = null) : CustomTypeDescriptor
    {
        public override string GetClassName() => node.Kind;
        public override string GetComponentName() => node.ComponentName;
        public override PropertyDescriptorCollection GetProperties() => GetProperties(null);
        public override PropertyDescriptorCollection GetProperties(Attribute[]? attributes) => new((named ? new PropertyDescriptor[] { new ComponentNameProperty(nameOwner ?? node) } : Array.Empty<PropertyDescriptor>())
            .Concat(node.Properties.Where(property => showContextual || node.Kind != "Tab" || property.Name is not ("IsContextual" or "ContextualColor"))
                .Concat(extra ?? Enumerable.Empty<RibbonDesignProperty>()).Select(property => (PropertyDescriptor)new DraftProperty(property))).ToArray());
        public override object GetPropertyOwner(PropertyDescriptor? propertyDescriptor) => this;
    }
    private sealed class ComponentNameProperty(RibbonDesignNode node) : PropertyDescriptor("(Name)", new Attribute[]
    {
        new CategoryAttribute("Design"), new DescriptionAttribute("The programmatic component name used in generated code. Displayed Text and stable Id are separate.")
    })
    {
        public override Type ComponentType => typeof(DraftProperties);
        public override Type PropertyType => typeof(string);
        public override bool IsReadOnly => false;
        public override object GetValue(object? component) => node.ComponentName;
        public override void SetValue(object? component, object? value) => node.ComponentName = value?.ToString() ?? "";
        public override bool CanResetValue(object component) => false;
        public override void ResetValue(object component) { }
        public override bool ShouldSerializeValue(object component) => false;
    }
    private sealed class DraftProperty : PropertyDescriptor
    {
        private readonly RibbonDesignProperty _property;
        internal DraftProperty(RibbonDesignProperty property) : base(property.Name, new Attribute[] { new CategoryAttribute(property.Category), new DescriptionAttribute(property.Description) }) => _property = property;
        public override Type ComponentType => typeof(DraftProperties);
        public override Type PropertyType => _property.Type switch { "Boolean" => typeof(bool), "Int32" => typeof(int), "Single" => typeof(float), "Color" => typeof(Color), _ => typeof(string) };
        public override bool IsReadOnly => false;
        public override bool CanResetValue(object component) => false;
        public override void ResetValue(object component) { }
        public override bool ShouldSerializeValue(object component) => true;
        public override TypeConverter Converter => _property.Options.Length == 0 ? TypeDescriptor.GetConverter(PropertyType)
            : _property.Type == "RibbonSizePolicy" ? new SizePolicyChoiceConverter(_property.Options) : new ChoiceConverter(_property.Options);
        public override object? GetValue(object? component) => PropertyType == typeof(string) ? _property.Value : Converter.ConvertFromInvariantString(_property.Value);
        public override void SetValue(object? component, object? value)
        {
            _property.Value = _property.Type == "RibbonSizePolicy" ? (string)Converter.ConvertFromInvariantString(value?.ToString() ?? "")!
                : PropertyType == typeof(string) ? value?.ToString() ?? "" : Converter.ConvertToInvariantString(value) ?? "";
            OnValueChanged(component, EventArgs.Empty);
        }
    }
    private class ChoiceConverter(string[] choices) : StringConverter
    {
        protected string[] Choices { get; } = choices;
        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext? context) => true;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context) => new(Choices);
    }
    private sealed class SizePolicyChoiceConverter(string[] choices) : ChoiceConverter(choices)
    {
        private static string Caption(string value)
        {
            var sizes = value.Split(',').Select(size => size.Trim()).ToArray();
            return sizes.Distinct(StringComparer.Ordinal).Count() == 1 ? "Fixed " + sizes[0] : string.Join(" → ", sizes);
        }
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
            destinationType == typeof(string) && value is string policy ? Caption(policy) : base.ConvertTo(context, culture, value, destinationType);
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is string text)
                return Choices.FirstOrDefault(choice => choice == text || Caption(choice) == text)
                    ?? throw new FormatException("Select a size policy from the list.");
            return base.ConvertFrom(context, culture, value);
        }
    }
}
