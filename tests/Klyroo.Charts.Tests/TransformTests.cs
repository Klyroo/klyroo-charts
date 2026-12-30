using Xunit;

namespace Klyroo.Charts.Tests;

public class TransformTests
{
    [Fact]
    public void Bins_have_round_edges_and_hold_every_row()
    {
        var bins = ChartTransform.Bin(new[] { 1.0, 2, 2.5, 9.9, double.NaN }, v => v, 5);
        Assert.Equal(4, bins.Sum(b => b.Count));
        Assert.All(bins, b => Assert.Equal(0, b.From % 2));
        Assert.Empty(ChartTransform.Bin(Array.Empty<double>(), v => v));
        Assert.Single(ChartTransform.Bin(new[] { 3.0, 3.0 }, v => v));
    }

    [Fact]
    public void A_regression_finds_the_line()
    {
        var line = ChartTransform.LinearRegression(new[] { 0, 1, 2, 3 }, v => v, v => 2 * v + 1)!;
        Assert.Equal(2, line.Slope, 9);
        Assert.Equal(1, line.Intercept, 9);
        Assert.Equal(1, line.RSquared, 9);
        Assert.Null(ChartTransform.LinearRegression(new[] { 1, 1 }, v => v, v => v));
    }

    [Fact]
    public void A_moving_average_waits_for_its_window()
    {
        Assert.Equal([null, null, 2, 3], ChartTransform.MovingAverage(new[] { 1.0, 2, 3, 4 }, v => v, 3).Select(r => r.Mean));
    }

    [Fact]
    public void Downsampling_keeps_the_ends_and_the_peak()
    {
        var rows = Enumerable.Range(0, 5000).Select(i => (i, Value: i == 2345 ? 100.0 : Math.Sin(i / 100.0))).ToList();
        var kept = ChartTransform.Downsample(rows, r => r.i, r => r.Value, 200);
        Assert.Equal(200, kept.Count);
        Assert.Equal(rows[0], kept[0]);
        Assert.Equal(rows[^1], kept[^1]);
        Assert.Contains(rows[2345], kept);
        Assert.Equal(kept, kept.OrderBy(r => r.i));
    }

    [Fact]
    public void A_density_covers_one()
    {
        var curve = ChartTransform.Density([1, 2, 2, 3, 5, 8]);
        var area = curve.Zip(curve.Skip(1), (a, b) => (b.X - a.X) * (a.Y + b.Y) / 2).Sum();
        Assert.Equal(1, area, 2);
    }

    [Fact]
    public void Waterfall_steps_start_where_the_last_one_ends()
    {
        var steps = ChartTransform.Waterfall(new[] { ("Start", 100.0), ("Lost", -30.0) }, r => r.Item1, r => r.Item2, "End");
        Assert.Equal((100, 70), (steps[1].From, steps[1].To));
        Assert.Equal(new ChartWaterfallStep("End", 0, 70, ChartWaterfallKind.Total), steps[2]);
    }

    [Fact]
    public void Folding_turns_columns_into_series()
    {
        var rows = ChartTransform.Fold(new[] { (A: 1.0, B: 2.0) }, ("a", r => r.A), ("b", r => r.B));
        Assert.Equal([("a", 1.0), ("b", 2.0)], rows.Select(r => (r.Series, r.Value!.Value)));
    }
}
