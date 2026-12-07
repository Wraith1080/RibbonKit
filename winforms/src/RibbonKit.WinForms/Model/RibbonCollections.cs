using System.Collections.ObjectModel;
using System.ComponentModel;

namespace RibbonKit.WinForms;

/// <summary>A collection that gives each component exactly one logical owner.</summary>
public class RibbonElementCollection<T> : Collection<T> where T : RibbonElement
{
    private readonly object _owner;
    internal RibbonElementCollection(object owner) => _owner = owner;
    private RibbonControl? Ribbon => _owner is RibbonControl r ? r : (_owner as RibbonElement)?.Ribbon;
    private void Changed()
    {
        if (_owner is RibbonGalleryItem gallery) gallery.Reconcile();
        if (Ribbon is { } ribbon) ribbon.ModelChanged(preservePopups: ribbon.Popups.IsPreparingContent(_owner as RibbonElement, true));
    }
    private void Verify(T item, T? replacing = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item is RibbonGroupLauncherItem)
            throw new ArgumentException("A dialog launcher belongs to a group's DialogLauncher property.", nameof(item));
        if (item is RibbonGalleryTile && _owner is not RibbonGalleryItem)
            throw new ArgumentException("Gallery tiles belong to a gallery's Items collection.", nameof(item));
        if (_owner is RibbonGalleryItem && item is not RibbonGalleryTile)
            throw new ArgumentException("Gallery Items must contain gallery tiles.", nameof(item));
        if (item is RibbonBackstagePageItem && _owner is not RibbonBackstage)
            throw new ArgumentException("Backstage pages belong to Backstage.Items or FooterItems.", nameof(item));
        if (_owner is RibbonBackstage && item is not (RibbonBackstagePageItem or RibbonMenuSeparatorItem) && item.GetType() != typeof(RibbonButtonItem))
            throw new ArgumentException("Backstage entries must be pages, button commands or decorative separators.", nameof(item));
        if (item is RibbonMenuSeparatorItem && _owner is not (RibbonGroup or RibbonDropDownItem or RibbonBackstage or RibbonApplicationMenu))
            throw new ArgumentException("Separators belong to a group, dropdown or Backstage navigation collection.", nameof(item));
        if (item.IsDisposed)
            throw new ObjectDisposedException(item.GetType().Name);
        if (item.Parent is not null && !ReferenceEquals(item, replacing))
            throw new InvalidOperationException("A ribbon component can only belong to one collection.");
        if (item.Tree().Contains(_owner))
            throw new InvalidOperationException("A ribbon component cannot contain its owner.");
        Ribbon?.ValidateAddition(item, replacing);
        if (Ribbon is null && _owner is RibbonElement owner)
        {
            while (owner.Parent is RibbonElement parent)
                owner = parent;
            var excluded = replacing?.Tree().ToHashSet() ?? [];
            var existing = owner.Tree().Where(n => !excluded.Contains(n)).Select(n => n.Id).ToHashSet(StringComparer.Ordinal);
            foreach (var node in item.Tree())
                if (!existing.Add(node.Id))
                    throw new ArgumentException("Duplicate component identity: " + node.Id);
        }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in item.Tree())
            if (!ids.Add(node.Id))
                throw new ArgumentException("Duplicate component identity: " + node.Id);
    }
    /// <inheritdoc />
    protected override void InsertItem(int index, T item)
    {
        Verify(item);
        Ribbon?.VerifyAccess();
        if (_owner is RibbonMessageBar && Ribbon is { CanAnimateMessageChange: true } messageHost)
        { messageHost.Motion.Change(false, () => InsertItem(index, item), messages: true); return; }
        if (item is RibbonTab { Visible: true } && Ribbon is { CanAnimateHeaderArrival: true } motionHost)
        { motionHost.Motion.Change(false, () => InsertItem(index, item), headers: true); return; }
        base.InsertItem(index, item);
        item.Parent = _owner;
        if (_owner is RibbonElement owner) item.BindingContext = owner.BindingContext;
        else if (Ribbon is { } ribbon) item.BindingContext = ribbon.BindingContext;
        RibbonRadioButtonItem.NormalizeAttached(item);
        Changed();
    }
    /// <inheritdoc />
    protected override void SetItem(int index, T item)
    {
        var previous = this[index];
        if (ReferenceEquals(item, previous))
            return;
        Verify(item, previous);
        Ribbon?.VerifyAccess();
        if (_owner is RibbonBackstage backstage) backstage.Removing(previous, index);
        previous.Parent = null;
        base.SetItem(index, item);
        item.Parent = _owner;
        if (_owner is RibbonElement owner) item.BindingContext = owner.BindingContext;
        else if (Ribbon is { } ribbon) item.BindingContext = ribbon.BindingContext;
        RibbonRadioButtonItem.NormalizeAttached(item);
        Changed();
    }
    /// <inheritdoc />
    protected override void RemoveItem(int index)
    {
        Ribbon?.VerifyAccess();
        var ribbon = Ribbon;
        var item = this[index];
        if (_owner is RibbonMessageBar && !item.IsDisposed && ribbon is { CanAnimateMessageChange: true })
        { ribbon.Motion.Change(false, () => RemoveItem(index), messages: true); return; }
        if (_owner is RibbonBackstage backstage) backstage.Removing(item, index);
        if (item is RibbonTab tab)
            ribbon?.RemovingTab(tab, index);
        item.Parent = null;
        base.RemoveItem(index);
        Changed();
    }
    /// <inheritdoc />
    protected override void ClearItems()
    {
        Ribbon?.VerifyAccess();
        if (_owner is RibbonMessageBar && Count > 0 && Ribbon is { CanAnimateMessageChange: true } messageHost)
        { messageHost.Motion.Change(false, ClearItems, messages: true); return; }
        foreach (var item in this)
            item.Parent = null;
        base.ClearItems();
        Changed();
    }
    /// <summary>Adds authored components in order.</summary>
    public void AddRange(params T[] items)
    {
        foreach (var item in items)
            Add(item);
    }
}

/// <summary>Owns the tabs of one ribbon.</summary>
[Editor("RibbonKit.WinForms.Design.TabCollectionEditor, RibbonKit.WinForms.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
public sealed class RibbonTabCollection : RibbonElementCollection<RibbonTab>
{
    internal RibbonTabCollection(object owner) : base(owner) { }
}
/// <summary>Owns the groups of one tab.</summary>
[Editor("RibbonKit.WinForms.Design.GroupCollectionEditor, RibbonKit.WinForms.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
public sealed class RibbonGroupCollection : RibbonElementCollection<RibbonGroup>
{
    internal RibbonGroupCollection(object owner) : base(owner) { }
}
/// <summary>Owns the items of one group, dropdown or Backstage navigation section.</summary>
[Editor("RibbonKit.WinForms.Design.ItemCollectionEditor, RibbonKit.WinForms.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
public sealed class RibbonItemCollection : RibbonElementCollection<RibbonItem>
{
    internal RibbonItemCollection(object owner) : base(owner) { }
}
