namespace RibbonKit.WinForms.Layout;

// Shared space negotiation and DPI arithmetic; families own their defaults.
internal abstract class RibbonBackstageLayoutProvider
{
    internal abstract RibbonBackstageLayoutDefaults Defaults { get; }
    internal virtual RibbonBackstageLayout Build(Size size, in RibbonBackstageLayoutInput input) => BuildCore(size, input);

    protected RibbonBackstageLayout BuildCore(Size size, in RibbonBackstageLayoutInput input, int navigationTrailingInset = 0, bool insetNavigationTop = false)
    {
        int dpi = input.DeviceDpi;
        int S(int value) => RibbonLayoutEngine.Scale(value, dpi);
        var metrics = input.Metrics;
        int inset = S(metrics.NavigationPadding), row = Math.Max(S(metrics.RowHeight), input.FontHeight + S(metrics.RowTextVerticalPadding));
        int width = Math.Max(0, size.Width);
        int shadow = input.PageShadowInset;
        // Preserve the family's minimum page space when possible; very narrow hosts
        // divide their space evenly rather than letting either region disappear.
        int available = Math.Clamp(Math.Max(width / 2, width - S(metrics.MinimumPageWidth)), 0, width);
        int ToDevice(int logical) => (int)Math.Clamp(Math.Round(logical * (double)dpi / 96), 0, int.MaxValue);
        int minimum = ToDevice(input.MinimumNavigationWidth);
        int maximum = Math.Max(minimum, ToDevice(input.MaximumNavigationWidth));
        int auto = S(metrics.AutoMinimumWidth);
        // Reserve the same entry text offset as painting, row side padding,
        // trailing clearance and the native vertical scrollbar.
        if (input.MaximumLabelWidth is { } label)
            auto = (int)Math.Min(int.MaxValue, Math.Max((long)auto, (long)label + S(metrics.AutoWidthPadding) + shadow));
        int preferredRail = Math.Clamp(input.NavigationWidth is { } authored ? ToDevice(authored) : auto, minimum, maximum);
        int rail = Math.Min(preferredRail, available);
        int navigation = rail;
        inset = Math.Min(inset, Math.Max(0, (navigation - shadow) / 2));
        int seam = Math.Clamp(S(metrics.TopSeamHeight), 0, Math.Max(0, size.Height));
        int backTop = Math.Min(Math.Max(0, input.CaptionHeight) + seam + S(metrics.BackInset), Math.Max(0, size.Height));
        int back = metrics.BackButtonVisible ? Math.Min(S(metrics.BackSize), Math.Min(Math.Max(0, navigation - 2 * inset), Math.Max(0, size.Height - backTop))) : 0;
        int top = metrics.BackButtonVisible ? Math.Min(size.Height, backTop + back + S(metrics.BackGap)) : Math.Min(size.Height, seam + Math.Max(0, input.CaptionHeight));
        int separator = S(metrics.SeparatorHeight);
        int navigationWidth = Math.Max(0, navigation - shadow - navigationTrailingInset);
        int entryWidth = Math.Max(0, navigationWidth - 2 * inset);
        bool hasTiles = entryWidth > 0 && (input.MainTiles > 0 || input.FooterTiles > 0);
        int footerPadding = metrics.FooterUsesNavigationInset ? inset : Math.Min(S(metrics.FooterBottomPadding), Math.Max(0, size.Height));
        int availableHeight = Math.Max(0, size.Height - top);
        int topInset = insetNavigationTop ? Math.Min(inset, availableHeight) : 0;
        int entriesHeight = hasTiles || input.AdaptiveNavigation ? availableHeight - topInset : availableHeight;
        var entries = MeasureEntries(input, hasTiles, entryWidth, row, separator, footerPadding, entriesHeight);
        if (input.AdaptiveNavigation && entries.FooterHeight > 0)
        {
            int inlineHeight = checked(entries.ContentHeight + (entries.FooterHeight - footerPadding));
            if (inlineHeight <= entriesHeight && entries.ContentHeight > entriesHeight - entries.FooterHeight)
                entries = (inlineHeight, 0, true);
        }
        bool overflow = input.AdaptiveNavigation && entries.ContentHeight > entriesHeight - entries.FooterHeight;
        int footerHeight = overflow ? 0 : entries.FooterHeight;
        topInset = Math.Min(topInset, availableHeight - footerHeight);
        var nav = new Rectangle(0, top + topInset, navigationWidth, availableHeight - topInset - footerHeight);
        return new(back > 0 ? new(Math.Min(S(metrics.BackInset), Math.Max(0, navigation - back)), backTop, back, back) : Rectangle.Empty, nav,
            new(rail, Math.Min(size.Height, seam + shadow), width - rail, Math.Max(0, size.Height - seam - shadow)), row, inset)
        {
            Footer = footerHeight > 0 ? new(0, size.Height - footerHeight, nav.Width, footerHeight) : Rectangle.Empty,
            FooterInline = overflow || entries.FooterInline, SeparatorHeight = separator,
            NavigationContentHeight = overflow ? 0 : entries.ContentHeight,
            HasNavigationOverflow = overflow,
            HasSectionDivider = input.HasSectionDivider,
            TileModeEntryWidth = hasTiles ? entryWidth : null,
            PagePadding = S(metrics.PagePadding)
        };
    }

    private static (int ContentHeight, int FooterHeight, bool FooterInline) MeasureEntries(in RibbonBackstageLayoutInput input,
        bool hasTiles, int entryWidth, int row, int separator, int footerPadding, int availableHeight)
    {
        int tile = Math.Max(1, entryWidth);
        int mainTiles = hasTiles ? input.MainTiles : 0, footerTiles = hasTiles ? input.FooterTiles : 0;
        int mainHeight = checked((input.MainRows - mainTiles) * row + mainTiles * tile + input.MainSeparators * separator);
        int bottomHeight = checked((input.FooterRows - footerTiles) * row + footerTiles * tile + input.FooterSeparators * separator);
        int footerHeight = bottomHeight == 0 ? 0 : checked(bottomHeight + footerPadding);
        int mainClearance = Math.Min(mainTiles > 0 ? Math.Max(row, tile) : row, mainHeight);
        bool inline = footerHeight > 0 && (long)footerHeight + mainClearance > availableHeight;
        return inline ? (checked(mainHeight + bottomHeight), 0, true) : (mainHeight, footerHeight, false);
    }
}
