using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms.Accessibility;

internal partial class RibbonAutomationNode
{
    // The popup owns its own fragment. Never attach a popup tile to the
    // permanent strip, even when both surfaces borrow the same command.
    private RibbonGalleryItem? Gallery => this == Root ? Root.Surface?.GallerySource
        : Element is RibbonGalleryItem { IsInRibbon: true } gallery &&
          Target is { Size: RibbonItemSize.Large, GalleryDropDown: false } ? gallery : null;

    private RibbonAutomationNode? InlineGallery => Element is RibbonGalleryTile { Parent: RibbonGalleryItem gallery }
        && Root.Surface?.GallerySource is null ? Root.Node(gallery) : null;

    internal RibbonGalleryStripSurface? Strip => Element is RibbonGalleryItem gallery &&
        Root.Ribbon.GalleryStrips.SurfaceFor(gallery) is { Visible: true } strip && strip.Parent == Root.Control ? strip : null;
    internal RibbonGalleryInlineSurface? CustomStrip => Element is not RibbonGalleryItem gallery ? null
        : Root.Surface is { } popup ? Root.Ribbon.GalleryStrips.InlineSurfaceFor(gallery, popup)
        : Root.Ribbon.GalleryStrips.InlineSurfaceFor(gallery);

    private Rectangle TileBounds(RibbonGalleryTile tile)
    {
        if (CustomStrip is { } custom) return custom.TileScreenBounds(tile);
        if (Strip is not { } strip || strip.LayoutSnapshot.Tiles.FirstOrDefault(t => t.Tile == tile) is not { } slot) return Rectangle.Empty;
        return Rectangle.Intersect(strip.RectangleToScreen(slot.Bounds), ScreenBounds);
    }

    private void FocusTile(RibbonGalleryTile tile)
    {
        if (Strip is { } strip) strip.FocusTile(tile);
        else CustomStrip?.FocusTile(tile);
    }

    private bool TileEnabled(RibbonGalleryTile tile) => Gallery is { } gallery && Enabled && gallery.Available(tile)
        && (Root.Ribbon.Popups.Top is null || Root.Ribbon.Popups.Top == Root.Surface)
        && (Strip is not null || CustomStrip is { Visible: true });
}
