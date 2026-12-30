using System.Globalization;
using Xunit;

namespace Klyroo.Charts.Tests;

public class ScaleTests
{
    private static readonly ChartRenderOptions En = new() { Culture = CultureInfo.GetCultureInfo("en-US") };

    private static List<string> Labels(ChartScene scene) => scene.Layers.Where(l => l.Kind == ChartLayerKind.Axis).SelectMany(l => l.Nodes).OfType<ChartTextNode>().Select(t => t.Text).ToList();

    [Fact]
    public void Texts_give_a_band_axis_and_numbers_a_linear_one_from_zero_under_bars()
    {
        var scene = new ChartDefinition { Marks = [Mark.BarY(new[] { ("a", 40), ("b", 95) }, r => r.Item1, r => r.Item2)] }.Render(600, 300, En);
        var labels = Labels(scene);
        Assert.Contains("a", labels);
        Assert.Contains("0", labels);
        var bars = scene.Layers.Single(l => l.Kind == ChartLayerKind.Mark).Nodes;
        Assert.Equal(2, bars.Count);
        Assert.Equal(["a", "b"], scene.Groups.Select(g => g.Title));
    }

    [Fact]
    public void A_line_does_not_force_zero()
    {
        var rows = new[] { (1, 980.0), (2, 1010.0), (3, 1005.0) };
        var labels = Labels(new ChartDefinition { Marks = [Mark.LineY(rows, r => r.Item1, r => r.Item2)] }.Render(600, 300, En));
        Assert.DoesNotContain("0", labels);
        Assert.Contains("0", Labels(new ChartDefinition { Marks = [Mark.LineY(rows, r => r.Item1, r => r.Item2)], Y = new() { Zero = true } }.Render(600, 300, En)));
    }

    [Fact]
    public void Dates_stand_at_their_place_and_a_missing_day_leaves_a_gap()
    {
        var day = new DateTime(2026, 3, 2);
        var rows = new[] { day, day.AddDays(1), day.AddDays(4) };
        var points = new ChartDefinition { Marks = [Mark.LineY(rows, d => d, _ => 1)] }.Render(600, 300, En).Points;
        Assert.Equal(3 * (points[1].X - points[0].X), points[2].X - points[1].X, 3);
    }

    [Fact]
    public void A_log_scale_leaves_out_what_it_cannot_place()
    {
        var scene = new ChartDefinition { Marks = [Mark.Dot(new[] { 0.0, 1, 100 }, v => v, v => v)], X = new() { Scale = ChartScale.Log }, Y = new() { Scale = ChartScale.Log } }.Render(600, 300, En);
        Assert.Equal(2, scene.Points.Count);
    }

    [Theory]
    [InlineData(-4200, 18500, "-100 0 100 10,000")]
    [InlineData(0, 900, "0 10 100 1,000")]
    [InlineData(-3, 4, "-2 -0.6 0 0.6 2 3")] // Less than two decades: even steps, as before.
    public void A_symlog_scale_has_ticks_on_powers_of_ten(double low, double high, string expected)
    {
        var scene = new ChartDefinition { Marks = [Mark.Dot(new[] { low, high }, v => 1, v => v)], X = new() { Visible = false }, Y = new() { Scale = ChartScale.Symlog } }.Render(600, 300, En);
        Assert.Equal(expected, string.Join(' ', scene.Layers.Single(l => l.Kind == ChartLayerKind.Axis).Nodes.OfType<ChartTextNode>().OrderByDescending(n => n.Y).Select(n => n.Text)));
    }

    [Fact]
    public void Texts_on_a_linear_scale_are_an_error_that_says_so()
    {
        var chart = new ChartDefinition { Marks = [Mark.LineY(new[] { "a" }, r => r, _ => 1)], X = new() { Scale = ChartScale.Linear } };
        Assert.Throws<InvalidOperationException>(() => chart.Render(600, 300, En));
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(100, 0)]
    [InlineData(double.NaN, 100)]
    [InlineData(double.PositiveInfinity, 100)]
    public void A_size_that_is_not_a_positive_number_is_refused(double width, double height) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ChartDefinition().Render(width, height));

    [Fact]
    public void Reverse_runs_the_axis_the_other_way()
    {
        var points = new ChartDefinition { Marks = [Mark.LineY(new[] { 1, 2 }, v => v, v => v)], X = new() { Reverse = true } }.Render(600, 300, En).Points;
        Assert.True(points.Single(p => p.Number == 1).X > points.Single(p => p.Number == 2).X);
    }

    [Theory]
    [InlineData(120, 80)]
    [InlineData(200, 60)]
    [InlineData(20, 20)]
    public void A_small_place_still_gives_finite_shapes(double width, double height)
    {
        var rows = Enumerable.Range(0, 30).Select(i => ("Category number " + i, i * 7.5)).ToList();
        var svg = ChartSvg.Write(new ChartDefinition { Marks = [Mark.BarY(rows, r => r.Item1, r => r.Item2)] }.Render(width, height, En));
        Assert.DoesNotContain("NaN", svg);
        Assert.DoesNotContain("Infinity", svg);
        Assert.DoesNotContain("width=\"-", svg);
    }

    [Fact]
    public void The_first_tilted_label_stays_inside_the_drawing()
    {
        var rows = new[] { "Customer support", "Research and development", "Marketing", "Legal and compliance", "Facilities", "Human resources", "Finance", "Sales" };
        var scene = new ChartDefinition { Marks = [Mark.BarY(rows, r => r, _ => 5)] }.Render(420, 300, En);
        var tilted = scene.Layers.Where(l => l.Kind == ChartLayerKind.Axis).SelectMany(l => l.Nodes).OfType<ChartTextNode>().Where(t => t.Rotation != 0 && t.Rotation != -90).ToList();
        Assert.NotEmpty(tilted);
        Assert.All(tilted, t => Assert.True(t.X - Internal.ChartText.Width(t.Text, t.Size) * Math.Cos(t.Rotation * Math.PI / 180) >= -1, t.Text));
    }
}
