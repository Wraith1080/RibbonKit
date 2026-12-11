using System.ComponentModel;

namespace RibbonKit.WinForms;

/// <summary>An extensible options dialog that offers built-in customization pages according to their Ribbon and QAT permissions. Attached pages are dialog-owned.</summary>
public sealed class RibbonQuickAccessCustomizationForm : RibbonOptionsDialog
{
    private readonly RibbonControl _ribbon;
    private readonly RibbonOptionsPage _classicPage, _simplifiedPage, _quickAccessPage;
    private int? _ribbonPageIndex, _quickAccessPageIndex;
    internal RibbonOptionsPage ActiveRibbonPage => _ribbon.LayoutMode == RibbonLayoutMode.Simplified ? _simplifiedPage : _classicPage;
    /// <summary>Creates available Ribbon and QAT options pages and selects QAT when available. Each page applies independently; Cancel discards unapplied edits.</summary>
    public RibbonQuickAccessCustomizationForm(RibbonControl ribbon, string applicationId) : base(ribbon)
    {
        Name = "QuickAccessCustomizationForm";
        _ribbon = ribbon;
        Editor = new(ribbon, applicationId) { Dock = DockStyle.Fill };
        RibbonEditor = new(ribbon, applicationId) { Dock = DockStyle.Fill };
        SimplifiedEditor = new(ribbon, applicationId) { Dock = DockStyle.Fill };
        _classicPage = RibbonLocalization.Bind(new CustomizeRibbonPage(RibbonEditor) { Name = "CustomizeRibbonOptionsPage" }, text: "CustomizeRibbonPage");
        _simplifiedPage = RibbonLocalization.Bind(new SimplifiedPage(SimplifiedEditor) { Name = "CustomizeSimplifiedOptionsPage" }, text: "CustomizeRibbonPage");
        if (ribbon.CanUserCustomizeRibbon) Pages.Add(ActiveRibbonPage);
        _quickAccessPage = RibbonLocalization.Bind(new QuickAccessPage(Editor) { Name = "QuickAccessOptionsPage" }, text: "QuickAccessToolbar");
        if (ribbon.CanUserCustomizeQuickAccess)
        {
            Pages.Add(_quickAccessPage);
            SelectedPage = _quickAccessPage;
        }
        ribbon.LayoutModeChanged += RefreshRibbonPage;
        ribbon.CanUserCustomizeRibbonChanged += RefreshRibbonPage;
        ribbon.CanUserCustomizeQuickAccessChanged += RefreshQuickAccessPage;
        ribbon.UserPermissionsChanged += PolicyChanged;
        RibbonEditor.Session.Applied += RefreshQuickAccessDraft;
        SimplifiedEditor.Session.Applied += RefreshQuickAccessDraft;
        ShellPaletteChanged += RefreshEditorsAppearance;
    }
    /// <summary>Gets the owned reusable editor and its draft session.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonQuickAccessCustomizationEditor Editor { get; }
    /// <summary>Gets the owned reusable Customize Ribbon editor and its independent draft session.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonCustomizationEditor RibbonEditor { get; }
    /// <summary>Gets the owned Simplified editor. Its page is offered when Simplified mode is active and Ribbon customization is allowed.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonSimplifiedCustomizationEditor SimplifiedEditor { get; }
    private void RefreshEditorsAppearance()
    {
        Editor.RefreshAppearance();
        RibbonEditor.RefreshAppearance();
        SimplifiedEditor.RefreshAppearance();
    }
    private void PolicyChanged(object? sender, EventArgs e) => RefreshApplyAction();
    private void RefreshQuickAccessDraft(object? sender, EventArgs e)
    {
        if (Editor.Session.HasChanges) return;
        Editor.Session.Reload();
        Editor.RefreshDraft();
    }
    private void RefreshRibbonPage(object? sender, EventArgs e)
    {
        var current = Pages.Contains(_classicPage) ? _classicPage : Pages.Contains(_simplifiedPage) ? _simplifiedPage : null;
        var next = _ribbon.CanUserCustomizeRibbon ? ActiveRibbonPage : null;
        if (ReferenceEquals(current, next)) return;

        var selected = SelectedPage;
        if (current is not null)
        {
            _ribbonPageIndex = Pages.IndexOf(current);
            Pages.RemoveAt(_ribbonPageIndex.Value);
        }
        if (next is null) return;

        if (ReferenceEquals(next, _classicPage) && !RibbonEditor.Session.HasChanges) { RibbonEditor.Session.Reload(); RibbonEditor.RefreshDraft(); }
        if (ReferenceEquals(next, _simplifiedPage) && !SimplifiedEditor.Session.HasChanges) { SimplifiedEditor.Session.Reload(); SimplifiedEditor.RefreshDraft(); }
        int quickAccessIndex = Pages.IndexOf(_quickAccessPage);
        int lastIndex = current is null && quickAccessIndex >= 0 ? quickAccessIndex : Pages.Count;
        Pages.Insert(Math.Min(_ribbonPageIndex ?? lastIndex, lastIndex), next);
        if (current is not null) SelectedPage = ReferenceEquals(selected, current) ? next : selected;
    }
    private void RefreshQuickAccessPage(object? sender, EventArgs e)
    {
        int index = Pages.IndexOf(_quickAccessPage);
        if (!_ribbon.CanUserCustomizeQuickAccess)
        {
            if (index < 0) return;
            _quickAccessPageIndex = index;
            Pages.RemoveAt(index);
            return;
        }
        if (index >= 0) return;

        RefreshQuickAccessDraft(sender, e);
        int firstIndex = Pages.IndexOf(ActiveRibbonPage) + 1;
        Pages.Insert(Math.Clamp(_quickAccessPageIndex ?? Pages.Count, firstIndex, Pages.Count), _quickAccessPage);
    }

    internal override IEnumerable<RibbonOptionsPage> PagesToCancel =>
        Pages.Concat([_classicPage, _simplifiedPage, _quickAccessPage]).Distinct().Where(page => !page.IsDisposed);

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ribbon.LayoutModeChanged -= RefreshRibbonPage;
            _ribbon.CanUserCustomizeRibbonChanged -= RefreshRibbonPage;
            _ribbon.CanUserCustomizeQuickAccessChanged -= RefreshQuickAccessPage;
            _ribbon.UserPermissionsChanged -= PolicyChanged;
        }
        base.Dispose(disposing);
        if (disposing) { _classicPage.Dispose(); _simplifiedPage.Dispose(); _quickAccessPage.Dispose(); }
    }
    private sealed class SimplifiedPage : RibbonOptionsPage
    {
        private readonly RibbonSimplifiedCustomizationEditor _editor;
        internal SimplifiedPage(RibbonSimplifiedCustomizationEditor editor) { _editor = editor; Controls.Add(editor); MinimumSize = editor.PageMinimum; }
        internal override bool CanApply => _editor.Session.CanEdit;
        internal override bool ApplyCore() => _editor.ApplyChanges();
        internal override void CancelCore() => _editor.Session.Cancel();
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); if (_editor is not null) { _editor.Font = Font; MinimumSize = _editor.PageMinimum; Parent?.PerformLayout(); } }
        protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); MinimumSize = _editor.PageMinimum; Parent?.PerformLayout(); }
    }
    private sealed class CustomizeRibbonPage : RibbonOptionsPage
    {
        private readonly RibbonCustomizationEditor _editor;
        internal CustomizeRibbonPage(RibbonCustomizationEditor editor) { _editor = editor; Controls.Add(editor); MinimumSize = editor.PageMinimum; }
        internal override bool CanApply => _editor.Session.CanEdit;
        internal override bool ApplyCore() => _editor.ApplyChanges();
        internal override void CancelCore() => _editor.Session.Cancel();
        private void RefreshMinimum() { var minimum = _editor.PageMinimum; MinimumSize = new(Math.Max(MinimumSize.Width, minimum.Width), minimum.Height); Parent?.PerformLayout(); }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); if (_editor is not null) { _editor.Font = Font; RefreshMinimum(); } }
        protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); RefreshMinimum(); }
    }
    private sealed class QuickAccessPage : RibbonOptionsPage
    {
        private readonly RibbonQuickAccessCustomizationEditor _editor;
        internal QuickAccessPage(RibbonQuickAccessCustomizationEditor editor) { _editor = editor; Controls.Add(editor); MinimumSize = editor.PageMinimum; }
        internal override bool CanApply => Parent is not null && _editor.Session.CanEdit;
        internal override bool ApplyCore() => _editor.ApplyChanges();
        internal override void CancelCore() => _editor.Session.Cancel();
        private void RefreshMinimum()
        {
            var minimum = _editor.PageMinimum;
            MinimumSize = new(Math.Max(MinimumSize.Width, minimum.Width), minimum.Height);
            Parent?.PerformLayout();
        }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); if (_editor is not null) { _editor.Font = Font; RefreshMinimum(); } }
        protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); RefreshMinimum(); }
    }
}
