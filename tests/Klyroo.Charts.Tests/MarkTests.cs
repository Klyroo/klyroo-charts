using System.Globalization;
using Xunit;

namespace Klyroo.Charts.Tests;

public class MarkTests
{
    private static readonly ChartRenderOptions En = new() { Culture = CultureInfo.GetCultureInfo("en-US") };
    private sealed record Sale(string Month, string Region, double Amount);

    private static readonly Sale[] Sales =
    [
        new("Jan", "Europe", 30), new("Jan", "Asia", 10), new("Feb", "Europe", 20), new("Feb", "Asia", 40),
    ];

    // The place of each bar: its left side, its top, its width and its height. A stacked bar is drawn a little shorter, for the gap between it and the next one.
    private static List<(double X, double Y, double Width, double Height)> Bars(ChartDefinition chart) =>
        chart.Render(600, 300, En).Points.Select(p => (p.Hit!.Value.A, p.Hit!.Value.B, p.Hit!.Value.C, p.Hit!.Value.D)).ToList();

    [Fact]
    public void Bars_of_several_series_stack_by_default_and_group_on_demand()
    {
        var bars = Mark.BarY(Sales, s => s.Month, s => s.Amount) with { ColorBy = s => s.Region };
        var stacked = Bars(new() { Marks = [bars] });
        Assert.Equal(2, stacked.Select(b => Math.Round(b.X)).Distinct().Count());
        // Same scale: 30 is three times as tall as 10.
        Assert.Equal(3, stacked[0].Height / stacked.Min(b => b.Height), 1);
        Assert.Equal(4, Bars(new() { Marks = [bars with { Arrange = ChartArrange.Group }] }).Select(b => Math.Round(b.X)).Distinct().Count());
    }

    [Fact]
    public void Normalized_bars_all_reach_the_top()
    {
        var chart = new ChartDefinition { Marks = [Mark.BarY(Sales, s => s.Month, s => s.Amount) with { ColorBy = s => s.Region, Arrange = ChartArrange.Normalize }] };
        var heights = Bars(chart).GroupBy(b => Math.Round(b.X)).Select(g => g.Sum(b => b.Height)).ToList();
        Assert.Equal(heights[0], heights[1], 0);
        Assert.Equal("30 (75%)", chart.Render(600, 300, En).Points[0].Value);
    }

    [Fact]
    public void Negative_bars_go_down_from_zero()
    {
        var points = new ChartDefinition { Marks = [Mark.BarY(new[] { ("a", 10.0), ("b", -10.0) }, r => r.Item1, r => r.Item2)] }.Render(600, 300, En).Points;
        // Hit: the left side, the top, the width and the height of the bar.
        Assert.Equal(points[0].Hit!.Value.B + points[0].Hit!.Value.D, points[1].Hit!.Value.B, 6);
        Assert.Equal(points[0].Hit!.Value.D, points[1].Hit!.Value.D, 6);
    }

    [Fact]
    public void A_missing_value_breaks_the_line_and_has_no_point()
    {
        var rows = new double?[] { 1, 2, null, 4, double.NaN, 6 }.Select((v, i) => (i, v)).ToList();
        var scene = new ChartDefinition { Marks = [Mark.LineY(rows, r => r.i, r => r.v)] }.Render(600, 300, En);
        Assert.Equal(4, scene.Points.Count);
        var starts = scene.Layers.Single(l => l.Kind == ChartLayerKind.Mark).Nodes.OfType<ChartPathNode>().Sum(p => p.Path.Steps.Count(s => s.Verb == ChartPathVerb.Move));
        Assert.True(starts >= 2);
    }

    [Fact]
    public void Marks_over_different_rows_share_the_axes()
    {
        var scene = new ChartDefinition
        {
            Marks = [Mark.BarY(Sales, s => s.Month, s => s.Amount), Mark.LineY(new[] { ("Jan", 100.0), ("Feb", 120.0) }, r => r.Item1, r => r.Item2) with { Label = "Goal" }, Mark.RuleY(80, "Limit")],
        }.Render(600, 300, En);
        Assert.Equal(["Jan", "Feb"], scene.Groups.Select(g => g.Title));
        Assert.Contains(scene.Groups[0].Rows, r => r.Label == "Goal" && r.Value == "100");
        Assert.Contains("Limit at 80", scene.Description);
    }

    [Fact]
    public void Slices_follow_their_share_and_leave_out_what_is_not_above_zero()
    {
        var scene = new ChartDefinition { Marks = [Mark.Pie(new[] { ("a", 3.0), ("b", 1.0), ("c", 0.0), ("d", -2.0) }, r => r.Item1, r => r.Item2)] }.Render(300, 300, En);
        Assert.Equal(["a", "b"], scene.Points.Select(p => p.Title));
        Assert.Equal("75%", scene.Points[0].Fields[0].Value);
        Assert.StartsWith("Donut chart. Slices: a 3 (75%), b 1 (25%)", scene.Description);
    }

    [Fact]
    public void Tiles_cover_an_area_in_proportion_to_their_value()
    {
        var scene = new ChartDefinition { Marks = [Mark.Treemap(new[] { ("a", 60.0), ("b", 30.0), ("c", 10.0) }, r => r.Item1, r => r.Item2)] }.Render(400, 400, En);
        var tiles = scene.Layers.SelectMany(l => l.Nodes).OfType<ChartRectNode>().Where(r => r.Point >= 0).ToDictionary(r => scene.Points[r.Point].Title, r => r.Width * r.Height);
        Assert.InRange(tiles["a"] / tiles["b"], 1.7, 2.3);
    }

    [Fact]
    public void Flows_that_go_round_in_a_circle_are_an_error()
    {
        var chart = new ChartDefinition { Marks = [Mark.Sankey(new[] { ("a", "b"), ("b", "a") }, r => r.Item1, r => r.Item2, _ => 1)] };
        Assert.Throws<InvalidOperationException>(() => chart.Render(400, 300, En));
    }

    [Fact]
    public void A_box_finds_the_quartiles()
    {
        var scene = new ChartDefinition { Marks = [Mark.BoxY(new double[] { 1, 2, 3, 4, 5 }, _ => "all", v => v)] }.Render(400, 300, En);
        Assert.Single(scene.Points);
        Assert.Equal("3", scene.Points[0].Value);
    }

    [Fact]
    public void Custom_shapes_get_the_scales()
    {
        ChartFrame? frame = null;
        new ChartDefinition
        {
            Marks = [Mark.Custom(f => { frame = f; return [new ChartLineNode(f.X(0)!.Value, f.Top, f.X(10)!.Value, f.Bottom)]; }) with { XValues = [0, 10], YValues = [0, 1] }],
        }.Render(400, 300, En);
        Assert.NotNull(frame);
        Assert.True(frame.X(10) > frame.X(0));
    }

    [Fact]
    public void A_definition_keeps_its_rows()
    {
        var rows = new List<int> { 1, 2 };
        var chart = new ChartDefinition { Marks = [Mark.LineY(rows, v => v, v => v)] };
        rows.Clear();
        Assert.Equal(2, chart.Render(400, 300, En).Points.Count);
    }

    [Fact]
    public void Nothing_to_draw_is_empty_and_not_an_error()
    {
        Assert.True(new ChartDefinition().Render(400, 300, En).IsEmpty);
        Assert.True(new ChartDefinition { Marks = [Mark.BarY(Array.Empty<Sale>(), s => s.Month, s => s.Amount)] }.Render(400, 300, En).IsEmpty);
        Assert.True(new ChartDefinition { Marks = [Mark.Pie(Array.Empty<Sale>(), s => s.Month, s => s.Amount)] }.Render(400, 300, En).IsEmpty);
    }

    [Theory]
    [InlineData("red;background:url(x)")]
    [InlineData("var(--x)")]
    [InlineData("#12345")]
    [InlineData("\"")]
    public void A_color_is_a_token_or_a_hex_value(string value) => Assert.Throws<ArgumentException>(() => new ChartColor(value));
}
