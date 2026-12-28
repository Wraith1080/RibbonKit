using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RibbonKit.Controls;

// Internal material and surface selectors for the shared templates.
internal static class UtilityChrome
{
    // Styles supply SystemParameters.HighContrastKey as a dynamic resource so an
    // open window can respond without rebuilding the application's dictionaries.
    public static readonly DependencyProperty HighContrastProperty = DependencyProperty.RegisterAttached(
        "HighContrast", typeof(bool), typeof(UtilityChrome), new FrameworkPropertyMetadata(false));
    public static bool GetHighContrast(DependencyObject target) => (bool)target.GetValue(HighContrastProperty);
    public static void SetHighContrast(DependencyObject target, bool value) => target.SetValue(HighContrastProperty, value);

    // Resolve locally so scoped palettes work without global theme checks.
    public static readonly DependencyProperty UseLunaChromeProperty = DependencyProperty.RegisterAttached(
        "UseLunaChrome", typeof(bool), typeof(UtilityChrome), new FrameworkPropertyMetadata(false));
    public static bool GetUseLunaChrome(DependencyObject target) => (bool)target.GetValue(UseLunaChromeProperty);
    public static void SetUseLunaChrome(DependencyObject target, bool value) => target.SetValue(UseLunaChromeProperty, value);

    // Button presses and thumb drags invert the same inner edge without moving the glyph.
    public static readonly DependencyProperty IsRecessedProperty = DependencyProperty.RegisterAttached(
        "IsRecessed", typeof(bool), typeof(UtilityChrome), new FrameworkPropertyMetadata(false));
    public static bool GetIsRecessed(DependencyObject target) => (bool)target.GetValue(IsRecessedProperty);
    public static void SetIsRecessed(DependencyObject target, bool value) => target.SetValue(IsRecessedProperty, value);

    // Existing item-state triggers opt into a single, full-row highlight.
    public static readonly DependencyProperty SolidHighlightProperty = DependencyProperty.RegisterAttached(
        "SolidHighlight", typeof(bool), typeof(UtilityChrome), new FrameworkPropertyMetadata(false));
    public static readonly PropertyPath SolidHighlightPath = new("(0)", SolidHighlightProperty);
    public static bool GetSolidHighlight(DependencyObject target) => (bool)target.GetValue(SolidHighlightProperty);
    public static void SetSolidHighlight(DependencyObject target, bool value) => target.SetValue(SolidHighlightProperty, value);

    internal const string QatIconGlowKey = "RibbonKit.Effects.Qat.IconGlow";
    public static readonly DependencyProperty QatIconGlowProperty = DependencyProperty.RegisterAttached(
        "QatIconGlow", typeof(bool), typeof(UtilityChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));
    public static bool GetQatIconGlow(DependencyObject target) => (bool)target.GetValue(QatIconGlowProperty);
    public static void SetQatIconGlow(DependencyObject target, bool value) => target.SetValue(QatIconGlowProperty, value);

    // A null brush selects the original image even on a colored surface.
    public static readonly DependencyProperty QatIconSilhouetteBrushProperty = DependencyProperty.RegisterAttached(
        "QatIconSilhouetteBrush", typeof(Brush), typeof(UtilityChrome), new FrameworkPropertyMetadata(Brushes.White));
    public static Brush? GetQatIconSilhouetteBrush(DependencyObject target) => (Brush?)target.GetValue(QatIconSilhouetteBrushProperty);
    public static void SetQatIconSilhouetteBrush(DependencyObject target, Brush? value) => target.SetValue(QatIconSilhouetteBrushProperty, value);

    // Caption continuation follows the realized Backstage surfaces, including scoped palettes
    // and retemplating. These are private template plumbing, not a host-facing API.
    public static readonly DependencyProperty BackstageCaptionSourceProperty = DependencyProperty.RegisterAttached(
        "BackstageCaptionSource", typeof(Backstage), typeof(UtilityChrome), new FrameworkPropertyMetadata(null));
    public static Backstage? GetBackstageCaptionSource(DependencyObject target) => (Backstage?)target.GetValue(BackstageCaptionSourceProperty);
    public static void SetBackstageCaptionSource(DependencyObject target, Backstage? value) => target.SetValue(BackstageCaptionSourceProperty, value);

    public static readonly DependencyProperty BackstageCaptionIconWasVisibleProperty = DependencyProperty.RegisterAttached(
        "BackstageCaptionIconWasVisible", typeof(bool), typeof(UtilityChrome), new FrameworkPropertyMetadata(false));
    public static bool GetBackstageCaptionIconWasVisible(DependencyObject target) => (bool)target.GetValue(BackstageCaptionIconWasVisibleProperty);
    public static void SetBackstageCaptionIconWasVisible(DependencyObject target, bool value) => target.SetValue(BackstageCaptionIconWasVisibleProperty, value);

    public static readonly DependencyProperty BackstageCaptionRailProperty = DependencyProperty.RegisterAttached(
        "BackstageCaptionRail", typeof(Border), typeof(UtilityChrome), new FrameworkPropertyMetadata(null));
    public static Border? GetBackstageCaptionRail(DependencyObject target) => (Border?)target.GetValue(BackstageCaptionRailProperty);
    public static void SetBackstageCaptionRail(DependencyObject target, Border? value) => target.SetValue(BackstageCaptionRailProperty, value);

    public static readonly DependencyProperty BackstageCaptionPageProperty = DependencyProperty.RegisterAttached(
        "BackstageCaptionPage", typeof(Border), typeof(UtilityChrome), new FrameworkPropertyMetadata(null));
    public static Border? GetBackstageCaptionPage(DependencyObject target) => (Border?)target.GetValue(BackstageCaptionPageProperty);
    public static void SetBackstageCaptionPage(DependencyObject target, Border? value) => target.SetValue(BackstageCaptionPageProperty, value);

    public static readonly DependencyProperty QatTitleBarColoredProperty = DependencyProperty.RegisterAttached(
        "QatTitleBarColored", typeof(bool), typeof(UtilityChrome), new FrameworkPropertyMetadata(false, OnQatSurfaceChanged));
    public static bool GetQatTitleBarColored(DependencyObject target) => (bool)target.GetValue(QatTitleBarColoredProperty);
    public static void SetQatTitleBarColored(DependencyObject target, bool value) => target.SetValue(QatTitleBarColoredProperty, value);

    public static readonly DependencyProperty QatTabRowColoredProperty = DependencyProperty.RegisterAttached(
        "QatTabRowColored", typeof(bool), typeof(UtilityChrome), new FrameworkPropertyMetadata(false, OnQatSurfaceChanged));
    public static bool GetQatTabRowColored(DependencyObject target) => (bool)target.GetValue(QatTabRowColoredProperty);
    public static void SetQatTabRowColored(DependencyObject target, bool value) => target.SetValue(QatTabRowColoredProperty, value);

    public static readonly DependencyProperty QatUseBackdropBrushesProperty = DependencyProperty.RegisterAttached(
        "QatUseBackdropBrushes", typeof(bool), typeof(UtilityChrome), new FrameworkPropertyMetadata(false, OnQatSurfaceChanged));
    public static bool GetQatUseBackdropBrushes(DependencyObject target) => (bool)target.GetValue(QatUseBackdropBrushesProperty);
    public static void SetQatUseBackdropBrushes(DependencyObject target, bool value) => target.SetValue(QatUseBackdropBrushesProperty, value);

    private static void OnQatSurfaceChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is Ribbon ribbon) ribbon.UpdateQatButtonContext();
    }

    public static readonly DependencyProperty UseScrollMaterialProperty = DependencyProperty.RegisterAttached(
        "UseScrollMaterial", typeof(bool), typeof(UtilityChrome), new FrameworkPropertyMetadata(false));

    public static bool GetUseScrollMaterial(DependencyObject target) => (bool)target.GetValue(UseScrollMaterialProperty);
    public static void SetUseScrollMaterial(DependencyObject target, bool value) => target.SetValue(UseScrollMaterialProperty, value);

    public static readonly DependencyProperty SurfaceBrushProperty = DependencyProperty.RegisterAttached(
        "SurfaceBrush", typeof(Brush), typeof(UtilityChrome), new FrameworkPropertyMetadata(null));
    public static Brush? GetSurfaceBrush(DependencyObject target) => (Brush?)target.GetValue(SurfaceBrushProperty);
    public static void SetSurfaceBrush(DependencyObject target, Brush? value) => target.SetValue(SurfaceBrushProperty, value);

    public static readonly DependencyProperty WashBrushProperty = DependencyProperty.RegisterAttached(
        "WashBrush", typeof(Brush), typeof(UtilityChrome), new FrameworkPropertyMetadata(null));
    public static Brush? GetWashBrush(DependencyObject target) => (Brush?)target.GetValue(WashBrushProperty);
    public static void SetWashBrush(DependencyObject target, Brush? value) => target.SetValue(WashBrushProperty, value);

    public static readonly DependencyProperty WashOpacityProperty = DependencyProperty.RegisterAttached(
        "WashOpacity", typeof(double), typeof(UtilityChrome), new FrameworkPropertyMetadata(0d));
    public static double GetWashOpacity(DependencyObject target) => (double)target.GetValue(WashOpacityProperty);
    public static void SetWashOpacity(DependencyObject target, double value) => target.SetValue(WashOpacityProperty, value);
}
