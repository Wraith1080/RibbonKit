using System.Drawing.Drawing2D;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// Sample the ramp at a fixed depth inside the state border. Clipped split
// halves share their outer contour but each has its own lighting origin.
internal sealed record RibbonCommandBevel(int SideWidth, int Depth, RibbonFill SideShade,
    RibbonFill FlyoutHover, RibbonFill FlyoutPressed)
{
    internal void Paint(RibbonRenderer owner, RibbonPaintContext c, RibbonCommandAppearanceMetrics metrics, RibbonFill fill)
    {
        var face = metrics.StateBounds(c.Bounds);
        if (face.Width <= 0 || face.Height <= 0) return;
        var part = c.IsSplitCommandState ? c.BackgroundBounds : face;
        int stroke = metrics.BorderWidth;
        var inner = Rectangle.Inflate(face, -stroke, -stroke);
        var area = Rectangle.Intersect(inner, part);
        bool down = c.Pressed || c.StatePressed;
        bool raised = !down && !c.StateChecked && (c.Hot || c.StateHot);
        if (c.IsGroupFlyout && (down || raised)) fill = down ? FlyoutPressed : FlyoutHover;
        int depth = Math.Min(area.Height, RibbonLayoutEngine.Scale(Depth, c.DeviceDpi));
        var ramp = new Rectangle(area.Left, raised ? area.Bottom - depth : area.Top, area.Width, depth);
        owner.PaintStateChrome(c with { Bounds = face }, metrics.Radius, fill, metrics.Border, stroke, c.Theme.CommandAppearance?.StateChrome, ramp);
        if (!raised || area.Width <= 0 || area.Height <= 0) return;

        int width = Math.Min(area.Width, RibbonLayoutEngine.Scale(SideWidth, c.DeviceDpi));
        var side = new Rectangle(area.Right - width, area.Top, width, area.Height);
        var saved = c.Graphics.Save();
        try
        {
            c.Graphics.SetClip(side, CombineMode.Intersect);
            c.Graphics.CompositingMode = CompositingMode.SourceOver;
            owner.PaintRounded(c with { Bounds = inner }, Math.Max(0, metrics.Radius - stroke), SideShade,
                Color.Transparent, 0, fillBounds: side);
        }
        finally { c.Graphics.Restore(saved); }
    }
}
