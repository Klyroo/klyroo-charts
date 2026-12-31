using System.Globalization;

namespace Klyroo.Charts.Internal;

/// <summary>
/// The tone a chart gives to a color of the theme: as vivid as it can be with a contrast of 3 to 1 on the page, and light and dark in turn from one series to the
/// next, so that two neighbors differ for a reader who does not tell their hues apart. PlotTheme of Klyroo.Charts has the same numbers for the browser.
/// </summary>
internal static class Tone
{
    // Every tone stays within this much of the lightness of its series, so that the colors of a theme keep some of their own.
    private const double Room = 0.05, Dark = 0.18;

    private static double Low(string token) => token switch
    {
        "chart-2" or "secondary" => 0.44,
        "chart-4" or "error" => 0.52,
        "chart-6" or "warning" => 0.56,
        "chart-1" or "primary" or "chart-3" or "info" or "chart-5" or "success" => 0.60,
        _ => 0.57,
    };

    /// <summary>The color of a shape, from the color of its token.</summary>
    public static string Vivid(string hex, string token, bool dark)
    {
        var (l, a, b) = Lab(hex);
        var chroma = Math.Sqrt(a * a + b * b);
        var low = Low(token) + (dark ? Dark : 0);
        var boost = chroma < 1e-6 ? 1 : Math.Min(0.21, chroma * 1.35) / chroma;
        return Hex(Math.Clamp(l, low, low + Room), a * boost, b * boost);
    }

    /// <summary>Black or white: the one with the higher contrast over a color, which is 4.5 to 1 or more whatever the color.</summary>
    public static string Ink(string hex)
    {
        var (r, g, b) = (Channel(hex, 1), Channel(hex, 3), Channel(hex, 5));
        return 0.2126 * r + 0.7152 * g + 0.0722 * b < 0.179 ? "#ffffff" : "#000000";
    }

    /// <summary>A color with only a part of its strength over another one, in steps the eye sees as even.</summary>
    public static string Mix(string over, string under, double part)
    {
        var (l, a, b) = Lab(over);
        var (l2, a2, b2) = Lab(under);
        double Between(double x, double y) => x * part + y * (1 - part);
        return Hex(Between(l, l2), Between(a, a2), Between(b, b2));
    }

    // A part of a color, in proportion to its light.
    private static double Channel(string hex, int at)
    {
        var c = int.Parse(hex.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    private static (double L, double A, double B) Lab(string hex)
    {
        double r = Channel(hex, 1), g = Channel(hex, 3), b = Channel(hex, 5);
        double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b), m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b), s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return (0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s, 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s, 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    // A color no screen shows gives up saturation until one does, and keeps its hue and its lightness.
    private static string Hex(double l, double a, double b)
    {
        double keep = 1, low = 0, high = 1;
        if (!Shown(Rgb(l, a, b)))
        {
            for (var i = 0; i < 12; i++)
            {
                keep = (low + high) / 2;
                if (Shown(Rgb(l, a * keep, b * keep))) low = keep;
                else high = keep;
            }
            keep = low;
        }
        var (red, green, blue) = Rgb(l, a * keep, b * keep);
        return string.Create(CultureInfo.InvariantCulture, $"#{Byte(red):x2}{Byte(green):x2}{Byte(blue):x2}");

        static bool Shown((double R, double G, double B) c) => Math.Min(c.R, Math.Min(c.G, c.B)) >= -1e-4 && Math.Max(c.R, Math.Max(c.G, c.B)) <= 1.0001;
        static int Byte(double c)
        {
            c = Math.Clamp(c, 0, 1);
            return (int)Math.Round(255 * (c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055));
        }
    }

    private static (double R, double G, double B) Rgb(double l, double a, double b)
    {
        double x = Math.Pow(l + 0.3963377774 * a + 0.2158037573 * b, 3), y = Math.Pow(l - 0.1055613458 * a - 0.0638541728 * b, 3), z = Math.Pow(l - 0.0894841775 * a - 1.2914855480 * b, 3);
        return (4.0767416621 * x - 3.3077115913 * y + 0.2309699292 * z, -1.2684380046 * x + 2.6097574011 * y - 0.3413193965 * z, -0.0041960863 * x - 0.7034186147 * y + 1.7076147010 * z);
    }
}
