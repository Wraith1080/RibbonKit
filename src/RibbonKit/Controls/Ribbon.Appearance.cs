using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using RibbonKit.Theming;

namespace RibbonKit.Controls;

public partial class Ribbon
{
    /// <summary>Identifies the <see cref="AccentColor"/> dependency property.</summary>
    public static readonly DependencyProperty AccentColorProperty = DependencyProperty.Register(
        nameof(AccentColor), typeof(Color?), typeof(Ribbon),
        new FrameworkPropertyMetadata(null, OnAppearanceChanged),
        value => value is null or Color { A: 255 });

    /// <summary>Gets or sets an opaque accent for the containing RibbonWindow, or the ribbon in other hosts.
    /// Null uses the application or theme accent.</summary>
    public Color? AccentColor
    {
        get => (Color?)GetValue(AccentColorProperty);
        set => SetValue(AccentColorProperty, value);
    }

    /// <summary>Identifies the <see cref="IsTitleBarAccented"/> dependency property.</summary>
    public static readonly DependencyProperty IsTitleBarAccentedProperty = DependencyProperty.Register(
        nameof(IsTitleBarAccented), typeof(bool), typeof(Ribbon), new FrameworkPropertyMetadata(false, OnAppearanceChanged));

    /// <summary>Gets or sets whether to color the containing RibbonWindow caption with the accent.
    /// False follows the application's title bar setting.</summary>
    public bool IsTitleBarAccented
    {
        get => (bool)GetValue(IsTitleBarAccentedProperty);
        set => SetValue(IsTitleBarAccentedProperty, value);
    }

    private static readonly DependencyProperty ScopedPaletteProperty = DependencyProperty.Register(
        "ScopedPalette", typeof(ThemeManager.ScopedPalette), typeof(Ribbon),
        new FrameworkPropertyMetadata(null, OnAppearanceChanged));

    private ResourceDictionary? _appearanceResources;
    private ResourceDictionary? _appearanceOwner;

    private static void OnAppearanceChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var ribbon = (Ribbon)owner;
        if (!ribbon.IsLoaded && !DesignerProperties.GetIsInDesignMode(ribbon)) return;
        ribbon.RefreshAppearance();
        ribbon.UpdateQatButtonContext();
    }

    private void ClearAppearance()
    {
        if (_appearanceResources is null) return;
        _appearanceOwner!.MergedDictionaries.Remove(_appearanceResources);
        _appearanceOwner = _appearanceResources = null;
    }

    private void RefreshAppearance()
    {
        ClearAppearance();
        if (AccentColor is null && !IsTitleBarAccented) return;
        var scope = (ThemeManager.ScopedPalette?)GetValue(ScopedPaletteProperty);
        FrameworkElement owner = this;
        if (DesignerProperties.GetIsInDesignMode(this))
        {
            if (_designPreviewThemeDictionary is not null)
                scope = new ThemeManager.ScopedPalette((RibbonTheme)DesignPreviewTheme, dark: false);
        }
        else if (Window.GetWindow(this) is RibbonWindow window
            && ReferenceEquals(scope, window.TryFindResource(ThemeManager.ScopedPaletteKey)))
        {
            owner = window;
        }

        _appearanceResources = ThemeManager.CreateRibbonOverrides(owner, scope, AccentColor, IsTitleBarAccented);
        _appearanceOwner = owner.Resources;
        _appearanceOwner.MergedDictionaries.Add(_appearanceResources);
    }
}
