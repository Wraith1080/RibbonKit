namespace RibbonKit.WinForms.Layout;

internal sealed class RibbonBackstageLunaLayout : RibbonBackstageLayoutProvider
{
    internal override RibbonBackstageLayoutDefaults Defaults { get; } = new(
        CompactRowHeight: 42, TouchRowHeight: 52, NavigationPadding: 0,
        CompactBackSize: 36, TouchBackSize: 44, BackInset: 0, BackGap: 0,
        IconTextGap: 12, IconInset: 14, IconSize: 18, AutoMinimumWidth: 220,
        FooterBottomPadding: 14, PagePadding: 18, RowTextVerticalPadding: 16,
        SeparatorHeight: 9, MinimumPageWidth: 240, TrailingPadding: 14, ScrollbarWidth: 18);

    internal static int Banner(int dpi, RibbonBackstageMetrics metrics) =>
        RibbonLayoutEngine.Scale(Math.Max(52, metrics.BackSize + 2 * metrics.BackInset), dpi);

    internal static int BaseHeight(int dpi, bool hasRail) => hasRail ? 0 : RibbonLayoutEngine.Scale(7, dpi);

    internal override RibbonBackstageLayout Build(Size size, in RibbonBackstageLayoutInput input)
    {
        var metrics = input.Metrics;
        int dpi = input.DeviceDpi;
        int seam = Math.Min(size.Height, RibbonLayoutEngine.Scale(metrics.TopSeamHeight, dpi));
        int height = Math.Min(size.Height - seam, Banner(dpi, metrics));
        var banner = new Rectangle(0, seam, size.Width, height);
        int bottom = Math.Max(banner.Bottom, size.Height - BaseHeight(dpi, input.HasBottomRail));
        int top = Math.Min(bottom, banner.Bottom + RibbonLayoutEngine.Scale(metrics.BackGap, dpi));
        var area = Rectangle.FromLTRB(0, top, size.Width, bottom);
        var panes = BuildCore(area.Size, input with
        {
            CaptionHeight = 0, PageShadowInset = 0, Metrics = metrics with { BackButtonVisible = false, TopSeamHeight = 0 }
        });
        int slot = Math.Min(height, size.Width);
        Rectangle Place(Rectangle r) => r with { Y = r.Y + top };
        return panes with
        {
            Header = banner, NavigationCanvas = area,
            Back = metrics.BackButtonVisible && slot > 0 ? new(0, seam, slot, slot) : Rectangle.Empty,
            Page = Place(panes.Page), Navigation = Place(panes.Navigation),
            Footer = panes.Footer.IsEmpty ? Rectangle.Empty : Place(panes.Footer),
            PageHorizontalPadding = RibbonLayoutEngine.Scale(metrics.PageHorizontalPadding ?? 26, dpi)
        };
    }
}
