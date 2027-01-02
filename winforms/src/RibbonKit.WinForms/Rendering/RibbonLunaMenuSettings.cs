using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// File surfaces share band lighting. Only the two-pane menu draws the host identity.
internal sealed record RibbonLunaMenuSettings(RibbonFill Hover, RibbonFill Pressed, Color DisabledInk, Color TitleShadow, RibbonFill Edge, RibbonFill Rule)
{
    internal void DrawBands(RibbonRenderer owner, RibbonPaintContext c, Rectangle frame, int radius)
    {
        var bounds = Rectangle.Inflate(c.Bounds, -1, -1);
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        var settings = c.Theme.ApplicationMenuAppearance;
        var top = bounds with { Height = Math.Clamp(frame.Top - bounds.Top, 0, bounds.Height) };
        var bottom = Rectangle.FromLTRB(bounds.Left, Math.Max(frame.Bottom, bounds.Top), bounds.Right, bounds.Bottom);
        if (settings?.TopBandBackground is { } banner && top.Height > 0)
        {
            DrawBanner(owner, c, top, banner, Edge);
        }
        if (settings?.FooterSurfaceBackground is { } footer && bottom.Height > 0)
        {
            int curve = Math.Min(Math.Max(0, radius - 1), RibbonLayoutEngine.Scale(6, c.DeviceDpi));
            owner.PaintRounded(c with { Bounds = bottom, IsTopEdgeConnected = true }, curve, footer, Color.Transparent, 0);
            Shade(c, bottom, curve, Edge);
        }
    }

    internal void DrawBanner(RibbonRenderer owner, RibbonPaintContext c, Rectangle top, RibbonFill banner, RibbonFill edge)
    {
        owner.PaintRounded(c with { Bounds = top }, 0, banner, Color.Transparent, 0);
        int line = Math.Min(top.Height, RibbonLayoutEngine.Scale(1, c.DeviceDpi));
        owner.PaintRounded(c with { Bounds = top with { Y = top.Bottom - line, Height = line } }, 0, Rule, Color.Transparent, 0);
        Shade(c, top, 0, edge);
    }

    private static void Shade(RibbonPaintContext c, Rectangle band, int radius, RibbonFill edge)
    {
        int fade = RibbonLayoutEngine.Scale(12, c.DeviceDpi);
        int width = Math.Min(fade, band.Width / 2);
        radius = Math.Min(radius, Math.Min(band.Width, band.Height) / 2);
        using var brush = new SolidBrush(edge.Start);
        for (int x = 0; x < width; x++)
        {
            brush.Color = RibbonFillColors.At(edge, x / (double)fade);
            int height = band.Height;
            while (x < radius && height > 0 && RoundedPainter.Coverage(x, height - 1, band.Width, band.Height, radius) < 1) height--;
            c.Graphics.FillRectangle(brush, band.Left + x, band.Top, 1, height);
            c.Graphics.FillRectangle(brush, band.Right - x - 1, band.Top, 1, height);
        }
    }

    internal void DrawIdentity(RibbonRenderer owner, RibbonPaintContext c, string title, Icon? icon, Rectangle orb)
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, c.DeviceDpi);
        var band = c.Bounds;
        // Work-area clamping can move the Orb away from the leading corner.
        // Use the larger clear span on the actual popup, including in RTL.
        if (band.IntersectsWith(orb))
            band = orb.Left - band.Left > band.Right - orb.Right
                ? Rectangle.FromLTRB(band.Left, band.Top, orb.Left, band.Bottom)
                : Rectangle.FromLTRB(orb.Right, band.Top, band.Right, band.Bottom);
        if (band.Width <= S(14) || band.Height <= S(4)) return;
        c = c with { Bounds = band };
        int start = band.Left + S(6), end = band.Right - S(8);
        int side = Math.Min(S(40), band.Height - S(4));
        if (icon is not null && side > S(6) && end - start >= side + S(20))
        {
            var badge = c.Directional(new(start, band.Top + (band.Height - side) / 2, side, side));
            var ink = c.Theme.ApplicationMenuAppearance?.OuterBorderColor ?? c.Theme.PopupBorder;
            owner.PaintRounded(c with { Bounds = badge }, S(3), new(ink), Color.White, S(2));
            c.Graphics.DrawIcon(icon, Rectangle.Inflate(badge, -S(2), -S(2)));
            start += side + S(8);
        }
        var text = c.Directional(Rectangle.FromLTRB(start, band.Top, end, band.Bottom - S(2)));
        using var font = new Font(c.Font.FontFamily, Math.Max(S(16), c.Font.SizeInPoints * c.DeviceDpi / 72f), FontStyle.Bold, GraphicsUnit.Pixel);
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix
            | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        owner.DrawText(c with { Bounds = text with { Y = text.Y + S(1) }, Font = font }, title, TitleShadow, flags);
        owner.DrawText(c with { Bounds = text, Font = font }, title, Color.White, flags);
    }
}
