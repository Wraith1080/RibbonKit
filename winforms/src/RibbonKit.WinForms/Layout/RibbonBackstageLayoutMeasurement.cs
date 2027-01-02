namespace RibbonKit.WinForms.Layout;

// A value-only measurement snapshot: no theme/model, Font, window or renderer
// references enter the shared arrangement algorithm.
internal readonly record struct RibbonBackstageLayoutInput(
    RibbonBackstageMetrics Metrics, int DeviceDpi, int FontHeight,
    int? NavigationWidth, int MinimumNavigationWidth, int MaximumNavigationWidth,
    int? MaximumLabelWidth, int MainRows, int MainSeparators, int FooterRows, int FooterSeparators,
    int CaptionHeight, int PageShadowInset, int MinimumWorkspaceHeaderHeight = 0,
    int MainTiles = 0, int FooterTiles = 0, bool AdaptiveNavigation = false, bool HasSectionDivider = false,
    bool HasBottomRail = false);

internal static class RibbonBackstageLayoutMeasurement
{
    internal static RibbonBackstageLayout Build(Size size, Font font, int dpi, RibbonBackstage? backstage, RibbonItem? reveal, int captionHeight, int minimumWorkspaceHeaderHeight, bool allowNavigationOverflow)
    {
        var ribbon = backstage?.Ribbon;
        var theme = ribbon?.Theme;
        var presentation = RibbonPresentationResolver.Backstage(theme);
        var metrics = presentation.ResolveMetrics(theme, ribbon?.Density ?? RibbonDensity.Compact);
        int shadow = ribbon is { UsesMaterialBackstage: true } ? RibbonBackstageLayout.PageShadowInset(ribbon.Painter, theme!, dpi, size) : 0;
        var input = Measure(font, dpi, backstage, reveal, captionHeight, metrics, shadow) with
        {
            MinimumWorkspaceHeaderHeight = minimumWorkspaceHeaderHeight,
            AdaptiveNavigation = allowNavigationOverflow,
            HasBottomRail = ribbon?.WindowHost?.HasRestoredLunaRails == true
        };
        var layout = presentation.Layout.Build(size, input);
        int requestedTiles = input.MainTiles + input.FooterTiles;
        bool squareRail = backstage?.NavigationItemLayout == RibbonBackstageNavigationItemLayout.IconAboveText;
        layout = layout with { CompactNavigation = layout.TileModeEntryWidth is null && (!squareRail || requestedTiles > 0) };
        if (backstage is null || layout.TileModeEntryWidth is null || !layout.HasNavigationOverflow)
            return layout;

        // Count the entries that can actually be shown with More, including the
        // selected page's placement, mixed row heights and authored separators.
        int minimum = Math.Min(backstage.MinimumVisibleSquareItems, requestedTiles);
        int visible = layout.ArrangeNavigation(backstage, reveal: reveal).Entries.Count(slot => RibbonBackstageLayout.WantsSquare(slot.Item));
        return visible >= minimum ? layout : presentation.Layout.Build(size, input with { MainTiles = 0, FooterTiles = 0 });
    }

    internal static RibbonBackstageLayoutInput Measure(Font font, int dpi, RibbonBackstage? backstage, RibbonItem? reveal,
        int captionHeight, RibbonBackstageMetrics metrics, int shadow)
    {
        int mainRows = 0, mainSeparators = 0, footerRows = 0, footerSeparators = 0;
        int mainTiles = 0, footerTiles = 0;
        int? maximumLabel = null;
        RibbonItem? lastMain = null, firstFooter = null;
        void Add(IEnumerable<RibbonItem> items, bool footer)
        {
            foreach (var item in items.Where(item => !item.IsDisposed && (item.Visible || ReferenceEquals(item, reveal))))
            {
                if (footer) firstFooter ??= item;
                else lastMain = item;
                if (item is RibbonMenuSeparatorItem)
                {
                    if (footer) footerSeparators++; else mainSeparators++;
                }
                else
                {
                    if (footer) footerRows++; else mainRows++;
                    if (RibbonBackstageLayout.WantsSquare(item))
                    {
                        if (footer) footerTiles++; else mainTiles++;
                    }
                    int label = TextRenderer.MeasureText(item.Text, font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
                    maximumLabel = Math.Max(maximumLabel ?? 0, label);
                }
            }
        }
        if (backstage is not null) { Add(backstage.Items, false); Add(backstage.FooterItems, true); }
        bool hasSectionDivider = mainRows > 0 && footerRows > 0 && lastMain is not RibbonMenuSeparatorItem && firstFooter is not RibbonMenuSeparatorItem;
        if (hasSectionDivider) footerSeparators++;
        return new(metrics, dpi, font.Height, backstage?.NavigationWidth, backstage?.MinimumNavigationWidth ?? 160,
            backstage?.MaximumNavigationWidth ?? 320, maximumLabel, mainRows, mainSeparators, footerRows, footerSeparators, captionHeight, shadow,
            MainTiles: mainTiles, FooterTiles: footerTiles, HasSectionDivider: hasSectionDivider);
    }
}
