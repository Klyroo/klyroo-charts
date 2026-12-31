using System.Globalization;

namespace Klyroo.Charts.Internal;

/// <summary>Round values for the ticks of a scale.</summary>
internal static class TickMath
{
    /// <summary>The step of 1, 2 or 5 times a power of ten that cuts a span in about <paramref name="count"/> parts.</summary>
    public static double Step(double span, int count)
    {
        var raw = span / Math.Max(1, count);
        var power = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var error = raw / power;
        return power * (error >= Math.Sqrt(50) ? 10 : error >= Math.Sqrt(10) ? 5 : error >= Math.Sqrt(2) ? 2 : 1);
    }

    public static int Decimals(double step) => Math.Clamp(-(int)Math.Floor(Math.Log10(step) + 1e-9), 0, 15);

    public static List<double> Linear(double min, double max, int count)
    {
        var ticks = new List<double>();
        if (!(max > min)) return [min];
        var step = Step(max - min, count);
        if (!(step > 0) || !double.IsFinite(step)) return [min, max];
        var decimals = Decimals(step);
        var first = Math.Ceiling(min / step - 1e-9);
        for (var i = 0; i < 1000; i++)
        {
            var value = (first + i) * step;
            if (value > max + step * 1e-9) break;
            ticks.Add(decimals > 0 ? Math.Round(value, decimals) : value);
        }
        return ticks;
    }

    /// <summary>Powers of ten, with 2 and 5 times each when there are few of them.</summary>
    public static List<double> Log(double min, double max, int count)
    {
        var ticks = new List<double>();
        int from = (int)Math.Floor(Math.Log10(min) + 1e-9), to = (int)Math.Ceiling(Math.Log10(max) - 1e-9);
        var decades = Math.Max(1, to - from);
        var stride = Math.Max(1, (int)Math.Ceiling(decades / (double)Math.Max(1, count)));
        double[] inside = decades * 3 <= count + 2 ? [1, 2, 5] : [1];
        for (var e = from; e <= to; e += stride)
        {
            foreach (var m in inside)
            {
                var value = m * Math.Pow(10, e);
                if (value >= min * (1 - 1e-9) && value <= max * (1 + 1e-9)) ticks.Add(value);
            }
        }
        // Less than a decade, with no power of ten in it: even steps read better than nothing.
        return ticks.Count >= 2 ? ticks : Linear(min, max, count);
    }

    /// <summary>Zero and powers of ten on both sides of it, or null when the scale holds too few of them to be read.</summary>
    public static List<double>? Symlog(double min, double max, int count)
    {
        static int Decades(double end) => end >= 10 ? (int)Math.Floor(Math.Log10(end) + 1e-9) : 0;
        int up = Decades(max), down = Decades(-min);
        var stride = Math.Max(1, (int)Math.Ceiling((up + down) / (double)Math.Max(1, count)));
        var ticks = new List<double>();
        for (var e = down / stride * stride; e > 0; e -= stride) ticks.Add(-Math.Pow(10, e));
        if (min <= 0 && max >= 0) ticks.Add(0);
        for (var e = stride; e <= up; e += stride) ticks.Add(Math.Pow(10, e));
        ticks.RemoveAll(v => v < min || v > max);
        return ticks.Count >= 3 ? ticks : null;
    }

    private enum Unit { Second, Minute, Hour, Day, Week, Month, Year }

    private static readonly (Unit Unit, int Count, double Ticks)[] TimeSteps =
    [
        (Unit.Second, 1, TimeSpan.TicksPerSecond), (Unit.Second, 5, 5d * TimeSpan.TicksPerSecond), (Unit.Second, 15, 15d * TimeSpan.TicksPerSecond), (Unit.Second, 30, 30d * TimeSpan.TicksPerSecond),
        (Unit.Minute, 1, TimeSpan.TicksPerMinute), (Unit.Minute, 5, 5d * TimeSpan.TicksPerMinute), (Unit.Minute, 15, 15d * TimeSpan.TicksPerMinute), (Unit.Minute, 30, 30d * TimeSpan.TicksPerMinute),
        (Unit.Hour, 1, TimeSpan.TicksPerHour), (Unit.Hour, 3, 3d * TimeSpan.TicksPerHour), (Unit.Hour, 6, 6d * TimeSpan.TicksPerHour), (Unit.Hour, 12, 12d * TimeSpan.TicksPerHour),
        (Unit.Day, 1, TimeSpan.TicksPerDay), (Unit.Day, 2, 2d * TimeSpan.TicksPerDay), (Unit.Week, 1, 7d * TimeSpan.TicksPerDay),
        (Unit.Month, 1, 30.4 * TimeSpan.TicksPerDay), (Unit.Month, 3, 91.3 * TimeSpan.TicksPerDay), (Unit.Month, 6, 182.6 * TimeSpan.TicksPerDay),
    ];

    /// <summary>
    /// Times on whole units, each with the label that says what changes from the one before. A first time that is <paramref name="dated"/> says its day too, for a zoom that leaves
    /// no other on the axis.
    /// </summary>
    public static List<(DateTime Time, string Label)> Time(DateTime min, DateTime max, int count, CultureInfo culture, bool dated = false)
    {
        var span = (double)(max.Ticks - min.Ticks);
        if (span <= 0) return [(min, min.ToString(min.TimeOfDay == TimeSpan.Zero ? "d" : "g", culture))];
        var target = span / Math.Max(1, count);
        const double year = 365.25 * TimeSpan.TicksPerDay;
        Unit unit;
        int every;
        if (target > 0.75 * year)
        {
            unit = Unit.Year;
            every = (int)Math.Max(1, Step(span / year, count));
        }
        else if (target < 0.7 * TimeSpan.TicksPerSecond)
        {
            var step = Math.Max(1, Step(span, count));
            var format = "ss" + culture.NumberFormat.NumberDecimalSeparator + "fff";
            var parts = new List<(DateTime, string)>();
            for (var t = Math.Ceiling(min.Ticks / step) * step; t <= max.Ticks; t += step) parts.Add((new DateTime((long)t), new DateTime((long)t).ToString(format, culture)));
            return parts;
        }
        else
        {
            var best = TimeSteps.MinBy(s => Math.Abs(Math.Log(s.Ticks / target)));
            (unit, every) = (best.Unit, best.Count);
        }

        var times = new List<DateTime>();
        var at = Floor(min, unit, every, culture);
        for (var i = 0; i < 1000 && at <= max; i++)
        {
            if (at >= min) times.Add(at);
            if (Next(at, unit, every) is not { } next) break;
            at = next;
        }
        var labels = new List<(DateTime, string)>(times.Count);
        for (var i = 0; i < times.Count; i++) labels.Add((times[i], Label(times[i], i == 0 ? null : times[i - 1], unit, culture)));
        if (dated && labels.Count > 0 && unit <= Unit.Hour && times[0].TimeOfDay != TimeSpan.Zero) labels[0] = (times[0], Day(times[0], culture) + " " + labels[0].Item2);
        return labels;
    }

    private static DateTime Floor(DateTime t, Unit unit, int every, CultureInfo culture)
    {
        switch (unit)
        {
            case Unit.Second: return new DateTime(t.Ticks - t.Ticks % (every * TimeSpan.TicksPerSecond));
            case Unit.Minute: return new DateTime(t.Ticks - t.Ticks % (every * TimeSpan.TicksPerMinute));
            case Unit.Hour: return new DateTime(t.Ticks - t.Ticks % (every * TimeSpan.TicksPerHour));
            case Unit.Day: return new DateTime(t.Ticks - t.Ticks % (every * TimeSpan.TicksPerDay));
            case Unit.Week:
                var back = ((int)t.DayOfWeek - (int)culture.DateTimeFormat.FirstDayOfWeek + 7) % 7;
                return t.Date.Ticks >= back * TimeSpan.TicksPerDay ? t.Date.AddDays(-back) : DateTime.MinValue;
            case Unit.Month: return new DateTime(t.Year, (t.Month - 1) / every * every + 1, 1);
            default: return new DateTime(Math.Max(1, t.Year / every * every), 1, 1);
        }
    }

    private static DateTime? Next(DateTime t, Unit unit, int every)
    {
        try
        {
            return unit switch
            {
                Unit.Second => t.AddSeconds(every),
                Unit.Minute => t.AddMinutes(every),
                Unit.Hour => t.AddHours(every),
                Unit.Day => t.AddDays(every),
                Unit.Week => t.AddDays(7),
                Unit.Month => t.AddMonths(every),
                // The first tick of a scale that starts in year 1 is year 1: the next one is a multiple of the step again.
                _ => new DateTime(t.Year / every * every + every, 1, 1),
            };
        }
        catch (ArgumentOutOfRangeException)
        {
            // Past the last date .NET can hold: there is no further tick.
            return null;
        }
    }

    // "MMMM d" or "d MMMM", with the short name of the month.
    private static string Day(DateTime t, CultureInfo culture) => t.ToString(culture.DateTimeFormat.MonthDayPattern.Replace("MMMM", "MMM", StringComparison.Ordinal), culture);

    private static string Label(DateTime t, DateTime? before, Unit unit, CultureInfo culture)
    {
        return unit switch
        {
            Unit.Second => t.ToString("T", culture),
            Unit.Minute or Unit.Hour => t.TimeOfDay == TimeSpan.Zero ? Day(t, culture) : t.ToString("t", culture),
            Unit.Day or Unit.Week => Day(t, culture),
            Unit.Month => before is null ? t.ToString("MMM yyyy", culture) : before.Value.Year != t.Year ? t.ToString("yyyy", culture) : t.ToString("MMM", culture),
            _ => t.ToString("yyyy", culture),
        };
    }
}
