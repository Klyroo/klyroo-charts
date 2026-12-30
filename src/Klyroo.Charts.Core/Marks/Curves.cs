namespace Klyroo.Charts;

/// <summary>The shape of a line between two values.</summary>
public enum ChartCurve
{
    /// <summary>Straight.</summary>
    Linear,
    /// <summary>Smooth, and never above or below the values it joins.</summary>
    Monotone,
    /// <summary>Flat, with the change half way between two values.</summary>
    Step,
    /// <summary>Flat until the next value: the value holds until it changes.</summary>
    StepAfter,
    /// <summary>Flat from the value before: the value was reached at the start of the interval.</summary>
    StepBefore,
}

/// <summary>How the series of a bar or area mark share a position.</summary>
public enum ChartArrange
{
    /// <summary>Stacked, or drawn from <c>From</c> when the mark has one.</summary>
    Auto,
    /// <summary>On top of one another.</summary>
    Stack,
    /// <summary>On top of one another, as shares of their total.</summary>
    Normalize,
    /// <summary>Stacked around the middle, as a stream. For areas.</summary>
    Center,
    /// <summary>Side by side. For bars.</summary>
    Group,
    /// <summary>Each from zero, over one another.</summary>
    Overlap,
}

internal static class Curves
{
    /// <summary>Adds a line through the points. It starts a new outline, or goes on from the last point.</summary>
    public static void Trace(ChartPath path, IReadOnlyList<(double X, double Y)> points, ChartCurve curve, bool move)
    {
        if (points.Count == 0) return;
        _ = move ? path.MoveTo(points[0].X, points[0].Y) : path.LineTo(points[0].X, points[0].Y);
        if (curve == ChartCurve.Monotone && points.Count > 2 && Ordered(points))
        {
            Monotone(path, points);
            return;
        }
        for (var i = 1; i < points.Count; i++)
        {
            var (x0, y0) = points[i - 1];
            var (x1, y1) = points[i];
            switch (curve)
            {
                case ChartCurve.Step: path.LineTo((x0 + x1) / 2, y0).LineTo((x0 + x1) / 2, y1); break;
                case ChartCurve.StepAfter: path.LineTo(x1, y0); break;
                case ChartCurve.StepBefore: path.LineTo(x0, y1); break;
            }
            path.LineTo(x1, y1);
        }
    }

    // Both directions: the lower edge of an area runs back from right to left.
    private static bool Ordered(IReadOnlyList<(double X, double Y)> p)
    {
        var sign = Math.Sign(p[1].X - p[0].X);
        for (var i = 1; i < p.Count; i++) if (sign == 0 || Math.Sign(p[i].X - p[i - 1].X) != sign) return false;
        return true;
    }

    // Fritsch and Carlson: tangents that keep the curve between the values it joins.
    private static void Monotone(ChartPath path, IReadOnlyList<(double X, double Y)> p)
    {
        var n = p.Count;
        var slope = new double[n - 1];
        for (var i = 0; i < n - 1; i++) slope[i] = (p[i + 1].Y - p[i].Y) / (p[i + 1].X - p[i].X);
        var tangent = new double[n];
        for (var i = 1; i < n - 1; i++)
        {
            double h0 = Math.Abs(p[i].X - p[i - 1].X), h1 = Math.Abs(p[i + 1].X - p[i].X);
            var mean = (slope[i - 1] * h1 + slope[i] * h0) / (h0 + h1);
            tangent[i] = slope[i - 1] * slope[i] <= 0 ? 0 : Math.Sign(mean) * Math.Min(Math.Abs(mean), 2 * Math.Min(Math.Abs(slope[i - 1]), Math.Abs(slope[i])));
        }
        tangent[0] = End(slope[0], tangent[1]);
        tangent[^1] = End(slope[^1], tangent[^2]);
        for (var i = 0; i < n - 1; i++)
        {
            var third = (p[i + 1].X - p[i].X) / 3;
            path.CurveTo(p[i].X + third, p[i].Y + third * tangent[i], p[i + 1].X - third, p[i + 1].Y - third * tangent[i + 1], p[i + 1].X, p[i + 1].Y);
        }

        static double End(double slope, double next)
        {
            var t = (3 * slope - next) / 2;
            return t * slope <= 0 ? 0 : Math.Abs(t) > 3 * Math.Abs(slope) ? 3 * slope : t;
        }
    }
}
