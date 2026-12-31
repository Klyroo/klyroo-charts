using System.Text;
using System.Text.Json;

namespace Klyroo.Charts.Internal;

/// <summary>What the browser needs to answer the pointer and the arrow keys by itself: the groups of a scene with their texts and places, as compact JSON for one attribute.</summary>
internal static class PlotPayload
{
    // Kept in step with wwwroot/Klyroo.Charts.lib.module.js.
    public static string? Write(ChartScene scene)
    {
        if (scene.Groups.Count == 0) return null;
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            json.WriteString("f", scene.Focus switch { ChartFocus.X => "x", ChartFocus.Y => "y", _ => "n" });
            json.WriteStartArray("b");
            foreach (var side in (ReadOnlySpan<double>)[scene.PlotLeft, scene.PlotTop, scene.PlotRight, scene.PlotBottom]) Number(json, side);
            json.WriteEndArray();
            // The panels, when there are several. Each group then says which one it is in.
            var cut = scene.Panels.Count > 1;
            if (cut)
            {
                json.WriteStartArray("q");
                foreach (var panel in scene.Panels)
                {
                    json.WriteStartArray();
                    foreach (var side in (ReadOnlySpan<double>)[panel.Left, panel.Top, panel.Right, panel.Bottom]) Number(json, side);
                    json.WriteEndArray();
                }
                json.WriteEndArray();
            }
            json.WriteStartArray("g");
            foreach (var group in scene.Groups)
            {
                json.WriteStartObject();
                json.WriteString("t", group.Title);
                if (cut) json.WriteNumber("q", group.Panel);
                Number(json, "x", group.X);
                Number(json, "y", group.Y);
                json.WriteStartArray("r");
                foreach (var row in group.Rows)
                {
                    json.WriteStartArray();
                    json.WriteStringValue(row.Label);
                    json.WriteStringValue(row.Value);
                    if (row.Color is { } color) Color(json, color);
                    json.WriteEndArray();
                }
                json.WriteEndArray();
                json.WriteStartArray("p");
                foreach (var point in group.Points)
                {
                    json.WriteStartObject();
                    json.WriteNumber("i", point.Index);
                    Number(json, "x", point.X);
                    Number(json, "y", point.Y);
                    if (point.Marker)
                    {
                        json.WritePropertyName("c");
                        Color(json, point.Color);
                    }
                    if (point.Hit is { } hit)
                    {
                        // Four numbers are a rectangle, six are a slice.
                        json.WriteStartArray("h");
                        Number(json, hit.A);
                        Number(json, hit.B);
                        json.WriteNumberValue(Math.Round(hit.C, hit.Sector ? 4 : 1));
                        json.WriteNumberValue(Math.Round(hit.D, hit.Sector ? 4 : 1));
                        if (hit.Sector)
                        {
                            Number(json, hit.Inner);
                            Number(json, hit.Outer);
                        }
                        json.WriteEndArray();
                    }
                    json.WriteEndObject();
                }
                json.WriteEndArray();
                json.WriteEndObject();
            }
            json.WriteEndArray();
            json.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length);
    }

    private static void Color(Utf8JsonWriter json, ChartColor color) => json.WriteStringValue(color.IsHexValue ? color.Value : PlotPaint.Token(color) ?? "neutral");

    private static void Number(Utf8JsonWriter json, double value) => json.WriteNumberValue(Math.Round(value, 1));

    private static void Number(Utf8JsonWriter json, string name, double value) => json.WriteNumber(name, Math.Round(value, 1));
}
