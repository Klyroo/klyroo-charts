namespace Klyroo.Charts;

/// <summary>
/// A color of a chart: the name of a Klyroo color token (<c>"primary"</c>, <c>"chart-2"</c>, a color the app registered) or a hex value
/// (<c>"#2563eb"</c>). A token follows the theme, light or dark, in Blazor, in .NET MAUI and in an exported SVG; prefer it to a hex value.
/// </summary>
/// <remarks>Anything else than a token name or a six digit hex value is refused, so a color that comes from data cannot carry CSS.</remarks>
public readonly record struct ChartColor
{
    private readonly string? _value;
    private readonly double _fade;

    /// <summary>Creates a color from a token name or a <c>#rrggbb</c> value.</summary>
    /// <param name="value">The name of a token in lower case letters, digits and hyphens, or <c>#</c> and six hex digits.</param>
    /// <exception cref="ArgumentException"><paramref name="value"/> is neither.</exception>
    public ChartColor(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!(value[0] == '#' ? IsHex(value) : IsToken(value)))
        {
            throw new ArgumentException($"'{value}' is not a chart color: use the name of a color token, such as \"primary\" or \"chart-2\", or a hex value such as \"#2563eb\".", nameof(value));
        }
        _value = value;
    }

    private ChartColor(string? value, double fade)
    {
        _value = value;
        _fade = fade;
    }

    /// <summary>The token name or the hex value.</summary>
    public string Value => _value ?? "chart-1";

    /// <summary>Whether <see cref="Value"/> is a hex value rather than a token.</summary>
    public bool IsHexValue => Value[0] == '#';

    /// <summary>How much of the color there is over the background of the page, from 0 (the background) to 1 (the color). A sequential color scale varies it.</summary>
    public double Strength => 1 - _fade;

    /// <summary>The same color mixed into the background of the page.</summary>
    /// <param name="strength">From 0, the background, to 1, the color itself.</param>
    public ChartColor WithStrength(double strength) => new(_value, 1 - Math.Clamp(strength, 0, 1));

    /// <summary>The default text color.</summary>
    public static ChartColor Text { get; } = new("text", 0);
    /// <summary>The color of secondary text, which axis labels use.</summary>
    public static ChartColor Muted { get; } = new("muted", 0);
    /// <summary>The color of headings and emphasis.</summary>
    public static ChartColor Highlighted { get; } = new("highlighted", 0);
    /// <summary>The background of the page.</summary>
    public static ChartColor Background { get; } = new("background", 0);
    /// <summary>The color of grid lines.</summary>
    public static ChartColor Border { get; } = new("border", 0);
    /// <summary>The color of axis lines.</summary>
    public static ChartColor BorderAccented { get; } = new("border-accented", 0);
    /// <summary>The neutral semantic color.</summary>
    public static ChartColor Neutral { get; } = new("neutral", 0);

    /// <summary>The default series colors, in order: the six chart tokens of Klyroo.UI, then the neutral color.</summary>
    public static IReadOnlyList<ChartColor> Palette { get; } = [new("chart-1"), new("chart-2"), new("chart-3"), new("chart-4"), new("chart-5"), new("chart-6"), Neutral];

    /// <summary>Converts a token name or a hex value.</summary>
    public static implicit operator ChartColor(string value) => new(value);

    /// <summary>The token name or the hex value.</summary>
    public override string ToString() => Value;

    private static bool IsHex(string value) => value.Length == 7 && value.AsSpan(1).IndexOfAnyExcept("0123456789abcdefABCDEF") < 0;

    private static bool IsToken(string value) => value[0] is >= 'a' and <= 'z' && value.AsSpan().IndexOfAnyExcept("abcdefghijklmnopqrstuvwxyz0123456789-") < 0;
}
