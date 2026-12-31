namespace Klyroo.Charts.Internal;

internal static class Focus
{
    /// <summary>The values by tooltip, from left to right (or top to bottom by row), then in the order they are drawn.</summary>
    public static List<ChartFocusGroup> Groups(List<ChartPoint> points, ChartFocus focus)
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
        var seen = new HashSet<(string, string?, string, string, ChartYAxis)>();
        return points.Where(p => p.Across is not null || seen.Add((p.Title, p.Series, p.Label, p.Value, p.Axis))).ToList();
    }
}
