using System.Globalization;

namespace Klyroo.Charts.Internal;

/// <summary>Turns the colors of a scene into CSS that follows the theme of the page.</summary>
internal static class PlotPaint
{
    /// <summary>The value of <c>data-color</c> that gives an element the variables of the color, or null for a color that needs none (a hex value, a color of the page).</summary>
    public static string? Token(ChartColor color) => color.IsHexValue || Page(color.Value) is not null ? null : color.Value;

    /// <summary>The CSS color, on an element that carries <see cref="Token"/>. A <see cref="ChartColor"/> holds a token name or a hex value and nothing else, so no CSS can come from the data.</summary>
    public static string Css(ChartColor color)
    {
        var css = color.IsHexValue ? color.Value : Page(color.Value) ?? "var(--kly-color-text)";
        return color.Strength >= 1 ? css : string.Create(CultureInfo.InvariantCulture, $"color-mix(in srgb, {css} {color.Strength * 100:0.#}%, var(--klyroo-bg))");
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
