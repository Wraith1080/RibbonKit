using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;
using RibbonKit.Animation;

namespace RibbonKit.Controls;

public partial class RibbonTabControl
{
    private Decorator? _dockedBody;
    private AdornerDecorator? _minimizedBodyHost;
    private Popup? _minimizedBodyPopup;
    private PopupDismissHelper? _minimizedBodyDismiss;
    private int _minimizedBodyMotionVersion;

    internal bool IsMinimizedBodyOpen => _minimizedBodyPopup is { IsOpen: true };

    private void AttachMinimizedBodyParts()
    {
        _dockedBody = GetTemplateChild("PART_DockedBody") as Decorator;
        _minimizedBodyHost = GetTemplateChild("PART_MinimizedBodyHost") as AdornerDecorator;
        _minimizedBodyPopup = GetTemplateChild("PART_MinimizedBodyPopup") as Popup;
        if (_minimizedBodyPopup is not null) _minimizedBodyPopup.Closed += OnMinimizedBodyClosed;
        _minimizedBodyHost?.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnMinimizedBodyClick));
    }

    private void DetachMinimizedBodyParts()
    {
        CloseMinimizedBody();
        if (_minimizedBodyPopup is not null) _minimizedBodyPopup.Closed -= OnMinimizedBodyClosed;
        _minimizedBodyHost?.RemoveHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnMinimizedBodyClick));
    }

    internal bool OpenMinimizedBody(RibbonTab tab, bool focusBody)
    {
        if (_minimizedBodyPopup is not { } popup || _minimizedBodyHost is not { } host) return false;
        if (_minimizedBodyDismiss is null)
        {
            bool resume = popup.IsOpen && host.Child is FrameworkElement;
            if (!resume)
            {
                CloseMinimizedBody();
                if (_dockedBody?.Child is not FrameworkElement docked) return false;

                // Move the existing presenter and scroller together so the docked row never
                // measures the popup. Animate the body inside the popup's fixed child bounds.
                RibbonMotion.Rest(docked);
                _dockedBody.Child = null;
                host.Child = docked;
                docked.Visibility = Visibility.Visible;
            }

            if (host.Child is not FrameworkElement body) return false;
            popup.SetCurrentValue(IsHitTestVisibleProperty, true);
            host.SetCurrentValue(IsHitTestVisibleProperty, true);
            _minimizedBodyDismiss = new PopupDismissHelper(tab, () => popup, DismissMinimizedBody,
                () => tab.Focus(), dismissOnFocusOutside: true, closeImmediately: CloseMinimizedBody);
            int version = ++_minimizedBodyMotionVersion;
            RibbonMotion.PlayMinimizedBodyTransition(body, opening: true, resume, () =>
            {
                if (version == _minimizedBodyMotionVersion) RibbonMotion.Rest(body);
            });

            // Keep the ribbon as the placement target, but anchor to its tab row.
            // The lower QAT and messages stay in layout underneath the popup.
            if (_tabHeaderHost is { } header && popup.PlacementTarget is Ribbon ribbon)
            {
                var bounds = header.TransformToAncestor(ribbon).TransformBounds(new Rect(header.RenderSize));
                popup.SetCurrentValue(Popup.PlacementRectangleProperty, bounds);
            }
            popup.SetCurrentValue(Popup.IsOpenProperty, true);
            _minimizedBodyDismiss?.OnOpened();
        }

        if (focusBody && _minimizedBodyDismiss is { } session)
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                if (popup.IsOpen && ReferenceEquals(_minimizedBodyDismiss, session))
                    host.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            }));
        return true;
    }

    internal void CloseMinimizedBody()
    {
        if (_minimizedBodyHost is not { Child: FrameworkElement body } host) return;
        ++_minimizedBodyMotionVersion;
        EndMinimizedBodyInput(host);
        body.Visibility = Visibility.Collapsed;
        RibbonMotion.Rest(body);
        host.Child = null;
        _minimizedBodyPopup?.SetCurrentValue(Popup.IsOpenProperty, false);
        if (_dockedBody is { } dock) dock.Child = body;
    }

    internal void DismissMinimizedBody()
    {
        if (_minimizedBodyDismiss is null || _minimizedBodyHost is not { Child: FrameworkElement body } host) return;
        int version = ++_minimizedBodyMotionVersion;
        EndMinimizedBodyInput(host);
        _minimizedBodyPopup?.SetCurrentValue(IsHitTestVisibleProperty, false);
        host.SetCurrentValue(IsHitTestVisibleProperty, false);
        RibbonMotion.PlayMinimizedBodyTransition(body, opening: false, resume: true, () =>
        {
            if (version == _minimizedBodyMotionVersion) CloseMinimizedBody();
        });
    }

    private void EndMinimizedBodyInput(AdornerDecorator host)
    {
        if (_minimizedBodyDismiss is not { } dismiss) return;
        _minimizedBodyDismiss = null;
        dismiss.Dispose();
        PopupDismissHelper.DismissOpenPopupsWithin(host);
    }

    private void OnMinimizedBodyClosed(object? sender, EventArgs e)
    {
        if (_minimizedBodyPopup is { IsOpen: false }) CloseMinimizedBody();
    }

    private void OnMinimizedBodyClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is RepeatButton || RibbonGroup.KeepsFlyoutOpen(e.OriginalSource)
            || _minimizedBodyDismiss is not { } session) return;

        // Finish the command before returning its controls to the docked host.
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            if (!ReferenceEquals(_minimizedBodyDismiss, session)) return;
            bool restoreFocus = _minimizedBodyHost?.IsKeyboardFocusWithin == true;
            DismissMinimizedBody();
            if (restoreFocus && SelectedItem is RibbonTab { IsVisible: true } tab) tab.Focus();
        }));
    }
}
