using System.Collections.ObjectModel;
using System.Windows;

namespace RibbonKit.Controls;

public partial class Ribbon
{
    private static readonly DependencyPropertyKey PresentedTabsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(PresentedTabs), typeof(ReadOnlyObservableCollection<RibbonTab>), typeof(Ribbon),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the read-only <see cref="PresentedTabs"/> dependency property.</summary>
    public static readonly DependencyProperty PresentedTabsProperty = PresentedTabsPropertyKey.DependencyProperty;

    /// <summary>Gets the tabs in tab-strip order, including any hidden tabs. Use this as the item
    /// source for a custom tab-strip template. <see cref="SelectedIndex"/> indexes <see cref="Tabs"/>.</summary>
    public ReadOnlyObservableCollection<RibbonTab> PresentedTabs =>
        (ReadOnlyObservableCollection<RibbonTab>)GetValue(PresentedTabsProperty);

    private readonly ObservableCollection<RibbonTab> _presentedTabs = new();
    private readonly HashSet<RibbonTab> _observedTabPresentation = new();
    private bool _refreshingTabPresentation;
    private bool _tabPresentationDirty;

    private void ObserveTabPresentation()
    {
        foreach (var tab in _observedTabPresentation.Where(tab => !Tabs.Contains(tab)).ToArray())
        {
            tab.PresentationOrderChanged -= OnTabPresentationOrderChanged;
            tab.IsVisibleChanged -= OnTabIsVisibleChanged;
            _observedTabPresentation.Remove(tab);
        }

        foreach (var tab in Tabs)
        {
            if (!_observedTabPresentation.Add(tab)) continue;
            tab.PresentationOrderChanged += OnTabPresentationOrderChanged;
            tab.IsVisibleChanged += OnTabIsVisibleChanged;
        }
    }

    private void OnTabPresentationOrderChanged(object? sender, EventArgs e) => RefreshTabPresentation();

    private void RefreshTabPresentation()
    {
        _tabPresentationDirty = true;
        if (_refreshingTabPresentation) return;

        _refreshingTabPresentation = true;
        try
        {
            do
            {
                _tabPresentationDirty = false;
                var ordered = OrderTabsForPresentation();
                for (int index = _presentedTabs.Count - 1; index >= 0; index--)
                    if (!ordered.Contains(_presentedTabs[index])) _presentedTabs.RemoveAt(index);

                // In-place moves let the tab host keep selection by item and avoid resetting the strip.
                for (int index = 0; index < ordered.Length; index++)
                {
                    int current = _presentedTabs.IndexOf(ordered[index]);
                    if (current < 0) _presentedTabs.Insert(index, ordered[index]);
                    else if (current != index) _presentedTabs.Move(current, index);
                }
            }
            while (_tabPresentationDirty);
        }
        finally { _refreshingTabPresentation = false; }
    }

    private RibbonTab[] OrderTabsForPresentation()
    {
        var tabs = Tabs.ToArray();
        var visible = tabs.Where(tab => tab.Visibility == Visibility.Visible).ToArray();
        var positioned = visible.Where(tab => Placement(tab) != RibbonContextualTabPlacement.Original).ToArray();
        if (positioned.Length == 0) return tabs;

        var first = positioned.Where(tab => Placement(tab) == RibbonContextualTabPlacement.First).ToArray();
        var last = positioned.Where(tab => Placement(tab) == RibbonContextualTabPlacement.Last);
        var middle = visible.Where(tab => Placement(tab) == RibbonContextualTabPlacement.Original).ToList();
        int next = 0;
        foreach (var tab in positioned.Where(tab => Placement(tab) == RibbonContextualTabPlacement.Custom)
                     .OrderBy(tab => tab.ContextualIndex))
        {
            int index = Math.Clamp(tab.ContextualIndex - first.Length, next, middle.Count);
            middle.Insert(index, tab);
            next = index + 1;
        }

        // Hidden tabs keep their underlying slots. Only visible tabs participate in placement.
        var ordered = first.Concat(middle).Concat(last).ToArray();
        int visibleIndex = 0;
        for (int index = 0; index < tabs.Length; index++)
            if (tabs[index].Visibility == Visibility.Visible) tabs[index] = ordered[visibleIndex++];
        return tabs;

        static RibbonContextualTabPlacement Placement(RibbonTab tab) => tab.IsContextual
            ? tab.ContextualPlacement : RibbonContextualTabPlacement.Original;
    }
}
