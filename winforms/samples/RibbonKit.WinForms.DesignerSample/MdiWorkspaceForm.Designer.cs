using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

partial class MdiWorkspaceForm
{
    private void InitializeComponent()
    {
        workspaceRibbon = new RibbonControl();
        windowTab = new RibbonTab();
        documentsGroup = new RibbonGroup();
        newDocument = new RibbonButtonItem();
        newReport = new RibbonButtonItem();
        tileDocuments = new RibbonButtonItem();
        ((System.ComponentModel.ISupportInitialize)workspaceRibbon).BeginInit();
        SuspendLayout();
        //
        // workspaceRibbon
        //
        workspaceRibbon.Dock = DockStyle.Top;
        workspaceRibbon.Name = "workspaceRibbon";
        workspaceRibbon.Tabs.Add(windowTab);
        //
        // windowTab
        //
        windowTab.Id = "mdi.window";
        windowTab.KeyTip = "W";
        windowTab.Text = "Window";
        windowTab.Groups.Add(documentsGroup);
        //
        // documentsGroup
        //
        documentsGroup.Icon = new RibbonKit.WinForms.RibbonSvgIcon("stock:document-copy", true);
        documentsGroup.Text = "Documents";
        documentsGroup.Items.AddRange(new RibbonItem[] { newDocument, newReport, tileDocuments });
        //
        // newDocument
        //
        newDocument.Icon = new RibbonKit.WinForms.RibbonSvgIcon("stock:new", true);
        newDocument.KeyTip = "N";
        newDocument.Text = "New Document";
        newDocument.Click += NewDocument_Click;
        //
        // newReport
        //
        newReport.Icon = new RibbonSvgIcon("stock:document-data", true);
        newReport.KeyTip = "R";
        newReport.Text = "New Report";
        newReport.Click += NewReport_Click;
        //
        // tileDocuments
        //
        tileDocuments.Icon = new RibbonKit.WinForms.RibbonSvgIcon("stock:split-vertical", true);
        tileDocuments.KeyTip = "T";
        tileDocuments.Text = "Tile Vertically";
        tileDocuments.Click += TileDocuments_Click;
        //
        // MdiWorkspaceForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(860, 520);
        IsMdiContainer = true;
        Controls.Add(workspaceRibbon);
        MergeMdiChildCaption = true;
        Ribbon = workspaceRibbon;
        Name = "MdiWorkspaceForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Designer MDI Workspace";
        ((System.ComponentModel.ISupportInitialize)workspaceRibbon).EndInit();
        ResumeLayout(false);
    }

    private RibbonControl workspaceRibbon = null!;
    private RibbonTab windowTab = null!;
    private RibbonGroup documentsGroup = null!;
    private RibbonButtonItem newDocument = null!;
    private RibbonButtonItem newReport = null!;
    private RibbonButtonItem tileDocuments = null!;
}
