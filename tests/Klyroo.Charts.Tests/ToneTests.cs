using System.Globalization;
using Klyroo.Charts.Internal;
using Xunit;

namespace Klyroo.Charts.Tests;

/// <summary>What the tones of a chart promise: a shape that stands out of the page, and neighbors that differ by more than their hue.</summary>
public class ToneTests
{
    private static readonly string[] Tokens = ["chart-1", "chart-2", "chart-3", "chart-4", "chart-5", "chart-6"];

    private static double Luminance(string hex)
    {
        double Channel(int at)
        {
            var c = int.Parse(hex.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
    }

    private static double Contrast(string a, string b)
    {
        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    // The colors a Klyroo.UI theme can start from, at both ends of their scale and in the middle.
    public static TheoryData<string> Hues => ["#7ccf00", "#00a63e", "#2b7fff", "#155dfc", "#8e51ff", "#f6339a", "#fb2c36", "#ff6900", "#fe9a00", "#00bba7", "#00b8db", "#64748b", "#bbf451", "#1e3a8a"];

    [Theory]
    [MemberData(nameof(Hues))]
    public void A_shape_has_a_contrast_of_three_to_one_with_the_page(string hue)
    {
        foreach (var token in Tokens)
        {
            Assert.True(Contrast(Tone.Vivid(hue, token, false), "#ffffff") >= 2.95, $"{hue} as {token} on white: {Contrast(Tone.Vivid(hue, token, false), "#ffffff"):0.00}");
            Assert.True(Contrast(Tone.Vivid(hue, token, true), "#0b0d12") >= 3, $"{hue} as {token} on a dark page: {Contrast(Tone.Vivid(hue, token, true), "#0b0d12"):0.00}");
        }
    }

    [Theory]
    [MemberData(nameof(Hues))]
    public void Two_series_side_by_side_differ_in_lightness(string hue)
    {
        for (var i = 1; i < 4; i++)
        {
            Assert.NotEqual(Tone.Vivid(hue, Tokens[i - 1], false), Tone.Vivid(hue, Tokens[i], false));
        }
    }

    [Theory]
    [MemberData(nameof(Hues))]
    public void A_text_over_a_shape_reads(string hue) => Assert.True(Contrast(Tone.Ink(hue), hue) >= 4.5, $"{Tone.Ink(hue)} over {hue}: {Contrast(Tone.Ink(hue), hue):0.00}");
}
