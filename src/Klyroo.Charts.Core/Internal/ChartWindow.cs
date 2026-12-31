namespace Klyroo.Charts.Internal;

/// <summary>The part of an axis on screen, from 0 to 1, from left to right or from top to bottom whatever way the axis runs, and the smallest part it can show.</summary>
internal readonly record struct ChartWindow(double From, double To, double Least)
{
    public static ChartWindow Of(PlacedScale scale) => scale.Flipped ? new(1 - scale.To, 1 - scale.From, scale.Least) : new(scale.From, scale.To, scale.Least);

    /// <summary>Zooms in by a factor, around a place that stays under the pointer.</summary>
    public ChartWindow Zoom(double factor, double around) => Grip(factor, around, around);

    /// <summary>Zooms in by a factor, with what is at one place carried to another: what two fingers do.</summary>
    public ChartWindow Grip(double factor, double start, double end)
    {
        var size = Math.Clamp((To - From) / factor, Least, 1);
        return Clamp(From + start * (To - From) - end * size, size);
    }

    /// <summary>Moves by a share of what shows.</summary>
    public ChartWindow Pan(double share) => Clamp(From + share * (To - From), To - From);

    private ChartWindow Clamp(double from, double size)
    {
        from = Math.Clamp(from, 0, 1 - size);
        return this with { From = from, To = from + size };
    }
}

// What a renderer needs to zoom and select: places as values, and gestures as ranges.
internal static class ChartWindows
{
    /// <summary>The range an axis shows in a window, or null for all of it.</summary>
    public static ChartRange? RangeOf(PlacedScale scale, ChartWindow window)
    {
        var (from, to) = scale.Flipped ? (1 - window.To, 1 - window.From) : (window.From, window.To);
        (from, to) = scale.Fit(from, to);
        return from <= 1e-9 && to >= 1 - 1e-9 ? null : scale.Between(from, to);
    }

    /// <summary>The range between two places, which can be outside the plot.</summary>
    public static ChartRange Between(PlacedScale scale, double a, double b)
    {
        double low = Math.Min(scale.Start, scale.End), high = Math.Max(scale.Start, scale.End);
        double from = scale.PartAt(Math.Clamp(a, low, high)), to = scale.PartAt(Math.Clamp(b, low, high));
        return scale.Between(Math.Clamp(Math.Min(from, to), 0, 1), Math.Clamp(Math.Max(from, to), 0, 1));
    }

    /// <summary>The places of a range, cut at the sides of the plot, or null when none of it shows.</summary>
    public static (double Low, double High)? PlaceOf(PlacedScale scale, ChartRange range)
    {
        if (scale.Parts(range) is not { } parts) return null;
        double from = Math.Max(parts.From, scale.From), to = Math.Min(parts.To, scale.To);
        if (from > to) return null;
        double a = scale.Place(from), b = scale.Place(to);
        return (Math.Min(a, b), Math.Max(a, b));
    }
}
