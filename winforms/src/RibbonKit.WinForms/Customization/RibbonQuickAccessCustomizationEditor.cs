using System.ComponentModel;

namespace RibbonKit.WinForms;

/// <summary>A reusable native QAT options page. Owns its draft session and child controls; borrows the ribbon and command icons.</summary>
[ToolboxItem(false)]
public sealed class RibbonQuickAccessCustomizationEditor : UserControl
{
    private readonly RibbonControl _ribbon;
    private readonly RoundedPainter _rowPainter = new();
    private readonly RibbonCustomizationColumns _panes;
    private readonly TableLayoutPanel _layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
    private readonly RibbonOptionsListBox _available = List("AvailableCommands", RibbonLocalization.GetString("AvailableCommands"));
    private readonly RibbonOptionsListBox _current = List("ToolbarCommands", RibbonLocalization.GetString("CommandsOnTheQuickAccessToolbar"));
    private readonly TextBox _search = RibbonLocalization.Bind(new TextBox() { Name = "CommandSearch", BorderStyle = BorderStyle.None }, accessibleName: "SearchAvailableCommands", placeholder: "SearchCommands");
    private readonly TextBox _currentSearch = RibbonLocalization.Bind(new TextBox() { Name = "ToolbarSearch", BorderStyle = BorderStyle.None }, accessibleName: "SearchCurrentToolbarCommands", placeholder: "SearchToolbarCommands");
    private readonly RibbonOptionsFrame _searchFrame, _currentSearchFrame, _availableFrame, _currentFrame;
    private readonly FlowLayoutPanel _actions = new() { AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Top, WrapContents = false, Margin = Padding.Empty };
    private readonly Label _status = RibbonLocalization.Bind(new Label() { Name = "CustomizationStatus", AutoSize = true, Dock = DockStyle.Fill }, accessibleName: "CustomizationStatus");
    private readonly Button _add, _remove, _up, _down;
    private readonly Button _reset, _reload;
    private IReadOnlyList<RibbonCommandCatalogEntry> _catalog = [];
    private sealed record Row(string Id, RibbonCommandCatalogEntry? Entry, string Fallback)
    {
        public override string ToString() => Entry is { } e ? e.Text + ", " + e.Category + (e.IsGroup ? ", group" : "") : Fallback + ", unavailable command";
    }

    /// <summary>Creates a page with its own isolated draft for the supplied application identity. Disposing the page never disposes the ribbon.</summary>
    public RibbonQuickAccessCustomizationEditor(RibbonControl ribbon, string applicationId)
    {
        ArgumentNullException.ThrowIfNull(ribbon); ribbon.VerifyAccess();
        _ribbon = ribbon; _available.BindTheme(ribbon); _current.BindTheme(ribbon); Session = ribbon.CommandCatalog.BeginUserCustomization(applicationId, RibbonCustomizationTarget.QuickAccess);
        AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new(96, 96);
        Font = ribbon.Font; BackColor = RibbonOptionsRenderer.Background(ribbon.Theme); ForeColor = ribbon.Theme.Foreground;
        Name = "QuickAccessCustomizationEditor";
        _searchFrame = Frame("CommandSearchFrame", _search, DockStyle.Top);
        _currentSearchFrame = Frame("ToolbarSearchFrame", _currentSearch, DockStyle.Top);
        _availableFrame = Frame("AvailableCommandsFrame", _available, DockStyle.Fill);
        _currentFrame = Frame("ToolbarCommandsFrame", _current, DockStyle.Fill);
        _searchFrame.Resize += (_, _) => LayoutSearch(); _currentSearchFrame.Resize += (_, _) => LayoutSearch();
        _searchFrame.MouseDown += (_, _) => _search.Focus();
        _currentSearchFrame.MouseDown += (_, _) => _currentSearch.Focus();
        _add = Button("AddCommand", "AddButton", AddSelected);
        _remove = Button("RemoveCommand", "RemoveButton", RemoveSelected);
        _up = Button("MoveCommandUp", null, () => MoveSelected(-1), glyph: "▲"); RibbonLocalization.Bind(_up, accessibleName: "MoveCommandUp");
        _down = Button("MoveCommandDown", null, () => MoveSelected(1), glyph: "▼"); RibbonLocalization.Bind(_down, accessibleName: "MoveCommandDown");
        _reset = Button("ResetCustomization", "ResetButton", ResetCommands);
        _reload = Button("ReloadCustomization", "ReloadButton", () => { Session.Reload(); RefreshDraft(); });
        var panes = _panes = new RibbonCustomizationColumns(ribbon) { RowCount = 4 };
        panes.RowStyles.Add(new(SizeType.AutoSize)); panes.RowStyles.Add(new(SizeType.AutoSize)); panes.RowStyles.Add(new(SizeType.Percent, 100)); panes.RowStyles.Add(new(SizeType.AutoSize));
        panes.Controls.Add(RibbonLocalization.Bind(new Label { Name = "AvailableCommandsLabel", AutoSize = true, ForeColor = RibbonOptionsRenderer.LabelForeground(ribbon.Theme), Dock = DockStyle.Fill, Margin = Padding.Empty }, text: "ChooseCommandsFromRibbon"), 0, 0);
        panes.Controls.Add(RibbonLocalization.Bind(new Label { Name = "ToolbarCommandsLabel", AutoSize = true, ForeColor = RibbonOptionsRenderer.LabelForeground(ribbon.Theme), Dock = DockStyle.Fill, Margin = Padding.Empty }, text: "CurrentQuickAccessToolbar"), 2, 0);
        panes.Controls.Add(_searchFrame, 0, 1); panes.Controls.Add(_currentSearchFrame, 2, 1);
        panes.Controls.Add(_availableFrame, 0, 2); panes.AddActions(1, 2, _add, _remove);
        panes.Controls.Add(_currentFrame, 2, 2); panes.AddActions(3, 2, _up, _down);
        _layout.RowStyles.Add(new(SizeType.Percent, 100));
        _layout.RowStyles.Add(new(SizeType.AutoSize));
        _layout.Controls.Add(panes, 0, 0);
        _actions.Controls.AddRange([_reset, _reload]);
        panes.Controls.Add(_actions, 0, 3); _layout.Controls.Add(_status, 0, 1); Controls.Add(_layout);
        _available.DrawItem += DrawRow; _current.DrawItem += DrawRow;
        _available.SelectedIndexChanged += (_, _) => UpdateActions(); _current.SelectedIndexChanged += (_, _) => UpdateActions();
        _available.DoubleClick += (_, _) => AddSelected(); _current.DoubleClick += (_, _) => RemoveSelected();
        _search.TextChanged += (_, _) => RefreshAvailable();
        _currentSearch.TextChanged += (_, _) => RefreshCurrent();
        RibbonOptionsBackground.Bind(this, ribbon);
        RefreshDraft(); UpdateMetrics();
        ribbon.CanUserCustomizeQuickAccessChanged += RefreshPermission;
        RefreshPermission(null, EventArgs.Empty);
    }

    /// <summary>Gets the owned draft session. After changing it programmatically, call RefreshDraft to update the page.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonCustomizationSession Session { get; }

    /// <summary>Reloads the displayed catalog and current draft without applying or discarding edits.</summary>
    public void RefreshDraft()
    {
        _catalog = _ribbon.CommandCatalog.GetAvailable(RibbonCustomizationTarget.QuickAccess);
        RefreshAvailable(); RefreshCurrent(); Status("");
        UpdateActions();
    }

    /// <summary>Attempts to apply the draft. Validation or stale-state errors are shown on the page and return false; application event exceptions propagate.</summary>
    public bool ApplyChanges()
    {
        if (!Session.CanEdit) return false;
        // Capture errors from preflight/commit only. Host persistence handlers keep
        // their ordinary exception semantics rather than being reported as draft failures.
        int version = Session.ApplyVersion;
        try
        {
            if (!Session.Apply()) { Status(RibbonLocalization.GetString("CompleteTheHighlightedRibbonInputBeforeApplying")); return false; }
            RefreshDraft(); return true;
        }
        catch (InvalidOperationException e) when (version == Session.ApplyVersion) { Status(e.Message); return false; }
        catch (ArgumentException e) when (version == Session.ApplyVersion) { Status(e.Message); return false; }
    }
    private void Status(string text) { _status.Text = text; _status.Visible = text.Length > 0; }
    private void ResetCommands()
    {
        if (!_ribbon.CanUserCustomizeQuickAccess) return;
        // This page edits commands; placement and visibility belong to the menu.
        var position = Session.Draft.QuickAccessPosition; bool visible = Session.Draft.QuickAccessVisible;
        Session.Reset();
        Session.Draft.QuickAccessPosition = position; Session.Draft.QuickAccessVisible = visible;
        RefreshDraft();
    }

    private static RibbonOptionsListBox List(string name, string label) => new() { Name = name, AccessibleName = label, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Margin = Padding.Empty, IntegralHeight = false, DrawMode = DrawMode.OwnerDrawFixed, HorizontalScrollbar = false };
    private RibbonOptionsFrame Frame(string name, Control child, DockStyle dock)
    {
        var frame = new RibbonOptionsFrame(_ribbon) { Name = name, Dock = dock, Margin = Padding.Empty };
        frame.Controls.Add(child); return frame;
    }
    private Button Button(string name, string? textKey, Action action, string glyph = "")
    {
        var button = new RibbonOptionsButton(_ribbon) { Name = name, Text = glyph, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, UseVisualStyleBackColor = true };
        button.Click += (_, _) => action(); return textKey is null ? button : RibbonLocalization.Bind(button, text: textKey);
    }
    private void RefreshAvailable()
    {
        string? id = (_available.SelectedItem as Row)?.Id;
        _available.BeginUpdate(); _available.Items.Clear();
        foreach (var e in _catalog.Where(e => (e.Text + " " + e.Category).Contains(_search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)))
            _available.Items.Add(new Row(e.CommandId, e, e.Text));
        Select(_available, id); _available.EndUpdate(); UpdateActions();
    }
    private void RefreshCurrent(string? selected = null)
    {
        selected ??= (_current.SelectedItem as Row)?.Id;
        _current.BeginUpdate(); _current.Items.Clear();
        foreach (var e in Session.Draft.QuickAccess)
        {
            var entry = _catalog.FirstOrDefault(c => c.CommandId == e.CommandId);
            if (((entry?.Text ?? e.CommandId) + " " + entry?.Category).Contains(_currentSearch.Text.Trim(), StringComparison.CurrentCultureIgnoreCase))
                _current.Items.Add(new Row(e.Id, entry, e.CommandId));
        }
        Select(_current, selected); _current.EndUpdate(); UpdateActions();
    }
    private static void Select(ListBox list, string? id)
    {
        int index = Enumerable.Range(0, list.Items.Count).FirstOrDefault(i => ((Row)list.Items[i]).Id == id, -1);
        list.SelectedIndex = index >= 0 ? index : list.Items.Count > 0 ? 0 : -1;
    }
    private void AddSelected()
    {
        if (!_ribbon.CanUserCustomizeQuickAccess || !_add.Enabled || _available.SelectedItem is not Row { Entry: { } e }) return;
        var row = new RibbonCustomizationEntry { CommandId = e.CommandId }; Session.Draft.QuickAccess.Add(row); RefreshCurrent(row.Id);
    }
    private void RemoveSelected()
    {
        if (!_ribbon.CanUserCustomizeQuickAccess || _current.SelectedItem is not Row row) return;
        int index = _current.SelectedIndex;
        Session.Draft.QuickAccess.RemoveAll(e => e.Id == row.Id); RefreshCurrent();
        if (_current.Items.Count > 0) _current.SelectedIndex = Math.Min(index, _current.Items.Count - 1);
    }
    private void MoveSelected(int delta)
    {
        if (!_ribbon.CanUserCustomizeQuickAccess) return;
        int index = SelectedDraftIndex(), next = index + delta;
        if (index < 0 || next < 0 || next >= Session.Draft.QuickAccess.Count) return;
        var row = Session.Draft.QuickAccess[index]; Session.Draft.QuickAccess.RemoveAt(index); Session.Draft.QuickAccess.Insert(next, row); RefreshCurrent(row.Id);
    }
    private void UpdateActions()
    {
        if (_add is null) return;
        _add.Enabled = _available.SelectedItem is Row { Entry: { } e } && !Session.Draft.QuickAccess.Any(r => r.CommandId == e.CommandId);
        int index = SelectedDraftIndex();
        _remove.Enabled = index >= 0; _up.Enabled = index > 0;
        _down.Enabled = index >= 0 && index < Session.Draft.QuickAccess.Count - 1;
    }
    private void RefreshPermission(object? sender, EventArgs e) => _panes.Enabled = _ribbon.CanUserCustomizeQuickAccess;
    private int SelectedDraftIndex() => _current.SelectedItem is Row row ? Session.Draft.QuickAccess.FindIndex(e => e.Id == row.Id) : -1;
    private void DrawRow(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || sender is not ListBox list || list.Items[e.Index] is not Row row) return;
        var text = row.Entry is { } entry ? (ReferenceEquals(list, _available) ? entry.Category + " › " : "") + entry.Text : row.Fallback + " (unavailable)";
        RibbonOptionsRowRenderer.Draw(_rowPainter, new RibbonPaintContext(e.Graphics, e.Bounds, _ribbon.Theme, Font, DeviceDpi) { RightToLeft = _ribbon.IsRtl, Hot = list is RibbonOptionsListBox state && state.HotIndex == e.Index, BackgroundBounds = list is RibbonOptionsListBox paintList ? paintList.FullBackgroundBounds(e) : default }, row.Entry?.Source, text, e.State.HasFlag(DrawItemState.Selected));
        e.DrawFocusRectangle();
    }
    internal int ScaleLogical(int value) => (int)Math.Ceiling(value * DeviceDpi / 96d);
    internal Size PageMinimum
    {
        get
        {
            var measured = RibbonQuickAccessEditorMetrics.Minimum(DeviceDpi, Font.Height, _ribbon.Density);
            return new(Math.Max(MinimumSize.Width, measured.Width), Math.Max(MinimumSize.Height, measured.Height));
        }
    }
    internal void RefreshAppearance()
    {
        RibbonOptionsBackground.ApplyEditorColors(this, _panes, _ribbon);
        UpdateMetrics();
    }
    private void UpdateMetrics()
    {
        if (_ribbon is null || _add is null || _currentFrame is null) return;
        SuspendLayout();
        int gap = ScaleLogical(8), height = RibbonQuickAccessEditorMetrics.RowHeight(DeviceDpi, Font.Height, _ribbon.Density);
        var minimum = RibbonQuickAccessEditorMetrics.Minimum(DeviceDpi, Font.Height, _ribbon.Density);
        MinimumSize = new(Math.Max(MinimumSize.Width, minimum.Width), minimum.Height);
        Padding = Padding.Empty; _available.ItemHeight = height; _current.ItemHeight = height;
        _panes.UpdateMetrics(DeviceDpi, Font, _ribbon.Density);
        foreach (var frame in new[] { _searchFrame, _currentSearchFrame })
        { frame.Height = frame.RequiredTextHeight(RibbonQuickAccessEditorMetrics.ButtonHeight(DeviceDpi, Font.Height, _ribbon.Density)); frame.Margin = new(0, gap, 0, gap); }
        foreach (var search in new[] { _search, _currentSearch }) { search.BackColor = _ribbon.Theme.Surface; search.ForeColor = _ribbon.Theme.Foreground; }
        LayoutSearch();
        foreach (var button in new[] { _add, _remove, _up, _down, _reset, _reload })
        {
            button.MinimumSize = new(ScaleLogical(button == _up || button == _down ? 40 : 86), RibbonQuickAccessEditorMetrics.ButtonHeight(DeviceDpi, Font.Height, _ribbon.Density));
            button.Padding = new(ScaleLogical(5), 0, ScaleLogical(5), 0); button.Margin = new(gap / 2);
        }
        _reset.Margin = _reload.Margin = new(0, gap, gap, 0);
        _available.BackColor = _current.BackColor = RibbonOptionsRenderer.ListBackground(_ribbon.Theme); _available.ForeColor = _current.ForeColor = _ribbon.Theme.Foreground;
        foreach (var frame in new[] { _searchFrame, _currentSearchFrame, _availableFrame, _currentFrame }) frame.RefreshAppearance();
        ResumeLayout(true); Invalidate(true);
    }
    private void LayoutSearch()
    {
        if (_currentSearchFrame is null) return;
        foreach (var (search, frame) in new[] { (_search, _searchFrame), (_currentSearch, _currentSearchFrame) })
            search.Bounds = frame.TextBounds(search.Height);
    }
    /// <inheritdoc />
    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); UpdateMetrics(); }
    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); UpdateMetrics(); }
    /// <inheritdoc />
    protected override void Dispose(bool disposing) { if (disposing) { _ribbon.CanUserCustomizeQuickAccessChanged -= RefreshPermission; Session?.Dispose(); } base.Dispose(disposing); if (disposing) _rowPainter.Dispose(); }
}

internal static class RibbonQuickAccessEditorMetrics
{
    private static int Scale(int value, int dpi) => (int)Math.Ceiling(value * dpi / 96d);
    internal static int RowHeight(int dpi, int fontHeight, RibbonDensity density) => Math.Max(Scale(density == RibbonDensity.Touch ? 44 : 24, dpi), fontHeight + Scale(8, dpi));
    internal static int ButtonHeight(int dpi, int fontHeight, RibbonDensity density) => Math.Max(Scale(density == RibbonDensity.Touch ? 44 : 28, dpi), fontHeight + Scale(12, dpi));
    internal static Size Minimum(int dpi, int fontHeight, RibbonDensity density) => new(Math.Max(Scale(650, dpi), fontHeight * 28), Scale(24, dpi) + fontHeight * 2 + RowHeight(dpi, fontHeight, density) * 3 + ButtonHeight(dpi, fontHeight, density) * 2);
    internal static Rectangle ClampWindow(Rectangle requested, Rectangle work, int dpi)
    {
        int inset = Math.Min(Scale(8, dpi), Math.Max(0, Math.Min(work.Width, work.Height) / 4));
        int width = Math.Clamp(requested.Width, 1, Math.Max(1, work.Width - 2 * inset));
        int height = Math.Clamp(requested.Height, 1, Math.Max(1, work.Height - 2 * inset));
        return new(Math.Clamp(requested.Left, work.Left + inset, work.Right - inset - width), Math.Clamp(requested.Top, work.Top + inset, work.Bottom - inset - height), width, height);
    }
}
