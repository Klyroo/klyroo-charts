using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Klyroo.Charts.Internal;

/// <summary>The shapes of a scene as SVG elements. It renders again only for another scene: a parent that renders for another reason costs nothing here.</summary>
internal sealed class PlotDrawing : IComponent
{
    private RenderHandle _handle;
    private ChartScene? _scene;
    private string _id = "";
    private bool _moves;

    public void Attach(RenderHandle renderHandle) => _handle = renderHandle;

    public Task SetParametersAsync(ParameterView parameters)
    {
        var scene = parameters.GetValueOrDefault<ChartScene>("Scene")!;
        _id = parameters.GetValueOrDefault<string>("Id")!;
        // Whether the browser moves the drawing while it waits for the next one.
        var moves = parameters.GetValueOrDefault<bool>("Moves");
        if (!ReferenceEquals(scene, _scene) || moves != _moves)
        {
            (_scene, _moves) = (scene, moves);
            _handle.Render(Build);
        }
        return Task.CompletedTask;
    }

    private void Build(RenderTreeBuilder b)
    {
        var scene = _scene!;
        var fills = scene.Layers.SelectMany(l => l.Nodes).OfType<ChartShapeNode>().Where(n => n.Style is { Texture: > 0, Fill: not null }).Select(n => (n.Style.Fill!.Value, n.Style.Texture))
            .Concat(scene.Legend.Where(l => l.Texture > 0).Select(l => (l.Color, l.Texture)))
            .Distinct().ToList();
        b.OpenElement(0, "defs");
        for (var i = 0; i < scene.Panels.Count; i++)
        {
            var (x, y, width, height) = ChartSvg.Cut(scene.Panels[i]);
            b.OpenElement(1, "clipPath");
            b.AddAttribute(2, "id", ClipId(i));
            b.OpenElement(3, "rect");
            b.AddAttribute(4, "x", N(x));
            b.AddAttribute(5, "y", N(y));
            b.AddAttribute(6, "width", N(width));
            b.AddAttribute(7, "height", N(height));
            b.CloseElement();
            b.CloseElement();
        }
        foreach (var (color, texture) in fills) Pattern(b, _id, color, texture);
        foreach (var (fill, opacity, gradient) in ChartSvg.Gradients(scene)) Gradient(b, _id, fill, opacity, gradient);
        b.CloseElement();
        foreach (var layer in scene.Layers)
        {
            b.OpenElement(20, "g");
            b.AddAttribute(21, "data-layer", layer.Name);
            if (layer.Kind == ChartLayerKind.Mark) b.AddAttribute(24, "data-mark", "");
            var moves = _moves && layer.Kind is ChartLayerKind.Mark or ChartLayerKind.Brush;
            if (_moves && scene.Panels.Count > 1) b.AddAttribute(25, "data-panel", layer.Panel);
            if (layer.Clip || moves)
            {
                // A group of its own: the entrance of a mark has another clip.
                b.OpenElement(26, "g");
                b.AddAttribute(27, layer.Clip ? "clip-path" : "data-clip", $"url(#{ClipId(layer.Panel)})");
            }
            if (moves)
            {
                b.OpenElement(28, "g");
                b.AddAttribute(29, "data-move", "");
            }
            b.OpenRegion(30);
            foreach (var node in layer.Nodes)
            {
                if (_moves && node.Tick != ChartAxes.None)
                {
                    b.OpenElement(32, "g");
                    b.AddAttribute(33, "data-tick", node.Tick == ChartAxes.X ? "x" : "y");
                    b.OpenRegion(34);
                    Node(b, node, _id);
                    b.CloseRegion();
                    b.CloseElement();
                    continue;
                }
                Node(b, node, _id);
            }
            b.CloseRegion();
            if (moves) b.CloseElement();
            if (layer.Clip || moves) b.CloseElement();
            b.CloseElement();
        }
    }

    private string ClipId(int panel) => _id + "-clip" + (panel == 0 ? "" : panel.ToString(CultureInfo.InvariantCulture));

    /// <summary>One shape of a scene, or the swatch of a legend.</summary>
    public static void Node(RenderTreeBuilder b, ChartNode node, string id)
    {
        if (node is ChartTextNode t)
        {
            b.OpenElement(0, "text");
            b.AddAttribute(1, "x", N(t.X));
            b.AddAttribute(2, "y", N(t.Y));
            b.AddAttribute(3, "dy", "0.35em");
            b.AddAttribute(4, "text-anchor", ChartSvg.Anchor(t.Anchor));
            b.AddAttribute(5, "font-size", N(t.Size));
            // Over a shape, the text is black or white and follows the color of that shape.
            var over = ChartSvg.Inked(t) ? t.Over : null;
            b.AddAttribute(6, "data-color", PlotPaint.Token(over ?? t.Color));
            b.AddAttribute(7, "fill", over is { } under ? PlotPaint.InkCss(under) : PlotPaint.TextCss(t.Color));
            if (t.Strong) b.AddAttribute(8, "font-weight", "600");
            if (t.Rotation != 0) b.AddAttribute(9, "transform", $"rotate({N(t.Rotation)} {N(t.X)} {N(t.Y)})");
            if (t.Over is not null && over is null)
            {
                // A thin edge in the color of the page keeps a text readable over lines and textures.
                b.AddAttribute(10, "stroke", "var(--klyroo-bg)");
                b.AddAttribute(11, "stroke-width", "3");
                b.AddAttribute(12, "stroke-linejoin", "round");
                b.AddAttribute(13, "paint-order", "stroke");
            }
            if (t.Point >= 0) b.AddAttribute(14, "data-point", t.Point);
            b.AddContent(15, t.Text);
            b.CloseElement();
            return;
        }
        var shape = (ChartShapeNode)node;
        var style = shape.Style;
        // data-color carries one color: a shape with a fill and a stroke of two different tokens is drawn as two shapes.
        if (style is { Fill: { } fill, Stroke: { } stroke } && PlotPaint.Token(fill) is { } one && PlotPaint.Token(stroke) is { } two && one != two)
        {
            Shape(b, shape, style with { Stroke = null }, id);
            Shape(b, shape, style with { Fill = null }, id);
            return;
        }
        Shape(b, shape, style, id);
    }

    private static void Shape(RenderTreeBuilder b, ChartShapeNode shape, ChartStyle style, string id)
    {
        switch (shape)
        {
            case ChartLineNode l:
                b.OpenElement(20, "line");
                b.AddAttribute(21, "x1", N(l.X1));
                b.AddAttribute(22, "y1", N(l.Y1));
                b.AddAttribute(23, "x2", N(l.X2));
                b.AddAttribute(24, "y2", N(l.Y2));
                break;
            case ChartRectNode r:
                b.OpenElement(30, "rect");
                b.AddAttribute(31, "x", N(r.X));
                b.AddAttribute(32, "y", N(r.Y));
                b.AddAttribute(33, "width", N(r.Width));
                b.AddAttribute(34, "height", N(r.Height));
                if (r.Radius > 0) b.AddAttribute(35, "rx", N(r.Radius));
                break;
            case ChartPathNode p:
                b.OpenElement(40, "path");
                b.AddAttribute(41, "d", p.Path.ToSvg());
                b.AddAttribute(42, "stroke-linejoin", "round");
                b.AddAttribute(43, "stroke-linecap", "round");
                break;
            default:
                throw new NotSupportedException($"{shape.GetType().Name} is not a shape this renderer draws.");
        }
        var token = (style.Fill is { } a ? PlotPaint.Token(a) : null) ?? (style.Stroke is { } c ? PlotPaint.Token(c) : null);
        b.AddAttribute(50, "data-color", token);
        if (shape.Point >= 0) b.AddAttribute(51, "data-point", shape.Point);
        b.AddAttribute(52, "fill", style.Fill is not { } fill ? "none" : style.Texture > 0 ? $"url(#{PatternId(id, fill, style.Texture)})" : style.Gradient is { } g ? $"url(#{GradientId(id, fill, style.FillOpacity, g)})" : PlotPaint.Css(fill));
        if (style is { Fill: not null, Texture: 0, Gradient: null, FillOpacity: < 1 }) b.AddAttribute(53, "fill-opacity", N(style.FillOpacity));
        if (style.Stroke is { } stroke)
        {
            b.AddAttribute(54, "stroke", PlotPaint.Css(stroke));
            b.AddAttribute(55, "stroke-width", N(style.StrokeWidth));
            if (style.StrokeOpacity < 1) b.AddAttribute(56, "stroke-opacity", N(style.StrokeOpacity));
            if (style.Dash is { Count: > 0 } dash) b.AddAttribute(57, "stroke-dasharray", ChartSvg.Dash(dash));
        }
        b.CloseElement();
    }

    private static void Pattern(RenderTreeBuilder b, string id, ChartColor color, int texture)
    {
        var css = PlotPaint.Css(color);
        b.OpenElement(8, "pattern");
        b.AddAttribute(9, "id", PatternId(id, color, texture));
        b.AddAttribute(10, "data-color", PlotPaint.Token(color));
        b.AddAttribute(11, "patternUnits", "userSpaceOnUse");
        b.AddAttribute(12, "width", "8");
        b.AddAttribute(13, "height", "8");
        b.OpenElement(14, "rect");
        b.AddAttribute(15, "width", "8");
        b.AddAttribute(16, "height", "8");
        b.AddAttribute(17, "fill", css);
        b.AddAttribute(18, "opacity", "0.2");
        b.CloseElement();
        b.OpenElement(19, "path");
        b.AddAttribute(20, "d", ChartSvg.Textures[texture]);
        // The dots are filled, the hatches are lines.
        b.AddAttribute(21, "fill", texture == 2 ? css : "none");
        if (texture != 2)
        {
            b.AddAttribute(22, "stroke", css);
            b.AddAttribute(23, "stroke-width", "1.5");
        }
        b.CloseElement();
        b.CloseElement();
    }

    private static void Gradient(RenderTreeBuilder b, string id, ChartColor fill, double opacity, ChartGradient gradient)
    {
        b.OpenElement(30, "linearGradient");
        b.AddAttribute(31, "id", GradientId(id, fill, opacity, gradient));
        if (!gradient.Across)
        {
            b.AddAttribute(32, "x2", "0");
            b.AddAttribute(33, "y2", "1");
        }
        foreach (var (at, color, strength) in (ReadOnlySpan<(string, ChartColor, double)>)[("0", fill, opacity), ("1", gradient.To, gradient.Opacity)])
        {
            b.OpenElement(34, "stop");
            b.AddAttribute(35, "offset", at);
            b.AddAttribute(36, "data-color", PlotPaint.Token(color));
            b.AddAttribute(37, "stop-color", PlotPaint.Css(color));
            b.AddAttribute(38, "stop-opacity", N(strength));
            b.CloseElement();
        }
        b.CloseElement();
    }

    private static string PatternId(string id, ChartColor color, int texture) => $"{id}-{Name(color)}-t{texture}";

    private static string GradientId(string id, ChartColor fill, double opacity, ChartGradient gradient) =>
        $"{id}-{Name(fill)}-{(int)Math.Round(opacity * 1000)}-{Name(gradient.To)}-{(int)Math.Round(gradient.Opacity * 1000)}-{(gradient.Across ? "x" : "y")}";

    private static string Name(ChartColor color) => color.Value.TrimStart('#') + (color.Strength < 1 ? "-" + (int)Math.Round(color.Strength * 1000) : "");

    private static string N(double value) => ChartPath.Number(value);
}
