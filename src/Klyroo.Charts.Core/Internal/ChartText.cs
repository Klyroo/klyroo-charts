namespace Klyroo.Charts.Internal;

/// <summary>The width of a text without a font: an estimate a little on the wide side, so that labels which seem to fit do fit in every renderer.</summary>
internal static class ChartText
{
    public static double Width(string text, double size = 11)
    {
        double units = 0;
        foreach (var c in text)
        {
            units += c switch
            {
                'i' or 'l' or 'j' or 'I' or '.' or ',' or ':' or ';' or '\'' or '|' or '!' => 0.3,
                ' ' or 'f' or 't' or 'r' or '(' or ')' or '-' or '/' or '\u00A0' or '\u202F' => 0.38,
                'm' or 'w' or 'M' or 'W' or '%' or '@' => 0.92,
                >= 'A' and <= 'Z' => 0.7,
                >= '\u0300' and <= '\u036F' => 0,
                >= '\u1100' => 1.02,
                _ => 0.58,
            };
        }
        return units * size;
    }

    /// <summary>The text, cut with an ellipsis when it is wider than <paramref name="max"/>.</summary>
    public static string Fit(string text, double max, double size = 11)
    {
        if (Width(text, size) <= max) return text;
        var end = text.Length;
        while (end > 0 && Width(text[..end], size) + size > max) end--;
        // Never half of a surrogate pair.
        if (end > 0 && char.IsHighSurrogate(text[end - 1])) end--;
        return end == 0 ? "" : text[..end].TrimEnd() + "…";
    }
}
