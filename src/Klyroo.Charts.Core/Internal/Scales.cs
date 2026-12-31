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
    public double Step => Length / Math.Max(1, categories.Count);
    public override double Band => point ? 0 : Step * (1 - _padding);
    public override double? At(ChartValue value) => _slots.TryGetValue(value, out var slot) ? Start + (slot + 0.5) * (End - Start) / categories.Count : null;
    // A number that is a category is a name (a year, a store): it has no thousands separator.
    public override string Text(ChartValue value) => Axis.Custom(value, Culture) ?? value.ToText(value.Kind == ChartValueKind.Number ? "0.###" : null, Culture);
    public override IReadOnlyList<AxisTick> Ticks(int count) => categories.Select(c => new AxisTick(At(c)!.Value, Text(c), false)).ToList();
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

    public override double Band => _gap <= 0 || _kind is not (ChartScale.Linear or ChartScale.Time) ? 0 : _gap / (_max - _min) * Length * (1 - Math.Clamp(Axis.Padding ?? 0.28, 0, 0.95));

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
        return Start + part * (End - Start);
    }

    public override IReadOnlyList<AxisTick> Ticks(int count)
    {
        if (_kind == ChartScale.Time)
        {
            var (from, to) = (new DateTime((long)Math.Clamp(_min, 0, DateTime.MaxValue.Ticks)), new DateTime((long)Math.Clamp(_max, 0, DateTime.MaxValue.Ticks)));
            return TickMath.Time(from, to, count, Culture).Select(t => new AxisTick(At(t.Time.Ticks)!.Value, Axis.Custom(ChartValue.Of(t.Time), Culture) ?? t.Label, false)).ToList();
        }
        var values = _kind switch
        {
            ChartScale.Log => TickMath.Log(_min, _max, count),
            ChartScale.Symlog => TickMath.Symlog(_min, _max, count) ?? Spread(TickMath.Linear(_low, _high, count).Select(w => Round(Math.Sign(w) * (Math.Exp(Math.Abs(w)) - 1)))),
            ChartScale.Sqrt => Spread(TickMath.Linear(_low, _high, count).Select(w => Round(Math.Sign(w) * w * w))),
            _ => TickMath.Linear(_min, _max, count),
        };
        var format = _kind == ChartScale.Linear && values.Count > 1 ? "N" + TickMath.Decimals(TickMath.Step(_max - _min, count)) : null;
        return values.Select(v => new AxisTick(At(v)!.Value, Axis.Custom(v, Culture) ?? ChartValue.Of(v).ToText(format, Culture), v == 0)).ToList();
    }

    // Even steps of a warped scale fall on odd values: keep one or two figures, and drop what leaves the scale or repeats.
    private List<double> Spread(IEnumerable<double> values) => values.Where(v => v >= _min && v <= _max).Distinct().ToList();

    private static double Round(double v)
    {
        if (v == 0) return 0;
        var power = Math.Pow(10, Math.Floor(Math.Log10(Math.Abs(v))));
        return Math.Round(v / power) * power;
    }
}
