#nullable disable

namespace RibbonKit.WinForms.Samples;

partial class ControlSamplesWindow
{
    private TableLayoutPanel _layout;
    private FlowLayoutPanel _tools;
    private CheckBox _rtl;
    private CheckBox _short;
    private CheckBox _ribbonRtl;
    private RibbonContentFrame _languageFrame;
    private RibbonContentFrame _arrowsFrame;
    private ComboBox _language;
    private ComboBox _scrollArrows;
    private GroupBox _listsSection;
    private TableLayoutPanel _listGrid;
    private GroupBox _listGroup;
    private Panel _listWell;
    private RibbonContentFrame _listFrame;
    private ListBox _list;
    private GroupBox _checklistGroup;
    private Panel _checklistWell;
    private RibbonContentFrame _checklistFrame;
    private CheckedListBox _checklist;
    private GroupBox _treeGroup;
    private Panel _treeWell;
    private RibbonContentFrame _treeFrame;
    private TreeView _tree;
    private GroupBox _detailsGroup;
    private Panel _detailsWell;
    private RibbonContentFrame _detailsFrame;
    private ListView _details;
    private ColumnHeader _documentColumn;
    private ColumnHeader _revisionColumn;
    private GroupBox _fieldsSection;
    private UserControl _content;
    private TableLayoutPanel _fieldLayout;
    private GroupBox _inputs;
    private TableLayoutPanel _editorRows;
    private FlowLayoutPanel _commands;
    private FlowLayoutPanel _choices;
    private Label _nameLabel;
    private Label _statusLabel;
    private Label _copiesLabel;
    private Label _ltrLabel;
    private RibbonContentFrame _fieldFrame;
    private RibbonContentFrame _choiceFrame;
    private RibbonContentFrame _copiesFrame;
    private RibbonContentFrame _ltrFrame;
    private TextBox _field;
    private ComboBox _choice;
    private NumericUpDown _copies;
    private Button _apply;
    private CheckBox _check;
    private RadioButton _compact;
    private RadioButton _detailed;
    private TextBox _explicitLeft;
    private GroupBox _notesGroup;
    private Panel _notesWell;
    private RibbonContentFrame _notesFrame;
    private TextBox _notes;

    private void InitializeComponent()
    {
        _layout = new TableLayoutPanel();
        _tools = new FlowLayoutPanel();
        _rtl = new CheckBox();
        _short = new CheckBox();
        _ribbonRtl = new CheckBox();
        _languageFrame = new RibbonContentFrame();
        _language = new ComboBox();
        _arrowsFrame = new RibbonContentFrame();
        _scrollArrows = new ComboBox();
        _listsSection = new GroupBox();
        _listGrid = new TableLayoutPanel();
        _listGroup = new GroupBox();
        _listWell = new Panel();
        _listFrame = new RibbonContentFrame();
        _list = new ListBox();
        _checklistGroup = new GroupBox();
        _checklistWell = new Panel();
        _checklistFrame = new RibbonContentFrame();
        _checklist = new CheckedListBox();
        _treeGroup = new GroupBox();
        _treeWell = new Panel();
        _treeFrame = new RibbonContentFrame();
        _tree = new TreeView();
        _detailsGroup = new GroupBox();
        _detailsWell = new Panel();
        _detailsFrame = new RibbonContentFrame();
        _details = new ListView();
        _documentColumn = new ColumnHeader();
        _revisionColumn = new ColumnHeader();
        _fieldsSection = new GroupBox();
        _content = new UserControl();
        _fieldLayout = new TableLayoutPanel();
        _inputs = new GroupBox();
        _editorRows = new TableLayoutPanel();
        _commands = new FlowLayoutPanel();
        _nameLabel = new Label();
        _fieldFrame = new RibbonContentFrame();
        _field = new TextBox();
        _statusLabel = new Label();
        _choiceFrame = new RibbonContentFrame();
        _choice = new ComboBox();
        _copiesLabel = new Label();
        _copiesFrame = new RibbonContentFrame();
        _copies = new NumericUpDown();
        _apply = new Button();
        _choices = new FlowLayoutPanel();
        _check = new CheckBox();
        _compact = new RadioButton();
        _detailed = new RadioButton();
        _ltrLabel = new Label();
        _ltrFrame = new RibbonContentFrame();
        _explicitLeft = new TextBox();
        _notesGroup = new GroupBox();
        _notesWell = new Panel();
        _notesFrame = new RibbonContentFrame();
        _notes = new TextBox();
        _layout.SuspendLayout();
        _tools.SuspendLayout();
        _languageFrame.SuspendLayout();
        _arrowsFrame.SuspendLayout();
        _listsSection.SuspendLayout();
        _listGrid.SuspendLayout();
        _listGroup.SuspendLayout();
        _listWell.SuspendLayout();
        _listFrame.SuspendLayout();
        _checklistGroup.SuspendLayout();
        _checklistWell.SuspendLayout();
        _checklistFrame.SuspendLayout();
        _treeGroup.SuspendLayout();
        _treeWell.SuspendLayout();
        _treeFrame.SuspendLayout();
        _detailsGroup.SuspendLayout();
        _detailsWell.SuspendLayout();
        _detailsFrame.SuspendLayout();
        _fieldsSection.SuspendLayout();
        _content.SuspendLayout();
        _fieldLayout.SuspendLayout();
        _inputs.SuspendLayout();
        _editorRows.SuspendLayout();
        _commands.SuspendLayout();
        _fieldFrame.SuspendLayout();
        _choiceFrame.SuspendLayout();
        _copiesFrame.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_copies).BeginInit();
        _choices.SuspendLayout();
        _ltrFrame.SuspendLayout();
        _notesGroup.SuspendLayout();
        _notesWell.SuspendLayout();
        _notesFrame.SuspendLayout();
        SuspendLayout();
        // 
        // _layout
        // 
        _layout.ColumnCount = 2;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
        _layout.Controls.Add(_tools, 0, 0);
        _layout.Controls.Add(_listsSection, 0, 1);
        _layout.Controls.Add(_fieldsSection, 1, 1);
        _layout.SetColumnSpan(_tools, 2);
        _layout.Dock = DockStyle.Fill;
        _layout.Location = new Point(0, 0);
        _layout.Margin = new Padding(4, 4, 4, 4);
        _layout.Name = "_layout";
        _layout.Padding = new Padding(15, 15, 15, 15);
        _layout.RowCount = 2;
        _layout.RowStyles.Add(new RowStyle());
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _layout.Size = new Size(1560, 650);
        _layout.TabIndex = 0;
        // 
        // _tools
        // 
        _tools.AutoSize = true;
        _tools.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _tools.Controls.Add(_rtl);
        _tools.Controls.Add(_short);
        _tools.Controls.Add(_ribbonRtl);
        _tools.Controls.Add(_languageFrame);
        _tools.Controls.Add(_arrowsFrame);
        _tools.Dock = DockStyle.Fill;
        _tools.Location = new Point(19, 19);
        _tools.Margin = new Padding(4, 4, 4, 4);
        _tools.Name = "_tools";
        _tools.Size = new Size(1522, 46);
        _tools.TabIndex = 0;
        _tools.WrapContents = false;
        // 
        // _rtl
        // 
        _rtl.Anchor = AnchorStyles.Left;
        _rtl.AutoSize = true;
        _rtl.Location = new Point(4, 11);
        _rtl.Margin = new Padding(4, 4, 4, 4);
        _rtl.Name = "_rtl";
        _rtl.Size = new Size(114, 24);
        _rtl.TabIndex = 0;
        _rtl.Text = "Right-to-left";
        // 
        // _short
        // 
        _short.Anchor = AnchorStyles.Left;
        _short.AutoSize = true;
        _short.Location = new Point(126, 11);
        _short.Margin = new Padding(4, 4, 4, 4);
        _short.Name = "_short";
        _short.Size = new Size(110, 24);
        _short.TabIndex = 1;
        _short.Text = "Fewer items";
        // 
        // _ribbonRtl
        // 
        _ribbonRtl.Anchor = AnchorStyles.Left;
        _ribbonRtl.AutoSize = true;
        _ribbonRtl.Location = new Point(244, 11);
        _ribbonRtl.Margin = new Padding(4, 4, 4, 4);
        _ribbonRtl.Name = "_ribbonRtl";
        _ribbonRtl.Size = new Size(102, 24);
        _ribbonRtl.TabIndex = 2;
        _ribbonRtl.Text = "RTL ribbon";
        // 
        // _languageFrame
        // 
        _languageFrame.Controls.Add(_language);
        _languageFrame.Location = new Point(354, 4);
        _languageFrame.Margin = new Padding(4, 4, 4, 4);
        _languageFrame.Name = "_languageFrame";
        _languageFrame.Padding = new Padding(10, 4, 10, 4);
        _languageFrame.Size = new Size(158, 38);
        _languageFrame.TabIndex = 3;
        // 
        // _language
        // 
        _language.AccessibleName = "Ribbon language";
        _language.DropDownStyle = ComboBoxStyle.DropDownList;
        _language.Items.AddRange(new object[] { "English", "العربية" });
        _language.Location = new Point(10, 4);
        _language.Margin = new Padding(4, 4, 4, 4);
        _language.Name = "_language";
        _language.Size = new Size(136, 28);
        _language.TabIndex = 0;
        // 
        // _arrowsFrame
        // 
        _arrowsFrame.Controls.Add(_scrollArrows);
        _arrowsFrame.Location = new Point(520, 4);
        _arrowsFrame.Margin = new Padding(4, 4, 4, 4);
        _arrowsFrame.Name = "_arrowsFrame";
        _arrowsFrame.Padding = new Padding(10, 4, 10, 4);
        _arrowsFrame.Size = new Size(160, 38);
        _arrowsFrame.TabIndex = 4;
        // 
        // _scrollArrows
        // 
        _scrollArrows.AccessibleName = "Scrollbar arrows";
        _scrollArrows.DropDownStyle = ComboBoxStyle.DropDownList;
        _scrollArrows.Items.AddRange(new object[] { "Default arrows", "Show arrows", "Hide arrows" });
        _scrollArrows.Location = new Point(10, 4);
        _scrollArrows.Margin = new Padding(4, 4, 4, 4);
        _scrollArrows.Name = "_scrollArrows";
        _scrollArrows.Size = new Size(139, 28);
        _scrollArrows.TabIndex = 0;
        // 
        // _listsSection
        // 
        _listsSection.Controls.Add(_listGrid);
        _listsSection.Dock = DockStyle.Fill;
        _listsSection.Location = new Point(19, 73);
        _listsSection.Margin = new Padding(4);
        _listsSection.Name = "_listsSection";
        _listsSection.Padding = new Padding(8);
        _listsSection.Size = new Size(634, 558);
        _listsSection.TabIndex = 1;
        _listsSection.TabStop = false;
        _listsSection.Text = "Lists and trees";
        // 
        // _listGrid
        // 
        _listGrid.ColumnCount = 2;
        _listGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _listGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _listGrid.Controls.Add(_listGroup, 0, 0);
        _listGrid.Controls.Add(_checklistGroup, 1, 0);
        _listGrid.Controls.Add(_treeGroup, 0, 1);
        _listGrid.Controls.Add(_detailsGroup, 1, 1);
        _listGrid.Dock = DockStyle.Fill;
        _listGrid.Location = new Point(8, 30);
        _listGrid.Margin = new Padding(4, 4, 4, 4);
        _listGrid.Name = "_listGrid";
        _listGrid.Padding = new Padding(8, 8, 8, 8);
        _listGrid.RowCount = 2;
        _listGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _listGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _listGrid.Size = new Size(618, 520);
        _listGrid.TabIndex = 0;
        // 
        // _listGroup
        // 
        _listGroup.Controls.Add(_listWell);
        _listGroup.Dock = DockStyle.Fill;
        _listGroup.Location = new Point(12, 12);
        _listGroup.Margin = new Padding(4, 4, 4, 4);
        _listGroup.Name = "_listGroup";
        _listGroup.Padding = new Padding(10, 10, 10, 10);
        _listGroup.Size = new Size(293, 244);
        _listGroup.TabIndex = 0;
        _listGroup.TabStop = false;
        _listGroup.Text = "ListBox";
        // 
        // _listWell
        // 
        _listWell.Controls.Add(_listFrame);
        _listWell.Dock = DockStyle.Fill;
        _listWell.Location = new Point(10, 30);
        _listWell.Margin = new Padding(4, 4, 4, 4);
        _listWell.Name = "_listWell";
        _listWell.Size = new Size(273, 204);
        _listWell.TabIndex = 0;
        // 
        // _listFrame
        // 
        _listFrame.Controls.Add(_list);
        _listFrame.Dock = DockStyle.Fill;
        _listFrame.Location = new Point(0, 0);
        _listFrame.Margin = new Padding(4, 4, 4, 4);
        _listFrame.Name = "_listFrame";
        _listFrame.Padding = new Padding(4, 4, 4, 4);
        _listFrame.Size = new Size(273, 204);
        _listFrame.TabIndex = 0;
        // 
        // _list
        // 
        _list.AccessibleName = "ListBox";
        _list.BorderStyle = BorderStyle.None;
        _list.Dock = DockStyle.Fill;
        _list.IntegralHeight = false;
        _list.Location = new Point(4, 4);
        _list.Margin = new Padding(4, 4, 4, 4);
        _list.Name = "_list";
        _list.Size = new Size(265, 196);
        _list.TabIndex = 0;
        // 
        // _checklistGroup
        // 
        _checklistGroup.Controls.Add(_checklistWell);
        _checklistGroup.Dock = DockStyle.Fill;
        _checklistGroup.Location = new Point(313, 12);
        _checklistGroup.Margin = new Padding(4, 4, 4, 4);
        _checklistGroup.Name = "_checklistGroup";
        _checklistGroup.Padding = new Padding(10, 10, 10, 10);
        _checklistGroup.Size = new Size(293, 244);
        _checklistGroup.TabIndex = 1;
        _checklistGroup.TabStop = false;
        _checklistGroup.Text = "CheckedListBox";
        // 
        // _checklistWell
        // 
        _checklistWell.Controls.Add(_checklistFrame);
        _checklistWell.Dock = DockStyle.Fill;
        _checklistWell.Location = new Point(10, 30);
        _checklistWell.Margin = new Padding(4, 4, 4, 4);
        _checklistWell.Name = "_checklistWell";
        _checklistWell.Size = new Size(273, 204);
        _checklistWell.TabIndex = 0;
        // 
        // _checklistFrame
        // 
        _checklistFrame.Controls.Add(_checklist);
        _checklistFrame.Dock = DockStyle.Fill;
        _checklistFrame.Location = new Point(0, 0);
        _checklistFrame.Margin = new Padding(4, 4, 4, 4);
        _checklistFrame.Name = "_checklistFrame";
        _checklistFrame.Padding = new Padding(4, 4, 4, 4);
        _checklistFrame.Size = new Size(273, 204);
        _checklistFrame.TabIndex = 0;
        // 
        // _checklist
        // 
        _checklist.AccessibleName = "CheckedListBox";
        _checklist.BorderStyle = BorderStyle.None;
        _checklist.CheckOnClick = true;
        _checklist.Dock = DockStyle.Fill;
        _checklist.IntegralHeight = false;
        _checklist.Location = new Point(4, 4);
        _checklist.Margin = new Padding(4, 4, 4, 4);
        _checklist.Name = "_checklist";
        _checklist.Size = new Size(265, 196);
        _checklist.TabIndex = 0;
        // 
        // _treeGroup
        // 
        _treeGroup.Controls.Add(_treeWell);
        _treeGroup.Dock = DockStyle.Fill;
        _treeGroup.Location = new Point(12, 264);
        _treeGroup.Margin = new Padding(4, 4, 4, 4);
        _treeGroup.Name = "_treeGroup";
        _treeGroup.Padding = new Padding(10, 10, 10, 10);
        _treeGroup.Size = new Size(293, 244);
        _treeGroup.TabIndex = 2;
        _treeGroup.TabStop = false;
        _treeGroup.Text = "TreeView";
        // 
        // _treeWell
        // 
        _treeWell.Controls.Add(_treeFrame);
        _treeWell.Dock = DockStyle.Fill;
        _treeWell.Location = new Point(10, 30);
        _treeWell.Margin = new Padding(4, 4, 4, 4);
        _treeWell.Name = "_treeWell";
        _treeWell.Size = new Size(273, 204);
        _treeWell.TabIndex = 0;
        // 
        // _treeFrame
        // 
        _treeFrame.Controls.Add(_tree);
        _treeFrame.Dock = DockStyle.Fill;
        _treeFrame.Location = new Point(0, 0);
        _treeFrame.Margin = new Padding(4, 4, 4, 4);
        _treeFrame.Name = "_treeFrame";
        _treeFrame.Padding = new Padding(4, 4, 4, 4);
        _treeFrame.Size = new Size(273, 204);
        _treeFrame.TabIndex = 0;
        // 
        // _tree
        // 
        _tree.AccessibleName = "TreeView";
        _tree.BorderStyle = BorderStyle.None;
        _tree.Dock = DockStyle.Fill;
        _tree.Location = new Point(4, 4);
        _tree.Margin = new Padding(4, 4, 4, 4);
        _tree.Name = "_tree";
        _tree.RightToLeftLayout = true;
        _tree.Size = new Size(265, 196);
        _tree.TabIndex = 0;
        // 
        // _detailsGroup
        // 
        _detailsGroup.Controls.Add(_detailsWell);
        _detailsGroup.Dock = DockStyle.Fill;
        _detailsGroup.Location = new Point(313, 264);
        _detailsGroup.Margin = new Padding(4, 4, 4, 4);
        _detailsGroup.Name = "_detailsGroup";
        _detailsGroup.Padding = new Padding(10, 10, 10, 10);
        _detailsGroup.Size = new Size(293, 244);
        _detailsGroup.TabIndex = 3;
        _detailsGroup.TabStop = false;
        _detailsGroup.Text = "ListView";
        // 
        // _detailsWell
        // 
        _detailsWell.Controls.Add(_detailsFrame);
        _detailsWell.Dock = DockStyle.Fill;
        _detailsWell.Location = new Point(10, 30);
        _detailsWell.Margin = new Padding(4, 4, 4, 4);
        _detailsWell.Name = "_detailsWell";
        _detailsWell.Size = new Size(273, 204);
        _detailsWell.TabIndex = 0;
        // 
        // _detailsFrame
        // 
        _detailsFrame.Controls.Add(_details);
        _detailsFrame.Dock = DockStyle.Fill;
        _detailsFrame.Location = new Point(0, 0);
        _detailsFrame.Margin = new Padding(4, 4, 4, 4);
        _detailsFrame.Name = "_detailsFrame";
        _detailsFrame.Padding = new Padding(4, 4, 4, 4);
        _detailsFrame.Size = new Size(273, 204);
        _detailsFrame.TabIndex = 0;
        // 
        // _details
        // 
        _details.AccessibleName = "ListView";
        _details.BorderStyle = BorderStyle.None;
        _details.Columns.AddRange(new ColumnHeader[] { _documentColumn, _revisionColumn });
        _details.Dock = DockStyle.Fill;
        _details.FullRowSelect = true;
        _details.Location = new Point(4, 4);
        _details.Margin = new Padding(4, 4, 4, 4);
        _details.Name = "_details";
        _details.RightToLeftLayout = true;
        _details.ShowGroups = false;
        _details.Size = new Size(265, 196);
        _details.TabIndex = 0;
        _details.UseCompatibleStateImageBehavior = false;
        _details.View = View.Details;
        // 
        // _documentColumn
        // 
        _documentColumn.Text = "Document";
        _documentColumn.Width = 135;
        // 
        // _revisionColumn
        // 
        _revisionColumn.Text = "Revision";
        _revisionColumn.Width = 70;
        // 
        // _fieldsSection
        // 
        _fieldsSection.Controls.Add(_content);
        _fieldsSection.Dock = DockStyle.Fill;
        _fieldsSection.Location = new Point(661, 73);
        _fieldsSection.Margin = new Padding(4);
        _fieldsSection.Name = "_fieldsSection";
        _fieldsSection.Padding = new Padding(8);
        _fieldsSection.Size = new Size(880, 558);
        _fieldsSection.TabIndex = 2;
        _fieldsSection.TabStop = false;
        _fieldsSection.Text = "Fields and buttons";
        // 
        // _content
        // 
        _content.Controls.Add(_fieldLayout);
        _content.Dock = DockStyle.Fill;
        _content.Location = new Point(8, 30);
        _content.Margin = new Padding(4, 4, 4, 4);
        _content.Name = "_content";
        _content.Padding = new Padding(8, 8, 8, 8);
        _content.Size = new Size(864, 520);
        _content.TabIndex = 0;
        // 
        // _fieldLayout
        // 
        _fieldLayout.ColumnCount = 1;
        _fieldLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _fieldLayout.Controls.Add(_inputs, 0, 0);
        _fieldLayout.Controls.Add(_notesGroup, 0, 1);
        _fieldLayout.Dock = DockStyle.Fill;
        _fieldLayout.Location = new Point(8, 8);
        _fieldLayout.Margin = new Padding(4, 4, 4, 4);
        _fieldLayout.Name = "_fieldLayout";
        _fieldLayout.RowCount = 2;
        _fieldLayout.RowStyles.Add(new RowStyle());
        _fieldLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _fieldLayout.Size = new Size(848, 504);
        _fieldLayout.TabIndex = 0;
        // 
        // _inputs
        // 
        _inputs.AutoSize = true;
        _inputs.Controls.Add(_editorRows);
        _inputs.Dock = DockStyle.Fill;
        _inputs.Location = new Point(4, 4);
        _inputs.Margin = new Padding(4, 4, 4, 4);
        _inputs.Name = "_inputs";
        _inputs.Padding = new Padding(10, 10, 10, 10);
        _inputs.Size = new Size(840, 156);
        _inputs.TabIndex = 0;
        _inputs.TabStop = false;
        _inputs.Text = "Editors and commands";
        // 
        // _editorRows
        // 
        _editorRows.AutoSize = true;
        _editorRows.ColumnCount = 1;
        _editorRows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _editorRows.Controls.Add(_commands, 0, 0);
        _editorRows.Controls.Add(_choices, 0, 1);
        _editorRows.Dock = DockStyle.Fill;
        _editorRows.Location = new Point(10, 30);
        _editorRows.Margin = new Padding(4, 4, 4, 4);
        _editorRows.Name = "_editorRows";
        _editorRows.RowCount = 2;
        _editorRows.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _editorRows.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _editorRows.Size = new Size(820, 116);
        _editorRows.TabIndex = 0;
        // 
        // _commands
        // 
        _commands.AutoSize = true;
        _commands.Controls.Add(_nameLabel);
        _commands.Controls.Add(_fieldFrame);
        _commands.Controls.Add(_statusLabel);
        _commands.Controls.Add(_choiceFrame);
        _commands.Controls.Add(_copiesLabel);
        _commands.Controls.Add(_copiesFrame);
        _commands.Controls.Add(_apply);
        _commands.Dock = DockStyle.Fill;
        _commands.Location = new Point(4, 4);
        _commands.Margin = new Padding(4, 4, 4, 4);
        _commands.Name = "_commands";
        _commands.Size = new Size(812, 50);
        _commands.TabIndex = 0;
        _commands.WrapContents = false;
        // 
        // _nameLabel
        // 
        _nameLabel.AutoSize = true;
        _nameLabel.Location = new Point(4, 0);
        _nameLabel.Margin = new Padding(4, 0, 4, 0);
        _nameLabel.MinimumSize = new Size(0, 42);
        _nameLabel.Name = "_nameLabel";
        _nameLabel.Size = new Size(49, 42);
        _nameLabel.TabIndex = 0;
        _nameLabel.Text = "Name";
        _nameLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _fieldFrame
        // 
        _fieldFrame.Controls.Add(_field);
        _fieldFrame.Location = new Point(61, 4);
        _fieldFrame.Margin = new Padding(4, 4, 4, 4);
        _fieldFrame.Name = "_fieldFrame";
        _fieldFrame.Padding = new Padding(10, 4, 10, 4);
        _fieldFrame.Size = new Size(195, 42);
        _fieldFrame.TabIndex = 1;
        // 
        // _field
        // 
        _field.BorderStyle = BorderStyle.None;
        _field.Location = new Point(10, 10);
        _field.Margin = new Padding(4, 4, 4, 4);
        _field.Name = "_field";
        _field.Size = new Size(175, 20);
        _field.TabIndex = 0;
        _field.Text = "Report A4";
        // 
        // _statusLabel
        // 
        _statusLabel.AutoSize = true;
        _statusLabel.Location = new Point(264, 0);
        _statusLabel.Margin = new Padding(4, 0, 4, 0);
        _statusLabel.MinimumSize = new Size(0, 42);
        _statusLabel.Name = "_statusLabel";
        _statusLabel.Size = new Size(49, 42);
        _statusLabel.TabIndex = 2;
        _statusLabel.Text = "Status";
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _choiceFrame
        // 
        _choiceFrame.Controls.Add(_choice);
        _choiceFrame.Location = new Point(321, 4);
        _choiceFrame.Margin = new Padding(4, 4, 4, 4);
        _choiceFrame.Name = "_choiceFrame";
        _choiceFrame.Padding = new Padding(10, 4, 10, 4);
        _choiceFrame.Size = new Size(145, 42);
        _choiceFrame.TabIndex = 3;
        // 
        // _choice
        // 
        _choice.DropDownStyle = ComboBoxStyle.DropDownList;
        _choice.Items.AddRange(new object[] { "Draft", "Final" });
        _choice.Location = new Point(10, 6);
        _choice.Margin = new Padding(4, 4, 4, 4);
        _choice.Name = "_choice";
        _choice.Size = new Size(124, 28);
        _choice.TabIndex = 0;
        // 
        // _copiesLabel
        // 
        _copiesLabel.AutoSize = true;
        _copiesLabel.Location = new Point(474, 0);
        _copiesLabel.Margin = new Padding(4, 0, 4, 0);
        _copiesLabel.MinimumSize = new Size(0, 42);
        _copiesLabel.Name = "_copiesLabel";
        _copiesLabel.Size = new Size(54, 42);
        _copiesLabel.TabIndex = 4;
        _copiesLabel.Text = "Copies";
        _copiesLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _copiesFrame
        // 
        _copiesFrame.Controls.Add(_copies);
        _copiesFrame.Location = new Point(536, 4);
        _copiesFrame.Margin = new Padding(4, 4, 4, 4);
        _copiesFrame.Name = "_copiesFrame";
        _copiesFrame.Padding = new Padding(10, 4, 10, 4);
        _copiesFrame.Size = new Size(100, 42);
        _copiesFrame.TabIndex = 5;
        // 
        // _copies
        // 
        _copies.BorderStyle = BorderStyle.None;
        _copies.Location = new Point(10, 6);
        _copies.Margin = new Padding(4, 4, 4, 4);
        _copies.Maximum = new decimal(new int[] { 20, 0, 0, 0 });
        _copies.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        _copies.Name = "_copies";
        _copies.Size = new Size(80, 23);
        _copies.TabIndex = 0;
        _copies.Value = new decimal(new int[] { 2, 0, 0, 0 });
        // 
        // _apply
        // 
        _apply.AutoSize = true;
        _apply.FlatStyle = FlatStyle.Flat;
        _apply.Location = new Point(644, 4);
        _apply.Margin = new Padding(4, 4, 4, 4);
        _apply.MinimumSize = new Size(0, 42);
        _apply.Name = "_apply";
        _apply.Size = new Size(94, 42);
        _apply.TabIndex = 6;
        _apply.Text = "Apply";
        // 
        // _choices
        // 
        _choices.AutoSize = true;
        _choices.Controls.Add(_check);
        _choices.Controls.Add(_compact);
        _choices.Controls.Add(_detailed);
        _choices.Controls.Add(_ltrLabel);
        _choices.Controls.Add(_ltrFrame);
        _choices.Dock = DockStyle.Fill;
        _choices.Location = new Point(4, 62);
        _choices.Margin = new Padding(4, 4, 4, 4);
        _choices.Name = "_choices";
        _choices.Size = new Size(812, 50);
        _choices.TabIndex = 1;
        _choices.WrapContents = false;
        // 
        // _check
        // 
        _check.AutoSize = true;
        _check.Checked = true;
        _check.CheckState = CheckState.Checked;
        _check.Location = new Point(4, 4);
        _check.Margin = new Padding(4, 4, 4, 4);
        _check.Name = "_check";
        _check.Size = new Size(119, 24);
        _check.TabIndex = 0;
        _check.Text = "Include notes";
        // 
        // _compact
        // 
        _compact.AutoSize = true;
        _compact.Checked = true;
        _compact.FlatStyle = FlatStyle.Flat;
        _compact.Location = new Point(131, 4);
        _compact.Margin = new Padding(4, 4, 4, 4);
        _compact.Name = "_compact";
        _compact.Size = new Size(89, 24);
        _compact.TabIndex = 1;
        _compact.TabStop = true;
        _compact.Text = "Compact";
        // 
        // _detailed
        // 
        _detailed.AutoSize = true;
        _detailed.FlatStyle = FlatStyle.Flat;
        _detailed.Location = new Point(228, 4);
        _detailed.Margin = new Padding(4, 4, 4, 4);
        _detailed.Name = "_detailed";
        _detailed.Size = new Size(86, 24);
        _detailed.TabIndex = 2;
        _detailed.Text = "Detailed";
        // 
        // _ltrLabel
        // 
        _ltrLabel.AutoSize = true;
        _ltrLabel.Location = new Point(322, 0);
        _ltrLabel.Margin = new Padding(4, 0, 4, 0);
        _ltrLabel.MinimumSize = new Size(0, 42);
        _ltrLabel.Name = "_ltrLabel";
        _ltrLabel.Size = new Size(66, 42);
        _ltrLabel.TabIndex = 3;
        _ltrLabel.Text = "LTR field";
        _ltrLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _ltrFrame
        // 
        _ltrFrame.Controls.Add(_explicitLeft);
        _ltrFrame.Location = new Point(396, 4);
        _ltrFrame.Margin = new Padding(4, 4, 4, 4);
        _ltrFrame.Name = "_ltrFrame";
        _ltrFrame.Padding = new Padding(10, 4, 10, 4);
        _ltrFrame.Size = new Size(185, 42);
        _ltrFrame.TabIndex = 4;
        // 
        // _explicitLeft
        // 
        _explicitLeft.AccessibleName = "Left-to-right text field";
        _explicitLeft.BorderStyle = BorderStyle.None;
        _explicitLeft.Location = new Point(10, 10);
        _explicitLeft.Margin = new Padding(4, 4, 4, 4);
        _explicitLeft.Name = "_explicitLeft";
        _explicitLeft.RightToLeft = RightToLeft.No;
        _explicitLeft.Size = new Size(165, 20);
        _explicitLeft.TabIndex = 0;
        _explicitLeft.Text = "ID-27 — تقرير";
        // 
        // _notesGroup
        // 
        _notesGroup.Controls.Add(_notesWell);
        _notesGroup.Dock = DockStyle.Fill;
        _notesGroup.Location = new Point(4, 168);
        _notesGroup.Margin = new Padding(4, 4, 4, 4);
        _notesGroup.Name = "_notesGroup";
        _notesGroup.Padding = new Padding(10, 10, 10, 10);
        _notesGroup.Size = new Size(840, 332);
        _notesGroup.TabIndex = 1;
        _notesGroup.TabStop = false;
        _notesGroup.Text = "Multiline TextBox";
        // 
        // _notesWell
        // 
        _notesWell.Controls.Add(_notesFrame);
        _notesWell.Dock = DockStyle.Fill;
        _notesWell.Location = new Point(10, 30);
        _notesWell.Margin = new Padding(4, 4, 4, 4);
        _notesWell.Name = "_notesWell";
        _notesWell.Size = new Size(820, 292);
        _notesWell.TabIndex = 0;
        // 
        // _notesFrame
        // 
        _notesFrame.Controls.Add(_notes);
        _notesFrame.Dock = DockStyle.Fill;
        _notesFrame.Location = new Point(0, 0);
        _notesFrame.Margin = new Padding(4, 4, 4, 4);
        _notesFrame.Name = "_notesFrame";
        _notesFrame.Padding = new Padding(4, 4, 4, 4);
        _notesFrame.Size = new Size(820, 292);
        _notesFrame.TabIndex = 0;
        // 
        // _notes
        // 
        _notes.AccessibleName = "Multiline TextBox";
        _notes.BorderStyle = BorderStyle.None;
        _notes.Dock = DockStyle.Fill;
        _notes.Location = new Point(4, 4);
        _notes.Margin = new Padding(4, 4, 4, 4);
        _notes.Multiline = true;
        _notes.Name = "_notes";
        _notes.ScrollBars = ScrollBars.Vertical;
        _notes.Size = new Size(812, 284);
        _notes.TabIndex = 0;
        // 
        // ControlSamplesWindow
        // 
        AutoScaleDimensions = new SizeF(120F, 120F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1560, 650);
        Controls.Add(_layout);
        Margin = new Padding(4, 4, 4, 4);
        MinimumSize = new Size(1480, 488);
        Name = "ControlSamplesWindow";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "RibbonKit Control Samples";
        _layout.ResumeLayout(false);
        _layout.PerformLayout();
        _tools.ResumeLayout(false);
        _tools.PerformLayout();
        _languageFrame.ResumeLayout(false);
        _arrowsFrame.ResumeLayout(false);
        _listsSection.ResumeLayout(false);
        _listGrid.ResumeLayout(false);
        _listGroup.ResumeLayout(false);
        _listWell.ResumeLayout(false);
        _listFrame.ResumeLayout(false);
        _checklistGroup.ResumeLayout(false);
        _checklistWell.ResumeLayout(false);
        _checklistFrame.ResumeLayout(false);
        _treeGroup.ResumeLayout(false);
        _treeWell.ResumeLayout(false);
        _treeFrame.ResumeLayout(false);
        _detailsGroup.ResumeLayout(false);
        _detailsWell.ResumeLayout(false);
        _detailsFrame.ResumeLayout(false);
        _fieldsSection.ResumeLayout(false);
        _content.ResumeLayout(false);
        _fieldLayout.ResumeLayout(false);
        _fieldLayout.PerformLayout();
        _inputs.ResumeLayout(false);
        _inputs.PerformLayout();
        _editorRows.ResumeLayout(false);
        _editorRows.PerformLayout();
        _commands.ResumeLayout(false);
        _commands.PerformLayout();
        _fieldFrame.ResumeLayout(false);
        _fieldFrame.PerformLayout();
        _choiceFrame.ResumeLayout(false);
        _copiesFrame.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_copies).EndInit();
        _choices.ResumeLayout(false);
        _choices.PerformLayout();
        _ltrFrame.ResumeLayout(false);
        _ltrFrame.PerformLayout();
        _notesGroup.ResumeLayout(false);
        _notesWell.ResumeLayout(false);
        _notesFrame.ResumeLayout(false);
        _notesFrame.PerformLayout();
        ResumeLayout(false);
    }
}
