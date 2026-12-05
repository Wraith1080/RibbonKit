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
        var documents = workspace.MdiChildren.Cast<MdiDocumentForm>().ToArray();
        var window = ribbon.Tabs.Single(tab => tab.Id == "mdi.window");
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
        foreach (var document in documents) document.Close();
        Require(ribbon.GetPresentedTabs().SequenceEqual(ribbon.Tabs), "Closing designer children removes all transient tabs");
        Require(ribbon.GetPresentedGroups(window).SequenceEqual(window.Groups), "Closing the children removes their contributed groups");
        workspace.Close();
        File.WriteAllText(Path.Combine(output, "result.log"),
            $"PASS: Packaged Designer Sample MDI launch, authored parent and child settings, component metadata, same-type document switching and command routing at {sample.DeviceDpi} DPI.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
