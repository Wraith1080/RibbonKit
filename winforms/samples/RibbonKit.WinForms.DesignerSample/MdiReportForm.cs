using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class MdiReportForm : RibbonMdiChildForm
{
    public MdiReportForm() => InitializeComponent();

    internal RibbonMergeSource MergeSource => reportSource;

    private void AppendReport_Click(object? sender, EventArgs e)
        => reportEditor.AppendText(Environment.NewLine + Text + " updated");

    private void SelectReportTools_Click(object? sender, EventArgs e)
    {
        if (reportSource.MergedInto is { } ribbon)
            ribbon.SelectedTab = reportTools;
    }
}
