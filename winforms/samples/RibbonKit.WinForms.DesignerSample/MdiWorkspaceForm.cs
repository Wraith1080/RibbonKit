using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class MdiWorkspaceForm : RibbonForm
{
    private int _nextDocument;
    private int _nextReport;

    public MdiWorkspaceForm()
    {
        InitializeComponent();
        workspaceRibbon.ThemeChanged += (_, _) =>
        {
            foreach (var child in MdiChildren)
                ApplyChildTheme(child);
        };
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        OpenDocument();
        OpenReport();
        LayoutMdi(MdiLayout.TileVertical);
    }

    private void NewDocument_Click(object? sender, EventArgs e) => OpenDocument();
    private void NewReport_Click(object? sender, EventArgs e) => OpenReport();
    private void TileDocuments_Click(object? sender, EventArgs e) => LayoutMdi(MdiLayout.TileVertical);

    private void OpenDocument()
    {
        var child = new MdiDocumentForm { Text = $"Document {++_nextDocument}", Icon = SystemIcons.Information };
        ShowChild(child, child.MergeSource);
    }

    private void OpenReport()
    {
        var child = new MdiReportForm { Text = $"Report {++_nextReport}", Icon = SystemIcons.Application };
        ShowChild(child, child.MergeSource);
    }

    private void ShowChild(RibbonMdiChildForm child, RibbonMergeSource source)
    {
        child.MdiParent = this;
        ApplyChildTheme(child);
        SetMdiMergeSource(child, source);
        child.Show();
    }

    private void ApplyChildTheme(Form child)
    {
        if (child.Controls.OfType<RibbonBackdropPanel>().FirstOrDefault() is not { } surface) return;
        var theme = workspaceRibbon.Theme;
        RibbonContentTheming.ApplyChrome(surface, new(theme, RibbonContentSurface.MdiDocument, new(theme.Surface)));
    }
}
