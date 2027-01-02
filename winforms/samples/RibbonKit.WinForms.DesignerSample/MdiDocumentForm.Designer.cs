#nullable enable

using System.ComponentModel;
using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

partial class MdiDocumentForm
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
        documentSurface = new RibbonBackdropPanel();
        documentEditor = new TextBox();
        documentSource = new RibbonMergeSource(components);
        notesContribution = new RibbonGroupContribution();
        windowAppendNote = new RibbonButtonItem();
        windowCloseNote = new RibbonButtonItem();
        reviewContribution = new RibbonGroupContribution();
        reviewNote = new RibbonButtonItem();
        documentTab = new RibbonTab();
        editGroup = new RibbonGroup();
        appendNote = new RibbonButtonItem();
        documentSurface.SuspendLayout();
        SuspendLayout();
        // 
        // documentSurface
        // 
        documentSurface.BackColor = SystemColors.Window;
        documentSurface.Controls.Add(documentEditor);
        documentSurface.Dock = DockStyle.Fill;
        documentSurface.Location = new Point(0, 0);
        documentSurface.Margin = new Padding(3, 4, 3, 4);
        documentSurface.Name = "documentSurface";
        documentSurface.Size = new Size(446, 333);
        documentSurface.TabIndex = 0;
        // 
        // documentEditor
        // 
        documentEditor.BorderStyle = BorderStyle.None;
        documentEditor.Dock = DockStyle.Fill;
        documentEditor.Location = new Point(0, 0);
        documentEditor.Margin = new Padding(3, 4, 3, 4);
        documentEditor.Multiline = true;
        documentEditor.Name = "documentEditor";
        documentEditor.ScrollBars = ScrollBars.Vertical;
        documentEditor.Size = new Size(446, 333);
        documentEditor.TabIndex = 0;
        // 
        // documentSource
        // 
        documentSource.Groups.AddRange(new RibbonGroupContribution[] { notesContribution, reviewContribution });
        documentSource.Id = "rk:7d4bc96d4eb54bc69dfc3cc7130fc1e8";
        documentSource.Tabs.AddRange(new RibbonTab[] { documentTab });
        // 
        // notesContribution
        // 
        // 
        // notesContribution.Group
        // 
        notesContribution.Group.Id = "rk:89f53560e93643cd9c24b4e2739b0636";
        notesContribution.Group.Items.AddRange(new RibbonItem[] { windowAppendNote, windowCloseNote });
        notesContribution.Group.Text = "Notes";
        notesContribution.Id = "rk:5cb4d3526282420ab393f6527043cbd4";
        notesContribution.PreviewTabLabel = "Window";
        notesContribution.TargetTabId = "mdi.window";
        // 
        // windowAppendNote
        // 
        windowAppendNote.Icon = new RibbonSvgIcon("stock:note-edit", true);
        windowAppendNote.Id = "rk:42443ba37ced428aa4c7f4a91597909c";
        windowAppendNote.SimplifiedPlacement = RibbonSimplifiedPlacement.Inline;
        windowAppendNote.Text = "Append Note";
        windowAppendNote.Click += AppendNote_Click;
        // 
        // windowCloseNote
        // 
        windowCloseNote.Icon = new RibbonSvgIcon("stock:close", true);
        windowCloseNote.Id = "rk:a7e03b28ba6345a181293d7dbe3e2cde";
        windowCloseNote.ScreenTipDescription = "Close current note";
        windowCloseNote.ScreenTipTitle = "Close Note";
        windowCloseNote.SimplifiedPlacement = RibbonSimplifiedPlacement.Inline;
        windowCloseNote.Text = "Close Note";
        windowCloseNote.Click += windowCloseNote_Click;
        // 
        // reviewContribution
        // 
        // 
        // reviewContribution.Group
        // 
        reviewContribution.Group.Id = "rk:040e0c59112746528679496075fe8e8b";
        reviewContribution.Group.Items.AddRange(new RibbonItem[] { reviewNote });
        reviewContribution.Group.Text = "Review";
        reviewContribution.Id = "rk:a67eef160af242dfab4670e42c8699ee";
        reviewContribution.TargetTabId = "mdi.window";
        // 
        // reviewNote
        // 
        reviewNote.DataBindings.Add(new Binding("Enabled", documentEditor, "Enabled", true, DataSourceUpdateMode.Never));
        reviewNote.Icon = new RibbonSvgIcon("stock:note", true);
        reviewNote.Id = "rk:428cc5b586104135913dd437126f6f02";
        reviewNote.SimplifiedPlacement = RibbonSimplifiedPlacement.Inline;
        reviewNote.Text = "Review Note";
        reviewNote.Click += ReviewNote_Click;
        // 
        // documentTab
        // 
        documentTab.Groups.AddRange(new RibbonGroup[] { editGroup });
        documentTab.Id = "rk:8bcfb629391740faab8e2988f58996f2";
        documentTab.KeyTip = "D";
        documentTab.Text = "Document";
        // 
        // editGroup
        // 
        editGroup.Icon = new RibbonSvgIcon("stock:note", true);
        editGroup.Id = "rk:c448705444c143c9a1376d4aa4d170e5";
        editGroup.Items.AddRange(new RibbonItem[] { appendNote });
        editGroup.Text = "Edit";
        // 
        // appendNote
        // 
        appendNote.Icon = new RibbonSvgIcon("stock:note-edit", true);
        appendNote.Id = "rk:fe5c8d97ad134ce19e44268e878a8910";
        appendNote.KeyTip = "A";
        appendNote.SimplifiedPlacement = RibbonSimplifiedPlacement.Inline;
        appendNote.Text = "Append Note";
        appendNote.Click += AppendNote_Click;
        // 
        // MdiDocumentForm
        // 
        AutoScaleDimensions = new SizeF(8F, 20F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(446, 333);
        Controls.Add(documentSurface);
        Margin = new Padding(3, 4, 3, 4);
        Name = "MdiDocumentForm";
        Text = "Document";
        documentSurface.ResumeLayout(false);
        documentSurface.PerformLayout();
        ResumeLayout(false);
    }

    private RibbonBackdropPanel documentSurface = null!;
    private TextBox documentEditor = null!;
    private RibbonMergeSource documentSource = null!;
    private RibbonTab documentTab = null!;
    private RibbonGroup editGroup = null!;
    private RibbonButtonItem appendNote = null!;
    private RibbonGroupContribution notesContribution = null!;
    private RibbonGroupContribution reviewContribution = null!;
    private RibbonButtonItem windowAppendNote = null!;
    private RibbonButtonItem reviewNote = null!;
    private RibbonButtonItem windowCloseNote = null!;
}
