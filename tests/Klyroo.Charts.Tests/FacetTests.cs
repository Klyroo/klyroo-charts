using System.Globalization;
using Bunit;
using Klyroo.UI;
using Klyroo.UI.Theming;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Klyroo.Charts.Tests;

public class FacetTests : BunitContext
{
    private static readonly ChartRenderOptions En = new() { Culture = CultureInfo.GetCultureInfo("en-US") };
    private sealed record Row(string Region, string Month, string Kind, double Value);
    private static readonly Row[] Rows =
    [
        new("North", "Jan", "a", 10), new("North", "Jan", "b", 4), new("North", "Feb", "a", 20), new("North", "Feb", "b", 5),
        new("South", "Jan", "b", 50), new("South", "Feb", "b", 100),
        new("West", "Feb", "a", 30),
    ];

    private static readonly BarMark<Row> Bars = Mark.BarY(Rows, r => r.Month, r => r.Value) with { ColorBy = r => r.Kind, FacetBy = r => r.Region };
    private static ChartScene Draw(ChartFacet? facet = null, ChartMark? mark = null, double width = 900, double height = 300) =>
        new ChartDefinition { Marks = [mark ?? Bars], Facet = facet ?? new() { Columns = 3 } }.Render(width, height, En);

    private static List<ChartTextNode> Texts(ChartScene scene) => scene.Layers.Where(l => l.Kind == ChartLayerKind.Axis).SelectMany(l => l.Nodes).OfType<ChartTextNode>().ToList();

    [Fact]
    public void Each_value_has_a_panel_with_its_rows_and_its_title()
    {
        var scene = Draw();
        Assert.Equal(["North", "South", "West"], scene.Panels.Select(p => p.Title));
        Assert.Equal([4, 2, 1], scene.Points.GroupBy(p => p.Panel).Select(g => g.Count()));
        Assert.All(scene.Points, p =>
        {
            var panel = scene.Panels[p.Panel];
            Assert.Equal(panel.Title, ((Row)p.Datum!).Region);
            Assert.InRange(p.X, panel.Left, panel.Right);
            Assert.InRange(p.Y, panel.Top, panel.Bottom);
            Assert.Contains(Texts(scene), t => t.Text == panel.Title && t.Strong && t.Y < panel.Top && t.X == panel.Left);
        });
        // They do not touch, and share one size.
        Assert.True(scene.Panels[0].Right < scene.Panels[1].Left && scene.Panels[1].Right < scene.Panels[2].Left);
        Assert.Single(scene.Panels.Select(p => Math.Round(p.Right - p.Left, 6)).Distinct());
        Assert.Equal((scene.Panels[0].Left, scene.Panels[2].Right), (scene.PlotLeft, scene.PlotRight));
    }

    [Fact]
    public void Shared_axes_give_a_value_one_place_and_are_labeled_once()
    {
        var scene = Draw();
        double Place(string region) => scene.Points.Where(p => p.Title == "Feb" && ((Row)p.Datum!).Region == region).Select(p => p.Along!.Value - scene.Panels[p.Panel].Left).First();
        Assert.Equal(Place("North"), Place("South"), 6);
        // West has no January, and February stays the second month.
        Assert.Equal(Place("North"), Place("West"), 6);
        // 50 is half of the height of 100, the highest of all: the piles of the three panels are not added up.
        var south = scene.Points.Where(p => p.Panel == 1).Select(p => scene.Panels[1].Bottom - p.Y).ToList();
        Assert.Equal(south[1] / 2, south[0], 6);
        Assert.Equal(scene.Panels[1].Bottom - scene.Panels[1].Top, south[1], 6);
        Assert.Single(Texts(scene), t => t.Text == "100");
        Assert.Equal(3, Texts(scene).Count(t => t.Text == "Jan"));
    }

    [Fact]
    public void Free_axes_fit_each_panel()
    {
        var scene = Draw(new() { Columns = 3, SharedX = false, SharedY = false });
        Assert.All(scene.Panels.Index(), p => Assert.True(p.Item.Bottom - scene.Points.Where(v => v.Panel == p.Index).Min(v => v.Y) > (p.Item.Bottom - p.Item.Top) * 0.75));
        Assert.Equal(2, Texts(scene).Count(t => t.Text == "Jan"));
        Assert.Equal(3, Texts(scene).Count(t => t.Text == "0"));
        // The labels of a panel are beside it, and not over the one before.
        foreach (var zero in Texts(scene).Where(t => t.Text == "0")) Assert.DoesNotContain(scene.Panels, p => zero.X - ChartTextWidth("0") < p.Right && zero.X > p.Left);
    }

    private static double ChartTextWidth(string text) => Internal.ChartText.Width(text);

    [Fact]
    public void Panels_follow_the_data_or_the_domain()
    {
        Assert.Equal(["West", "East", "North"], Draw(new() { Domain = ["West", "East", "North"] }).Panels.Select(p => p.Title));
        var years = Draw(mark: Mark.Dot(Rows, r => r.Value, r => r.Value) with { FacetBy = r => r.Value > 20 ? 2025 : r.Value > 5 ? 2024 : default(ChartValue) });
        Assert.Equal(["2024", "2025"], years.Panels.Select(p => p.Title));
        // A row with no panel is left out.
        Assert.Equal(5, years.Points.Count);
        Assert.Equal(["'24", "'25"], Draw(new() { Formatter = (v, _) => "'" + (v.Number - 2000) }, Mark.Dot(Rows, r => r.Value, r => r.Value) with { FacetBy = r => r.Value > 20 ? 2025 : 2024 }).Panels.Select(p => p.Title));
    }

    [Fact]
    public void Columns_are_chosen_for_the_size()
    {
        static int Across(ChartScene scene) => scene.Panels.Count(p => p.Top == scene.Panels[0].Top);
        Assert.Equal(3, Across(Draw(new(), width: 900, height: 240)));
        Assert.Equal(1, Across(Draw(new(), width: 300, height: 700)));
        Assert.Equal(2, Across(Draw(new() { Columns = 2 })));
        // Nothing is under the second panel of the first row: it writes the labels of its own axis.
        var two = Draw(new() { Columns = 2 });
        Assert.Contains(Texts(two), t => t.Text == "Feb" && t.X > two.Panels[1].Left && t.Y < two.Panels[2].Bottom);
    }

    [Fact]
    public void A_mark_without_a_field_is_in_every_panel()
    {
        var scene = new ChartDefinition { Marks = [Bars, Mark.RuleY(60, "Goal")], Facet = new() { Columns = 3 } }.Render(900, 300, En);
        Assert.Equal(3, scene.Layers.Where(l => l.Name == "rule").Select(l => l.Panel).Distinct().Count());
        Assert.EndsWith("Reference lines: Goal at 60.", scene.Description);
    }

    [Fact]
    public void Marks_are_cut_at_the_edges_of_their_panel()
    {
        var scene = Draw();
        Assert.All(scene.Layers.Where(l => l.Kind == ChartLayerKind.Mark), l => Assert.True(l.Clip));
        var svg = ChartSvg.Write(scene);
        for (var i = 0; i < 3; i++)
        {
            var id = i == 0 ? "c\"" : $"c{i}\"";
            Assert.Contains(id + "><rect x=\"" + ChartPath.Number(scene.Panels[i].Left - 6), svg);
        }
        Assert.Matches("clip-path=\"url\\(#[a-z0-9-]+c2\\)\"", svg);
        // An axis with a fixed end cuts at the end itself.
        var tight = new ChartDefinition { Marks = [Bars], Y = new() { Max = 40 }, Facet = new() { Columns = 3 } }.Render(900, 300, En);
        Assert.Contains("><rect x=\"" + ChartPath.Number(tight.Panels[1].Left) + "\"", ChartSvg.Write(tight));
    }

    [Fact]
    public void Grouped_bars_keep_their_place_where_a_series_is_missing()
    {
        var scene = Draw(mark: Bars with { Arrange = ChartArrange.Group });
        double Off(string region) => scene.Points.Where(p => ((Row)p.Datum!).Region == region && p is { Title: "Feb", Series: "b" }).Select(p => p.X - scene.Panels[p.Panel].Left).Single();
        Assert.Equal(Off("North"), Off("South"), 6);
    }

    [Fact]
    public void Colors_and_legend_are_those_of_the_whole()
    {
        var scene = Draw();
        Assert.Equal(["a", "b"], scene.Legend.Select(l => l.Name));
        Assert.Single(scene.Points.Where(p => p.Series == "b").Select(p => p.Color).Distinct());
        var hidden = new ChartDefinition { Marks = [Bars], Facet = new() { Columns = 3 } }.Render(900, 300, new() { Culture = En.Culture, HiddenSeries = ["a"] });
        Assert.Equal(["North", "South", "West"], hidden.Panels.Select(p => p.Title));
        Assert.Equal(2, hidden.Legend.Count);
    }

    [Fact]
    public void The_words_and_the_table_say_the_panel()
    {
        var scene = Draw(new() { Columns = 3, Label = "Region" });
        Assert.Equal("Bar chart with 2 data points from Jan to Feb. Series: a (10 to 30), b (4 to 100). Panels (3): North, South, West.", scene.Description);
        Assert.Equal(["Region", "Category", "a", "b"], scene.Table.Headers);
        Assert.Equal(2, scene.Table.RowHeaders);
        Assert.Equal(["South", "Feb", "", "100"], scene.Table.Rows[3]);
        Assert.Equal("South", scene.Table.Values[3][0].ToString());
        Assert.Equal(5, scene.Table.Rows.Count);
        Assert.Equal("South · Feb: b 100", scene.Groups[3].Text);
    }

    [Fact]
    public void Free_axes_do_not_mix_the_ends_of_the_panels_in_the_description()
    {
        var scene = Draw(new() { Columns = 1, SharedX = false }, Mark.LineY([(1, "p", 5.0), (9, "p", 6), (20, "q", 1), (30, "q", 2)], r => r.Item1, r => r.Item3) with { FacetBy = r => r.Item2 });
        Assert.StartsWith("Line chart with 4 data points from 1 to 30.", scene.Description);
    }

    [Fact]
    public void A_position_answers_in_its_own_panel()
    {
        var scene = Draw();
        var last = scene.Panels[2];
        Assert.Equal("West · Feb", scene.Groups[scene.GroupAt(last.Left + 2, last.Bottom - 5)].Title);
        Assert.Equal(1, scene.PanelAt(scene.Panels[1].Left - 2, 100));
        Assert.Equal("South · Jan", scene.Groups[scene.GroupAt(scene.Panels[1].Left - 2, 100)].Title);
    }

    [Fact]
    public void Marks_without_axes_have_panels_too()
    {
        var pie = Draw(mark: Mark.Pie(Rows, r => r.Month + r.Kind, r => r.Value) with { FacetBy = r => r.Region });
        Assert.Equal(3, pie.Points.Select(p => p.Panel).Distinct().Count());
        // A share is that of its panel.
        Assert.Equal("100%", pie.Points[^1].Fields[0].Value);
        Assert.Contains("North · Jana 10 (26%)", pie.Description);
        var web = Draw(mark: Mark.Radar(Rows, r => r.Month + r.Kind, r => r.Value) with { FacetBy = r => r.Region });
        // The spokes and the rings are the same, where a panel lacks a value.
        Assert.Equal(3, web.Layers.Where(l => l.Kind == ChartLayerKind.Mark).Select(l => string.Join(",", l.Nodes.OfType<ChartTextNode>().Select(t => t.Text))).Count(t => t.StartsWith("Jana,Janb,Feba,Febb,", StringComparison.Ordinal)));
        // The flows of two panels are not one circle.
        var flows = new[] { ("a", "b", "p", 1.0), ("b", "a", "q", 1.0) };
        Assert.Equal(2, Draw(mark: Mark.Sankey(flows, f => f.Item1, f => f.Item2, f => f.Item4) with { FacetBy = f => f.Item3 }).Panels.Count);
    }

    [Fact]
    public void One_panel_left_keeps_its_title_and_no_row_is_an_empty_chart()
    {
        var one = Draw(mark: Mark.BarY(Rows[..4], r => r.Month, r => r.Value) with { FacetBy = r => r.Region });
        Assert.Equal("North", Assert.Single(one.Panels).Title);
        Assert.Equal("Panel", one.Table.Headers[0]);
        var none = Draw(mark: Mark.BarY(Array.Empty<Row>(), r => r.Month, r => r.Value) with { FacetBy = r => r.Region });
        Assert.True(none.IsEmpty);
        Assert.Equal("", Assert.Single(none.Panels).Title);
    }

    [Fact]
    public void The_component_tells_the_browser_and_the_reader_about_the_panels()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        Services.AddKlyrooCharts();
        SetRendererInfo(new RendererInfo("Server", true));
        IRenderedComponent<KlyPlot> Show(ChartMark mark, ChartFacet facet) => Render<KlyPlot>(p => p.Add(c => c.Definition, new ChartDefinition { Marks = [mark], Facet = facet }).Add(c => c.AriaLabel, "Sales"));
        var plot = Show(Bars, new() { Columns = 3 });
        using var data = System.Text.Json.JsonDocument.Parse(plot.Find("kly-plot").GetAttribute("data-plot")!);
        Assert.Equal(3, data.RootElement.GetProperty("q").GetArrayLength());
        Assert.Equal([0, 0, 1, 1, 2], data.RootElement.GetProperty("g").EnumerateArray().Select(g => g.GetProperty("q").GetInt32()));
        Assert.Equal(3, plot.FindAll("clipPath").Count);
        Assert.Equal(3, plot.FindAll("clipPath").Select(c => c.Id).Distinct().Count());
        Assert.Contains("up and down arrow keys move between panels", plot.Find("[id$=-hint]").TextContent);
        Assert.Equal(["North", "Jan"], plot.FindAll("tbody tr:first-child th[scope=row]").Select(t => t.TextContent));
        Assert.Contains("left and right arrow keys move between panels", Show(Mark.BarX(Rows, r => r.Value, r => r.Month) with { FacetBy = r => r.Region }, new()).Find("[id$=-hint]").TextContent);
        // One that is not cut says nothing of it.
        var whole = Show(Bars with { FacetBy = null }, new());
        Assert.DoesNotContain("\"q\"", whole.Find("kly-plot").GetAttribute("data-plot"));
        Assert.DoesNotContain("panel", whole.Find("[id$=-hint]").TextContent);
    }
}
