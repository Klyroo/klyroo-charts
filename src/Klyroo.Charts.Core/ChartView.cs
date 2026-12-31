namespace Klyroo.Charts;

/// <summary>The directions a reader can zoom or select in: see <see cref="ChartDefinition.Zoom"/> and <see cref="ChartDefinition.Brush"/>.</summary>
[Flags]
public enum ChartAxes
{
    /// <summary>None.</summary>
    None = 0,
    /// <summary>From left to right.</summary>
    X = 1,
    /// <summary>From top to bottom.</summary>
    Y = 2,
    /// <summary>Both.</summary>
    XY = X | Y,
}

/// <summary>A part of an axis, in values of the data.</summary>
/// <param name="From">The first value. On a scale of categories, the first category.</param>
/// <param name="To">The last value. On a scale of categories, the last category, which is in the range too.</param>
public sealed record ChartRange(ChartValue From, ChartValue To)
{
    /// <summary>On a scale of categories, those in the range, in the order of the axis. The chart fills it: a range you write needs only its two ends.</summary>
    public IReadOnlyList<ChartValue> Values { get; init; } = [];

    /// <summary>Whether a value is in the range, ends included. On a scale of categories it is known for a range that comes from a chart.</summary>
    /// <param name="value">The value, as the mark reads it.</param>
    public bool Contains(ChartValue value)
    {
        if (value.IsNone) return false;
        if (value == From || value == To) return true;
        if (Values.Count > 0) return Values.Contains(value);
        return value.Kind != ChartValueKind.Category && value.Kind == From.Kind && value.Kind == To.Kind
            && value.Number >= Math.Min(From.Number, To.Number) && value.Number <= Math.Max(From.Number, To.Number);
    }

    /// <summary>Two ranges with the same ends are the same.</summary>
    public bool Equals(ChartRange? other) => other is not null && From == other.From && To == other.To;

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(From, To);
}

/// <summary>The part of a chart that shows. An axis without a range shows all its values.</summary>
public sealed record ChartViewport
{
    /// <summary>The part of the x axis.</summary>
    public ChartRange? X { get; init; }
    /// <summary>The part of the y axis.</summary>
    public ChartRange? Y { get; init; }
    /// <summary>The part of the second y axis.</summary>
    public ChartRange? Y2 { get; init; }
}

/// <summary>What a reader selected by drawing a rectangle over a chart, in values of the data. An axis the chart does not brush has no range.</summary>
public sealed record ChartBrush
{
    /// <summary>The selected part of the x axis.</summary>
    public ChartRange? X { get; init; }
    /// <summary>The selected part of the y axis.</summary>
    public ChartRange? Y { get; init; }
    /// <summary>The same part, read on the second y axis.</summary>
    public ChartRange? Y2 { get; init; }
    /// <summary>The panel the selection is in, for a chart cut with <see cref="ChartMark{T}.FacetBy"/>. No value is every panel.</summary>
    public ChartValue Facet { get; init; }
}
