using System.Globalization;
using System.Text;

namespace Klyroo.Charts;

/// <summary>A step of a <see cref="ChartPath"/>.</summary>
public enum ChartPathVerb
{
    /// <summary>Starts a new outline at the end point.</summary>
    Move,
    /// <summary>A straight line to the end point.</summary>
    Line,
    /// <summary>A cubic curve to the end point, through two control points.</summary>
    Curve,
    /// <summary>A line back to the start of the outline.</summary>
    Close,
}

/// <summary>A step of a path: a verb, the two control points of a curve and the end point.</summary>
/// <param name="Verb">What the step does.</param>
/// <param name="X1">The x of the first control point.</param>
/// <param name="Y1">The y of the first control point.</param>
/// <param name="X2">The x of the second control point.</param>
/// <param name="Y2">The y of the second control point.</param>
/// <param name="X">The x of the end point.</param>
/// <param name="Y">The y of the end point.</param>
public readonly record struct ChartPathStep(ChartPathVerb Verb, double X1, double Y1, double X2, double Y2, double X, double Y);

/// <summary>An outline made of lines and cubic curves, the two shapes every renderer draws.</summary>
public sealed class ChartPath
{
    private readonly List<ChartPathStep> _steps = [];

    /// <summary>The steps in order.</summary>
    public IReadOnlyList<ChartPathStep> Steps => _steps;

    /// <summary>Starts a new outline.</summary>
    public ChartPath MoveTo(double x, double y) => Add(new(ChartPathVerb.Move, 0, 0, 0, 0, x, y));

    /// <summary>Draws a straight line.</summary>
    public ChartPath LineTo(double x, double y) => Add(new(ChartPathVerb.Line, 0, 0, 0, 0, x, y));

    /// <summary>Draws a cubic curve through two control points.</summary>
    public ChartPath CurveTo(double x1, double y1, double x2, double y2, double x, double y) => Add(new(ChartPathVerb.Curve, x1, y1, x2, y2, x, y));

    /// <summary>Goes back to the start of the outline.</summary>
    public ChartPath Close() => Add(new(ChartPathVerb.Close, 0, 0, 0, 0, 0, 0));

    /// <summary>Draws a part of a circle, from the last point when there is one.</summary>
    /// <param name="cx">The x of the center.</param>
    /// <param name="cy">The y of the center.</param>
    /// <param name="radius">The radius.</param>
    /// <param name="from">The first angle, in radians clockwise from the top.</param>
    /// <param name="to">The last angle. One below <paramref name="from"/> goes counterclockwise.</param>
    /// <param name="move">Starts a new outline at the first angle instead of joining it with a line.</param>
    public ChartPath Arc(double cx, double cy, double radius, double from, double to, bool move = false)
    {
        (double X, double Y) At(double a) => (cx + radius * Math.Sin(a), cy - radius * Math.Cos(a));
        var start = At(from);
        _ = move ? MoveTo(start.X, start.Y) : LineTo(start.X, start.Y);
        // One cubic curve per quarter of a circle at most: the error is under a thousandth of the radius.
        var parts = Math.Max(1, (int)Math.Ceiling(Math.Abs(to - from) / (Math.PI / 2) - 1e-9));
        var step = (to - from) / parts;
        var k = 4.0 / 3 * Math.Tan(step / 4) * radius;
        for (var i = 0; i < parts; i++)
        {
            double a = from + i * step, b = a + step;
            var (x0, y0) = At(a);
            var (x3, y3) = At(b);
            CurveTo(x0 + k * Math.Cos(a), y0 + k * Math.Sin(a), x3 - k * Math.Cos(b), y3 - k * Math.Sin(b), x3, y3);
        }
        return this;
    }

    /// <summary>The path as the <c>d</c> attribute of an SVG path, with two decimals.</summary>
    public string ToSvg()
    {
        var text = new StringBuilder(_steps.Count * 14);
        foreach (var s in _steps)
        {
            switch (s.Verb)
            {
                case ChartPathVerb.Move: text.Append('M'); Pair(text, s.X, s.Y); break;
                case ChartPathVerb.Line: text.Append('L'); Pair(text, s.X, s.Y); break;
                case ChartPathVerb.Curve:
                    text.Append('C'); Pair(text, s.X1, s.Y1); text.Append(' '); Pair(text, s.X2, s.Y2); text.Append(' '); Pair(text, s.X, s.Y);
                    break;
                default: text.Append('Z'); break;
            }
        }
        return text.ToString();
    }

    /// <summary>The symbol of a series: a disc, a square, a triangle or a diamond, by its position.</summary>
    /// <param name="slot">The position of the series.</param>
    /// <param name="x">The x of the center.</param>
    /// <param name="y">The y of the center.</param>
    /// <param name="radius">The radius of the disc. The other symbols cover about as much.</param>
    public static ChartPath Symbol(int slot, double x, double y, double radius)
    {
        var path = new ChartPath();
        var r = radius;
        return (slot % 4) switch
        {
            0 => path.Arc(x, y, r, 0, 2 * Math.PI, true).Close(),
            1 => path.MoveTo(x - r * 0.9, y - r * 0.9).LineTo(x + r * 0.9, y - r * 0.9).LineTo(x + r * 0.9, y + r * 0.9).LineTo(x - r * 0.9, y + r * 0.9).Close(),
            2 => path.MoveTo(x, y - r * 1.25).LineTo(x + r * 1.2, y + r * 0.9).LineTo(x - r * 1.2, y + r * 0.9).Close(),
            _ => path.MoveTo(x, y - r * 1.3).LineTo(x + r * 1.3, y).LineTo(x, y + r * 1.3).LineTo(x - r * 1.3, y).Close(),
        };
    }

    /// <summary>A coordinate with at most two decimals, in the form SVG reads.</summary>
    public static string Number(double value)
    {
        var rounded = Math.Round(value, 2);
        return (rounded == 0 ? 0 : rounded).ToString(CultureInfo.InvariantCulture);
    }

    private static void Pair(StringBuilder text, double x, double y) => text.Append(Number(x)).Append(' ').Append(Number(y));

    private ChartPath Add(ChartPathStep step)
    {
        _steps.Add(step);
        return this;
    }
}
