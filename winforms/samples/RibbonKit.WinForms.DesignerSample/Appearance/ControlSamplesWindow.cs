using System.Globalization;

namespace RibbonKit.WinForms.Samples;

internal sealed partial class ControlSamplesWindow : Form
{
    private RibbonControl? _ribbon;

    // The designer loads the layout before the runtime supplies an owner ribbon.
    public ControlSamplesWindow() => InitializeComponent();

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

    private ControlSamplesWindow(RibbonControl ribbon) : this()
    {
        _ribbon = ribbon;
        SuspendLayout();
        // Keep runtime lookup names stable across designer saves.
        Name = "RibbonControlSamplesWindow";
        _ribbonRtl.Name = "RibbonDirection";
        _language.Name = "RibbonLanguage";
        _scrollArrows.Name = "ScrollArrows";
        _field.Name = "InheritedDirectionEditor";
        _choice.Name = "ControlSampleStatus";
        _explicitLeft.Name = "LeftToRightEditor";
        var scrollHosts = new[]
        {
            AddScrollHost(_list), AddScrollHost(_checklist), AddScrollHost(_tree),
            AddScrollHost(_details), AddScrollHost(_notes)
        };
        foreach (var field in new Control[] { _language, _scrollArrows, _field, _choice, _copies, _explicitLeft })
        {
            var frame = (RibbonContentFrame)field.Parent!;
            frame.Layout += (_, _) => PositionField(frame, field);
            PositionField(frame, field);
        }

        _ribbonRtl.Checked = ribbon.RightToLeft == RightToLeft.Yes;
        _ribbonRtl.CheckedChanged += (_, _) => ribbon.RightToLeft = _ribbonRtl.Checked ? RightToLeft.Yes : RightToLeft.No;
        _language.SelectedIndex = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? 1 : 0;
        _language.SelectedIndexChanged += (_, _) =>
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(_language.SelectedIndex == 1 ? "ar" : "en");
            RibbonLocalization.Refresh();
        };
        _scrollArrows.SelectedIndex = 0;
        _scrollArrows.SelectedIndexChanged += (_, _) =>
        {
            foreach (var host in scrollHosts)
                host.ScrollButtonVisibility = (RibbonScrollButtonVisibility)_scrollArrows.SelectedIndex;
        };
        _choice.SelectedIndex = 0;
        _notes.Lines = Enumerable.Range(1, 54).Select(index => $"Note {index}   Sample document text").ToArray();
        _apply.Click += (_, _) => _notes.AppendText($"{Environment.NewLine}{_field.Text}   {_choice.Text}   {_copies.Value} copies   {(_compact.Checked ? "Compact" : "Detailed")}{(_check.Checked ? "   Include notes" : "")}");
        _rtl.CheckedChanged += (_, _) =>
        {
            var direction = _rtl.Checked ? RightToLeft.Yes : RightToLeft.No;
            _listsSection.RightToLeft = direction;
            _fieldsSection.RightToLeft = direction;
        };
        _short.CheckedChanged += (_, _) => PopulateLists();

        PopulateLists();
        ApplyTheme(ribbon.Theme);
        ribbon.ThemeChanged += OnRibbonThemeChanged;
        ResumeLayout();
    }

    private void OnRibbonThemeChanged(object? sender, EventArgs e)
    {
        if (_ribbon is { } ribbon) ApplyTheme(ribbon.Theme);
    }

    private void ApplyTheme(RibbonTheme theme)
    {
        RibbonContentTheming.ApplyChrome(this, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        Invalidate(invalidateChildren: true);
    }

    private static void PositionField(RibbonContentFrame frame, Control field)
    {
        var area = frame.DisplayRectangle;
        int height = Math.Min(area.Height, field is NumericUpDown number ? number.PreferredHeight : field.PreferredSize.Height);
        var bounds = new Rectangle(area.X, area.Y + (area.Height - height) / 2, Math.Max(0, area.Width), height);
        if (field.Bounds != bounds) field.Bounds = bounds;
    }

    private static RibbonThemedScrollHost AddScrollHost(Control content)
    {
        // The designer owns the frame and native control. Install the
        // runtime scrollbar after InitializeComponent has built the layout.
        var frame = (RibbonContentFrame)content.Parent!;
        frame.Controls.Remove(content);
        var host = new RibbonThemedScrollHost(content) { Dock = DockStyle.Fill };
        frame.Controls.Add(host);
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _ribbon is { } ribbon) ribbon.ThemeChanged -= OnRibbonThemeChanged;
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
