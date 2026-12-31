using System.Globalization;
using Klyroo.Charts.Internal;

namespace Klyroo.Charts;

/// <summary>How a shape is painted.</summary>
public sealed record ChartStyle
{
    /// <summary>The fill, or null for none.</summary>
    public ChartColor? Fill { get; init; }
    /// <summary>The opacity of the fill, from 0 to 1.</summary>
    public double FillOpacity { get; init; } = 1;
    /// <summary>What the fill turns into from one side to the other, or null for a flat one. A texture has none.</summary>
    public ChartGradient? Gradient { get; init; }
    /// <summary>The texture of the fill (0 plain, 1 hatch, 2 dots, 3 the other hatch), which tells series apart without their color.</summary>
    public int Texture { get; init; }
    /// <summary>The stroke, or null for none.</summary>
    public ChartColor? Stroke { get; init; }
    /// <summary>The opacity of the stroke, from 0 to 1.</summary>
    public double StrokeOpacity { get; init; } = 1;
    /// <summary>The width of the stroke in pixels.</summary>
    public double StrokeWidth { get; init; } = 1;
    /// <summary>The lengths of the dashes and the gaps of the stroke, or null for a solid one.</summary>
    public IReadOnlyList<float>? Dash { get; init; }
}

/// <summary>The far side of a fill that changes along the shape. It starts from <see cref="ChartStyle.Fill"/> with its <see cref="ChartStyle.FillOpacity"/>.</summary>
/// <param name="To">The color at the far side.</param>
/// <param name="Opacity">The opacity at the far side, from 0 to 1.</param>
/// <param name="Across">Goes from left to right instead of from top to bottom.</param>
public sealed record ChartGradient(ChartColor To, double Opacity = 0, bool Across = false);

/// <summary>One thing to draw, at its place in the scene.</summary>
public abstract record ChartNode
{
    /// <summary>The position in <see cref="ChartScene.Points"/> of the value this shape stands for, or -1.</summary>
    public int Point { get; init; } = -1;

    // The axis a grid line or a label marks a value of: it moves with that axis.
    internal ChartAxes Tick { get; init; }
}

/// <summary>A shape with a style.</summary>
public abstract record ChartShapeNode : ChartNode
{
    /// <summary>How the shape is painted.</summary>
    public ChartStyle Style { get; init; } = new();
}

/// <summary>A straight line.</summary>
/// <param name="X1">The x of the start.</param>
/// <param name="Y1">The y of the start.</param>
/// <param name="X2">The x of the end.</param>
/// <param name="Y2">The y of the end.</param>
public sealed record ChartLineNode(double X1, double Y1, double X2, double Y2) : ChartShapeNode;

/// <summary>A rectangle.</summary>
/// <param name="X">The left side.</param>
/// <param name="Y">The top side.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="Radius">The radius of the corners.</param>
public sealed record ChartRectNode(double X, double Y, double Width, double Height, double Radius = 0) : ChartShapeNode;

/// <summary>Any shape, as a path.</summary>
/// <param name="Path">The outline.</param>
public sealed record ChartPathNode(ChartPath Path) : ChartShapeNode;

/// <summary>Where a text sits around its position.</summary>
public enum ChartAnchor
{
    /// <summary>The text starts at the position.</summary>
    Start,
    /// <summary>The text is centered on the position.</summary>
    Middle,
    /// <summary>The text ends at the position.</summary>
    End,
}

/// <summary>A text on one line, centered vertically on its position.</summary>
/// <param name="Text">The text.</param>
/// <param name="X">The x of the anchor.</param>
/// <param name="Y">The y of the middle of the text.</param>
public sealed record ChartTextNode(string Text, double X, double Y) : ChartNode
{
    /// <summary>Which part of the text is at <see cref="X"/>.</summary>
    public ChartAnchor Anchor { get; init; } = ChartAnchor.Middle;
    /// <summary>The size of the text in pixels.</summary>
    public double Size { get; init; } = 11;
    /// <summary>The color of the text.</summary>
    public ChartColor Color { get; init; } = ChartColor.Muted;
    /// <summary>Draws the text in a heavier weight.</summary>
    public bool Strong { get; init; }
    /// <summary>The rotation around the position, in degrees, clockwise.</summary>
    public double Rotation { get; init; }
    /// <summary>
    /// What the text is drawn over, when it can be something else than the page. Over the color of a shape, the text is black or white, whichever reads better, in place
    /// of <see cref="Color"/>. Over <see cref="ChartColor.Background"/>, it keeps its color and gets an edge in the color of the page, for lines that pass under it.
    /// </summary>
    public ChartColor? Over { get; init; }
}

/// <summary>What a layer of a scene holds.</summary>
public enum ChartLayerKind
{
    /// <summary>The grid, under everything else.</summary>
    Grid,
    /// <summary>The shapes of one mark.</summary>
    Mark,
    /// <summary>The lines, labels and titles of the axes.</summary>
    Axis,
    /// <summary>The rectangle of a selection: see <see cref="ChartRenderOptions.Brush"/>.</summary>
    Brush,
}

/// <summary>Shapes drawn together.</summary>
/// <param name="Kind">What the layer holds.</param>
/// <param name="Name">A name for tests and styles: the id of the mark, or its kind.</param>
/// <param name="Clip">Whether the shapes are cut at the edges of the plot.</param>
/// <param name="Nodes">The shapes in paint order.</param>
public sealed record ChartLayer(ChartLayerKind Kind, string Name, bool Clip, IReadOnlyList<ChartNode> Nodes)
{
    /// <summary>The position in <see cref="ChartScene.Panels"/> of the panel whose edges cut the shapes.</summary>
    public int Panel { get; init; }
}

/// <summary>A plot of the scene: the whole of it, or the part of one value when the chart is cut with <see cref="ChartMark{T}.FacetBy"/>.</summary>
/// <param name="Title">The title over the panel, empty for a chart that is not cut.</param>
/// <param name="Value">The value the panel stands for, or no value.</param>
/// <param name="Left">The left side of the plot.</param>
/// <param name="Top">The top side of the plot.</param>
/// <param name="Right">The right side of the plot.</param>
/// <param name="Bottom">The bottom side of the plot.</param>
public sealed record ChartPanel(string Title, ChartValue Value, double Left, double Top, double Right, double Bottom)
{
    // How far a shape can go past the sides before it is cut: a dot on the edge stays whole, and does not reach the next panel.
    internal double Bleed { get; init; }

    internal double DistanceTo(double x, double y)
    {
        double dx = Math.Max(0, Math.Max(Left - x, x - Right)), dy = Math.Max(0, Math.Max(Top - y, y - Bottom));
        return dx * dx + dy * dy;
    }
}

/// <summary>A name and its value, in a tooltip or a table.</summary>
/// <param name="Label">The name, which can be empty.</param>
/// <param name="Value">The value as text.</param>
public readonly record struct ChartField(string Label, string Value)
{
    // What the value is written from, when it is not a text.
    internal ChartValue Raw { get; init; }
}

/// <summary>One value of the data the reader can reach with the pointer or the keyboard.</summary>
public sealed record ChartPoint
{
    /// <summary>The position in <see cref="ChartScene.Points"/>.</summary>
    public int Index { get; internal init; }
    /// <summary>The position in <see cref="ChartScene.Panels"/> of the panel the value is in.</summary>
    public int Panel { get; internal init; }
    /// <summary>The x of the value.</summary>
    public double X { get; init; }
    /// <summary>The y of the value.</summary>
    public double Y { get; init; }
    /// <summary>What names the value: its position on the index axis, or its own name.</summary>
    public string Title { get; init; } = "";
    /// <summary>The series, or null when the chart does not name one.</summary>
    public string? Series { get; init; }
    /// <summary>What the value measures: the label of its axis, or an empty text.</summary>
    public string Label { get; init; } = "";
    /// <summary>The value as text.</summary>
    public string Value { get; init; } = "";
    /// <summary>The value as a number, or null when it is not one.</summary>
    public double? Number { get; init; }
    /// <summary>The vertical axis the value is read on.</summary>
    public ChartYAxis Axis { get; internal init; }
    /// <summary>What else the tooltip says about the value.</summary>
    public IReadOnlyList<ChartField> Fields { get; init; } = [];
    /// <summary>The color of the value.</summary>
    public ChartColor Color { get; init; }
    /// <summary>The row the value comes from.</summary>
    public object? Datum { get; init; }
    /// <summary>Whether to put a dot on the value while it has the focus.</summary>
    public bool Marker { get; init; }

    internal HitArea? Hit { get; init; }
    // Where the value stands along the axis it is grouped by, when its own center is elsewhere (a bar beside others in one band).
    internal double? Along { get; init; }
    // For an item read on both axes (a dot): the name of the axis its title is on, and the name of the item.
    internal string? Across { get; init; }
    internal string? Name { get; init; }
    // What the title and the value are written from. None: the title is a text of its own, and the value is Number, or a text without one.
    internal ChartValue Key { get; init; }
    internal ChartValue Raw { get; init; }
}

/// <summary>The values that share a tooltip: a column, a row or one item.</summary>
/// <param name="Title">What the tooltip is about.</param>
/// <param name="X">The x the tooltip points at.</param>
/// <param name="Y">The y the tooltip points at.</param>
/// <param name="Points">The values.</param>
/// <param name="Rows">The lines of the tooltip, one per value, or the fields of a single item. The color is that of the value.</param>
public sealed record ChartFocusGroup(string Title, double X, double Y, IReadOnlyList<ChartPoint> Points, IReadOnlyList<ChartTooltipRow> Rows)
{
    /// <summary>The position in <see cref="ChartScene.Panels"/> of the panel the values are in.</summary>
    public int Panel => Points.Count == 0 ? 0 : Points[0].Panel;

    /// <summary>The tooltip as one sentence, for a screen reader.</summary>
    public string Text => (Title.Length > 0 && Rows.Count > 0 ? Title + ": " : Title) + string.Join(", ", Rows.Select(r => r.Label.Length > 0 ? r.Label + " " + r.Value : r.Value));
}

/// <summary>A line of a tooltip.</summary>
/// <param name="Label">The series or the name of the field.</param>
/// <param name="Value">The value as text.</param>
/// <param name="Color">The color of the series, or null for a line that has none.</param>
public readonly record struct ChartTooltipRow(string Label, string Value, ChartColor? Color);

/// <summary>A series in the legend.</summary>
/// <param name="Name">The name of the series.</param>
/// <param name="Color">Its color.</param>
/// <param name="Slot">Its position among the series, which sets its symbol, and its dash or its texture when the chart has patterns.</param>
/// <param name="Shape">What to show beside the name.</param>
/// <param name="Hidden">Whether the series is left out of the drawing.</param>
public sealed record ChartLegendItem(string Name, ChartColor Color, int Slot, ChartLegendShape Shape, bool Hidden)
{
    private readonly string? _text;

    /// <summary>What the legend writes: the name of the series, and the axis it is read on when that is the one on the right.</summary>
    public string Text { get => _text ?? Name; init => _text = value; }

    /// <summary>The vertical axis the series is read on.</summary>
    public ChartYAxis Axis { get; init; }

    /// <summary>The dashes and gaps the line of the series sets itself, or null when it sets none. An empty list is a solid line.</summary>
    public IReadOnlyList<float>? Dash { get; init; }

    /// <summary>Whether the series also differ by a texture and a dash, which come from <see cref="Slot"/>: see <see cref="ChartColorScale.Patterns"/>.</summary>
    public bool Patterns { get; init; }

    internal int Texture => Patterns && Shape == ChartLegendShape.Fill ? Slot % 4 : 0;
}

/// <summary>What the legend shows beside the name of a series.</summary>
public enum ChartLegendShape
{
    /// <summary>A piece of line with its dash.</summary>
    Line,
    /// <summary>A square of its color, with its texture if it has one.</summary>
    Fill,
    /// <summary>The symbol of its dots.</summary>
    Symbol,
    /// <summary>A light square with an outline.</summary>
    Tint,
    /// <summary>A disc, as the bubbles of a chart.</summary>
    Disc,
}

/// <summary>The legend of a scale of numbers.</summary>
/// <param name="Label">What the color stands for.</param>
/// <param name="Min">The lowest value as text.</param>
/// <param name="Max">The highest value as text.</param>
/// <param name="Steps">Colors from the lowest value to the highest.</param>
public sealed record ChartColorLegend(string? Label, string Min, string Max, IReadOnlyList<ChartColor> Steps);

/// <summary>The data of a chart as a table, which every renderer offers beside the drawing.</summary>
/// <param name="Headers">The header of each column.</param>
/// <param name="Rows">The cells of each row. The first ones name the row: see <see cref="RowHeaders"/>.</param>
public sealed record ChartTable(IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows)
{
    /// <summary>How many cells at the start of a row name it: one, or two when the first is a panel.</summary>
    public int RowHeaders { get; init; } = 1;

    /// <summary>
    /// The cells of <see cref="Rows"/> before they are written: a number, a date, or the text itself when the cell has no single value (a range, a share). Use it to export
    /// or to sort the data, where <see cref="Rows"/> holds rounded texts in the culture of the chart.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<ChartValue>> Values { get; init; } = [];
}

/// <summary>A chart laid out for a size: what to draw, in order, and what the reader can reach. It knows nothing of the renderer.</summary>
public sealed record ChartScene
{
    /// <summary>The width in pixels.</summary>
    public double Width { get; init; }
    /// <summary>The height in pixels.</summary>
    public double Height { get; init; }
    /// <summary>The left side of the plot.</summary>
    public double PlotLeft { get; init; }
    /// <summary>The top side of the plot.</summary>
    public double PlotTop { get; init; }
    /// <summary>The right side of the plot.</summary>
    public double PlotRight { get; init; }
    /// <summary>The bottom side of the plot.</summary>
    public double PlotBottom { get; init; }
    /// <summary>The plots, in reading order: one, or one per value of <see cref="ChartMark{T}.FacetBy"/>. <see cref="PlotLeft"/> and the other sides are around all of them.</summary>
    public IReadOnlyList<ChartPanel> Panels { get; init; } = [];
    /// <summary>The layers in paint order.</summary>
    public IReadOnlyList<ChartLayer> Layers { get; init; } = [];
    /// <summary>The values the reader can reach.</summary>
    public IReadOnlyList<ChartPoint> Points { get; init; } = [];
    /// <summary>The values by tooltip, in the order the arrow keys follow.</summary>
    public IReadOnlyList<ChartFocusGroup> Groups { get; init; } = [];
    /// <summary>How <see cref="Groups"/> are made: by column, by row, by item or not at all.</summary>
    public ChartFocus Focus { get; init; }
    /// <summary>The series, empty when the chart shows no legend.</summary>
    public IReadOnlyList<ChartLegendItem> Legend { get; init; } = [];
    /// <summary>The scale of numbers the colors follow, or null.</summary>
    public ChartColorLegend? ColorLegend { get; init; }
    /// <summary>A sentence that says what the chart shows, for a reader who does not see it.</summary>
    public string Description { get; init; } = "";
    /// <summary>The data as a table.</summary>
    public ChartTable Table { get; init; } = new([], []);
    /// <summary>Whether there is nothing to draw: no row, or no row with a value.</summary>
    public bool IsEmpty { get; init; }

    /// <summary>The part of the chart that shows, or null for all of it. Its ranges are those the scales could take: whole categories, and no further than the axis goes.</summary>
    public ChartViewport? Viewport { get; init; }
    /// <summary>The selection that shows, or null.</summary>
    public ChartBrush? Brush { get; init; }
    /// <summary>The directions of <see cref="ChartDefinition.Zoom"/> that have an axis every panel shares.</summary>
    public ChartAxes Zoomable { get; init; }
    /// <summary>The directions of <see cref="ChartDefinition.Brush"/> that have an axis.</summary>
    public ChartAxes Brushable { get; init; }

    internal IReadOnlyList<Plot> Plots { get; init; } = [];
    internal ChartTexts Texts { get; init; } = new();
    internal CultureInfo Culture { get; init; } = CultureInfo.InvariantCulture;

    // The left axis stands for both: they move together.
    internal ChartWindow? WindowX => Plots is [{ HasX: true } plot, ..] ? ChartWindow.Of(plot.X) : null;
    internal ChartWindow? WindowY => Plots is [{ HasY: true } left, ..] ? ChartWindow.Of(left.Y) : Plots is [{ HasRight: true } right, ..] ? ChartWindow.Of(right.Y2) : null;

    // Whether there is a part smaller than the one that shows.
    internal bool CanZoomIn => (Zoomable.HasFlag(ChartAxes.X) && WindowX is { } x && x.To - x.From > x.Least + 1e-9) || (Zoomable.HasFlag(ChartAxes.Y) && WindowY is { } y && y.To - y.From > y.Least + 1e-9);

    /// <summary>What shows, in a sentence for a screen reader.</summary>
    internal string ViewText => Viewport is { } view ? string.Format(Culture, Texts.Showing, RangesOf(view.X, view.Y, view.Y2)) : Texts.ShowingAll;

    /// <summary>What is selected, in a sentence for a screen reader.</summary>
    internal string BrushText => Brush is not { } brush ? Texts.SelectionCleared
        : string.Format(Culture, Texts.Selected, Panels.FirstOrDefault(p => !brush.Facet.IsNone && p.Value == brush.Facet) is { } panel ? $"{panel.Title}, {RangesOf(brush.X, brush.Y, brush.Y2)}" : RangesOf(brush.X, brush.Y, brush.Y2));

    /// <summary>The value of the x axis at a position: a number, a date, or the category whose band it is in. No value outside the plot, or in a chart without an x axis.</summary>
    /// <param name="x">The x in the scene.</param>
    /// <param name="panel">The position in <see cref="Panels"/> of the panel to read.</param>
    public ChartValue InvertX(double x, int panel = 0) => Plots[panel] is { HasX: true } plot ? plot.X.Invert(x) : default;

    /// <summary>The value of a y axis at a position.</summary>
    /// <param name="y">The y in the scene.</param>
    /// <param name="axis">The axis on the left, or the one on the right.</param>
    /// <param name="panel">The position in <see cref="Panels"/> of the panel to read.</param>
    public ChartValue InvertY(double y, ChartYAxis axis = ChartYAxis.Primary, int panel = 0) =>
        axis == ChartYAxis.Primary ? Plots[panel] is { HasY: true } left ? left.Y.Invert(y) : default : Plots[panel] is { HasRight: true } right ? right.Y2.Invert(y) : default;

    /// <summary>What shows after a zoom, in the directions of <see cref="Zoomable"/>: give it to <see cref="ChartRenderOptions.Viewport"/>.</summary>
    /// <param name="factor">How much larger the drawing gets: 2 shows half as much, 0.5 twice as much.</param>
    /// <param name="x">The x in the scene that stays in place, or null for the middle.</param>
    /// <param name="y">The y in the scene that stays in place, or null for the middle.</param>
    /// <returns>The new viewport, or null when all of the chart shows.</returns>
    public ChartViewport? Zoom(double factor, double? x = null, double? y = null)
    {
        if (!(factor > 0) || !double.IsFinite(factor)) throw new ArgumentOutOfRangeException(nameof(factor), factor, "The factor of a zoom is a positive number.");
        var panel = Panels[PanelAt(x ?? PlotLeft, y ?? PlotTop)];
        return Show(WindowX?.Zoom(factor, Share(x, panel.Left, panel.Right)), WindowY?.Zoom(factor, Share(y, panel.Top, panel.Bottom)));

        static double Share(double? at, double low, double high) => at is { } place ? Math.Clamp((place - low) / Math.Max(1, high - low), 0, 1) : 0.5;
    }

    /// <summary>What shows after a move, in the directions of <see cref="Zoomable"/>. It stops at the ends of the axes.</summary>
    /// <param name="x">How far to the right, as a share of what shows: 0.5 is half of it.</param>
    /// <param name="y">How far down.</param>
    /// <returns>The new viewport, or null when all of the chart shows.</returns>
    public ChartViewport? Pan(double x, double y = 0) => Show(WindowX?.Pan(x), WindowY?.Pan(y));

    /// <summary>The selection between two positions, in the directions of <see cref="Brushable"/>: give it to <see cref="ChartRenderOptions.Brush"/>. It stays in the panel of the first one.</summary>
    /// <param name="x1">The x of a corner in the scene.</param>
    /// <param name="y1">The y of that corner.</param>
    /// <param name="x2">The x of the opposite corner.</param>
    /// <param name="y2">The y of the opposite corner.</param>
    /// <returns>The selection, or null when the chart has no direction to select in.</returns>
    public ChartBrush? Select(double x1, double y1, double x2, double y2)
    {
        if (Brushable == ChartAxes.None) return null;
        var plot = Plots[PanelAt(x1, y1)];
        var tall = Brushable.HasFlag(ChartAxes.Y);
        return new()
        {
            X = Brushable.HasFlag(ChartAxes.X) ? ChartWindows.Between(plot.X, x1, x2) : null,
            Y = tall && plot.HasY ? ChartWindows.Between(plot.Y, y1, y2) : null,
            Y2 = tall && plot.HasRight ? ChartWindows.Between(plot.Y2, y1, y2) : null,
            Facet = plot.Panel.Value,
        };
    }

    // A direction the reader cannot zoom in keeps what the app shows of it.
    internal ChartViewport? Show(ChartWindow? x, ChartWindow? y)
    {
        var plot = Plots[0];
        bool wide = Zoomable.HasFlag(ChartAxes.X), tall = Zoomable.HasFlag(ChartAxes.Y);
        var next = new ChartViewport
        {
            X = wide && x is { } across ? ChartWindows.RangeOf(plot.X, across) : Viewport?.X,
            Y = tall && y is { } along && plot.HasY ? ChartWindows.RangeOf(plot.Y, along) : Viewport?.Y,
            Y2 = tall && y is { } right && plot.HasRight ? ChartWindows.RangeOf(plot.Y2, right) : Viewport?.Y2,
        };
        return next is { X: null, Y: null, Y2: null } ? null : next;
    }

    private string RangesOf(ChartRange? x, ChartRange? y, ChartRange? y2)
    {
        var plot = Plots[0];
        return string.Join(", ", new (ChartRange? Range, PlacedScale Scale)[] { (x, plot.X), (y, plot.Y), (y2, plot.Y2) }.Where(r => r.Range is not null).Select(r =>
        {
            var (from, to) = (r.Scale.Text(r.Range!.From), r.Scale.Text(r.Range.To));
            return from == to ? from : string.Format(Culture, Texts.RangeOf, from, to);
        }));
    }

    /// <summary>The tooltip for a position, or -1: the item under it, else the nearest column, row or item within reach.</summary>
    /// <param name="x">The x in the scene.</param>
    /// <param name="y">The y in the scene.</param>
    /// <param name="reach">How far an item can be when the chart focuses items, in pixels.</param>
    /// <returns>The position in <see cref="Groups"/>, or -1.</returns>
    public int GroupAt(double x, double y, double reach = 40)
    {
        if (Groups.Count == 0 || x < 0 || y < 0 || x > Width || y > Height) return -1;
        // Only the panel under the position answers, or the closest one between two.
        var panel = Panels.Count > 1 ? PanelAt(x, y) : -1;
        var best = -1;
        var distance = double.MaxValue;
        for (var g = Groups.Count - 1; g >= 0; g--)
        {
            var group = Groups[g];
            if (panel >= 0 && group.Panel != panel) continue;
            double d;
            if (Focus == ChartFocus.X) d = Math.Abs(group.X - x);
            else if (Focus == ChartFocus.Y) d = Math.Abs(group.Y - y);
            else if (group.Points[0].Hit is { } hit) d = hit.Contains(x, y) ? 0 : double.MaxValue;
            else d = Math.Sqrt((group.X - x) * (group.X - x) + (group.Y - y) * (group.Y - y));
            if (d < distance)
            {
                distance = d;
                best = g;
            }
        }
        return Focus == ChartFocus.Nearest && distance > reach ? -1 : best;
    }

    /// <summary>The panel at a position, or the closest one.</summary>
    /// <param name="x">The x in the scene.</param>
    /// <param name="y">The y in the scene.</param>
    /// <returns>The position in <see cref="Panels"/>.</returns>
    public int PanelAt(double x, double y)
    {
        var best = 0;
        for (var i = 1; i < Panels.Count; i++)
        {
            if (Panels[i].DistanceTo(x, y) < Panels[best].DistanceTo(x, y)) best = i;
        }
        return best;
    }

    /// <summary>The value of a group nearest to a position: the bar or the slice under it, else the closest value.</summary>
    /// <param name="group">The position in <see cref="Groups"/>.</param>
    /// <param name="x">The x in the scene.</param>
    /// <param name="y">The y in the scene.</param>
    public ChartPoint PointAt(int group, double x, double y)
    {
        var points = Groups[group].Points;
        return points.LastOrDefault(p => p.Hit?.Contains(x, y) == true)
            ?? points.MinBy(p => (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y))!;
    }
}

/// <summary>Where a shape can be touched.</summary>
internal readonly record struct HitArea(double A, double B, double C, double D, double Inner, double Outer, bool Sector)
{
    public static HitArea Rect(double x, double y, double width, double height) => new(x, y, width, height, 0, 0, false);

    /// <summary>A slice, with its angles clockwise from the top in radians.</summary>
    public static HitArea Slice(double cx, double cy, double from, double to, double inner, double outer) => new(cx, cy, from, to, inner, outer, true);

    public bool Contains(double x, double y)
    {
        if (!Sector) return x >= A && y >= B && x <= A + C && y <= B + D;
        double dx = x - A, dy = y - B;
        var r = Math.Sqrt(dx * dx + dy * dy);
        if (r < Inner || r > Outer) return false;
        var angle = Math.Atan2(dx, -dy);
        if (angle < 0) angle += 2 * Math.PI;
        return angle >= C && angle <= D;
    }
}
