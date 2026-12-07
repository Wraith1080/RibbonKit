namespace RibbonKit.WinForms.Layout;

// The complete header slot remains clickable and occludes overflowing tabs.
// Both utility renderers share the smaller, centered visual bounds within it.
internal static class RibbonHeaderButtonLayout
{
    internal static (int Action, int MdiIcon, int MdiButton) Measure(RibbonControl ribbon, int mdiCount)
    {
        int S(int logical) => RibbonLayoutEngine.Scale(logical, ribbon.DeviceDpi);
        var action = ribbon.HeaderAction;
        var density = RibbonDensityMetrics.For(ribbon.Density);
        int actionWidth = action is null ? 0 : action.Value.Element is { } command
            ? TextRenderer.MeasureText(command.Text, ribbon.Font).Width + S(density.Touch ? 44 : 36)
            : S(density.SmallWidth);
        int clientWidth = ribbon.ClientSize.Width;
        int actionLimit = Math.Max(0, clientWidth - (action?.Element is null ? 0 : S(24)));
        actionWidth = Math.Min(actionWidth, actionLimit);
        int mdiWidth = mdiCount == 0 ? 0 : Math.Min(S(density.SmallWidth), Math.Max(0, clientWidth - actionWidth - S(24)) / mdiCount);
        int iconWidth = mdiWidth > 0 && ribbon.MdiCaptionIcon is not null
            && clientWidth - actionWidth - mdiCount * mdiWidth >= S(48) ? S(24) : 0;
        return (actionWidth, iconWidth, mdiWidth);
    }

    internal static Rectangle PaintBounds(Rectangle slot, RibbonTheme theme, int dpi, bool square = false)
    {
        int limit = Math.Max(0, Math.Min(slot.Width, slot.Height) / 2);
        int logical = Math.Clamp(theme.HeaderButtonInset, 0, limit);
        int inset = Math.Min(limit, RibbonLayoutEngine.Scale(logical, dpi));
        var bounds = Rectangle.Inflate(slot, -inset, -inset);
        return square && bounds.Height > bounds.Width ? new(bounds.Left, bounds.Top + (bounds.Height - bounds.Width) / 2, bounds.Width, bounds.Width) : bounds;
    }
}
