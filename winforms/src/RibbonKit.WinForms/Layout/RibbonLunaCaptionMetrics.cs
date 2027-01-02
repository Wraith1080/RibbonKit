namespace RibbonKit.WinForms.Layout;

// The outer band includes the restored top rail. The child ribbon's origin
// moves inward, but its title, toolbar and button faces stay put on screen.
internal readonly record struct RibbonLunaCaptionMetrics(int Dpi, bool Touch, int Inset)
{
    private int S(int value) => RibbonLayoutEngine.Scale(value, Dpi);
    internal int Height => (Touch ? S(48) : S(5) * 2 + S(26)) - Inset;
    internal int TargetWidth(bool close) => Touch
        ? S(44) + (close ? S(4) - Inset : 0)
        : S(26) + S(1) + (close ? S(5) - Inset : S(1));

    internal Rectangle Face(Rectangle bounds, bool close, bool rtl)
    {
        int size = Math.Min(S(26), Math.Min(bounds.Width, bounds.Height));
        if (size <= 0) return Rectangle.Empty;
        int gap = close ? Math.Min(S(5) - Inset, bounds.Width - size) : (bounds.Width - size) / 2;
        int top = Math.Clamp((bounds.Height + Inset - size) / 2 - Inset, 0, bounds.Height - size);
        return new(rtl ? bounds.Left + gap : bounds.Right - gap - size, bounds.Top + top, size, size);
    }
}
