using System.Globalization;
using Klyroo.Charts.Internal;
using Xunit;

namespace Klyroo.Charts.Tests;

public class ViewportTests
{
    private static readonly ChartRenderOptions En = new() { Culture = CultureInfo.GetCultureInfo("en-US") };
    private static readonly DateTime Start = new(2026, 1, 1);
    private static readonly (DateTime Day, double Value)[] Days = [.. Enumerable.Range(0, 101).Select(i => (Start.AddDays(i), (double)i))];
    private static readonly ChartDefinition Line = new() { Marks = [Mark.LineY(Days, d => d.Day, d => d.Value)], Zoom = ChartAxes.X, Brush = ChartAxes.XY };
    private static readonly string[] Letters = ["a", "b", "c", "d", "e", "f", "g", "h"];
    private static readonly ChartDefinition Bars = new() { Marks = [Mark.BarY(Letters, l => l, l => l[0] - 'a' + 1)], Zoom = ChartAxes.XY, Brush = ChartAxes.X };

    private static ChartScene Draw(ChartDefinition chart, ChartViewport? view = null, ChartBrush? brush = null) => chart.Render(600, 300, En with { Viewport = view, Brush = brush });
    private static List<string> Labels(ChartScene scene, bool x) =>
        scene.Layers.Where(l => l.Kind == ChartLayerKind.Axis).SelectMany(l => l.Nodes).OfType<ChartTextNode>().Where(t => x ? t.Y > scene.PlotBottom : t.X < scene.PlotLeft).Select(t => t.Text).ToList();

    [Theory]
    [InlineData(ChartScale.Linear, -20, 80)]
    [InlineData(ChartScale.Log, 1, 5000)]
    [InlineData(ChartScale.Sqrt, -50, 400)]
    [InlineData(ChartScale.Symlog, -1000, 1000)]
    public void A_place_gives_back_its_value_on_every_scale_of_numbers(ChartScale scale, double low, double high)
    {
        foreach (var reverse in new[] { false, true })
        {
            var chart = new ChartDefinition { Marks = [Mark.Dot([low, high], v => v, v => v)], X = new() { Scale = scale, Reverse = reverse }, Y = new() { Scale = scale, Reverse = reverse } };
            foreach (var view in new[] { null, Draw(chart with { Zoom = ChartAxes.XY }).Zoom(3) })
            {
                var scene = Draw(chart, view);
                for (var part = 0.05; part < 1; part += 0.1)
                {
                    var x = scene.PlotLeft + part * (scene.PlotRight - scene.PlotLeft);
                    var y = scene.PlotTop + part * (scene.PlotBottom - scene.PlotTop);
                    Assert.Equal(x, scene.Plots[0].X.At(scene.InvertX(x))!.Value, 0.6);
                    Assert.Equal(y, scene.Plots[0].Y.At(scene.InvertY(y))!.Value, 0.6);
                }
                Assert.True(scene.InvertX(scene.PlotLeft - 5).IsNone);
            }
        }
    }

    [Fact]
    public void A_place_gives_a_date_or_the_category_of_its_band()
    {
        var line = Draw(Line);
        Assert.Equal(Start, line.InvertX(line.PlotLeft).Time);
        Assert.Equal(Start.AddDays(100), line.InvertX(line.PlotRight).Time);
        // No more precise than a pixel, which is some hours here.
        var middle = line.InvertX((line.PlotLeft + line.PlotRight) / 2 + 1.3).Time;
        Assert.Equal(0, middle.Minute);
        Assert.InRange(middle, Start.AddDays(50), Start.AddDays(50.5));
        var bars = Draw(Bars);
        var c = bars.Points.Single(p => p.Title == "c");
        Assert.Equal("c", bars.InvertX(c.X + 20).ToString());
        Assert.Equal("a", bars.InvertX(bars.PlotLeft).ToString());
        Assert.Equal("h", bars.InvertX(bars.PlotRight).ToString());
        Assert.Equal(4, bars.InvertY(bars.Points.Single(p => p.Title == "d").Y).Number, 1);
        Assert.True(new ChartDefinition { Marks = [Mark.Pie(Letters, l => l, _ => 1)] }.Render(300, 300).InvertX(100).IsNone);
    }

    [Fact]
    public void The_second_axis_has_its_own_values()
    {
        var scene = new ChartDefinition
        {
            Marks = [Mark.LineY(Days, d => d.Day, d => d.Value), Mark.LineY(Days, d => d.Day, d => d.Value * 10) with { Axis = ChartYAxis.Secondary }],
            Zoom = ChartAxes.Y,
            Brush = ChartAxes.Y,
        }.Render(600, 300, En);
        var y = (scene.PlotTop + scene.PlotBottom) / 2;
        Assert.Equal((50, 500), (Math.Round(scene.InvertY(y).Number), Math.Round(scene.InvertY(y, ChartYAxis.Secondary).Number)));
        // One zoom for both.
        var view = scene.Zoom(2)!;
        Assert.Null(view.X);
        Assert.Equal((25, 75, 250, 750), (view.Y!.From.Number, view.Y.To.Number, view.Y2!.From.Number, view.Y2.To.Number));
        var brush = scene.Select(100, y, 300, scene.PlotTop)!;
        Assert.Equal((100, 1000), (brush.Y!.To.Number, brush.Y2!.To.Number));
    }

    [Fact]
    public void A_viewport_shows_a_part_of_the_axis_and_keeps_the_data()
    {
        var whole = Draw(Line);
        var view = new ChartViewport { X = new(Start.AddDays(40), Start.AddDays(50)) };
        var scene = Draw(Line, view);
        Assert.Equal(view, scene.Viewport);
        Assert.Equal(scene.PlotLeft, scene.Points[40].X, 6);
        Assert.Equal(scene.PlotRight, scene.Points[50].X, 6);
        // The keyboard and the pointer reach what shows; the words and the table hold everything.
        Assert.Equal(11, scene.Groups.Count);
        Assert.Equal("2/10/2026", scene.Groups[0].Title);
        Assert.Equal(40, scene.Groups[0].Points[0].Index);
        Assert.Equal((whole.Description, whole.Table.Rows.Count), (scene.Description, scene.Table.Rows.Count));
        // Cut at the sides, where the whole chart is not.
        Assert.False(whole.Layers.Single(l => l.Kind == ChartLayerKind.Mark).Clip);
        Assert.True(scene.Layers.Single(l => l.Kind == ChartLayerKind.Mark).Clip);
        Assert.Contains("Feb 12", Labels(scene, true));
        Assert.DoesNotContain("Mar", string.Join(" ", Labels(scene, true)));
        Assert.Null(whole.Viewport);
    }

    [Fact]
    public void A_zoom_inside_a_day_still_says_the_day()
    {
        var scene = Draw(Line, new() { X = new(Start.AddHours(6), Start.AddHours(20)) });
        Assert.StartsWith("Jan 1 ", Labels(scene, true)[0]);
        Assert.DoesNotContain("Jan", Labels(scene, true)[1]);
    }

    [Fact]
    public void A_scale_of_categories_shows_whole_ones()
    {
        var scene = Draw(Bars, new() { X = new("c", "e") });
        Assert.Equal(["c", "d", "e"], Labels(scene, true));
        Assert.Equal(["c", "d", "e"], scene.Groups.Select(g => g.Title));
        Assert.Equal(["c", "d", "e"], scene.Viewport!.X!.Values.Select(v => v.ToString()));
        // The bars get wider, and those far from the plot are not drawn.
        var bars = scene.Layers.Single(l => l.Kind == ChartLayerKind.Mark).Nodes;
        Assert.InRange(bars.Count, 3, 7);
        Assert.Equal(scene.PlotLeft + (scene.PlotRight - scene.PlotLeft) / 6, scene.Points[2].X, 6);
    }

    [Fact]
    public void A_range_that_is_not_on_the_axis_shows_all_of_it()
    {
        Assert.Null(Draw(Line, new() { X = new(Start.AddYears(5), Start.AddYears(6)) }).Viewport);
        Assert.Null(Draw(Line, new() { X = new("text", "text") }).Viewport);
        Assert.Null(Draw(Bars, new() { X = new("x", "y") }).Viewport);
        // One end is enough, and one past the axis stops at it.
        Assert.Equal("c", Draw(Bars, new() { X = new("gone", "c") }).Viewport!.X!.To.ToString());
        Assert.Equal(Start.AddDays(100), Draw(Line, new() { X = new(Start.AddDays(90), Start.AddDays(900)) }).Viewport!.X!.To.Time);
    }

    [Fact]
    public void Zooming_keeps_the_place_under_the_pointer()
    {
        var scene = Draw(Line);
        var x = scene.PlotLeft + (scene.PlotRight - scene.PlotLeft) * 0.25;
        var next = Draw(Line, scene.Zoom(4, x));
        Assert.Equal(scene.InvertX(x).Time, next.InvertX(x).Time, TimeSpan.FromHours(8));
        Assert.Equal(25, (next.Viewport!.X!.To.Time - next.Viewport.X.From.Time).TotalDays, 0.5);
        // Only in the direction asked for, and back to everything.
        Assert.Null(next.Viewport.Y);
        Assert.Null(next.Zoom(0.1));
        Assert.Null(Draw(Line with { Zoom = ChartAxes.None }).Zoom(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Zoom(0));
    }

    [Fact]
    public void Moving_stops_at_the_ends()
    {
        var scene = Draw(Line, new() { X = new(Start.AddDays(40), Start.AddDays(60)) });
        Assert.Equal(new(Start.AddDays(50), Start.AddDays(70)), scene.Pan(0.5)!.X);
        Assert.Equal(new(Start, Start.AddDays(20)), scene.Pan(-9)!.X);
        Assert.Equal(new(Start.AddDays(80), Start.AddDays(100)), scene.Pan(9)!.X);
        // A screen of the y axis runs down.
        var bars = Draw(Bars with { Zoom = ChartAxes.Y }, new() { Y = new(4, 6) });
        Assert.Equal((2, 4), (bars.Pan(0, 1)!.Y!.From.Number, bars.Pan(0, 1)!.Y!.To.Number));
    }

    [Fact]
    public void Every_zoom_step_of_categories_goes_somewhere()
    {
        var scene = Draw(Bars with { Zoom = ChartAxes.X });
        var counts = new List<int>();
        for (var i = 0; i < 6; i++)
        {
            scene = Draw(Bars with { Zoom = ChartAxes.X }, scene.Zoom(1.5));
            counts.Add(scene.Groups.Count);
        }
        Assert.Equal([5, 3, 2, 1, 1, 1], counts);
        for (var i = 0; i < 6; i++) scene = Draw(Bars with { Zoom = ChartAxes.X }, scene.Zoom(1 / 1.5));
        Assert.Null(scene.Viewport);
    }

    [Fact]
    public void A_zoom_goes_no_further_than_the_drawing_can_show()
    {
        var scene = Draw(Line);
        for (var i = 0; i < 40; i++) scene = Draw(Line, scene.Zoom(3));
        Assert.InRange((scene.Viewport!.X!.To.Time - scene.Viewport.X.From.Time).TotalDays, 0.04, 0.07);
        Assert.All(scene.Layers.SelectMany(l => l.Nodes).OfType<ChartPathNode>().SelectMany(n => n.Path.Steps), s => Assert.True(double.IsFinite(s.X)));
    }

    [Fact]
    public void A_selection_gives_the_values_between_two_places()
    {
        var scene = Draw(Line);
        double At(int day) => scene.Points[day].X;
        var brush = scene.Select(At(30) + 1, scene.PlotTop - 50, At(10) - 1, scene.Points[20].Y)!;
        Assert.Equal(Enumerable.Range(10, 21), Days.Where(d => brush.X!.Contains(d.Day)).Select(d => (int)d.Value));
        Assert.Equal((20, 100), (brush.Y!.From.Number, brush.Y.To.Number));
        Assert.True(brush.Facet.IsNone);
        Assert.Null(Draw(Line with { Brush = ChartAxes.None }).Select(0, 0, 100, 100));
        // Whole bands, with the names in it.
        var bars = Draw(Bars);
        var letters = bars.Select(bars.Points[1].X, 0, bars.Points[3].X, 0)!;
        Assert.Equal(["b", "c", "d"], letters.X!.Values.Select(v => v.ToString()));
        Assert.True(letters.X.Contains("c") && !letters.X.Contains("e"));
        Assert.Null(letters.Y);
    }

    [Fact]
    public void A_selection_is_drawn_where_its_values_are()
    {
        var plain = Draw(Bars);
        var scene = Draw(Bars, brush: new() { X = new("b", "c") });
        var rect = Assert.IsType<ChartRectNode>(Assert.Single(scene.Layers.Single(l => l.Kind == ChartLayerKind.Brush).Nodes));
        var band = (plain.PlotRight - plain.PlotLeft) / 8;
        Assert.Equal((plain.PlotLeft + band, 2 * band, plain.PlotTop), (rect.X, rect.Width, rect.Y), (a, b) => Math.Abs(a.Item1 - b.Item1) + Math.Abs(a.Item2 - b.Item2) + Math.Abs(a.Item3 - b.Item3) < 1e-6);
        // Cut by a zoom, and gone when none of it shows.
        Assert.Equal(band * 8 / 2, ((ChartRectNode)Draw(Bars, new() { X = new("c", "d") }, new() { X = new("b", "c") }).Layers.Single(l => l.Kind == ChartLayerKind.Brush).Nodes[0]).Width, 6);
        Assert.DoesNotContain(Draw(Bars, new() { X = new("g", "h") }, new() { X = new("b", "c") }).Layers, l => l.Kind == ChartLayerKind.Brush);
    }

    [Fact]
    public void Panels_zoom_together_and_a_selection_stays_in_one()
    {
        var rows = Letters.SelectMany(l => new[] { (l, "p", 1.0), (l, "q", 2.0) }).ToArray();
        var chart = new ChartDefinition { Marks = [Mark.BarY(rows, r => r.Item1, r => r.Item3) with { FacetBy = r => r.Item2 }], Facet = new() { Columns = 2 }, Zoom = ChartAxes.XY, Brush = ChartAxes.X };
        var scene = Draw(chart, new() { X = new("b", "c") });
        Assert.Equal(4, scene.Groups.Count);
        var target = scene.Points.Single(p => p.Panel == 1 && p.Title == "b");
        var brush = scene.Select(target.X, 100, scene.Panels[0].Left, 100)!;
        Assert.Equal("q", brush.Facet.ToString());
        Assert.Equal("Selected q, b.", (Draw(chart, null, brush)).BrushText);
        Assert.Equal(1, Draw(chart, null, brush).Layers.Single(l => l.Kind == ChartLayerKind.Brush).Panel);
        // An axis of its own in each panel has nothing to share.
        var free = Draw(chart with { Facet = new() { Columns = 2, SharedX = false } }, new() { X = new("b", "c") });
        Assert.Equal(ChartAxes.Y, free.Zoomable);
        Assert.Null(free.Viewport);
        Assert.Equal(ChartAxes.X, free.Brushable);
    }

    [Fact]
    public void A_direction_without_an_axis_does_nothing()
    {
        var pie = new ChartDefinition { Marks = [Mark.Pie(Letters, l => l, _ => 1)], Zoom = ChartAxes.XY, Brush = ChartAxes.XY }.Render(300, 300, En);
        Assert.Equal((ChartAxes.None, ChartAxes.None), (pie.Zoomable, pie.Brushable));
        Assert.Null(pie.Zoom(2));
    }

    [Fact]
    public void A_value_out_of_a_vertical_zoom_keeps_its_line_in_the_tooltip_without_a_marker()
    {
        var chart = new ChartDefinition { Marks = [Mark.LineY(Days, d => d.Day, d => d.Value) with { Label = "up" }, Mark.LineY(Days, d => d.Day, _ => 10) with { Label = "flat" }], Zoom = ChartAxes.Y };
        var scene = Draw(chart, new() { Y = new(40, 60) });
        var group = scene.Groups[50];
        Assert.Equal(["up", "flat"], group.Rows.Select(r => r.Label));
        Assert.Equal([true, false], group.Points.Select(p => p.Marker));
        Assert.All(group.Points, p => Assert.InRange(p.Y, scene.PlotTop, scene.PlotBottom));
    }

    [Fact]
    public void The_words_say_what_shows()
    {
        Assert.Equal("Showing the whole chart.", Draw(Line).ViewText);
        Assert.Equal("Showing 1/11/2026 to 1/21/2026.", Draw(Line, new() { X = new(Start.AddDays(10), Start.AddDays(20)) }).ViewText);
        Assert.Equal("Selection cleared.", Draw(Line).BrushText);
        Assert.Equal("Selected 1/11/2026 to 1/21/2026, 5 to 9.", Draw(Line, null, new() { X = new(Start.AddDays(10), Start.AddDays(20)), Y = new(5, 9) }).BrushText);
    }

    [Fact]
    public void Ranges_with_the_same_ends_are_equal()
    {
        var scene = Draw(Bars, new() { X = new("b", "d") });
        Assert.Equal(new ChartViewport { X = new("b", "d") }, scene.Viewport);
        Assert.True(new ChartRange(5, 1).Contains(3));
        Assert.False(new ChartRange(5, 1).Contains("3"));
        Assert.False(new ChartRange(5, 1).Contains(default));
    }
}
