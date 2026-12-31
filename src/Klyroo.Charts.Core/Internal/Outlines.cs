namespace Klyroo.Charts.Internal;

/// <summary>The outlines with round corners that several marks draw.</summary>
internal static class Outlines
{
    // How far the control points of a corner are from it, as a share of its radius: a quarter of a circle.
    private const double Corner = 0.4477;

    /// <summary>The box around a shape or a text. A cubic curve stays within its control points, so their box holds it.</summary>
    public static (double Left, double Top, double Right, double Bottom) Bounds(ChartNode node)
    {
        switch (node)
        {
            case ChartLineNode l:
                return (Math.Min(l.X1, l.X2), Math.Min(l.Y1, l.Y2), Math.Max(l.X1, l.X2), Math.Max(l.Y1, l.Y2));
            case ChartRectNode r:
                return (r.X, r.Y, r.X + r.Width, r.Y + r.Height);
            case ChartTextNode t:
                var reach = ChartText.Width(t.Text, t.Size) * 1.1;
                return (t.X - reach, t.Y - reach, t.X + reach, t.Y + reach);
            case ChartPathNode p:
                double left = double.MaxValue, top = double.MaxValue, right = double.MinValue, bottom = double.MinValue;
                void Add(double x, double y) => (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x), Math.Max(bottom, y));
                foreach (var s in p.Path.Steps)
                {
                    if (s.Verb == ChartPathVerb.Close) continue;
                    Add(s.X, s.Y);
                    if (s.Verb != ChartPathVerb.Curve) continue;
                    Add(s.X1, s.Y1);
                    Add(s.X2, s.Y2);
                }
                return (left, top, right, bottom);
            default:
                return (double.MinValue, double.MinValue, double.MaxValue, double.MaxValue);
        }
    }

    /// <summary>A bar whose two corners away from its start are round.</summary>
    public static ChartPath Bar(double x, double y, double w, double h, double r, bool across, bool backwards)
    {
        const double k = Corner;
        double right = x + w, bottom = y + h;
        var p = new ChartPath();
        return (across, backwards) switch
        {
            (false, true) => p.MoveTo(x, bottom).LineTo(x, y + r).CurveTo(x, y + r * k, x + r * k, y, x + r, y).LineTo(right - r, y).CurveTo(right - r * k, y, right, y + r * k, right, y + r).LineTo(right, bottom).Close(),
            (false, false) => p.MoveTo(x, y).LineTo(x, bottom - r).CurveTo(x, bottom - r * k, x + r * k, bottom, x + r, bottom).LineTo(right - r, bottom).CurveTo(right - r * k, bottom, right, bottom - r * k, right, bottom - r).LineTo(right, y).Close(),
            (true, false) => p.MoveTo(x, y).LineTo(right - r, y).CurveTo(right - r * k, y, right, y + r * k, right, y + r).LineTo(right, bottom - r).CurveTo(right, bottom - r * k, right - r * k, bottom, right - r, bottom).LineTo(x, bottom).Close(),
            _ => p.MoveTo(right, y).LineTo(x + r, y).CurveTo(x + r * k, y, x, y + r * k, x, y + r).LineTo(x, bottom - r).CurveTo(x, bottom - r * k, x + r * k, bottom, x + r, bottom).LineTo(right, bottom).Close(),
        };
    }

    /// <summary>A slice of a disc or of a ring with round corners. The space between two slices has the same width from the center to the edge.</summary>
    public static ChartPath Slice(double cx, double cy, double inner, double outer, double from, double to, double gap, double radius)
    {
        var path = new ChartPath();
        var half = gap / 2;
        double Inset(double r) => Math.Asin(Math.Min(1, half / r));
        double a0 = from + Inset(outer), a1 = to - Inset(outer);
        var length = (a1 - a0) * outer;
        if (length < 1)
        {
            // Too thin for a space: a sliver keeps the value in sight.
            path.Arc(cx, cy, outer, from, to, true);
            return (inner > 0 ? path.Arc(cx, cy, inner, to, from) : path.LineTo(cx, cy)).Close();
        }
        (double X, double Y) At(double r, double a) => (cx + r * Math.Sin(a), cy - r * Math.Cos(a));
        (double X, double Y) First(double r) => At(r, from + Inset(r));
        (double X, double Y) Last(double r) => At(r, to - Inset(r));
        void Round((double X, double Y) start, (double X, double Y) corner, (double X, double Y) end) =>
            path.CurveTo(start.X + (corner.X - start.X) * (1 - Corner), start.Y + (corner.Y - start.Y) * (1 - Corner), end.X + (corner.X - end.X) * (1 - Corner), end.Y + (corner.Y - end.Y) * (1 - Corner), end.X, end.Y);

        var c = Math.Min(radius, Math.Min((outer - inner) / 3, length / 2.5));
        var s = First(outer - c);
        path.MoveTo(s.X, s.Y);
        Round(s, At(outer, a0), At(outer, a0 + c / outer));
        path.Arc(cx, cy, outer, a0 + c / outer, a1 - c / outer);
        Round(At(outer, a1 - c / outer), At(outer, a1), Last(outer - c));

        double b0 = inner > 0 ? from + Inset(inner) : 0, b1 = inner > 0 ? to - Inset(inner) : 0;
        if ((b1 - b0) * inner < 1)
        {
            // The two sides meet before the center.
            var apex = At(Math.Max(inner, Math.Min(half / Math.Max(1e-6, Math.Sin((to - from) / 2)), Math.Min(outer / 2, inner > 0 ? outer : 3 * gap))), (from + to) / 2);
            return path.LineTo(apex.X, apex.Y).Close();
        }
        var d = Math.Min(c, (b1 - b0) * inner / 2.5);
        var e = Last(inner + d);
        path.LineTo(e.X, e.Y);
        Round(e, At(inner, b1), At(inner, b1 - d / inner));
        path.Arc(cx, cy, inner, b1 - d / inner, b0 + d / inner);
        Round(At(inner, b0 + d / inner), At(inner, b0), First(inner + d));
        return path.Close();
    }
}
