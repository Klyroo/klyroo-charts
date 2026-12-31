using Klyroo.Charts.Internal;

namespace Klyroo.Charts;

/// <summary>Values joined by a line, one line per series. Created by <see cref="Mark.LineY"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record LineMark<T> : ChartMark<T>
{
    private static readonly float[]?[] Dashes = [null, [7, 4], [2, 4], [9, 4, 2, 4], [1, 3]];
    private readonly Func<T, ChartValue> _x, _y;

    internal LineMark(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        (_x, _y) = (x, y);
    }

    /// <summary>The shape of the line between two values.</summary>
    public ChartCurve Curve { get; init; }

    /// <summary>Break the path when consecutive time coordinates are farther apart than this interval.</summary>
    public TimeSpan? TimeGap { get; init; }

    /// <summary>Whether to draw a symbol on each value.</summary>
    public bool Points { get; init; }

    /// <summary>The width of the line in pixels.</summary>
    public double Width { get; init; } = 2.5;

    /// <summary>The dashes and gaps of the line. By default a line is solid, unless the chart has <see cref="ChartColorScale.Patterns"/>: each series then has its own dash, and an empty list keeps this one solid.</summary>
    public IReadOnlyList<float>? Dash { get; init; }

    /// <summary>Whether the values are joined in the order of the x axis. Turn it off to join them in the order of the rows: a path between two measures over time.</summary>
    public bool Sort { get; init; } = true;

    internal override string KindName => "line";

    internal static IReadOnlyList<float>? DashOf(IReadOnlyList<float>? own, int slot) => own is { Count: > 0 } ? own : own is null ? Dashes[slot % Dashes.Length] : null;

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        plan.Name(plan.Texts.Line);
        if (Focusable) plan.Prefer(ChartFocus.X);
        var rows = new List<(ChartValue X, ChartValue Y, SeriesLook Look, T Row)>(Rows.Count);
        foreach (var row in Rows)
        {
            var look = LookOf(plan, row, ChartLegendShape.Line);
            if (Dash is not null && look.Name is not null) plan.Colors.Dash(look.Slot, Dash);
            if (plan.Colors.Hidden(look.Name)) continue;
            ChartValue x = _x(row), y = _y(row);
            if (x.IsNone) continue;
            plan.X.Add(x);
            plan.Y.Add(y);
            rows.Add((x, y, look, row));
        }
        var label = plan.YAxis.Label ?? "";
        return b =>
        {
            foreach (var series in rows.GroupBy(r => r.Look))
            {
                var look = series.Key;
                var style = new ChartStyle { Stroke = look.Color, StrokeWidth = Width, Dash = DashOf(Dash, look.Mark) };
                var placed = series.Select(r => (X: b.X.At(r.X), Y: b.Y.At(r.Y), From: r)).Where(r => r.X is not null);
                if (Sort) placed = placed.OrderBy(r => r.X);
                var run = new List<(double X, double Y)>();
                var path = new ChartPath();
                var symbols = new List<ChartNode>();
                DateTime? previous = null;
                foreach (var (x, y, from) in placed)
                {
                    if (TimeGap is { } gap && from.X.Kind == ChartValueKind.Time)
                    {
                        if (previous is { } last && (from.X.Time - last).Duration() > gap) Flush();
                        previous = from.X.Time;
                    }
                    if (y is null)
                    {
                        Flush();
                        continue;
                    }
                    run.Add((x!.Value, y.Value));
                    var point = -1;
                    if (Focusable)
                    {
                        point = b.Point(new ChartPoint
                        {
                            X = x.Value,
                            Y = y.Value,
                            Title = b.X.Text(from.X),
                            Key = from.X,
                            Raw = from.Y,
                            Series = look.Name,
                            Label = label,
                            Value = b.Y.Text(from.Y),
                            Number = from.Y.Kind == ChartValueKind.Number ? from.Y.Number : null,
                            Fields = DetailOf(from.Row),
                            Color = look.Color,
                            Datum = from.Row,
                            Marker = true,
                        });
                    }
                    if (Points) symbols.Add(Dot(x.Value, y.Value, look, point));
                }
                Flush();
                if (path.Steps.Count > 0) b.Add(new ChartPathNode(path) { Style = style });
                foreach (var symbol in symbols) b.Add(symbol);

                void Flush()
                {
                    // A value alone between two gaps has no line: a symbol keeps it in sight.
                    if (run.Count == 1 && !Points) symbols.Add(Dot(run[0].X, run[0].Y, look, -1));
                    else if (run.Count > 1) Curves.Trace(path, run, Curve, true);
                    run.Clear();
                }
            }
        };
    }

    private static ChartPathNode Dot(double x, double y, SeriesLook look, int point) =>
        new(ChartPath.Symbol(look.Mark, x, y, 4)) { Point = point, Style = new() { Fill = look.Color, Stroke = ChartColor.Background, StrokeWidth = 1.5 } };
}

/// <summary>The surface under values, or between two values. Created by <see cref="Mark.AreaY"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record AreaMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _x, _y;
    private readonly double? _opacity;

    internal AreaMark(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        (_x, _y) = (x, y);
    }

    /// <summary>The lower edge, for a surface between two values: a range, a margin of error. Without it the surface starts at zero.</summary>
    public Func<T, ChartValue>? From { get; init; }

    /// <summary>How the series share a position: stacked by default.</summary>
    public ChartArrange Arrange { get; init; }

    /// <summary>The shape of the edge between two values.</summary>
    public ChartCurve Curve { get; init; }

    /// <summary>Break the path when consecutive time coordinates are farther apart than this interval.</summary>
    public TimeSpan? TimeGap { get; init; }

    /// <summary>Whether to draw a line along the upper edge.</summary>
    public bool Line { get; init; } = true;

    /// <summary>The opacity of the surface at its top, from 0 to 1. By default 0.35, and 0.9 for series stacked on one another, which nothing shows through.</summary>
    public double Opacity { get => _opacity ?? 0.35; init => _opacity = value; }

    /// <summary>Whether the surface fades toward the axis. Series stacked on one another, and a surface between two values, are flat.</summary>
    public bool Fade { get; init; } = true;

    internal override string KindName => "area";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        if (Arrange == ChartArrange.Group) throw new InvalidOperationException("An area mark cannot place its series side by side: use Stack, Normalize, Center or Overlap, or a bar mark.");
        plan.Name(plan.Texts.Area);
        if (Focusable) plan.Prefer(ChartFocus.X);
        var arrange = Arrange == ChartArrange.Auto ? From is null ? ChartArrange.Stack : ChartArrange.Overlap : Arrange;
        var rows = new List<(ChartValue X, double Low, double High, double? Value, SeriesLook Look, T Row)>(Rows.Count);
        foreach (var row in Rows)
        {
            var look = LookOf(plan, row, ChartLegendShape.Fill);
            var x = _x(row);
            if (x.IsNone || plan.Colors.Hidden(look.Name)) continue;
            double y = _y(row).Number, from = From is null ? 0 : From(row).Number;
            rows.Add((x, from, y, double.IsNaN(y) || double.IsNaN(from) ? null : y, look, row));
        }
        // One series has nothing to stack on: its gaps stay gaps.
        var stacked = arrange != ChartArrange.Overlap && (arrange != ChartArrange.Stack || rows.Select(r => r.Look).Distinct().Count() > 1);
        // Beside other panels, one with a single series looks as they do.
        stacked = plan.Known as bool? ?? stacked;
        plan.Found(stacked);
        if (stacked) rows = Stack(rows, arrange);
        if (From is null && arrange != ChartArrange.Center) plan.Y.FromZero = true;
        if (arrange == ChartArrange.Normalize) plan.Y.Format = "P0";
        foreach (var r in rows)
        {
            plan.X.Add(r.X);
            if (r.Value is null) continue;
            plan.Y.Add(r.High);
            if (stacked || From is not null) plan.Y.Add(r.Low);
        }

        var label = plan.YAxis.Label ?? "";
        return b =>
        {
            foreach (var series in rows.GroupBy(r => r.Look).OrderBy(g => g.Key.Slot))
            {
                var look = series.Key;
                ChartPath surface = new(), edge = new();
                List<(double X, double Y)> high = [], low = [];
                DateTime? previous = null;
                foreach (var r in series.Select(r => (At: b.X.At(r.X), r)).Where(r => r.At is not null).OrderBy(r => r.At))
                {
                    var (x, row) = (r.At!.Value, r.r);
                    if (TimeGap is { } gap && row.X.Kind == ChartValueKind.Time)
                    {
                        if (previous is { } last && (row.X.Time - last).Duration() > gap) Flush();
                        previous = row.X.Time;
                    }
                    if (row.Value is null || b.Y.At(row.High) is not { } top)
                    {
                        Flush();
                        continue;
                    }
                    high.Add((x, top));
                    low.Add((x, b.Y.At(row.Low) ?? b.Y.Start));
                    if (!Focusable || (stacked && row.Row is null)) continue;
                    var value = From is not null ? $"{b.Y.Text(row.Low)} – {b.Y.Text(row.High)}"
                        : arrange == ChartArrange.Normalize ? $"{ChartValue.Of(row.Value.Value).ToText(null, b.Culture)} ({(row.High - row.Low).ToString("P0", b.Culture)})"
                        : b.Y.Text(row.Value.Value);
                    b.Point(new ChartPoint
                    {
                        X = x,
                        Y = top,
                        Title = b.X.Text(row.X),
                        Key = row.X,
                        Series = look.Name,
                        Label = label,
                        Value = value,
                        Raw = From is null ? row.Value : value,
                        Number = row.Value,
                        Fields = DetailOf(row.Row),
                        Color = look.Color,
                        Datum = row.Row,
                        Marker = true,
                    });
                }
                Flush();
                // Stacked surfaces are solid, with a line of the page between two of them. One the caller made lighter has an edge in its own color, as a surface alone.
                var solid = stacked && _opacity is null;
                var style = new ChartStyle { Fill = look.Color, FillOpacity = solid ? 0.9 : From is not null ? _opacity ?? 0.2 : Opacity, Texture = look.Texture };
                if (Fade && !stacked && From is null && style.Texture == 0) style = style with { Gradient = new(look.Color, Opacity * 0.06) };
                if (surface.Steps.Count > 0) b.Add(new ChartPathNode(surface) { Style = style });
                var cut = solid && style.Texture == 0;
                if (Line && edge.Steps.Count > 0) b.Add(new ChartPathNode(edge) { Style = new() { Stroke = cut ? ChartColor.Background : look.Color, StrokeWidth = From is not null ? 1 : cut ? 1.5 : 2.5 } });

                void Flush()
                {
                    if (high.Count > 0)
                    {
                        // A value alone is a thin column rather than nothing.
                        if (high.Count == 1)
                        {
                            high = [(high[0].X - 1.5, high[0].Y), (high[0].X + 1.5, high[0].Y)];
                            low = [(low[0].X - 1.5, low[0].Y), (low[0].X + 1.5, low[0].Y)];
                        }
                        Curves.Trace(surface, high, Curve, true);
                        Curves.Trace(edge, high, Curve, true);
                        if (From is not null) Curves.Trace(edge, low, Curve, true);
                        low.Reverse();
                        // Seen from the right, a step after a value is a step before it.
                        Curves.Trace(surface, low, Curve switch { ChartCurve.StepAfter => ChartCurve.StepBefore, ChartCurve.StepBefore => ChartCurve.StepAfter, _ => Curve }, false);
                        surface.Close();
                    }
                    high = [];
                    low = [];
                }
            }
        };
    }

    /// <summary>Lays the series on one another at each x. A series with no value at an x takes no height there.</summary>
    private static List<(ChartValue, double, double, double?, SeriesLook, T)> Stack(List<(ChartValue X, double Low, double High, double? Value, SeriesLook Look, T Row)> rows, ChartArrange arrange)
    {
        var looks = rows.Select(r => r.Look).Distinct().OrderBy(l => l.Slot).ToList();
        var result = new List<(ChartValue, double, double, double?, SeriesLook, T)>();
        foreach (var column in rows.GroupBy(r => r.X))
        {
            var total = column.Sum(r => Math.Abs(r.Value ?? 0));
            var scale = arrange == ChartArrange.Normalize ? total > 0 ? 1 / total : 0 : 1;
            var at = arrange == ChartArrange.Center ? -column.Sum(r => r.Value ?? 0) / 2 : 0;
            foreach (var look in looks)
            {
                var own = column.Where(r => r.Look == look).ToList();
                if (own.Count == 0)
                {
                    result.Add((column.Key, at, at, 0, look, default!));
                    continue;
                }
                foreach (var r in own)
                {
                    var next = at + (r.Value ?? 0) * scale;
                    result.Add((r.X, at, next, r.Value ?? 0, look, r.Row));
                    at = next;
                }
            }
        }
        return result;
    }
}
