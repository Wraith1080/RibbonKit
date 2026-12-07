using System.ComponentModel;
using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

internal static class MdiWorkspaceCheck
{
    internal static void Run(string output)
    {
        Directory.CreateDirectory(output);
        var metadata = TypeDescriptor.GetAttributes(typeof(RibbonMergeSource));
        Require(((DesignTimeVisibleAttribute)metadata[typeof(DesignTimeVisibleAttribute)]!).Visible
            && !Equals(metadata[typeof(ToolboxItemAttribute)], ToolboxItemAttribute.None), "Merge source is visible in the toolbox and component tray");
        Require(TypeDescriptor.GetProperties(typeof(RibbonMergeSource))[nameof(RibbonMergeSource.Tabs)]!.SerializationVisibility
            == DesignerSerializationVisibility.Content, "Child's authored tab collection serializes as content");

        using var sample = new DesignerForm();
        sample.Show();
        var launch = sample.Ribbon!.Tabs.SelectMany(tab => tab.Groups).SelectMany(group => group.Items)
            .Single(item => item.Id == "demo.controlSamples.mdi");
        launch.PerformClick();
        Application.DoEvents();
        var workspace = sample.OwnedForms.OfType<MdiWorkspaceForm>().Single();
        var ribbon = workspace.Ribbon!;
        Require(workspace.IsMdiContainer && workspace.MergeMdiChildCaption && ribbon.Dock == DockStyle.Top,
            "Designer-authored parent enables native MDI and an associated ribbon");
        Require(ribbon.Tabs.Single().Groups.Single().Items.All(item => item.Icon is RibbonSvgIcon),
            "Designer-authored workspace commands have SVG icons");
        var window = ribbon.Tabs.Single(tab => tab.Id == "mdi.window");
        Require(workspace.MdiChildren.Length == 2 && workspace.MdiChildren.OfType<MdiDocumentForm>().Count() == 1,
            "The workspace opens with one Document and one Report");
        var report = workspace.MdiChildren.OfType<MdiReportForm>().Single();
        CheckReport(report, ribbon, window);

        window.Groups[0].Items.Single(item => item.Text == "New Document").PerformClick();
        Application.DoEvents();
        var documents = workspace.MdiChildren.OfType<MdiDocumentForm>().ToArray();
        Require(documents.Length == 2 && documents.All(doc => doc.MergeSource.Site is { Container: not null }),
            "Designer-authored child forms each site their source in their component container");
        foreach (var document in documents)
        {
            document.Activate();
            var tab = ribbon.GetPresentedTabs().Single(candidate => candidate.Text == "Document");
            Require(ReferenceEquals(tab, document.MergeSource.Tabs.Single()), "The active designer child contributes its own models");
            var append = tab.Groups.Single().Items.Single();
            Require(append.Icon is RibbonSvgIcon, "The authored document command retains its SVG icon after merging");
            append.PerformClick();
            Require(document.Controls.Find("documentEditor", searchAllChildren: true).Single().Text.Trim() == document.Text + " updated",
                "Designer event handler uses the correct document instance");
            var groups = ribbon.GetPresentedGroups(window);
            Require(groups.Select(group => group.Text).SequenceEqual(["Documents", "Notes", "Review"])
                && groups.Skip(1).SequenceEqual(document.MergeSource.Groups.Select(contribution => contribution.Group)),
                "Both designer-authored groups join Window with their original identities");
            var review = groups[^1].Items.Single();
            Require(review.DataBindings[nameof(review.Enabled)] is { } binding
                && ReferenceEquals(binding.DataSource, document.Controls.Find("documentEditor", searchAllChildren: true).Single()),
                "The contributed command keeps its child binding");
            review.PerformClick();
            Require(document.Controls.Find("documentEditor", searchAllChildren: true).Single().Text.Trim().EndsWith(document.Text + " reviewed", StringComparison.Ordinal),
                "The contributed group routes its command to the active document");
        }
        ribbon.LayoutMode = RibbonLayoutMode.Simplified;
        CheckReport(report, ribbon, window);
        ribbon.SelectedTab = window;
        window.Groups[0].Items.Single(item => item.Text == "New Report").PerformClick();
        Application.DoEvents();
        var secondReport = workspace.MdiChildren.OfType<MdiReportForm>().Single(candidate => !ReferenceEquals(candidate, report));
        Require(!ReferenceEquals(report.MergeSource, secondReport.MergeSource), "New Report creates an independent merge source");
        CheckReport(secondReport, ribbon, window);
        foreach (var child in workspace.MdiChildren) child.Close();
        Require(ribbon.GetPresentedTabs().SequenceEqual(ribbon.Tabs), "Closing designer children removes all transient tabs");
        Require(ribbon.GetPresentedGroups(window).SequenceEqual(window.Groups), "Closing the children removes their contributed groups");
        workspace.Close();
        File.WriteAllText(Path.Combine(output, "result.log"),
            $"PASS: Packaged Designer Sample MDI launch, authored Document and Report sources, same-type and mixed-type switching, and Report command routing in Classic and Simplified at {sample.DeviceDpi} DPI.");
    }

    private static void CheckReport(MdiReportForm report, RibbonControl ribbon, RibbonTab window)
    {
        report.Activate();
        Require(report.MergeSource.Site is { Container: not null }, "The Report owns a designer-sited merge source");
        var tools = report.MergeSource.Tabs.Single();
        Require(tools.Text == "Report Tools" && ribbon.GetPresentedTabs().SequenceEqual([window, tools]),
            "Activating a Report projects its tools tab and drops the Document tab");
        var groups = ribbon.GetPresentedGroups(window);
        var contribution = report.MergeSource.Groups.Single();
        Require(contribution.TargetTabId == window.Id && contribution.PreviewTabLabel == "Window"
            && groups.Select(group => group.Text).SequenceEqual(["Documents", "Report"])
            && ReferenceEquals(groups[1], contribution.Group),
            "Report replaces the Document contributions on Window and has a child-owned preview label");
        ribbon.SelectedTab = window;
        var selectTools = contribution.Group.Items.Single();
        selectTools.PerformClick();
        Require(ReferenceEquals(ribbon.SelectedTab, tools), "The Report group selects the active child's Report Tools tab");
        var append = tools.Groups.Single().Items.Single();
        Require(append.Icon is RibbonSvgIcon && append.SimplifiedPlacement == RibbonSimplifiedPlacement.Inline
            && selectTools.SimplifiedPlacement == RibbonSimplifiedPlacement.Inline,
            "The Report commands have authored artwork and inline Simplified settings");
        var editor = report.Controls.Find("reportEditor", searchAllChildren: true).Single();
        var before = editor.Text;
        append.PerformClick();
        Require(editor.Text == before + Environment.NewLine + report.Text + " updated",
            "Append Report updates the active Report instance");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
