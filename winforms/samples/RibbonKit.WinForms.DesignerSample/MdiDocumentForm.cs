using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class MdiDocumentForm : Form
{
    public MdiDocumentForm() => InitializeComponent();

    internal RibbonMergeSource MergeSource => documentSource;

    private void AppendNote_Click(object? sender, EventArgs e)
        => documentEditor.AppendText(Environment.NewLine + Text + " updated");
}
