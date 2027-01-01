using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

internal sealed record RibbonLunaWindowSettings(Color Active, Color Inactive, RibbonFill Normal, RibbonFill Hot,
    RibbonFill Pressed, RibbonFill Close, RibbonFill CloseHot, RibbonFill ClosePressed)
{
    // The form and ribbon sample identical physical rows. Only the ribbon
    // offsets its canvas by the top rail and owns the lower bevel.
    internal void PaintBand(RibbonRenderer renderer, RibbonPaintContext c, RibbonFill fill, int topInset, bool lip)
    {
        var b = c.Bounds;
        renderer.PaintFill(c with { BackgroundBounds = b with { Y = b.Y - topInset, Height = b.Height + topInset } }, fill);
        if (!lip) return;
        int height = Math.Min(b.Height, RibbonLayoutEngine.Scale(2, c.DeviceDpi));
        var mode = c.Graphics.CompositingMode;
        try
        {
            c.Graphics.CompositingMode = CompositingMode.SourceOver;
            renderer.PaintFill(c with { Bounds = b with { Y = b.Bottom - height, Height = height } }, Lip);
        }
        finally { c.Graphics.CompositingMode = mode; }
    }

    private RibbonFill Lip { get; } = new(Color.FromArgb(0, 2, 36, 112), Color.FromArgb(175, 2, 36, 112))
        { IntermediateStops = new([new(.5, Color.FromArgb(56, 2, 36, 112))]) };
    internal RibbonFill Rim { get; } = new(Color.FromArgb(208, Color.White), Color.FromArgb(133, 5, 22, 67))
    {
        IntermediateStops = new([new(.33, Color.FromArgb(112, Color.White)), new(.48, Color.FromArgb(40, Color.White)),
            new(.60, Color.FromArgb(50, 13, 32, 80))])
    };
    internal RibbonFill BottomShade { get; } = new(Color.FromArgb(98, 2, 26, 75), Color.FromArgb(0, 6, 34, 85))
        { IntermediateStops = new([new(.5, Color.FromArgb(31, 6, 34, 85))]) };
    internal RibbonFill SideShade { get; } = new(Color.FromArgb(81, 4, 24, 67), Color.FromArgb(0, 4, 24, 67));
}

// Six small, form-owned face rasters. Glyphs remain independent of the paint
// cache so maximizing and restoring cannot leave a stale window command.
internal sealed class RibbonLunaCaptionRenderer(bool compact = false) : IDisposable
{
    private readonly Bitmap?[] _faces = new Bitmap[6];
    private (int Side, int Dpi, RibbonLunaWindowSettings Palette, RibbonCaptionButtonAppearanceSettings? Overrides) _key;

    internal void DrawInSlot(RibbonPaintContext c, RibbonLunaWindowSettings palette, int hit, bool restore)
    {
        var metrics = new RibbonLunaCaptionMetrics(c.DeviceDpi, Touch: false, Inset: 0);
        var face = metrics.Face(c.Bounds, close: false, rtl: c.RightToLeft);
        Draw(c.Graphics, face, palette, c.Theme.CaptionButtonAppearance, c.DeviceDpi, hit, restore, c.Hot, c.Pressed);
    }

    internal void Draw(Graphics graphics, Rectangle face, RibbonLunaWindowSettings palette, RibbonCaptionButtonAppearanceSettings? a,
        int dpi, int hit, bool restore, bool hot, bool pressed)
    {
        if (face.Width <= 0 || face.Height <= 0) return;
        bool close = hit == 20;
        int index = (close ? 3 : 0) + (pressed ? 2 : hot ? 1 : 0);
        var key = (face.Width, dpi, palette, a);
        if (_key != key)
        {
            Clear();
            _key = key;
        }
        var image = _faces[index] ??= CreateFace(face.Width, dpi, palette, a, close, hot, pressed);
        var saved = graphics.Save();
        try
        {
            graphics.SetClip(face, CombineMode.Intersect);
            graphics.CompositingMode = CompositingMode.SourceOver;
            graphics.DrawImageUnscaled(image, face.Location);
            var ink = close && hot ? a?.CloseHotGlyphColor : a?.GlyphColor;
            DrawGlyph(graphics, face, dpi, hit, restore, ink is { IsEmpty: false } color ? color : Color.White, a);
        }
        finally { graphics.Restore(saved); }
    }

    private static Bitmap CreateFace(int side, int dpi, RibbonLunaWindowSettings palette, RibbonCaptionButtonAppearanceSettings? a,
        bool close, bool hot, bool pressed)
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, dpi);
        var basis = close ? palette.Close : palette.Normal;
        var custom = close ? pressed ? a?.ClosePressedBackground : hot ? a?.CloseHoverBackground : null
            : pressed ? a?.PressedBackground : hot ? a?.HoverBackground : null;
        var fill = close ? pressed ? palette.ClosePressed : hot ? palette.CloseHot : basis
            : pressed ? palette.Pressed : hot ? palette.Hot : basis;
        int radius = Math.Min(side / 2, S(a?.CornerRadius ?? 2));
        int rim = Math.Max(1, S(1));
        int inset = Math.Min(side / 2, S(a?.StateInset ?? 0));
        var result = new Bitmap(side, side, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
        {
            double coverage = RoundedPainter.Coverage(x, y, side, side, radius);
            if (coverage <= 0) continue;
            int u = pressed ? side - 1 - x : x, v = pressed ? side - 1 - y : y;
            int right = side - 1 - u - rim, bottom = side - 1 - v - rim;
            double diagonal = (x + y + 1d) / (side * 2);
            int edge = Math.Min(Math.Min(x, y), Math.Min(side - 1 - x, side - 1 - y));
            var color = RibbonFillColors.At(edge < inset ? basis : fill, diagonal);
            if (edge >= inset && custom is { } authored)
                color = Over(RibbonFillColors.At(authored, ((authored.Direction == RibbonGradientDirection.Horizontal ? x : y) + .5) / side),
                    RibbonFillColors.At(basis, diagonal));
            if (edge < rim * 2) color = Over(RibbonFillColors.At(palette.Rim, pressed ? 1 - diagonal : diagonal), color);
            if (bottom < S(3)) color = Over(RibbonFillColors.At(palette.BottomShade, (bottom + .5) / S(3)), color);
            if (right < S(2)) color = Over(RibbonFillColors.At(palette.SideShade, (right + .5) / S(2)), color);
            // Fill over a continuous white base instead of stroking the rounded edge.
            double inner = RoundedPainter.Coverage(x - rim, y - rim, side - 2 * rim, side - 2 * rim, Math.Max(0, radius - rim));
            color = Over(Color.FromArgb((int)Math.Round(255 * inner), color), Color.White);
            result.SetPixel(x, y, Color.FromArgb((int)Math.Round(255 * coverage), color));
        }
        return result;

        static Color Over(Color front, Color back) => RibbonAccentStateSettings.Wash(front, back, 1).Start;
    }

    private void DrawGlyph(Graphics g, Rectangle face, int dpi, int hit, bool restore, Color color, RibbonCaptionButtonAppearanceSettings? a)
    {
        int S(double n) => RibbonLayoutEngine.Scale(n, dpi);
        int size = Math.Min(face.Width - 2 * S(2), S(a?.GlyphSize ?? (compact ? 12 : 16)));
        if (size < 2 || a?.GlyphStrokeWidth == 0) return;
        int x = face.Left + (face.Width - size) / 2, y = face.Top + (face.Height - size) / 2;
        int stroke = Math.Clamp(S(a?.GlyphStrokeWidth ?? (compact ? 1.5 : 1.8)), 1, size / 2);
        using var brush = new SolidBrush(color);
        if (hit == 20)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(color, Math.Min(size / 2f, (float)((a?.GlyphStrokeWidth ?? (compact ? 2.4 : 3.2)) * dpi / 96)));
            float pad = pen.Width / 2;
            float l = x + pad, t = y + pad, r = x + size - 1 - pad, b = y + size - 1 - pad;
            g.DrawLine(pen, l, t, r, b);
            g.DrawLine(pen, l, b, r, t);
            return;
        }
        g.SmoothingMode = SmoothingMode.None;
        int bar = Math.Min(size, S(compact ? 3 : 4));
        if (hit == 8) { g.FillRectangle(brush, x, y + size - bar, Math.Max(1, size - bar), bar); return; }
        int offset = restore ? Math.Min(S(a?.RestoreOffset ?? (compact ? 4 : 5)), size - 1) : 0;
        int side = size - offset;
        if (offset > 0)
        {
            g.FillRectangle(brush, x + offset, y, side, Math.Min(bar, side));
            g.FillRectangle(brush, x + size - stroke, y, stroke, side);
            g.FillRectangle(brush, x + side + 1, y + side - stroke, offset - 1, stroke);
        }
        var box = new Rectangle(x, y + offset, side, side);
        using var path = new GraphicsPath(FillMode.Alternate);
        path.AddRectangle(box);
        if (side > 2 * stroke && side > bar + stroke)
            path.AddRectangle(new Rectangle(x + stroke, box.Top + bar, side - stroke * 2, side - bar - stroke));
        g.FillPath(brush, path);
    }

    private void Clear()
    {
        foreach (var image in _faces) image?.Dispose();
        Array.Clear(_faces);
    }

    public void Dispose() => Clear();
}
