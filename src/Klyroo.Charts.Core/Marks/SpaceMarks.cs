using Klyroo.Charts.Internal;

namespace Klyroo.Charts;

/// <summary>The parts of a whole as slices of a disc, or of a ring with <see cref="InnerRadius"/>. It has no axis. Created by <see cref="Mark.Pie"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record PieMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _name, _value;

    internal PieMark(IEnumerable<T> rows, Func<T, ChartValue> name, Func<T, ChartValue> value) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(value);
        (_name, _value) = (name, value);
    }

    /// <summary>The radius of the hole, as a share of the radius of the disc from 0 (a pie) to 0.95.</summary>
    public double InnerRadius { get; init; }

    /// <summary>A text in the hole, such as the total.</summary>
    public string? Center { get; init; }

    /// <summary>A smaller text under <see cref="Center"/>.</summary>
    public string? CenterLabel { get; init; }

    /// <summary>Whether to write its share on each slice that has room for it.</summary>
    public bool ShowShare { get; init; } = true;

    internal override string KindName => "pie";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        plan.Name(plan.Texts.Donut);
        plan.Slices = true;
        var rows = new List<(SeriesLook Look, string Name, double Value, T Row)>(Rows.Count);
        foreach (var row in Rows)
        {
            var look = plan.Colors.Series(plan.Colors.NameOf(_name(row)), null, ChartLegendShape.Fill);
            var value = _value(row).Number;
            if (value > 0 && !plan.Colors.Hidden(look.Name)) rows.Add((look, look.Name!, value, row));
        }
        var total = rows.Sum(r => r.Value);
        return b =>
        {
            var f = b.Frame;
            double cx = (f.Left + f.Right) / 2, cy = (f.Top + f.Bottom) / 2, outer = Math.Max(1, Math.Min(f.Right - f.Left, f.Bottom - f.Top) / 2 - 1);
            var inner = outer * Math.Clamp(InnerRadius, 0, 0.95);
            var labels = new List<ChartNode>();
            double from = 0;
            foreach (var r in rows)
            {
                var to = from + r.Value / total * 2 * Math.PI;
                double middle = (from + to) / 2, reach = inner > 0 ? (inner + outer) / 2 : outer * 0.62;
                double x = cx + reach * Math.Sin(middle), y = cy - reach * Math.Cos(middle);
                var share = (r.Value / total).ToString("P0", b.Culture);
                var point = -1;
                if (Focusable)
                {
                    point = b.Point(new ChartPoint
                    {
                        X = x,
                        Y = y,
                        Title = r.Name,
                        Series = r.Name,
                        Value = b.Y.Text(r.Value),
                        Number = r.Value,
                        Fields = [new("", share), .. DetailOf(r.Row)],
                        Color = r.Look.Color,
                        Datum = r.Row,
                        Hit = HitArea.Slice(cx, cy, from, to, inner, outer),
                    });
                }
                var whole = rows.Count == 1;
                var path = whole ? new ChartPath().Arc(cx, cy, outer, from, to, true).Close() : Outlines.Slice(cx, cy, inner, outer, from, to, 2.5, 5);
                if (whole && inner > 0) path.Arc(cx, cy, inner, to, from, true).Close();
                var texture = r.Look.Texture;
                b.Add(new ChartPathNode(path) { Point = point, Style = new() { Fill = r.Look.Color, Texture = texture, Stroke = texture > 0 ? r.Look.Color : (ChartColor?)null } });
                // The text needs as much of the arc as it is wide.
                if (ShowShare && (whole || (to - from) * reach > ChartText.Width(share) + 6) && outer - inner > 18) labels.Add(new ChartTextNode(share, x, y) { Color = ChartColor.Highlighted, Strong = true, Over = texture > 0 ? ChartColor.Background : r.Look.Color, Point = point });
                from = to;
            }
            foreach (var label in labels) b.Add(label);
            if (inner > 0 && rows.Count > 0 && Center is not null)
            {
                b.Add(new ChartTextNode(Center, cx, CenterLabel is null ? cy : cy - 8) { Size = Math.Clamp(inner * 0.36, 12, 28), Strong = true, Color = ChartColor.Highlighted });
                if (CenterLabel is not null) b.Add(new ChartTextNode(CenterLabel, cx, cy + Math.Clamp(inner * 0.26, 10, 18)) { Size = 12 });
            }
        };
    }
}

/// <summary>Several measures of a few things around a center, one outline per series. It has no axis: every spoke has the same scale from zero. Created by <see cref="Mark.Radar"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record RadarMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _spoke, _value;

    internal RadarMark(IEnumerable<T> rows, Func<T, ChartValue> spoke, Func<T, ChartValue> value) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(spoke);
        ArgumentNullException.ThrowIfNull(value);
        (_spoke, _value) = (spoke, value);
    }

    /// <summary>The value of the outer ring. Defaults to a round value above the data.</summary>
    public double? Max { get; init; }

    private sealed record Web(List<ChartValue> Spokes, double Highest);

    internal override string KindName => "radar";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        // Beside other panels, the web has the same spokes in all of them, and the same rings when they share the y axis.
        var whole = plan.Known as Web;
        var spokes = whole?.Spokes ?? [];
        var rows = new List<(int Spoke, double Value, SeriesLook Look, T Row)>(Rows.Count);
        foreach (var row in Rows)
        {
            var look = LookOf(plan, row, ChartLegendShape.Line);
            var spoke = _spoke(row);
            var value = _value(row).Number;
            if (spoke.IsNone) continue;
            var at = spokes.IndexOf(spoke);
            if (at < 0)
            {
                at = spokes.Count;
                spokes.Add(spoke);
            }
            if (double.IsFinite(value) && !plan.Colors.Hidden(look.Name)) rows.Add((at, Math.Max(0, value), look, row));
        }
        var highest = whole is not null && plan.Definition.Facet.SharedY ? whole.Highest : rows.Count == 0 ? 1 : rows.Max(r => r.Value);
        if (highest <= 0) highest = 1;
        plan.Found(new Web(spokes, highest));
        return b =>
        {
            if (spokes.Count == 0) return;
            var f = b.Frame;
            var names = spokes.Select(b.X.Text).ToList();
            var side = Math.Min(names.Max(n => ChartText.Width(n)) + 10, (f.Right - f.Left) * 0.3);
            double cx = (f.Left + f.Right) / 2, cy = (f.Top + f.Bottom) / 2, radius = Math.Max(4, Math.Min((f.Right - f.Left) / 2 - side, (f.Bottom - f.Top) / 2 - 18));
            var step = TickMath.Step(highest, 4);
            var max = Max is > 0 ? Max.Value : Math.Ceiling(highest / step - 1e-9) * step;
            (double X, double Y) At(int spoke, double part)
            {
                var angle = 2 * Math.PI * spoke / spokes.Count;
                return (cx + radius * part * Math.Sin(angle), cy - radius * part * Math.Cos(angle));
            }

            var ticks = TickMath.Linear(0, max, 4);
            foreach (var tick in ticks.Where(t => t > 0))
            {
                var ring = new ChartPath();
                for (var s = 0; s < spokes.Count; s++)
                {
                    var (x, y) = At(s, tick / max);
                    _ = s == 0 ? ring.MoveTo(x, y) : ring.LineTo(x, y);
                }
                b.Add(new ChartPathNode(ring.Close()) { Style = new() { Stroke = ChartColor.Border } });
            }
            for (var s = 0; s < spokes.Count; s++)
            {
                var (x, y) = At(s, 1);
                b.Add(new ChartLineNode(cx, cy, x, y) { Style = new() { Stroke = ChartColor.Border } });
                var (dx, dy) = (x - cx, y - cy);
                b.Add(new ChartTextNode(ChartText.Fit(names[s], side), x + Math.Sign(Math.Round(dx, 1)) * 6, y + dy / radius * 10) { Anchor = Math.Abs(dx) < 1 ? ChartAnchor.Middle : dx > 0 ? ChartAnchor.Start : ChartAnchor.End });
            }
            var dots = new List<ChartNode>();
            foreach (var series in rows.GroupBy(r => r.Look))
            {
                var look = series.Key;
                var path = new ChartPath();
                foreach (var r in series.OrderBy(r => r.Spoke))
                {
                    var (x, y) = At(r.Spoke, Math.Min(1, r.Value / max));
                    _ = path.Steps.Count == 0 ? path.MoveTo(x, y) : path.LineTo(x, y);
                    var point = -1;
                    if (Focusable)
                    {
                        point = b.Point(new ChartPoint { X = x, Y = y, Title = names[r.Spoke], Series = look.Name, Label = b.Y.Axis.Label ?? "", Value = b.Y.Text(r.Value), Number = r.Value, Fields = DetailOf(r.Row), Color = look.Color, Datum = r.Row, Marker = true });
                    }
                    dots.Add(new ChartPathNode(ChartPath.Symbol(look.Mark, x, y, 4)) { Point = point, Style = new() { Fill = look.Color, Stroke = ChartColor.Background, StrokeWidth = 1.5 } });
                }
                b.Add(new ChartPathNode(path.Close()) { Style = new() { Fill = look.Color, FillOpacity = 0.16, Stroke = look.Color, StrokeWidth = 2.5, Dash = LineMark<T>.DashOf(null, look.Mark) } });
            }
            foreach (var dot in dots) b.Add(dot);
            // The scale is on the first spoke, over the outlines.
            foreach (var tick in ticks.Where(t => t > 0 && t < max)) b.Add(new ChartTextNode(b.Y.Text(tick), cx + 4, At(0, tick / max).Y) { Anchor = ChartAnchor.Start, Size = 10, Over = ChartColor.Background });
        };
    }
}

/// <summary>The parts of a whole as tiles whose area is their value. It has no axis. Created by <see cref="Mark.Treemap"/>.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed record TreemapMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _name, _value;

    internal TreemapMark(IEnumerable<T> rows, Func<T, ChartValue> name, Func<T, ChartValue> value) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(value);
        (_name, _value) = (name, value);
    }

    internal override string KindName => "treemap";

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        if (ColorBy is null) plan.Labeled = true;
        var rows = new List<(string Name, double Value, SeriesLook Look, double? Number, T Row)>(Rows.Count);
        foreach (var row in Rows)
        {
            var name = plan.Colors.NameOf(_name(row));
            var (look, number) = PaintOf(plan, row, ChartLegendShape.Fill);
            var value = _value(row).Number;
            if (value > 0 && !plan.Colors.Hidden(look.Name)) rows.Add((name, value, look, number, row));
        }
        // The tiles of a group stay together: groups by their total, then tiles by their value.
        var groups = rows.GroupBy(r => r.Look.Name ?? "").Select(g => (Total: g.Sum(r => r.Value), Rows: g.OrderByDescending(r => r.Value).ToList())).OrderByDescending(g => g.Total).ToList();
        return b =>
        {
            var f = b.Frame;
            var areas = Squarify(groups.Select(g => g.Total).ToList(), f.Left, f.Top, f.Right - f.Left, f.Bottom - f.Top);
            for (var g = 0; g < groups.Count; g++)
            {
                var (gx, gy, gw, gh) = areas[g];
                var tiles = Squarify(groups[g].Rows.Select(r => r.Value).ToList(), gx, gy, gw, gh);
                for (var i = 0; i < tiles.Count; i++)
                {
                    var r = groups[g].Rows[i];
                    double x = tiles[i].X + 1, y = tiles[i].Y + 1, w = Math.Max(0.5, tiles[i].W - 2), h = Math.Max(0.5, tiles[i].H - 2);
                    var color = r.Number is { } n && double.IsFinite(n) ? b.Colors.Number(n) : r.Look.Color;
                    var texture = r.Number is null && ColorBy is not null ? r.Look.Texture : 0;
                    var over = texture > 0 ? ChartColor.Background : color;
                    var value = b.Y.Text(r.Value);
                    var point = -1;
                    if (Focusable)
                    {
                        List<ChartField> fields = [];
                        if (r.Number is { } own && double.IsFinite(own)) fields.Add(new(b.Colors.Label, b.Colors.Text(own)) { Raw = own });
                        fields.AddRange(DetailOf(r.Row));
                        point = b.Point(new ChartPoint { X = x + w / 2, Y = y + h / 2, Title = r.Name, Series = r.Look.Name, Label = b.Y.Axis.Label ?? "", Value = value, Number = r.Value, Fields = fields, Color = r.Look.Color, Datum = r.Row, Hit = HitArea.Rect(x, y, w, h) });
                    }
                    b.Add(new ChartRectNode(x, y, w, h, Math.Min(5, Math.Min(w, h) / 3)) { Point = point, Style = new() { Fill = color, Texture = texture, Stroke = texture > 0 ? r.Look.Color : (ChartColor?)null } });
                    if (w < 34 || h < 18) continue;
                    b.Add(new ChartTextNode(ChartText.Fit(r.Name, w - 12, 12), x + 6, y + 11) { Anchor = ChartAnchor.Start, Size = 12, Strong = true, Color = ChartColor.Highlighted, Over = over, Point = point });
                    if (h >= 34 && ChartText.Width(value) <= w - 12) b.Add(new ChartTextNode(value, x + 6, y + 26) { Anchor = ChartAnchor.Start, Color = ChartColor.Text, Over = over, Point = point });
                }
            }
        };
    }

    /// <summary>Cuts a rectangle in areas in proportion to the values, largest first, each as close to a square as its row allows.</summary>
    private static List<(double X, double Y, double W, double H)> Squarify(List<double> values, double x, double y, double w, double h)
    {
        var result = new List<(double, double, double, double)>(values.Count);
        var total = values.Sum();
        if (total <= 0) return result;
        var scale = w * h / total;
        var i = 0;
        while (i < values.Count)
        {
            var side = Math.Max(1e-6, Math.Min(w, h));
            double sum = 0, worst = double.MaxValue;
            var end = i;
            while (end < values.Count)
            {
                var next = sum + values[end] * scale;
                double thick = next / side, largest = values[i] * scale / thick, smallest = values[end] * scale / thick;
                var ratio = Math.Max(Math.Max(thick / smallest, smallest / thick), Math.Max(thick / largest, largest / thick));
                if (ratio > worst) break;
                (worst, sum) = (ratio, next);
                end++;
            }
            if (end == i) sum = values[end++] * scale;
            var depth = sum / side;
            double at = 0;
            var tall = w >= h;
            for (; i < end; i++)
            {
                var length = values[i] * scale / depth;
                result.Add(tall ? (x, y + at, depth, length) : (x + at, y, length, depth));
                at += length;
            }
            (x, y, w, h) = tall ? (x + depth, y, Math.Max(0, w - depth), h) : (x, y + depth, w, Math.Max(0, h - depth));
        }
        return result;
    }
}

/// <summary>Quantities that flow from one step to the next, as ribbons whose width is their value. It has no axis. Created by <see cref="Mark.Sankey"/>.</summary>
/// <typeparam name="T">The type of a row: one flow.</typeparam>
public sealed record SankeyMark<T> : ChartMark<T>
{
    private readonly Func<T, ChartValue> _source, _target, _value;

    internal SankeyMark(IEnumerable<T> rows, Func<T, ChartValue> source, Func<T, ChartValue> target, Func<T, ChartValue> value) : base(rows)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(value);
        (_source, _target, _value) = (source, target, value);
    }

    /// <summary>The width of a step in pixels.</summary>
    public double NodeWidth { get; init; } = 12;

    /// <summary>The space between two steps of a column, in pixels.</summary>
    public double NodeGap { get; init; } = 14;

    internal override string KindName => "sankey";

    private sealed class Step(string name, SeriesLook look)
    {
        public string Name => name;
        public SeriesLook Look => look;
        public List<Flow> In { get; } = [];
        public List<Flow> Out { get; } = [];
        public int Column { get; set; }
        public double Value => Math.Max(In.Sum(f => f.Value), Out.Sum(f => f.Value));
        public double Y { get; set; }
        public double Height { get; set; }
        public double Middle => Y + Height / 2;
    }

    private sealed record Flow(Step From, Step To, double Value, T Row);

    internal override Action<SceneBuilder> Plan(PlanContext plan)
    {
        plan.Labeled = true;
        var steps = new Dictionary<string, Step>(StringComparer.Ordinal);
        var flows = new List<Flow>(Rows.Count);
        Step StepOf(ChartValue value)
        {
            var name = plan.Colors.NameOf(value);
            return steps.TryGetValue(name, out var known) ? known : steps[name] = new Step(name, plan.Colors.Series(name, null, ChartLegendShape.Fill));
        }
        foreach (var row in Rows)
        {
            var value = _value(row).Number;
            if (!(value > 0)) continue;
            var flow = new Flow(StepOf(_source(row)), StepOf(_target(row)), value, row);
            flow.From.Out.Add(flow);
            flow.To.In.Add(flow);
            flows.Add(flow);
        }
        return b =>
        {
            if (flows.Count == 0) return;
            var columns = Columns(steps.Values);
            var f = b.Frame;
            // The names of the last column are on the left of it, so nothing leaves the plot.
            var last = columns.Count - 1;
            var most = columns.Max(c => c.Count);
            var gap = Math.Min(NodeGap, most > 1 ? (f.Bottom - f.Top) * 0.5 / (most - 1) : NodeGap);
            var scale = columns.Min(c => (f.Bottom - f.Top - gap * (c.Count - 1)) / c.Sum(s => s.Value));
            double XOf(int column) => f.Left + (last == 0 ? 0 : (f.Right - f.Left - NodeWidth) * column / last);
            foreach (var column in columns)
            {
                var y = f.Top + (f.Bottom - f.Top - column.Sum(s => s.Value * scale) - gap * (column.Count - 1)) / 2;
                foreach (var s in column)
                {
                    (s.Y, s.Height) = (y, s.Value * scale);
                    y += s.Height + gap;
                }
            }
            // Each step moves toward the steps it exchanges with, less and less, from the right then from the left.
            for (var pass = 0; pass < 6; pass++)
            {
                var pull = Math.Pow(0.85, pass);
                for (var c = 1; c < columns.Count; c++) Relax(columns[c], s => s.In.Select(l => (l.From.Middle, l.Value)), pull, gap, f);
                for (var c = columns.Count - 2; c >= 0; c--) Relax(columns[c], s => s.Out.Select(l => (l.To.Middle, l.Value)), pull, gap, f);
            }
            foreach (var s in steps.Values)
            {
                s.Out.Sort((a, z) => a.To.Y.CompareTo(z.To.Y));
                s.In.Sort((a, z) => a.From.Y.CompareTo(z.From.Y));
            }
            foreach (var flow in flows)
            {
                double w = flow.Value * scale;
                var y1 = flow.From.Y + flow.From.Out.TakeWhile(l => l != flow).Sum(l => l.Value) * scale;
                var y2 = flow.To.Y + flow.To.In.TakeWhile(l => l != flow).Sum(l => l.Value) * scale;
                double x1 = XOf(flow.From.Column) + NodeWidth, x2 = XOf(flow.To.Column), mid = (x1 + x2) / 2;
                var point = -1;
                if (Focusable) point = b.Point(new ChartPoint { X = mid, Y = (y1 + y2 + w) / 2, Title = $"{flow.From.Name} → {flow.To.Name}", Value = b.Y.Text(flow.Value), Label = b.Y.Axis.Label ?? "", Number = flow.Value, Fields = DetailOf(flow.Row), Color = flow.From.Look.Color, Datum = flow.Row });
                var ribbon = new ChartPath().MoveTo(x1, y1).CurveTo(mid, y1, mid, y2, x2, y2).LineTo(x2, y2 + w).CurveTo(mid, y2 + w, mid, y1 + w, x1, y1 + w).Close();
                b.Add(new ChartPathNode(ribbon) { Point = point, Style = new() { Fill = flow.From.Look.Color, FillOpacity = 0.42, Gradient = new(flow.To.Look.Color, 0.42, true) } });
            }
            foreach (var s in steps.Values)
            {
                var x = XOf(s.Column);
                b.Add(new ChartRectNode(x, s.Y, NodeWidth, Math.Max(1, s.Height), Math.Min(3, Math.Max(1, s.Height) / 2)) { Style = new() { Fill = s.Look.Color } });
                var before = s.Column == last && last > 0;
                b.Add(new ChartTextNode(s.Name, before ? x - 6 : x + NodeWidth + 6, s.Middle) { Anchor = before ? ChartAnchor.End : ChartAnchor.Start, Color = ChartColor.Highlighted, Strong = true, Over = ChartColor.Background });
            }
        };
    }

    /// <summary>The steps by column: each one after every step that flows into it, and the ends in the last column.</summary>
    private static List<List<Step>> Columns(IReadOnlyCollection<Step> steps)
    {
        var waiting = steps.ToDictionary(s => s, s => s.In.Count);
        var ready = new Queue<Step>(steps.Where(s => s.In.Count == 0));
        var placed = 0;
        while (ready.TryDequeue(out var step))
        {
            placed++;
            foreach (var flow in step.Out)
            {
                flow.To.Column = Math.Max(flow.To.Column, step.Column + 1);
                if (--waiting[flow.To] == 0) ready.Enqueue(flow.To);
            }
        }
        if (placed < steps.Count)
        {
            throw new InvalidOperationException($"A sankey mark cannot draw flows that go round in a circle: {string.Join(", ", waiting.Where(w => w.Value > 0).Take(5).Select(w => $"'{w.Key.Name}'"))}. Remove one of the flows, or name the step differently the second time.");
        }
        if (steps.Count == 0) return [];
        var last = steps.Max(s => s.Column);
        foreach (var s in steps.Where(s => s.Out.Count == 0)) s.Column = last;
        return steps.GroupBy(s => s.Column).OrderBy(g => g.Key).Select(g => g.ToList()).ToList();
    }

    private static void Relax(List<Step> column, Func<Step, IEnumerable<(double Middle, double Value)>> links, double pull, double gap, ChartFrame f)
    {
        foreach (var s in column)
        {
            var all = links(s).ToList();
            var weight = all.Sum(l => l.Value);
            if (weight > 0) s.Y += (all.Sum(l => l.Middle * l.Value) / weight - s.Middle) * pull;
        }
        // Down, then up: no step over another, none out of the plot.
        column.Sort((a, z) => a.Y.CompareTo(z.Y));
        var y = f.Top;
        foreach (var s in column)
        {
            s.Y = Math.Max(s.Y, y);
            y = s.Y + s.Height + gap;
        }
        y = f.Bottom;
        for (var i = column.Count - 1; i >= 0; i--)
        {
            column[i].Y = Math.Min(column[i].Y, y - column[i].Height);
            y = column[i].Y - gap;
        }
    }
}
