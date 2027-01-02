namespace RibbonKit.WinForms.Layout;

// Decoration is derived from existing snapshots, never fed back into measurement.
internal readonly record struct RibbonGroupPanelMetrics(Rectangle Panel, Rectangle Interior, Rectangle Caption, int Radius, int Stroke)
{
    internal static Rectangle CaptionBounds(Rectangle bounds, Font font, int dpi)
    {
        int height = Math.Min(bounds.Height, Math.Max(font.Height + RibbonLayoutEngine.Scale(6, dpi), RibbonLayoutEngine.Scale(20, dpi)));
        return new(bounds.Left, bounds.Bottom - height, bounds.Width, height);
    }
    internal static int LauncherWidth(int dpi, RibbonDensity density) => RibbonLayoutEngine.Scale(density == RibbonDensity.Touch ? 24 : 16, dpi);
    internal static Rectangle LauncherBounds(Rectangle caption, int dpi, RibbonDensity density, bool rtl = false)
    {
        int S(int value) => RibbonLayoutEngine.Scale(value, dpi);
        int inset = S(4);
        int width = Math.Min(LauncherWidth(dpi, density), caption.Width - 2 * inset);
        int height = Math.Min(S(16), caption.Height);
        if (width <= 0 || height <= 0) return Rectangle.Empty;
        var bounds = new Rectangle(caption.Right - inset - width, caption.Top + (caption.Height - height) / 2, width, height);
        return rtl ? RibbonDirection.Mirror(bounds, caption) : bounds;
    }
    internal static RibbonGroupPanelMetrics Resolve(RibbonPaintContext context, bool collapsed)
    {
        var frame = !context.GroupFrameBounds.IsEmpty ? context.GroupFrameBounds : !context.GroupSeparatorBounds.IsEmpty ? context.GroupSeparatorBounds : context.Bounds;
        var caption = collapsed || context.IsSimplifiedGroup ? Rectangle.Empty
            : context.GroupCaptionBounds.IsEmpty ? CaptionBounds(context.Bounds, context.Font, context.DeviceDpi) : context.GroupCaptionBounds;
        return Resolve(frame, caption, context.Theme.BodyAppearance?.GroupPanel, context.DeviceDpi, context.IsSimplifiedGroup);
    }
    internal static RibbonGroupPanelMetrics Resolve(Rectangle frame, Rectangle caption, RibbonGroupPanelAppearanceSettings? settings, int dpi, bool simplified = false)
    {
        int limit = Math.Max(0, (Math.Min(frame.Width, frame.Height) - 1) / 2);
        int inset = simplified && settings?.WrapSimplifiedCommands == true ? 0
            : Math.Clamp(RibbonLayoutEngine.Scale(settings?.Inset ?? 2, dpi), 0, limit);
        var panel = Rectangle.Inflate(frame, -inset, -inset);
        int stroke = Math.Clamp(RibbonLayoutEngine.Scale(settings?.BorderWidth ?? 1, dpi), 0, Math.Max(0, Math.Min(panel.Width, panel.Height) / 2));
        var interior = Rectangle.Inflate(panel, -stroke, -stroke);
        int radius = Math.Clamp(RibbonLayoutEngine.Scale(settings?.CornerRadius ?? 3, dpi), 0, Math.Max(0, Math.Min(panel.Width, panel.Height) / 2));
        return new(panel, interior, Rectangle.Intersect(interior, caption), radius, stroke);
    }
    internal static int SimplifiedRimWidth(RibbonGroupPanelAppearanceSettings? panel, int dpi)
    {
        if (panel is not { ShowInSimplified: true, WrapSimplifiedCommands: true, HasOverrides: true }) return 0;
        // Match the separately rounded strokes in DrawGroupPanel at fractional DPI.
        int width = RibbonLayoutEngine.Scale(panel.BorderWidth, dpi);
        if (panel.InnerBorderColor.A > 0 && panel.InnerBorderWidth > 0)
            width += RibbonLayoutEngine.Scale(panel.InnerBorderInset, dpi) + RibbonLayoutEngine.Scale(panel.InnerBorderWidth, dpi);
        return width;
    }
    internal static IEnumerable<(RibbonGroup Group, Rectangle Bounds)> CompactFrames(RibbonLayoutSnapshot snapshot)
    {
        RibbonGroup? current = null; Rectangle bounds = Rectangle.Empty;
        // Main-ribbon split commands have separate targets. A minimized body
        // still has the whole target here. Both must include the arrow.
        foreach (var target in snapshot.Targets.Where(t => t.Kind == TargetKind.Item))
        {
            if (target.Element is not RibbonItem { Parent: RibbonGroup group }) continue;
            if (!ReferenceEquals(group, current))
            {
                if (current is not null) yield return (current, bounds);
                current = group; bounds = target.Bounds;
            }
            else bounds = Rectangle.Union(bounds, target.Bounds);
        }
        if (current is not null) yield return (current, bounds);
    }
}
