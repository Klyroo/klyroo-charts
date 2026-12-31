using Klyroo.Charts.Internal;

namespace Klyroo.Charts.Maui;

/// <summary>The drawing of a <see cref="KlyPlot"/>: it lays the definition out for the size it has, draws it, and answers the finger and the mouse.</summary>
internal sealed class PlotCanvas : ThemedGraphicsView
{
    // A finger covers more than a mouse pointer.
    private const double Reach = 44;

    private ChartDefinition _definition = new();
    private ChartRenderOptions _options = new();
    private ChartScene? _scene;

    public PlotCanvas()
    {
        StartInteraction += (_, e) => Touch(e.Touches, false);
        DragInteraction += (_, e) => Touch(e.Touches, false);
        EndInteraction += (_, e) => Touch(e.Touches, true);
        StartHoverInteraction += (_, e) => Touch(e.Touches, false);
        MoveHoverInteraction += (_, e) => Touch(e.Touches, false);
        EndHoverInteraction += (_, _) => Activate(-1);
    }

    /// <summary>Raised when a finger lifts over a value.</summary>
    public event Action<ChartSelection>? Picked;

    /// <summary>The group whose tooltip shows, or -1.</summary>
    public int Active { get; private set; } = -1;

    public void Set(ChartDefinition definition, ChartRenderOptions options)
    {
        (_definition, _options, _scene) = (definition, options, null);
        Active = -1;
        Invalidate();
    }

    /// <summary>The scene for a size. The last one is kept: a tooltip redraws the chart and does not lay it out again.</summary>
    public ChartScene SceneFor(double width, double height)
    {
        if (_scene is { } last && last.Width == width && last.Height == height) return last;
        _scene = _definition.Render(width, height, _options);
        if (Active >= _scene.Groups.Count) Active = -1;
        return _scene;
    }

    public override void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0) return;
        var scene = SceneFor(dirtyRect.Width, dirtyRect.Height);
        var group = Active < 0 ? null : scene.Groups[Active];
        PlotPainter.Draw(canvas, scene, group);
        if (group is null) return;
        Highlight(canvas, scene, group);
        Tooltip(canvas, scene, group);
    }

    /// <summary>A touch, in the coordinates of the view.</summary>
    internal void Touch(IReadOnlyList<PointF> touches, bool lifted)
    {
        if (touches.Count == 0 || _scene is not { } scene) return;
        var (x, y) = (touches[0].X, touches[0].Y);
        var group = scene.GroupAt(x, y, Reach);
        // The tooltip stays once the finger lifts, to be read. A touch beside every value closes it.
        Activate(group);
        if (lifted && group >= 0) Picked?.Invoke(new(scene.Groups[group], scene.PointAt(group, x, y)));
    }

    private void Activate(int group)
    {
        if (group == Active) return;
        Active = group;
        Invalidate();
    }

    private static void Highlight(ICanvas canvas, ChartScene scene, ChartFocusGroup group)
    {
        // A bar shows by itself which group it is of: the line is for values on a line or a surface.
        if (!group.Points.Any(p => p.Marker)) return;
        var line = new ChartStyle { Stroke = ChartColor.BorderAccented, StrokeOpacity = 0.7 };
        var panel = scene.Panels[group.Panel];
        if (scene.Focus == ChartFocus.X) PlotPainter.Draw(canvas, new ChartLineNode(group.X, panel.Top, group.X, panel.Bottom) { Style = line });
        if (scene.Focus == ChartFocus.Y) PlotPainter.Draw(canvas, new ChartLineNode(panel.Left, group.Y, panel.Right, group.Y) { Style = line });
        foreach (var point in group.Points.Where(p => p.Marker))
        {
            PlotPainter.Draw(canvas, new ChartPathNode(ChartPath.Symbol(0, point.X, point.Y, 9)) { Style = new() { Fill = point.Color, FillOpacity = 0.2 } });
            PlotPainter.Draw(canvas, new ChartPathNode(ChartPath.Symbol(0, point.X, point.Y, 5)) { Style = new() { Fill = point.Color, Stroke = ChartColor.Background, StrokeWidth = 2 } });
        }
    }

    private static void Tooltip(ICanvas canvas, ChartScene scene, ChartFocusGroup group)
    {
        const double Line = 18, Pad = 10, Swatch = 16;
        var titled = group.Title.Length > 0;
        var row = group.Rows.Count == 0 ? 0 : group.Rows.Max(r => (r.Color is null ? 0 : Swatch) + ChartText.Width(r.Label, 12) + 16 + ChartText.Width(r.Value, 12) * 1.1);
        var width = Math.Min(scene.Width - 8, Math.Max(96, Math.Max(ChartText.Width(group.Title, 12) * 1.1, row) + 2 * Pad));
        var height = 12 + Line * (group.Rows.Count + (titled ? 1 : 0));
        double x, y;
        if (scene.Focus == ChartFocus.X)
        {
            // Beside the line, on the side that has room.
            x = group.X + 12 + width <= scene.Width - 4 ? group.X + 12 : group.X - 12 - width;
            y = group.Y - height / 2;
        }
        else
        {
            x = group.X - width / 2;
            y = group.Y - 12 - height >= 4 ? group.Y - 12 - height : group.Y + 16;
        }
        x = Math.Clamp(x, 4, Math.Max(4, scene.Width - width - 4));
        y = Math.Clamp(y, 4, Math.Max(4, scene.Height - height - 4));

        const float radius = 8;
        canvas.SaveState();
        canvas.SetShadow(new SizeF(0, 4), 12, Colors.Black.WithAlpha(0.18f));
        canvas.FillColor = KlyMauiTheme.BackgroundElevated.Resolve();
        canvas.FillRoundedRectangle((float)x, (float)y, (float)width, (float)height, radius);
        canvas.RestoreState();
        canvas.StrokeColor = KlyMauiTheme.Border.Resolve();
        canvas.StrokeSize = 1;
        canvas.StrokeDashPattern = null;
        canvas.DrawRoundedRectangle((float)x, (float)y, (float)width, (float)height, radius);
        var middle = y + 6 + Line / 2;
        if (titled)
        {
            PlotPainter.Draw(canvas, new ChartTextNode(ChartText.Fit(group.Title, width - 2 * Pad, 12), x + Pad, middle) { Anchor = ChartAnchor.Start, Size = 12, Strong = true, Color = ChartColor.Highlighted });
            middle += Line;
        }
        foreach (var r in group.Rows)
        {
            var at = x + Pad;
            if (r.Color is { } color)
            {
                PlotPainter.Draw(canvas, new ChartRectNode(at, middle - 5, 10, 10, 3) { Style = new() { Fill = color } });
                at += Swatch;
            }
            PlotPainter.Draw(canvas, new ChartTextNode(r.Label, at, middle) { Anchor = ChartAnchor.Start, Size = 12 });
            PlotPainter.Draw(canvas, new ChartTextNode(r.Value, x + width - Pad, middle) { Anchor = ChartAnchor.End, Size = 12, Strong = true, Color = ChartColor.Highlighted });
            middle += Line;
        }
    }
}

/// <summary>What the legend shows beside a series: a piece of its line, its color with its texture, or its symbol, drawn as in the chart.</summary>
internal sealed class PlotSwatch : ThemedGraphicsView
{
    private readonly IReadOnlyList<ChartNode> _nodes;

    public PlotSwatch(ChartLegendItem item)
    {
        _nodes = ChartSvg.Swatch(item);
        (WidthRequest, HeightRequest) = (20, 12);
        VerticalOptions = LayoutOptions.Center;
        InputTransparent = true;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    public override void Draw(ICanvas canvas, RectF dirtyRect)
    {
        foreach (var node in _nodes) PlotPainter.Draw(canvas, node);
    }
}

/// <summary>The colors of a scale of numbers, from the lowest to the highest.</summary>
internal sealed class PlotScaleBar : ThemedGraphicsView
{
    private readonly IReadOnlyList<ChartColor> _steps;

    public PlotScaleBar(IReadOnlyList<ChartColor> steps)
    {
        _steps = steps;
        (WidthRequest, HeightRequest) = (144, 12);
        VerticalOptions = LayoutOptions.Center;
        InputTransparent = true;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    public override void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var width = dirtyRect.Width / _steps.Count;
        for (var i = 0; i < _steps.Count; i++)
        {
            canvas.FillColor = PlotColors.Resolve(_steps[i]).Resolve();
            // A little wider than its place, so that no line shows between two steps.
            canvas.FillRectangle(i * width, 0, i == _steps.Count - 1 ? width : width + 0.5f, dirtyRect.Height);
        }
    }
}
