using System.ComponentModel;

namespace RibbonKit.WinForms;

public partial class RibbonForm
{
    private Dictionary<Form, RibbonMergeSource>? _mdiSources;
    private Form? _observedMdiChild;
    private RibbonControl? _mdiRibbon;
    private RibbonMergeSource? _mdiSource;
    private MenuStrip? _mdiCaptionSink;
    private RibbonMdiWorkspace? _mdiWorkspace;
    private bool _mergeMdiChildCaption, _syncingMdi, _mdiSyncPending;

    /// <summary>Gets or sets whether the ribbon presents the native maximized child's window commands. Requires an associated ribbon.</summary>
    [Category("Behavior"), DefaultValue(false)]
    public bool MergeMdiChildCaption
    {
        get => _mergeMdiChildCaption;
        set
        {
            if (_mergeMdiChildCaption == value) return;
            _mergeMdiChildCaption = value;
            RefreshMdiWorkspace();
            SyncMdiRibbon();
        }
    }

    /// <summary>Associates a document-owned source with a native child of this form. Set the child's MdiParent first. Pass null to remove the association. Each child owns its own source and disposes it with the form.</summary>
    public void SetMdiMergeSource(Form child, RibbonMergeSource? source)
    {
        ArgumentNullException.ThrowIfNull(child);
        ObjectDisposedException.ThrowIf(IsDisposed || Disposing, this);
        Ribbon?.VerifyAccess();
        if (_mdiSources?.TryGetValue(child, out var current) == true && ReferenceEquals(current, source)) return;
        if (source is not null)
        {
            ObjectDisposedException.ThrowIf(child.IsDisposed || child.Disposing, child);
            ObjectDisposedException.ThrowIf(source.IsDisposed, source);
            if (!ReferenceEquals(child.MdiParent, this))
                throw new ArgumentException("Set the child's MdiParent to this form first.", nameof(child));
            if (source.IsMerged || _mdiSources?.ContainsValue(source) == true)
                throw new ArgumentException("Use a separate unmerged source for each MDI child.", nameof(source));
            Ribbon?.ValidateAddition(source, _mdiSource);
        }

        RemoveMdiSource(child);
        if (source is not null)
        {
            (_mdiSources ??= []).Add(child, source);
            child.ParentChanged += MdiDocumentParentChanged;
            child.Disposed += MdiDocumentDisposed;
            source.Disposed += MdiSourceDisposed;
        }
        SyncMdiRibbon();
    }

    /// <inheritdoc />
    protected override void OnMdiChildActivate(EventArgs e)
    {
        SyncMdiRibbon();
        base.OnMdiChildActivate(e);
    }

    private void MdiDocumentParentChanged(object? sender, EventArgs e)
    {
        if (sender is Form child && !ReferenceEquals(child.MdiParent, this))
            MdiDocumentDisposed(child, e);
    }

    private void MdiDocumentDisposed(object? sender, EventArgs e)
    {
        RemoveMdiSource((Form)sender!);
        SyncMdiRibbon();
    }

    private void MdiSourceDisposed(object? sender, EventArgs e)
    {
        if (_mdiSources?.FirstOrDefault(entry => ReferenceEquals(entry.Value, sender)).Key is { } child)
        {
            RemoveMdiSource(child);
            SyncMdiRibbon();
        }
    }

    private void RemoveMdiSource(Form child)
    {
        if (_mdiSources is null || !_mdiSources.Remove(child, out var source)) return;
        child.ParentChanged -= MdiDocumentParentChanged;
        child.Disposed -= MdiDocumentDisposed;
        source.Disposed -= MdiSourceDisposed;
    }

    private void ObserveMdiChild(Form? child)
    {
        if (ReferenceEquals(_observedMdiChild, child)) return;
        if (_observedMdiChild is { } old)
        {
            old.Resize -= MdiCaptionChanged;
            old.StyleChanged -= MdiCaptionChanged;
        }
        _observedMdiChild = child;
        if (child is not null)
        {
            child.Resize += MdiCaptionChanged;
            child.StyleChanged += MdiCaptionChanged;
        }
    }

    private void MdiCaptionChanged(object? sender, EventArgs e) => SyncMdiRibbon();

    private void SyncMdiRibbon()
    {
        if (IsDisposed || Disposing || _disposingBackdrop || DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
        if (_mdiSources is null && !_mergeMdiChildCaption && _mdiRibbon is null) return;
        _mdiSyncPending = true;
        if (_syncingMdi) return;

        _syncingMdi = true;
        try
        {
            while (_mdiSyncPending)
            {
                _mdiSyncPending = false;
                var active = ActiveMdiChild;
                if (active is { IsDisposed: true } or { Disposing: true } || active?.MdiParent != this) active = null;
                var ribbon = Ribbon is { IsDisposed: false, Disposing: false } candidate ? candidate : null;
                if (!ReferenceEquals(_mdiRibbon, ribbon))
                {
                    if (_mdiRibbon is { IsDisposed: false, Disposing: false } oldRibbon)
                    {
                        oldRibbon.SetMdiCaptionChild(null);
                        if (_mdiSource?.MergedInto == oldRibbon) oldRibbon.Unmerge(_mdiSource);
                    }
                    _mdiRibbon = ribbon;
                    _mdiSource = null;
                    if (_mdiSyncPending) continue;
                }

                ObserveMdiChild(_mergeMdiChildCaption ? active : null);
                if (ribbon is null) continue;
                ribbon.SetMdiCaptionChild(_mergeMdiChildCaption && ReferenceEquals(MainMenuStrip, _mdiCaptionSink)
                    && active is { WindowState: FormWindowState.Maximized, ControlBox: true } ? active : null);
                if (_mdiSyncPending) continue;
                var source = active is not null && _mdiSources?.TryGetValue(active, out var documentSource) == true
                    && !documentSource.IsDisposed ? documentSource : null;
                if (!ReferenceEquals(_mdiSource, source))
                {
                    ribbon.AnimateMergeChange(source, () =>
                    {
                        var previous = _mdiSource;
                        _mdiSource = null;
                        if (previous?.MergedInto == ribbon) ribbon.Unmerge(previous);
                        if (!_mdiSyncPending && source is not null)
                        {
                            ribbon.Merges.Merge(source);
                            _mdiSource = source;
                        }
                    });
                }
            }
        }
        finally { _syncingMdi = false; }
    }

    private void ReleaseMdiSources()
    {
        ReleaseMdiWorkspace();
        ObserveMdiChild(null);
        if (_mdiSources is not null)
            foreach (var child in _mdiSources.Keys.ToArray()) RemoveMdiSource(child);
        _mdiRibbon = null;
        _mdiSource = null;
    }

    internal void RefreshMdiWorkspace()
    {
        if (IsDisposed || Disposing || _disposingBackdrop || DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
        if (!IsMdiContainer || Ribbon is not { IsDisposed: false } ribbon || Controls.OfType<MdiClient>().FirstOrDefault() is not { } client)
        {
            if (_mdiWorkspace is not null || _mdiCaptionSink is not null) ReleaseMdiWorkspace();
            return;
        }
        if (_mdiWorkspace?.Client != client)
        {
            _mdiWorkspace?.Dispose();
            _mdiWorkspace = new(client);
        }
        _mdiWorkspace.Refresh(ribbon.Theme);

        if (!_mergeMdiChildCaption)
        {
            ReleaseMdiCaptionSink();
            return;
        }
        if (MainMenuStrip is not null) return;

        // WinForms installs a native dummy HMENU when MainMenuStrip is unset.
        // A maximized child then contributes standard buttons to that menu,
        // which can paint across the custom caption on frame activation.
        // A managed menu without a visual parent prevents that Win32 fallback.
        MainMenuStrip = _mdiCaptionSink ??= new() { Visible = false, AllowMerge = false };
    }

    internal void RefreshMdiDocumentCaptions()
    {
        if (!IsMdiContainer || Disposing || IsDisposed) return;
        foreach (var child in MdiChildren.OfType<RibbonMdiChildForm>()) child.RefreshDocumentCaption();
    }

    private void ReleaseMdiWorkspace()
    {
        var workspace = _mdiWorkspace;
        _mdiWorkspace = null;
        workspace?.Dispose();
        ReleaseMdiCaptionSink();
    }

    private void ReleaseMdiCaptionSink()
    {
        if (_mdiCaptionSink is not { } sink) return;
        _mdiCaptionSink = null;
        if (ReferenceEquals(MainMenuStrip, sink)) MainMenuStrip = null;
        sink.Dispose();
    }
}
