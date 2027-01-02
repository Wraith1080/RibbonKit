using System.Drawing.Drawing2D;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// Native TabControl keeps its own hit rectangles, selection and overflow.
// The raised overlap is paint only, in physical coordinates after mirroring.
internal sealed record RibbonContentTabSettings(RibbonFill Idle, RibbonFill Hover, Color Border,
    RibbonFill Cap, Color CapBorder, int CornerRadius, int Lift, int CapHeight)
{
    internal Rectangle HeaderBounds(Rectangle tab, Rectangle page, bool active, int dpi)
    {
        // Adjacent headers share one rule. The selected header is painted last
        // and extends through the page's one-pixel top border.
        int lift = active ? RibbonLayoutEngine.Scale(Lift, dpi) : 0;
        return Rectangle.FromLTRB(Math.Max(page.Left, tab.Left - lift), Math.Max(0, tab.Top - lift),
            Math.Min(page.Right, tab.Right + (active ? lift : 1)), page.Top + (active ? 1 : 0));
    }

    internal void Draw(RibbonRenderer owner, RibbonPaintContext c, RibbonFill fill, bool active)
    {
        int radius = RibbonLayoutEngine.Scale(CornerRadius, c.DeviceDpi);
        if (!active)
        {
            RibbonHeaderBodyRenderer.DrawOpenBottomTab(owner, c, radius, fill, Border, 1);
            return;
        }

        var cap = c.Bounds with { Height = Math.Min(c.Bounds.Height - 1, RibbonLayoutEngine.Scale(CapHeight, c.DeviceDpi)) };
        var state = c.Graphics.Save();
        try
        {
            c.Graphics.ExcludeClip(cap);
            RibbonHeaderBodyRenderer.DrawOpenBottomTab(owner, c, radius, fill, Border, 1);
        }
        finally { c.Graphics.Restore(state); }
        state = c.Graphics.Save();
        try
        {
            c.Graphics.SetClip(cap, CombineMode.Intersect);
            owner.PaintRounded(c with { IsBottomEdgeConnected = true }, radius, Cap, CapBorder, fillBounds: cap);
        }
        finally { c.Graphics.Restore(state); }
    }
}
