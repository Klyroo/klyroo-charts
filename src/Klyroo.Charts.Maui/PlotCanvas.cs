using Klyroo.Charts.Internal;

namespace Klyroo.Charts.Maui;

/// <summary>The drawing of a <see cref="KlyPlot"/>: it lays the definition out for the size it has, draws it, and answers the finger and the mouse.</summary>
internal sealed class PlotCanvas : ThemedGraphicsView
{
    // A finger covers more than a mouse pointer.
    private const double Reach = 44;
    // How far a finger goes before it drags: less is a tap.
    private const double Drag = 8;

    private enum Gesture { None, Pan, Pinch, Brush, Over }

    private ChartDefinition _definition = new();
    private ChartRenderOptions _options = new();
    private ChartScene? _scene;
    // The gesture in progress: where the fingers were when it started, and what showed then.
    private Gesture _gesture;
    private PointF[] _from = [];
    private (ChartWindow? X, ChartWindow? Y) _window;
    private bool _dragged, _hovers;
    private RectF? _selecting;

    public PlotCanvas()
    {
        StartInteraction += (_, e) => Press(e.Touches);
        DragInteraction += (_, e) => Touch(e.Touches, false);
        EndInteraction += (_, e) => Touch(e.Touches, true);
        CancelInteraction += (_, _) => Rest();
        StartHoverInteraction += (_, e) => Hover(e.Touches);
        MoveHoverInteraction += (_, e) => Hover(e.Touches);
        EndHoverInteraction += (_, _) => Activate(-1);
        HandlerChanged += (_, _) => this.AcceptFingers();
    }

    /// <summary>Raised when a finger lifts over a value.</summary>
    public event Action<ChartSelection>? Picked;

    /// <summary>Raised when a finger reaches another tooltip, with its text.</summary>
    public event Action<string>? Reached;

    /// <summary>Raised while fingers zoom or move the chart, with what shows next.</summary>
    public event Action<ChartViewport?>? Moved;

    /// <summary>Raised when they are done.</summary>
    public event Action? Settled;

    /// <summary>Raised when a finger selects, or clears the selection.</summary>
    public event Action<ChartBrush?>? Brushed;

    /// <summary>The rectangle a finger is drawing.</summary>
    internal RectF? Selecting => _selecting;

    /// <summary>The group whose tooltip shows, or -1.</summary>
    public int Active { get; private set; } = -1;

    public void Set(ChartDefinition definition, ChartRenderOptions options)
    {
        // The places of a gesture are those of the chart it started on.
        if (!ReferenceEquals(definition, _definition)) Rest();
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
        PlotPainter.Draw(canvas, scene, group, _selecting is null);
        if (_selecting is { } box) PlotPainter.Draw(canvas, new ChartRectNode(box.X, box.Y, box.Width, box.Height) { Style = ChartCompiler.SelectionStyle });
        if (group is null) return;
        Highlight(canvas, scene, group);
        Tooltip(canvas, scene, group);
    }

    /// <summary>The first touch, or one more finger.</summary>
    internal void Press(IReadOnlyList<PointF> touches)
    {
        Rest();
        Touch(touches, false);
    }

    /// <summary>A touch, in the coordinates of the view.</summary>
    internal void Touch(IReadOnlyList<PointF> touches, bool lifted)
    {
        if (touches.Count == 0 || _scene is not { } scene) return;
        if (!Grab(scene, touches, lifted)) Read(scene, touches, lifted);
    }

    private void Hover(IReadOnlyList<PointF> touches)
    {
        if (touches.Count == 0 || _scene is not { } scene || _gesture != Gesture.None) return;
        // A mouse that passes over the chart says nothing.
        _hovers = true;
        Read(scene, touches, false);
        _hovers = false;
    }

    private void Read(ChartScene scene, IReadOnlyList<PointF> touches, bool lifted)
    {
        var (x, y) = (touches[0].X, touches[0].Y);
        var group = scene.GroupAt(x, y, Reach);
        var moved = group >= 0 && group != Active;
        // The tooltip stays once the finger lifts, to be read. A touch beside every value closes it.
        Activate(group);
        if (moved && !_hovers) Reached?.Invoke(scene.Groups[group].Text);
        if (lifted && group >= 0) Picked?.Invoke(new(scene.Groups[group], scene.PointAt(group, x, y)));
    }

    // Whether the touch zooms, moves or selects. A chart without these options reads its values, as does one that shows everything and has nowhere to move to.
    private bool Grab(ChartScene scene, IReadOnlyList<PointF> touches, bool lifted)
    {
        if (scene.Zoomable == ChartAxes.None && scene.Brushable == ChartAxes.None) return false;
        // A finger that stays after a pinch does nothing more.
        if (_gesture == Gesture.Over) return true;
        if (!lifted && (_gesture == Gesture.None || (touches.Count > 1 && _gesture != Gesture.Pinch))) Start(scene, touches);
        if (_gesture == Gesture.Pinch && touches.Count < 2) lifted = true;
        if (_gesture == Gesture.None) return false;
        if (!_dragged)
        {
            if (_gesture != Gesture.Pinch && touches[0].Distance(_from[0]) < Drag)
            {
                // A tap beside a selection clears it, and reads the value under it as any tap.
                if (lifted && _gesture == Gesture.Brush && scene.Brush is not null) Brushed?.Invoke(null);
                if (lifted) Rest();
                return false;
            }
            var axes = _gesture == Gesture.Brush ? scene.Brushable : scene.Zoomable;
            double across = Math.Abs(touches[0].X - _from[0].X), along = Math.Abs(touches[0].Y - _from[0].Y);
            if (_gesture != Gesture.Pinch && (axes == ChartAxes.X && along > across || axes == ChartAxes.Y && across > along))
            {
                // The other way is for the page, which scrolls.
                _gesture = Gesture.Over;
                return true;
            }
            _dragged = true;
            Activate(-1);
            this.KeepFingers();
        }
        if (_gesture == Gesture.Brush) Select(scene, touches[0], lifted);
        else if (!lifted) Move(scene, touches);
        if (!lifted) return true;
        if (_gesture != Gesture.Brush) Settled?.Invoke();
        Rest();
        _gesture = Gesture.Over;
        return true;
    }

    private void Start(ChartScene scene, IReadOnlyList<PointF> touches)
    {
        Rest();
        bool zooms = scene.Zoomable != ChartAxes.None, moves = zooms && scene.Viewport is not null;
        // Two fingers move a chart that also selects.
        _gesture = touches.Count > 1 && zooms ? Gesture.Pinch : scene.Brushable != ChartAxes.None ? Gesture.Brush : moves ? Gesture.Pan : Gesture.None;
        (_from, _window) = ([.. touches], (scene.WindowX, scene.WindowY));
    }

    private void Rest()
    {
        (_gesture, _dragged) = (Gesture.None, false);
        if (_selecting is null) return;
        _selecting = null;
        Invalidate();
    }

    private void Move(ChartScene scene, IReadOnlyList<PointF> touches)
    {
        var panel = scene.Panels[scene.PanelAt(_from[0].X, _from[0].Y)];
        var factor = _gesture == Gesture.Pinch ? Apart(touches) / Apart(_from) : 1;
        PointF start = Middle(_from), end = Middle(touches);
        double wide = Math.Max(1, panel.Right - panel.Left), tall = Math.Max(1, panel.Bottom - panel.Top);
        var next = scene.Show(
            _window.X?.Grip(factor, (start.X - panel.Left) / wide, (end.X - panel.Left) / wide),
            _window.Y?.Grip(factor, (start.Y - panel.Top) / tall, (end.Y - panel.Top) / tall));
        if (next != scene.Viewport) Moved?.Invoke(next);

        static double Apart(IReadOnlyList<PointF> two) => Math.Max(10, two[0].Distance(two[1]));
        PointF Middle(IReadOnlyList<PointF> of) => _gesture == Gesture.Pinch ? new((of[0].X + of[1].X) / 2, (of[0].Y + of[1].Y) / 2) : of[0];
    }

    private void Select(ChartScene scene, PointF at, bool lifted)
    {
        var from = _from[0];
        if (lifted)
        {
            _selecting = null;
            Brushed?.Invoke(scene.Select(from.X, from.Y, at.X, at.Y));
            Invalidate();
            return;
        }
        var panel = scene.Panels[scene.PanelAt(from.X, from.Y)];
        var (left, right) = scene.Brushable.HasFlag(ChartAxes.X) ? Between(from.X, at.X, panel.Left, panel.Right) : (panel.Left, panel.Right);
        var (top, bottom) = scene.Brushable.HasFlag(ChartAxes.Y) ? Between(from.Y, at.Y, panel.Top, panel.Bottom) : (panel.Top, panel.Bottom);
        _selecting = RectF.FromLTRB((float)left, (float)top, (float)right, (float)bottom);
        Invalidate();

        static (double, double) Between(double a, double b, double low, double high) => (Math.Clamp(Math.Min(a, b), low, high), Math.Clamp(Math.Max(a, b), low, high));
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
