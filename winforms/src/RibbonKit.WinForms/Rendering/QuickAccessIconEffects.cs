using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RibbonKit.WinForms;

internal static class QuickAccessIconEffects
{
    private static readonly ConditionalWeakTable<RibbonSvgIcon, Dictionary<(Size Size, Color Background), int[]?>> AdaptivePalettes = new();

    internal static void Draw(RibbonPaintContext context, IRibbonIcon? icon, Action<RibbonPaintContext> draw)
    {
        var mode = context.QuickAccessIconAppearance;
        if (context.Bounds.Width <= 0 || context.Bounds.Height <= 0 ||
            mode == RibbonQuickAccessIconAppearance.AdaptiveColor && icon is null)
        {
            draw(context);
            return;
        }

        if (mode == RibbonQuickAccessIconAppearance.AdaptiveColor && icon is RibbonSvgIcon { UseForegroundColor: false } svg)
        {
            var key = (context.Bounds.Size, context.QuickAccessIconBackground);
            var cache = AdaptivePalettes.GetOrCreateValue(svg);
            int[]? adapted;
            lock (cache)
            {
                if (!cache.TryGetValue(key, out adapted))
                {
                    adapted = svg.CreateAdaptivePixels(key.Size, key.QuickAccessIconBackground);
                    if (cache.Count >= 8) cache.Remove(cache.Keys.First());
                    cache.Add(key, adapted);
                }
            }
            if (adapted is null) draw(context);
            else
            {
                using var adaptive = new Bitmap(context.Bounds.Width, context.Bounds.Height, PixelFormat.Format32bppArgb);
                WritePixels(adaptive, adapted);
                context.Graphics.DrawImageUnscaled(adaptive, context.Bounds.Location);
            }
            return;
        }

        int glow = mode == RibbonQuickAccessIconAppearance.ColorWithGlow ? Math.Max(1, (int)Math.Round(2 * context.DeviceDpi / 96d)) : 0;
        var bounds = Rectangle.Inflate(context.Bounds, glow, glow);
        using var image = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
        image.SetResolution(context.DeviceDpi, context.DeviceDpi);
        using (var graphics = Graphics.FromImage(image))
            draw(context with { Graphics = graphics, Bounds = new Rectangle(glow, glow, context.Bounds.Width, context.Bounds.Height) });
        var pixels = ReadPixels(image);
        if (glow > 0)
        {
            using var halo = new Bitmap(image.Width, image.Height, PixelFormat.Format32bppArgb);
            WritePixels(halo, Glow(pixels, image.Width, image.Height, glow));
            context.Graphics.DrawImageUnscaled(halo, bounds.Location);
        }
        else
        {
            if (mode == RibbonQuickAccessIconAppearance.AdaptiveColor)
                AdaptFlatIcon(pixels, context.QuickAccessIconBackground);
            else
            {
                int rgb = (mode == RibbonQuickAccessIconAppearance.WhiteOverlay ? Color.White : context.Theme.Foreground).ToArgb() & 0x00FFFFFF;
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = (pixels[i] & unchecked((int)0xFF000000)) | rgb;
            }
            WritePixels(image, pixels);
        }
        context.Graphics.DrawImageUnscaled(image, bounds.Location);
    }

    // IRibbonIcon can draw without exposing individual shapes. Preserve its
    // alpha and use one result per visible source color in the rendered icon.
    private static void AdaptFlatIcon(int[] pixels, Color background)
    {
        var palette = new Dictionary<int, Color>();
        for (int i = 0; i < pixels.Length; i++)
        {
            int alpha = Alpha(pixels[i]);
            if (alpha == 0) continue;
            int rgb = pixels[i] | unchecked((int)0xFF000000);
            if (!palette.TryGetValue(rgb, out var color))
                palette.Add(rgb, color = ChooseColor(Color.FromArgb(rgb), background));
            pixels[i] = Color.FromArgb((alpha * color.A + 127) / 255, color).ToArgb();
        }
    }

    internal static void CompositeLayer(int[] image, int[] layer, Color source, Color background)
    {
        // Estimate what this layer actually overlaps before touching any pixels.
        var samples = new Dictionary<int, int>();
        for (int i = 0; i < image.Length; i++)
        {
            int coverage = Alpha(layer[i]);
            if (coverage == 0) continue;
            int backdrop = Mix(background, Color.FromArgb(image[i]), Alpha(image[i]) / 255d).ToArgb();
            samples[backdrop] = samples.GetValueOrDefault(backdrop) + coverage;
        }
        if (samples.Count == 0) return;
        var ink = ChooseColor(source, Color.FromArgb(samples.MaxBy(sample => sample.Value).Key));
        bool cutout = ink.A < source.A;
        for (int i = 0; i < image.Length; i++)
        {
            double coverage = Alpha(layer[i]) / 255d;
            if (coverage == 0) continue;
            var earlier = Color.FromArgb(image[i]);
            double below = earlier.A / 255d * (cutout ? 1 - coverage : 1);
            double above = coverage * ink.A / Math.Max(1, (int)source.A);
            double combined = above + below * (1 - above);
            if (combined > 0)
                image[i] = Color.FromArgb((int)Math.Round(255 * combined), Mix(earlier, ink, above / combined)).ToArgb();
        }
    }

    private static Color ChooseColor(Color source, Color background)
    {
        const double targetContrast = 3;
        double Score(Color ink)
        {
            double a = Luminance(Mix(background, ink, source.A / 255d)), b = Luminance(background);
            return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
        }
        if (Score(source) >= targetContrast) return source;
        var best = Score(Color.White) >= Score(Color.Black) ? Color.White : Color.Black;
        int spread = Math.Max(source.R, Math.Max(source.G, source.B)) - Math.Min(source.R, Math.Min(source.G, source.B));
        if (spread > 24)
            for (int step = 1; step <= 24; step++)
            {
                var light = Mix(source, Color.White, step / 24d);
                var dark = Mix(source, Color.Black, step / 24d);
                double lightScore = Score(light), darkScore = Score(dark);
                if (Math.Max(lightScore, darkScore) < targetContrast) continue;
                best = lightScore >= darkScore ? light : dark;
                break;
            }
        return best.ToArgb() == Color.Black.ToArgb() && (source.R != 0 || source.G != 0 || source.B != 0)
            ? Color.FromArgb((int)Math.Round(source.A * .25), source) : Color.FromArgb(source.A, best);
    }

    private static Color Mix(Color first, Color second, double amount)
    {
        int Channel(int a, int b) => (int)Math.Round(a + (b - a) * amount);
        return Color.FromArgb(Channel(first.R, second.R), Channel(first.G, second.G), Channel(first.B, second.B));
    }

    private static double Luminance(Color color)
    {
        static double Linear(int channel)
        {
            double value = channel / 255d;
            return value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4);
        }
        return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
    }

    private static int[] Glow(int[] pixels, int width, int height, int radius)
    {
        var blurred = new int[pixels.Length];
        int weight = (radius + 1) * (radius + 1);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            for (int dx = Math.Max(-radius, -x); dx <= Math.Min(radius, width - 1 - x); dx++)
                blurred[y * width + x] += Alpha(pixels[y * width + x + dx]) * (radius + 1 - Math.Abs(dx));

        var result = new int[pixels.Length];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int alpha = 0;
            for (int dy = Math.Max(-radius, -y); dy <= Math.Min(radius, height - 1 - y); dy++)
                alpha += blurred[(y + dy) * width + x] * (radius + 1 - Math.Abs(dy));
            result[y * width + x] = (Math.Min(255, 2 * alpha / (weight * weight)) << 24) | 0xFFFFFF;
        }
        return result;
    }

    private static int Alpha(int pixel) => (int)((uint)pixel >> 24);

    internal static int[] ReadPixels(Bitmap bitmap)
    {
        var pixels = new int[bitmap.Width * bitmap.Height];
        var data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < bitmap.Height; y++)
                Marshal.Copy(data.Scan0 + data.Stride * y, pixels, y * bitmap.Width, bitmap.Width);
        }
        finally { bitmap.UnlockBits(data); }
        return pixels;
    }

    private static void WritePixels(Bitmap bitmap, int[] pixels)
    {
        var data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < bitmap.Height; y++)
                Marshal.Copy(pixels, y * bitmap.Width, data.Scan0 + data.Stride * y, bitmap.Width);
        }
        finally { bitmap.UnlockBits(data); }
    }
}
