using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class MdiDocumentForm : RibbonMdiChildForm
{
    public MdiDocumentForm() => InitializeComponent();

    internal RibbonMergeSource MergeSource => documentSource;

    private void AppendNote_Click(object? sender, EventArgs e)
        => documentEditor.AppendText(Environment.NewLine + Text + " updated");

    private void ReviewNote_Click(object? sender, EventArgs e)
        => documentEditor.AppendText(Environment.NewLine + Text + " reviewed");

    private void windowCloseNote_Click(object sender, EventArgs e)
    {
        this.Close();
    }
}
