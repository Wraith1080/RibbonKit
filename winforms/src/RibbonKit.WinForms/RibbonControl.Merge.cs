using System.ComponentModel;

namespace RibbonKit.WinForms;

public partial class RibbonControl
{
    private RibbonMergeService? _merges;
    internal RibbonMergeService Merges => _merges ??= new(this);
    /// <summary>Projects a borrowed source into this host. Returns false when it is already merged here. The application retains ownership and drives activation.</summary>
    public bool Merge(RibbonMergeSource source)
    {
        ObjectDisposedException.ThrowIf(_disposing || IsDisposed, this);
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(source);
        bool merged = false;
        AnimateMergeChange(source, () => merged = Merges.Merge(source));
        return merged;
    }
    internal void AnimateMergeChange(RibbonMergeSource? arrival, Action change)
    {
        if (arrival is { IsMerged: false, Visible: true } && CanAnimateHeaderArrival &&
            (arrival.Tabs.Any(t => t.Visible) || arrival.Groups.Any(g => g.Visible)))
            Motion.Change(false, change, headers: true, mergedGroups: true);
        else change();
    }
    /// <summary>Removes this source's presentation by identity. Models remain owned by the source; QAT references and native presenters are parked for reuse.</summary>
    public bool Unmerge(RibbonMergeSource source) => Merges.Unmerge(source);
    /// <summary>Gets a snapshot of authored and currently merged tabs in presentation order. Tabs remains the host's authored collection.</summary>
    [Browsable(false)]
    public IReadOnlyList<RibbonTab> GetPresentedTabs()
    {
        if (ModalTab is { } modal) return UnfilteredTabs.Where(t => ReferenceEquals(t, modal)).ToArray();
        var tabs = UnfilteredTabs.Where(t => CommandCatalog?.Structure.Hidden(t) != true).ToArray();
        var preview = DesignPreviewTab;
        var positioned = tabs.Where(t => Displayed(t) && Placement(t) != RibbonContextualTabPlacement.Original).ToArray();
        if (positioned.Length == 0) return tabs;

        var first = positioned.Where(t => t.ContextualPlacement == RibbonContextualTabPlacement.First).ToArray();
        var last = positioned.Where(t => t.ContextualPlacement == RibbonContextualTabPlacement.Last);
        var middle = tabs.Where(t => Displayed(t) && Placement(t) == RibbonContextualTabPlacement.Original).ToList();
        int next = 0;
        foreach (var tab in positioned.Where(t => t.ContextualPlacement == RibbonContextualTabPlacement.Custom).OrderBy(t => t.ContextualIndex))
        {
            // First and Last reserve their slots. Advance past each inserted
            // tab so equal or overlapping requests keep their relative order.
            int index = Math.Clamp(tab.ContextualIndex - first.Length, next, middle.Count);
            middle.Insert(index, tab);
            next = index + 1;
        }

        // Keep hidden tabs available for selection validation and header
        // arrivals. Only the visible slots take part in placement.
        var ordered = first.Concat(middle).Concat(last).ToArray();
        int visibleIndex = 0;
        for (int i = 0; i < tabs.Length; i++)
            if (Displayed(tabs[i])) tabs[i] = ordered[visibleIndex++];
        return tabs;

        bool Displayed(RibbonTab tab) => tab.Visible || ReferenceEquals(tab, preview);
        static RibbonContextualTabPlacement Placement(RibbonTab tab) =>
            tab.IsContextual ? tab.ContextualPlacement : RibbonContextualTabPlacement.Original;
    }
    /// <summary>Gets a snapshot of a presented tab's authored and contributed groups. The tab's Groups collection retains authored ownership.</summary>
    public IReadOnlyList<RibbonGroup> GetPresentedGroups(RibbonTab tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        if (!GetPresentedTabs().Contains(tab)) return [];
        return _merges?.Groups(tab) ?? tab.Groups.ToArray();
    }
    /// <summary>Gets the source owning a transient model, including while it is unmerged, or null for ordinary authored models. Future structural persistence must exclude these models and their QAT references.</summary>
    public static RibbonMergeSource? GetMergeSource(RibbonElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        for (RibbonElement? node = element; node is not null; node = node.Parent as RibbonElement)
            if (node is RibbonMergeSource source) return source;
        if (RibbonQuickAccess.Source(element) is { } borrowed && !ReferenceEquals(borrowed, element))
            return borrowed.IsDisposed ? element.MergeProvenance : GetMergeSource(borrowed);
        return null;
    }
    internal IEnumerable<RibbonElement> RetainedElements => AllElements.Concat(_merges?.RetainedElements ?? []).Concat(CommandCatalog.Structure.Retained).Distinct();
}
