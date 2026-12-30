namespace Klyroo.Charts.Maui;

/// <summary>The native colors of a scene.</summary>
internal static class PlotColors
{
    /// <summary>The color in both themes. A token is the text variant of its color, which has the contrast of a line or an outline, as in Blazor.</summary>
    /// <exception cref="InvalidOperationException">The token is not a color of the theme and was not registered with <see cref="KlyTheme.Register"/>.</exception>
    public static KlyThemeColor Resolve(ChartColor color)
    {
        var own = color.IsHexValue ? new KlyThemeColor(Color.FromArgb(color.Value), Color.FromArgb(color.Value)) : color.Value switch
        {
            "text" => KlyTheme.Text,
            "muted" => KlyTheme.TextMuted,
            "highlighted" => KlyTheme.TextHighlighted,
            "background" => KlyTheme.Background,
            "border" => KlyTheme.Border,
            "border-accented" => KlyTheme.BorderAccented,
            _ => Token(color.Value).Text,
        };
        return color.Strength >= 1 ? own : new(Mix(own.Light, KlyTheme.Background.Light, color.Strength), Mix(own.Dark, KlyTheme.Background.Dark, color.Strength));
    }

    private static KlyColorSet Token(string name)
    {
        try
        {
            return KlyTheme.Resolve(new KlyColor(name));
        }
        catch (InvalidOperationException) when (Alias(name) is not null)
        {
            return KlyTheme.Resolve(Alias(name)!.Value);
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

    private static Color Mix(Color over, Color under, double part)
    {
        var p = (float)part;
        return new(over.Red * p + under.Red * (1 - p), over.Green * p + under.Green * (1 - p), over.Blue * p + under.Blue * (1 - p));
    }
}
