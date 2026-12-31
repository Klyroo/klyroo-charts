using System.Globalization;
using System.Text;
using Klyroo.Charts.Internal;

namespace Klyroo.Charts;

/// <summary>The colors of an exported chart, by token.</summary>
public sealed record ChartSvgTheme
{
    // The colors of the theme, which the shapes take in the tone of a chart. The tables of tokens below hold the texts and the page.
    private static readonly Dictionary<string, string> LightShapes = Shapes(false, "#b6ff00", "#1a5e68", "#2555a0", "#a53125", "#146439", "#d86010");
    private static readonly Dictionary<string, string> DarkShapes = Shapes(true, "#b6ff00", "#64c3cf", "#7fb2ff", "#ff6b4a", "#7bd88f", "#ff8a4c");
    private static readonly Dictionary<string, string> LightTokens = new(StringComparer.Ordinal)
    {
        ["primary"] = "#3b5900",
        ["secondary"] = "#1a5e68",
        ["success"] = "#136238",
        ["info"] = "#23549e",
        ["warning"] = "#9c3d08",
        ["error"] = "#9d2c1a",
        ["neutral"] = "#1f2937",
        ["text"] = "#1f2937",
        ["highlighted"] = "#0b0f14",
        ["muted"] = "#4b5563",
        ["background"] = "#ffffff",
        ["border"] = "#d4d8de",
        ["border-accented"] = "#6b7280",
    };
    private static readonly Dictionary<string, string> DarkTokens = new(StringComparer.Ordinal)
    {
        ["primary"] = "#b6ff00",
        ["secondary"] = "#64c3cf",
        ["success"] = "#7bd88f",
        ["info"] = "#7fb2ff",
        ["warning"] = "#ff8a4c",
        ["error"] = "#ff7759",
        ["neutral"] = "#e5e7eb",
        ["text"] = "#e5e7eb",
        ["highlighted"] = "#ffffff",
        ["muted"] = "#9ca3af",
        ["background"] = "#0b0f14",
        ["border"] = "#242e3b",
        ["border-accented"] = "#647080",
    };
    // The series tokens follow the semantic colors, as in klyroo.css.
    private static readonly Dictionary<string, string> Series = new(StringComparer.Ordinal)
    {
        ["chart-1"] = "primary",
        ["chart-2"] = "secondary",
        ["chart-3"] = "info",
        ["chart-4"] = "error",
        ["chart-5"] = "success",
        ["chart-6"] = "warning",
    };

    private readonly Dictionary<string, string> _tokens, _shapes;

    private ChartSvgTheme(Dictionary<string, string> tokens, Dictionary<string, string> shapes) => (_tokens, _shapes) = (tokens, shapes);

    private static Dictionary<string, string> Shapes(bool dark, params ReadOnlySpan<string> colors)
    {
        string[] names = ["primary", "secondary", "info", "error", "success", "warning"];
        var shapes = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < names.Length; i++) shapes[names[i]] = Tone.Vivid(colors[i], names[i], dark);
        return shapes;
    }

    /// <summary>The default colors of Klyroo.UI on a light page.</summary>
    public static ChartSvgTheme Light { get; } = new(LightTokens, LightShapes);

    /// <summary>The default colors of Klyroo.UI on a dark page.</summary>
    public static ChartSvgTheme Dark { get; } = new(DarkTokens, DarkShapes);

    /// <summary>The font family of the texts.</summary>
    public string FontFamily { get; init; } = "system-ui, -apple-system, 'Segoe UI', Roboto, sans-serif";

    /// <summary>Whether to paint the background of the page behind the chart.</summary>
    public bool Background { get; init; } = true;

    /// <summary>The same theme with another value for a token, such as <c>primary</c>, <c>chart-1</c> or <c>background</c>.</summary>
    /// <param name="token">The name of the token.</param>
    /// <param name="hex">Its color, as <c>#rrggbb</c>.</param>
    /// <exception cref="ArgumentException"><paramref name="hex"/> is not a hex color.</exception>
    public ChartSvgTheme With(string token, string hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        if (!new ChartColor(hex).IsHexValue) throw new ArgumentException($"'{hex}' is not a color such as \"#2563eb\".", nameof(hex));
        return new(new Dictionary<string, string>(_tokens, StringComparer.Ordinal) { [token] = hex }, new Dictionary<string, string>(_shapes, StringComparer.Ordinal) { [token] = hex }) { FontFamily = FontFamily, Background = Background };
    }

    /// <summary>The hex value of the color of a shape. A token the theme does not know takes the primary color.</summary>
    /// <param name="color">The color.</param>
    public string Resolve(ChartColor color) => Resolve(color, _shapes);

    /// <summary>The hex value of the color of a text: a darker tone than a shape on a light page.</summary>
    internal string ResolveText(ChartColor color) => Resolve(color, _tokens);

    private string Resolve(ChartColor color, Dictionary<string, string> first)
    {
        var value = color.Value;
        if (!color.IsHexValue)
        {
            var name = first.ContainsKey(value) || _tokens.ContainsKey(value) ? value : Series.GetValueOrDefault(value, "primary");
            value = first.TryGetValue(name, out var own) ? own : _tokens[name];
        }
        return color.Strength >= 1 ? value : Tone.Mix(value, _tokens["background"], color.Strength);
    }
}

/// <summary>Writes a scene as a standalone SVG file, with its colors in it: for an e-mail, a PDF, a report made by a worker, or an image a test compares.</summary>
public static class ChartSvg
{
    /// <summary>The lines of each texture, over a tile of 8 by 8 pixels: none, a hatch, dots and the other hatch.</summary>
    public static IReadOnlyList<string?> Textures { get; } = [null, "M-2 2l4 -4M0 8l8 -8M6 10l4 -4", "M4 2.7a1.3 1.3 0 1 0 0 2.6a1.3 1.3 0 1 0 0 -2.6Z", "M-2 6l4 4M0 0l8 8M6 -2l4 4"];

    /// <summary>Writes the scene.</summary>
    /// <param name="scene">The scene, from <see cref="ChartDefinition.Render"/>.</param>
    /// <param name="theme">The colors; <see cref="ChartSvgTheme.Light"/> by default.</param>
    /// <param name="title">The name of the chart for a screen reader. By default, the description of the scene.</param>
    /// <returns>An <c>svg</c> element. Every text of the data is escaped.</returns>
    public static string Write(ChartScene scene, ChartSvgTheme? theme = null, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(scene);
        theme ??= ChartSvgTheme.Light;
        var legend = LegendRows(scene);
        var height = scene.Height + legend.Count * 20 + (scene.ColorLegend is null ? 0 : 26);
        var svg = new StringBuilder(4096);
        svg.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {N(scene.Width)} {N(height)}\" width=\"{N(scene.Width)}\" height=\"{N(height)}\" role=\"img\" direction=\"ltr\" font-family=\"{Escape(theme.FontFamily)}\">");
        svg.Append("<title>").Append(Escape(title ?? scene.Description)).Append("</title>");

        // The ids carry the content of the file, so two charts in one page do not take the patterns of each other.
        var id = "k" + Hash(scene, theme);
        var textures = scene.Layers.SelectMany(l => l.Nodes).OfType<ChartShapeNode>().Where(n => n.Style is { Texture: > 0, Fill: not null }).Select(n => (n.Style.Texture, Color: theme.Resolve(n.Style.Fill!.Value)))
            .Concat(scene.Legend.Where(l => l.Texture > 0).Select(l => (l.Texture, Color: theme.Resolve(l.Color)))).Distinct().ToList();
        var gradients = Gradients(scene);
        svg.Append("<defs>");
        for (var i = 0; i < scene.Panels.Count; i++)
        {
            var (x, y, w, h) = Cut(scene.Panels[i]);
            svg.Append(CultureInfo.InvariantCulture, $"<clipPath id=\"{ClipId(i)}\"><rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(w)}\" height=\"{N(h)}\"/></clipPath>");
        }
        for (var i = 0; i < textures.Count; i++)
        {
            var (texture, color) = textures[i];
            svg.Append(CultureInfo.InvariantCulture, $"<pattern id=\"{id}t{i}\" patternUnits=\"userSpaceOnUse\" width=\"8\" height=\"8\"><rect width=\"8\" height=\"8\" fill=\"{color}\" opacity=\"0.2\"/><path d=\"{Textures[texture]}\" {(texture == 2 ? "fill" : "fill=\"none\" stroke-width=\"1.5\" stroke")}=\"{color}\"/></pattern>");
        }
        for (var i = 0; i < gradients.Count; i++)
        {
            var g = gradients[i];
            svg.Append(CultureInfo.InvariantCulture, $"<linearGradient id=\"{id}g{i}\"{(g.Gradient.Across ? "" : " x2=\"0\" y2=\"1\"")}><stop stop-color=\"{theme.Resolve(g.Fill)}\" stop-opacity=\"{N(g.Opacity)}\"/><stop offset=\"1\" stop-color=\"{theme.Resolve(g.Gradient.To)}\" stop-opacity=\"{N(g.Gradient.Opacity)}\"/></linearGradient>");
        }
        svg.Append("</defs>");
        if (theme.Background) svg.Append(CultureInfo.InvariantCulture, $"<rect width=\"{N(scene.Width)}\" height=\"{N(height)}\" fill=\"{theme.Resolve(ChartColor.Background)}\"/>");

        foreach (var layer in scene.Layers)
        {
            svg.Append(layer.Clip ? $"<g clip-path=\"url(#{ClipId(layer.Panel)})\">" : "<g>");
            foreach (var node in layer.Nodes) Node(svg, node, theme, Fill);
            svg.Append("</g>");
        }
        Legend(svg, scene, legend, theme, Fill);
        return svg.Append("</svg>").ToString();

        string ClipId(int panel) => id + "c" + (panel == 0 ? "" : panel.ToString(CultureInfo.InvariantCulture));

        string Fill(ChartStyle style)
        {
            var hex = theme.Resolve(style.Fill!.Value);
            return style.Texture > 0 ? $"url(#{id}t{textures.IndexOf((style.Texture, hex))})"
                : style.Gradient is { } gradient ? $"url(#{id}g{gradients.IndexOf((style.Fill.Value, style.FillOpacity, gradient))})"
                : hex;
        }
    }

    /// <summary>What a panel shows of a layer that is cut.</summary>
    internal static (double X, double Y, double Width, double Height) Cut(ChartPanel panel) =>
        (panel.Left - panel.Bleed, panel.Top - panel.Bleed, Math.Max(0, panel.Right - panel.Left) + 2 * panel.Bleed, Math.Max(0, panel.Bottom - panel.Top) + 2 * panel.Bleed);

    /// <summary>The gradients a scene needs, each once.</summary>
    internal static List<(ChartColor Fill, double Opacity, ChartGradient Gradient)> Gradients(ChartScene scene) =>
        scene.Layers.SelectMany(l => l.Nodes).OfType<ChartShapeNode>().Where(n => n.Style is { Gradient: not null, Fill: not null, Texture: 0 })
            .Select(n => (n.Style.Fill!.Value, n.Style.FillOpacity, n.Style.Gradient!)).Distinct().ToList();

    private static void Node(StringBuilder svg, ChartNode node, ChartSvgTheme theme, Func<ChartStyle, string> fill)
    {
        switch (node)
        {
            case ChartLineNode l:
                svg.Append(CultureInfo.InvariantCulture, $"<line x1=\"{N(l.X1)}\" y1=\"{N(l.Y1)}\" x2=\"{N(l.X2)}\" y2=\"{N(l.Y2)}\"");
                break;
            case ChartRectNode r:
                svg.Append(CultureInfo.InvariantCulture, $"<rect x=\"{N(r.X)}\" y=\"{N(r.Y)}\" width=\"{N(r.Width)}\" height=\"{N(r.Height)}\"");
                if (r.Radius > 0) svg.Append(CultureInfo.InvariantCulture, $" rx=\"{N(r.Radius)}\"");
                break;
            case ChartPathNode p:
                svg.Append("<path d=\"").Append(p.Path.ToSvg()).Append('"');
                break;
            case ChartTextNode t:
                svg.Append(CultureInfo.InvariantCulture, $"<text x=\"{N(t.X)}\" y=\"{N(t.Y)}\" dy=\"0.35em\" text-anchor=\"{Anchor(t.Anchor)}\" font-size=\"{N(t.Size)}\" fill=\"{(Inked(t) ? Tone.Ink(theme.Resolve(t.Over!.Value)) : theme.ResolveText(t.Color))}\"");
                if (t.Strong) svg.Append(" font-weight=\"600\"");
                if (t.Rotation != 0) svg.Append(CultureInfo.InvariantCulture, $" transform=\"rotate({N(t.Rotation)} {N(t.X)} {N(t.Y)})\"");
                // A thin edge in the color of the page keeps a text readable over lines.
                if (t.Over is not null && !Inked(t)) svg.Append(CultureInfo.InvariantCulture, $" stroke=\"{theme.Resolve(ChartColor.Background)}\" stroke-width=\"3\" stroke-linejoin=\"round\" paint-order=\"stroke\"");
                svg.Append('>').Append(Escape(t.Text)).Append("</text>");
                return;
        }
        var style = ((ChartShapeNode)node).Style;
        svg.Append(CultureInfo.InvariantCulture, $" fill=\"{(style.Fill is null ? "none" : fill(style))}\"");
        if (style.Fill is not null && style is { FillOpacity: < 1, Texture: 0, Gradient: null }) svg.Append(CultureInfo.InvariantCulture, $" fill-opacity=\"{N(style.FillOpacity)}\"");
        if (style.Stroke is { } s)
        {
            svg.Append(CultureInfo.InvariantCulture, $" stroke=\"{theme.Resolve(s)}\" stroke-width=\"{N(style.StrokeWidth)}\"");
            if (style.StrokeOpacity < 1) svg.Append(CultureInfo.InvariantCulture, $" stroke-opacity=\"{N(style.StrokeOpacity)}\"");
            if (style.Dash is { Count: > 0 } dash) svg.Append(CultureInfo.InvariantCulture, $" stroke-dasharray=\"{Dash(dash)}\"");
            if (node is ChartPathNode) svg.Append(" stroke-linejoin=\"round\" stroke-linecap=\"round\"");
        }
        svg.Append("/>");
    }

    private static List<List<(ChartLegendItem Item, double X)>> LegendRows(ChartScene scene)
    {
        var rows = new List<List<(ChartLegendItem, double)>>();
        double at = double.MaxValue;
        foreach (var item in scene.Legend.Where(l => !l.Hidden))
        {
            var width = ChartText.Width(item.Text, 12) + 44;
            if (at + width > scene.Width || rows.Count == 0)
            {
                rows.Add([]);
                at = 8;
            }
            rows[^1].Add((item, at));
            at += width;
        }
        return rows;
    }

    private static void Legend(StringBuilder svg, ChartScene scene, List<List<(ChartLegendItem Item, double X)>> rows, ChartSvgTheme theme, Func<ChartStyle, string> fill)
    {
        var y = scene.Height + 8;
        foreach (var row in rows)
        {
            foreach (var (item, x) in row)
            {
                foreach (var node in Swatch(item, x, y)) Node(svg, node, theme, fill);
                Node(svg, new ChartTextNode(item.Text, x + 28, y) { Anchor = ChartAnchor.Start, Size = 12, Color = ChartColor.Text }, theme, fill);
            }
            y += 20;
        }
        if (scene.ColorLegend is not { } scale) return;
        double left = 8, size = 16;
        if (scale.Label is { } label)
        {
            Node(svg, new ChartTextNode(label, left, y) { Anchor = ChartAnchor.Start, Size = 12, Color = ChartColor.Text }, theme, fill);
            left += ChartText.Width(label, 12) + 12;
        }
        Node(svg, new ChartTextNode(scale.Min, left, y) { Anchor = ChartAnchor.Start }, theme, fill);
        left += ChartText.Width(scale.Min) + 6;
        foreach (var step in scale.Steps)
        {
            Node(svg, new ChartRectNode(left, y - 6, size, 12) { Style = new() { Fill = step } }, theme, fill);
            left += size;
        }
        Node(svg, new ChartTextNode(scale.Max, left + 6, y) { Anchor = ChartAnchor.Start }, theme, fill);
    }

    /// <summary>What a legend shows beside the name of a series, in a box of 20 by 12 pixels: its line, its color with its texture, or its symbol.</summary>
    /// <param name="item">The series.</param>
    /// <param name="x">The left side of the box.</param>
    /// <param name="y">The middle of the box.</param>
    public static IReadOnlyList<ChartNode> Swatch(ChartLegendItem item, double x = 0, double y = 6)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.Shape switch
        {
            ChartLegendShape.Line when LineMark<int>.DashOf(item.Dash, item.Patterns ? item.Slot : 0) is { } dash => [new ChartPathNode(new ChartPath().MoveTo(x + 1, y).LineTo(x + 19, y)) { Style = new() { Stroke = item.Color, StrokeWidth = 2.5, Dash = dash } }],
            ChartLegendShape.Line => [new ChartRectNode(x + 2, y - 2, 16, 4, 2) { Style = new() { Fill = item.Color } }],
            ChartLegendShape.Symbol => [new ChartPathNode(ChartPath.Symbol(item.Slot, x + 10, y, 5)) { Style = new() { Fill = item.Color } }],
            ChartLegendShape.Disc => [new ChartPathNode(ChartPath.Symbol(0, x + 10, y, 5.5)) { Style = new() { Fill = item.Color, FillOpacity = 0.5, Stroke = item.Color, StrokeWidth = 1.5 } }],
            ChartLegendShape.Tint => [new ChartRectNode(x + 2, y - 5.5, 16, 11, 2) { Style = new() { Fill = item.Color.WithStrength(0.22), Stroke = item.Color } }],
            _ when item.Texture > 0 => [new ChartRectNode(x + 2, y - 5.5, 16, 11, 3) { Style = new() { Fill = item.Color, Texture = item.Texture, Stroke = item.Color } }],
            _ => [new ChartRectNode(x + 4, y - 6, 12, 12, 4) { Style = new() { Fill = item.Color } }],
        };
    }

    /// <summary>Whether a text is over a shape, where it is black or white.</summary>
    internal static bool Inked(ChartTextNode text) => text.Over is { } over && over.Value != ChartColor.Background.Value;

    internal static string Anchor(ChartAnchor anchor) => anchor switch { ChartAnchor.Start => "start", ChartAnchor.End => "end", _ => "middle" };

    internal static string Dash(IReadOnlyList<float> dash) => string.Join(' ', dash.Select(d => N(d)));

    private static string N(double value) => ChartPath.Number(value);

    // Only what XML allows: a control character in the data would make the whole file unreadable.
    private static string Escape(string text)
    {
        var result = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            switch (c)
            {
                case '&': result.Append("&amp;"); break;
                case '<': result.Append("&lt;"); break;
                case '>': result.Append("&gt;"); break;
                case '"': result.Append("&quot;"); break;
                case '\t' or '\n' or '\r': result.Append(' '); break;
                case < ' ' or '\uFFFE' or '\uFFFF': break;
                default:
                    if (!char.IsSurrogate(c)) result.Append(c);
                    else if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])) result.Append(c).Append(text[++i]);
                    break;
            }
        }
        return result.ToString();
    }

    // Not GetHashCode: the same chart gives the same file on every run.
    private static string Hash(ChartScene scene, ChartSvgTheme theme)
    {
        var hash = 2166136261u;
        void Add(string text)
        {
            foreach (var c in text) hash = (hash ^ c) * 16777619;
        }
        Add($"{N(scene.Width)}x{N(scene.Height)}{theme.Resolve(ChartColor.Background)}{theme.Resolve("chart-1")}");
        foreach (var point in scene.Points) Add(point.Title + point.Series + point.Value);
        foreach (var layer in scene.Layers) Add(layer.Name);
        return hash.ToString("x8", CultureInfo.InvariantCulture);
    }
}
