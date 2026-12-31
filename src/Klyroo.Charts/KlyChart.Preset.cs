using System.Globalization;

#if KLYROO_NATIVE
namespace Klyroo.Charts.Maui;
#else
namespace Klyroo.Charts;
#endif

/// <summary>Compiles typed rows and series into a plot definition.</summary>
public partial class KlyChart<TItem, TIndex>
{
    private sealed record Point(int Row, int Series, ChartValue X, double? Y, string Label, double? Size);
    private ChartDefinition _definition = new();

    private ChartValue Position(TIndex index) => IndexScale == KlyChartIndexScale.Category
        ? Convert.ToString(index, Culture) : index switch
        {
            null => default,
            DateTime d => d,
            DateOnly d => d,
            DateTimeOffset d => d,
            double d => d,
            float f => f,
            decimal m => m,
            int i => i,
            long l => l,
            _ => Convert.ToString(index, Culture),
        };

    private void CompilePreset()
    {
        var ring = Type == KlyChartType.Donut;
        var across = Type == KlyChartType.Funnel || (Type == KlyChartType.Bar && Horizontal && !Categories.Any(c => c.OverlayLine));
        var points = new List<Point>();
        var count = ring || Type == KlyChartType.Funnel ? Math.Min(1, Categories.Count) : Categories.Count;
        for (var i = 0; i < Data.Count; i++)
        {
            var item = Data[i];
            var x = Position(Index(item));
            for (var j = 0; j < count; j++)
            {
                var c = Categories[j];
                points.Add(new(i, j, x, c.Value(item), c.Name, c.Size?.Invoke(item)));
            }
        }
        var curve = Curve switch { KlyChartCurve.Monotone => ChartCurve.Monotone, KlyChartCurve.Step => ChartCurve.StepAfter, _ => ChartCurve.Linear };
        var bars = Stacked ? ChartArrange.Stack : ChartArrange.Group;
        var mixed = Type == KlyChartType.Bar && Categories.Any(c => c.OverlayLine);
        var columns = mixed ? points.Where(p => !Categories[p.Series].OverlayLine).ToList() : points;
        ChartMark mark = Type switch
        {
            KlyChartType.Line => Mark.LineY(points, p => p.X, p => p.Y) with { ColorBy = p => p.Label, Points = Points, TimeGap = TimeGap, Curve = curve },
            KlyChartType.Area => Mark.AreaY(points, p => p.X, p => p.Y) with { ColorBy = p => p.Label, TimeGap = TimeGap, Curve = curve, Arrange = Stacked ? ChartArrange.Stack : ChartArrange.Overlap },
            KlyChartType.Scatter => Mark.Dot(points, p => p.X, p => p.Y) with { ColorBy = p => p.Label, Size = Categories.Any(c => c.Size is not null) ? p => p.Size : null },
            KlyChartType.Donut => Mark.Pie(points, p => p.X, p => p.Y) with { InnerRadius = Math.Clamp(1 - 2d * Thickness / Math.Max(1, PlotHeight), .05, .95) },
            _ when across => Mark.BarX(points, p => p.Y, p => p.X) with { ColorBy = p => p.Label, Arrange = bars },
            _ => Mark.BarY(columns, p => p.X, p => p.Y) with { ColorBy = p => p.Label, Arrange = bars },
        };
        var marks = new List<ChartMark> { mark };
        if (mixed)
        {
            var lines = points.Where(p => Categories[p.Series].OverlayLine);
            marks.Add(Mark.LineY(lines, p => p.X, p => p.Y) with { ColorBy = p => p.Label, Points = true, TimeGap = TimeGap });
        }
        if (ShowLabels && !ring)
        {
            string? Label(Point p) => p.Y is { } y ? Format?.Invoke(y) ?? y.ToString(Culture) : null;
            marks.Add(across ? Mark.Text(points, p => p.Y, p => p.X, Label) : Mark.Text(points, p => p.X, p => p.Y, Label));
        }
        void Guide(ChartValue a, ChartValue b, bool band, bool vertical, string? label, KlyColor? color)
        {
            var rule = vertical ? (band ? Mark.BandX(a, b, label) : Mark.RuleX(a, label))
                : (band ? Mark.BandY(a, b, label) : Mark.RuleY(a, label));
            marks.Add(color is { } token ? rule with { Color = new ChartColor(token.Value) } : rule);
        }
        foreach (var r in References ?? []) Guide(r.From, r.To, r.IsBand, across, r.Label, r.Color);
        foreach (var r in IndexReferences ?? []) Guide(Position(r.From), Position(r.To), r.IsBand, !across, r.Label, r.Color);
        var index = new ChartAxis { Label = XLabel };
        var value = new ChartAxis { Label = YLabel, Formatter = Format is { } format ? (v, _) => format(v.Number) : null };
        var palette = Colors?.Select(c => new ChartColor(c.Value)).ToArray();
        if (palette is null && Categories.Any(c => c.Color.HasValue))
            palette = Categories.Select((c, i) => new ChartColor(c.Color?.Value ?? $"chart-{i % 6 + 1}")).ToArray();
        _definition = new()
        {
            Marks = marks,
            X = across ? value : index,
            Y = across ? index : value,
            Legend = Legend,
            Color = new() { Palette = palette }
        };
    }
}
