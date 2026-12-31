using GraphicsFont = Microsoft.Maui.Graphics.Font;

namespace Klyroo.Charts.Maui;

/// <summary>Draws the shapes of a scene on a native canvas.</summary>
internal static class PlotPainter
{
    /// <summary>Draws a scene. With a group in focus, the shapes of the other values fade.</summary>
    public static void Draw(ICanvas canvas, ChartScene scene, ChartFocusGroup? focus = null, bool selection = true)
    {
        // The values of a line or a surface have markers instead.
        var bright = focus is null || (scene.Focus is ChartFocus.X or ChartFocus.Y && focus.Points.Any(p => p.Marker)) ? null : focus.Points.Select(p => p.Index).ToHashSet();
        foreach (var layer in scene.Layers)
        {
            if (layer.Kind == ChartLayerKind.Brush && !selection) continue;
            canvas.SaveState();
            if (layer.Clip)
            {
                var (x, y, width, height) = ChartSvg.Cut(scene.Panels[layer.Panel]);
                canvas.ClipRectangle((float)x, (float)y, (float)width, (float)height);
            }
            foreach (var node in layer.Nodes)
            {
                if (bright is not null) canvas.Alpha = node.Point < 0 || bright.Contains(node.Point) ? 1 : 0.5f;
                Draw(canvas, node);
            }
            if (bright is not null) canvas.Alpha = 1;
            canvas.RestoreState();
        }
    }

    public static void Draw(ICanvas canvas, ChartNode node)
    {
        switch (node)
        {
            case ChartTextNode text:
                Text(canvas, text);
                break;
            case ChartLineNode line:
                if (Pen(canvas, line.Style)) canvas.DrawLine((float)line.X1, (float)line.Y1, (float)line.X2, (float)line.Y2);
                break;
            case ChartRectNode rect:
                var box = new PathF();
                box.AppendRoundedRectangle((float)rect.X, (float)rect.Y, (float)rect.Width, (float)rect.Height, (float)Math.Min(rect.Radius, Math.Min(rect.Width, rect.Height) / 2));
                Shape(canvas, box, new((float)rect.X, (float)rect.Y, (float)rect.Width, (float)rect.Height), rect.Style);
                break;
            case ChartPathNode path:
                Shape(canvas, PathOf(path.Path), BoundsOf(path.Path), path.Style);
                break;
        }
    }

    public static PathF PathOf(ChartPath path)
    {
        var result = new PathF();
        foreach (var s in path.Steps)
        {
            switch (s.Verb)
            {
                case ChartPathVerb.Move: result.MoveTo((float)s.X, (float)s.Y); break;
                case ChartPathVerb.Line: result.LineTo((float)s.X, (float)s.Y); break;
                case ChartPathVerb.Curve: result.CurveTo((float)s.X1, (float)s.Y1, (float)s.X2, (float)s.Y2, (float)s.X, (float)s.Y); break;
                default: result.Close(); break;
            }
        }
        return result;
    }

    // A cubic curve stays within its control points, so their box holds the path.
    internal static RectF BoundsOf(ChartPath path)
    {
        double left = double.MaxValue, top = double.MaxValue, right = double.MinValue, bottom = double.MinValue;
        void Add(double x, double y) => (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x), Math.Max(bottom, y));
        foreach (var s in path.Steps)
        {
            if (s.Verb == ChartPathVerb.Close) continue;
            Add(s.X, s.Y);
            if (s.Verb != ChartPathVerb.Curve) continue;
            Add(s.X1, s.Y1);
            Add(s.X2, s.Y2);
        }
        return right < left ? RectF.Zero : new((float)left, (float)top, (float)(right - left), (float)(bottom - top));
    }

    private static void Shape(ICanvas canvas, PathF path, RectF bounds, ChartStyle style)
    {
        if (style.Fill is { } fill)
        {
            var color = PlotColors.Resolve(fill).Resolve();
            canvas.FillColor = style.Texture > 0 ? color.WithAlpha(0.2f) : style.FillOpacity < 1 ? color.WithAlpha((float)style.FillOpacity) : color;
            if (style is { Gradient: { } gradient, Texture: 0 })
            {
                canvas.SetFillPaint(new LinearGradientPaint
                {
                    StartColor = color.WithAlpha((float)style.FillOpacity),
                    EndColor = PlotColors.Resolve(gradient.To).Resolve().WithAlpha((float)gradient.Opacity),
                    StartPoint = new(0, 0),
                    EndPoint = gradient.Across ? new(1, 0) : new(0, 1),
                }, bounds);
            }
            canvas.FillPath(path);
            if (style.Texture > 0) Texture(canvas, path, bounds, color, style.Texture);
        }
        if (Pen(canvas, style)) canvas.DrawPath(path);
    }

    // The same tiles of 8 as the SVG patterns, placed from the origin of the drawing so that neighbors line up.
    private static void Texture(ICanvas canvas, PathF path, RectF bounds, Color color, int texture)
    {
        canvas.SaveState();
        canvas.ClipPath(path);
        canvas.StrokeColor = color;
        canvas.FillColor = color;
        canvas.StrokeSize = 1.5f;
        canvas.StrokeDashPattern = null;
        float left = MathF.Floor(bounds.Left / 8) * 8, top = MathF.Floor(bounds.Top / 8) * 8;
        if (texture == 2)
        {
            for (var x = left; x < bounds.Right; x += 8)
            {
                for (var y = top; y < bounds.Bottom; y += 8) canvas.FillCircle(x + 4, y + 4, 1.3f);
            }
        }
        else
        {
            var height = MathF.Ceiling((bounds.Bottom - top) / 8) * 8;
            for (var x = left - height; x < bounds.Right; x += 8)
            {
                if (texture == 1) canvas.DrawLine(x, top + height, x + height, top);
                else canvas.DrawLine(x, top, x + height, top + height);
            }
        }
        canvas.RestoreState();
    }

    private static bool Pen(ICanvas canvas, ChartStyle style)
    {
        if (style.Stroke is not { } stroke) return false;
        var color = PlotColors.Resolve(stroke).Resolve();
        canvas.StrokeColor = style.StrokeOpacity < 1 ? color.WithAlpha((float)style.StrokeOpacity) : color;
        canvas.StrokeSize = (float)style.StrokeWidth;
        canvas.StrokeLineCap = LineCap.Butt;
        canvas.StrokeLineJoin = LineJoin.Round;
        // The canvas counts dashes in widths of the stroke; a scene counts them in pixels.
        canvas.StrokeDashPattern = style.Dash is { Count: > 0 } dash ? [.. dash.Select(d => d / (float)style.StrokeWidth)] : null;
        return true;
    }

    private static void Text(ICanvas canvas, ChartTextNode text)
    {
        canvas.SaveState();
        if (text.Rotation != 0) canvas.Rotate((float)text.Rotation, (float)text.X, (float)text.Y);
        canvas.FontSize = (float)text.Size;
        canvas.Font = text.Strong ? GraphicsFont.DefaultBold : GraphicsFont.Default;
        var inked = ChartSvg.Inked(text);
        if (text.Over is not null && !inked)
        {
            // An edge in the color of the page keeps a text readable over lines and textures.
            canvas.FontColor = KlyMauiTheme.Background.Resolve();
            foreach (var (dx, dy) in (ReadOnlySpan<(float, float)>)[(-1, -1), (1, -1), (-1, 1), (1, 1), (0, -1.4f), (0, 1.4f), (-1.4f, 0), (1.4f, 0)]) Write(dx, dy);
        }
        canvas.FontColor = inked ? PlotColors.Ink(PlotColors.Resolve(text.Over!.Value).Resolve()) : PlotColors.ResolveText(text.Color).Resolve();
        Write(0, 0);
        canvas.RestoreState();

        void Write(float dx, float dy)
        {
            // Wide enough for any text: a box that is too narrow would wrap it.
            const float Room = 2000;
            var (left, align) = text.Anchor switch
            {
                ChartAnchor.Start => (0f, HorizontalAlignment.Left),
                ChartAnchor.End => (-Room, HorizontalAlignment.Right),
                _ => (-Room / 2, HorizontalAlignment.Center),
            };
            var height = (float)text.Size * 1.6f;
            canvas.DrawString(text.Text, (float)text.X + left + dx, (float)text.Y - height / 2 + dy, Room, height, align, VerticalAlignment.Center);
        }
    }
}
