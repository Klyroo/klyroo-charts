using System.Numerics;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Text;
using IImage = Microsoft.Maui.Graphics.IImage;

namespace Klyroo.Charts.Maui.Tests;

/// <summary>A canvas that counts what is drawn, and refuses coordinates that are not numbers.</summary>
internal sealed class RecordingCanvas : ICanvas
{
    public int Shapes { get; private set; }
    public int Texts { get; private set; }
    public List<string> Written { get; } = [];
    public List<RectF> Clips { get; } = [];
    public int Depth { get; private set; }

    public float DisplayScale { get; set; } = 1;
    public float StrokeSize { set => Check(value); }
    public float MiterLimit { set { } }
    public Color StrokeColor { set => Assert.NotNull(value); }
    public LineCap StrokeLineCap { set { } }
    public LineJoin StrokeLineJoin { set { } }
    public float[]? StrokeDashPattern { set { } }
    public float StrokeDashOffset { set { } }
    public Color FillColor { set => Assert.NotNull(value); }
    public Color FontColor { set => Assert.NotNull(value); }
    public IFont Font { set { } }
    public float FontSize { set => Assert.True(value > 0); }
    public float Alpha { set { } }
    public bool Antialias { set { } }
    public BlendMode BlendMode { set { } }

    public void DrawPath(PathF path) => Shape(path);
    public void FillPath(PathF path, WindingMode windingMode) => Shape(path);
    public void ClipPath(PathF path, WindingMode windingMode = WindingMode.NonZero) { }
    public void SubtractFromClip(float x, float y, float width, float height) { }
    public void ClipRectangle(float x, float y, float width, float height) 
    {
        Check(x, y, width, height);
        Clips.Add(new(x, y, width, height));
    }
    public void DrawLine(float x1, float y1, float x2, float y2) => Shape(x1, y1, x2, y2);
    public void DrawArc(float x, float y, float width, float height, float startAngle, float endAngle, bool clockwise, bool closed) => Shape(x, y, width, height);
    public void FillArc(float x, float y, float width, float height, float startAngle, float endAngle, bool clockwise) => Shape(x, y, width, height);
    public void DrawRectangle(float x, float y, float width, float height) => Shape(x, y, width, height);
    public void FillRectangle(float x, float y, float width, float height) => Shape(x, y, width, height);
    public void DrawRoundedRectangle(float x, float y, float width, float height, float cornerRadius) => Shape(x, y, width, height);
    public void FillRoundedRectangle(float x, float y, float width, float height, float cornerRadius) => Shape(x, y, width, height);
    public void DrawEllipse(float x, float y, float width, float height) => Shape(x, y, width, height);
    public void FillEllipse(float x, float y, float width, float height) => Shape(x, y, width, height);
    public void DrawString(string value, float x, float y, HorizontalAlignment horizontalAlignment) => Texts++;
    public void DrawString(string value, float x, float y, float width, float height, HorizontalAlignment horizontalAlignment, VerticalAlignment verticalAlignment, TextFlow textFlow = TextFlow.ClipBounds, float lineSpacingAdjustment = 0)
    {
        Check(x, y, width, height);
        Written.Add(value);
        Texts++;
    }
    public void DrawText(IAttributedText value, float x, float y, float width, float height) => Texts++;
    public void Rotate(float degrees, float x, float y) => Check(degrees, x, y);
    public void Rotate(float degrees) { }
    public void Scale(float sx, float sy) { }
    public void Translate(float tx, float ty) { }
    public void ConcatenateTransform(Matrix3x2 transform) { }
    public void SaveState() => Depth++;
    public bool RestoreState() => --Depth >= 0;
    public void ResetState() { }
    public void SetShadow(SizeF offset, float blur, Color color) { }
    public void SetFillPaint(Paint paint, RectF rectangle) { }
    public void DrawImage(IImage image, float x, float y, float width, float height) { }
    public SizeF GetStringSize(string value, IFont font, float fontSize) => new(value.Length * fontSize, fontSize);
    public SizeF GetStringSize(string value, IFont font, float fontSize, HorizontalAlignment horizontalAlignment, VerticalAlignment verticalAlignment) => new(value.Length * fontSize, fontSize);

    private void Shape(PathF path)
    {
        foreach (var point in path.Points) Check(point.X, point.Y);
        Shapes++;
    }

    private void Shape(params ReadOnlySpan<float> numbers)
    {
        Check(numbers);
        Shapes++;
    }

    private static void Check(params ReadOnlySpan<float> numbers)
    {
        foreach (var n in numbers) Assert.True(float.IsFinite(n));
    }
}
