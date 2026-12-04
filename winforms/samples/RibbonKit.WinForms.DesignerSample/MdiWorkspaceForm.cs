using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class MdiWorkspaceForm : RibbonForm
{
    private int _nextDocument;

    public MdiWorkspaceForm() => InitializeComponent();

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
        var child = new MdiDocumentForm { Text = $"Document {++_nextDocument}", MdiParent = this };
        SetMdiMergeSource(child, child.MergeSource);
        child.Show();
    }
}
