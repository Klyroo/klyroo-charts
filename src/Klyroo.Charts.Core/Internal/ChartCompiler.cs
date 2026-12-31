using System.Globalization;

namespace Klyroo.Charts.Internal;

/// <summary>What the marks read and fill while they plan: the domains and the series.</summary>
internal sealed class PlanContext(ChartDefinition definition, ChartRenderOptions options, CultureInfo culture)
{
    public ChartDefinition Definition => definition;
    public CultureInfo Culture => culture;
    public ChartTexts Texts => options.Texts;
    public Domain X { get; } = new(definition.X, "x");
    public Domain Y => Axis == ChartYAxis.Secondary ? Right : Left;
    public Domain Left { get; } = new(definition.Y, "y");
    public Domain Right { get; } = new(definition.Y2, "second y");
    public ColorBook Colors { get; } = new(definition.Color, culture, options.HiddenSeries, options.Patterns);
    public List<string> References { get; } = [];

    /// <summary>The vertical axis of the mark that plans: <see cref="Y"/> and <see cref="YAxis"/> are its own.</summary>
    public ChartYAxis Axis { get; private set; }
    public ChartAxis YAxis => Axis == ChartYAxis.Secondary ? definition.Y2 : definition.Y;

    public void For(ChartMark mark) => Colors.Axis = Axis = mark.Axis;

    /// <summary>What the marks would rather focus: a column wins over a row, and a row over an item.</summary>
    public ChartFocus Focus { get; private set; } = ChartFocus.Nearest;
    /// <summary>The kind of the chart in its description, from the first mark that has one.</summary>
    public string? Kind { get; private set; }
    /// <summary>The main mark cuts a whole in slices.</summary>
    public bool Slices { get; set; }
    /// <summary>A mark fills the plot with tiles: its edges need no line.</summary>
    public bool Tiles { get; set; }
    /// <summary>A mark writes the names of its series itself: the legend only shows when it is asked for.</summary>
    public bool Labeled { get; set; }

    public void Prefer(ChartFocus focus)
    {
        if (focus == ChartFocus.X || (focus == ChartFocus.Y && Focus == ChartFocus.Nearest)) Focus = focus;
    }

    public void Name(string kind) => Kind ??= kind;
}

/// <summary>What the marks draw on once the scales have their pixels.</summary>
internal sealed class SceneBuilder(PlanContext plan, ChartFrame left, ChartFrame right)
{
    private readonly List<ChartNode> _nodes = [];

    private ChartYAxis _axis;

    /// <summary>The place of the mark that draws, on the vertical axis it chose.</summary>
    public ChartFrame Frame => _axis == ChartYAxis.Secondary ? right : left;
    public PlacedScale X => Frame.XScale;
    public PlacedScale Y => Frame.YScale;
    public CultureInfo Culture => plan.Culture;
    public ColorBook Colors => plan.Colors;
    public List<ChartPoint> Points { get; } = [];

    public void For(ChartYAxis axis) => _axis = axis;

    public void Add(ChartNode node) => _nodes.Add(node);

    public int Point(ChartPoint point)
    {
        Points.Add(point with { Index = Points.Count, Axis = _axis });
        return Points.Count - 1;
    }

    public List<ChartNode> Take()
    {
        var nodes = _nodes.ToList();
        _nodes.Clear();
        return nodes;
    }
}

internal static class ChartCompiler
{
    private const double LabelSize = 11, TitleSpace = 20;
    private static readonly ChartStyle GridStyle = new() { Stroke = ChartColor.Border.WithStrength(0.7) };
    private static readonly ChartStyle AxisStyle = new() { Stroke = ChartColor.BorderAccented.WithStrength(0.5) };

    public static ChartScene Compile(ChartDefinition definition, double width, double height, ChartRenderOptions options)
    {
        var culture = options.Culture ?? CultureInfo.CurrentCulture;
        var plan = new PlanContext(definition, options, culture);
        var draws = definition.Marks.Select(mark =>
        {
            plan.For(mark);
            return (Mark: mark, Draw: mark.Plan(plan));
        }).ToList();
        // A mark with no position (a pie, a treemap) asks nothing of the axes: they are then not drawn.
        bool hasX = plan.X.Any, hasY = plan.Left.Any, hasRight = plan.Right.Any;
        PlacedScale x = plan.X.Place(culture), y = plan.Left.Place(culture), y2 = plan.Right.Place(culture);

        var (left, top, right, bottom, xTicks, yTicks, y2Ticks, tilt) = Layout(definition, x, y, y2, hasX, hasY, hasRight, width, height);
        var builder = new SceneBuilder(plan, new(left, top, right, bottom, x, y), new(left, top, right, bottom, x, y2));
        var layers = new List<ChartLayer>();

        Grid(builder, x, y, y2, hasX, hasY, hasRight, xTicks, yTicks, y2Ticks);
        layers.Add(new(ChartLayerKind.Grid, "grid", false, builder.Take()));
        foreach (var (mark, draw) in draws)
        {
            builder.For(mark.Axis);
            draw(builder);
            // Only a fixed end, or a zero that bars and areas start from and the axis leaves out, can be out of the plot. Without one nothing is cut, so a dot on the edge stays whole.
            layers.Add(new(ChartLayerKind.Mark, mark.Id ?? mark.KindName, Cuts(definition.X, plan.X) || (mark.Axis == ChartYAxis.Secondary ? Cuts(definition.Y2, plan.Right) : Cuts(definition.Y, plan.Left)), builder.Take()));
        }
        builder.For(ChartYAxis.Primary);
        Axes(builder, definition, plan.Tiles && x.Discrete && y.Discrete, hasX, hasY, hasRight, xTicks, yTicks, y2Ticks, tilt, width, height);
        layers.Add(new(ChartLayerKind.Axis, "axes", false, builder.Take()));

        var focus = definition.Focus == ChartFocus.Auto ? plan.Focus : definition.Focus;
        var points = builder.Points;
        var groups = Focus.Groups(points, focus);
        var legend = plan.Colors.Legend(options.Texts);
        var showLegend = definition.Legend ?? (legend.Count > 1 && !plan.Labeled);
        return new ChartScene
        {
            Width = width,
            Height = height,
            PlotLeft = left,
            PlotTop = top,
            PlotRight = right,
            PlotBottom = bottom,
            Layers = layers,
            Points = points,
            Groups = groups,
            Focus = focus,
            Legend = showLegend ? legend : [],
            ColorLegend = definition.Legend == false ? null : plan.Colors.NumberLegend(),
            Description = Describe.Chart(plan, points),
            Table = Describe.Table(plan, points, focus),
            // A chart whose series are all switched off is not empty: its legend brings them back.
            IsEmpty = points.Count == 0 && !legend.Exists(l => l.Hidden) && layers.TrueForAll(l => l.Kind != ChartLayerKind.Mark || l.Nodes.Count == 0),
        };
    }

    private static bool Cuts(ChartAxis axis, Domain domain) => !axis.Min.IsNone || !axis.Max.IsNone || (axis.Zero == false && domain.FromZero);

    private static (double Left, double Top, double Right, double Bottom, IReadOnlyList<AxisTick> X, IReadOnlyList<AxisTick> Y, IReadOnlyList<AxisTick> Y2, bool Tilt) Layout(
        ChartDefinition definition, PlacedScale x, PlacedScale y, PlacedScale y2, bool hasX, bool hasLeft, bool hasRight, double width, double height)
    {
        var margin = definition.Margin;
        var hasY = hasLeft || hasRight;
        bool showX = hasX && definition.X.Visible, showY = hasLeft && definition.Y.Visible, showRight = hasRight && definition.Y2.Visible;
        double xTitle = hasX && definition.X.Label is not null ? TitleSpace : 0, yTitle = hasLeft && definition.Y.Label is not null ? TitleSpace : 0, y2Title = hasRight && definition.Y2.Label is not null ? TitleSpace : 0;
        var top = margin.Top ?? (hasX || hasY ? 10 : 4);
        var bottomSpace = margin.Bottom ?? (hasX || hasY ? (showX ? 22 : 6) + xTitle : 4);

        // The height decides the ticks of the y axis, whose labels decide the left side, which decides the ticks of the x axis.
        IReadOnlyList<AxisTick> YTicks(PlacedScale scale, double bottom)
        {
            scale.Range(bottom, top);
            if (scale.Discrete)
            {
                scale.Range(top, bottom);
                var all = scale.Ticks(0);
                return Thin(all, 13);
            }
            return scale.Ticks(scale.Axis.Ticks ?? Math.Clamp((int)((bottom - top) / 48), 2, 10));
        }

        var bottom = Math.Max(top + 1, height - bottomSpace);
        var yTicks = hasLeft ? YTicks(y, bottom) : [];
        var y2Ticks = hasRight ? YTicks(y2, bottom) : [];
        var longest = Math.Min(width * 0.35, 180);
        double LeftOf(IReadOnlyList<AxisTick> ticks) => margin.Left ?? (hasX || hasY ? (showY && ticks.Count > 0 ? Math.Min(longest, ticks.Max(t => ChartText.Width(t.Label, LabelSize))) + 10 : 4) + yTitle + 2 : 4);
        var left = LeftOf(yTicks);
        double RightOf(IReadOnlyList<AxisTick> ticks) => margin.Right ?? (hasRight ? Math.Max(14, (showRight && ticks.Count > 0 ? Math.Min(longest, ticks.Max(t => ChartText.Width(t.Label, LabelSize))) + 10 : 4) + y2Title + 2) : hasX || hasY ? 14 : 4);
        var right = Math.Max(left + 1, width - RightOf(y2Ticks));
        x.Range(left, right);

        IReadOnlyList<AxisTick> xTicks = [];
        var tilt = false;
        if (hasX && x.Discrete)
        {
            var all = x.Ticks(0);
            var step = x.Length / Math.Max(1, all.Count);
            var widest = all.Count == 0 ? 0 : all.Max(t => ChartText.Width(t.Label, LabelSize)) + 8;
            // Labels that do not fit side by side are tilted when there are few of them, else some are left out.
            if (showX && widest > step && all.Count <= 16 && step >= 15 && all.Any(t => t.Label.Length > 4))
            {
                tilt = true;
                var drop = Math.Min(Math.Min(110, widest) * 0.62 + 14, height * 0.4);
                if (margin.Bottom is null)
                {
                    bottom = Math.Max(top + 1, height - drop - xTitle);
                    yTicks = hasLeft ? YTicks(y, bottom) : [];
                    y2Ticks = hasRight ? YTicks(y2, bottom) : [];
                    left = LeftOf(yTicks);
                    right = Math.Max(left + 1, width - RightOf(y2Ticks));
                    // The first labels hang to the left of their tick: the plot moves over when they would leave the drawing.
                    if (margin.Left is null)
                    {
                        var over = all.Select((t, i) => Math.Min(104, ChartText.Width(t.Label, LabelSize)) * 0.8 - (i + 0.5) * (right - left) / all.Count - left).Max();
                        left = Math.Min(left + Math.Max(0, over + 4), width * 0.4);
                    }
                    x.Range(left, right);
                    all = x.Ticks(0);
                }
                xTicks = all.Select(t => t with { Label = ChartText.Fit(t.Label, 104, LabelSize) }).ToList();
            }
            else
            {
                xTicks = Thin(all, widest);
            }
        }
        else if (hasX)
        {
            var count = definition.X.Ticks ?? Math.Clamp((int)(x.Length / 84), 2, 12);
            for (; ; count--)
            {
                xTicks = x.Ticks(count);
                if (count <= 2 || Fits(xTicks)) break;
            }
            if (!Fits(xTicks)) xTicks = Thin(xTicks, xTicks.Max(t => ChartText.Width(t.Label, LabelSize)) + 8);
        }
        yTicks = yTicks.Select(t => t with { Label = ChartText.Fit(t.Label, Math.Max(longest, left - 12 - yTitle), LabelSize) }).ToList();
        y2Ticks = y2Ticks.Select(t => t with { Label = ChartText.Fit(t.Label, Math.Max(longest, width - right - 12 - y2Title), LabelSize) }).ToList();
        return (left, top, right, bottom, xTicks, yTicks, y2Ticks, tilt);
    }

    private static bool Fits(IReadOnlyList<AxisTick> ticks)
    {
        for (var i = 1; i < ticks.Count; i++)
        {
            if (Math.Abs(ticks[i].Position - ticks[i - 1].Position) < (ChartText.Width(ticks[i].Label, LabelSize) + ChartText.Width(ticks[i - 1].Label, LabelSize)) / 2 + 8) return false;
        }
        return true;
    }

    /// <summary>One tick out of every few, so that each has <paramref name="space"/> pixels.</summary>
    private static IReadOnlyList<AxisTick> Thin(IReadOnlyList<AxisTick> ticks, double space)
    {
        if (ticks.Count < 2) return ticks;
        var step = Math.Abs(ticks[^1].Position - ticks[0].Position) / (ticks.Count - 1);
        if (step <= 0) return ticks;
        var every = (int)Math.Ceiling(space / step - 1e-9);
        return every <= 1 ? ticks : ticks.Where((_, i) => i % every == 0).ToList();
    }

    /// <summary>The middle of a pixel, where a line one pixel wide covers that pixel alone.</summary>
    private static double Sharp(double at) => Math.Floor(at) + 0.5;

    private static void Grid(SceneBuilder b, PlacedScale x, PlacedScale y, PlacedScale y2, bool hasX, bool hasY, bool hasRight, IReadOnlyList<AxisTick> xTicks, IReadOnlyList<AxisTick> yTicks, IReadOnlyList<AxisTick> y2Ticks)
    {
        var f = b.Frame;
        // The grid helps to read values: the y axis has it, or the x axis when the y axis holds categories.
        if (hasY && (y.Axis.Grid ?? !y.Discrete)) Across(yTicks);
        // Two grids over one another are hard to read: the axis on the right has one when it is alone, or when it is asked for.
        if (hasRight && (y2.Axis.Grid ?? (!hasY && !y2.Discrete))) Across(y2Ticks);
        if (hasX && (x.Axis.Grid ?? (!x.Discrete && (hasY || !hasRight ? y : y2).Discrete)))
        {
            foreach (var t in xTicks) b.Add(new ChartLineNode(Sharp(t.Position), f.Top, Sharp(t.Position), f.Bottom) { Style = t.Zero ? AxisStyle : GridStyle });
        }

        void Across(IReadOnlyList<AxisTick> ticks)
        {
            foreach (var t in ticks) b.Add(new ChartLineNode(f.Left, Sharp(t.Position), f.Right, Sharp(t.Position)) { Style = t.Zero ? AxisStyle : GridStyle });
        }
    }

    private static void Axes(SceneBuilder b, ChartDefinition definition, bool bare, bool hasX, bool hasY, bool hasRight, IReadOnlyList<AxisTick> xTicks, IReadOnlyList<AxisTick> yTicks, IReadOnlyList<AxisTick> y2Ticks, bool tilt, double width, double height)
    {
        var f = b.Frame;
        // Of two axes, one that a single series is read on has its texts in the color of that series.
        ChartColor leftColor = (hasRight ? b.Colors.Only(ChartYAxis.Primary) : null) ?? ChartColor.Muted, rightColor = (hasY ? b.Colors.Only(ChartYAxis.Secondary) : null) ?? ChartColor.Muted;
        if (hasX && definition.X.Visible)
        {
            // Under values that go below zero, the line at zero is the one the bars stand on: the edge of the plot stays quiet.
            var crosses = bare || (hasY ? yTicks : y2Ticks).Any(t => t.Zero && Math.Abs(t.Position - f.Bottom) > 1);
            if (!crosses) b.Add(new ChartLineNode(f.Left, Sharp(f.Bottom), f.Right, Sharp(f.Bottom)) { Style = AxisStyle });
            foreach (var t in xTicks)
            {
                if (tilt)
                {
                    b.Add(new ChartTextNode(t.Label, t.Position + 3, f.Bottom + 11) { Anchor = ChartAnchor.End, Rotation = -38 });
                    continue;
                }
                // A label at an end of the axis stays inside the drawing.
                var half = ChartText.Width(t.Label, LabelSize) / 2;
                b.Add(new ChartTextNode(t.Label, half * 2 >= width ? width / 2 : Math.Clamp(t.Position, half, width - half), f.Bottom + 13));
            }
        }
        if (hasY && definition.Y.Visible)
        {
            if (b.Y.Discrete && !bare && !xTicks.Any(t => t.Zero && Math.Abs(t.Position - f.Left) > 1)) b.Add(new ChartLineNode(Sharp(f.Left), f.Top, Sharp(f.Left), f.Bottom) { Style = AxisStyle });
            foreach (var t in yTicks) b.Add(new ChartTextNode(t.Label, f.Left - 8, t.Position) { Anchor = ChartAnchor.End, Color = leftColor });
        }
        if (hasRight && definition.Y2.Visible)
        {
            foreach (var t in y2Ticks)
            {
                // The grid is that of the other axis: a short line says where each value of this one is.
                if (hasY && definition.Y2.Grid != true) b.Add(new ChartLineNode(f.Right, Sharp(t.Position), f.Right + 4, Sharp(t.Position)) { Style = AxisStyle });
                b.Add(new ChartTextNode(t.Label, f.Right + 8, t.Position) { Anchor = ChartAnchor.Start, Color = rightColor });
            }
        }
        if (hasX && definition.X.Label is { } xLabel) b.Add(new ChartTextNode(xLabel, (f.Left + f.Right) / 2, height - 9) { Size = 12 });
        if (hasY && definition.Y.Label is { } yLabel) b.Add(new ChartTextNode(yLabel, 10, (f.Top + f.Bottom) / 2) { Size = 12, Rotation = -90, Color = leftColor });
        if (hasRight && definition.Y2.Label is { } y2Label) b.Add(new ChartTextNode(y2Label, width - 10, (f.Top + f.Bottom) / 2) { Size = 12, Rotation = 90, Color = rightColor });
    }
}
