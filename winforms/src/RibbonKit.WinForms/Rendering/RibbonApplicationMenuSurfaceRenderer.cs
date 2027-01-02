using System.Drawing.Drawing2D;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

internal static class RibbonApplicationMenuSurfaceRenderer
{
    internal static void DrawBackground(RibbonRenderer owner, RibbonPaintContext c, Rectangle navigation, Rectangle pane, Rectangle footer)
    {
        var m = new RibbonApplicationMenuSurfaceMetrics(c.Theme, c.DeviceDpi, RibbonPresentationResolver.ApplicationMenuSurface);
        // Always establish an opaque native backing before optional authored alpha.
        using (var backing = new SolidBrush(m.DefaultTint)) c.Graphics.FillRectangle(backing, c.Bounds);
        if (c.Theme.ApplicationMenuAppearance?.SurroundBackground is { } surround) Fill(owner, c, surround);
        var frame = RibbonRenderer.ApplicationFrame(c.Bounds, navigation, c.RightToLeft); int popupRadius = owner.GetPopupCornerRadius(c.Theme, c.DeviceDpi);
        int rimRadius = popupRadius;
        if (c.Theme.LunaMenu is { } luna)
        {
            rimRadius = RibbonPopupFrameMetrics.InnerRadius(owner.PopupRadius(c.Theme, c.DeviceDpi, true),
                RibbonPopupFrameMetrics.ContentInset(owner, c.Theme, c.DeviceDpi), c.DeviceDpi, squareTop: true);
            luna.DrawBands(owner, c, frame, rimRadius);
        }
        else
        {
            if (c.Theme.ApplicationMenuAppearance?.TopBandBackground is { } topFill)
                Fill(owner, c with { Bounds = Rectangle.FromLTRB(c.Bounds.Left, c.Bounds.Top, c.Bounds.Right, Math.Clamp(frame.Top, c.Bounds.Top, c.Bounds.Bottom)) }, topFill);
            if (!footer.IsEmpty && c.Theme.ApplicationMenuAppearance?.FooterSurfaceBackground is { } footerFill)
                Fill(owner, c with { Bounds = Rectangle.FromLTRB(c.Bounds.Left, Math.Clamp(frame.Bottom, c.Bounds.Top, c.Bounds.Bottom), c.Bounds.Right, c.Bounds.Bottom) }, footerFill);
        }
        owner.PaintRounded(c with { Bounds = frame }, m.Radius(popupRadius), m.Navigation, m.Border, m.BorderWidth(frame));
        int panePadding = RibbonLayoutEngine.Scale(RibbonApplicationMenuMetrics.PanePadding(c.Theme), c.DeviceDpi);
        int divider = c.ApplicationMenuDividerX ?? (c.RightToLeft ? pane.Right + panePadding : pane.Left - panePadding - 1);
        var saved = c.Graphics.Save();
        try
        {
            using var clip = m.ItemClip(frame, popupRadius); c.Graphics.SetClip(clip, CombineMode.Intersect);
            var right = c.RightToLeft
                ? new Rectangle(frame.Left + 1, frame.Top + 1, Math.Max(0, divider - frame.Left - 1), Math.Max(0, frame.Height - 2))
                : new Rectangle(divider + 1, frame.Top + 1, Math.Max(0, frame.Right - divider - 2), Math.Max(0, frame.Height - 2));
            if (c.Theme.LunaMenu is not null) right = right with { Y = frame.Top, Height = frame.Height };
            Fill(owner, c with { Bounds = right }, m.Pane(c.ApplicationMenuDefaultPane));
            var line = m.Divider(frame, divider);
            if (line.Width > 0 && line.Height > 0 && m.DividerInk.A != 0)
            {
                if (c.Theme.ApplicationMenuAppearance?.NavigationDividerWidth is null && c.Theme.ApplicationMenuAppearance?.NavigationDividerInset is null)
                { using var pen = new Pen(m.DividerInk); c.Graphics.DrawLine(pen, line.Left, line.Top, line.Left, line.Bottom - 1); }
                else { using var brush = new SolidBrush(m.DividerInk); c.Graphics.FillRectangle(brush, line); }
            }
        }
        finally { c.Graphics.Restore(saved); }
        var settings = c.Theme.ApplicationMenuAppearance;
        if (settings is { SurroundRimColor.IsEmpty: false } && settings.SurroundRimColor.A > 0)
        {
            int inset = settings.SurroundRimInset is { } n ? RibbonLayoutEngine.Scale(n, c.DeviceDpi) : 1;
            inset = Math.Clamp(inset, 0, Math.Max(0, (Math.Min(c.Bounds.Width, c.Bounds.Height) - 1) / 2));
            int width = settings.SurroundRimWidth is { } w ? RibbonLayoutEngine.Scale(w, c.DeviceDpi) : 1;
            if (width > 0) owner.PaintRounded(c with { Bounds = Rectangle.Inflate(c.Bounds, -inset, -inset), IsTopEdgeConnected = c.Theme.LunaMenu is not null },
                Math.Max(0, rimRadius - inset), new(Color.Transparent), settings.SurroundRimColor, width);
        }
    }
    internal static void DrawHeader(RibbonRenderer owner, RibbonPaintContext c, string text)
    {
        var m = new RibbonApplicationMenuSurfaceMetrics(c.Theme, c.DeviceDpi, RibbonPresentationResolver.ApplicationMenuSurface);
        var a = c.Theme.ApplicationMenuAppearance;
        var background = (c.ApplicationMenuDefaultPane ? a?.DefaultHeaderBackground : a?.ActiveHeaderBackground)
            ?? c.Theme.MenuHeadingBackground ?? (c.ApplicationMenuDefaultPane ? (RibbonFill?)null : c.Theme.GalleryHeadingBackground);
        if (background is { } fill) owner.PaintRounded(c, m.HeaderRadius, fill, Color.Transparent, 0);
        using var font = new Font(c.Font, m.HeaderStyle(c.Font.Style));
        var ink = a is { HeadingForeground.IsEmpty: false } ? a.HeadingForeground : c.Theme.MenuHeadingForeground;
        owner.DrawText(c with { Bounds = c.Directional(m.HeaderText(c.Bounds, c.ApplicationMenuDefaultPane)), Font = font }, text,
            ink.IsEmpty ? c.Theme.Accent : ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        var rule = m.HeaderRule(c.Bounds);
        if (rule.Width > 0 && rule.Height > 0 && m.HeaderRuleInk.A != 0)
        {
            if (c.Theme.ApplicationMenuAppearance?.HeaderRuleThickness is null)
            { using var pen = new Pen(m.HeaderRuleInk); c.Graphics.DrawLine(pen, rule.Left, rule.Top, rule.Right - 1, rule.Top); }
            else { using var brush = new SolidBrush(m.HeaderRuleInk); c.Graphics.FillRectangle(brush, rule); }
        }
    }
    private static void Fill(RibbonRenderer owner, RibbonPaintContext c, RibbonFill fill)
    {
        if (c.Bounds.Width <= 0 || c.Bounds.Height <= 0) return;
        if (RibbonFillColors.IsSolid(fill)) { using var brush = new SolidBrush(fill.Start); c.Graphics.FillRectangle(brush, c.Bounds); }
        else owner.PaintRounded(c, 0, fill, Color.Transparent, 0);
    }
}
