namespace RibbonKit.WinForms;

public partial class RibbonRenderer
{
    private void DrawHeaderUtilityState(RibbonPaintContext c)
    {
        if (!c.Hot && !c.Pressed) return;
        var a = c.Theme.HeaderAppearance;
        if (c.Theme.CommandAppearance?.Bevel is not null && a?.UtilityStateChrome is null &&
            a?.UtilityHoverBackground is null && a?.UtilityPressedBackground is null)
        {
            PaintCommandState(c, c.Pressed ? c.Theme.Pressed : c.Theme.Hover, Color.Transparent);
            return;
        }
        var fill = (c.Pressed ? a?.UtilityPressedBackground : a?.UtilityHoverBackground)
            ?? QuickAccessFill(c, c.Pressed ? c.Theme.Pressed : c.Theme.Hover, menu: false, useOverrides: false);
        DrawChrome(c with { IsHeaderUtilityState = true }, fill, Color.Transparent);
    }
    private bool TryPaintHeaderUtility(RibbonPaintContext c, RibbonFill fill, Color border, int radius)
    {
        if (!c.IsHeaderUtilityState || c.Theme.HeaderAppearance?.UtilityStateChrome is not { HasOverrides: true } chrome) return false;
        border = chrome.Border(c, border);
        PaintStateChrome(c with { Bounds = Rectangle.Inflate(c.Bounds, -1, -1) }, radius, fill, border, border.A == 0 ? 0 : 1, chrome);
        return true;
    }
}
