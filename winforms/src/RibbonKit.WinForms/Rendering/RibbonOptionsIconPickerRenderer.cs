using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

internal static class RibbonOptionsIconPickerRenderer
{
    internal static void Draw(RoundedPainter painter, RibbonPaintContext c, IRibbonIcon? icon, bool selected, int fallbackRadius)
    {
        var metrics = new RibbonOptionsIconPickerMetrics(c.Theme, c.DeviceDpi, c.Density);
        RibbonOptionsBackground.PaintList(painter, c);
        bool solid = c.Theme.SolidItemHighlight && c.Theme.OptionsAppearance?.IconPickerSelectedBackground is null && (selected || c.Hot);
        var ink = solid ? RibbonForm.Contrast(c.Theme.Accent) : c.Theme.Foreground;
        if (solid)
            painter.Draw(c.Graphics, metrics.SelectionBounds(c.Bounds), 0, new(c.Theme.Accent), Color.Transparent, 0);
        else if (selected)
        {
            var paint = metrics.SelectionBounds(c.Bounds);
            painter.Draw(c.Graphics, paint, metrics.Radius(fallbackRadius), c.Theme.OptionsAppearance?.IconPickerSelectedBackground ?? c.Theme.Checked, metrics.Border, metrics.BorderWidth(paint));
        }
        if (icon is not null)
        {
            var bounds = metrics.IconBounds(c.Bounds);
            if (!bounds.IsEmpty) icon.Draw(c.Graphics, bounds, new(c.DeviceDpi, ink, true));
        }
        else
        {
            var bounds = metrics.TextBounds(c.Bounds);
            if (bounds.Width > 0 && bounds.Height > 0) TextRenderer.DrawText(c.Graphics, RibbonLocalization.GetString("None"), c.Font, bounds, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
