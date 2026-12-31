using System.Globalization;

namespace Klyroo.Charts.Internal;

/// <summary>A series as the marks draw it: its name (null when the chart does not name one), its color, its slot, and whether it differs by more than its color.</summary>
internal readonly record struct SeriesLook(string? Name, ChartColor Color, int Slot, bool Patterns)
{
    /// <summary>The texture of a fill, 0 for none.</summary>
    public int Texture => Name is null ? 0 : Mark % 4;
    /// <summary>The slot a dash and the symbols of a line come from: that of the first series without patterns.</summary>
    public int Mark => Patterns ? Slot : 0;
}

/// <summary>Gives each series its color, and each number of a color channel its own.</summary>
internal sealed class ColorBook
{
    private readonly ChartColorScale _scale;
    private readonly CultureInfo _culture;
    private readonly IReadOnlyCollection<string> _hidden;
    private readonly bool _patterns;
    private readonly Dictionary<string, int> _slots = new(StringComparer.Ordinal);
    private readonly List<(string Name, ChartColor? Own, ChartLegendShape Shape, bool Used, IReadOnlyList<float>? Dash, ChartYAxis Axis)> _series = [];
    private readonly HashSet<ChartColor>[] _axes = [[], []];
    private double _min = double.PositiveInfinity, _max = double.NegativeInfinity;

    public ColorBook(ChartColorScale scale, CultureInfo culture, IReadOnlyCollection<string> hidden, bool patterns)
    {
        _scale = scale;
        _culture = culture;
        _hidden = hidden;
        _patterns = patterns || scale.Patterns;
        foreach (var value in scale.Domain ?? []) Slot(NameOf(value), null, ChartLegendShape.Fill, false);
    }

    /// <summary>The vertical axis of the mark that asks for its colors.</summary>
    public ChartYAxis Axis { get; set; }

    public bool Patterns => _patterns;
    public bool HasNumbers => _max >= _min;
    public string Label => _scale.Label ?? "";

    public SeriesLook Series(string name, ChartColor? own, ChartLegendShape shape)
    {
        var slot = Slot(name, own, shape, true);
        _axes[(int)Axis].Add(ColorOf(slot));
        return new(name, ColorOf(slot), slot, _patterns);
    }

    /// <summary>The dash a line sets itself, for its entry in the legend.</summary>
    public void Dash(int slot, IReadOnlyList<float> dash) => _series[slot] = _series[slot] with { Dash = _series[slot].Dash ?? dash };

    /// <summary>The look of a mark that names no series.</summary>
    public SeriesLook Plain(ChartColor? own)
    {
        _axes[(int)Axis].Add(own ?? Palette(0));
        return new(null, own ?? Palette(0), 0, _patterns);
    }

    /// <summary>The color all that is read on an axis shares, for the texts of the axis; null when it has several. A hex value may be too light for a text.</summary>
    public ChartColor? Only(ChartYAxis axis) => _axes[(int)axis] is { Count: 1 } one && !HasNumbers && one.First() is { IsHexValue: false } color ? color : (ChartColor?)null;

    public bool Hidden(string? name) => name is not null && _hidden.Contains(name);

    public string Text(ChartValue value) => value.ToText(value.Kind == ChartValueKind.Number ? _scale.Format : null, _culture);

    /// <summary>The name of a series. A number that names one (a year) has no thousands separator.</summary>
    public string NameOf(ChartValue value) => value.ToText(value.Kind == ChartValueKind.Number ? _scale.Format ?? "0.###" : _scale.Format, _culture);

    public void AddNumber(double value)
    {
        if (!double.IsFinite(value)) return;
        _min = Math.Min(_min, value);
        _max = Math.Max(_max, value);
    }

    public ChartColor Number(double value)
    {
        var (min, max) = Bounds;
        // The low end stays apart from the page, so an item with the lowest value is still seen.
        const double floor = 0.12;
        if (_scale.Middle is { } middle)
        {
            var reach = Math.Max(Math.Abs(max - middle), Math.Abs(min - middle));
            var part = reach == 0 ? 0 : Math.Clamp(Math.Abs(value - middle) / reach, 0, 1);
            return (value < middle ? _scale.Low : _scale.High).WithStrength(floor / 2 + part * (1 - floor / 2));
        }
        return _scale.High.WithStrength(floor + (max == min ? 1 : Math.Clamp((value - min) / (max - min), 0, 1)) * (1 - floor));
    }

    public ChartColorLegend? NumberLegend()
    {
        if (!HasNumbers) return null;
        var (min, max) = Bounds;
        return new(_scale.Label, Text(min), Text(max), Enumerable.Range(0, 9).Select(i => Number(min + (max - min) * i / 8)).ToList());
    }

    public List<ChartLegendItem> Legend(ChartTexts texts) =>
        _series.Select((s, i) => (s, i)).Where(p => p.s.Used).Select(p => new ChartLegendItem(p.s.Name, ColorOf(p.i), p.i, p.s.Shape, _hidden.Contains(p.s.Name))
        {
            Dash = p.s.Dash,
            Patterns = _patterns,
            Axis = p.s.Axis,
            Text = p.s.Axis == ChartYAxis.Secondary ? string.Format(_culture, texts.SecondarySeries, p.s.Name) : p.s.Name,
        }).ToList();

    private (double Min, double Max) Bounds => (_scale.Min ?? _min, _scale.Max ?? _max);

    private int Slot(string name, ChartColor? own, ChartLegendShape shape, bool used)
    {
        if (!_slots.TryGetValue(name, out var slot))
        {
            _slots[name] = slot = _series.Count;
            _series.Add((name, own, shape, used, null, Axis));
        }
        else if (used)
        {
            var known = _series[slot];
            _series[slot] = (name, known.Own ?? own, known.Used ? known.Shape : shape, true, known.Dash, known.Used ? known.Axis : Axis);
        }
        return slot;
    }

    private ChartColor ColorOf(int slot) => _series[slot].Own ?? Palette(slot);

    private ChartColor Palette(int slot)
    {
        var palette = _scale.Palette is { Count: > 0 } own ? own : ChartColor.Palette;
        return palette[slot % palette.Count];
    }
}
