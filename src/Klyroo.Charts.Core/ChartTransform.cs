using Klyroo.Charts.Internal;

namespace Klyroo.Charts;

/// <summary>A value of one of several measures of a row, made by <see cref="ChartTransform.Fold"/>.</summary>
/// <typeparam name="T">The type of the row.</typeparam>
/// <param name="Row">The row.</param>
/// <param name="Series">The name of the measure.</param>
/// <param name="Value">Its value in the row.</param>
public sealed record ChartFold<T>(T Row, string Series, double? Value);

/// <summary>An interval and the rows in it, made by <see cref="ChartTransform.Bin"/>.</summary>
/// <typeparam name="T">The type of the rows.</typeparam>
/// <param name="From">The start of the interval, which it includes.</param>
/// <param name="To">The end of the interval, which only the last one includes.</param>
/// <param name="Rows">The rows whose value is in it.</param>
public sealed record ChartBin<T>(double From, double To, IReadOnlyList<T> Rows)
{
    /// <summary>The number of rows.</summary>
    public int Count => Rows.Count;
}

/// <summary>A place on a computed line or curve.</summary>
/// <param name="X">The position.</param>
/// <param name="Y">The value.</param>
public readonly record struct ChartXY(double X, double Y);

/// <summary>A straight line fitted to values, made by <see cref="ChartTransform.LinearRegression"/>.</summary>
/// <param name="Slope">How much the value changes for one unit of x.</param>
/// <param name="Intercept">The value at zero.</param>
/// <param name="RSquared">The share of the variation the line accounts for, from 0 to 1.</param>
/// <param name="Points">The two ends of the line, for a <see cref="Mark.LineY"/> mark.</param>
public sealed record ChartRegression(double Slope, double Intercept, double RSquared, IReadOnlyList<ChartXY> Points);

/// <summary>A step of a waterfall, made by <see cref="ChartTransform.Waterfall"/>.</summary>
/// <param name="Name">The name of the step.</param>
/// <param name="From">The running total before it, or zero for the final total.</param>
/// <param name="To">The running total after it.</param>
/// <param name="Kind">Whether it adds, takes away or is the total.</param>
public sealed record ChartWaterfallStep(string Name, double From, double To, ChartWaterfallKind Kind);

/// <summary>What a step of a waterfall does.</summary>
public enum ChartWaterfallKind
{
    /// <summary>Adds to the running total.</summary>
    Increase,
    /// <summary>Takes from the running total.</summary>
    Decrease,
    /// <summary>The final total.</summary>
    Total,
}

/// <summary>Turns rows into the rows a mark needs. Each is a plain function over your data: it can run in a query handler, be cached, or be tested alone.</summary>
public static class ChartTransform
{
    /// <summary>Turns several measures of a row into series: one result per row and measure, for <c>ColorBy = f =&gt; f.Series</c>.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="measures">The name of each measure and how to read it.</param>
    public static IReadOnlyList<ChartFold<T>> Fold<T>(IEnumerable<T> rows, params ReadOnlySpan<(string Series, Func<T, double?> Value)> measures)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var all = rows as IReadOnlyCollection<T> ?? [.. rows];
        var result = new List<ChartFold<T>>(all.Count * measures.Length);
        foreach (var (series, value) in measures) result.AddRange(all.Select(row => new ChartFold<T>(row, series, value(row))));
        return result;
    }

    /// <summary>Counts values by intervals of a round size, for a histogram. An interval with no row is kept, so a hole in the data shows.</summary>
    /// <param name="rows">The rows. One whose value is not finite is left out.</param>
    /// <param name="value">The value of a row.</param>
    /// <param name="count">About how many intervals to make. By default the number of rows decides (Sturges).</param>
    public static IReadOnlyList<ChartBin<T>> Bin<T>(IEnumerable<T> rows, Func<T, double> value, int? count = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(value);
        if (count is < 1) throw new ArgumentOutOfRangeException(nameof(count), count, "A histogram has at least one interval.");
        var known = rows.Select(r => (Row: r, Value: value(r))).Where(r => double.IsFinite(r.Value)).ToList();
        if (known.Count == 0) return [];
        double min = known.Min(r => r.Value), max = known.Max(r => r.Value);
        if (min == max) return [new(min - 0.5, max + 0.5, known.Select(r => r.Row).ToList())];
        var step = TickMath.Step(max - min, count ?? (int)Math.Ceiling(Math.Log2(known.Count) + 1));
        var decimals = TickMath.Decimals(step);
        var first = Math.Floor(min / step + 1e-9);
        var bins = Enumerable.Range(0, Math.Max(1, (int)(Math.Ceiling(max / step - 1e-9) - first))).Select(_ => new List<T>()).ToList();
        foreach (var (row, v) in known) bins[Math.Clamp((int)Math.Floor(v / step - first + 1e-9), 0, bins.Count - 1)].Add(row);
        return bins.Select((b, i) => new ChartBin<T>(Math.Round((first + i) * step, decimals), Math.Round((first + i + 1) * step, decimals), b)).ToList();
    }

    /// <summary>The mean of each value and of the ones before it. The first values, which have too few before them, are null.</summary>
    /// <param name="rows">The rows, in order.</param>
    /// <param name="value">The value of a row. A missing one leaves the mean of the others.</param>
    /// <param name="window">How many values each mean covers.</param>
    /// <returns>Each row with its mean.</returns>
    public static IReadOnlyList<(T Row, double? Mean)> MovingAverage<T>(IEnumerable<T> rows, Func<T, double?> value, int window)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfLessThan(window, 1);
        var all = rows.Select(r => (Row: r, Value: value(r))).ToList();
        var result = new List<(T, double?)>(all.Count);
        for (var i = 0; i < all.Count; i++)
        {
            double sum = 0;
            var count = 0;
            for (var j = Math.Max(0, i - window + 1); j <= i; j++)
            {
                if (all[j].Value is not { } v || !double.IsFinite(v)) continue;
                sum += v;
                count++;
            }
            result.Add((all[i].Row, i < window - 1 || count == 0 ? null : sum / count));
        }
        return result;
    }

    /// <summary>The straight line closest to the values (least squares), or null with fewer than two positions.</summary>
    /// <param name="rows">The rows. One with a value that is not finite is left out.</param>
    /// <param name="x">The position of a row.</param>
    /// <param name="y">The value of a row.</param>
    public static ChartRegression? LinearRegression<T>(IEnumerable<T> rows, Func<T, double> x, Func<T, double> y)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        var known = rows.Select(r => (X: x(r), Y: y(r))).Where(p => double.IsFinite(p.X) && double.IsFinite(p.Y)).ToList();
        if (known.Count < 2) return null;
        double mx = known.Average(p => p.X), my = known.Average(p => p.Y);
        double sxx = known.Sum(p => (p.X - mx) * (p.X - mx)), sxy = known.Sum(p => (p.X - mx) * (p.Y - my)), syy = known.Sum(p => (p.Y - my) * (p.Y - my));
        if (sxx == 0) return null;
        double slope = sxy / sxx, intercept = my - slope * mx, min = known.Min(p => p.X), max = known.Max(p => p.X);
        return new(slope, intercept, syy == 0 ? 1 : sxy * sxy / (sxx * syy), [new(min, intercept + slope * min), new(max, intercept + slope * max)]);
    }

    /// <summary>A smooth curve of where values are (a kernel density), for an area mark. The surface under it is 1.</summary>
    /// <param name="values">The values. One that is not finite is left out.</param>
    /// <param name="points">How many places of the curve to compute.</param>
    /// <param name="bandwidth">How far a value spreads. By default the spread of the values decides (Silverman).</param>
    public static IReadOnlyList<ChartXY> Density(IEnumerable<double> values, int points = 100, double? bandwidth = null)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentOutOfRangeException.ThrowIfLessThan(points, 2);
        if (bandwidth is <= 0) throw new ArgumentOutOfRangeException(nameof(bandwidth), bandwidth, "The bandwidth is above zero.");
        var sorted = values.Where(double.IsFinite).Order().ToArray();
        if (sorted.Length == 0) return [];
        var mean = sorted.Average();
        var deviation = Math.Sqrt(sorted.Sum(v => (v - mean) * (v - mean)) / Math.Max(1, sorted.Length - 1));
        var spread = (Quantile(sorted, 0.75) - Quantile(sorted, 0.25)) / 1.34;
        var narrow = spread > 0 ? Math.Min(spread, deviation) : deviation;
        var h = bandwidth ?? (narrow > 0 ? 0.9 * narrow * Math.Pow(sorted.Length, -0.2) : 1);
        double from = sorted[0] - 3 * h, step = (sorted[^1] + 3 * h - from) / (points - 1), scale = 1 / (sorted.Length * h * Math.Sqrt(2 * Math.PI));
        return Enumerable.Range(0, points).Select(i =>
        {
            var at = from + i * step;
            return new ChartXY(at, scale * sorted.Sum(v => Math.Exp(-0.5 * (at - v) / h * ((at - v) / h))));
        }).ToList();
    }

    /// <summary>The value below which a share of the values are, between the two closest ones when it falls between them.</summary>
    /// <param name="sorted">The values in ascending order.</param>
    /// <param name="share">The share, from 0 to 1: 0.5 for the median.</param>
    public static double Quantile(IReadOnlyList<double> sorted, double share)
    {
        ArgumentNullException.ThrowIfNull(sorted);
        if (sorted.Count == 0) return double.NaN;
        var at = (sorted.Count - 1) * Math.Clamp(share, 0, 1);
        var low = (int)Math.Floor(at);
        return low + 1 < sorted.Count ? sorted[low] + (at - low) * (sorted[low + 1] - sorted[low]) : sorted[low];
    }

    /// <summary>Changes one after the other and their total, for a bar mark with <c>From = s =&gt; s.From</c> and <c>ColorBy = s =&gt; s.Kind.ToString()</c>.</summary>
    /// <param name="rows">The changes, in order.</param>
    /// <param name="name">The name of a change.</param>
    /// <param name="change">What it adds, or takes away when negative.</param>
    /// <param name="total">The name of a last step from zero to the total, or null for none.</param>
    public static IReadOnlyList<ChartWaterfallStep> Waterfall<T>(IEnumerable<T> rows, Func<T, string> name, Func<T, double> change, string? total = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(change);
        var steps = new List<ChartWaterfallStep>();
        double at = 0;
        foreach (var row in rows)
        {
            var by = change(row);
            steps.Add(new(name(row), at, at + by, by < 0 ? ChartWaterfallKind.Decrease : ChartWaterfallKind.Increase));
            at += by;
        }
        if (total is not null) steps.Add(new(total, 0, at, ChartWaterfallKind.Total));
        return steps;
    }

    /// <summary>
    /// Keeps the rows that carry the shape of a long series (largest triangle three buckets): its peaks and its dips stay. Use it before a line mark over many
    /// thousands of rows, one series at a time: a screen has fewer pixels than that, and every shape costs the browser time.
    /// </summary>
    /// <param name="rows">The rows, in the order of <paramref name="x"/>.</param>
    /// <param name="x">The position of a row.</param>
    /// <param name="y">The value of a row, a finite number.</param>
    /// <param name="count">How many rows to keep, 3 or more. About one per two pixels of width is enough.</param>
    public static IReadOnlyList<T> Downsample<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, double> y, int count)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 3);
        var all = rows as IReadOnlyList<T> ?? [.. rows];
        if (all.Count <= count) return all;
        var kept = new List<T>(count) { all[0] };
        var size = (all.Count - 2) / (double)(count - 2);
        var last = 0;
        for (var i = 0; i < count - 2; i++)
        {
            int from = (int)(i * size) + 1, to = (int)((i + 1) * size) + 1, end = Math.Min((int)((i + 2) * size) + 1, all.Count);
            double nx = 0, ny = 0;
            for (var j = to; j < end; j++)
            {
                nx += x(all[j]).Number;
                ny += y(all[j]);
            }
            nx /= end - to;
            ny /= end - to;
            double ax = x(all[last]).Number, ay = y(all[last]), largest = -1;
            var best = from;
            for (var j = from; j < to; j++)
            {
                var area = Math.Abs((ax - nx) * (y(all[j]) - ay) - (ax - x(all[j]).Number) * (ny - ay));
                if (area > largest) (largest, best) = (area, j);
            }
            kept.Add(all[best]);
            last = best;
        }
        kept.Add(all[^1]);
        return kept;
    }
}
