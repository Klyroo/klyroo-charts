namespace Klyroo.Charts;

/// <summary>
/// Creates the marks of a <see cref="ChartDefinition"/>. Each takes its own rows and typed lambdas for its channels, so marks over different data share one chart,
/// and its options are set with <c>with</c>: <c>Mark.LineY(rows, r =&gt; r.Day, r =&gt; r.Price) with { ColorBy = r =&gt; r.Symbol }</c>.
/// </summary>
public static class Mark
{
    /// <summary>Values joined by a line. A missing value breaks the line.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="x">The position across.</param>
    /// <param name="y">The value.</param>
    public static LineMark<T> LineY<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y) => new(rows, x, y);

    /// <summary>The surface under values, stacked by series. With <see cref="AreaMark{T}.From"/>, the surface between two values.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="x">The position across.</param>
    /// <param name="y">The value.</param>
    public static AreaMark<T> AreaY<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y) => new(rows, x, y);

    /// <summary>Vertical bars, stacked by series.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="x">The category.</param>
    /// <param name="y">The value.</param>
    public static BarMark<T> BarY<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y) => new(rows, x, y, false);

    /// <summary>Horizontal bars, stacked by series. Long names fit beside them.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="x">The value.</param>
    /// <param name="y">The category.</param>
    public static BarMark<T> BarX<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y) => new(rows, y, x, true);

    /// <summary>A symbol per row, for the relation between two measures.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="x">The first measure.</param>
    /// <param name="y">The second measure.</param>
    public static DotMark<T> Dot<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y) => new(rows, x, y);

    /// <summary>A bar from one x to another, up from zero: a histogram over the result of <see cref="ChartTransform.Bin"/>.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="x1">Where the bar starts across.</param>
    /// <param name="x2">Where the bar ends across.</param>
    /// <param name="y">The value.</param>
    public static RectMark<T> RectY<T>(IEnumerable<T> rows, Func<T, ChartValue> x1, Func<T, ChartValue> x2, Func<T, ChartValue> y) => new(rows, x1, x2, null, y);

    /// <summary>A rectangle between two values on each axis.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="x1">One side across.</param>
    /// <param name="x2">The other side across.</param>
    /// <param name="y1">One side up.</param>
    /// <param name="y2">The other side up.</param>
    public static RectMark<T> Rect<T>(IEnumerable<T> rows, Func<T, ChartValue> x1, Func<T, ChartValue> x2, Func<T, ChartValue> y1, Func<T, ChartValue> y2) => new(rows, x1, x2, y1, y2);

    /// <summary>A cell per pair of categories: a heatmap.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="x">The category across.</param>
    /// <param name="y">The category down.</param>
    /// <param name="value">The value that colors the cell.</param>
    public static CellMark<T> Cell<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y, Func<T, ChartValue> value) => new(rows, x, y, value);

    /// <summary>The spread of the values of each category, as vertical boxes. Give it every value: it finds the quartiles.</summary>
    /// <param name="rows">The rows, one per value.</param>
    /// <param name="x">The category.</param>
    /// <param name="y">The value.</param>
    public static BoxMark<T> BoxY<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y) => new(rows, x, y, false);

    /// <summary>The spread of the values of each category, as horizontal boxes.</summary>
    /// <param name="rows">The rows, one per value.</param>
    /// <param name="x">The value.</param>
    /// <param name="y">The category.</param>
    public static BoxMark<T> BoxX<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y) => new(rows, y, x, true);

    /// <summary>A line across the plot at a value of the y axis: a target.</summary>
    /// <param name="value">The value.</param>
    /// <param name="label">The text beside the line, also its name for a screen reader.</param>
    public static RuleMark RuleY(ChartValue value, string? label = null) => new(value, null, false) { Label = label };

    /// <summary>A line up the plot at a value of the x axis: the day of a release.</summary>
    /// <param name="value">The value.</param>
    /// <param name="label">The text beside the line, also its name for a screen reader.</param>
    public static RuleMark RuleX(ChartValue value, string? label = null) => new(value, null, true) { Label = label };

    /// <summary>A band between two values of the y axis: a normal range.</summary>
    /// <param name="from">One end.</param>
    /// <param name="to">The other end.</param>
    /// <param name="label">The text in the band, also its name for a screen reader.</param>
    public static RuleMark BandY(ChartValue from, ChartValue to, string? label = null) => new(from, to, false) { Label = label };

    /// <summary>A band between two values of the x axis: a period.</summary>
    /// <param name="from">One end.</param>
    /// <param name="to">The other end.</param>
    /// <param name="label">The text in the band, also its name for a screen reader.</param>
    public static RuleMark BandX(ChartValue from, ChartValue to, string? label = null) => new(from, to, true) { Label = label };

    /// <summary>A segment per row between two places. It takes no focus unless <see cref="ChartMark.Focusable"/> is set.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="x1">The x of the start.</param>
    /// <param name="y1">The y of the start.</param>
    /// <param name="x2">The x of the end.</param>
    /// <param name="y2">The y of the end.</param>
    public static LinkMark<T> Link<T>(IEnumerable<T> rows, Func<T, ChartValue> x1, Func<T, ChartValue> y1, Func<T, ChartValue> x2, Func<T, ChartValue> y2) => new(rows, x1, y1, x2, y2);

    /// <summary>A text per row.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="x">The x of the text.</param>
    /// <param name="y">The y of the text.</param>
    /// <param name="text">The text. A null or an empty one is left out.</param>
    public static TextMark<T> Text<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y, Func<T, string?> text) => new(rows, x, y, text);

    /// <summary>The parts of a whole as slices, clockwise from the top in the order of the rows.</summary>
    /// <param name="rows">The rows, one per slice.</param>
    /// <param name="name">The name of the slice.</param>
    /// <param name="value">Its value. One that is not above zero has no slice.</param>
    public static PieMark<T> Pie<T>(IEnumerable<T> rows, Func<T, ChartValue> name, Func<T, ChartValue> value) => new(rows, name, value);

    /// <summary>Several measures around a center, one outline per series.</summary>
    /// <param name="rows">The rows, one per measure and series.</param>
    /// <param name="spoke">The name of the measure.</param>
    /// <param name="value">Its value, on the scale every measure shares.</param>
    public static RadarMark<T> Radar<T>(IEnumerable<T> rows, Func<T, ChartValue> spoke, Func<T, ChartValue> value) => new(rows, spoke, value);

    /// <summary>The parts of a whole as tiles. With <see cref="ChartMark{T}.ColorBy"/>, the tiles of a group stay together.</summary>
    /// <param name="rows">The rows, one per tile.</param>
    /// <param name="name">The name of the tile.</param>
    /// <param name="value">Its value, which sets its area. One that is not above zero has no tile.</param>
    public static TreemapMark<T> Treemap<T>(IEnumerable<T> rows, Func<T, ChartValue> name, Func<T, ChartValue> value) => new(rows, name, value);

    /// <summary>Quantities that flow from one step to the next.</summary>
    /// <param name="rows">The rows, one per flow. Flows that go round in a circle cannot be drawn.</param>
    /// <param name="source">The step the flow leaves.</param>
    /// <param name="target">The step it reaches.</param>
    /// <param name="value">Its value, which sets the width of the ribbon.</param>
    public static SankeyMark<T> Sankey<T>(IEnumerable<T> rows, Func<T, ChartValue> source, Func<T, ChartValue> target, Func<T, ChartValue> value) => new(rows, source, target, value);

    /// <summary>Shapes of your own, in the coordinates of the chart: lines, rectangles, paths and texts that every renderer draws.</summary>
    /// <param name="draw">Returns the shapes for the place the chart has. It runs again each time the size changes.</param>
    public static CustomMark Custom(Func<ChartFrame, IEnumerable<ChartNode>> draw) => new(draw);
}
