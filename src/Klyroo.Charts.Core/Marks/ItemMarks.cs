using Klyroo.Charts.Internal;

namespace Klyroo.Charts;

/// <summary>One symbol per row, at two values: a scatter chart, or bubbles with <see cref="Size"/>. Created by <see cref="Mark.Dot"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record DotMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _x, _y;

    internal DotMark(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        (_x, _y) = (x, y);
    }

    /// <summary>A third measure, which sets the area of the symbol: twice the size looks twice as large. A missing or negative size gets the smallest symbol.</summary>
    public Func<T, ChartValue>? Size { get; init; }

    /// <summary>What <see cref="Size"/> measures, in the tooltip and the data table.</summary>
    public string? SizeLabel { get; init; }

    /// <summary>The radius of a symbol in pixels, or of the largest one with <see cref="Size"/> (22 then).</summary>
    public double? Radius { get; init; }

    internal override string KindName => "dot";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        plan.Name(plan.Texts.Scatter);
        var rows = new List<(ChartValue X, ChartValue Y, double Size, SeriesLook Look, double? Number, T Row)>(Rows.Count);
        foreach (var row in Rows)
        {
            var (look, number) = PaintOf(plan, row, Size is null || plan.Colors.Patterns ? ChartLegendShape.Symbol : ChartLegendShape.Disc);
            ChartValue x = _x(row), y = _y(row);
            if (x.IsNone || y.IsNone || plan.Colors.Hidden(look.Name)) continue;
            plan.X.Add(x);
            plan.Y.Add(y);
            rows.Add((x, y, Size?.Invoke(row).Number ?? double.NaN, look, number, row));
        }
        var largest = rows.Select(r => r.Size).Where(double.IsFinite).DefaultIfEmpty(0).Max();
        return b =>
        {
            // A bubble lets the ones under it show; a dot has a ring in the color of the page, unless it is too small for one. A shade of a scale can be as light as the page, so it has an outline.
            var outline = rows.Exists(r => r.Number is not null);
            var style = Size is not null ? new ChartStyle { FillOpacity = 0.5, StrokeWidth = 1.5 } : new ChartStyle { Stroke = Radius < 4 ? (ChartColor?)null : ChartColor.Background };
            var drawn = new List<(double Size, ChartPathNode Node)>(rows.Count);
            foreach (var r in rows)
            {
                if (b.X.At(r.X) is not { } x || b.Y.At(r.Y) is not { } y) continue;
                if (outline || Size is not null) style = style with { Stroke = r.Look.Color };
                var radius = Size is null ? Radius ?? 5 : Math.Max(3, largest > 0 && r.Size > 0 ? Math.Sqrt(r.Size / largest) * (Radius ?? 22) : 3);
                var color = r.Number is { } n && double.IsFinite(n) ? b.Colors.Number(n) : r.Look.Color;
                var point = -1;
                if (Focusable)
                {
                    var fields = new List<ChartField>();
                    if (Size is not null && double.IsFinite(r.Size)) fields.Add(new(SizeLabel ?? string.Format(b.Culture, plan.Texts.SizeOf, r.Look.Name ?? b.Y.Axis.Label ?? plan.Texts.Value), ChartValue.Of(r.Size).ToText(null, b.Culture)) { Raw = r.Size });
                    if (r.Number is { } value && double.IsFinite(value)) fields.Add(new(b.Colors.Label, b.Colors.Text(value)) { Raw = value });
                    point = b.Point(new ChartPoint
                    {
                        X = x,
                        Y = y,
                        Across = b.X.Axis.Label ?? "x",
                        Name = Detail?.Invoke(r.Row),
                        Title = b.X.Text(r.X),
                        Series = r.Look.Name,
                        Key = r.X,
                        Raw = r.Y,
                        Label = b.Y.Axis.Label ?? "y",
                        Value = b.Y.Text(r.Y),
                        Number = r.Y.Kind == ChartValueKind.Number ? r.Y.Number : null,
                        Fields = fields,
                        Color = color,
                        Datum = r.Row,
                        Marker = true,
                    });
                }
                drawn.Add((double.IsFinite(r.Size) ? r.Size : 0, new ChartPathNode(ChartPath.Symbol(r.Look.Name is null ? 0 : Size is null ? r.Look.Slot : r.Look.Mark, x, y, radius)) { Point = point, Style = style with { Fill = color } }));
            }
            // The largest bubble first, so that a small one is never under it. The points keep the order of the rows, which is the one the summary and the table read.
            foreach (var (_, node) in drawn.OrderByDescending(d => d.Size)) b.Add(node);
        };
    }
}

/// <summary>A rectangle between two values on each axis: the bars of a histogram, or any region. Created by <see cref="Mark.RectY"/> and <see cref="Mark.Rect"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record RectMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _x1, _x2, _y2;
    private readonly Func<T, ChartValue>? _y1;

    internal RectMark(IEnumerable<T> rows, Func<T, ChartValue> x1, Func<T, ChartValue> x2, Func<T, ChartValue>? y1, Func<T, ChartValue> y2) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(x1);
        ArgumentNullException.ThrowIfNull(x2);
        ArgumentNullException.ThrowIfNull(y2);
        (_x1, _x2, _y1, _y2) = (x1, x2, y1, y2);
    }

    internal override string KindName => "rect";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        if (_y1 is null)
        {
            plan.Name(plan.Texts.Bar);
            plan.Y.FromZero = true;
            if (Focusable) plan.Prefer(ChartFocus.X);
        }
        var rows = new List<(ChartValue X1, ChartValue X2, ChartValue Y1, ChartValue Y2, SeriesLook Look, double? Number, T Row)>(Rows.Count);
        foreach (var row in Rows)
        {
            var (look, number) = PaintOf(plan, row, ChartLegendShape.Fill);
            ChartValue x1 = _x1(row), x2 = _x2(row), y1 = _y1?.Invoke(row) ?? 0d, y2 = _y2(row);
            if (x1.IsNone || x2.IsNone || y1.IsNone || y2.IsNone || plan.Colors.Hidden(look.Name)) continue;
            plan.X.Add(x1);
            plan.X.Add(x2);
            plan.Y.Add(y2);
            if (_y1 is not null) plan.Y.Add(y1);
            rows.Add((x1, x2, y1, y2, look, number, row));
        }
        return b =>
        {
            foreach (var r in rows)
            {
                if (b.X.At(r.X1) is not { } left || b.X.At(r.X2) is not { } right || b.Y.At(r.Y2) is not { } top) continue;
                var bottom = b.Y.At(r.Y1) ?? b.Y.Start;
                double x = Math.Min(left, right), w = Math.Abs(right - left), y = Math.Min(top, bottom), h = Math.Abs(bottom - top);
                var color = r.Number is { } n && double.IsFinite(n) ? b.Colors.Number(n) : r.Look.Color;
                var point = -1;
                if (Focusable)
                {
                    point = b.Point(new ChartPoint
                    {
                        X = x + w / 2,
                        Y = _y1 is null ? top : y + h / 2,
                        Title = $"{b.X.Text(r.X1)} – {b.X.Text(r.X2)}",
                        Series = r.Look.Name,
                        Label = r.Number is null ? b.Y.Axis.Label ?? "" : b.Colors.Label,
                        Value = r.Number is { } value ? b.Colors.Text(value) : _y1 is null ? b.Y.Text(r.Y2) : $"{b.Y.Text(r.Y1)} – {b.Y.Text(r.Y2)}",
                        Raw = r.Number is { } own ? own : _y1 is null ? r.Y2 : $"{b.Y.Text(r.Y1)} – {b.Y.Text(r.Y2)}",
                        Number = r.Number ?? r.Y2.Number,
                        Fields = DetailOf(r.Row),
                        Color = color,
                        Datum = r.Row,
                        Hit = HitArea.Rect(x, y, Math.Max(1, w), Math.Max(1, h)),
                    });
                }
                // A pixel between neighbors shows where one ends.
                if (h < 0.01) continue;
                var style = new ChartStyle { Fill = color, Texture = r.Number is null ? r.Look.Texture : 0 };
                (x, w) = (x + 0.75, Math.Max(0.5, w - 1.5));
                var radius = Math.Min(4, Math.Min(w / 3, h));
                b.Add(_y1 is null && radius >= 0.5 ? new ChartPathNode(Outlines.Bar(x, y, w, h, radius, false, top < bottom)) { Point = point, Style = style } : new ChartRectNode(x, y, w, h, _y1 is null ? 0 : Math.Min(2, radius)) { Point = point, Style = style });
            }
        };
    }
}

/// <summary>A cell per pair of categories, colored by a value: a heatmap. Created by <see cref="Mark.Cell"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record CellMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _x, _y;

    internal CellMark(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y, Func<T, ChartValue> value) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        ArgumentNullException.ThrowIfNull(value);
        (_x, _y, ColorBy) = (x, y, value);
    }

    /// <summary>Whether to write the value in its cell, where it fits.</summary>
    public bool ShowValue { get; init; }

    /// <summary>The radius of the corners.</summary>
    public double Radius { get; init; } = 4;

    internal override string KindName => "cell";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        foreach (var axis in new[] { plan.X, plan.Y })
        {
            axis.Bands = true;
            axis.Padding = 0.06;
        }
        plan.Tiles = true;
        var rows = new List<(ChartValue X, ChartValue Y, SeriesLook Look, double? Number, T Row)>(Rows.Count);
        foreach (var row in Rows)
        {
            var (look, number) = PaintOf(plan, row, ChartLegendShape.Fill);
            ChartValue x = _x(row), y = _y(row);
            if (x.IsNone || y.IsNone || plan.Colors.Hidden(look.Name)) continue;
            plan.X.Add(x);
            plan.Y.Add(y);
            // A cell with no value keeps its place, empty.
            if (number is { } n && !double.IsFinite(n)) continue;
            rows.Add((x, y, look, number, row));
        }
        return b =>
        {
            double w = Math.Max(1, b.X.Band), h = Math.Max(1, b.Y.Band);
            foreach (var r in rows)
            {
                if (b.X.At(r.X) is not { } x || b.Y.At(r.Y) is not { } y) continue;
                var color = r.Number is { } n ? b.Colors.Number(n) : r.Look.Color;
                var text = r.Number is { } value ? b.Colors.Text(value) : r.Look.Name ?? "";
                var point = -1;
                if (Focusable)
                {
                    point = b.Point(new ChartPoint
                    {
                        X = x,
                        Y = y,
                        Title = b.X.Text(r.X),
                        Key = r.X,
                        Series = b.Y.Text(r.Y),
                        Label = b.Colors.Label,
                        Value = text,
                        Number = r.Number,
                        Fields = DetailOf(r.Row),
                        Color = color,
                        Datum = r.Row,
                        Hit = HitArea.Rect(x - w / 2, y - h / 2, w, h),
                    });
                }
                b.Add(new ChartRectNode(x - w / 2, y - h / 2, w, h, Math.Min(Radius, Math.Min(w, h) / 2)) { Point = point, Style = new() { Fill = color, Texture = r.Number is null ? r.Look.Texture : 0 } });
                if (ShowValue && ChartText.Width(text) + 4 <= w && h >= 14) b.Add(new ChartTextNode(text, x, y) { Color = ChartColor.Highlighted, Over = r.Number is null && r.Look.Texture > 0 ? ChartColor.Background : color, Point = point });
            }
        };
    }
}

/// <summary>The spread of the values of each category: the median, the middle half, the reach of the ordinary values and the outliers. Created by <see cref="Mark.BoxY"/> and <see cref="Mark.BoxX"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record BoxMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _category, _value;
    private readonly bool _across;

    internal BoxMark(IEnumerable<T> rows, Func<T, ChartValue> category, Func<T, ChartValue> value, bool across) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(value);
        (_category, _value, _across) = (category, value, across);
    }

    /// <summary>The widest a box gets, in pixels.</summary>
    public double MaxWidth { get; init; } = 48;

    internal override string KindName => "box";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        if (Focusable) plan.Prefer(_across ? ChartFocus.Y : ChartFocus.X);
        var look = OwnLook(plan, ChartLegendShape.Fill);
        var (categories, values) = _across ? (plan.Y, plan.X) : (plan.X, plan.Y);
        categories.Bands = true;
        var boxes = new List<(ChartValue Category, double[] Sorted)>();
        if (!plan.Colors.Hidden(look.Name))
        {
            foreach (var group in Rows.Select(r => (Category: _category(r), Value: _value(r).Number)).Where(r => !r.Category.IsNone && double.IsFinite(r.Value)).GroupBy(r => r.Category))
            {
                categories.Add(group.Key);
                foreach (var v in group) values.Add(v.Value);
                boxes.Add((group.Key, group.Select(v => v.Value).Order().ToArray()));
            }
        }
        var label = (_across ? plan.Definition.X.Label : plan.YAxis.Label) ?? "";
        return b =>
        {
            var (along, scale) = _across ? (b.Y, b.X) : (b.X, b.Y);
            var half = Math.Min(along.Band > 0 ? along.Band : 24, MaxWidth) / 2;
            var line = new ChartStyle { Stroke = look.Color, StrokeWidth = 1.5 };
            foreach (var (category, sorted) in boxes)
            {
                double q1 = ChartTransform.Quantile(sorted, 0.25), q2 = ChartTransform.Quantile(sorted, 0.5), q3 = ChartTransform.Quantile(sorted, 0.75);
                var reach = 1.5 * (q3 - q1);
                double low = sorted.First(v => v >= q1 - reach), high = sorted.Last(v => v <= q3 + reach);
                if (along.At(category) is not { } center || scale.At(q1) is not { } a || scale.At(q2) is not { } m || scale.At(q3) is not { } z || scale.At(low) is not { } l || scale.At(high) is not { } h) continue;
                string Text(double v) => scale.Text(v);
                ChartField Of(string name, double v) => new(name, Text(v)) { Raw = v };
                var point = -1;
                var (x, y, w, t) = _across ? (Math.Min(a, z), center - half, Math.Abs(z - a), half * 2) : (center - half, Math.Min(a, z), half * 2, Math.Abs(z - a));
                if (Focusable)
                {
                    point = b.Point(new ChartPoint
                    {
                        X = _across ? m : center,
                        Y = _across ? center : m,
                        Title = along.Text(category),
                        Key = category,
                        Series = look.Name,
                        Label = label,
                        Value = Text(q2),
                        Number = q2,
                        Fields = [Of("min", sorted[0]), Of("Q1", q1), Of("Q3", q3), Of("max", sorted[^1]), new("n", sorted.Length.ToString("N0", b.Culture)) { Raw = sorted.Length }],
                        Color = look.Color,
                        Datum = category,
                        Hit = _across ? HitArea.Rect(Math.Min(l, h), y, Math.Abs(h - l), t) : HitArea.Rect(x, Math.Min(l, h), w, Math.Abs(h - l)),
                    });
                }
                void Segment(double from, double to, double at1, double at2) =>
                    b.Add((_across ? new ChartLineNode(from, at1, to, at2) : new ChartLineNode(at1, from, at2, to)) with { Style = line, Point = point });
                Segment(l, a, center, center);
                Segment(z, h, center, center);
                Segment(l, l, center - half / 2, center + half / 2);
                Segment(h, h, center - half / 2, center + half / 2);
                b.Add(new ChartRectNode(x, y, w, t, Math.Min(4, Math.Min(w, t) / 2)) { Point = point, Style = new() { Fill = look.Color.WithStrength(0.22), Stroke = look.Color, StrokeWidth = 1.5 } });
                b.Add((_across ? new ChartLineNode(m, center - half, m, center + half) : new ChartLineNode(center - half, m, center + half, m)) with { Point = point, Style = new() { Stroke = look.Color, StrokeWidth = 3 } });
                foreach (var v in sorted.Where(v => v < low || v > high))
                {
                    if (scale.At(v) is not { } at) continue;
                    b.Add(new ChartPathNode(_across ? ChartPath.Symbol(0, at, center, 2.5) : ChartPath.Symbol(0, center, at, 2.5)) { Point = point, Style = new() { Fill = look.Color.WithStrength(0.5), Stroke = look.Color } });
                }
            }
        };
    }
}
