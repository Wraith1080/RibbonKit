using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace RibbonKit.WinForms;

// Optional lighting is evaluated inside the same coverage bands as the outline.
internal readonly record struct RibbonFaceLighting(RibbonFill? Rim = null, bool Bevel = false, bool DiagonalFace = false);

// Analytic coverage is mirrored horizontally and, for matching corner policies,
// vertically. Connected edges may square either corner pair independently.
// Pixels are cached at the actual device DPI; this is not a claim about GDI's helpers.
internal sealed class RoundedPainter : IDisposable
{
    private const double WindowEdgeCoverage = .5;
    private readonly Dictionary<Key, Bitmap> _cache = [];
    private readonly Queue<Key> _order = [];
    private readonly record struct Key(int Width, int Height, int Radius, int Stroke, RibbonFill Fill, Color Border, bool SquareTop, bool SquareBottom, Rectangle FillBounds, Color Highlight, int HighlightWidth, int OrbHighlightFeather, bool OpaqueWindowEdge, RibbonFaceLighting Lighting);
    internal void Draw(Graphics graphics, Rectangle bounds, int radius, RibbonFill fill, Color border, int stroke = 1, bool squareTop = false, bool squareBottom = false, Rectangle fillBounds = default,
        Color highlight = default, int highlightWidth = 0, int orbHighlightFeather = 0, bool opaqueWindowEdge = false, RibbonFaceLighting lighting = default)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;
        radius = Math.Clamp(radius, 0, Math.Min(bounds.Width, bounds.Height) / 2);
        int limit = Math.Min(bounds.Width, bounds.Height) / 2;
        stroke = Math.Clamp(stroke, 0, limit);
        highlightWidth = Math.Clamp(highlightWidth, 0, limit - stroke);
        if (highlightWidth == 0) highlight = Color.Empty;
        if (fillBounds.IsEmpty) fillBounds = bounds;
        fillBounds.Offset(-bounds.X, -bounds.Y);
        var key = new Key(bounds.Width, bounds.Height, radius, stroke, fill, border, squareTop, squareBottom, fillBounds, highlight, highlightWidth, orbHighlightFeather, opaqueWindowEdge, lighting);
        if (!_cache.TryGetValue(key, out var bitmap))
        {
            bitmap = Create(key);
            if (_cache.Count >= 96)
            {
                var old = _order.Dequeue();
                _cache[old].Dispose();
                _cache.Remove(old);
            }
            _cache.Add(key, bitmap);
            _order.Enqueue(key);
        }
        graphics.DrawImageUnscaled(bitmap, bounds.Location);
    }
    private static Bitmap Create(Key key)
    {
        var bitmap = new Bitmap(key.Width, key.Height, PixelFormat.Format32bppPArgb);
        var pixels = new int[key.Width * key.Height];
        int inset = key.Stroke + key.HighlightWidth;
        int edge = Math.Max(key.Radius, inset);
        bool horizontal = key.Fill.Direction == RibbonGradientDirection.Horizontal;
        var orbGloss = key.OrbHighlightFeather > 0 && key.Width > 1 && key.Height > 1 && !horizontal
            ? SoftenOrbHighlight(key.Fill, key.OrbHighlightFeather / (2d * (key.Height - 1))) : null;
        for (int y = 0; y < key.Height; y++)
        {
            var row = pixels.AsSpan(y * key.Width, key.Width);
            if (key.Lighting != default)
            {
                // The upper and left edges stay lit regardless of RTL or arrow direction.
                // Sample the diagonal well only for indicators. Long faces retain a fixed rim.
                double v = y / (double)Math.Max(1, key.Height - 1);
                var bandFill = RibbonFillColors.At(key.Fill, v);
                for (int x = 0; x < row.Length; x++)
                {
                    double u = x / (double)Math.Max(1, key.Width - 1);
                    var fill = key.Lighting.DiagonalFace ? RibbonFillColors.At(key.Fill, (u + v) / 2) :
                        horizontal ? RibbonFillColors.At(key.Fill, u) : bandFill;
                    row[x] = x >= edge && x < key.Width - edge && Math.Min(y, key.Height - 1 - y) >= edge
                        ? Premultiply(fill) : EdgePixel(key, x, y, fill);
                }
                continue;
            }
            if (orbGloss is { } gloss)
            {
                PaintOrbRow(key, row, y, gloss.Fill, gloss.Midpoint);
                continue;
            }
            int fromEdge = Math.Min(y, key.Height - 1 - y);
            Color? band = fromEdge < key.Stroke ? key.Border : fromEdge < inset ? key.Highlight : null;
            if (horizontal)
            {
                for (int x = 0; x < key.Width; x++)
                {
                    double t = key.FillBounds.Width <= 1 ? 0 : (double)(x - key.FillBounds.Left) / (key.FillBounds.Width - 1);
                    var fill = RibbonFillColors.At(key.Fill, t);
                    row[x] = x >= edge && x < key.Width - edge
                        ? Premultiply(band ?? fill)
                        : EdgePixel(key, x, y, fill);
                }
                continue;
            }

            double rowPosition = key.FillBounds.Height <= 1 ? 0 : (double)(y - key.FillBounds.Top) / (key.FillBounds.Height - 1);
            var rowFill = RibbonFillColors.At(key.Fill, rowPosition);
            // The center of a vertical fill has one color per row. Only the
            // mirrored side bands need coverage samples.
            row.Slice(edge, key.Width - 2 * edge).Fill(Premultiply(band ?? rowFill));
            for (int x = 0; x < edge; x++)
            {
                int pixel = EdgePixel(key, x, y, rowFill);
                row[x] = pixel;
                row[key.Width - 1 - x] = pixel;
            }
        }
        var data = bitmap.LockBits(new Rectangle(0, 0, key.Width, key.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        try
        {
            for (int y = 0; y < key.Height; y++)
                Marshal.Copy(pixels, y * key.Width, data.Scan0 + y * data.Stride, key.Width);
        }
        finally { bitmap.UnlockBits(data); }
        return bitmap;
    }

    private static (RibbonFill Fill, double Midpoint)? SoftenOrbHighlight(RibbonFill fill, double halfWidth)
    {
        if (fill.IntermediateStops is not { Count: >= 2 } source) return null;
        for (int i = 1; i < source.Count; i++)
        {
            double midpoint = source[i].Offset;
            if (source[i - 1].Offset != midpoint) continue;
            double previous = i > 1 ? source[i - 2].Offset : 0;
            double next = i + 1 < source.Count ? source[i + 1].Offset : 1;
            double width = Math.Min(halfWidth, Math.Min(midpoint - previous, next - midpoint) / 2);
            if (width <= 0) return null;
            var stops = source.ToArray();
            stops[i - 1] = stops[i - 1] with { Offset = midpoint - width };
            stops[i] = stops[i] with { Offset = midpoint + width };
            return (fill with { IntermediateStops = RibbonGradientStops.WithHardTransitions(stops) }, midpoint);
        }
        return null;
    }

    private static void PaintOrbRow(Key key, Span<int> row, int y, RibbonFill fill, double midpoint)
    {
        double verticalPosition = y / (key.Height - 1d);
        double curveDepth = .32 * Math.Min(midpoint, 1 - midpoint);
        for (int x = 0; x < (key.Width + 1) / 2; x++)
        {
            // Lower the sides of the highlight and anchor both ends of the ramp.
            double fromCenter = 1 - 2 * x / (key.Width - 1d);
            double crease = midpoint + curveDepth * fromCenter * fromCenter;
            double position = verticalPosition < crease ? verticalPosition * midpoint / crease
                : midpoint + (verticalPosition - crease) * (1 - midpoint) / (1 - crease);
            int pixel = EdgePixel(key, x, y, RibbonFillColors.At(fill, position));
            row[x] = pixel;
            row[key.Width - 1 - x] = pixel;
        }
    }

    private static int Premultiply(Color color) => PackPixel(color.A,
        (int)Math.Round(color.R * color.A / 255d),
        (int)Math.Round(color.G * color.A / 255d),
        (int)Math.Round(color.B * color.A / 255d));

    private static int EdgePixel(Key key, int x, int y, Color fill)
    {
        bool square = y < key.Height / 2 ? key.SquareTop : key.SquareBottom;
        int radius = square ? 0 : key.Radius;
        double outer = Coverage(x, y, key.Width, key.Height, radius);
        double inner = key.Stroke == 0 ? outer : InsetCoverage(x, y, key, radius, key.Stroke);
        double interior = key.HighlightWidth == 0 ? inner : InsetCoverage(x, y, key, radius, key.Stroke + key.HighlightWidth);
        if (key.OpaqueWindowEdge)
        {
            if (outer < WindowEdgeCoverage) return 0;
            // The native region makes the outer edge binary. Retain the
            // relative ink coverage within each included pixel so the edit
            // background cannot show through the outer side of its stroke.
            inner /= outer;
            interior /= outer;
            outer = 1;
        }
        double fillCoverage = interior * fill.A / 255d;
        double borderCoverage = (outer - inner) * key.Border.A / 255d;
        // Disjoint bands share the same samples. Compositing separate
        // antialiased bitmaps would let the highlight dilute the outer ink.
        var highlight = key.Highlight;
        if (inner > interior && key.Lighting.Rim is { } rim)
        {
            int light = Math.Min(x, y), shade = Math.Min(key.Width - 1 - x, key.Height - 1 - y);
            highlight = key.Lighting.Bevel ? light <= shade ? rim.Start : rim.End :
                RibbonFillColors.At(rim, y / (double)Math.Max(1, key.Height - 1));
        }
        double highlightCoverage = (inner - interior) * highlight.A / 255d;
        return PackPixel(Math.Clamp((int)Math.Round(255 * (fillCoverage + borderCoverage + highlightCoverage)), 0, 255),
            Math.Clamp((int)Math.Round(fill.R * fillCoverage + key.Border.R * borderCoverage + highlight.R * highlightCoverage), 0, 255),
            Math.Clamp((int)Math.Round(fill.G * fillCoverage + key.Border.G * borderCoverage + highlight.G * highlightCoverage), 0, 255),
            Math.Clamp((int)Math.Round(fill.B * fillCoverage + key.Border.B * borderCoverage + highlight.B * highlightCoverage), 0, 255));
    }

    private static double InsetCoverage(int x, int y, Key key, int radius, int inset) =>
        Coverage(x - inset, y - inset, key.Width - 2 * inset, key.Height - 2 * inset, Math.Max(0, radius - inset));

    // Format32bppPArgb stores premultiplied BGRA bytes in a little-endian int.
    private static int PackPixel(int alpha, int red, int green, int blue) => (alpha << 24) | (red << 16) | (green << 8) | blue;

    // Opaque HWNDs occupy only fully covered pixels. The layered frame behind
    // them supplies partial edge coverage without blending it against fake white.
    internal static Region CreateOpaqueRegion(Size size, int radius, bool squareTop = false) => CreateRegion(size, radius, minimumCoverage: 1, squareTop);

    // Standalone editors own both the native window shape and the painted border.
    internal static Region CreateWindowRegion(Size size, int radius) => CreateRegion(size, radius, WindowEdgeCoverage);

    internal static int FitNativeBorderRadius(int radius, Size frameInset)
    {
        radius = Math.Min(radius, 3 * Math.Min(frameInset.Width, frameInset.Height));
        // The first pixel in the native interior must be fully inside the
        // inner arc of the one-pixel stroke. Farther pixels have more room.
        while (radius > 1 && CornerCoverage(frameInset.Width - 1, frameInset.Height - 1, radius - 1) < 1)
            radius--;
        return radius;
    }

    private static Region CreateRegion(Size size, int radius, double minimumCoverage, bool squareTop = false)
    {
        var region = new Region();
        region.MakeEmpty();
        if (size.Width <= 0 || size.Height <= 0) return region;
        radius = Math.Clamp(radius, 0, Math.Min(size.Width, size.Height) / 2);
        if (squareTop && radius > 0) region.Union(new Rectangle(0, 0, size.Width, radius));
        if (size.Height > 2 * radius)
            region.Union(new Rectangle(0, radius, size.Width, size.Height - 2 * radius));
        for (int y = 0; y < radius; y++)
        {
            int inset = 0;
            while (inset < radius && Coverage(inset, y, size.Width, size.Height, radius) < minimumCoverage) inset++;
            if (size.Width > 2 * inset)
            {
                if (!squareTop) region.Union(new Rectangle(inset, y, size.Width - 2 * inset, 1));
                region.Union(new Rectangle(inset, size.Height - 1 - y, size.Width - 2 * inset, 1));
            }
        }
        return region;
    }
    internal static double Coverage(int x, int y, int width, int height, int radius)
    {
        if (x < 0 || y < 0 || x >= width || y >= height)
            return 0;
        x = Math.Min(x, width - 1 - x);
        y = Math.Min(y, height - 1 - y);
        return CornerCoverage(x, y, radius);
    }

    private static double CornerCoverage(int x, int y, int radius)
    {
        if (x >= radius || y >= radius) return 1;
        int inside = 0;
        const int samples = 4;
        for (int sy = 0; sy < samples; sy++)
            for (int sx = 0; sx < samples; sx++)
            {
                double dx = radius - (x + (sx + .5) / samples), dy = radius - (y + (sy + .5) / samples);
                if (dx * dx + dy * dy <= radius * radius)
                    inside++;
            }
        return (double)inside / (samples * samples);
    }
    public void Dispose()
    {
        foreach (var bitmap in _cache.Values)
            bitmap.Dispose();
        _cache.Clear();
        _order.Clear();
    }
}
