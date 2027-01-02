namespace RibbonKit.WinForms.Layout;

// Client coordinates. A colored caption stays rectangular above the rounded
// opening. The same silhouette clips native children and the form underpaint.
internal readonly record struct RibbonFrameOpening(Rectangle Bounds, int SquareHeader, int Radius)
{
    internal bool SquareTop { get; init; }
    internal static RibbonFrameOpening Rounded(Rectangle content, int header, int dpi)
    {
        header = Math.Min(header, content.Height);
        int limit = Math.Min(content.Width, content.Height - header) / 2;
        return new(content, header, Math.Min(RibbonLayoutEngine.Scale(3, dpi), limit));
    }

    internal Region CreateRegion()
    {
        if (Radius <= 0) return new(Bounds);
        var region = RoundedPainter.CreateWindowRegion(new(Bounds.Width, Bounds.Height - SquareHeader), Radius);
        region.Translate(Bounds.Left, Bounds.Top + SquareHeader);
        if (SquareTop || SquareHeader > 0) region.Union(Bounds with { Height = SquareHeader + (SquareTop ? Radius : 0) });
        return region;
    }

    internal bool TouchesCorner(Rectangle child)
    {
        if (Radius == 0 || child.Left >= Bounds.Left + Radius && child.Right <= Bounds.Right - Radius) return false;
        int top = Bounds.Top + SquareHeader;
        return child.Bottom > top && (!SquareTop && child.Top < top + Radius || child.Bottom > Bounds.Bottom - Radius);
    }
}
