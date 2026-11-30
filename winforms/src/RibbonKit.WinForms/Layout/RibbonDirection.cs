namespace RibbonKit.WinForms.Layout;

internal static class RibbonDirection
{
    internal static Rectangle Mirror(Rectangle bounds, Rectangle axis) =>
        bounds == Rectangle.Empty ? bounds : bounds with { X = axis.Left + axis.Right - bounds.Right };

    internal static RibbonTarget Mirror(RibbonTarget target, Rectangle axis) =>
        target with { Bounds = Mirror(target.Bounds, axis), Clip = Mirror(target.Clip, axis) };

    internal static Keys LogicalKey(Keys key, bool rtl) => rtl ? key switch
    {
        Keys.Left => Keys.Right,
        Keys.Right => Keys.Left,
        _ => key
    } : key;
}
