namespace Klyroo.Charts.Internal;

/// <summary>The chart in words and as a table.</summary>
internal static class Describe
{
    // Past this many series or slices a sentence is no help: the table holds them.
    private const int MostNamed = 8;

    public static string Chart(PlanContext plan, List<ChartPoint> all)
    {
        var texts = plan.Texts;
        var culture = plan.Culture;
        var points = Focus.Distinct(all);
        var text = "";
        if (points.Count > 0)
        {
            if (plan.Slices)
            {
                var named = points.Take(MostNamed).Select(p => string.Format(culture, texts.Slice, p.Title, p.Value, p.Fields.Count > 0 ? p.Fields[0].Value : ""));
                text = string.Format(culture, texts.SummaryDonut, plan.Kind, string.Join(", ", named) + (points.Count > MostNamed ? "…" : ""));
            }
            else
            {
                string NameOf(ChartPoint p) => p.Series ?? (p.Label.Length > 0 ? p.Label : texts.Value);
                var series = points.GroupBy(NameOf).Take(MostNamed).Select(g =>
                {
                    var known = g.Where(p => p.Number is not null).ToList();
                    return known.Count == 0 ? g.Key : string.Format(culture, texts.Range, g.Key, known.MinBy(p => p.Number)!.Value, known.MaxBy(p => p.Number)!.Value).Trim();
                });
                var list = string.Join(", ", series);
                var ordered = points.OrderBy(p => p.Along ?? (plan.Focus == ChartFocus.Y ? p.Y : p.X)).ToList();
                text = plan.Kind is { } kind
                    ? string.Format(culture, texts.Summary, kind, points.Select(p => p.Title).Distinct().Count().ToString("N0", culture), ordered[0].Title, ordered[^1].Title, list)
                    : list;
            }
        }
        if (plan.References.Count > 0) text = (text + " " + string.Format(culture, texts.References, string.Join(", ", plan.References))).Trim();
        return text;
    }

    public static ChartTable Table(PlanContext plan, List<ChartPoint> all, ChartFocus focus)
    {
        var points = Focus.Distinct(all);
        if (points.Count == 0) return new([], []);
        var byRow = plan.Focus == ChartFocus.Y;
        var first = points[0].Across ?? (byRow ? plan.Definition.Y.Label : plan.X.Any ? plan.Definition.X.Label : null) ?? plan.Texts.Category;

        // One column per series when each has one value per row, which is how a reader compares them.
        var names = points.Select(p => p.Series ?? p.Label).Distinct().ToList();
        var plain = points.TrueForAll(p => p.Fields.Count == 0 && p.Across is null);
        if (plain && points.Select(p => (p.Title, p.Series ?? p.Label)).Distinct().Count() == points.Count)
        {
            var rows = points.GroupBy(p => p.Title).Select(g =>
            {
                var cells = g.ToDictionary(p => p.Series ?? p.Label, ValueOf);
                return (IReadOnlyList<Cell>)[TitleOf(g.First()), .. names.Select(n => cells.GetValueOrDefault(n, new("", default)))];
            });
            var value = byRow ? plan.Definition.X.Label : plan.Definition.Y.Label;
            return Of([first, .. names.Select(n => n.Length > 0 ? n : value ?? plan.Texts.Value)], rows);
        }

        // Otherwise one row per value, with every field it has.
        var hasSeries = points.Exists(p => p.Series is not null && p.Series != p.Title);
        var fields = points.SelectMany(p => p.Fields).Select(f => f.Label).Distinct().ToList();
        var label = points.Select(p => p.Label).FirstOrDefault(l => l.Length > 0) ?? plan.Texts.Value;
        var named = points.Exists(p => p.Name is not null);
        if (plan.Slices) fields = [];
        return Of(
            [.. named ? [plan.Texts.Category] : Array.Empty<string>(), first, .. hasSeries ? [plan.Colors.Label.Length > 0 ? plan.Colors.Label : plan.Texts.Category] : Array.Empty<string>(), label, .. plan.Slices ? ["%"] : Array.Empty<string>(), .. fields.Select(f => f.Length > 0 ? f : plan.Texts.Category)],
            points.Select(p => (IReadOnlyList<Cell>)
            [
                .. named ? [new(p.Name ?? "")] : Array.Empty<Cell>(),
                TitleOf(p),
                .. hasSeries ? [new(p.Series ?? "")] : Array.Empty<Cell>(),
                ValueOf(p),
                .. plan.Slices ? [new(p.Fields.Count > 0 ? p.Fields[0].Value : "")] : Array.Empty<Cell>(),
                .. fields.Select(f => FieldOf(p.Fields.FirstOrDefault(own => own.Label == f))),
            ]));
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

    private static ChartTable Of(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<Cell>> rows)
    {
        var cells = rows.ToList();
        return new(headers, cells.Select(r => (IReadOnlyList<string>)r.Select(c => c.Text).ToList()).ToList())
        {
            Values = cells.Select(r => (IReadOnlyList<ChartValue>)r.Select(c => c.Value).ToList()).ToList(),
        };
    }
}
