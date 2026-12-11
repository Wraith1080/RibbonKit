namespace RibbonKit.WinForms.Showcase;

public partial class MainForm
{
    private void InitializeSimplified()
    {
        // Authored defaults, independently of the user's Classic/QAT structure.
        foreach (var tab in ribbon.Tabs)
        foreach (var group in tab.Groups)
        foreach (var item in group.Items.Where(i => i is RibbonButtonItem or RibbonDropDownItem or RibbonComboBoxItem).Take(2))
        { item.SimplifiedPlacement = RibbonSimplifiedPlacement.Inline; item.SimplifiedSize = RibbonItemSize.Medium; }
        foreach (var item in new RibbonItem[] { paste, copy, cut, bold, italic, fontInput, zoomInput })
        { item.SimplifiedPlacement = RibbonSimplifiedPlacement.Inline; item.SimplifiedPriority = item == paste || item == bold ? 10 : 0; }
        var mode = new RibbonToggleItem { Id = "demo.layout.simplified", Text = "Simplified Ribbon", SizePolicy = RibbonSizePolicy.Fixed(RibbonItemSize.Medium) };
        bool syncing = false;
        bool CanSwitchLayout() => ribbon.IsSimplifiedRibbonEnabled && ribbon.CanUserChangeLayoutMode;
        void SyncChecked()
        {
            syncing = true;
            mode.Checked = ribbon.LayoutMode == RibbonLayoutMode.Simplified;
            syncing = false;
        }
        void SyncEnabled(object? sender, EventArgs e) => mode.Enabled = CanSwitchLayout();
        mode.CheckedChanged += (_, _) =>
        {
            if (syncing) return;
            if (CanSwitchLayout()) ribbon.LayoutMode = mode.Checked ? RibbonLayoutMode.Simplified : RibbonLayoutMode.Classic;
            SyncChecked();
        };
        ribbon.LayoutModeChanged += (_, _) => { SyncChecked(); status.Text = ribbon.LayoutMode + " ribbon; density and toolbar preferences are independent."; };
        ribbon.CanUserChangeLayoutModeChanged += SyncEnabled;
        ribbon.IsSimplifiedRibbonEnabledChanged += SyncEnabled;
        ribbon.Tabs.Single(t => t.Id == "tab.options").Groups[0].Items.Add(mode);
        document.AppendText("\r\n\r\nOptions > Show > Simplified Ribbon switches to one command row. Paste, Copy, Cut, Bold, Italic and representative commands have authored inline defaults. More Commands keeps displaced commands and every full group reachable. Customize Ribbon follows the active layout; both modes share tabs/groups while Simplified choices and QAT apply independently.");
    }
}
