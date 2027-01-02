using System.ComponentModel.Design;
using System.Drawing.Imaging;
using RibbonKit.WinForms.Design.Protocol;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms.Design;

internal static class RibbonBackstagePreviewRenderer
{
    // Both the editor bitmap and the design surface draw the real Back target
    // over the same full-width gradient. Neither hosts a runtime Backstage.
    internal static void DrawLunaBanner(RibbonRenderer painter, RibbonPaintContext context, RibbonBackstageLayout layout, RibbonDropDownItem file)
    {
        var header = layout.Header;
        if (header.IsEmpty) return;
        header.Offset(context.Bounds.Location);
        var banner = context with { Bounds = header, BackgroundBounds = header };
        painter.DrawBackstageHeader(banner, file, Rectangle.Empty);
        var back = layout.Back;
        if (back.IsEmpty) return;
        back.Offset(context.Bounds.Location);
        painter.DrawBackstageEntry(banner with { Bounds = back }, null, false);
    }

    internal static RibbonBackstagePreview Render(RibbonControl ribbon, IDesignerHost host, RibbonBackstageSnapshot draft, RibbonTheme? theme = null)
    {
        using var probe = RibbonBackstageCommitter.Probe(ribbon, host, draft, true);
        probe.RightToLeft = (draft.PreviewRightToLeft ?? ribbon.IsRtl) ? RightToLeft.Yes : RightToLeft.No;
        int dpi = Math.Clamp(draft.PreviewDpi, 96, 384), width = Math.Clamp(draft.PreviewWidth, 320, 1600);
        using var font = new Font(ribbon.Font.FontFamily, ribbon.Font.Size * dpi / ribbon.DeviceDpi, ribbon.Font.Style, ribbon.Font.Unit);
        var nodes = draft.Entries.ToDictionary(node => node.Properties.Single(property => property.Name == "Id").Value);
        foreach (var item in probe.Backstage.NavigationItems)
            if (nodes[item.Id].Key == draft.SelectionKey) item.Visible = true;
        theme ??= ribbon.Theme;
        probe.Theme = theme;
        var initial = RibbonBackstageLayout.Build(new(width, 300), font, dpi, probe.Backstage, allowNavigationOverflow: false);
        int contentHeight = probe.Backstage.NavigationItems.Where(item => item.Visible).Sum(initial.EntryHeight);
        if (initial.HasSectionDivider) contentHeight += initial.SeparatorHeight;
        if (probe.UsesLunaBackstage) contentHeight += RibbonBackstageLunaLayout.BaseHeight(dpi, hasRail: false);
        int height = Math.Clamp(Math.Max(draft.PreviewHeight, initial.Navigation.Top + contentHeight + initial.Inset), 180, 4096);
        var layout = RibbonBackstageLayout.Build(new(width, height), font, dpi, probe.Backstage, allowNavigationOverflow: false);
        using var pixels = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        pixels.SetResolution(dpi, dpi);
        var result = new RibbonBackstagePreview();
        RibbonThemePreviewRenderer.PaintBitmap(pixels, theme.Surface, graphics =>
        {
            var context = new RibbonPaintContext(graphics, new(Point.Empty, pixels.Size), theme, font, dpi)
            {
                Density = ribbon.Density,
                RightToLeft = probe.IsRtl,
                BackstageCompactNavigation = layout.CompactNavigation,
                BackstageWorkspaceHeaderHeight = layout.Header.Height,
                BackstageDocumentName = probe.Backstage.DocumentName,
                BackstageDocumentStatus = probe.Backstage.DocumentStatus
            };
            int navigationWidth = probe.IsRtl ? width - layout.Page.Right : layout.Page.Left;
            ribbon.Painter.DrawBackstageBackground(context, navigationWidth);
            if (probe.UsesLunaBackstage) DrawLunaBanner(ribbon.Painter, context, layout, probe.FileMenu);
            else if (theme.BackstageStyle == RibbonBackstageStyle.Office2007 && !layout.Header.IsEmpty)
            {
                var orb = RibbonApplicationButtonMetrics.Measure(theme.ApplicationButtonAppearance ?? RibbonApplicationButtonAppearanceSettings.Default,
                    ribbon.Density, dpi, layout.Header.Top, layout.Header.Height, layout.Header.Width);
                if (probe.IsRtl) orb = RibbonDirection.Mirror(orb, layout.Header);
                ribbon.Painter.DrawBackstageHeader(context with { Bounds = layout.Header, BackgroundBounds = layout.Header }, probe.FileMenu, orb);
            }
            else if (!layout.Back.IsEmpty) ribbon.Painter.DrawBackstageEntry(context with { Bounds = layout.Back }, null, false);
            foreach (var slot in layout.Arrange(probe.Backstage))
            {
                var bounds = slot.VisibleBounds; if (bounds.IsEmpty) continue;
                var node = nodes.GetValueOrDefault(slot.Item.Id);
                bool selected = node is not null && node.Key == draft.SelectionKey;
                var state = graphics.Save();
                try
                {
                    graphics.SetClip(slot.Clip, System.Drawing.Drawing2D.CombineMode.Intersect);
                    int shadow = RibbonRenderer.BackstageDividerShadowWidth(theme, dpi, navigationWidth);
                    ribbon.Painter.DrawBackstageEntry(context with { Bounds = slot.Bounds, Hot = selected && slot.Item is not RibbonBackstagePageItem,
                        BackgroundBounds = layout.NavigationCanvas.IsEmpty ? context.Bounds : layout.NavigationCanvas,
                        BackstageDividerShadowBounds = context.Directional(new(navigationWidth - shadow, layout.Page.Top, shadow, Math.Max(0, height - layout.Page.Top))) }, slot.Item, selected && slot.Item is RibbonBackstagePageItem);
                }
                finally { graphics.Restore(state); }
                if (node is not null) result.Regions.Add(new() { Key = node.Key, X = bounds.X, Y = bounds.Y, Width = bounds.Width, Height = bounds.Height });
            }
            var pageBounds = Rectangle.Inflate(layout.PageContentBounds(), -RibbonLayoutEngine.Scale(16, dpi), -RibbonLayoutEngine.Scale(16, dpi));
            ribbon.Painter.DrawText(context with { Bounds = pageBounds }, RibbonBackstageDesignPreview.PlaceholderText, theme.Foreground,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping);
        });
        using var stream = new MemoryStream(); pixels.Save(stream, ImageFormat.Png); result.Png = Convert.ToBase64String(stream.ToArray()); return result;
    }
}
