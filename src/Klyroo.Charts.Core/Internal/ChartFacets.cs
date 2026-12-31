using System.Globalization;

namespace Klyroo.Charts.Internal;

/// <summary>A plot while it is laid out: what draws it, its scales, and what its axes write.</summary>
internal sealed class Plot(PlanContext plan, List<(ChartMark Mark, Action<SceneBuilder> Draw)> draws, PlacedScale x, PlacedScale y, PlacedScale y2)
{
    public PlanContext Plan => plan;
    public List<(ChartMark Mark, Action<SceneBuilder> Draw)> Draws => draws;
    public PlacedScale X => x;
    public PlacedScale Y => y;
    public PlacedScale Y2 => y2;

    /// <summary>Which axes the chart has. A panel without a value has them too.</summary>
    public bool HasX { get; init; }
    public bool HasY { get; init; }
    public bool HasRight { get; init; }

    public ChartPanel Panel { get; set; } = null!;
    public IReadOnlyList<AxisTick> XTicks { get; set; } = [];
    public IReadOnlyList<AxisTick> YTicks { get; set; } = [];
    public IReadOnlyList<AxisTick> Y2Ticks { get; set; } = [];
    public bool Tilt { get; set; }

    /// <summary>Whether it shows a part of an axis.</summary>
    public bool Zoomed => x.Zoomed || y.Zoomed || y2.Zoomed;

    /// <summary>Whether this is a panel of a chart that is cut.</summary>
    public bool Cut { get; init; }
    /// <summary>Whether the axes write their labels here. Panels that share an axis have them once, at the edge.</summary>
    public bool LabelX { get; set; } = true;
    public bool LabelY { get; set; } = true;
    public bool LabelY2 { get; set; } = true;

    /// <summary>How far the labels of the x axis can go past the sides, for those of the next panel.</summary>
    public (double Left, double Right)? Room { get; set; }

    /// <summary>The middle of a label of the x axis: one at an end of the axis stays inside the drawing.</summary>
    public double Within(AxisTick tick, double width)
    {
        var (left, right) = Room ?? (0, width);
        var half = ChartText.Width(tick.Label, ChartCompiler.LabelSize) / 2;
        return half * 2 >= right - left ? (left + right) / 2 : Math.Clamp(tick.Position, left + half, right - half);
    }
}

// The panels of a chart cut with FacetBy.
internal static partial class ChartCompiler
{
    // The strip of a title, the space between two panels, and how far from its plot a shape is still drawn.
    private const double PanelTitle = 20, PanelGap = 16, PanelBleed = 6;

    /// <summary>The panels in order, or null for a chart that is not cut.</summary>
    private static List<ChartValue>? FacetsOf(ChartDefinition definition)
    {
        var asked = definition.Marks.Select(m => m.Facets).OfType<IEnumerable<ChartValue>>().ToList();
        if (asked.Count == 0) return null;
        var found = (definition.Facet.Domain ?? asked.SelectMany(v => v)).Where(v => !v.IsNone).Distinct().ToList();
        if (definition.Facet.Domain is null && !found.Exists(v => v.Kind == ChartValueKind.Category)) found.Sort();
        // No row has a value: the chart is empty, and drawn as one that is not cut.
        return found.Count == 0 ? null : found;
    }

    private static List<Plot> Cut(ChartDefinition definition, ChartRenderOptions options, CultureInfo culture, PlanContext whole, List<ChartValue> facets, double width, double height)
    {
        var shared = new PlanContext(definition, options, culture, whole, null);
        var plans = facets.Select(facet =>
        {
            var plan = new PlanContext(definition, options, culture, whole, shared);
            return (Plan: plan, Draws: Plan(plan, definition.Marks.Select(m => m.In(facet))));
        }).ToList();
        // The scales wait for the last panel: a shared axis has the values of all of them.
        var plots = plans.Select(p => new Plot(p.Plan, p.Draws, p.Plan.X.Place(culture), p.Plan.Left.Place(culture), p.Plan.Right.Place(culture))
        {
            Cut = true,
            HasX = whole.X.Any,
            HasY = whole.Left.Any,
            HasRight = whole.Right.Any,
        }).ToList();
        foreach (var plot in plots) Show(definition, plot, options.Viewport);
        LayoutPanels(definition, plots, facets, culture, width, height);
        return plots;
    }

    private static void LayoutPanels(ChartDefinition definition, List<Plot> plots, List<ChartValue> facets, CultureInfo culture, double width, double height)
    {
        var facet = definition.Facet;
        var margin = definition.Margin;
        bool hasX = plots[0].HasX, hasLeft = plots[0].HasY, hasRight = plots[0].HasRight, hasY = hasLeft || hasRight;
        bool showX = hasX && definition.X.Visible, showY = hasLeft && definition.Y.Visible, showRight = hasRight && definition.Y2.Visible;
        double xTitle = hasX && definition.X.Label is not null ? TitleSpace : 0, yTitle = hasLeft && definition.Y.Label is not null ? TitleSpace : 0, y2Title = hasRight && definition.Y2.Label is not null ? TitleSpace : 0;
        var top = margin.Top ?? 4;
        var columns = facet.Columns is { } asked ? Math.Clamp(asked, 1, plots.Count) : Columns(plots.Count, width, height - top - xTitle, hasX || hasY ? 1.5 : 1, showY ? 40 : 0);
        var rows = (plots.Count + columns - 1) / columns;

        // Labels are on every panel that has an axis of its own, else on those with nothing under them or at their side.
        for (var i = 0; i < plots.Count; i++)
        {
            var plot = plots[i];
            plot.LabelX = facet.SharedX ? i + columns >= plots.Count : plot.Plan.X.Any;
            plot.LabelY = facet.SharedY ? i % columns == 0 : plot.Plan.Left.Any;
            plot.LabelY2 = facet.SharedY ? i % columns == columns - 1 || i == plots.Count - 1 : plot.Plan.Right.Any;
        }

        // The same steps as for one plot: the height decides the ticks of the y axes, whose labels decide the width, which decides the ticks of the x axis.
        // Tilted labels take from the height, so they start it over.
        double under = showX ? 22 : 6, bottom, plotHeight, plotWidth;
        var tilt = false;
        var longest = Math.Min(width * 0.35 / columns, 180);
        double[] lefts = new double[columns], rights = new double[columns];
        while (true)
        {
            bottom = margin.Bottom ?? (hasX || hasY ? under + xTitle : 4);
            var between = PanelGap / 2 + (facet.SharedX || !showX ? 0 : under);
            plotHeight = Math.Max(1, (height - top - bottom - rows * PanelTitle - (rows - 1) * between) / rows);
            for (var i = 0; i < plots.Count; i++)
            {
                var from = top + PanelTitle + i / columns * (plotHeight + PanelTitle + between);
                if (hasLeft) plots[i].YTicks = YTicks(plots[i].Y, from, from + plotHeight);
                if (hasRight) plots[i].Y2Ticks = YTicks(plots[i].Y2, from, from + plotHeight);
                plots[i].Panel = new(facet.Text(facets[i], culture), facets[i], 0, from, 0, from + plotHeight) { Bleed = plots[i].Zoomed || Cuts(definition, plots[i].Plan, ChartYAxis.Primary) || Cuts(definition, plots[i].Plan, ChartYAxis.Secondary) ? 0 : PanelBleed };
            }
            for (var c = 0; c < columns; c++)
            {
                var own = plots.Where((_, i) => i % columns == c).ToList();
                lefts[c] = showY ? Space(own.Where(p => p.LabelY).Select(p => Widest(p.YTicks))) : 0;
                // The labels of the last panel of an incomplete row are over an empty place, and take nothing from the others.
                rights[c] = showRight ? Space(own.Where(p => p.LabelY2 && (!facet.SharedY || c == columns - 1)).Select(p => Widest(p.Y2Ticks))) : 0;
            }
            if (margin.Left is { } fixedLeft) lefts[0] = fixedLeft;
            else lefts[0] += hasX || hasY ? yTitle + (lefts[0] > 0 ? 2 : 6) : 4;
            if (margin.Right is { } fixedRight) rights[^1] = fixedRight;
            else rights[^1] = hasX || hasY ? Math.Max(14, rights[^1] + y2Title + 2) : 4;
            plotWidth = Math.Max(1, (width - lefts.Sum() - rights.Sum() - (columns - 1) * PanelGap) / columns);
            for (var i = 0; i < plots.Count; i++)
            {
                var c = i % columns;
                var from = lefts.Take(c + 1).Sum() + rights.Take(c).Sum() + c * (plotWidth + PanelGap);
                plots[i].Panel = plots[i].Panel with { Left = from, Right = from + plotWidth };
                plots[i].X.Range(from, from + plotWidth);
                plots[i].Room = (c == 0 ? 0 : from - PanelGap / 2, c == columns - 1 ? width : from + plotWidth + PanelGap / 2);
            }
            if (tilt || !showX) break;
            var tilted = plots.Where(p => p.LabelX && p.X.Discrete).Select(p => (p.X, All: p.X.Ticks(0))).Where(p => Tilts(p.X, p.All)).ToList();
            if (tilted.Count == 0) break;
            tilt = true;
            under = Drop(tilted.Max(p => Widest(p.All)) + 8, height / rows);
        }

        foreach (var plot in plots)
        {
            plot.Tilt = tilt && plot.X.Discrete;
            if (hasX) plot.XTicks = !plot.X.Discrete ? Spread(plot.X) : plot.Tilt ? plot.X.Ticks(0).Select(t => t with { Label = ChartText.Fit(t.Label, Math.Min(104, (under - 14) / 0.62), LabelSize) }).ToList() : Beside(plot.X, plotWidth);
            plot.YTicks = plot.YTicks.Select(t => t with { Label = ChartText.Fit(t.Label, margin.Left is { } l ? Math.Max(longest, l - 12 - yTitle) : longest, LabelSize) }).ToList();
            plot.Y2Ticks = plot.Y2Ticks.Select(t => t with { Label = ChartText.Fit(t.Label, margin.Right is { } r ? Math.Max(longest, r - 12 - y2Title) : longest, LabelSize) }).ToList();
        }

        double Space(IEnumerable<double> labels) => labels.DefaultIfEmpty(0).Max() is > 0 and var widest ? Math.Min(longest, widest) + 10 : 0;
    }

    private static IReadOnlyList<AxisTick> Beside(PlacedScale x, double width)
    {
        var all = x.Ticks(0);
        return Thin(all, Widest(all) + 8).Select(t => t with { Label = ChartText.Fit(t.Label, width + PanelGap - 4, LabelSize) }).ToList();
    }

    /// <summary>The number of columns that gives the panels the shape closest to <paramref name="shape"/>, the width of a good one over its height.</summary>
    private static int Columns(int count, double width, double height, double shape, double labels)
    {
        var (best, least) = (1, double.MaxValue);
        for (var c = 1; c <= count; c++)
        {
            var rows = (count + c - 1) / c;
            double w = Math.Max(1, (width - labels - (c - 1) * PanelGap) / c), h = Math.Max(1, (height - 22) / rows - PanelTitle);
            // An empty place is a loss too.
            var off = Math.Abs(Math.Log(w / h / shape)) + (double)(rows * c - count) / count;
            if (off < least - 1e-9) (best, least) = (c, off);
        }
        return best;
    }

    private static List<ChartNode> Titles(ChartDefinition definition, PlanContext plan, List<Plot> plots, double width, double height)
    {
        var nodes = new List<ChartNode>();
        foreach (var p in plots.Select(p => p.Panel))
        {
            if (p.Title.Length > 0) nodes.Add(new ChartTextNode(ChartText.Fit(p.Title, p.Right - p.Left, 12.5), p.Left, p.Top - 10) { Anchor = ChartAnchor.Start, Size = 12, Strong = true, Color = ChartColor.Text });
        }
        var around = new ChartPanel("", default, plots.Min(p => p.Panel.Left), plots.Min(p => p.Panel.Top), plots.Max(p => p.Panel.Right), plots.Max(p => p.Panel.Bottom));
        var (left, right) = AxisColors(plan.Colors, plots[0].HasY, plots[0].HasRight);
        AxisTitles(nodes.Add, definition, plots[0], around, left, right, width, height);
        return nodes;
    }
}
