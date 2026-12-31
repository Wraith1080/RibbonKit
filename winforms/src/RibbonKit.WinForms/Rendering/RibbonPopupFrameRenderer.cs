using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// Neutral/Office popup frames share structure and differ through actual renderer
// radius/measurement hooks. Native windows, caches and content keep their owners.
internal static class RibbonPopupFrameRenderer
{
    internal static void DrawFrame(RibbonRenderer owner, RibbonPaintContext context)
    {
        bool squareTop = context.IsApplicationMenu && context.Theme.LunaMenu is not null;
        owner.PaintRounded(squareTop ? context with { IsTopEdgeConnected = true } : context, owner.PopupRadius(context.Theme, context.DeviceDpi, context.IsApplicationMenu),
            context.IsScreenTip ? context.Theme.TipAppearance?.ScreenTipBackground ?? context.Theme.PopupFill
                : squareTop ? context.Theme.ApplicationMenuAppearance?.SurroundBackground ?? context.Theme.PopupFill : context.Theme.PopupFill,
            context.IsApplicationMenu && context.Theme.ApplicationMenuAppearance is { OuterBorderColor.IsEmpty: false } a ? a.OuterBorderColor
                : context.IsScreenTip && context.Theme.TipAppearance is { ScreenTipBorderColor.IsEmpty: false } tip ? tip.ScreenTipBorderColor : context.Theme.PopupBorder,
            RibbonPopupFrameMetrics.PaintedBorder(owner, context.Theme, context.DeviceDpi));
    }
    internal static void DrawShadow(RibbonRenderer owner, RibbonPaintContext context)
    {
        var metrics = new RibbonPopupFrameMetrics(context.Theme, context.DeviceDpi, RibbonPresentationResolver.PopupFrame);
        var bounds = context.Bounds; bounds.Offset(metrics.HorizontalOffset, metrics.VerticalOffset);
        owner.PaintPopupShadow(context, bounds, owner.PopupRadius(context.Theme, context.DeviceDpi, context.IsApplicationMenu), metrics.Blur, metrics.Falloff);
    }
}

public partial class RibbonRenderer
{
    private RibbonTheme? _menuRadiusSource, _menuRadiusTheme;
    internal int PopupRadius(RibbonTheme theme, int dpi, bool applicationMenu)
    {
        // Pass the root menu's radius through the renderer's normal measurement
        // hook. Nested menus and the ribbon keep the original square preset.
        if (!applicationMenu || theme.LunaMenu is null) return GetPopupCornerRadius(theme, dpi);
        if (!ReferenceEquals(theme, _menuRadiusSource))
        {
            _menuRadiusSource = theme;
            _menuRadiusTheme = theme with { PopupCornerRadius = 8 };
        }
        return GetPopupCornerRadius(_menuRadiusTheme!, dpi);
    }
    internal void PaintPopupShadow(RibbonPaintContext context, Rectangle bounds, int radius, int blur, double falloff) =>
        _shadow.Draw(context.Graphics, bounds, radius, blur, context.Theme.PopupShadowColor,
            squareTop: context.IsApplicationMenu && context.Theme.LunaMenu is not null, falloff: falloff);
}
