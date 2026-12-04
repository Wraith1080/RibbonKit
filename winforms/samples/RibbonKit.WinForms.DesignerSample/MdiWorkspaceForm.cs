using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class MdiWorkspaceForm : RibbonForm
{
    private int _nextDocument;

    public MdiWorkspaceForm()
    {
        InitializeComponent();
        workspaceRibbon.ThemeChanged += (_, _) =>
        {
            foreach (var child in MdiChildren.OfType<MdiDocumentForm>())
                child.ApplyDocumentTheme(workspaceRibbon.Theme);
        };
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        OpenDocument();
        OpenDocument();
        LayoutMdi(MdiLayout.TileVertical);
    }

    private void NewDocument_Click(object? sender, EventArgs e) => OpenDocument();
    private void TileDocuments_Click(object? sender, EventArgs e) => LayoutMdi(MdiLayout.TileVertical);

    private void OpenDocument()
    {
        var child = new MdiDocumentForm { Text = $"Document {++_nextDocument}", Icon = SystemIcons.Information, MdiParent = this };
        child.ApplyDocumentTheme(workspaceRibbon.Theme);
        SetMdiMergeSource(child, child.MergeSource);
        child.Show();
    }
}
