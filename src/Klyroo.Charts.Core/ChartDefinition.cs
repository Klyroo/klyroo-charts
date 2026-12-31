using System.Globalization;

namespace Klyroo.Charts;

/// <summary>The scale that places the values of an axis.</summary>
public enum ChartScale
{
    /// <summary>Chosen from the data: categories for texts and under bars, time for dates, linear for numbers.</summary>
    Auto,
    /// <summary>Numbers at even distances.</summary>
    Linear,
    /// <summary>Numbers by order of magnitude. A value at or below zero has no place on it and is not drawn.</summary>
    Log,
    /// <summary>The square root of numbers, which spreads small values out. Negative values mirror positive ones.</summary>
    Sqrt,
    /// <summary>Close to linear around zero and logarithmic away from it: a log scale that takes zero and negative values.</summary>
    Symlog,
    /// <summary>Dates and times, with ticks on whole minutes, hours, days, weeks, months or years.</summary>
    Time,
    /// <summary>One band per category, as wide as a bar.</summary>
    Band,
    /// <summary>One position per category, without a width.</summary>
    Point,
}

/// <summary>What the pointer and the arrow keys move between.</summary>
public enum ChartFocus
{
    /// <summary>Chosen from the marks: by column for lines, areas and vertical bars, by row for horizontal bars, by item for the others.</summary>
    Auto,
    /// <summary>Every value at the nearest x position, together in one tooltip.</summary>
    X,
    /// <summary>Every value at the nearest y position, together in one tooltip.</summary>
    Y,
    /// <summary>The nearest item in both directions.</summary>
    Nearest,
    /// <summary>Nothing: no tooltip, no keyboard movement and no selection.</summary>
    None,
}

/// <summary>The vertical axis a mark is read on: see <see cref="ChartMark.Axis"/>.</summary>
public enum ChartYAxis
{
    /// <summary>The axis on the left, <see cref="ChartDefinition.Y"/>.</summary>
    Primary,
    /// <summary>The axis on the right, <see cref="ChartDefinition.Y2"/>.</summary>
    Secondary,
}

/// <summary>An axis of a chart and its scale. Every member is optional: an axis that is not described is worked out from the data.</summary>
public sealed record ChartAxis
{
    /// <summary>The scale. <see cref="ChartScale.Auto"/> picks one from the data.</summary>
    public ChartScale Scale { get; init; }

    /// <summary>A title along the axis. It also names the values in the tooltip and in the data table.</summary>
    public string? Label { get; init; }

    /// <summary>The lowest value of a scale of numbers or dates. Marks beyond it are cut at the edge of the plot.</summary>
    public ChartValue Min { get; init; }

    /// <summary>The highest value of a scale of numbers or dates.</summary>
    public ChartValue Max { get; init; }

    /// <summary>The categories in order, for a scale of categories. One with no data keeps its place, and one that is not listed is left out. Without it: texts in the order of the data, numbers and dates in ascending order.</summary>
    public IReadOnlyList<ChartValue>? Domain { get; init; }

    /// <summary>Whether a scale of numbers includes zero. By default it does under bars and areas, whose length is read from zero, and not under lines and dots.</summary>
    public bool? Zero { get; init; }

    /// <summary>Whether the ends of the scale move out to round values. By default they do for numbers and not for dates.</summary>
    public bool? Nice { get; init; }

    /// <summary>Runs the axis the other way.</summary>
    public bool Reverse { get; init; }

    /// <summary>Whether to draw a grid line at each tick. By default only the axis of the values has a grid.</summary>
    public bool? Grid { get; init; }

    /// <summary>Whether to draw the labels of the ticks and the line of the axis.</summary>
    public bool Visible { get; init; } = true;

    /// <summary>About how many ticks to draw. The scale keeps round values, and labels never overlap.</summary>
    public int? Ticks { get; init; }

    /// <summary>A .NET format string for the values, such as <c>"C0"</c>, <c>"P1"</c> or <c>"MMM yyyy"</c>, written in the culture of the chart.</summary>
    public string? Format { get; init; }

    /// <summary>Writes the values in place of <see cref="Format"/>. It receives the culture of the chart.</summary>
    public Func<ChartValue, CultureInfo, string>? Formatter { get; init; }

    /// <summary>The share of a band left empty between two categories, from 0 to 0.95. Defaults to 0.28, and to 0.06 between the cells of a heatmap.</summary>
    public double? Padding { get; init; }

    internal string? Custom(ChartValue value, CultureInfo culture) =>
        Formatter is { } write ? write(value, culture) : Format is { } format ? value.ToText(format, culture) : null;

    internal string Text(ChartValue value, CultureInfo culture) => Custom(value, culture) ?? value.ToText(null, culture);
}

/// <summary>How the colors of a chart are given out: to series, or along a range of numbers.</summary>
public sealed record ChartColorScale
{
    /// <summary>The colors of the series in order. Defaults to <see cref="ChartColor.Palette"/>.</summary>
    public IReadOnlyList<ChartColor>? Palette { get; init; }

    /// <summary>The series in order, which fixes the color of each one whatever the data holds. A series that is not listed comes after them.</summary>
    public IReadOnlyList<ChartValue>? Domain { get; init; }

    /// <summary>
    /// Whether the series also differ by a texture, a dash and a symbol, for a print in black and white or a reader who does not tell the colors apart. Off by default: the
    /// colors of two series in a row are also apart in lightness, and the legend, the tooltip and the data table name every series.
    /// </summary>
    public bool Patterns { get; init; }

    /// <summary>The color of the high end of a scale of numbers. The low end fades into the background of the page.</summary>
    public ChartColor High { get; init; } = new("chart-1");

    /// <summary>The color of the values below <see cref="Middle"/>, which makes the scale diverge from it.</summary>
    public ChartColor Low { get; init; } = new("chart-4");

    /// <summary>The value the scale diverges from, such as 0 for a change. Without it the scale goes from the lowest value to the highest.</summary>
    public double? Middle { get; init; }

    /// <summary>The lowest number of the scale. Defaults to the lowest of the data.</summary>
    public double? Min { get; init; }

    /// <summary>The highest number of the scale. Defaults to the highest of the data.</summary>
    public double? Max { get; init; }

    /// <summary>What the color stands for, in the tooltip, the legend and the data table.</summary>
    public string? Label { get; init; }

    /// <summary>A .NET format string for the numbers of the scale.</summary>
    public string? Format { get; init; }
}

/// <summary>
/// How a chart is cut in panels, one per value of a field: small multiples. A mark says which field with <see cref="ChartMark{T}.FacetBy"/>, and a mark that says none, such as a
/// target, is drawn in every panel.
/// </summary>
public sealed record ChartFacet
{
    /// <summary>How many panels there are side by side. By default, as many as give each panel a good shape for the size of the chart.</summary>
    public int? Columns { get; init; }

    /// <summary>The panels in order. One with no data keeps its place, and one that is not listed is left out. Without it: texts in the order of the data, numbers and dates in ascending order.</summary>
    public IReadOnlyList<ChartValue>? Domain { get; init; }

    /// <summary>Whether every panel has the same x axis (<see langword="true"/> by default), so that a position means the same in all of them. Turn it off to fit each panel to its own values.</summary>
    public bool SharedX { get; init; } = true;

    /// <summary>Whether every panel has the same y axes (<see langword="true"/> by default), so that a height means the same in all of them. Turn it off to fit each panel to its own values.</summary>
    public bool SharedY { get; init; } = true;

    /// <summary>What the panels stand for, in the data table.</summary>
    public string? Label { get; init; }

    /// <summary>A .NET format string for the titles of the panels.</summary>
    public string? Format { get; init; }

    /// <summary>Writes the titles in place of <see cref="Format"/>. It receives the culture of the chart.</summary>
    public Func<ChartValue, CultureInfo, string>? Formatter { get; init; }

    // A number that names a panel (a year) has no thousands separator.
    internal string Text(ChartValue value, CultureInfo culture) => Formatter is { } write ? write(value, culture) : value.ToText(Format ?? (value.Kind == ChartValueKind.Number ? "0.###" : null), culture);
}

/// <summary>The space around the plot, in pixels. A side that is not set is measured from the labels it has to hold.</summary>
public sealed record ChartMargin
{
    /// <summary>The space above the plot.</summary>
    public double? Top { get; init; }
    /// <summary>The space right of the plot.</summary>
    public double? Right { get; init; }
    /// <summary>The space below the plot.</summary>
    public double? Bottom { get; init; }
    /// <summary>The space left of the plot.</summary>
    public double? Left { get; init; }
}

/// <summary>
/// A chart, described once and drawn anywhere: marks in paint order over two axes and a color scale. It is immutable and holds no size, no theme and
/// no renderer, so one definition can be a <c>static readonly</c> field, a view model property or a test, and be shown by Blazor, by .NET MAUI or as an SVG file.
/// </summary>
/// <example>
/// <code>
/// var chart = new ChartDefinition
/// {
///     Marks = [Mark.BarY(sales, s =&gt; s.Month, s =&gt; s.Revenue), Mark.RuleY(100, "Target")],
///     Y = new() { Label = "Revenue", Format = "C0" },
/// };
/// </code>
/// </example>
public sealed record ChartDefinition
{
    /// <summary>What to draw, in paint order: the last mark is on top.</summary>
    public IReadOnlyList<ChartMark> Marks { get; init; } = [];

    /// <summary>The horizontal axis.</summary>
    public ChartAxis X { get; init; } = new();

    /// <summary>The vertical axis.</summary>
    public ChartAxis Y { get; init; } = new();

    /// <summary>
    /// A second vertical axis, on the right, for the marks whose <see cref="ChartMark.Axis"/> is <see cref="ChartYAxis.Secondary"/>: two measures in two units over the same x.
    /// It is only drawn when a mark uses it, and has no grid by default.
    /// </summary>
    public ChartAxis Y2 { get; init; } = new();

    /// <summary>How the panels are laid out when a mark has a <see cref="ChartMark{T}.FacetBy"/>.</summary>
    public ChartFacet Facet { get; init; } = new();

    /// <summary>The colors.</summary>
    public ChartColorScale Color { get; init; } = new();

    /// <summary>What the pointer and the arrow keys move between.</summary>
    public ChartFocus Focus { get; init; }

    /// <summary>Whether to show the legend. By default it shows for several series and for a scale of numbers.</summary>
    public bool? Legend { get; init; }

    /// <summary>The space around the plot, when the measured one does not fit.</summary>
    public ChartMargin Margin { get; init; } = new();

    /// <summary>Lays the chart out for a size: the scene holds shapes and texts at their place, with no reference to a renderer.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="options">The culture, the hidden series and the texts; null for the current culture and English texts.</param>
    /// <exception cref="ArgumentOutOfRangeException">A side is not a positive number.</exception>
    /// <exception cref="InvalidOperationException">An axis is asked to place values its scale cannot, such as texts on a linear scale.</exception>
    public ChartScene Render(double width, double height, ChartRenderOptions? options = null)
    {
        if (!(width > 0) || !double.IsFinite(width)) throw new ArgumentOutOfRangeException(nameof(width), width, "The width of a chart is a positive number.");
        if (!(height > 0) || !double.IsFinite(height)) throw new ArgumentOutOfRangeException(nameof(height), height, "The height of a chart is a positive number.");
        return Internal.ChartCompiler.Compile(this, width, height, options ?? new());
    }
}

/// <summary>What changes between two drawings of one definition, apart from the size.</summary>
public sealed record ChartRenderOptions
{
    /// <summary>The culture of every number and date. Null is the current culture.</summary>
    public CultureInfo? Culture { get; init; }

    /// <summary>The names of the series to leave out, as an interactive legend does. The other series keep their color.</summary>
    public IReadOnlyCollection<string> HiddenSeries { get; init; } = [];

    /// <summary>Gives every series a texture, a dash and a symbol as well as a color, whatever <see cref="ChartColorScale.Patterns"/> says.</summary>
    public bool Patterns { get; init; }

    /// <summary>The words the chart writes by itself.</summary>
    public ChartTexts Texts { get; init; } = new();
}

/// <summary>
/// The words a chart writes by itself, in English by default. <c>KlyPlot</c> of Klyroo.Charts takes them from the locale of Klyroo.UI; for .NET MAUI, or a chart
/// rendered without a component, set them here.
/// </summary>
public sealed record ChartTexts
{
    /// <summary>The kind of a chart whose main mark is a line.</summary>
    public string Line { get; init; } = "Line chart";
    /// <summary>The kind of a chart whose main mark is an area.</summary>
    public string Area { get; init; } = "Area chart";
    /// <summary>The kind of a chart whose main mark is a vertical bar.</summary>
    public string Bar { get; init; } = "Bar chart";
    /// <summary>The kind of a chart whose main mark is a horizontal bar.</summary>
    public string BarHorizontal { get; init; } = "Horizontal bar chart";
    /// <summary>The kind of a chart whose main mark is a dot.</summary>
    public string Scatter { get; init; } = "Scatter chart";
    /// <summary>The kind of a pie or donut chart.</summary>
    public string Donut { get; init; } = "Donut chart";
    /// <summary>The description. {0} kind, {1} number of points, {2} first, {3} last, {4} the series, each in <see cref="Range"/>.</summary>
    public string Summary { get; init; } = "{0} with {1} data points from {2} to {3}. Series: {4}.";
    /// <summary>The description of a pie. {0} kind, {1} the slices, each in <see cref="Slice"/>.</summary>
    public string SummaryDonut { get; init; } = "{0}. Slices: {1}.";
    /// <summary>One series. {0} name, {1} lowest value, {2} highest value.</summary>
    public string Range { get; init; } = "{0} ({1} to {2})";
    /// <summary>One slice. {0} name, {1} value, {2} share.</summary>
    public string Slice { get; init; } = "{0} {1} ({2})";
    /// <summary>The rules of the chart. {0} the rules, each in <see cref="ReferenceLine"/> or <see cref="ReferenceBand"/>.</summary>
    public string References { get; init; } = "Reference lines: {0}.";
    /// <summary>One line. {0} its label, {1} its value.</summary>
    public string ReferenceLine { get; init; } = "{0} at {1}";
    /// <summary>One band. {0} its label, {1} one end, {2} the other.</summary>
    public string ReferenceBand { get; init; } = "{0} from {1} to {2}";
    /// <summary>A series read on the right axis, in the legend and in the data table. {0} its name.</summary>
    public string SecondarySeries { get; init; } = "{0} (right axis)";
    /// <summary>The series read on the right axis, in the description. {0} their names.</summary>
    public string SecondaryAxis { get; init; } = "On the right axis: {0}.";
    /// <summary>The panels of a chart cut with <see cref="ChartMark{T}.FacetBy"/>, in the description. {0} how many, {1} their titles.</summary>
    public string Panels { get; init; } = "Panels ({0}): {1}.";
    /// <summary>The header of the column of the panels in the data table when <see cref="ChartFacet.Label"/> is not set.</summary>
    public string Panel { get; init; } = "Panel";
    /// <summary>How the arrow keys move between panels, for a screen reader.</summary>
    public string PanelHint { get; init; } = "The up and down arrow keys move between panels.";
    /// <summary>The same in a chart read from top to bottom, such as one of horizontal bars.</summary>
    public string PanelHintRows { get; init; } = "The left and right arrow keys move between panels.";
    /// <summary>The header of the first column of the data table when the axis has no label.</summary>
    public string Category { get; init; } = "Category";
    /// <summary>The name of the values when neither the axis nor a series names them.</summary>
    public string Value { get; init; } = "Value";
    /// <summary>What a chart without data shows.</summary>
    public string NoData { get; init; } = "No data";
    /// <summary>The name of the legend for a screen reader.</summary>
    public string Legend { get; init; } = "Legend";
    /// <summary>The button that opens the data table.</summary>
    public string Table { get; init; } = "Data table";
    /// <summary>What a tap on a series of the legend does while the series is shown, for a screen reader.</summary>
    public string HideSeries { get; init; } = "Hides the series";
    /// <summary>What a tap on a series of the legend does while the series is hidden, for a screen reader.</summary>
    public string ShowSeries { get; init; } = "Shows the series";
}
