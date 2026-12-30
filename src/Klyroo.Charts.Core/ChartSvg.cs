using System.Globalization;
using System.Text;
using Klyroo.Charts.Internal;

namespace Klyroo.Charts;

/// <summary>The colors of an exported chart, by token.</summary>
public sealed record ChartSvgTheme
{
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

    private readonly Dictionary<string, string> _tokens;

    private ChartSvgTheme(Dictionary<string, string> tokens) => _tokens = tokens;

    /// <summary>The default colors of Klyroo.UI on a light page.</summary>
    public static ChartSvgTheme Light { get; } = new(LightTokens);

    /// <summary>The default colors of Klyroo.UI on a dark page.</summary>
    public static ChartSvgTheme Dark { get; } = new(DarkTokens);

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
        return new(new Dictionary<string, string>(_tokens, StringComparer.Ordinal) { [token] = hex }) { FontFamily = FontFamily, Background = Background };
    }

    /// <summary>The hex value of a color. A token the theme does not know takes the primary color.</summary>
    /// <param name="color">The color.</param>
    public string Resolve(ChartColor color)
    {
        var value = color.Value;
        if (!color.IsHexValue)
        {
            value = _tokens.TryGetValue(value, out var own) ? own
                : Series.TryGetValue(value, out var alias) ? _tokens[alias]
                : _tokens["primary"];
        }
        return color.Strength >= 1 ? value : Mix(value, _tokens["background"], color.Strength);
    }

    private static string Mix(string over, string under, double part)
    {
        var text = new StringBuilder("#", 7);
        for (var i = 1; i < 7; i += 2)
        {
            int a = int.Parse(over.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture), b = int.Parse(under.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            text.Append(((int)Math.Round(a * part + b * (1 - part))).ToString("x2", CultureInfo.InvariantCulture));
        }
        return text.ToString();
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
            .Concat(scene.Legend.Where(l => l.Shape == ChartLegendShape.Fill && l.Slot % 4 > 0).Select(l => (Texture: l.Slot % 4, Color: theme.Resolve(l.Color)))).Distinct().ToList();
        svg.Append("<defs>");
        svg.Append(CultureInfo.InvariantCulture, $"<clipPath id=\"{id}c\"><rect x=\"{N(scene.PlotLeft)}\" y=\"{N(scene.PlotTop)}\" width=\"{N(scene.PlotRight - scene.PlotLeft)}\" height=\"{N(scene.PlotBottom - scene.PlotTop)}\"/></clipPath>");
        for (var i = 0; i < textures.Count; i++)
        {
            var (texture, color) = textures[i];
            svg.Append(CultureInfo.InvariantCulture, $"<pattern id=\"{id}t{i}\" patternUnits=\"userSpaceOnUse\" width=\"8\" height=\"8\"><rect width=\"8\" height=\"8\" fill=\"{color}\" opacity=\"0.2\"/><path d=\"{Textures[texture]}\" {(texture == 2 ? "fill" : "fill=\"none\" stroke-width=\"1.5\" stroke")}=\"{color}\"/></pattern>");
        }
        svg.Append("</defs>");
        if (theme.Background) svg.Append(CultureInfo.InvariantCulture, $"<rect width=\"{N(scene.Width)}\" height=\"{N(height)}\" fill=\"{theme.Resolve(ChartColor.Background)}\"/>");

        foreach (var layer in scene.Layers)
        {
            svg.Append(layer.Clip ? $"<g clip-path=\"url(#{id}c)\">" : "<g>");
            foreach (var node in layer.Nodes) Node(svg, node, theme, Fill);
            svg.Append("</g>");
        }
        Legend(svg, scene, legend, theme, Fill);
        return svg.Append("</svg>").ToString();

        string Fill(ChartColor color, int texture)
        {
            var hex = theme.Resolve(color);
            return texture == 0 ? hex : $"url(#{id}t{textures.IndexOf((texture, hex))})";
        }
    }

    private static void Node(StringBuilder svg, ChartNode node, ChartSvgTheme theme, Func<ChartColor, int, string> fill)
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
                svg.Append(CultureInfo.InvariantCulture, $"<text x=\"{N(t.X)}\" y=\"{N(t.Y)}\" dy=\"0.35em\" text-anchor=\"{Anchor(t.Anchor)}\" font-size=\"{N(t.Size)}\" fill=\"{theme.Resolve(t.Color)}\"");
                if (t.Strong) svg.Append(" font-weight=\"600\"");
                if (t.Rotation != 0) svg.Append(CultureInfo.InvariantCulture, $" transform=\"rotate({N(t.Rotation)} {N(t.X)} {N(t.Y)})\"");
                // A thin edge in the color of the page keeps a text readable on any fill.
                if (t.Over is not null) svg.Append(CultureInfo.InvariantCulture, $" stroke=\"{theme.Resolve(ChartColor.Background)}\" stroke-width=\"3\" stroke-linejoin=\"round\" paint-order=\"stroke\"");
                svg.Append('>').Append(Escape(t.Text)).Append("</text>");
                return;
        }
        var style = ((ChartShapeNode)node).Style;
        svg.Append(CultureInfo.InvariantCulture, $" fill=\"{(style.Fill is { } f ? fill(f, style.Texture) : "none")}\"");
        if (style.Fill is not null && style.FillOpacity < 1 && style.Texture == 0) svg.Append(CultureInfo.InvariantCulture, $" fill-opacity=\"{N(style.FillOpacity)}\"");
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
            var width = ChartText.Width(item.Name, 12) + 44;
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

    private static void Legend(StringBuilder svg, ChartScene scene, List<List<(ChartLegendItem Item, double X)>> rows, ChartSvgTheme theme, Func<ChartColor, int, string> fill)
    {
        var y = scene.Height + 8;
        foreach (var row in rows)
        {
            foreach (var (item, x) in row)
            {
                foreach (var node in Swatch(item, x, y)) Node(svg, node, theme, fill);
                Node(svg, new ChartTextNode(item.Name, x + 28, y) { Anchor = ChartAnchor.Start, Size = 12, Color = ChartColor.Text }, theme, fill);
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

    /// <summary>What a legend shows beside the name of a series, in a box of 20 by 12 pixels: its line with its dash, its texture or its symbol.</summary>
    /// <param name="item">The series.</param>
    /// <param name="x">The left side of the box.</param>
    /// <param name="y">The middle of the box.</param>
    public static IReadOnlyList<ChartNode> Swatch(ChartLegendItem item, double x = 0, double y = 6)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.Shape switch
        {
            ChartLegendShape.Line => [new ChartLineNode(x, y, x + 20, y) { Style = new() { Stroke = item.Color, StrokeWidth = 2, Dash = LineMark<int>.DashOf(item.Dash, item.Slot) } }],
            ChartLegendShape.Symbol => [new ChartPathNode(ChartPath.Symbol(item.Slot, x + 10, y, 4.5)) { Style = new() { Fill = item.Color, FillOpacity = 0.35, Stroke = item.Color, StrokeWidth = 1.5 } }],
            ChartLegendShape.Tint => [new ChartRectNode(x + 2, y - 5.5, 16, 11, 2) { Style = new() { Fill = item.Color.WithStrength(0.22), Stroke = item.Color } }],
            _ => [new ChartRectNode(x + 2, y - 5.5, 16, 11, 2) { Style = new() { Fill = item.Color, Texture = item.Slot % 4, Stroke = item.Color } }],
        };
    }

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
