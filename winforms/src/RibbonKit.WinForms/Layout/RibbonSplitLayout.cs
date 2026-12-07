namespace RibbonKit.WinForms.Layout;

internal static class RibbonSplitLayout
{
    internal static bool IsSplit(RibbonElement? element) => element is RibbonSplitButtonItem or RibbonQuickAccessDropDownReference { Source: RibbonSplitButtonItem };
    internal static bool IsVertical(RibbonSplitButtonItem item, RibbonItemSize size, bool menu) =>
        !menu && item.Layout == RibbonSplitButtonLayout.Vertical && size == RibbonItemSize.Large;

    internal static (Rectangle Primary, Rectangle DropDown) Calculate(Rectangle bounds, RibbonSplitButtonItem item, RibbonItemSize size, bool menu, int dpi, Font? font = null)
    {
        if (IsVertical(item, size, menu))
        {
            var actualFont = font ?? item.Ribbon?.Font ?? Control.DefaultFont;
            var density = item.Ribbon?.Density ?? RibbonDensity.Compact;
            int primaryHeight = RibbonContentLayout.LargeImageBandHeight(bounds, actualFont, dpi, density);
            if (RibbonLargeCommandLayout.Enabled(item.Ribbon?.Theme))
            {
                if (RibbonLargeCommandLayout.TryCalculate(bounds, actualFont, dpi, density, item.Ribbon?.Theme, true,
                    item.Icon is not null || item.Image is not null || item.LargeImage is not null, out var centered)) primaryHeight = centered.PrimaryHeight;
            }
            return (bounds with { Height = primaryHeight }, new(bounds.Left, bounds.Top + primaryHeight, bounds.Width, Math.Max(0, bounds.Height - primaryHeight)));
        }
        if (menu)
        {
            var arrow = RibbonMenuLayout.ArrowColumn(bounds, dpi, item.Ribbon?.Density ?? RibbonDensity.Compact, item.Ribbon?.Theme);
            return (bounds with { Width = Math.Max(0, bounds.Width - arrow.Width) }, arrow);
        }
        int arrowWidth = RibbonCommandSplitMetrics.For(item.Ribbon?.Density ?? RibbonDensity.Compact, item.Ribbon?.Theme).ArrowWidth(bounds.Width, dpi);
        return (bounds with { Width = bounds.Width - arrowWidth }, new(bounds.Right - arrowWidth, bounds.Top, arrowWidth, bounds.Height));
    }

    internal static IEnumerable<RibbonTarget> Expand(RibbonTarget target, int dpi, bool menu, bool rtl = false)
    {
        Rectangle Place(Rectangle r) => rtl ? RibbonDirection.Mirror(r, target.Bounds) : r;
        if (target.Element is RibbonQuickAccessDropDownReference { Source: RibbonSplitButtonItem } reference)
        {
            var metrics = RibbonDensityMetrics.For(reference.Ribbon?.Density ?? RibbonDensity.Compact);
            int span = menu ? RibbonMenuLayout.ArrowColumn(target.Bounds, dpi, reference.Ribbon?.Density ?? RibbonDensity.Compact, reference.Ribbon?.Theme).Width
                : Math.Min(RibbonLayoutEngine.Scale(metrics.QuickAccessArrow, dpi), Math.Max(1, target.Bounds.Width / 3));
            var primary = target.Bounds with { Width = Math.Max(0, target.Bounds.Width - span) };
            var arrow = new Rectangle(primary.Right, primary.Top, span, primary.Height);
            string automatic = target.AutomaticKeyTip ?? "";
            return [target with { Bounds = Place(primary), AutomaticKeyTip = automatic + "A" },
                target with { Bounds = Place(arrow), DropDownPart = true, AutomaticKeyTip = automatic + "B" }];
        }
        if (target.Element is not RibbonSplitButtonItem split)
            return [target];
        var bounds = Calculate(target.Bounds, split, target.Size, menu, dpi);
        return [target with { Bounds = Place(bounds.Primary) }, target with { Bounds = Place(bounds.DropDown), DropDownPart = true }];
    }
}
