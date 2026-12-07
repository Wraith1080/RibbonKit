namespace RibbonKit.WinForms.Showcase;

public partial class MainForm
{
    private void InitializeMerging()
    {
        var source = new RibbonMergeSource { Text = "Chart document", Order = 10 };
        components!.Add(source);
        var chart = new RibbonTab { Id = "merge.chart.tab", Text = "Chart Design", KeyTip = "CD", IsContextual = true, ContextualColor = Color.FromArgb(164, 57, 125) };
        var chartData = new RibbonGroup { Text = "Chart data" };
        var series = new RibbonTextBoxItem { Id = "merge.chart.series", Text = "Series", Value = "Revenue" };
        var chartType = new RibbonComboBoxItem { Text = "Type" }; chartType.Items.AddRange("Column", "Line", "Area"); chartType.SelectedIndex = 0;
        var update = new RibbonButtonItem { Text = "Update chart", KeyTip = "U" };
        update.Click += (_, _) => status.Text = $"Chart requested: {series.Value} ({chartType.Value})";
        chartData.Items.AddRange(series, chartType, update); chart.Groups.Add(chartData); source.Tabs.Add(chart);
        chartType.SimplifiedPlacement = update.SimplifiedPlacement = RibbonSimplifiedPlacement.Inline;
        var contribution = new RibbonGroupContribution { TargetTabId = home.Id, Order = 10 };
        contribution.Group.Text = "Chart context"; var chartAction = new RibbonButtonItem { Text = "Chart data", KeyTip = "CM" };
        chartAction.Click += (_, _) => ribbon.SelectedTab = chart;
        contribution.Group.Items.Add(chartAction); source.Groups.Add(contribution);
        chartAction.SimplifiedPlacement = RibbonSimplifiedPlacement.Inline;
        var merging = new RibbonTab { Id = "tab.merging", Text = "View", KeyTip = "V" };
        var actions = new RibbonGroup { Id = "group.applicationContext", Text = "Application context" };
        var active = new RibbonToggleItem { Text = "Chart context", KeyTip = "C", ScreenTipDescription = "The application activates a merge source. Keyboard focus does not drive activation." };
        active.CheckedChanged += (_, _) =>
        {
            if (active.Checked) ribbon.Merge(source); else ribbon.Unmerge(source);
            status.Text = source.IsMerged ? "Chart Design and Home's Chart context group are available." : "Chart context removed.";
        };
        var show = new RibbonButtonItem { Text = "Select Chart Design", KeyTip = "S" };
        show.Click += (_, _) => { active.Checked = true; ribbon.SelectedTab = chart; };
        var remove = new RibbonButtonItem { Text = "Remove chart context", KeyTip = "R" }; remove.Click += (_, _) => active.Checked = false;
        var commands = new RibbonDropDownItem { Id = "demo.chart.menu", Text = "Chart", KeyTip = "C", DropDownHeader = "Chart" };
        var workspace = new RibbonButtonItem { Id = "demo.mdi.workspace", Text = "MDI Workspace", KeyTip = "W" };
        workspace.Click += (_, _) =>
        {
            var existing = OwnedForms.OfType<MdiShowcaseForm>().FirstOrDefault();
            if (existing is not null) { existing.Activate(); return; }
            new MdiShowcaseForm(this).Show(this);
        };
        commands.Items.AddRange(active, show, remove); actions.Items.AddRange(commands, workspace);
        merging.Groups.Add(actions); ribbon.Tabs.Insert(ribbon.Tabs.IndexOf(pictureFormat), merging);
    }
}
