using System.Globalization;

namespace Klyroo.Charts.Internal;

internal readonly record struct AxisTick(double Position, string Label, bool Zero);

/// <summary>What the marks ask of an axis while they read their rows, before any size is known.</summary>
internal sealed class Domain(ChartAxis axis, string name)
{
    private readonly List<ChartValue> _values = [];
    private readonly HashSet<ChartValue> _seen = [];
    private readonly List<ChartValue> _references = [];

    public bool Any => _values.Count > 0;

    /// <summary>The categories in the order of the whole data, when the values come panel by panel.</summary>
    public Domain? Order { get; init; }

    /// <summary>Where a value comes among those of the axis.</summary>
    public double Rank(ChartValue value) => value.Kind == ChartValueKind.Category ? _values.IndexOf(value) : value.Number;

    /// <summary>A mark needs a width per value: bars, boxes and cells.</summary>
    public bool Bands { get; set; }
    /// <summary>A mark is read from zero.</summary>
    public bool FromZero { get; set; }
    /// <summary>The space between bands when the axis does not set one.</summary>
    public double Padding { get; set; } = 0.28;

    public void Add(ChartValue value)
    {
        if (!value.IsNone && _seen.Add(value)) _values.Add(value);
    }

    /// <summary>A value that is not data (a target): a scale of numbers or dates stretches to it, a scale of categories does not gain one.</summary>
    public void AddReference(ChartValue value)
    {
        if (!value.IsNone) _references.Add(value);
    }

    /// <summary>How the values are written when the axis does not say.</summary>
    public string? Format { get; set; }

    public PlacedScale Place(CultureInfo culture)
    {
        var kind = axis.Scale;
        if (Format is not null && axis.Format is null && axis.Formatter is null) axis = axis with { Format = Format };
        bool numbers = _values.Exists(v => v.Kind == ChartValueKind.Number), times = _values.Exists(v => v.Kind == ChartValueKind.Time), texts = _values.Exists(v => v.Kind == ChartValueKind.Category);
        if (kind == ChartScale.Auto)
        {
            if (Bands || axis.Domain is not null) kind = ChartScale.Band;
            else if (texts) kind = ChartScale.Point;
            else if (numbers && times) throw new InvalidOperationException($"The {name} axis receives numbers and dates: give every mark the same kind of value, or set its Scale to Band or Point.");
            else kind = times ? ChartScale.Time : ChartScale.Linear;
        }
        if (kind is ChartScale.Band or ChartScale.Point)
        {
            var categories = axis.Domain is { } fixedOrder ? fixedOrder.Where(v => !v.IsNone).Distinct().ToList()
                : texts ? Order is { } order ? _values.OrderBy(order._values.IndexOf).ToList() : _values
                : _values.Order().ToList();
            return new DiscreteScale(axis, culture, categories, kind == ChartScale.Point, axis.Padding ?? Padding);
        }
        if (texts) throw new InvalidOperationException($"The {name} axis has a {kind} scale and receives a text ('{_values.First(v => v.Kind == ChartValueKind.Category)}'): use a number or a date, or set its Scale to Band or Point.");
        if (kind == ChartScale.Time && numbers) throw new InvalidOperationException($"The {name} axis has a Time scale and receives a number: use a date.");
        if (kind != ChartScale.Time && times) throw new InvalidOperationException($"The {name} axis has a {kind} scale and receives a date: set its Scale to Time.");
        var placed = kind == ChartScale.Time ? ChartValueKind.Time : ChartValueKind.Number;
        return new ContinuousScale(axis, culture, kind, _values.Select(v => v.Number).Order().ToList(), _references.Where(v => v.Kind == placed).Select(v => v.Number).ToList(), axis.Zero ?? FromZero, Bands);
    }
}

/// <summary>A scale whose values are known. The compiler gives it its range of pixels.</summary>
internal abstract class PlacedScale(ChartAxis axis, CultureInfo culture)
{
    public ChartAxis Axis => axis;
    protected CultureInfo Culture => culture;
    public double Start { get; private set; }
    public double End { get; private set; } = 1;
    public double Length => Math.Abs(End - Start);
    public abstract bool Discrete { get; }

    /// <summary>The part of the scale between its two ends of pixels, from 0 to 1: a zoom keeps the scale and changes what it shows.</summary>
    public double From { get; private set; }
    public double To { get; private set; } = 1;
    public bool Zoomed => From > 0 || To < 1;

    /// <summary>The smallest part a zoom can show.</summary>
    public abstract double Least { get; }

    /// <summary>Whether the scale runs against the pixels.</summary>
    public bool Flipped => End < Start;

    /// <summary>Where a value is on the whole scale, from 0 to 1, or null when the scale has no place for it.</summary>
    protected abstract double? PartOf(ChartValue value);

    /// <summary>The place of a part of the scale.</summary>
    public double Place(double part) => Start + (part - From) / (To - From) * (End - Start);

    /// <summary>The part of the scale at a place.</summary>
    public double PartAt(double place) => From + (End == Start ? 0 : (place - Start) / (End - Start)) * (To - From);

    /// <summary>The value at a place, or no value outside the plot.</summary>
    public ChartValue Invert(double place) => place < Math.Min(Start, End) - 1e-6 || place > Math.Max(Start, End) + 1e-6 ? default : PartAt(place) is >= -1e-9 and <= 1 + 1e-9 and var part ? ValueAt(Math.Clamp(part, 0, 1)) : default;

    protected abstract ChartValue ValueAt(double part);

    /// <summary>The ends of a range on the whole scale, or null when it has nothing in common with it.</summary>
    public abstract (double From, double To)? Parts(ChartRange range);

    /// <summary>Two parts as a range of values.</summary>
    public abstract ChartRange Between(double from, double to);

    /// <summary>The nearest window the scale can show.</summary>
    public virtual (double From, double To) Fit(double from, double to)
    {
        var size = Math.Clamp(to - from, Least, 1);
        from = Math.Clamp(from, 0, 1 - size);
        return (from, from + size);
    }

    public void Show(ChartRange? range)
    {
        if (range is null || Parts(range) is not { } parts) return;
        (From, To) = Fit(parts.From, parts.To);
    }

    public void Range(double start, double end) => (Start, End) = axis.Reverse ? (end, start) : (start, end);

    /// <summary>Where a value is, or null when the scale has no place for it.</summary>
    public abstract double? At(ChartValue value);
    /// <summary>The width a bar can take.</summary>
    public abstract double Band { get; }
    public abstract IReadOnlyList<AxisTick> Ticks(int count);
    public virtual string Text(ChartValue value) => axis.Text(value, culture);
}

internal sealed class DiscreteScale(ChartAxis axis, CultureInfo culture, List<ChartValue> categories, bool point, double padding) : PlacedScale(axis, culture)
{
    private readonly Dictionary<ChartValue, int> _slots = categories.Select((v, i) => (v, i)).ToDictionary(p => p.v, p => p.i);
    private readonly double _padding = Math.Clamp(padding, 0, 0.95);

    public override bool Discrete => true;
    public int Count => categories.Count;
    public double Step => Length / Math.Max(1, categories.Count) / (To - From);
    public override double Band => point ? 0 : Step * (1 - _padding);
    public override double Least => 1d / Math.Max(1, categories.Count);
    public override double? At(ChartValue value) => !_slots.TryGetValue(value, out var slot) ? null : Zoomed ? Place((slot + 0.5) / categories.Count) : Start + (slot + 0.5) * (End - Start) / categories.Count;
    protected override double? PartOf(ChartValue value) => _slots.TryGetValue(value, out var slot) ? (slot + 0.5) / categories.Count : null;
    protected override ChartValue ValueAt(double part) => categories.Count == 0 ? default : categories[Slot(part)];
    private int Slot(double part) => Math.Clamp((int)Math.Floor(part * categories.Count + 1e-9), 0, categories.Count - 1);

    public override (double From, double To)? Parts(ChartRange range)
    {
        // An end that is not a category of the axis any more is the end of the axis.
        bool from = _slots.TryGetValue(range.From, out var a), to = _slots.TryGetValue(range.To, out var b);
        if (!from && !to) return null;
        if (!from) a = 0;
        if (!to) b = categories.Count - 1;
        return ((double)Math.Min(a, b) / categories.Count, (Math.Max(a, b) + 1d) / categories.Count);
    }

    public override ChartRange Between(double from, double to)
    {
        if (categories.Count == 0) return new(default, default);
        var a = Slot(from);
        var b = Math.Clamp((int)Math.Ceiling(to * categories.Count - 1e-9) - 1, a, categories.Count - 1);
        return new(categories[a], categories[b]) { Values = categories.GetRange(a, b - a + 1) };
    }

    // Whole categories: a band cut in two is hard to read.
    public override (double From, double To) Fit(double from, double to)
    {
        var count = Math.Max(1, categories.Count);
        var size = Math.Clamp((int)Math.Round((to - from) * count, MidpointRounding.AwayFromZero), 1, count);
        var first = Math.Clamp((int)Math.Round(from * count, MidpointRounding.AwayFromZero), 0, count - size);
        return ((double)first / count, first + size == count ? 1 : (double)(first + size) / count);
    }
    // A number that is a category is a name (a year, a store): it has no thousands separator.
    public override string Text(ChartValue value) => Axis.Custom(value, Culture) ?? value.ToText(value.Kind == ChartValueKind.Number ? "0.###" : null, Culture);
    public override IReadOnlyList<AxisTick> Ticks(int count) => (Zoomed ? Between(From, To).Values : categories).Select(c => new AxisTick(At(c)!.Value, Text(c), false)).ToList();
}

internal sealed class ContinuousScale : PlacedScale
{
    private readonly ChartScale _kind;
    private readonly double _min, _max, _gap, _low, _high;

    public ContinuousScale(ChartAxis axis, CultureInfo culture, ChartScale kind, List<double> sorted, List<double> references, bool zero, bool bands) : base(axis, culture)
    {
        _kind = kind;
        if (kind == ChartScale.Log) sorted = sorted.Where(v => v > 0).ToList();
        double? fixedMin = Fixed(axis.Min), fixedMax = Fixed(axis.Max);
        if (kind == ChartScale.Log && (fixedMin <= 0 || fixedMax <= 0)) throw new InvalidOperationException("A Log scale has no place for zero or a negative number: set Min and Max above zero, or use a Symlog scale.");

        var empty = sorted.Count == 0;
        double min = empty ? kind == ChartScale.Log ? 1 : 0 : sorted[0], max = empty ? kind == ChartScale.Time ? TimeSpan.TicksPerDay : kind == ChartScale.Log ? 10 : 1 : sorted[^1];
        if (zero && kind is not (ChartScale.Log or ChartScale.Time)) (min, max) = (Math.Min(0, min), Math.Max(0, max));

        // Bars on a scale of numbers or dates are as wide as the two closest values allow, and the ends leave room for half of one.
        if (bands && !empty)
        {
            var gap = double.MaxValue;
            for (var i = 1; i < sorted.Count; i++) gap = Math.Min(gap, sorted[i] - sorted[i - 1]);
            if (gap == double.MaxValue) gap = kind == ChartScale.Time ? TimeSpan.TicksPerDay : 1;
            _gap = gap;
            if (kind is ChartScale.Linear or ChartScale.Time) (min, max) = (min - gap / 2, max + gap / 2);
        }

        foreach (var reference in references)
        {
            if (kind == ChartScale.Log && reference <= 0) continue;
            (min, max) = empty ? (reference, reference) : (Math.Min(min, reference), Math.Max(max, reference));
            empty = false;
        }
        min = fixedMin ?? min;
        max = fixedMax ?? max;
        if (min > max) (min, max) = (max, min);
        if (min == max)
        {
            // One value: it stands in the middle of the axis, or on its end when the scale starts at zero.
            var pad = kind == ChartScale.Time ? TimeSpan.TicksPerDay / 2d : min == 0 ? 1 : Math.Abs(min) * 0.1;
            if (kind == ChartScale.Log) (min, max) = (min / 10, max * 10);
            else (min, max) = (fixedMin ?? (min == 0 ? 0 : min - pad), fixedMax ?? max + pad);
            if (min == max) max = min + pad;
        }
        if ((axis.Nice ?? kind != ChartScale.Time) && !(bands && _gap > 0) && kind != ChartScale.Time)
        {
            if (kind == ChartScale.Log)
            {
                min = fixedMin ?? Math.Pow(10, Math.Floor(Math.Log10(min) + 1e-9));
                max = fixedMax ?? Math.Pow(10, Math.Ceiling(Math.Log10(max) - 1e-9));
                if (min == max) max = min * 10;
            }
            else
            {
                // Twice: rounding the ends out can call for a larger step.
                for (var i = 0; i < 2; i++)
                {
                    var step = TickMath.Step(max - min, axis.Ticks ?? 5);
                    min = fixedMin ?? Math.Floor(min / step + 1e-9) * step;
                    max = fixedMax ?? Math.Ceiling(max / step - 1e-9) * step;
                }
            }
        }
        (_min, _max) = (min, max);
        (_low, _high) = (Warp(min), Warp(max));
    }

    private double? Fixed(ChartValue value)
    {
        if (value.IsNone) return null;
        if (value.Kind != (_kind == ChartScale.Time ? ChartValueKind.Time : ChartValueKind.Number)) throw new InvalidOperationException($"Min and Max of an axis with a {_kind} scale are {(_kind == ChartScale.Time ? "dates" : "numbers")}, not '{value}'.");
        return value.Number;
    }

    private double Warp(double v) => _kind switch
    {
        ChartScale.Log => Math.Log10(v),
        ChartScale.Sqrt => Math.Sign(v) * Math.Sqrt(Math.Abs(v)),
        ChartScale.Symlog => Math.Sign(v) * Math.Log(1 + Math.Abs(v)),
        _ => v,
    };

    public override bool Discrete => false;

    private double Unwarp(double w) => _kind switch
    {
        ChartScale.Log => Math.Pow(10, w),
        ChartScale.Sqrt => Math.Sign(w) * w * w,
        ChartScale.Symlog => Math.Sign(w) * (Math.Exp(Math.Abs(w)) - 1),
        _ => w,
    };

    // Past this the drawing would need coordinates that a browser rounds.
    public override double Least => 1d / 2000;

    protected override double? PartOf(ChartValue value)
    {
        if (value.Kind != (_kind == ChartScale.Time ? ChartValueKind.Time : ChartValueKind.Number) || (_kind == ChartScale.Log && value.Number <= 0)) return null;
        return (Warp(value.Number) - _low) / (_high - _low);
    }

    protected override ChartValue ValueAt(double part)
    {
        // The value of a pixel, with no more figures than the pixel has: the ends of the scale are exact.
        if (part <= 0) return Of(_min);
        if (part >= 1) return Of(_max);
        double Raw(double at) => Unwarp(_low + Math.Clamp(at, 0, 1) * (_high - _low));
        var pixel = (To - From) / Math.Max(1, Length);
        double value = Raw(part), size = Math.Abs(Raw(part + pixel / 2) - Raw(part - pixel / 2));
        if (_kind == ChartScale.Time)
        {
            foreach (var unit in (ReadOnlySpan<long>)[TimeSpan.TicksPerDay, TimeSpan.TicksPerHour, TimeSpan.TicksPerMinute, TimeSpan.TicksPerSecond, TimeSpan.TicksPerMillisecond])
            {
                if (unit <= size) return Of(Math.Clamp(Math.Round(value / unit) * unit, _min, _max));
            }
            return Of(value);
        }
        if (!(size > 0)) return Of(value);
        var figures = -(int)Math.Floor(Math.Log10(size));
        var tidy = figures is >= 0 and <= 15 ? Math.Round(value, figures) : figures > 15 ? value : Math.Round(value / Math.Pow(10, -figures)) * Math.Pow(10, -figures);
        return Of(Math.Clamp(tidy, _min, _max));
    }

    private ChartValue Of(double value) => _kind == ChartScale.Time ? ChartValue.Of(new DateTime((long)Math.Clamp(value, 0, DateTime.MaxValue.Ticks))) : ChartValue.Of(value);

    public override (double From, double To)? Parts(ChartRange range)
    {
        if (PartOf(range.From) is not { } a || PartOf(range.To) is not { } b) return null;
        (a, b) = (Math.Min(a, b), Math.Max(a, b));
        return b < 0 || a > 1 ? null : (Math.Max(0, a), Math.Min(1, b));
    }

    public override ChartRange Between(double from, double to) => new(ValueAt(from), ValueAt(to));

    // The ends of what shows, for the ticks.
    private (double Min, double Max, double Low, double High) Seen()
    {
        if (!Zoomed) return (_min, _max, _low, _high);
        double low = _low + From * (_high - _low), high = _low + To * (_high - _low);
        return (Unwarp(low), Unwarp(high), low, high);
    }

    public override double Band => _gap <= 0 || _kind is not (ChartScale.Linear or ChartScale.Time) ? 0 : _gap / (_max - _min) / (To - From) * Length * (1 - Math.Clamp(Axis.Padding ?? 0.28, 0, 0.95));

    public override double? At(ChartValue value)
    {
        if (value.Kind != (_kind == ChartScale.Time ? ChartValueKind.Time : ChartValueKind.Number)) return null;
        return At(value.Number);
    }

    private double? At(double value)
    {
        if (_kind == ChartScale.Log && value <= 0) return null;
        // Far out of the plot is as good as just outside, and keeps the coordinates short.
        var part = Math.Clamp((Warp(value) - _low) / (_high - _low), -50, 50);
        return Zoomed ? Place(part) : Start + part * (End - Start);
    }

    public override IReadOnlyList<AxisTick> Ticks(int count)
    {
        var (min, max, low, high) = Seen();
        if (_kind == ChartScale.Time)
        {
            var (from, to) = (new DateTime((long)Math.Clamp(min, 0, DateTime.MaxValue.Ticks)), new DateTime((long)Math.Clamp(max, 0, DateTime.MaxValue.Ticks)));
            return TickMath.Time(from, to, count, Culture, Zoomed).Select(t => new AxisTick(At(t.Time.Ticks)!.Value, Axis.Custom(ChartValue.Of(t.Time), Culture) ?? t.Label, false)).ToList();
        }
        var values = _kind switch
        {
            ChartScale.Log => TickMath.Log(min, max, count),
            ChartScale.Symlog => TickMath.Symlog(min, max, count) ?? Spread(TickMath.Linear(low, high, count).Select(w => Round(Math.Sign(w) * (Math.Exp(Math.Abs(w)) - 1))), min, max),
            ChartScale.Sqrt => Spread(TickMath.Linear(low, high, count).Select(w => Round(Math.Sign(w) * w * w)), min, max),
            _ => TickMath.Linear(min, max, count),
        };
        var format = _kind == ChartScale.Linear && values.Count > 1 ? "N" + TickMath.Decimals(TickMath.Step(max - min, count)) : null;
        return values.Select(v => new AxisTick(At(v)!.Value, Axis.Custom(v, Culture) ?? ChartValue.Of(v).ToText(format, Culture), v == 0)).ToList();
    }

    // Even steps of a warped scale fall on odd values: keep one or two figures, and drop what leaves the scale or repeats.
    private static List<double> Spread(IEnumerable<double> values, double min, double max) => values.Where(v => v >= min && v <= max).Distinct().ToList();

    private static double Round(double v)
    {
        if (v == 0) return 0;
        var power = Math.Pow(10, Math.Floor(Math.Log10(Math.Abs(v))));
        return Math.Round(v / power) * power;
    }
}
