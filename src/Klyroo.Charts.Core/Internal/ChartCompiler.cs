using System.Globalization;

namespace Klyroo.Charts.Internal;

/// <summary>What the marks read and fill while they plan: the domains and the series.</summary>
internal sealed class PlanContext(ChartDefinition definition, ChartRenderOptions options, CultureInfo culture)
{
    private readonly PlanContext? _whole;
    private readonly Dictionary<int, object> _found = [];
    private int _mark;

    /// <summary>
    /// The plan of one panel: the series of the whole chart, and axes of its own except those the panels share. <paramref name="shared"/> holds them; it is not the plan of the
    /// whole, whose piles add up the rows of every panel.
    /// </summary>
    public PlanContext(ChartDefinition definition, ChartRenderOptions options, CultureInfo culture, PlanContext whole, PlanContext? shared) : this(definition, options, culture)
    {
        _whole = whole;
        Colors = whole.Colors;
        X = shared is not null && definition.Facet.SharedX ? shared.X : new(definition.X, "x") { Order = whole.X };
        Left = shared is not null && definition.Facet.SharedY ? shared.Left : new(definition.Y, "y") { Order = whole.Left };
        Right = shared is not null && definition.Facet.SharedY ? shared.Right : new(definition.Y2, "second y") { Order = whole.Right };
    }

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

    public void For(ChartMark mark, int index)
    {
        _mark = index;
        Colors.Axis = Axis = mark.Axis;
    }

    /// <summary>What the mark found in all its rows, while it plans the panel of a part of them; null otherwise.</summary>
    public object? Known => _whole?._found.GetValueOrDefault(_mark);

    /// <summary>Keeps something for <see cref="Known"/>, so that every panel draws the mark the same way.</summary>
    public void Found(object value) => _found[_mark] = value;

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
internal sealed class SceneBuilder(PlanContext plan, List<ChartPoint> points, int panel, ChartFrame left, ChartFrame right)
{
    private readonly List<ChartNode> _nodes = [];

    private ChartYAxis _axis;

    /// <summary>The place of the mark that draws, on the vertical axis it chose.</summary>
    public ChartFrame Frame => _axis == ChartYAxis.Secondary ? right : left;
    public PlacedScale X => Frame.XScale;
    public PlacedScale Y => Frame.YScale;
    public CultureInfo Culture => plan.Culture;
    public ColorBook Colors => plan.Colors;
    public void For(ChartYAxis axis) => _axis = axis;

    public void Add(ChartNode node) => _nodes.Add(node);

    public int Point(ChartPoint point)
    {
        points.Add(point with { Index = points.Count, Axis = _axis, Panel = panel });
        return points.Count - 1;
    }

    public List<ChartNode> Take()
    {
        var nodes = _nodes.ToList();
        _nodes.Clear();
        return nodes;
    }
}

internal static partial class ChartCompiler
{
    internal const double LabelSize = 11;
    private const double TitleSpace = 20;
    private static readonly ChartStyle GridStyle = new() { Stroke = ChartColor.Border.WithStrength(0.7) };
    private static readonly ChartStyle AxisStyle = new() { Stroke = ChartColor.BorderAccented.WithStrength(0.5) };

    public static ChartScene Compile(ChartDefinition definition, double width, double height, ChartRenderOptions options)
    {
        var culture = options.Culture ?? CultureInfo.CurrentCulture;
        // The whole chart is planned first, even when it is cut: the series, their order and the words are the same in every panel.
        var plan = new PlanContext(definition, options, culture);
        var draws = Plan(plan, definition.Marks);
        var plots = FacetsOf(definition) is { } facets ? Cut(definition, options, culture, plan, facets, width, height) : [Whole(definition, options, culture, plan, draws, width, height)];

        // An axis that each panel has for itself has no part to show in all of them.
        bool wide = !plots[0].Cut || definition.Facet.SharedX, tall = !plots[0].Cut || definition.Facet.SharedY;

        var layers = new List<ChartLayer>();
        var points = new List<ChartPoint>();
        for (var i = 0; i < plots.Count; i++)
        {
            var plot = plots[i];
            var (left, top, right, bottom) = (plot.Panel.Left, plot.Panel.Top, plot.Panel.Right, plot.Panel.Bottom);
            var builder = new SceneBuilder(plot.Plan, points, i, new(left, top, right, bottom, plot.X, plot.Y), new(left, top, right, bottom, plot.X, plot.Y2));
            Grid(builder, plot);
            layers.Add(new(ChartLayerKind.Grid, "grid", false, builder.Take()) { Panel = i });
            foreach (var (mark, draw) in plot.Draws)
            {
                builder.For(mark.Axis);
                draw(builder);
                // Only a fixed end, or a zero that bars and areas start from and the axis leaves out, can be out of the plot. Without one nothing is cut, so a dot on the edge stays whole.
                // Beside other panels everything is, a little further out.
                layers.Add(new(ChartLayerKind.Mark, mark.Id ?? mark.KindName, plot.Cut || plot.Zoomed || Cuts(definition, plot.Plan, mark.Axis), plot.Zoomed ? Seen(builder.Take(), plot.Panel) : builder.Take()) { Panel = i });
            }
            if (options.Brush is { } brush && (brush.Facet.IsNone || brush.Facet == plot.Panel.Value) && Selection(plot, brush) is { } selection) layers.Add(new(ChartLayerKind.Brush, "brush", false, [selection]) { Panel = i });
            builder.For(ChartYAxis.Primary);
            Axes(builder, definition, plot, width, height);
            layers.Add(new(ChartLayerKind.Axis, "axes", false, builder.Take()) { Panel = i });
        }
        var panels = plots.Select(p => p.Panel).ToList();
        if (plots[0].Cut) layers.Add(new(ChartLayerKind.Axis, "titles", false, Titles(definition, plan, plots, width, height)));

        var focus = definition.Focus == ChartFocus.Auto ? plan.Focus : definition.Focus;
        var groups = Focus.Groups(plots[0].Zoomed ? Focus.Seen(points, focus, panels) : points, focus, panels);
        var legend = plan.Colors.Legend(options.Texts);
        var showLegend = definition.Legend ?? (legend.Count > 1 && !plan.Labeled);
        return new ChartScene
        {
            Width = width,
            Height = height,
            PlotLeft = panels.Min(p => p.Left),
            PlotTop = panels.Min(p => p.Top),
            PlotRight = panels.Max(p => p.Right),
            PlotBottom = panels.Max(p => p.Bottom),
            Panels = panels,
            Layers = layers,
            Points = points,
            Groups = groups,
            Focus = focus,
            Plots = plots,
            Zoomable = definition.Zoom & Has(wide, tall),
            Brushable = definition.Brush & Has(true, true),
            Viewport = plots[0].Zoomed ? new() { X = Shown(plots[0].X), Y = Shown(plots[0].Y), Y2 = Shown(plots[0].Y2) } : null,
            Brush = options.Brush,
            Texts = options.Texts,
            Culture = culture,
            Legend = showLegend ? legend : [],
            ColorLegend = definition.Legend == false ? null : plan.Colors.NumberLegend(),
            Description = Describe.Chart(plan, points, panels),
            Table = Describe.Table(plan, points, panels),
            // A chart whose series are all switched off is not empty: its legend brings them back.
            IsEmpty = points.Count == 0 && !legend.Exists(l => l.Hidden) && layers.TrueForAll(l => l.Kind != ChartLayerKind.Mark || l.Nodes.Count == 0),
        };

        ChartAxes Has(bool x, bool y) => (x && plots[0].HasX ? ChartAxes.X : ChartAxes.None) | (y && (plots[0].HasY || plots[0].HasRight) ? ChartAxes.Y : ChartAxes.None);

        static ChartRange? Shown(PlacedScale scale) => scale.Zoomed ? scale.Between(scale.From, scale.To) : null;
    }

    /// <summary>Shows a part of the axes that every panel shares, once the scales have their values and before they have their place.</summary>
    private static void Show(ChartDefinition definition, Plot plot, ChartViewport? view)
    {
        if (view is null) return;
        if (plot.HasX && (!plot.Cut || definition.Facet.SharedX)) plot.X.Show(view.X);
        if (plot.Cut && !definition.Facet.SharedY) return;
        if (plot.HasY) plot.Y.Show(view.Y);
        if (plot.HasRight) plot.Y2.Show(view.Y2);
    }

    /// <summary>The shapes with something inside the plot, or close to it: a renderer can move the drawing a little before it has the next one.</summary>
    private static List<ChartNode> Seen(List<ChartNode> nodes, ChartPanel panel)
    {
        double wide = (panel.Right - panel.Left) / 2, tall = (panel.Bottom - panel.Top) / 2;
        return nodes.Where(n =>
        {
            var (left, top, right, bottom) = Outlines.Bounds(n);
            return right >= panel.Left - wide && left <= panel.Right + wide && bottom >= panel.Top - tall && top <= panel.Bottom + tall;
        }).ToList();
    }

    private static ChartRectNode? Selection(Plot plot, ChartBrush brush)
    {
        var (panel, x, y) = (plot.Panel, brush.X, brush.Y ?? brush.Y2);
        (double Low, double High) across = (panel.Left, panel.Right), along = (panel.Top, panel.Bottom);
        if (x is null && y is null) return null;
        if (x is not null)
        {
            if (!plot.HasX || ChartWindows.PlaceOf(plot.X, x) is not { } place) return null;
            across = place;
        }
        if (y is not null)
        {
            if (ChartWindows.PlaceOf(brush.Y is not null ? plot.Y : plot.Y2, y) is not { } place) return null;
            along = place;
        }
        return new(across.Low, along.Low, across.High - across.Low, along.High - along.Low) { Style = SelectionStyle };
    }

    internal static readonly ChartStyle SelectionStyle = new() { Fill = "primary", FillOpacity = 0.14, Stroke = "primary", StrokeOpacity = 0.8 };

    private static List<(ChartMark Mark, Action<SceneBuilder> Draw)> Plan(PlanContext plan, IEnumerable<ChartMark> marks) => marks.Select((mark, i) =>
    {
        plan.For(mark, i);
        return (mark, mark.Plan(plan));
    }).ToList();

    private static bool Cuts(ChartDefinition definition, PlanContext plan, ChartYAxis axis)
    {
        return Out(definition.X, plan.X) || (axis == ChartYAxis.Secondary ? Out(definition.Y2, plan.Right) : Out(definition.Y, plan.Left));

        static bool Out(ChartAxis axis, Domain domain) => !axis.Min.IsNone || !axis.Max.IsNone || (axis.Zero == false && domain.FromZero);
    }

    private static Plot Whole(ChartDefinition definition, ChartRenderOptions options, CultureInfo culture, PlanContext plan, List<(ChartMark, Action<SceneBuilder>)> draws, double width, double height)
    {
        // A mark with no position (a pie, a treemap) asks nothing of the axes: they are then not drawn.
        var plot = new Plot(plan, draws, plan.X.Place(culture), plan.Left.Place(culture), plan.Right.Place(culture)) { HasX = plan.X.Any, HasY = plan.Left.Any, HasRight = plan.Right.Any };
        Show(definition, plot, options.Viewport);
        Layout(definition, plot, width, height);
        return plot;
    }

    private static void Layout(ChartDefinition definition, Plot plot, double width, double height)
    {
        var (x, y, y2, hasX, hasLeft, hasRight) = (plot.X, plot.Y, plot.Y2, plot.HasX, plot.HasY, plot.HasRight);
        var margin = definition.Margin;
        var hasY = hasLeft || hasRight;
        bool showX = hasX && definition.X.Visible, showY = hasLeft && definition.Y.Visible, showRight = hasRight && definition.Y2.Visible;
        double xTitle = hasX && definition.X.Label is not null ? TitleSpace : 0, yTitle = hasLeft && definition.Y.Label is not null ? TitleSpace : 0, y2Title = hasRight && definition.Y2.Label is not null ? TitleSpace : 0;
        var top = margin.Top ?? (hasX || hasY ? 10 : 4);
        var bottomSpace = margin.Bottom ?? (hasX || hasY ? (showX ? 22 : 6) + xTitle : 4);

        // The height decides the ticks of the y axis, whose labels decide the left side, which decides the ticks of the x axis.
        var bottom = Math.Max(top + 1, height - bottomSpace);
        var yTicks = hasLeft ? YTicks(y, top, bottom) : [];
        var y2Ticks = hasRight ? YTicks(y2, top, bottom) : [];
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
            var widest = Widest(all) + 8;
            if (showX && Tilts(x, all))
            {
                tilt = true;
                var drop = Drop(widest, height);
                if (margin.Bottom is null)
                {
                    bottom = Math.Max(top + 1, height - drop - xTitle);
                    yTicks = hasLeft ? YTicks(y, top, bottom) : [];
                    y2Ticks = hasRight ? YTicks(y2, top, bottom) : [];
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
            xTicks = Spread(x);
        }
        yTicks = yTicks.Select(t => t with { Label = ChartText.Fit(t.Label, Math.Max(longest, left - 12 - yTitle), LabelSize) }).ToList();
        y2Ticks = y2Ticks.Select(t => t with { Label = ChartText.Fit(t.Label, Math.Max(longest, width - right - 12 - y2Title), LabelSize) }).ToList();
        plot.Panel = new("", default, left, top, right, bottom);
        (plot.XTicks, plot.YTicks, plot.Y2Ticks, plot.Tilt) = (xTicks, yTicks, y2Ticks, tilt);
    }

    private static IReadOnlyList<AxisTick> YTicks(PlacedScale scale, double top, double bottom)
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

    /// <summary>The ticks of an x axis of numbers or dates: as many as their labels leave room for.</summary>
    private static IReadOnlyList<AxisTick> Spread(PlacedScale x)
    {
        for (var count = x.Axis.Ticks ?? Math.Clamp((int)(x.Length / 84), 2, 12); ; count--)
        {
            var ticks = x.Ticks(count);
            if (Fits(ticks)) return ticks;
            if (count <= 2) return Thin(ticks, Widest(ticks) + 8);
        }
    }

    private static double Widest(IReadOnlyList<AxisTick> ticks) => ticks.Count == 0 ? 0 : ticks.Max(t => ChartText.Width(t.Label, LabelSize));

    /// <summary>Whether the labels of categories are tilted: they do not fit side by side, and there are few of them. Else some are left out.</summary>
    private static bool Tilts(PlacedScale x, IReadOnlyList<AxisTick> all)
    {
        var step = x.Length / Math.Max(1, all.Count);
        return Widest(all) + 8 > step && all.Count <= 16 && step >= 15 && all.Any(t => t.Label.Length > 4);
    }

    /// <summary>The height tilted labels take.</summary>
    private static double Drop(double widest, double height) => Math.Min(Math.Min(110, widest) * 0.62 + 14, height * 0.4);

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

    private static void Grid(SceneBuilder b, Plot plot)
    {
        var (x, y, y2, hasX, hasY, hasRight) = (plot.X, plot.Y, plot.Y2, plot.HasX, plot.HasY, plot.HasRight);
        var f = b.Frame;
        // The grid helps to read values: the y axis has it, or the x axis when the y axis holds categories.
        if (hasY && (y.Axis.Grid ?? !y.Discrete)) Across(plot.YTicks);
        // Two grids over one another are hard to read: the axis on the right has one when it is alone, or when it is asked for.
        if (hasRight && (y2.Axis.Grid ?? (!hasY && !y2.Discrete))) Across(plot.Y2Ticks);
        if (hasX && (x.Axis.Grid ?? (!x.Discrete && (hasY || !hasRight ? y : y2).Discrete)))
        {
            foreach (var t in plot.XTicks) b.Add(new ChartLineNode(Sharp(t.Position), f.Top, Sharp(t.Position), f.Bottom) { Style = t.Zero ? AxisStyle : GridStyle, Tick = ChartAxes.X });
        }

        void Across(IReadOnlyList<AxisTick> ticks)
        {
            foreach (var t in ticks) b.Add(new ChartLineNode(f.Left, Sharp(t.Position), f.Right, Sharp(t.Position)) { Style = t.Zero ? AxisStyle : GridStyle, Tick = ChartAxes.Y });
        }
    }

    private static void Axes(SceneBuilder b, ChartDefinition definition, Plot plot, double width, double height)
    {
        var (hasX, hasY, hasRight, xTicks, yTicks, y2Ticks) = (plot.HasX, plot.HasY, plot.HasRight, plot.XTicks, plot.YTicks, plot.Y2Ticks);
        // Tiles fill the plot: their edges need no line.
        var bare = plot.Plan.Tiles && plot.X.Discrete && plot.Y.Discrete;
        var f = b.Frame;
        var (leftColor, rightColor) = AxisColors(b.Colors, hasY, hasRight);
        if (hasX && definition.X.Visible)
        {
            // Under values that go below zero, the line at zero is the one the bars stand on: the edge of the plot stays quiet.
            var crosses = bare || (hasY ? yTicks : y2Ticks).Any(t => t.Zero && Math.Abs(t.Position - f.Bottom) > 1);
            if (!crosses) b.Add(new ChartLineNode(f.Left, Sharp(f.Bottom), f.Right, Sharp(f.Bottom)) { Style = AxisStyle });
            foreach (var t in plot.LabelX ? xTicks : [])
            {
                if (plot.Tilt)
                {
                    b.Add(new ChartTextNode(t.Label, t.Position + 3, f.Bottom + 11) { Anchor = ChartAnchor.End, Rotation = -38, Tick = ChartAxes.X });
                    continue;
                }
                b.Add(new ChartTextNode(t.Label, plot.Within(t, width), f.Bottom + 13) { Tick = ChartAxes.X });
            }
        }
        if (hasY && definition.Y.Visible)
        {
            if (b.Y.Discrete && !bare && !xTicks.Any(t => t.Zero && Math.Abs(t.Position - f.Left) > 1)) b.Add(new ChartLineNode(Sharp(f.Left), f.Top, Sharp(f.Left), f.Bottom) { Style = AxisStyle });
            foreach (var t in plot.LabelY ? yTicks : []) b.Add(new ChartTextNode(t.Label, f.Left - 8, t.Position) { Anchor = ChartAnchor.End, Color = leftColor, Tick = ChartAxes.Y });
        }
        if (hasRight && definition.Y2.Visible)
        {
            foreach (var t in y2Ticks)
            {
                // The grid is that of the other axis: a short line says where each value of this one is.
                if (hasY && definition.Y2.Grid != true) b.Add(new ChartLineNode(f.Right, Sharp(t.Position), f.Right + 4, Sharp(t.Position)) { Style = AxisStyle, Tick = ChartAxes.Y });
                if (plot.LabelY2) b.Add(new ChartTextNode(t.Label, f.Right + 8, t.Position) { Anchor = ChartAnchor.Start, Color = rightColor, Tick = ChartAxes.Y });
            }
        }
        if (!plot.Cut) AxisTitles(b.Add, definition, plot, plot.Panel, leftColor, rightColor, width, height);
    }

    /// <summary>The colors of the texts of the vertical axes: of two, one that a single series is read on has the color of that series.</summary>
    private static (ChartColor Left, ChartColor Right) AxisColors(ColorBook colors, bool hasY, bool hasRight) =>
        ((hasRight ? colors.Only(ChartYAxis.Primary) : null) ?? ChartColor.Muted, (hasY ? colors.Only(ChartYAxis.Secondary) : null) ?? ChartColor.Muted);

    private static void AxisTitles(Action<ChartNode> add, ChartDefinition definition, Plot plot, ChartPanel around, ChartColor left, ChartColor right, double width, double height)
    {
        if (plot.HasX && definition.X.Label is { } xLabel) add(new ChartTextNode(xLabel, (around.Left + around.Right) / 2, height - 9) { Size = 12 });
        if (plot.HasY && definition.Y.Label is { } yLabel) add(new ChartTextNode(yLabel, 10, (around.Top + around.Bottom) / 2) { Size = 12, Rotation = -90, Color = left });
        if (plot.HasRight && definition.Y2.Label is { } y2Label) add(new ChartTextNode(y2Label, width - 10, (around.Top + around.Bottom) / 2) { Size = 12, Rotation = 90, Color = right });
    }
}
