using System.Drawing.Imaging;
using Svg;

namespace RibbonKit.WinForms.Imaging;

internal sealed partial class SvgAsset
{
    internal int[]? CreateAdaptivePixels(Size size, Color background)
    {
        var xml = Source.StartsWith("stock:", StringComparison.Ordinal) ? StockIcons.Read(Source[6..]) : Source;
        var drawing = SvgDocument.FromSvg<SvgDocument>(xml);
        drawing.Ppi = 96;
        drawing.Width = drawing.Height = new SvgUnit(SvgUnitType.Percentage, 100);
        var layers = new List<(SvgVisualElement Element, bool Stroke, Color Color)>();
        foreach (var node in Walk(drawing).Skip(1))
        {
            if (node is SvgTitle or SvgDescription) continue;
            if (node is SvgGroup group && group.Opacity == 1) continue;
            if (node is not (SvgPath or SvgRectangle or SvgCircle or SvgEllipse or SvgLine or SvgPolyline or SvgPolygon)) return null;
            var shape = (SvgVisualElement)node;
            if (!AddPaint(shape, shape.Fill, stroke: false) || !AddPaint(shape, shape.Stroke, stroke: true) || layers.Count > 24)
                return null;
        }

        foreach (var (element, stroke, _) in layers)
            if (stroke) element.Stroke = SvgPaintServer.None;
            else element.Fill = SvgPaintServer.None;

        using var mask = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
        var result = new int[size.Width * size.Height];
        foreach (var (element, stroke, color) in layers)
        {
            if (stroke) element.Stroke = new SvgColourServer(color);
            else element.Fill = new SvgColourServer(color);
            using (var graphics = Graphics.FromImage(mask))
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                drawing.Draw(graphics, size);
            }
            QuickAccessIconEffects.CompositeLayer(result, QuickAccessIconEffects.ReadPixels(mask), color, background);
            if (stroke) element.Stroke = SvgPaintServer.None;
            else element.Fill = SvgPaintServer.None;
        }
        return result;

        bool AddPaint(SvgVisualElement shape, SvgPaintServer paint, bool stroke)
        {
            if (paint == SvgPaintServer.None) return true;
            if (paint is SvgColourServer solid)
            {
                if (solid.Colour.A > 0) layers.Add((shape, stroke, solid.Colour));
                return true;
            }
            if (paint is null || paint == SvgPaintServer.NotSet)
            {
                if (!stroke && shape is not SvgLine) layers.Add((shape, false, Color.Black));
                return true;
            }
            if (paint.ToString() == "currentColor" && shape.Color is SvgColourServer current)
            {
                if (current.Colour.A > 0) layers.Add((shape, stroke, current.Colour));
                return true;
            }
            return false;
        }
    }
}
