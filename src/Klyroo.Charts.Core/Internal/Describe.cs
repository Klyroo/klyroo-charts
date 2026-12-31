namespace Klyroo.Charts.Internal;

/// <summary>The chart in words and as a table.</summary>
internal static class Describe
{
    // Past this many series or slices a sentence is no help: the table holds them.
    private const int MostNamed = 8;

    public static string Chart(PlanContext plan, List<ChartPoint> all, IReadOnlyList<ChartPanel> panels)
    {
        var texts = plan.Texts;
        var culture = plan.Culture;
        var points = Focus.Distinct(all);
        var text = "";
        if (points.Count > 0)
        {
            if (plan.Slices)
            {
                var named = points.Take(MostNamed).Select(p => string.Format(culture, texts.Slice, Focus.Within(panels[p.Panel].Title, p.Title), p.Value, p.Fields.Count > 0 ? p.Fields[0].Value : ""));
                text = string.Format(culture, texts.SummaryDonut, plan.Kind, string.Join(", ", named) + (points.Count > MostNamed ? "…" : ""));
            }
            else
            {
                var series = points.GroupBy(NameOf).Take(MostNamed).Select(g =>
                {
                    var known = g.Where(p => p.Number is not null).ToList();
                    return known.Count == 0 ? g.Key : string.Format(culture, texts.Range, g.Key, known.MinBy(p => p.Number)!.Value, known.MaxBy(p => p.Number)!.Value).Trim();
                });
                var list = string.Join(", ", series);
                var ordered = points.OrderBy(Place).ToList();
                text = plan.Kind is { } kind
                    ? string.Format(culture, texts.Summary, kind, points.Select(p => p.Title).Distinct().Count().ToString("N0", culture), ordered[0].Title, ordered[^1].Title, list)
                    : list;
            }
        }
        if (Focus.Cut(panels)) text = (text + " " + string.Format(culture, texts.Panels, panels.Count.ToString("N0", culture), string.Join(", ", panels.Take(MostNamed).Select(p => p.Title)) + (panels.Count > MostNamed ? "…" : ""))).Trim();
        var right = points.Where(p => p.Axis == ChartYAxis.Secondary).Select(NameOf).Distinct().Take(MostNamed).ToList();
        if (right.Count > 0) text = (text + " " + string.Format(culture, texts.SecondaryAxis, string.Join(", ", right))).Trim();
        if (plan.References.Count > 0) text = (text + " " + string.Format(culture, texts.References, string.Join(", ", plan.References))).Trim();
        return text;

        string NameOf(ChartPoint p) => p.Series ?? (p.Label.Length > 0 ? p.Label : texts.Value);

        // From the start of the axis, which each panel has at its own place, and with its own values when the panels do not share it.
        double Place(ChartPoint p)
        {
            var down = plan.Focus == ChartFocus.Y;
            var at = p.Along ?? (down ? p.Y : p.X);
            if (!Focus.Cut(panels)) return at;
            if (!p.Key.IsNone && !(down ? plan.Definition.Facet.SharedY : plan.Definition.Facet.SharedX)) return (down ? p.Axis == ChartYAxis.Secondary ? plan.Right : plan.Left : plan.X).Rank(p.Key);
            return at - (down ? panels[p.Panel].Top : panels[p.Panel].Left);
        }
    }

    public static ChartTable Table(PlanContext plan, List<ChartPoint> all, IReadOnlyList<ChartPanel> panels)
    {
        var points = Focus.Distinct(all);
        if (points.Count == 0) return new([], []);
        var byRow = plan.Focus == ChartFocus.Y;
        var first = points[0].Across ?? (byRow ? AxisOf(points[0]).Label : plan.X.Any ? plan.Definition.X.Label : null) ?? plan.Texts.Category;

        // One column per series when each has one value per row, which is how a reader compares them.
        var right = points.Exists(p => p.Axis == ChartYAxis.Secondary);
        // Cut in panels, a row starts with the one it is in.
        var cut = Focus.Cut(panels);
        string[] facet = cut ? [plan.Definition.Facet.Label ?? plan.Texts.Panel] : [];
        Cell[] PanelOf(ChartPoint p) => cut ? [new(panels[p.Panel].Title, panels[p.Panel].Value)] : [];
        var names = points.Select(p => (Name: p.Series ?? p.Label, p.Axis)).Distinct().ToList();
        var plain = points.TrueForAll(p => p.Fields.Count == 0 && p.Across is null);
        if (plain && points.Select(p => (p.Panel, p.Title, p.Series ?? p.Label, p.Axis)).Distinct().Count() == points.Count)
        {
            var rows = points.GroupBy(p => (p.Panel, p.Title)).Select(g =>
            {
                var cells = g.ToDictionary(p => (p.Series ?? p.Label, p.Axis), ValueOf);
                return (IReadOnlyList<Cell>)[.. PanelOf(g.First()), TitleOf(g.First()), .. names.Select(n => cells.GetValueOrDefault(n, new("", default)))];
            });
            return Of([.. facet, first, .. names.Select(n => Header(n.Name, n.Axis))], rows, facet.Length + 1);
        }

        // Otherwise one row per value, with every field it has.
        var hasSeries = right || points.Exists(p => p.Series is not null && p.Series != p.Title);
        var fields = points.SelectMany(p => p.Fields).Select(f => f.Label).Distinct().ToList();
        // Two axes measure two things: their column has no name of its own, and each row says what it is.
        var label = (right && points.Select(p => p.Label).Distinct().Count() > 1 ? null : points.Select(p => p.Label).FirstOrDefault(l => l.Length > 0)) ?? plan.Texts.Value;
        var named = points.Exists(p => p.Name is not null);
        if (plan.Slices) fields = [];
        return Of(
            [.. facet, .. named ? [plan.Texts.Category] : Array.Empty<string>(), first, .. hasSeries ? [plan.Colors.Label.Length > 0 ? plan.Colors.Label : plan.Texts.Category] : Array.Empty<string>(), label, .. plan.Slices ? ["%"] : Array.Empty<string>(), .. fields.Select(f => f.Length > 0 ? f : plan.Texts.Category)],
            points.Select(p => (IReadOnlyList<Cell>)
            [
                .. PanelOf(p),
                .. named ? [new(p.Name ?? "")] : Array.Empty<Cell>(),
                TitleOf(p),
                .. hasSeries ? [new(right ? Header(p.Series ?? p.Label, p.Axis) : p.Series ?? "")] : Array.Empty<Cell>(),
                ValueOf(p),
                .. plan.Slices ? [new(p.Fields.Count > 0 ? p.Fields[0].Value : "")] : Array.Empty<Cell>(),
                .. fields.Select(f => FieldOf(p.Fields.FirstOrDefault(own => own.Label == f))),
            ]), facet.Length + 1);

        ChartAxis AxisOf(ChartPoint p) => p.Axis == ChartYAxis.Secondary ? plan.Definition.Y2 : plan.Definition.Y;

        string Header(string name, ChartYAxis axis)
        {
            var text = name.Length > 0 ? name : (byRow ? plan.Definition.X : axis == ChartYAxis.Secondary ? plan.Definition.Y2 : plan.Definition.Y).Label ?? plan.Texts.Value;
            return axis == ChartYAxis.Secondary ? string.Format(plan.Culture, plan.Texts.SecondarySeries, text) : text;
        }
    }

    // A cell as text, and what the text is written from.
    private readonly record struct Cell(string Text, ChartValue Value)
    {
        public Cell(string text) : this(text, text.Length > 0 ? text : default(ChartValue))
        {
        }
    }

    private static Cell TitleOf(ChartPoint p) => p.Key.IsNone ? new(p.Title) : new(p.Title, p.Key);

    private static Cell ValueOf(ChartPoint p) => !p.Raw.IsNone ? new(p.Value, p.Raw) : p.Number is { } number ? new(p.Value, number) : new(p.Value);

    private static Cell FieldOf(ChartField field) => field.Raw.IsNone ? new(field.Value ?? "") : new(field.Value, field.Raw);

    private static ChartTable Of(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<Cell>> rows, int heads)
    {
        var cells = rows.ToList();
        return new(headers, cells.Select(r => (IReadOnlyList<string>)r.Select(c => c.Text).ToList()).ToList())
        {
            RowHeaders = heads,
            Values = cells.Select(r => (IReadOnlyList<ChartValue>)r.Select(c => c.Value).ToList()).ToList(),
        };
    }
}
