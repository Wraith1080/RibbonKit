namespace RibbonKit.WinForms;

public sealed partial class RibbonSimplifiedCustomizationEditor
{
    private void OpenActions(Button anchor, string kind)
    {
        _menu?.Dispose(); _menu = new(_ribbon) { Font = Font };
        var tab = Tab; var group = Group; var row = _current.SelectedItem as Row;
        void Action(string key, Action action, bool enabled = true, bool check = false)
            => _menu.Action(key, () => { if (Session.CanEdit) action(); }, enabled, check);
        switch (kind)
        {
            case "New":
                Action("NewTabAction", () =>
                {
                    var created = new RibbonCustomizationTab { Label = RibbonLocalization.GetString("NewTab"), Groups = [new() { Label = RibbonLocalization.GetString("NewGroup") }] };
                    Structure.Tabs.Insert(tab is null ? Structure.Tabs.Count : Structure.Tabs.IndexOf(tab) + 1, created); RefreshDraft(); SelectTab(_targetTab, created.Id); RefreshCurrent();
                });
                Action("NewGroupAction", () => { var created = new RibbonCustomizationGroup { Label = RibbonLocalization.GetString("NewGroup") }; using var dialog = new RibbonCustomizationGroupDialog(_ribbon, this, created, created.Label, true, () => Session.CanEdit); if (dialog.ShowDialog(FindForm()) == DialogResult.OK) { tab!.Groups.Add(created); RefreshCurrent("header:" + created.Id); } }, tab is not null);
                break;
            case "Edit":
                Action("RenameTab", () => { if (Prompt(RibbonLocalization.GetString("RenameTabLabel"), DisplayName(tab!.Id, tab.Label)) is { } name) { tab.Label = name; RefreshDraft(); } }, tab is not null);
                Action(group?.IsCustom == true ? "EditGroupLabel" : "RenameGroup", () => { if (group!.IsCustom) { using var dialog = new RibbonCustomizationGroupDialog(_ribbon, this, group, DisplayName(group.Id, group.Label), false, () => Session.CanEdit); if (dialog.ShowDialog(FindForm()) == DialogResult.OK) RefreshCurrent(); } else if (Prompt(RibbonLocalization.GetString("RenameGroupLabel"), DisplayName(group.Id, group.Label)) is { } name) { group.Label = name; RefreshCurrent(); } }, group is not null);
                var customCommand = group?.IsCustom == true && row is { Header: false } ? group.Commands.FirstOrDefault(c => c.CommandId == row.Id) : null;
                Action("RenameCommand", () => { if (Prompt(RibbonLocalization.GetString("RenameCommandLabel"), row!.Caption) is { } name) { customCommand!.Label = name; RefreshCurrent(row.Id); } }, customCommand is not null);
                _menu.Separator();
                int at = tab is null ? -1 : Structure.Tabs.IndexOf(tab);
                Action("MoveTabUp", () => { (Structure.Tabs[at - 1], Structure.Tabs[at]) = (Structure.Tabs[at], Structure.Tabs[at - 1]); RefreshDraft(); }, at > 0);
                Action("MoveTabDown", () => { (Structure.Tabs[at + 1], Structure.Tabs[at]) = (Structure.Tabs[at], Structure.Tabs[at + 1]); RefreshDraft(); }, at >= 0 && at < Structure.Tabs.Count - 1);
                _menu.Separator();
                Action("ShowLabel", ShowLabel, row is { Header: false }, Choices().FirstOrDefault(c => c.CommandId == row?.Id)?.Size == RibbonItemSize.Medium);
                Action("RemoveCustomGroup", RemoveGroup, group?.IsCustom == true);
                Action("RemoveCustomTab", () => { Structure.Tabs.Remove(tab!); Session.Draft.Simplified!.Tabs.RemoveAll(t => t.TabId == tab!.Id); RefreshDraft(); }, tab?.IsCustom == true && Structure.Tabs.Any(t => t.Visible && !ReferenceEquals(t, tab)));
                break;
            case "Reset":
                Action("ResetThisTabSSimplifiedChoices", () => { Session.Draft.Simplified!.Tabs.RemoveAll(t => t.TabId == tab!.Id); RefreshCurrent(); }, tab is not null);
                Action("ResetAllSimplifiedChoices", () => { Session.Draft.Simplified = new(); RefreshCurrent(); });
                Action("ResetRibbonStructureAndSimplifiedChoices", () => { Session.Reset(); RefreshDraft(); });
                _menu.Separator(); Action("ReloadCurrentSettings", () => { Session.Reload(); RefreshDraft(); });
                break;
        }
        _menu.Show(anchor, new Point(0, anchor.Height));
    }
    private void RemoveGroup()
    {
        if (Tab is not { } tab || Group is not { IsCustom: true } group) return;
        var ids = Commands(tab).Where(c => c.GroupId == group.Id).Select(c => c.Id).ToHashSet(); Choices(true).RemoveAll(c => ids.Contains(c.CommandId)); tab.Groups.Remove(group); RefreshCurrent();
    }
    private string? Prompt(string title, string current)
    {
        int gap = S(8), height = RibbonQuickAccessEditorMetrics.ButtonHeight(DeviceDpi, Font.Height, _ribbon.Density);
        using var dialog = new Form { Text = title, Font = Font, AutoScaleMode = AutoScaleMode.Dpi, AutoScaleDimensions = new(DeviceDpi, DeviceDpi), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, BackColor = RibbonOptionsRenderer.Background(_ribbon.Theme), ForeColor = _ribbon.Theme.Foreground, ClientSize = new(Math.Max(S(320), Font.Height * 22), Font.Height * 2 + height * 2 + gap * 4) };
        RibbonOptionsDialog.BindCaptionColors(dialog, _ribbon);
        var text = RibbonLocalization.Bind(new TextBox { Name = "SimplifiedDisplayName", Text = current, MaxLength = 512, Dock = DockStyle.Top, Margin = new(gap) }, accessibleName: "DisplayName");
        var label = RibbonLocalization.Bind(new Label { AutoSize = true, ForeColor = RibbonOptionsRenderer.LabelForeground(_ribbon.Theme), Dock = DockStyle.Top, Padding = new(0, 0, 0, gap) }, text: "DisplayNameLabel");
        var body = new Panel { Dock = DockStyle.Fill, Padding = new(gap) }; body.Controls.Add(RibbonOptionsChrome.FrameTextField(text, _ribbon, height)); body.Controls.Add(label);
        var ok = RibbonLocalization.Bind(new RibbonOptionsAccentButton(_ribbon) { Size = new(S(86), height) }, text: "Ok"); var cancel = RibbonLocalization.Bind(new RibbonOptionsButton(_ribbon) { Size = new(S(86), height), DialogResult = DialogResult.Cancel, CausesValidation = false }, text: "Cancel");
        _ribbon.BindCustomizationAction(ok, () => Session.CanEdit);
        ok.Click += (_, _) => { if (Session.CanEdit && !string.IsNullOrWhiteSpace(text.Text)) dialog.DialogResult = DialogResult.OK; else text.Focus(); };
        var footer = new RibbonOptionsFooter(_ribbon) { AutoSize = true, WrapContents = false }; footer.Controls.AddRange([ok, cancel]); footer.Dock = DockStyle.Bottom; footer.Padding = new(gap); dialog.Controls.Add(body); dialog.Controls.Add(footer); dialog.AcceptButton = ok; dialog.CancelButton = cancel;
        RibbonOptionsBackground.Bind(body, _ribbon);
        return dialog.ShowDialog(FindForm()) == DialogResult.OK && Session.CanEdit ? text.Text.Trim() : null;
    }
}
