using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Klyroo.Charts.Internal;

/// <summary>The shapes of a scene as SVG elements. It renders again only for another scene: a parent that renders for another reason costs nothing here.</summary>
internal sealed class PlotDrawing : IComponent
{
    private RenderHandle _handle;
    private ChartScene? _scene;
    private string _id = "";

    public void Attach(RenderHandle renderHandle) => _handle = renderHandle;

    public Task SetParametersAsync(ParameterView parameters)
    {
        var scene = parameters.GetValueOrDefault<ChartScene>("Scene")!;
        _id = parameters.GetValueOrDefault<string>("Id")!;
        if (!ReferenceEquals(scene, _scene))
        {
            _scene = scene;
            _handle.Render(Build);
        }
        return Task.CompletedTask;
    }

    private void Build(RenderTreeBuilder b)
    {
        var scene = _scene!;
        var fills = scene.Layers.SelectMany(l => l.Nodes).OfType<ChartShapeNode>().Where(n => n.Style is { Texture: > 0, Fill: not null }).Select(n => (n.Style.Fill!.Value, n.Style.Texture))
            .Concat(scene.Legend.Where(l => l.Shape == ChartLegendShape.Fill && l.Slot % 4 > 0).Select(l => (l.Color, l.Slot % 4)))
            .Distinct().ToList();
        b.OpenElement(0, "defs");
        b.OpenElement(1, "clipPath");
        b.AddAttribute(2, "id", _id + "-clip");
        b.OpenElement(3, "rect");
        b.AddAttribute(4, "x", N(scene.PlotLeft));
        b.AddAttribute(5, "y", N(scene.PlotTop));
        b.AddAttribute(6, "width", N(Math.Max(0, scene.PlotRight - scene.PlotLeft)));
        b.AddAttribute(7, "height", N(Math.Max(0, scene.PlotBottom - scene.PlotTop)));
        b.CloseElement();
        b.CloseElement();
        foreach (var (color, texture) in fills) Pattern(b, _id, color, texture);
        b.CloseElement();
        foreach (var layer in scene.Layers)
        {
            b.OpenElement(20, "g");
            b.AddAttribute(21, "data-layer", layer.Name);
            if (layer.Clip) b.AddAttribute(22, "clip-path", $"url(#{_id}-clip)");
            b.OpenRegion(23);
            foreach (var node in layer.Nodes) Node(b, node, _id);
            b.CloseRegion();
            b.CloseElement();
        }
    }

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
            b.AddAttribute(6, "data-color", PlotPaint.Token(t.Color));
            b.AddAttribute(7, "fill", PlotPaint.Css(t.Color));
            if (t.Strong) b.AddAttribute(8, "font-weight", "600");
            if (t.Rotation != 0) b.AddAttribute(9, "transform", $"rotate({N(t.Rotation)} {N(t.X)} {N(t.Y)})");
            if (t.Over is not null)
            {
                // A thin edge in the color of the page keeps a text readable on any fill and texture.
                b.AddAttribute(10, "stroke", "var(--klyroo-bg)");
                b.AddAttribute(11, "stroke-width", "3");
                b.AddAttribute(12, "stroke-linejoin", "round");
                b.AddAttribute(13, "paint-order", "stroke");
            }
            b.AddContent(14, t.Text);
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
        b.AddAttribute(52, "fill", style.Fill is not { } fill ? "none" : style.Texture == 0 ? PlotPaint.Css(fill) : $"url(#{PatternId(id, fill, style.Texture)})");
        if (style.Fill is not null && style.Texture == 0 && style.FillOpacity < 1) b.AddAttribute(53, "fill-opacity", N(style.FillOpacity));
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

    private static string PatternId(string id, ChartColor color, int texture) => $"{id}-{color.Value.TrimStart('#')}{(color.Strength < 1 ? "-" + (int)Math.Round(color.Strength * 1000) : "")}-t{texture}";

    private static string N(double value) => ChartPath.Number(value);
}
