using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using RibbonKit.Animation;

namespace RibbonKit.Controls;

/// <summary>Specifies how the newly selected tab's ribbon commands appear.</summary>
public enum RibbonTabContentAnimation
{
    /// <summary>Slides the commands down into place. This is the default.</summary>
    SlideDown,

    /// <summary>Fades commands from 75% (Subtle) or 60% (Expressive) of their resting opacity.</summary>
    Fade,
}

public partial class Ribbon
{
    /// <summary>Identifies the <see cref="TabContentAnimation"/> dependency property.</summary>
    public static readonly DependencyProperty TabContentAnimationProperty = DependencyProperty.Register(
        nameof(TabContentAnimation), typeof(RibbonTabContentAnimation), typeof(Ribbon),
        new FrameworkPropertyMetadata(RibbonTabContentAnimation.SlideDown,
            (owner, _) => ((Ribbon)owner).OnTabContentAnimationChanged()),
        value => value is RibbonTabContentAnimation.SlideDown or RibbonTabContentAnimation.Fade);

    /// <summary>Gets or sets the tab-body transition in Classic and Simplified layouts.
    /// Both choices honor the tab-switch animation level and system reduced-motion policy.</summary>
    public RibbonTabContentAnimation TabContentAnimation
    {
        get => (RibbonTabContentAnimation)GetValue(TabContentAnimationProperty);
        set => SetValue(TabContentAnimationProperty, value);
    }

    private RibbonLayoutTransition? _layoutMotion;
    private RibbonLayoutHold? _layoutHold;
    private RibbonDensityTransition? _tabContentMotion;
    private FrameworkElement? _classicTabSlideTarget;
    internal bool IsLayoutMotionChanging { get; private set; }

    private void OnTabContentAnimationChanged()
    {
        CancelTabContentMotion();
        if (_classicTabSlideTarget is { RenderTransform: TranslateTransform { HasAnimatedProperties: true } } target)
            RibbonMotion.PlaySlideIn(target, RibbonAnimationAction.TabSwitch, RibbonSlideFrom.None);
        _classicTabSlideTarget = null;
    }

    private void CancelTabContentMotion()
    {
        _tabContentMotion?.Dispose();
        _tabContentMotion = null;
    }

    private void RequestLayoutMotion(RibbonAnimationAction action, RibbonLayoutTransitionState? previous = null)
    {
        var reason = action == RibbonAnimationAction.LayoutModeChange ? RibbonLayoutTransitionReason.LayoutMode
            : action == RibbonAnimationAction.DensityChange ? RibbonLayoutTransitionReason.Density
            : previous?.QuickAccessPosition != QuickAccessPosition ? RibbonLayoutTransitionReason.QuickAccessPlacement
            : RibbonLayoutTransitionReason.QuickAccessVisibility;
        if (_changingSimplifiedCapability) reason |= RibbonLayoutTransitionReason.Capability;
        (_layoutCoordinator ??= new LayoutTransitionCoordinator(this)).Request(previous ?? LayoutState(), reason);
    }

    private bool HasLayoutMotionPopup() => IsBackstageOpen || IsApplicationMenuOpen
        || ContextMenu?.IsOpen == true || PopupDismissHelper.HasOpenPopupWithin(this)
        || _qatBelowHost?.ContextMenu?.IsOpen == true
        || _titleBarQatHost?.ContextMenu?.IsOpen == true
        || _titleBarQatHost is { } title && PopupDismissHelper.HasOpenPopupWithin(title);

    private void OnLayoutMotionInput(object sender, InputEventArgs e) => CancelDensityTransition();

    private void AttachLayoutMotionInput()
    {
        DetachLayoutMotionInput();
        AddHandler(Mouse.PreviewMouseDownEvent, new MouseButtonEventHandler(OnLayoutMotionInput), true);
        AddHandler(Mouse.PreviewMouseWheelEvent, new MouseWheelEventHandler(OnLayoutMotionInput), true);
        AddHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler(OnLayoutMotionInput), true);
    }

    private void DetachLayoutMotionInput()
    {
        RemoveHandler(Mouse.PreviewMouseDownEvent, new MouseButtonEventHandler(OnLayoutMotionInput));
        RemoveHandler(Mouse.PreviewMouseWheelEvent, new MouseWheelEventHandler(OnLayoutMotionInput));
        RemoveHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler(OnLayoutMotionInput));
    }
}
