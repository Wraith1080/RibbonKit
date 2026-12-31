using System.Collections;

namespace RibbonKit.WinForms;

/// <summary>A color at a normalized intermediate position in a ribbon fill. A stop collection validates positions.</summary>
public readonly record struct RibbonGradientStop(double Offset, Color Color);

/// <summary>Chooses a fill's device-bounds gradient axis.</summary>
public enum RibbonGradientDirection
{
    /// <summary>Runs from the top to the bottom.</summary>
    Vertical,
    /// <summary>Runs from the left to the right.</summary>
    Horizontal
}

/// <summary>An immutable, structurally equal snapshot of intermediate gradient stops, excluding the fill's Start/End endpoints.</summary>
public sealed class RibbonGradientStops : IReadOnlyList<RibbonGradientStop>, IEquatable<RibbonGradientStops>
{
    private readonly RibbonGradientStop[] _stops;
    /// <summary>Copies stops whose finite offsets must increase strictly between zero and one. An empty sequence retains a two-stop fill.</summary>
    public RibbonGradientStops(IEnumerable<RibbonGradientStop> stops) : this(stops, false) { }
    private RibbonGradientStops(IEnumerable<RibbonGradientStop> stops, bool allowHardTransitions)
    {
        ArgumentNullException.ThrowIfNull(stops);
        _stops = stops.ToArray(); double previous = 0;
        foreach (var stop in _stops)
        {
            if (!double.IsFinite(stop.Offset) || stop.Offset <= 0 || stop.Offset >= 1 || stop.Offset < previous || (!allowHardTransitions && stop.Offset == previous))
                throw new ArgumentOutOfRangeException(nameof(stops), "Intermediate offsets must be finite, strictly increasing and between zero and one.");
            previous = stop.Offset;
        }
    }
    /// <summary>Copies finite, nondecreasing intermediate offsets strictly between zero and one. At a repeated offset, the first color ends the preceding ramp and the last starts the following ramp. Sampling exactly at the offset uses the last color. No epsilon spacing is introduced.</summary>
    public static RibbonGradientStops WithHardTransitions(IEnumerable<RibbonGradientStop> stops) => new(stops, true);
    /// <summary>Gets the number of intermediate stops.</summary>
    public int Count => _stops.Length;
    /// <summary>Gets an immutable stop by index.</summary>
    public RibbonGradientStop this[int index] => _stops[index];
    /// <summary>Enumerates the copied stops without exposing the backing array.</summary>
    public IEnumerator<RibbonGradientStop> GetEnumerator() => ((IEnumerable<RibbonGradientStop>)_stops).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    /// <summary>Compares stop positions and colors by value.</summary>
    public bool Equals(RibbonGradientStops? other) => other is not null && _stops.AsSpan().SequenceEqual(other._stops);
    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is RibbonGradientStops other && Equals(other);
    /// <inheritdoc />
    public override int GetHashCode() { var hash = new HashCode(); foreach (var stop in _stops) hash.Add(stop); return hash.ToHashCode(); }
}

internal static class RibbonFillColors
{
    private static double Linear(byte value)
    {
        double channel = value / 255d;
        return channel <= .04045 ? channel / 12.92 : Math.Pow((channel + .055) / 1.055, 2.4);
    }
    internal static double RelativeLuminance(Color color) => .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
    internal static Color LimitLuminance(Color color, double limit)
    {
        double luminance = RelativeLuminance(color);
        if (luminance <= limit) return color;
        int Scale(byte value)
        {
            double channel = Linear(value) * limit / luminance;
            return (int)Math.Round(255 * (channel <= .0031308 ? 12.92 * channel : 1.055 * Math.Pow(channel, 1 / 2.4) - .055));
        }
        return Color.FromArgb(color.A, Scale(color.R), Scale(color.G), Scale(color.B));
    }
    internal static bool IsOpaque(RibbonFill fill) => fill.Start.A == 255 && fill.End.A == 255 && (fill.IntermediateStops is null || fill.IntermediateStops.All(s => s.Color.A == 255));
    internal static bool IsSolid(RibbonFill fill) => fill.Start.ToArgb() == fill.End.ToArgb() && (fill.IntermediateStops is null || fill.IntermediateStops.All(s => s.Color.ToArgb() == fill.Start.ToArgb()));
    internal static RibbonFill Map(RibbonFill fill, Func<Color, Color> map) => fill with
    {
        Start = map(fill.Start), End = map(fill.End),
        IntermediateStops = fill.IntermediateStops is { } stops ? RibbonGradientStops.WithHardTransitions(stops.Select(s => s with { Color = map(s.Color) })) : null
    };
    internal static Color At(RibbonFill fill, double position)
    {
        double left = 0; var start = fill.Start;
        if (fill.IntermediateStops is { } stops)
            foreach (var stop in stops)
            {
                if (position < stop.Offset) return Mix(start, stop.Color, (position - left) / (stop.Offset - left));
                left = stop.Offset; start = stop.Color;
            }
        return Mix(start, fill.End, (position - left) / (1 - left));
    }
    private static Color Mix(Color start, Color end, double t)
    {
        t = Math.Clamp(t, 0, 1);
        int Part(int from, int to) => (int)Math.Round(from + (to - from) * t);
        return Color.FromArgb(Part(start.A, end.A), Part(start.R, end.R), Part(start.G, end.G), Part(start.B, end.B));
    }
}
