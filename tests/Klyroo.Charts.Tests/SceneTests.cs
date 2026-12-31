using System.Globalization;
using System.Xml.Linq;
using Xunit;

namespace Klyroo.Charts.Tests;

public class SceneTests
{
    private static readonly ChartRenderOptions En = new() { Culture = CultureInfo.GetCultureInfo("en-US") };
    private sealed record Row(string Month, string Site, double Value);
    private static readonly Row[] Rows = [new("Jan", "A", 10), new("Jan", "B", 30), new("Feb", "A", 1234.5), new("Feb", "B", 5)];
    private static readonly ChartDefinition Lines = new() { Marks = [Mark.LineY(Rows, r => r.Month, r => r.Value) with { ColorBy = r => r.Site }] };

    [Fact]
    public void A_column_has_one_tooltip_for_every_series()
    {
        var scene = Lines.Render(600, 300, En);
        Assert.Equal(ChartFocus.X, scene.Focus);
        Assert.Equal(2, scene.Groups.Count);
        Assert.Equal("Feb: A 1,234.5, B 5", scene.Groups[1].Text);
        Assert.Equal(1, scene.GroupAt(scene.Groups[1].X - 3, 100));
        Assert.Equal("B", scene.PointAt(1, scene.Groups[1].X, scene.PlotBottom).Series);
        Assert.Same(Rows[2], new ChartSelection(scene.Groups[1], scene.Groups[1].Points[0]).Row<Row>());
    }

    [Fact]
    public void Dots_are_found_one_by_one_within_reach()
    {
        var scene = new ChartDefinition { Marks = [Mark.Dot(new[] { (0.0, 0.0), (10.0, 10.0) }, p => p.Item1, p => p.Item2)] }.Render(600, 300, En);
        Assert.Equal(ChartFocus.Nearest, scene.Focus);
        Assert.Equal(-1, scene.GroupAt(300, 150));
        Assert.Equal(1, scene.GroupAt(scene.Points[1].X + 5, scene.Points[1].Y + 5));
        Assert.Equal(-1, scene.GroupAt(-1, 5));
    }

    [Fact]
    public void A_slice_is_found_by_its_angle()
    {
        var scene = new ChartDefinition { Marks = [Mark.Pie(new[] { ("right", 1.0), ("left", 1.0) }, r => r.Item1, r => r.Item2)] }.Render(300, 300, En);
        Assert.Equal("right", scene.Groups[scene.GroupAt(200, 150)].Title);
        Assert.Equal("left", scene.Groups[scene.GroupAt(100, 150)].Title);
        Assert.Equal(-1, scene.GroupAt(2, 2));
    }

    [Fact]
    public void A_hidden_series_leaves_the_drawing_and_the_others_keep_their_color()
    {
        var all = Lines.Render(600, 300, En);
        var one = Lines.Render(600, 300, En with { HiddenSeries = ["A"] });
        Assert.All(one.Points, p => Assert.Equal("B", p.Series));
        Assert.Equal(all.Legend[1].Color, one.Legend[1].Color);
        Assert.True(one.Legend[0].Hidden);
        // Every series hidden: the legend stays, so that they can be shown again.
        Assert.Equal(2, Lines.Render(600, 300, En with { HiddenSeries = ["A", "B"] }).Legend.Count);
    }

    private static List<ChartShapeNode> Shapes(ChartScene scene) => scene.Layers.Where(l => l.Kind == ChartLayerKind.Mark).SelectMany(l => l.Nodes).OfType<ChartShapeNode>().ToList();

    [Fact]
    public void Patterns_make_series_differ_by_more_than_color()
    {
        var bars = new ChartDefinition { Marks = [Mark.BarY(Rows, r => r.Month, r => r.Value) with { ColorBy = r => r.Site }] };
        Assert.All(Shapes(bars.Render(600, 300, En)), n => Assert.Equal(0, n.Style.Texture));
        // On the chart, or for every chart of an app through the options of the renderer.
        foreach (var scene in new[] { (bars with { Color = new() { Patterns = true } }).Render(600, 300, En), bars.Render(600, 300, En with { Patterns = true }) })
        {
            Assert.Equal(2, Shapes(scene).Select(n => n.Style.Texture).Distinct().Count());
        }

        static List<ChartPathNode> Drawn(ChartScene scene) => Shapes(scene).OfType<ChartPathNode>().Where(p => p.Style.StrokeWidth == 2.5).ToList();
        Assert.All(Drawn(Lines.Render(600, 300, En)), p => Assert.Null(p.Style.Dash));
        var dashed = Drawn(Lines.Render(600, 300, En with { Patterns = true }));
        Assert.Null(dashed[0].Style.Dash);
        Assert.NotNull(dashed[^1].Style.Dash);
    }

    [Fact]
    public void An_area_alone_fades_and_stacked_ones_do_not()
    {
        var area = Mark.AreaY(Rows.Where(r => r.Site == "A"), r => r.Month, r => r.Value);
        Assert.NotNull(Shapes(new ChartDefinition { Marks = [area] }.Render(600, 300, En))[0].Style.Gradient);
        Assert.Null(Shapes(new ChartDefinition { Marks = [area with { Fade = false }] }.Render(600, 300, En))[0].Style.Gradient);
        Assert.All(Shapes(new ChartDefinition { Marks = [Mark.AreaY(Rows, r => r.Month, r => r.Value) with { ColorBy = r => r.Site }] }.Render(600, 300, En)), n => Assert.Null(n.Style.Gradient));
        var svg = ChartSvg.Write(new ChartDefinition { Marks = [area] }.Render(600, 300, En));
        Assert.Contains("<linearGradient", svg);
    }

    [Theory]
    [InlineData("#7ccf00", "#000000")]
    [InlineData("#1e3a8a", "#ffffff")]
    public void A_text_over_a_color_is_black_or_white(string fill, string ink)
    {
        var chart = new ChartDefinition { Marks = [Mark.Text(["9"], _ => 1, _ => 1, t => t) with { Over = fill }] };
        Assert.Contains($"fill=\"{ink}\"", ChartSvg.Write(chart.Render(200, 100, En)));
    }

    [Fact]
    public void The_legend_shows_the_dash_a_line_sets_itself()
    {
        var scene = new ChartDefinition
        {
            Marks =
            [
                Mark.LineY(Rows, r => r.Month, r => r.Value) with { Label = "Default" },
                Mark.LineY(Rows, r => r.Month, r => r.Value) with { Label = "Solid", Dash = [] },
                Mark.LineY(Rows, r => r.Month, r => r.Value) with { Label = "Own", Dash = [5, 4] },
                Mark.LineY(Rows, r => r.Month, r => r.Value) with { Label = "Last" },
            ],
        }.Render(600, 300, En);
        var dashes = scene.Legend.Select(item => ((ChartShapeNode)ChartSvg.Swatch(item)[0]).Style.Dash).ToList();
        Assert.Null(dashes[0]);
        Assert.Null(dashes[1]);
        Assert.Equal([5, 4], dashes[2]);
        Assert.Null(dashes[3]);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(null, false)]
    public void A_surface_whose_zero_is_off_the_axis_is_cut_at_the_edge(bool? zero, bool cut)
    {
        var scene = new ChartDefinition { Marks = [Mark.AreaY(Rows.Where(r => r.Site == "A"), r => r.Month, r => r.Value + 5000)], Y = new() { Zero = zero } }.Render(600, 300, En);
        Assert.Equal(cut, scene.Layers.Single(l => l.Kind == ChartLayerKind.Mark).Clip);
    }

    [Fact]
    public void The_table_and_the_description_name_everything()
    {
        var scene = Lines.Render(600, 300, En);
        Assert.Equal("Line chart with 2 data points from Jan to Feb. Series: A (10 to 1,234.5), B (5 to 30).", scene.Description);
        Assert.Equal(["Category", "A", "B"], scene.Table.Headers);
        Assert.Equal(["Feb", "1,234.5", "5"], scene.Table.Rows[1]);
        var dots = new ChartDefinition { Marks = [Mark.Dot(new[] { (3.0, 1.0), (1.0, 2.0) }, p => p.Item1, p => p.Item2)] }.Render(600, 300, En);
        Assert.All(dots.Table.Headers, h => Assert.NotEqual("", h));
        Assert.Contains("from 1 to 3", dots.Description);
    }

    [Fact]
    public void The_table_keeps_the_values_its_texts_are_written_from()
    {
        var table = Lines.Render(600, 300, En).Table;
        Assert.Equal([ChartValue.Of("Feb"), 1234.5, 5], table.Values[1]);

        var day = new DateTime(2026, 3, 2);
        var dates = new ChartDefinition { Marks = [Mark.LineY(new[] { (day, 1234.5678) }, r => r.day, r => r.Item2)], Y = new() { Format = "N0" } }.Render(600, 300, En).Table;
        Assert.Equal("1,235", dates.Rows[0][1]);
        Assert.Equal([ChartValue.Of(day), 1234.5678], dates.Values[0]);

        var bubbles = new ChartDefinition { Marks = [Mark.Dot(new[] { (3.0, 1.0, 2500.0) }, p => p.Item1, p => p.Item2) with { Size = p => p.Item3, SizeLabel = "Size" }] }.Render(600, 300, En).Table;
        Assert.Equal([3, 1, 2500], bubbles.Values[0]);
        Assert.Equal("Size", bubbles.Headers[^1]);

        // A range has no single value: its text is the value. A missing one stays missing.
        var ranges = new ChartDefinition { Marks = [Mark.BarY(new[] { ("a", 1.0, 4.0) }, r => r.Item1, r => r.Item3) with { From = r => r.Item2 }] }.Render(600, 300, En).Table;
        Assert.Equal(["a", "1 – 4"], ranges.Values[0]);
        var gap = new ChartDefinition { Marks = [Mark.BarY(new[] { ("a", "x", 1.0), ("b", "y", 2.0) }, r => r.Item1, r => r.Item3) with { ColorBy = r => r.Item2 }] }.Render(600, 300, En).Table;
        Assert.True(gap.Values[0][2].IsNone);
        Assert.All(gap.Rows.Zip(gap.Values), r => Assert.Equal(r.First.Count, r.Second.Count));
    }

    [Fact]
    public void Bubbles_are_drawn_from_the_largest_and_read_in_the_order_of_the_rows()
    {
        (string Family, double X, double Y, double Size)[] rows = [("Sedans", 1, 44, 90), ("Sedans", 2, 27, 250), ("SUVs", 3, 18, 340)];
        var scene = new ChartDefinition { Marks = [Mark.Dot(rows, r => r.X, r => r.Y) with { ColorBy = r => r.Family, Size = r => r.Size }] }.Render(600, 300, En);

        // The largest bubble has the largest number of rows and comes last: its order must not become the one of the series.
        Assert.EndsWith("Series: Sedans (27 to 44), SUVs (18 to 18).", scene.Description, StringComparison.Ordinal);
        Assert.Equal(["Sedans", "SUVs"], scene.Legend.Select(l => l.Name));
        Assert.Equal(["1", "2", "3"], scene.Table.Rows.Select(r => r[0]));
        Assert.Equal([2, 1, 0], scene.Layers.SelectMany(l => l.Nodes).OfType<ChartPathNode>().Where(n => n.Point is >= 0).Select(n => n.Point));
        // A size without a label of its own says whose it is: a screen reader would read a number alone.
        Assert.Contains("Size of Sedans", scene.Table.Headers);
    }

    [Fact]
    public void Numbers_and_dates_follow_the_culture()
    {
        var fr = new ChartRenderOptions { Culture = CultureInfo.GetCultureInfo("fr-FR") };
        Assert.Contains("234,5", Lines.Render(600, 300, fr).Groups[1].Text);
    }

    [Fact]
    public void An_export_is_valid_xml_whatever_the_data_says()
    {
        var evil = new[] { ("<script>alert(1)</script>", 1.0), ("a & b \"c\" \u0001 \ud800", 2.0) };
        var svg = ChartSvg.Write(new ChartDefinition { Marks = [Mark.BarY(evil, r => r.Item1, r => r.Item2) with { ColorBy = r => r.Item1 }] }.Render(600, 300, En), title: "<b>");
        Assert.DoesNotContain(XDocument.Parse(svg).Descendants(), e => e.Name.LocalName == "script");
        Assert.Equal(svg, ChartSvg.Write(new ChartDefinition { Marks = [Mark.BarY(evil, r => r.Item1, r => r.Item2) with { ColorBy = r => r.Item1 }] }.Render(600, 300, En), title: "<b>"));
    }

    [Fact]
    public void Ten_thousand_points_stay_quick()
    {
        var rows = Enumerable.Range(0, 10_000).Select(i => (i, Math.Sin(i / 50.0))).ToList();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        new ChartDefinition { Marks = [Mark.LineY(rows, r => r.i, r => r.Item2)] }.Render(1000, 300, En);
        // Far above what it takes: this catches a cost that grows with the square of the rows, not a slow machine.
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), clock.Elapsed.ToString());
    }
}
