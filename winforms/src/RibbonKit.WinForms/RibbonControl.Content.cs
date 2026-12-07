using System.Runtime.CompilerServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

public partial class RibbonControl
{
    private bool _popupContentInitialized, _initializingPopupContent;
    private readonly ConditionalWeakTable<Control, ContentAppearanceState> _contentAppearance = new();
    private bool _refreshingContentAppearance, _contentAppearancePending;
    internal event Action? RefreshOptionsAppearance;

    private sealed class ContentAppearanceState
    {
        internal RibbonContentAppearance? Current;
        internal bool Calling;
        internal (int Revision, System.Globalization.CultureInfo Culture, bool Rtl, RibbonContentSurface Surface)? Localization;
        internal bool NotifyingLocalization;
    }
    private void InitializePopupContent()
    {
        if (_disposing || IsDisposed || IsInDesignMode || _updateDepth > 0 || _initializingPopupContent) return;
        _popupContentInitialized = true; _initializingPopupContent = true;
        try
        {
            foreach (var item in AllElements.OfType<RibbonDropDownItem>().Distinct().ToArray())
                if (!item.IsDisposed && ReferenceEquals(item.Ribbon, this)) item.EnsureContent();
        }
        finally { _initializingPopupContent = false; }
    }

    private void RefreshHostedContentAppearance()
    {
        if (_disposing || IsDisposed || _updateDepth != 0 || IsInDesignMode ||
            (!_popupContentInitialized && !_backstageContentInitialized && RefreshOptionsAppearance is null)) return;
        if (_refreshingContentAppearance) { _contentAppearancePending = true; return; }
        _refreshingContentAppearance = true;
        try
        {
            do
            {
                _contentAppearancePending = false;
                if (_popupContentInitialized || _backstageContentInitialized) RefreshRibbonContentAppearance();
                if (_disposing || IsDisposed) return;
                if (!_contentAppearancePending) RefreshOptionsAppearance?.Invoke();
            }
            while (_contentAppearancePending && !_disposing && !IsDisposed && _updateDepth == 0);
        }
        finally { _refreshingContentAppearance = false; }
    }

    private void RefreshRibbonContentAppearance()
    {
        var mounted = new HashSet<Control>();
        foreach (var surface in _popups.Surfaces.ToArray())
            if (!surface.IsDisposed && surface.NotifyHostedContentAppearance() is { } body) mounted.Add(body);
        if (_disposing || IsDisposed) return;

        foreach (var item in RetainedElements.ToArray())
        {
            if (_contentAppearancePending) break;
            if (item.IsDisposed || !ReferenceEquals(item.Ribbon, this)) continue;
            if (item is RibbonBackstagePageItem { Content: { } page })
                NotifyContentAppearance(page, RibbonContentSurface.BackstagePage);
            else if (item is RibbonDropDownItem { Content: not null } menu && !mounted.Contains(menu.Content!))
            {
                bool isDefaultPane = ReferenceEquals(menu, ApplicationMenu.DefaultPane);
                if (isDefaultPane || FileMenuMode == RibbonFileMenuMode.CommandMenu && ReferenceEquals(menu.Parent, FileMenu))
                    NotifyContentAppearance(menu.Content!, RibbonContentSurface.ApplicationMenuPane, isDefaultPane);
                else NotifyContentAppearance(menu.Content!, RibbonContentSurface.Popup);
            }
        }
        if (!_contentAppearancePending) _galleryStrips.NotifyAppearance();
    }

    internal void ForgetContentAppearance(Control control) => _contentAppearance.Remove(control);

    internal void NotifyContentAppearance(Control control, RibbonContentSurface surface, bool isDefaultPane = false)
    {
        if (control.IsDisposed || control.Disposing ||
            _disposing || IsDisposed || _updateDepth != 0 || IsInDesignMode) return;
        if (control is IRibbonLocalizationAware localized)
        {
            var localization = (Revision: RibbonLocalization.Revision, Culture: System.Globalization.CultureInfo.CurrentUICulture, Rtl: IsRtl, Surface: surface);
            var localizedState = _contentAppearance.GetValue(control, _ => new());
            if (!localizedState.NotifyingLocalization && localizedState.Localization != localization)
            {
                localizedState.NotifyingLocalization = true;
                try
                {
                    localized.OnRibbonLocalizationChanged(new(localization.Culture, localization.Rtl, surface));
                    localizedState.Localization = localization;
                }
                finally { localizedState.NotifyingLocalization = false; }
            }
        }
        if (control is not IRibbonAppearanceAware aware || control.IsDisposed || control.Disposing) return;
        var theme = Theme;
        var background = surface switch
        {
            RibbonContentSurface.BackstagePage => new RibbonFill(theme.BackstagePageColor),
            RibbonContentSurface.InlineGallery => new RibbonFill(theme.Surface),
            RibbonContentSurface.ApplicationMenuPane => new RibbonApplicationMenuSurfaceMetrics(theme, DeviceDpi, RibbonPresentationResolver.ApplicationMenuSurface).Pane(isDefaultPane),
            RibbonContentSurface.OptionsPage or RibbonContentSurface.OptionsDialog => theme.OptionsAppearance?.BackgroundFill ?? new(RibbonOptionsRenderer.Background(theme)),
            _ => theme.PopupFill
        };
        var state = _contentAppearance.GetValue(control, _ => new());
        if (state.Calling || state.Current is { } current && ReferenceEquals(current.Theme, theme) &&
            current.Surface == surface && current.Background == background) return;
        var appearance = new RibbonContentAppearance(theme, surface, background);
        state.Calling = true;
        try
        {
            aware.OnRibbonAppearanceChanged(appearance);
            state.Current = appearance;
        }
        finally { state.Calling = false; }
        if (!ReferenceEquals(theme, Theme)) RefreshHostedContentAppearance();
    }
}
