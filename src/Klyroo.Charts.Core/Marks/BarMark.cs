using Klyroo.Charts.Internal;

namespace Klyroo.Charts;

/// <summary>One bar per value. Created by <see cref="Mark.BarY"/> and <see cref="Mark.BarX"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record BarMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _category, _value;
    private readonly bool _across;

    internal BarMark(IEnumerable<T> rows, Func<T, ChartValue> category, Func<T, ChartValue> value, bool across) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(value);
        (_category, _value, _across) = (category, value, across);
    }

    /// <summary>Where the bar starts, for a bar between two values: a range, a task of a schedule, a step of a waterfall. Without it the bar starts at zero.</summary>
    public Func<T, ChartValue>? From { get; init; }

    /// <summary>How the series share a category: stacked by default.</summary>
    public ChartArrange Arrange { get; init; }

    /// <summary>The radius of the corners at the end of a bar.</summary>
    public double Radius { get; init; } = 3;

    /// <summary>The widest a bar gets, in pixels.</summary>
    public double MaxWidth { get; init; } = 72;

    internal override string KindName => "bar";

    private sealed record Segment(ChartValue Category, ChartValue Low, ChartValue High, double? Share, ChartValue Value, SeriesLook Look, T Row);

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        if (Arrange == ChartArrange.Center) throw new InvalidOperationException("A bar mark cannot stack its series around the middle: use Stack, Normalize, Group or Overlap, or an area mark.");
        plan.Name(_across ? plan.Texts.BarHorizontal : plan.Texts.Bar);
        if (Focusable) plan.Prefer(_across ? ChartFocus.Y : ChartFocus.X);
        var arrange = Arrange != ChartArrange.Auto ? Arrange : From is null ? ChartArrange.Stack : ChartArrange.Overlap;
        var (categories, values) = _across ? (plan.Y, plan.X) : (plan.X, plan.Y);
        categories.Bands = true;
        if (From is null) values.FromZero = true;
        if (arrange == ChartArrange.Normalize) values.Format = "P0";

        var rows = new List<(ChartValue Category, ChartValue Value, SeriesLook Look, T Row)>(Rows.Count);
        foreach (var row in Rows)
        {
            var look = LookOf(plan, row, ChartLegendShape.Fill);
            var category = _category(row);
            if (category.IsNone || plan.Colors.Hidden(look.Name)) continue;
            // A category whose value is missing keeps its place.
            categories.Add(category);
            var value = _value(row);
            if (!value.IsNone) rows.Add((category, value, look, row));
        }

        var segments = new List<Segment>(rows.Count);
        if (arrange is ChartArrange.Stack or ChartArrange.Normalize && From is null)
        {
            var totals = arrange == ChartArrange.Normalize ? rows.GroupBy(r => r.Category).ToDictionary(g => g.Key, g => g.Sum(r => Math.Abs(r.Value.Number))) : [];
            // Positive values pile up from zero and negative ones down from it. The series keep one order in every bar.
            var ends = new Dictionary<(ChartValue, bool), double>();
            foreach (var r in rows.OrderBy(r => r.Look.Slot))
            {
                double? share = totals.TryGetValue(r.Category, out var total) ? total > 0 ? r.Value.Number / total : 0 : null;
                var length = share ?? r.Value.Number;
                if (!double.IsFinite(length)) continue;
                var key = (r.Category, length >= 0);
                var from = ends.GetValueOrDefault(key);
                ends[key] = from + length;
                segments.Add(new(r.Category, from, from + length, share, r.Value, r.Look, r.Row));
            }
        }
        else
        {
            foreach (var r in rows) segments.Add(new(r.Category, From?.Invoke(r.Row) ?? 0d, r.Value, null, r.Value, r.Look, r.Row));
        }
        segments.RemoveAll(s => s.Low.IsNone || s.High.IsNone);
        foreach (var s in segments)
        {
            values.Add(s.High);
            if (From is not null || s.Low.Number != 0) values.Add(s.Low);
        }

        var alone = segments.Select(s => (s.Category, s.High.Number >= s.Low.Number)).Distinct().Count() == segments.Count;
        var beside = arrange == ChartArrange.Group ? segments.Select(s => s.Look).Distinct().OrderBy(l => l.Slot).ToList() : [];
        var label = (_across ? plan.Definition.X.Label : plan.Definition.Y.Label) ?? "";
        return b =>
        {
            var (along, scale) = _across ? (b.Y, b.X) : (b.X, b.Y);
            var count = Math.Max(1, beside.Count);
            // A point scale gives no width: a bar takes a part of the space between two points.
            var band = Math.Min(along.Band > 0 ? along.Band : along is DiscreteScale d ? d.Step * 0.6 : 8, MaxWidth * count);
            var width = band / count;
            var base0 = scale.At(0d) ?? scale.Start;
            foreach (var s in segments)
            {
                if (along.At(s.Category) is not { } center || scale.At(s.High) is not { } end) continue;
                var start = s.Low.Kind == ChartValueKind.Number && s.Low.Number == 0 ? base0 : scale.At(s.Low) ?? base0;
                var slot = beside.IndexOf(s.Look);
                var side = center - band / 2 + Math.Max(0, slot) * width;
                var thick = Math.Max(1, count > 1 ? width - Math.Min(2, width * 0.15) : width);
                double low = Math.Min(start, end), size = Math.Abs(end - start);
                var (x, y, w, h) = _across ? (low, side, size, thick) : (side, low, thick, size);
                var point = -1;
                if (Focusable)
                {
                    point = b.Point(new ChartPoint
                    {
                        X = _across ? end : side + thick / 2,
                        Y = _across ? side + thick / 2 : end,
                        Along = center,
                        Title = along.Text(s.Category),
                        Key = s.Category,
                        Series = s.Look.Name,
                        Label = label,
                        Value = From is not null ? $"{scale.Text(s.Low)} – {scale.Text(s.High)}"
                            : s.Share is { } share ? $"{s.Value.ToText(null, b.Culture)} ({share.ToString("P0", b.Culture)})"
                            : scale.Text(s.Value),
                        Raw = From is null ? s.Value : $"{scale.Text(s.Low)} – {scale.Text(s.High)}",
                        Number = s.Value.Kind == ChartValueKind.Number ? s.Value.Number : null,
                        Fields = DetailOf(s.Row),
                        Color = s.Look.Color,
                        Datum = s.Row,
                        Hit = HitArea.Rect(x, y, Math.Max(w, 1), Math.Max(h, 1)),
                    });
                }
                if (size < 0.01) continue;
                var texture = s.Look.Name is null ? 0 : s.Look.Slot % 4;
                // A textured bar is mostly page: its outline shows where it ends.
                var style = new ChartStyle { Fill = s.Look.Color, Texture = texture, Stroke = texture > 0 ? s.Look.Color : alone ? (ChartColor?)null : ChartColor.Background };
                var radius = alone ? Math.Min(Radius, Math.Min(thick / 2, size)) : 0;
                b.Add(radius < 0.5 ? new ChartRectNode(x, y, w, h) { Style = style, Point = point }
                    : From is not null ? new ChartRectNode(x, y, w, h, Math.Min(radius, size / 2)) { Style = style, Point = point }
                    : new ChartPathNode(Rounded(x, y, w, h, radius, _across, end < start)) { Style = style, Point = point });
            }
        };
    }

    /// <summary>A bar whose two corners away from zero are round.</summary>
    private static ChartPath Rounded(double x, double y, double w, double h, double r, bool across, bool backwards)
    {
        const double k = 0.4477;
        double right = x + w, bottom = y + h;
        var p = new ChartPath();
        return (across, backwards) switch
        {
            (false, true) => p.MoveTo(x, bottom).LineTo(x, y + r).CurveTo(x, y + r * k, x + r * k, y, x + r, y).LineTo(right - r, y).CurveTo(right - r * k, y, right, y + r * k, right, y + r).LineTo(right, bottom).Close(),
            (false, false) => p.MoveTo(x, y).LineTo(x, bottom - r).CurveTo(x, bottom - r * k, x + r * k, bottom, x + r, bottom).LineTo(right - r, bottom).CurveTo(right - r * k, bottom, right, bottom - r * k, right, bottom - r).LineTo(right, y).Close(),
            (true, false) => p.MoveTo(x, y).LineTo(right - r, y).CurveTo(right - r * k, y, right, y + r * k, right, y + r).LineTo(right, bottom - r).CurveTo(right, bottom - r * k, right - r * k, bottom, right - r, bottom).LineTo(x, bottom).Close(),
            _ => p.MoveTo(right, y).LineTo(x + r, y).CurveTo(x + r * k, y, x, y + r * k, x, y + r).LineTo(x, bottom - r).CurveTo(x, bottom - r * k, x + r * k, bottom, x + r, bottom).LineTo(right, bottom).Close(),
        };
    }
}
