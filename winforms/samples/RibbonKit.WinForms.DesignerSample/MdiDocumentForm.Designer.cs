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
        documentTab = new RibbonTab();
        editGroup = new RibbonGroup();
        appendNote = new RibbonButtonItem();
        notesContribution = new RibbonGroupContribution();
        reviewContribution = new RibbonGroupContribution();
        windowAppendNote = new RibbonButtonItem();
        reviewNote = new RibbonButtonItem();
        documentSurface.SuspendLayout();
        SuspendLayout();
        //
        // documentSurface
        //
        documentSurface.Controls.Add(documentEditor);
        documentSurface.Dock = DockStyle.Fill;
        documentSurface.Name = "documentSurface";
        //
        // documentEditor
        //
        documentEditor.BorderStyle = BorderStyle.None;
        documentEditor.Dock = DockStyle.Fill;
        documentEditor.Multiline = true;
        documentEditor.Name = "documentEditor";
        documentEditor.ScrollBars = ScrollBars.Vertical;
        //
        // documentSource
        //
        documentSource.Tabs.Add(documentTab);
        documentSource.Groups.Add(notesContribution);
        documentSource.Groups.Add(reviewContribution);
        //
        // documentTab
        //
        documentTab.KeyTip = "D";
        documentTab.Text = "Document";
        documentTab.Groups.Add(editGroup);
        //
        // editGroup
        //
        editGroup.Icon = new RibbonKit.WinForms.RibbonSvgIcon("stock:note", true);
        editGroup.Text = "Edit";
        editGroup.Items.Add(appendNote);
        //
        // appendNote
        //
        appendNote.Icon = new RibbonKit.WinForms.RibbonSvgIcon("stock:note-edit", true);
        appendNote.KeyTip = "A";
        appendNote.Text = "Append Note";
        appendNote.Click += AppendNote_Click;
        //
        // notesContribution
        //
        notesContribution.TargetTabId = "mdi.window";
        notesContribution.PreviewTabLabel = "Window";
        notesContribution.Group.Text = "Notes";
        notesContribution.Group.Items.Add(windowAppendNote);
        //
        // windowAppendNote
        //
        windowAppendNote.Icon = new RibbonSvgIcon("stock:note-edit", true);
        windowAppendNote.Text = "Append Note";
        windowAppendNote.Click += AppendNote_Click;
        //
        // reviewContribution
        //
        reviewContribution.TargetTabId = "mdi.window";
        reviewContribution.Group.Text = "Review";
        reviewContribution.Group.Items.Add(reviewNote);
        //
        // reviewNote
        //
        reviewNote.DataBindings.Add(new Binding("Enabled", documentEditor, "Enabled", true, DataSourceUpdateMode.Never));
        reviewNote.Icon = new RibbonSvgIcon("stock:note", true);
        reviewNote.Text = "Review Note";
        reviewNote.Click += ReviewNote_Click;
        //
        // MdiDocumentForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(390, 250);
        Controls.Add(documentSurface);
        Name = "MdiDocumentForm";
        Text = "Document";
        documentSurface.ResumeLayout(false);
        documentSurface.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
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
}
