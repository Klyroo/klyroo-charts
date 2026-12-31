

using Klyroo.UI;

#if KLYROO_NATIVE
namespace Klyroo.Charts.Maui;
#else
namespace Klyroo.Charts;
#endif

/// <summary>The kind of chart <see cref="KlyChart{TItem, TIndex}"/> draws.</summary>
public enum KlyChartType
{
    /// <summary>Values joined by a line.</summary>
    Line,
    /// <summary>Values joined by a line with the area under it filled.</summary>
    Area,
    /// <summary>One bar per value, vertical or, with <c>Horizontal</c>, horizontal.</summary>
    Bar,

    /// <summary>One slice per row, sized by the first category.</summary>
    Donut,

    /// <summary>One horizontal bar per row, sized by the first category relative to the largest one, with the share kept from the previous step: a conversion funnel. Rows are the steps in order.</summary>
    Funnel,

    /// <summary>
    /// One mark per value, at the index of its row across and at the value up: the relation between two measures. The index is placed by its number or its date
    /// (<c>IndexScale</c> defaults to <see cref="KlyChartIndexScale.Linear"/> or <see cref="KlyChartIndexScale.Time"/> for it), the value axis fits the values without
    /// starting at zero, and a category with a <see cref="KlyChartCategory{TItem}.Size"/> draws bubbles. Every mark can be reached with the pointer and the arrow keys.
    /// </summary>
    Scatter,
}

/// <summary>The shape of the line between values of a line or area chart.</summary>
public enum KlyChartCurve
{
    /// <summary>Straight segments between values.</summary>
    Linear,

    /// <summary>A smooth curve that never overshoots the values.</summary>
    Monotone,
    /// <summary>The line holds each value until the next one, with right angles.</summary>
    Step,
}

/// <summary>How <see cref="KlyChart{TItem, TIndex}"/> places its rows along the index axis (<c>IndexScale</c>).</summary>
public enum KlyChartIndexScale
{
    /// <summary>One even slot per row, in the order of the data, each labeled with its index: the chart of a list of categories.</summary>
    Category,

    /// <summary>
    /// Each row at its number (an index of a built-in numeric type) on a linear scale rounded out to nice ticks. Rows are joined from the lowest index to the
    /// highest, whatever their order in the data.
    /// </summary>
    Linear,

    /// <summary>
    /// Each row at its date and time (an index of type <see cref="DateTime"/>, <see cref="DateTimeOffset"/> or <see cref="DateOnly"/>, nullable or not) on a time
    /// scale: a missing day leaves a wider gap, and the ticks fall on whole minutes, hours, days, weeks, months or years labeled for the culture of the chart.
    /// Rows are joined from the earliest to the latest, whatever their order in the data.
    /// </summary>
    Time,
}


/// <summary>One series of a chart: where its value comes from in a row, and how it is named and colored.</summary>
/// <typeparam name="TItem">The row type of the chart.</typeparam>
/// <param name="Key">Identifies the series. Also its name when there is no <see cref="Label"/>.</param>
/// <param name="Value">The value of the series in a row. <c>null</c> leaves a gap.</param>
public sealed record KlyChartCategory<TItem>(string Key, Func<TItem, double?> Value)
{
    /// <summary>The name shown in the legend, the tooltip and the table. Defaults to <see cref="Key"/>.</summary>
    public string? Label { get; init; }

    /// <summary>The color of the series, through the <c>--kly-color</c> tokens. Defaults to the chart's palette, in order.</summary>
    public KlyColor? Color { get; init; }

    /// <summary>
    /// Opt-in, for <see cref="KlyChartType.Scatter"/>: a third measure of the row that sets the area of its mark (a bubble chart). The largest size of the chart gets the
    /// largest bubble and the area grows with the size, so a size twice as large looks twice as large; a missing, zero or negative size gets the smallest mark. The tooltip
    /// and the table show it. Other chart types ignore it.
    /// </summary>
    public Func<TItem, double?>? Size { get; init; }

    /// <summary>Draw this series as a line over a vertical bar chart.</summary>
    public bool OverlayLine { get; init; }

    internal string Name => Label ?? Key;
}

/// <summary>
/// A reference line or band on the value axis of a <see cref="KlyChart{TItem, TIndex}"/> (<c>References</c>): a target, a threshold, a normal range. It is drawn across
/// the plot behind the series (a band) or over them (a line, dashed), with its label at the end, the value axis stretches to include it, and the chart describes it to
/// a screen reader and in the caption of its data table.
/// </summary>
public sealed record KlyChartReference
{
    /// <summary>A line at a value.</summary>
    /// <param name="value">The value the line marks.</param>
    /// <param name="label">The text beside the line, also its name for a screen reader.</param>
    public KlyChartReference(double value, string? label = null)
    {
        From = value;
        To = value;
        Label = label;
    }

    /// <summary>A band from one value to another.</summary>
    /// <param name="from">One end of the band.</param>
    /// <param name="to">The other end of the band.</param>
    /// <param name="label">The text in the band, also its name for a screen reader.</param>
    public KlyChartReference(double from, double to, string? label = null)
    {
        From = from;
        To = to;
        IsBand = true;
        Label = label;
    }

    /// <summary>The value of a line, or one end of a band.</summary>
    public double From { get; init; }

    /// <summary>The value of a line, or the other end of a band.</summary>
    public double To { get; init; }

    /// <summary>Whether it is a band from <see cref="From"/> to <see cref="To"/> rather than a line.</summary>
    public bool IsBand { get; init; }

    /// <summary>The text beside the line or in the band, and its name in the description of the chart. Without it, the chart calls it a reference.</summary>
    public string? Label { get; init; }

    /// <summary>The color of the line or band, through the <c>--kly-color</c> tokens. Defaults to neutral.</summary>
    public KlyColor? Color { get; init; }
}

/// <summary>
/// A reference line or band on the index axis of a <see cref="KlyChart{TItem, TIndex}"/> (<c>IndexReferences</c>): a release date, a weekend, an incident. On an axis
/// placed by value (<c>IndexScale</c>, or a scatter chart) it stands at its value and the axis stretches to include it; on a category axis it stands at the row whose
/// index equals it (a band covers the rows from one to the other), and one that matches no row is left out.
/// </summary>
/// <typeparam name="TIndex">The type of the index of the chart.</typeparam>
public sealed record KlyChartIndexReference<TIndex>
{
    /// <summary>A line at an index.</summary>
    /// <param name="at">The index the line marks.</param>
    /// <param name="label">The text beside the line, also its name for a screen reader.</param>
    public KlyChartIndexReference(TIndex at, string? label = null)
    {
        From = at;
        To = at;
        Label = label;
    }

    /// <summary>A band from one index to another.</summary>
    /// <param name="from">One end of the band.</param>
    /// <param name="to">The other end of the band.</param>
    /// <param name="label">The text in the band, also its name for a screen reader.</param>
    public KlyChartIndexReference(TIndex from, TIndex to, string? label = null)
    {
        From = from;
        To = to;
        IsBand = true;
        Label = label;
    }

    /// <summary>The index of a line, or one end of a band.</summary>
    public TIndex From { get; init; }

    /// <summary>The index of a line, or the other end of a band.</summary>
    public TIndex To { get; init; }

    /// <summary>Whether it is a band from <see cref="From"/> to <see cref="To"/> rather than a line.</summary>
    public bool IsBand { get; init; }

    /// <summary>The text beside the line or in the band, and its name in the description of the chart. Without it, the chart calls it a reference.</summary>
    public string? Label { get; init; }

    /// <summary>The color of the line or band, through the <c>--kly-color</c> tokens. Defaults to neutral.</summary>
    public KlyColor? Color { get; init; }
}

/// <summary>What <see cref="KlyChart{TItem, TIndex}"/> reports: the row of the bar, point or slice that was clicked or chosen with Enter or Space.</summary>
/// <typeparam name="TItem">The row type of the chart.</typeparam>
/// <typeparam name="TIndex">The type of the x value of a row (<see cref="KlyChart{TItem, TIndex}.Index"/>).</typeparam>
/// <param name="Row">The position of the row in <see cref="KlyChart{TItem, TIndex}.Data"/>.</param>
/// <param name="Index">The value of the row on the x axis (<see cref="KlyChart{TItem, TIndex}.Index"/>): a date, a number, a label. The label of the slice with a donut.</param>
/// <param name="SeriesKey">The <see cref="KlyChartCategory{TItem}.Key"/> of the series that was picked (the only category of a donut or of a chart with one series), or null when the chart has none or the pick named none (the keyboard on a chart with several series: the handler chooses from <paramref name="Item"/>).</param>
/// <param name="SeriesIndex">The position of that series in <see cref="KlyChart{TItem, TIndex}.Categories"/>, or -1 when the chart has none or the pick named none.</param>
/// <param name="Value">The value of that series in the row, or null for a gap or when no series was named.</param>
/// <param name="Item">The row of <see cref="KlyChart{TItem, TIndex}.Data"/>.</param>
public sealed record KlyChartSelectEventArgs<TItem, TIndex>(int Row, TIndex Index, string? SeriesKey, int SeriesIndex, double? Value, TItem Item);
