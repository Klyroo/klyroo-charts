using Klyroo.Charts.Internal;

namespace Klyroo.Charts;

/// <summary>A line across the plot at a value, or a band between two: a target, a threshold, a period. Created by <see cref="Mark.RuleY"/>, <see cref="Mark.RuleX"/>, <see cref="Mark.BandY"/> and <see cref="Mark.BandX"/>.</summary>
public sealed record RuleMark : ChartMark
{
    private readonly ChartValue _from, _to;
    private readonly bool _band, _vertical;

    internal RuleMark(ChartValue from, ChartValue? to, bool vertical)
    {
        (_from, _to, _band, _vertical) = (from, to ?? from, to is not null, vertical);
        Focusable = false;
    }

    internal override string KindName => _band ? "band" : "rule";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        if (_from.IsNone || _to.IsNone) return _ => { };
        var axis = _vertical ? plan.X : plan.Y;
        axis.AddReference(_from);
        axis.AddReference(_to);
        var color = Color ?? ChartColor.Neutral;
        var definition = _vertical ? plan.Definition.X : plan.YAxis;
        if (Label is { } name)
        {
            string from = definition.Text(_from, plan.Culture), to = definition.Text(_to, plan.Culture);
            plan.References.Add(_band ? string.Format(plan.Culture, plan.Texts.ReferenceBand, name, from, to) : string.Format(plan.Culture, plan.Texts.ReferenceLine, name, from));
        }
        return b =>
        {
            var scale = _vertical ? b.X : b.Y;
            if (scale.At(_from) is not { } a || scale.At(_to) is not { } z) return;
            var f = b.Frame;
            // Past the sides of a plot that shows a part of an axis, for a drawing that is moved before the next one is there.
            double wide = b.X.Zoomed ? (f.Right - f.Left) / 2 : 0, tall = b.Y.Zoomed ? (f.Bottom - f.Top) / 2 : 0;
            if (_band)
            {
                // Over categories, a band covers the whole of the first and of the last one.
                var half = scale is DiscreteScale d ? d.Step / 2 : 0;
                double low = Math.Min(a, z) - half, size = Math.Abs(z - a) + 2 * half;
                var (x, y, w, h) = _vertical ? (low, f.Top - tall, size, f.Bottom - f.Top + 2 * tall) : (f.Left - wide, low, f.Right - f.Left + 2 * wide, size);
                b.Add(new ChartRectNode(x, y, w, h) { Style = new() { Fill = color, FillOpacity = 0.1 } });
                if (Label is not null) b.Add(new ChartTextNode(ChartText.Fit(Label, _vertical ? Math.Max(40, w - 6) : f.Right - f.Left - 12), _vertical ? x + w / 2 : f.Right - 6, _vertical ? f.Top + 9 : y + Math.Min(h / 2, 10)) { Anchor = _vertical ? ChartAnchor.Middle : ChartAnchor.End, Color = color, Strong = true, Over = ChartColor.Background });
                return;
            }
            var style = new ChartStyle { Stroke = color, StrokeWidth = 1.5, Dash = [5, 4] };
            b.Add((_vertical ? new ChartLineNode(a, f.Top - tall, a, f.Bottom + tall) : new ChartLineNode(f.Left - wide, a, f.Right + wide, a)) with { Style = style });
            if (Label is null) return;
            if (_vertical)
            {
                // On the side of the line that has room for it.
                var left = a + 5 + ChartText.Width(Label) > f.Right;
                b.Add(new ChartTextNode(Label, left ? a - 5 : a + 5, f.Top + 8) { Anchor = left ? ChartAnchor.End : ChartAnchor.Start, Color = color, Strong = true, Over = ChartColor.Background });
            }
            else
            {
                b.Add(new ChartTextNode(Label, f.Right - 2, a - 8 < f.Top ? a + 9 : a - 8) { Anchor = ChartAnchor.End, Color = color, Strong = true, Over = ChartColor.Background });
            }
        };
    }
}

/// <summary>A segment per row between two places: the wick of a candle, a change between two dates, an arrow. Created by <see cref="Mark.Link"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record LinkMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _x1, _y1, _x2, _y2;

    internal LinkMark(IEnumerable<T> rows, Func<T, ChartValue> x1, Func<T, ChartValue> y1, Func<T, ChartValue> x2, Func<T, ChartValue> y2) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(x1);
        ArgumentNullException.ThrowIfNull(y1);
        ArgumentNullException.ThrowIfNull(x2);
        ArgumentNullException.ThrowIfNull(y2);
        (_x1, _y1, _x2, _y2) = (x1, y1, x2, y2);
        Focusable = false;
    }

    /// <summary>The width of the segment in pixels.</summary>
    public double Width { get; init; } = 1.5;

    /// <summary>Whether to draw a head at the second place.</summary>
    public bool Arrow { get; init; }

    internal override string KindName => "link";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        var rows = new List<(ChartValue X1, ChartValue Y1, ChartValue X2, ChartValue Y2, SeriesLook Look, T Row)>(Rows.Count);
        foreach (var row in Rows)
        {
            var look = LookOf(plan, row, ChartLegendShape.Line);
            ChartValue x1 = _x1(row), y1 = _y1(row), x2 = _x2(row), y2 = _y2(row);
            if (x1.IsNone || y1.IsNone || x2.IsNone || y2.IsNone || plan.Colors.Hidden(look.Name)) continue;
            plan.X.Add(x1);
            plan.X.Add(x2);
            plan.Y.Add(y1);
            plan.Y.Add(y2);
            rows.Add((x1, y1, x2, y2, look, row));
        }
        return b =>
        {
            foreach (var r in rows)
            {
                if (b.X.At(r.X1) is not { } x1 || b.Y.At(r.Y1) is not { } y1 || b.X.At(r.X2) is not { } x2 || b.Y.At(r.Y2) is not { } y2) continue;
                var point = -1;
                if (Focusable)
                {
                    point = b.Point(new ChartPoint
                    {
                        X = (x1 + x2) / 2,
                        Y = (y1 + y2) / 2,
                        Title = r.X1 == r.X2 ? b.X.Text(r.X1) : $"{b.X.Text(r.X1)} – {b.X.Text(r.X2)}",
                        Series = r.Look.Name,
                        Key = r.X1 == r.X2 ? r.X1 : default,
                        Label = b.Y.Axis.Label ?? "",
                        Value = $"{b.Y.Text(r.Y1)} – {b.Y.Text(r.Y2)}",
                        Fields = DetailOf(r.Row),
                        Color = r.Look.Color,
                        Datum = r.Row,
                    });
                }
                b.Add(new ChartLineNode(x1, y1, x2, y2) { Point = point, Style = new() { Stroke = r.Look.Color, StrokeWidth = Width } });
                var length = Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
                if (!Arrow || length < 1) continue;
                double ux = (x2 - x1) / length, uy = (y2 - y1) / length, size = 5 + Width;
                b.Add(new ChartPathNode(new ChartPath().MoveTo(x2, y2)
                    .LineTo(x2 - size * (ux + 0.5 * uy), y2 - size * (uy - 0.5 * ux))
                    .LineTo(x2 - size * (ux - 0.5 * uy), y2 - size * (uy + 0.5 * ux)).Close())
                { Point = point, Style = new() { Fill = r.Look.Color } });
            }
        };
    }
}

/// <summary>A text per row: the label of a value. Created by <see cref="Mark.Text"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record TextMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _x, _y;
    private readonly Func<T, string?> _text;

    internal TextMark(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y, Func<T, string?> text) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        ArgumentNullException.ThrowIfNull(text);
        (_x, _y, _text) = (x, y, text);
        Focusable = false;
    }

    /// <summary>How far right of the value the text is, in pixels.</summary>
    public double Dx { get; init; }
    /// <summary>How far below the value the text is, in pixels. A negative number is above.</summary>
    public double Dy { get; init; }
    /// <summary>Which part of the text is at the value.</summary>
    public ChartAnchor Anchor { get; init; } = ChartAnchor.Middle;
    /// <summary>The size of the text in pixels.</summary>
    public double Size { get; init; } = 11;
    /// <summary>Draws the text in a heavier weight.</summary>
    public bool Strong { get; init; }
    /// <summary>
    /// What the text is over. The color of a shape makes the text black or white, whichever reads better on it; <see cref="ChartColor.Background"/> gives the text an edge
    /// in the color of the page, so that a line can pass under it.
    /// </summary>
    public ChartColor? Over { get; init; }

    internal override string KindName => "text";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        var rows = Rows.Select(r => (X: _x(r), Y: _y(r), Text: _text(r))).Where(r => !r.X.IsNone && !r.Y.IsNone && !string.IsNullOrEmpty(r.Text)).ToList();
        foreach (var r in rows)
        {
            plan.X.Add(r.X);
            plan.Y.Add(r.Y);
        }
        return b =>
        {
            foreach (var r in rows)
            {
                if (b.X.At(r.X) is { } x && b.Y.At(r.Y) is { } y) b.Add(new ChartTextNode(r.Text!, x + Dx, y + Dy) { Anchor = Anchor, Size = Size, Strong = Strong, Color = Color ?? ChartColor.Text, Over = Over });
            }
        };
    }
}

/// <summary>Shapes of your own, placed with the scales of the chart. Created by <see cref="Mark.Custom"/>.</summary>
public sealed record CustomMark : ChartMark
{
    private readonly Func<ChartFrame, IEnumerable<ChartNode>> _draw;

    internal CustomMark(Func<ChartFrame, IEnumerable<ChartNode>> draw)
    {
        ArgumentNullException.ThrowIfNull(draw);
        _draw = draw;
        Focusable = false;
    }

    /// <summary>Values the x axis has to hold, when no other mark brings them.</summary>
    public IReadOnlyList<ChartValue> XValues { get; init; } = [];
    /// <summary>Values the y axis has to hold, when no other mark brings them.</summary>
    public IReadOnlyList<ChartValue> YValues { get; init; } = [];

    internal override string KindName => "custom";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        foreach (var x in XValues) plan.X.Add(x);
        foreach (var y in YValues) plan.Y.Add(y);
        // A point index of the caller would name a value of another mark.
        return b => { foreach (var node in _draw(b.Frame)) b.Add(node with { Point = -1 }); };
    }
}
