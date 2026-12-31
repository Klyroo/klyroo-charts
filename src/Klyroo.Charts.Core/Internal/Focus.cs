namespace Klyroo.Charts.Internal;

internal static class Focus
{
    /// <summary>The values by tooltip, from left to right (or top to bottom by row), then in the order they are drawn.</summary>
    public static List<ChartFocusGroup> Groups(List<ChartPoint> points, ChartFocus focus, IReadOnlyList<ChartPanel> panels)
    {
        if (!Cut(panels)) return Groups(points, focus);
        // Panel after panel. The title says which one, since the keyboard goes from one to the next.
        return points.GroupBy(p => p.Panel).OrderBy(g => g.Key)
            .SelectMany(g => Groups(g.ToList(), focus).Select(own => own with { Title = Within(panels[g.Key].Title, own.Title) }))
            .ToList();
    }

    /// <summary>The values a zoom leaves on screen. In a column or a row, one that is out of it in the other direction stays, at the edge: its series is still named.</summary>
    public static List<ChartPoint> Seen(List<ChartPoint> points, ChartFocus focus, IReadOnlyList<ChartPanel> panels) => points
        .Where(p =>
        {
            var panel = panels[p.Panel];
            // A shape that is partly out can still be touched.
            if (focus == ChartFocus.Nearest && p.Hit is { Sector: false } hit) return hit.A < panel.Right && hit.A + hit.C > panel.Left && hit.B < panel.Bottom && hit.B + hit.D > panel.Top;
            return (focus == ChartFocus.Y || Inside(focus == ChartFocus.X ? p.Along ?? p.X : p.X, panel.Left, panel.Right))
                && (focus == ChartFocus.X || Inside(focus == ChartFocus.Y ? p.Along ?? p.Y : p.Y, panel.Top, panel.Bottom));
        })
        .Select(p =>
        {
            var panel = panels[p.Panel];
            // Its marker would be on the edge, where the value is not.
            var whole = Inside(p.X, panel.Left, panel.Right) && Inside(p.Y, panel.Top, panel.Bottom);
            return p with { X = Math.Clamp(p.X, panel.Left, panel.Right), Y = Math.Clamp(p.Y, panel.Top, panel.Bottom), Marker = p.Marker && whole };
        })
        .ToList();

    private static bool Inside(double at, double low, double high) => at >= low - 0.5 && at <= high + 0.5;

    /// <summary>Whether the chart is cut, even in a single panel: a filter can leave one.</summary>
    public static bool Cut(IReadOnlyList<ChartPanel> panels) => !panels[0].Value.IsNone;

    /// <summary>A name with that of its panel before it.</summary>
    public static string Within(string panel, string name) => panel.Length == 0 ? name : name.Length == 0 ? panel : $"{panel} · {name}";

    private static List<ChartFocusGroup> Groups(List<ChartPoint> points, ChartFocus focus)
    {
        if (focus == ChartFocus.None) return [];
        if (focus is ChartFocus.X or ChartFocus.Y)
        {
            var across = focus == ChartFocus.X;
            return points
                .GroupBy(p => Math.Round(p.Along ?? (across ? p.X : p.Y), 1))
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var own = Distinct(g);
                    var rows = own.SelectMany(p => (IEnumerable<ChartTooltipRow>)[new(p.Series ?? p.Label, p.Value, p.Color), .. p.Fields.Select(f => new ChartTooltipRow(f.Label, f.Value, null))]).ToList();
                    return across
                        ? new ChartFocusGroup(own[0].Title, g.Key, own.Min(p => p.Y), own, rows)
                        : new ChartFocusGroup(own[0].Title, own.Max(p => p.X), g.Key, own, rows);
                })
                .ToList();
        }
        // Slices follow the ring, other items go from left to right.
        var ordered = points.TrueForAll(p => p.Hit is { Sector: true }) ? points.AsEnumerable() : points.OrderBy(p => Math.Round(p.X, 1)).ThenBy(p => p.Y).ThenBy(p => p.Index);
        return ordered.Select(Item).ToList();
    }

    private static ChartFocusGroup Item(ChartPoint p)
    {
        var fields = p.Fields.Select(f => new ChartTooltipRow(f.Label, f.Value, null));
        // A dot has two coordinates to tell, and a name of its own when the mark gives one.
        if (p.Across is { } across) return new(p.Name ?? p.Series ?? "", p.X, p.Y, [p], [new(across, p.Title, null), new(p.Label, p.Value, p.Color), .. fields]);
        var title = p.Series is { } s && s != p.Title ? p.Title.Length > 0 ? $"{p.Title} · {s}" : s : p.Title;
        return new(title, p.X, p.Y, [p], [new(p.Label, p.Value, p.Color), .. fields]);
    }

    // A line over an area of the same rows says the same thing twice: the tooltip and the table keep the first.
    public static List<ChartPoint> Distinct(IEnumerable<ChartPoint> points)
    {
        var seen = new HashSet<(int, string, string?, string, string, ChartYAxis)>();
        return points.Where(p => p.Across is not null || seen.Add((p.Panel, p.Title, p.Series, p.Label, p.Value, p.Axis))).ToList();
    }
}
