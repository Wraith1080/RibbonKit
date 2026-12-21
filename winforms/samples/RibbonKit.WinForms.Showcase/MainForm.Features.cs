namespace RibbonKit.WinForms.Showcase;

public partial class MainForm
{
    private void InitializeFeatureAvailability()
    {
        var command = new RibbonButtonItem
        {
            Id = "demo.featureAvailability", Text = "Feature Availability",
            SimplifiedPlacement = RibbonSimplifiedPlacement.Inline, SimplifiedSize = RibbonItemSize.Medium
        };
        var options = ribbon.Tabs.Single(t => t.Id == "tab.options");
        var group = new RibbonGroup { Id = "demo.featureAvailability.group", Text = "Ribbon policy" };
        group.Items.Add(command);
        options.Groups.Add(group);
        Form? panel = null;
        command.Click += (_, _) =>
        {
            if (panel is { IsDisposed: false }) { panel.Activate(); return; }
            panel = new Form
            {
                Text = command.Text, Font = Font, AutoScaleMode = AutoScaleMode.Dpi, AutoScaleDimensions = new(96, 96),
                FormBorderStyle = FormBorderStyle.FixedToolWindow, StartPosition = FormStartPosition.CenterParent,
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ShowInTaskbar = false
            };
            var controls = CreateFeatureAvailabilityControls();
            panel.Controls.Add(controls);
            panel.Show(this);
        };
    }

    private FlowLayoutPanel CreateFeatureAvailabilityControls()
    {
        var controls = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new(12)
        };
        Add(nameof(ribbon.IsSimplifiedRibbonEnabled), "Enable the Simplified Ribbon");
        Add(nameof(ribbon.CanUserCustomizeRibbon), "Allow Ribbon customization");
        Add(nameof(ribbon.CanUserCustomizeQuickAccess), "Allow Quick Access command edits");
        Add(nameof(ribbon.CanUserRepositionQuickAccess), "Allow Quick Access placement changes");
        Add(nameof(ribbon.CanUserToggleQuickAccessVisibility), "Allow showing or hiding Quick Access");
        Add(nameof(ribbon.CanUserMinimizeRibbon), "Allow minimizing and restoring the Ribbon");
        Add(nameof(ribbon.CanUserChangeLayoutMode), "Allow switching ribbon layouts");
        Add(nameof(ribbon.CanUserChangeDensity), "Allow Mouse and Touch spacing changes");
        return controls;

        void Add(string property, string label)
        {
            var checkbox = new CheckBox { Text = label, AutoSize = true };
            checkbox.DataBindings.Add(nameof(CheckBox.Checked), ribbon, property, true, DataSourceUpdateMode.OnPropertyChanged);
            controls.Controls.Add(checkbox);
        }
    }
}
