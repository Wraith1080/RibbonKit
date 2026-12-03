using System.Globalization;

namespace RibbonKit.WinForms.Samples;

internal sealed class ControlSamplesWindow : Form
{
    private const int FieldHeight = 34;

    private readonly RibbonControl _ribbon;
    private readonly List<RibbonThemedScrollHost> _scrollHosts = [];
    private readonly ListBox _list = new();
    private readonly CheckedListBox _checklist = new() { CheckOnClick = true };
    private readonly TreeView _tree = new() { RightToLeftLayout = true };
    private readonly ListView _details = new() { RightToLeftLayout = true, View = View.Details, ShowGroups = false, FullRowSelect = true };
    private readonly TextBox _notes = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, WordWrap = true };
    private readonly TabControl _tabs;
    private readonly CheckBox _rtl = new() { Text = "Right-to-left", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly CheckBox _short = new() { Text = "Fewer items", AutoSize = true, Anchor = AnchorStyles.Left };

    internal static void Open(Form owner, RibbonControl ribbon)
    {
        var window = owner.OwnedForms.OfType<ControlSamplesWindow>().FirstOrDefault();
        if (window is null)
        {
            window = new(ribbon);
            window.Show(owner);
        }
        else
        {
            window.Activate();
        }
    }

    private ControlSamplesWindow(RibbonControl ribbon)
    {
        _ribbon = ribbon;
        SuspendLayout();
        Text = "RibbonKit Control Samples";
        Name = "RibbonControlSamplesWindow";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new(760, 520);
        MinimumSize = new(640, 400);
        ShowInTaskbar = false;
        _tabs = new TabControl { Dock = DockStyle.Fill };

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new(12), ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.RowStyles.Add(new(SizeType.Percent, 100));
        var tools = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
        var ribbonRtl = new CheckBox { Name = "RibbonDirection", Text = "RTL ribbon", AutoSize = true, Anchor = AnchorStyles.Left, Checked = ribbon.RightToLeft == RightToLeft.Yes };
        var language = new ComboBox { Name = "RibbonLanguage", AccessibleName = "Ribbon language", DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
        language.Items.AddRange(["English", "العربية"]);
        language.SelectedIndex = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? 1 : 0;
        ribbonRtl.CheckedChanged += (_, _) => ribbon.RightToLeft = ribbonRtl.Checked ? RightToLeft.Yes : RightToLeft.No;
        language.SelectedIndexChanged += (_, _) =>
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language.SelectedIndex == 1 ? "ar" : "en");
            RibbonLocalization.Refresh();
        };
        var scrollArrows = new ComboBox { Name = "ScrollArrows", AccessibleName = "Scrollbar arrows", DropDownStyle = ComboBoxStyle.DropDownList, Width = 112 };
        scrollArrows.Items.AddRange(["Default arrows", "Show arrows", "Hide arrows"]);
        scrollArrows.SelectedIndex = 0;
        scrollArrows.SelectedIndexChanged += (_, _) =>
        {
            foreach (var host in _scrollHosts)
                host.ScrollButtonVisibility = (RibbonScrollButtonVisibility)scrollArrows.SelectedIndex;
        };
        tools.Controls.AddRange([_rtl, _short, ribbonRtl, Frame(language, height: 30), Frame(scrollArrows, height: 30)]);
        layout.Controls.Add(tools, 0, 0);
        layout.Controls.Add(_tabs, 0, 1);
        Controls.Add(layout);

        var lists = new TabPage("Lists and trees");
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new(6), ColumnCount = 2, RowCount = 2 };
        for (int index = 0; index < 2; index++)
        {
            grid.ColumnStyles.Add(new(SizeType.Percent, 50));
            grid.RowStyles.Add(new(SizeType.Percent, 50));
        }
        _details.Columns.Add("Document", 135);
        _details.Columns.Add("Revision", 70);
        grid.Controls.Add(ScrollGroup("ListBox", _list), 0, 0);
        grid.Controls.Add(ScrollGroup("CheckedListBox", _checklist), 1, 0);
        grid.Controls.Add(ScrollGroup("TreeView", _tree), 0, 1);
        grid.Controls.Add(ScrollGroup("ListView", _details), 1, 1);
        lists.Controls.Add(grid);

        var fields = new TabPage("Fields and buttons");
        var content = new UserControl { Dock = DockStyle.Fill, Padding = new(6) };
        var fieldLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        fieldLayout.RowStyles.Add(new(SizeType.AutoSize));
        fieldLayout.RowStyles.Add(new(SizeType.Percent, 100));
        var inputs = new GroupBox { Text = "Editors and commands", AutoSize = true, Dock = DockStyle.Fill, Padding = new(8) };
        var field = new TextBox { Name = "InheritedDirectionEditor", Width = 140, Text = "Report A4", BorderStyle = BorderStyle.None };
        var choice = new ComboBox { Name = "ControlSampleStatus", Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
        choice.Items.AddRange(["Draft", "Final"]);
        choice.SelectedIndex = 0;
        var copies = new NumericUpDown { Width = 64, Minimum = 1, Maximum = 20, Value = 2, BorderStyle = BorderStyle.None };
        var apply = new Button { Text = "Apply", FlatStyle = FlatStyle.Flat, AutoSize = true, MinimumSize = new(0, FieldHeight) };
        var check = new CheckBox { Text = "Include notes", AutoSize = true, Checked = true };
        var compact = new RadioButton { Text = "Compact", AutoSize = true, FlatStyle = FlatStyle.Flat, Checked = true };
        var detailed = new RadioButton { Text = "Detailed", AutoSize = true, FlatStyle = FlatStyle.Flat };
        _notes.Lines = Enumerable.Range(1, 54).Select(index => $"Note {index}   Sample document text").ToArray();
        apply.Click += (_, _) => _notes.AppendText($"{Environment.NewLine}{field.Text}   {choice.Text}   {copies.Value} copies   {(compact.Checked ? "Compact" : "Detailed")}{(check.Checked ? "   Include notes" : "")}");
        var editorRows = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2 };
        var controls = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        var choices = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        controls.Controls.AddRange([FieldLabel("Name"), Frame(field), FieldLabel("Status"), Frame(choice), FieldLabel("Copies"), Frame(copies), apply]);
        var explicitLeft = new TextBox { Name = "LeftToRightEditor", AccessibleName = "Left-to-right text field",
            Width = 132, Text = "ID-27 — تقرير", BorderStyle = BorderStyle.None, RightToLeft = RightToLeft.No };
        choices.Controls.AddRange([check, compact, detailed, FieldLabel("LTR field"), Frame(explicitLeft)]);
        editorRows.Controls.Add(controls, 0, 0);
        editorRows.Controls.Add(choices, 0, 1);
        inputs.Controls.Add(editorRows);
        fieldLayout.Controls.Add(inputs, 0, 0);
        fieldLayout.Controls.Add(ScrollGroup("Multiline TextBox", _notes), 0, 1);
        content.Controls.Add(fieldLayout);
        fields.Controls.Add(content);
        _tabs.TabPages.AddRange([lists, fields]);

        _rtl.CheckedChanged += (_, _) =>
        {
            _tabs.RightToLeft = _rtl.Checked ? RightToLeft.Yes : RightToLeft.No;
            _tabs.RightToLeftLayout = _rtl.Checked;
        };
        _short.CheckedChanged += (_, _) => PopulateLists();
        PopulateLists();
        ApplyTheme(_ribbon.Theme);
        _ribbon.ThemeChanged += OnRibbonThemeChanged;
        ResumeLayout();

        static Label FieldLabel(string text) => new() { Text = text, AutoSize = true, MinimumSize = new(0, FieldHeight), TextAlign = ContentAlignment.MiddleLeft };
    }

    private void OnRibbonThemeChanged(object? sender, EventArgs e) => ApplyTheme(_ribbon.Theme);

    private void ApplyTheme(RibbonTheme theme)
    {
        RibbonContentTheming.ApplyChrome(this, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        Invalidate(invalidateChildren: true);
    }

    private static RibbonContentFrame Frame(Control field, int height = FieldHeight)
    {
        var frame = new RibbonContentFrame { Size = new(field.Width + 16, height), Padding = new(8, 3, 8, 3) };
        frame.Controls.Add(field);
        frame.Layout += (_, _) =>
        {
            var area = frame.DisplayRectangle;
            int editorHeight = Math.Min(area.Height, field is NumericUpDown number ? number.PreferredHeight : field.PreferredSize.Height);
            var bounds = new Rectangle(area.X, area.Y + (area.Height - editorHeight) / 2, Math.Max(0, area.Width), editorHeight);
            if (field.Bounds != bounds) field.Bounds = bounds;
        };
        frame.PerformLayout();
        return frame;
    }

    private GroupBox ScrollGroup(string title, Control control)
    {
        var group = new GroupBox { Text = title, Dock = DockStyle.Fill, Padding = new(8) };
        var well = new Panel { Dock = DockStyle.Fill };
        control.AccessibleName = title;
        var frame = new RibbonContentFrame { Dock = DockStyle.Fill };
        var host = new RibbonThemedScrollHost(control) { Dock = DockStyle.Fill };
        _scrollHosts.Add(host);
        frame.Controls.Add(host);
        well.Controls.Add(frame);
        group.Controls.Add(well);
        return group;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _ribbon.ThemeChanged -= OnRibbonThemeChanged;
        base.Dispose(disposing);
    }

    private void PopulateLists()
    {
        int count = _short.Checked ? 3 : 80;
        _list.Items.Clear();
        _checklist.Items.Clear();
        _tree.Nodes.Clear();
        _details.Items.Clear();
        for (int index = 1; index <= count; index++)
        {
            string document = $"Document {index:00}";
            _list.Items.Add(document);
            _checklist.Items.Add(document, index % 7 == 0);
            var node = _tree.Nodes.Add(document);
            if (index % 4 == 0) node.Nodes.Add("Document details");
            _details.Items.Add(new ListViewItem([document, $"v{index % 5 + 1}"]));
        }
    }
}
