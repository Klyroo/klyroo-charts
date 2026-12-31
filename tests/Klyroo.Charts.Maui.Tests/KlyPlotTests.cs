using System.Globalization;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Klyroo.Charts.Maui.Tests;

public class KlyPlotTests
{
    private sealed record Row(string Month, string Site, double Value);
    private static readonly Row[] Rows = [new("Jan", "A", 10), new("Jan", "B", 30), new("Feb", "A", 20), new("Feb", "B", 5)];
    private static readonly ChartDefinition Bars = new() { Marks = [Mark.BarY(Rows, r => r.Month, r => r.Value) with { ColorBy = r => r.Site }] };

    public KlyPlotTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

    private static List<string> Texts(IView view) => view switch
    {
        Label l => [l.Text],
        Microsoft.Maui.Controls.Layout l => [.. l.Children.SelectMany(Texts)],
        Border { Content: { } c } => Texts(c),
        ScrollView { Content: { } c } => Texts(c),
        _ => [],
    };

    [Fact]
    public void Mixed_preset_compiles_bars_lines_and_labels_into_one_native_plot()
    {
        var preset = new KlyChart<int, string>
        {
            Data = [1, 2],
            Index = i => $"Day {i}",
            Categories = [new("sales", i => i), new("target", i => i + 1) { OverlayLine = true }],
            Type = KlyChartType.Bar,
            ShowLabels = true,
        };
        var host = new VerticalStackLayout { Children = { preset } };
        var plot = Assert.IsType<KlyPlot>(preset.Content);
        Assert.Equal(3, plot.Definition!.Marks.Count);
        host.Remove(preset);
        host.Add(preset);
        Assert.Same(plot, preset.Content);
    }

    [Fact]
    public void The_description_the_legend_and_the_table_come_from_the_scene()
    {
        var plot = new KlyPlot { Definition = Bars, AccessibleName = "Sales", Table = KlyChartTable.Visible };
        Assert.Equal("Sales. Bar chart with 2 data points from Jan to Feb. Series: A (10 to 20), B (5 to 30).", SemanticProperties.GetDescription(plot.Canvas));
        Assert.Equal(["A", "B"], Texts(plot.LegendHost));
        Assert.Equal(["Category", "A", "B", "Jan", "10", "30", "Feb", "20", "5"], Texts(plot.TableHost));
    }

    [Fact]
    public void A_tap_on_the_legend_hides_the_series_and_keeps_its_entry()
    {
        var plot = new KlyPlot { Definition = Bars };
        plot.Toggle("A");
        Assert.All(plot.Canvas.SceneFor(400, 300).Points, p => Assert.Equal("B", p.Series));
        var label = ((Microsoft.Maui.Controls.Layout)plot.LegendHost.Children[0]).Children.OfType<Label>().Single();
        Assert.Equal(TextDecorations.Strikethrough, label.TextDecorations);
        plot.Toggle("B");
        Assert.False(plot.EmptyLabel.IsVisible);
        Assert.Equal(2, plot.LegendHost.Children.Count);
        plot.Toggle("A");
        Assert.All(plot.Canvas.SceneFor(400, 300).Points, p => Assert.Equal("A", p.Series));
    }

    [Fact]
    public void A_touch_shows_a_group_and_lifting_the_finger_picks_the_value()
    {
        var plot = new KlyPlot { Definition = Bars };
        ChartSelection? picked = null;
        plot.Selected += (_, e) => picked = e.Selection;
        var scene = plot.Canvas.SceneFor(400, 300);
        var target = scene.Points.Single(p => p is { Title: "Feb", Series: "B" });
        PointF[] at = [new((float)target.X, (float)target.Y + 1)];
        plot.Canvas.Touch(at, false);
        Assert.Equal(1, plot.Canvas.Active);
        Assert.Null(picked);
        plot.Canvas.Touch(at, true);
        Assert.Same(Rows[3], picked!.Row<Row>());
    }

    [Fact]
    public void An_empty_chart_says_so_in_the_words_of_the_app()
    {
        var plot = new KlyPlot { Definition = new(), Texts = new() { NoData = "Aucune donnée" } };
        Assert.True(plot.EmptyLabel.IsVisible);
        Assert.Equal("Aucune donnée", plot.EmptyLabel.Text);
        Assert.False(plot.LegendHost.IsVisible);
    }

    [Fact]
    public void The_table_opens_behind_its_button()
    {
        var plot = new KlyPlot { Definition = Bars, Table = KlyChartTable.Toggle };
        Assert.Single(plot.TableHost.Children);
        ((Button)plot.TableHost.Children[0]).SendClicked();
        Assert.Equal(2, plot.TableHost.Children.Count);
    }

    [Fact]
    public void Chart_tokens_follow_the_semantic_colors_and_strength_mixes_with_the_page()
    {
        Assert.Equal(KlyMauiTheme.Resolve(KlyColor.Primary).Text, PlotColors.ResolveText("chart-1"));
        // A shape is more vivid than a text of the same color.
        Assert.NotEqual(KlyMauiTheme.Resolve(KlyColor.Primary).Text, PlotColors.Resolve("chart-1"));
        Assert.Equal(Color.FromArgb("#2563eb"), PlotColors.Resolve("#2563eb").Dark);
        Assert.Equal(KlyMauiTheme.Background.Light.ToHex(), PlotColors.Resolve(new ChartColor("chart-1").WithStrength(0)).Light.ToHex());
        Assert.Throws<InvalidOperationException>(() => PlotColors.Resolve("no-such-color"));
    }

    [Fact]
    public void A_second_axis_is_drawn_and_named_in_the_legend()
    {
        var plot = new KlyPlot
        {
            Definition = new()
            {
                Marks = [Mark.BarY(Rows[..1], r => r.Month, r => r.Value) with { Label = "Rain" }, Mark.LineY(Rows[..1], r => r.Month, r => r.Value / 10) with { Label = "Heat", Axis = ChartYAxis.Secondary }],
                Y2 = new() { Label = "°C" },
            },
        };
        Assert.Equal(["Rain", "Heat (right axis)"], Texts(plot.LegendHost));
        var canvas = new RecordingCanvas();
        plot.Canvas.Draw(canvas, new RectF(0, 0, 400, 300));
        Assert.Contains("°C", canvas.Written);
        plot.Toggle("Heat");
        Assert.DoesNotContain(plot.Canvas.SceneFor(400, 300).Points, p => p.Axis == ChartYAxis.Secondary);
    }

    [Fact]
    public void Panels_are_drawn_with_their_titles_each_cut_at_its_own_edges()
    {
        var plot = new KlyPlot { Definition = new() { Marks = [Mark.LineY(Rows, r => r.Month, r => r.Value) with { FacetBy = r => r.Site }], Facet = new() { Columns = 2 } }, Table = KlyChartTable.Visible };
        var canvas = new RecordingCanvas();
        plot.Canvas.Draw(canvas, new RectF(0, 0, 400, 300));
        Assert.Contains("A", canvas.Written);
        Assert.Contains("B", canvas.Written);
        var scene = plot.Canvas.SceneFor(400, 300);
        Assert.Equal(2, canvas.Clips.Count);
        Assert.True(canvas.Clips[0].Right < scene.Panels[1].Left);
        Assert.True(canvas.Clips[1].Left > scene.Panels[0].Right);
        Assert.Equal(["Panel", "Category", "Value", "A", "Jan", "10"], Texts(plot.TableHost).Take(6));
        // A touch in the second panel answers with its values.
        plot.Canvas.Touch([new((float)scene.Panels[1].Left + 3, 100)], false);
        Assert.Equal("B · Jan", scene.Groups[plot.Canvas.Active].Title);
        plot.Canvas.Draw(new RecordingCanvas(), new RectF(0, 0, 400, 300));
    }

    [Fact]
    public void Every_kind_of_mark_draws_on_a_canvas()
    {
        var flows = new[] { ("a", "b", 3.0), ("a", "c", 2.0) };
        ChartMark[] marks =
        [
            Mark.LineY(Rows, r => r.Month, r => r.Value) with { ColorBy = r => r.Site, Points = true },
            Mark.AreaY(Rows, r => r.Month, r => r.Value) with { ColorBy = r => r.Site },
            Mark.BarX(Rows, r => r.Value, r => r.Month) with { ColorBy = r => r.Site },
            Mark.Dot(Rows, r => r.Value, r => r.Value) with { ColorBy = r => r.Site },
            Mark.Cell(Rows, r => r.Month, r => r.Site, r => r.Value),
            Mark.BoxY(Rows, r => r.Site, r => r.Value),
            Mark.Pie(Rows[..2], r => r.Site, r => r.Value) with { InnerRadius = 0.6 },
            Mark.Radar(Rows, r => r.Month, r => r.Value) with { ColorBy = r => r.Site },
            Mark.Treemap(Rows, r => r.Month + r.Site, r => r.Value),
            Mark.Sankey(flows, f => f.Item1, f => f.Item2, f => f.Item3),
        ];
        foreach (var mark in marks)
        {
            var plot = new KlyPlot { Definition = new() { Marks = [mark] } };
            var canvas = new RecordingCanvas();
            plot.Canvas.SceneFor(400, 300);
            plot.Canvas.Draw(canvas, new RectF(0, 0, 400, 300));
            Assert.True(canvas.Shapes > 0, mark.GetType().Name);
            Assert.Equal(0, canvas.Depth);
            // Once more with a tooltip over it.
            var group = plot.Canvas.SceneFor(400, 300).Groups[0];
            plot.Canvas.Touch([new((float)group.Points[0].X, (float)group.Points[0].Y)], false);
            Assert.True(plot.Canvas.Active >= 0, mark.GetType().Name);
            var before = canvas.Texts;
            plot.Canvas.Draw(canvas, new RectF(0, 0, 400, 300));
            Assert.True(canvas.Texts > before);
        }
    }
}
