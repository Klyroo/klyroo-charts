using System.Globalization;

namespace Klyroo.Charts.Internal;

/// <summary>Turns the colors of a scene into CSS that follows the theme of the page.</summary>
internal static class PlotPaint
{
    /// <summary>The value of <c>data-color</c> that gives an element the variables of the color, or null for a color that needs none (a hex value, a color of the page).</summary>
    public static string? Token(ChartColor color) => color.IsHexValue || Page(color.Value) is not null ? null : color.Value;

    /// <summary>The CSS color of a shape, on an element that carries <see cref="Token"/>: the tone of a chart, from the stylesheet. A <see cref="ChartColor"/> holds a token name or a hex value and nothing else, so no CSS can come from the data.</summary>
    public static string Css(ChartColor color) => Css(color, "var(--kly-plot-color)");

    /// <summary>The CSS color of a text, on an element that carries <see cref="Token"/>.</summary>
    public static string TextCss(ChartColor color) => Css(color, "var(--kly-color-text)");

    /// <summary>Black or white, whichever reads better over a color, on an element that carries the <see cref="Token"/> of that color. The same rule as <see cref="Tone.Ink"/>.</summary>
    public static string InkCss(ChartColor over) => $"color(from {Css(over)} xyz-d65 clamp(0,(.179 - y)*1e5,.9505) clamp(0,(.179 - y)*1e5,1) clamp(0,(.179 - y)*1e5,1.089))";

    private static string Css(ChartColor color, string token)
    {
        var css = color.IsHexValue ? color.Value : Page(color.Value) ?? token;
        return color.Strength >= 1 ? css : string.Create(CultureInfo.InvariantCulture, $"color-mix(in oklab, {css} {color.Strength * 100:0.#}%, var(--klyroo-bg))");
    }

    private static string? Page(string token) => token switch
    {
        "text" => "var(--klyroo-text)",
        "muted" => "var(--klyroo-text-muted)",
        "highlighted" => "var(--klyroo-text-highlighted)",
        "background" => "var(--klyroo-bg)",
        "border" => "var(--klyroo-border)",
        "border-accented" => "var(--klyroo-border-accented)",
        _ => null,
    };
}
