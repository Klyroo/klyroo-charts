using Klyroo.Charts.Internal;

namespace Klyroo.Charts;

/// <summary>One layer of a chart: rows, and how each becomes a shape. Create marks with <see cref="Mark"/> and set their options with <c>with { ... }</c>.</summary>
public abstract record ChartMark
{
    private protected ChartMark() { }

    /// <summary>The name of the layer in the drawing, for styles and tests.</summary>
    public string? Id { get; init; }

    /// <summary>The name of the series the mark draws, in the legend, the tooltip and the data table. Not used when the mark gets its series from its rows (<c>ColorBy</c>).</summary>
    public string? Label { get; init; }

    /// <summary>The color of the mark. Defaults to the palette of the chart, in the order of the series.</summary>
    public ChartColor? Color { get; init; }

    /// <summary>
    /// The vertical axis the mark is read on: <see cref="ChartDefinition.Y"/> by default, or <see cref="ChartDefinition.Y2"/> on the right for a measure in another unit.
    /// A mark with no axis, such as a pie, does not use it.
    /// </summary>
    public ChartYAxis Axis { get; init; }

    /// <summary>Whether the pointer and the keyboard reach the values of the mark, and the data table lists them.</summary>
    public bool Focusable { get; init; } = true;

    internal abstract string KindName { get; }

    /// <summary>The panels the rows ask for, or null for a mark that is in every one.</summary>
    internal virtual IEnumerable<ChartValue>? Facets => null;

    /// <summary>The mark with the rows of one panel.</summary>
    internal virtual ChartMark In(ChartValue facet) => this;

    /// <summary>Reads the rows, tells the scales what they hold, and returns what draws them once the scales are placed.</summary>
    internal abstract Action<SceneBuilder> Plan(PlanContext plan);

    private protected SeriesLook OwnLook(PlanContext plan, ChartLegendShape shape) => Label is { } name ? plan.Colors.Series(name, Color, shape) : plan.Colors.Plain(Color);
}

/// <summary>A mark over rows of <typeparamref name="T"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public abstract record ChartMark<T> : ChartMark
{
    private protected ChartMark(IEnumerable<T> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        // Copied: a definition does not change under a chart that shows it.
        Rows = [.. rows];
    }

    /// <summary>The rows.</summary>
    public IReadOnlyList<T> Rows { get; private init; }

    /// <summary>What splits the rows in series, each with its color. Cells, rectangles and dots also take a number, which picks a color along a scale.</summary>
    public Func<T, ChartValue>? ColorBy { get; init; }

    /// <summary>
    /// Cuts the chart in panels, one per value, each with the rows that have it: small multiples. <see cref="ChartDefinition.Facet"/> lays them out. A row with no value is left out.
    /// </summary>
    public Func<T, ChartValue>? FacetBy { get; init; }

    internal override IEnumerable<ChartValue>? Facets => FacetBy is null ? null : Rows.Select(FacetBy);

    internal override ChartMark In(ChartValue facet) => FacetBy is null ? this : this with { Rows = Rows.Where(r => FacetBy(r) == facet).ToList() };

    /// <summary>A text the tooltip adds to a value, such as the name of the item a dot stands for.</summary>
    public Func<T, string?>? Detail { get; init; }

    private protected SeriesLook LookOf(PlanContext plan, T row, ChartLegendShape shape) =>
        ColorBy is null ? OwnLook(plan, shape) : plan.Colors.Series(plan.Colors.NameOf(ColorBy(row)), null, shape);

    private protected IReadOnlyList<ChartField> DetailOf(T row) => Detail?.Invoke(row) is { Length: > 0 } text ? [new("", text)] : [];

    /// <summary>The paint of an item that takes a series or a number, and the number.</summary>
    private protected (SeriesLook Look, double? Number) PaintOf(PlanContext plan, T row, ChartLegendShape shape)
    {
        if (ColorBy is null) return (OwnLook(plan, shape), null);
        var value = ColorBy(row);
        if (value.Kind is not (ChartValueKind.Number or ChartValueKind.None)) return (plan.Colors.Series(plan.Colors.NameOf(value), null, shape), null);
        plan.Colors.AddNumber(value.Number);
        return (plan.Colors.Plain(null), value.Number);
    }
}

/// <summary>The place of a chart in its scene: the sides of the plot, and where each value goes. A <see cref="Mark.Custom"/> mark draws with it, and its y is that of the axis the mark chose.</summary>
public sealed class ChartFrame
{
    internal ChartFrame(double left, double top, double right, double bottom, PlacedScale x, PlacedScale y)
    {
        (Left, Top, Right, Bottom, XScale, YScale) = (left, top, right, bottom, x, y);
    }

    /// <summary>The left side of the plot.</summary>
    public double Left { get; }
    /// <summary>The top side of the plot.</summary>
    public double Top { get; }
    /// <summary>The right side of the plot.</summary>
    public double Right { get; }
    /// <summary>The bottom side of the plot.</summary>
    public double Bottom { get; }
    /// <summary>The width a bar takes on the x axis, 0 when the axis has no bands.</summary>
    public double BandWidth => XScale.Band;
    /// <summary>The height a bar takes on the y axis, 0 when the axis has no bands.</summary>
    public double BandHeight => YScale.Band;

    /// <summary>The x of a value (the middle of its band for a category), or null when the axis has no place for it.</summary>
    public double? X(ChartValue value) => XScale.At(value);
    /// <summary>The y of a value (the middle of its band for a category), or null when the axis has no place for it.</summary>
    public double? Y(ChartValue value) => YScale.At(value);

    internal PlacedScale XScale { get; }
    internal PlacedScale YScale { get; }
}
