namespace RibbonKit.WinForms.Layout;

internal sealed record RibbonBackstageLayout(Rectangle Back, Rectangle Navigation, Rectangle Page, int RowHeight, int Inset)
{
    internal bool IsRtl { get; init; }
    internal RibbonBackstageLayout Mirror(Size size)
    {
        var axis = new Rectangle(Point.Empty, size);
        Rectangle Flip(Rectangle rect) => RibbonDirection.Mirror(rect, axis);
        return this with
        {
            IsRtl = true, Back = Flip(Back), Navigation = Flip(Navigation), Page = Flip(Page),
            Footer = Flip(Footer), Header = Flip(Header), Workspace = Flip(Workspace),
            NavigationCanvas = Flip(NavigationCanvas)
        };
    }

    internal Rectangle Footer { get; init; }
    internal Rectangle Header { get; init; }
    internal Rectangle Workspace { get; init; }
    internal Rectangle NavigationCanvas { get; init; }
    internal bool FooterInline { get; init; }
    internal int SeparatorHeight { get; init; }
    internal int NavigationContentHeight { get; init; }
    internal int PagePadding { get; init; }
    internal int? PageHorizontalPadding { get; init; }
    internal int? TileModeEntryWidth { get; init; }
    internal bool CompactNavigation { get; init; } = true;
    internal bool HasNavigationOverflow { get; init; }
    internal bool HasSectionDivider { get; init; }
    internal static bool HasTileArtwork(RibbonItem item) => item is not RibbonMenuSeparatorItem
        && (item.Icon is not null || item.Image is not null || item.LargeImage is not null);
    internal static bool WantsSquare(RibbonItem item) => item is not RibbonMenuSeparatorItem &&
        (item.BackstageNavigationLayout == RibbonBackstageEntryLayout.IconAboveText ||
         item.BackstageNavigationLayout == RibbonBackstageEntryLayout.Auto &&
         item.Parent is RibbonBackstage { NavigationItemLayout: RibbonBackstageNavigationItemLayout.IconAboveText } && HasTileArtwork(item));
    internal int EntryHeight(RibbonItem item) => item is RibbonMenuSeparatorItem ? SeparatorHeight
        : TileModeEntryWidth is { } width && WantsSquare(item) ? width : RowHeight;
    internal IReadOnlyList<RibbonBackstageEntrySlot> Arrange(RibbonBackstage backstage, int scrollOffset = 0, RibbonItem? reveal = null)
        => ArrangeNavigation(backstage, scrollOffset, reveal).Entries;

    internal RibbonBackstageNavigationArrangement ArrangeNavigation(RibbonBackstage backstage, int scrollOffset = 0, RibbonItem? reveal = null)
    {
        var rows = new List<RibbonBackstageEntrySlot>(); int y = Navigation.Top - (HasNavigationOverflow ? 0 : Math.Max(0, scrollOffset)), bottom = Footer.Top;
        void Add(IEnumerable<RibbonItem> items, bool footer)
        {
            foreach (var item in items.Where(item => !item.IsDisposed && (item.Visible || ReferenceEquals(item, reveal))))
            {
                bool pinned = footer && !FooterInline; var clip = pinned ? Footer : Navigation;
                int height = EntryHeight(item), top = pinned ? bottom : y;
                int width = TileModeEntryWidth ?? Math.Max(0, clip.Width - 2 * Inset);
                rows.Add(new(item, new(IsRtl ? clip.Right - Inset - width : clip.Left + Inset, top, width, height), clip, footer));
                if (pinned) bottom += height; else y += height;
            }
        }
        Add(backstage.Items, false);
        if (HasSectionDivider) Add([backstage.SectionDivider], true);
        Add(backstage.FooterItems, true);
        if (!HasNavigationOverflow) return new(rows, [], Rectangle.Empty);
        if (rows.FindLast(row => row.Item is not RibbonMenuSeparatorItem) is not { } last || last.Bounds.Bottom <= Navigation.Bottom)
        {
            rows.RemoveAll(row => row.Bounds.Bottom > Navigation.Bottom);
            return new(rows, [], Rectangle.Empty);
        }

        int moreHeight = Math.Min(RowHeight, Navigation.Height);
        int limit = Navigation.Bottom - moreHeight;
        int visible = rows.TakeWhile(row => row.Bounds.Bottom <= limit).Count();
        var promoted = rows.Skip(visible).FirstOrDefault(row =>
            ReferenceEquals(row.Item, backstage.SelectedPage) && row.Bounds.Height <= limit - Navigation.Top);
        if (promoted is not null)
            visible = rows.Take(visible).TakeWhile(row => row.Bounds.Bottom <= limit - promoted.Bounds.Height).Count();
        while (visible > 0 && rows[visible - 1].Item is RibbonMenuSeparatorItem) visible--;
        var overflow = new List<RibbonItem>();
        RibbonMenuSeparatorItem? separator = null;
        foreach (var row in rows.Skip(visible))
        {
            if (ReferenceEquals(row, promoted)) continue;
            if (row.Item is RibbonMenuSeparatorItem rule) { separator ??= rule; continue; }
            if (overflow.Count > 0 && separator is not null) overflow.Add(separator);
            overflow.Add(row.Item);
            separator = null;
        }
        int moreTop = visible > 0 ? rows[visible - 1].Bounds.Bottom : Navigation.Top;
        int left = Navigation.Left + Inset, width = Math.Max(0, Navigation.Width - 2 * Inset);
        rows.RemoveRange(visible, rows.Count - visible);
        if (promoted is not null)
        {
            rows.Add(promoted with { Bounds = new(left, moreTop, width, promoted.Bounds.Height) });
            moreTop += promoted.Bounds.Height;
        }
        var more = new Rectangle(left, moreTop, width, moreHeight);
        return new(rows, overflow, overflow.Count > 0 ? more : Rectangle.Empty);
    }
    internal Rectangle PageContentBounds(int border = 0)
    {
        var bounds = new Rectangle(Page.Left + (IsRtl ? 0 : border), Page.Top + border, Math.Max(0, Page.Width - border), Math.Max(0, Page.Height - border));
        int padding = PagePadding;
        int x = Math.Min(PageHorizontalPadding ?? padding, bounds.Width / 2), y = Math.Min(padding, bounds.Height / 2);
        return Rectangle.FromLTRB(bounds.Left + x, bounds.Top + y, bounds.Right - x, bounds.Bottom - y);
    }
    internal static int PageShadowInset(RibbonRenderer renderer, RibbonTheme theme, int dpi, Size size) =>
        Math.Clamp(renderer.GetBackstagePageShadowInset(theme, dpi), 0, Math.Max(0,
            Math.Min(RibbonLayoutEngine.Scale(32, dpi), Math.Min(size.Width, size.Height - 1))));
    internal static int PageBorderWidth(RibbonRenderer renderer, RibbonTheme theme, int dpi, Size size) =>
        Math.Clamp(renderer.GetBackstagePageBorderWidth(theme, dpi), 0, Math.Max(0,
            Math.Min(RibbonLayoutEngine.Scale(32, dpi), Math.Min(size.Width, size.Height) - 1)));
    internal static int PageCornerRadius(RibbonRenderer renderer, RibbonTheme theme, int dpi, Size size) =>
        Math.Clamp(renderer.GetBackstagePageCornerRadius(theme, dpi), 0, Math.Max(0,
            Math.Min(RibbonLayoutEngine.Scale(32, dpi), Math.Min(size.Width, size.Height) / 2)));
    internal static RibbonBackstageLayout Build(Size size, Font font, int dpi, RibbonBackstage? backstage = null, RibbonItem? reveal = null, int captionHeight = 0, int minimumWorkspaceHeaderHeight = 0, bool allowNavigationOverflow = true)
    {
        var layout = RibbonBackstageLayoutMeasurement.Build(size, font, dpi, backstage, reveal, captionHeight, minimumWorkspaceHeaderHeight, allowNavigationOverflow);
        return backstage?.Ribbon?.IsRtl == true ? layout.Mirror(size) : layout;
    }
}

internal sealed record RibbonBackstageNavigationArrangement(IReadOnlyList<RibbonBackstageEntrySlot> Entries, IReadOnlyList<RibbonItem> Overflow, Rectangle MoreBounds);

internal sealed record RibbonBackstageEntrySlot(RibbonItem Item, Rectangle Bounds, Rectangle Clip, bool Footer)
{
    internal Rectangle VisibleBounds => Rectangle.Intersect(Bounds, Clip);
}
