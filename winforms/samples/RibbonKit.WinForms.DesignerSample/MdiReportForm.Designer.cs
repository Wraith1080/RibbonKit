#nullable enable

using System.ComponentModel;
using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

partial class MdiReportForm
{
    private IContainer? components;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new Container();
        reportSurface = new RibbonBackdropPanel();
        reportEditor = new TextBox();
        reportSource = new RibbonMergeSource(components);
        reportTools = new RibbonTab();
        reportEditing = new RibbonGroup();
        appendReport = new RibbonButtonItem();
        windowContribution = new RibbonGroupContribution();
        selectReportTools = new RibbonButtonItem();
        reportSurface.SuspendLayout();
        SuspendLayout();
        //
        // reportSurface
        //
        reportSurface.Controls.Add(reportEditor);
        reportSurface.Dock = DockStyle.Fill;
        reportSurface.Name = "reportSurface";
        //
        // reportEditor
        //
        reportEditor.BorderStyle = BorderStyle.None;
        reportEditor.Dock = DockStyle.Fill;
        reportEditor.Multiline = true;
        reportEditor.Name = "reportEditor";
        reportEditor.ScrollBars = ScrollBars.Vertical;
        reportEditor.Text = "Report";
        //
        // reportSource
        //
        reportSource.Tabs.Add(reportTools);
        reportSource.Groups.Add(windowContribution);
        //
        // reportTools
        //
        reportTools.Id = "mdi.report.tools";
        reportTools.KeyTip = "T";
        reportTools.Text = "Report Tools";
        reportTools.Groups.Add(reportEditing);
        //
        // reportEditing
        //
        reportEditing.Icon = new RibbonSvgIcon("stock:document-data", true);
        reportEditing.Text = "Document";
        reportEditing.Items.Add(appendReport);
        //
        // appendReport
        //
        appendReport.Icon = new RibbonSvgIcon("stock:document-edit", true);
        appendReport.KeyTip = "A";
        appendReport.SimplifiedPlacement = RibbonSimplifiedPlacement.Inline;
        appendReport.Text = "Append Report";
        appendReport.Click += AppendReport_Click;
        //
        // windowContribution
        //
        windowContribution.TargetTabId = "mdi.window";
        windowContribution.PreviewTabLabel = "Window";
        windowContribution.Group.Icon = new RibbonSvgIcon("stock:document-data", true);
        windowContribution.Group.Text = "Report";
        windowContribution.Group.Items.Add(selectReportTools);
        //
        // selectReportTools
        //
        selectReportTools.Icon = new RibbonSvgIcon("stock:document-data", true);
        selectReportTools.KeyTip = "E";
        selectReportTools.SimplifiedPlacement = RibbonSimplifiedPlacement.Inline;
        selectReportTools.Text = "Select Report Tools";
        selectReportTools.Click += SelectReportTools_Click;
        //
        // MdiReportForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(390, 250);
        Controls.Add(reportSurface);
        Name = "MdiReportForm";
        Text = "Report";
        reportSurface.ResumeLayout(false);
        reportSurface.PerformLayout();
        ResumeLayout(false);
    }

    private RibbonBackdropPanel reportSurface = null!;
    private TextBox reportEditor = null!;
    private RibbonMergeSource reportSource = null!;
    private RibbonTab reportTools = null!;
    private RibbonGroup reportEditing = null!;
    private RibbonButtonItem appendReport = null!;
    private RibbonGroupContribution windowContribution = null!;
    private RibbonButtonItem selectReportTools = null!;
}
