using Klyroo.Charts.Internal;

namespace Klyroo.Charts.Maui;

/// <summary>The native colors of a scene.</summary>
internal static class PlotColors
{
    /// <summary>The color of a shape in both themes: the color of the token in the tone of a chart, as in Blazor.</summary>
    /// <exception cref="InvalidOperationException">The token is not a color of the theme and was not registered with <see cref="KlyMauiTheme.Register(KlyColor, KlyColorSet)"/>.</exception>
    public static KlyThemeColor Resolve(ChartColor color) => Resolve(color, set => new(Vivid(set.Fill.Light, color.Value, false), Vivid(set.Fill.Dark, color.Value, true)));

    /// <summary>The color of a text in both themes: the text variant of the token.</summary>
    public static KlyThemeColor ResolveText(ChartColor color) => Resolve(color, set => set.Text);

    /// <summary>Black or white, whichever reads better over a color.</summary>
    public static Color Ink(Color over) => Color.FromArgb(Tone.Ink(over.ToHex()));

    private static Color Vivid(Color color, string token, bool dark) => Color.FromArgb(Tone.Vivid(color.ToHex(), token, dark));

    private static KlyThemeColor Resolve(ChartColor color, Func<KlyColorSet, KlyThemeColor> pick)
    {
        var own = color.IsHexValue ? new KlyThemeColor(Color.FromArgb(color.Value), Color.FromArgb(color.Value)) : color.Value switch
        {
            "text" => KlyMauiTheme.Text,
            "muted" => KlyMauiTheme.TextMuted,
            "highlighted" => KlyMauiTheme.TextHighlighted,
            "background" => KlyMauiTheme.Background,
            "border" => KlyMauiTheme.Border,
            "border-accented" => KlyMauiTheme.BorderAccented,
            "neutral" => Token(color.Value).Text,
            _ => pick(Token(color.Value)),
        };
        return color.Strength >= 1 ? own : new(Mix(own.Light, KlyMauiTheme.Background.Light, color.Strength), Mix(own.Dark, KlyMauiTheme.Background.Dark, color.Strength));
    }

    private static KlyColorSet Token(string name)
    {
        try
        {
            return KlyMauiTheme.Resolve(new KlyColor(name));
        }
        catch (InvalidOperationException) when (Alias(name) is not null)
        {
            return KlyMauiTheme.Resolve(Alias(name)!.Value);
        }
    }

    // A chart token nobody registered follows a semantic color, as in klyroo.css.
    private static KlyColor? Alias(string name) => name switch
    {
        "chart-1" => KlyColor.Primary,
        "chart-2" => KlyColor.Secondary,
        "chart-3" => KlyColor.Info,
        "chart-4" => KlyColor.Error,
        "chart-5" => KlyColor.Success,
        "chart-6" => KlyColor.Warning,
        _ => (KlyColor?)null,
    };

    private static Color Mix(Color over, Color under, double part) => Color.FromArgb(Tone.Mix(over.ToHex(), under.ToHex(), part));
}
