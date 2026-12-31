using System.Globalization;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using MauiGrid = Microsoft.Maui.Controls.Grid;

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

    private static readonly ChartDefinition Wide = new() { Marks = [Mark.LineY(Enumerable.Range(0, 101), i => i, i => i % 7)], X = new() { Nice = false } };

    private static PointF[] At(params (double X, double Y)[] points) => [.. points.Select(p => new PointF((float)p.X, (float)p.Y))];

    [Fact]
    public void Two_fingers_zoom_and_one_moves_what_is_zoomed()
    {
        var plot = new KlyPlot { Definition = Wide with { Zoom = ChartAxes.X } };
        var changes = new List<ChartViewport?>();
        plot.ViewportChanged += (_, v) => changes.Add(v);
        var canvas = plot.Canvas;
        var all = canvas.SceneFor(400, 300);
        double middle = (all.PlotLeft + all.PlotRight) / 2, half = (all.PlotRight - all.PlotLeft) / 2;

        // With nothing to move to, a finger reads the values.
        canvas.Press(At((middle, 100)));
        canvas.Touch(At((middle + 60, 100)), false);
        Assert.True(canvas.Active >= 0);
        Assert.Null(plot.Viewport);
        canvas.Touch(At((middle + 60, 100)), true);

        // From a quarter of the plot to half of it, around the middle: half as much shows.
        canvas.Press(At((middle - half / 4, 100)));
        canvas.Touch(At((middle - half / 4, 100), (middle + half / 4, 100)), false);
        canvas.Touch(At((middle - half / 2, 100), (middle + half / 2, 100)), false);
        Assert.Equal(-1, canvas.Active);
        Assert.Equal(25, plot.Viewport!.X!.From.Number, 0.5);
        Assert.Equal(75, plot.Viewport.X.To.Number, 0.5);
        Assert.Null(plot.Viewport.Y);
        // The finger that stays does nothing more, until it lifts.
        canvas.Touch(At((middle + 90, 100)), false);
        canvas.Touch(At((middle + 90, 100)), true);
        Assert.Equal(25, plot.Viewport.X.From.Number, 0.5);

        // One finger to the left by half of the plot: later values come.
        canvas.SceneFor(400, 300);
        canvas.Press(At((middle, 100)));
        canvas.Touch(At((middle - half, 102)), false);
        canvas.Touch(At((middle - half, 102)), true);
        Assert.Equal(50, plot.Viewport.X.From.Number, 0.5);
        Assert.Equal(100, plot.Viewport.X.To.Number, 0.5);
        Assert.Equal(plot.Viewport, changes[^1]);
    }

    [Fact]
    public void A_finger_that_goes_the_other_way_is_for_the_page()
    {
        var plot = new KlyPlot { Definition = Wide with { Zoom = ChartAxes.X }, Viewport = new() { X = new(20, 40) } };
        var scene = plot.Canvas.SceneFor(400, 300);
        plot.Canvas.Press(At((200, 100)));
        plot.Canvas.Touch(At((205, 160)), false);
        plot.Canvas.Touch(At((300, 160)), true);
        Assert.Equal(20, plot.Viewport!.X!.From.Number);
        Assert.Equal(20, scene.Viewport!.X!.From.Number);
    }

    [Fact]
    public void The_buttons_zoom_move_and_reset()
    {
        var plot = new KlyPlot { Definition = Wide with { Zoom = ChartAxes.X } };
        var buttons = plot.ControlsHost.Children.Cast<MauiGrid>().Select(g => (Button)g.Children[0]).ToDictionary(b => SemanticProperties.GetDescription(b));
        Assert.Equal(["Move left", "Move right", "Zoom out", "Zoom in", "Reset zoom"], buttons.Keys);
        Assert.Equal(["Zoom in"], buttons.Where(b => b.Value.IsEnabled).Select(b => b.Key));
        buttons["Zoom in"].SendClicked();
        Assert.Equal(100 / 1.5, plot.Viewport!.X!.To.Number - plot.Viewport.X.From.Number, 0.5);
        // The same buttons stay, for the one that has the focus.
        Assert.Same(buttons["Zoom in"], ((MauiGrid)plot.ControlsHost.Children[3]).Children[0]);
        buttons["Move right"].SendClicked();
        Assert.Equal(100, plot.Viewport.X.To.Number, 0.01);
        Assert.False(buttons["Move right"].IsEnabled);
        Assert.True(buttons["Move left"].IsEnabled);
        buttons["Reset zoom"].SendClicked();
        Assert.Null(plot.Viewport);
        plot.ZoomControls = false;
        Assert.False(plot.ControlsHost.IsVisible);
        Assert.Empty(plot.ControlsHost.Children);
    }

    [Fact]
    public void One_finger_selects_and_a_tap_clears()
    {
        var plot = new KlyPlot { Definition = Wide with { Brush = ChartAxes.X, Zoom = ChartAxes.X }, Viewport = new() { X = new(0, 50) } };
        var changes = new List<ChartBrush?>();
        plot.BrushChanged += (_, b) => changes.Add(b);
        var canvas = plot.Canvas;
        var scene = canvas.SceneFor(400, 300);
        double At50(double share) => scene.PlotLeft + share * (scene.PlotRight - scene.PlotLeft);
        canvas.Press(At((At50(0.2), 100)));
        canvas.Touch(At((At50(0.6), 120)), false);
        // The rectangle follows the finger over the height of the plot, and the app hears of it once.
        Assert.Equal((float)scene.PlotTop, canvas.Selecting!.Value.Top, 0.01f);
        Assert.Equal((float)scene.PlotBottom, canvas.Selecting.Value.Bottom, 0.01f);
        Assert.Empty(changes);
        canvas.Draw(new RecordingCanvas(), new RectF(0, 0, 400, 300));
        canvas.Touch(At((At50(0.6), 120)), true);
        Assert.Null(canvas.Selecting);
        Assert.Equal(10, plot.Brush!.X!.From.Number, 0.5);
        Assert.Equal(30, plot.Brush.X.To.Number, 0.5);
        Assert.Equal(50, plot.Viewport!.X!.To.Number);
        Assert.Contains(canvas.SceneFor(400, 300).Layers, l => l.Kind == ChartLayerKind.Brush);
        canvas.Press(At((At50(0.9), 100)));
        canvas.Touch(At((At50(0.9), 100)), true);
        Assert.Null(plot.Brush);
        Assert.Equal(2, changes.Count);
    }

    [Fact]
    public void What_shows_and_what_is_selected_bind_both_ways()
    {
        var model = new Model { View = new() { X = new(20, 60) } };
        var plot = new KlyPlot { Definition = Wide with { Zoom = ChartAxes.X }, BindingContext = model };
        plot.SetBinding(KlyPlot.ViewportProperty, static (Model m) => m.View, mode: BindingMode.TwoWay);
        Assert.Equal(20, plot.Canvas.SceneFor(400, 300).Viewport!.X!.From.Number);
        ((Button)((MauiGrid)plot.ControlsHost.Children[^1]).Children[0]).SendClicked();
        Assert.Null(model.View);
    }

    internal sealed class Model
    {
        public ChartViewport? View { get; set; }
    }

    [Fact]
    public void A_chart_without_the_options_has_no_button_and_reads_its_values_under_every_touch()
    {
        var plot = new KlyPlot { Definition = Wide };
        Assert.False(plot.ControlsHost.IsVisible);
        plot.Canvas.SceneFor(400, 300);
        plot.Canvas.Press(At((100, 100), (200, 100)));
        plot.Canvas.Touch(At((60, 100), (300, 100)), false);
        Assert.Null(plot.Viewport);
        var first = plot.Canvas.Active;
        plot.Canvas.Touch(At((300, 100)), false);
        Assert.True(plot.Canvas.Active > first);
    }

    [Fact]
    public void A_legend_entry_is_a_button_that_keeps_its_place_when_it_hides_its_series()
    {
        var plot = new KlyPlot { Definition = Bars };
        Button Entry(int i) => ((MauiGrid)plot.LegendHost.Children[i]).Children.OfType<Button>().Single();
        var first = Entry(0);
        Assert.Equal("A", SemanticProperties.GetDescription(first));
        Assert.Equal("Hides the series", SemanticProperties.GetHint(first));
        first.SendClicked();
        Assert.All(plot.Canvas.SceneFor(400, 300).Points, p => Assert.Equal("B", p.Series));
        // The same button, so the focus stays on it.
        Assert.Same(first, Entry(0));
        Assert.Equal("Shows the series", SemanticProperties.GetHint(first));
        first.SendClicked();
        Assert.Equal("Hides the series", SemanticProperties.GetHint(first));
        // Other series have other buttons.
        plot.Definition = new() { Marks = [Mark.BarY(Rows, r => r.Month, r => r.Value) with { ColorBy = r => "Site " + r.Site }] };
        Assert.Equal("Site A", SemanticProperties.GetDescription(Entry(0)));
        plot.LegendToggle = false;
        Assert.Empty(((MauiGrid)plot.LegendHost.Children[0]).Children.OfType<Button>());
        Assert.Equal(["Site A", "Site B"], Texts(plot.LegendHost));
    }

    [Fact]
    public void A_screen_reader_hears_the_value_under_the_finger_and_what_a_zoom_shows()
    {
        var said = new List<string>();
        var plot = new KlyPlot { Definition = Bars, Say = said.Add };
        var scene = plot.Canvas.SceneFor(400, 300);
        PointF[] at = [new((float)scene.Groups[1].X, 100)];
        plot.Canvas.Press(at);
        plot.Canvas.Touch(at, true);
        // Once for the touch, not again when the finger lifts.
        Assert.Equal(["Feb: A 20, B 5"], said);
        plot.Definition = Wide with { Zoom = ChartAxes.X, Brush = ChartAxes.X };
        ((Button)((MauiGrid)plot.ControlsHost.Children[3]).Children[0]).SendClicked();
        Assert.StartsWith("Showing 16", said[^1]);
        scene = plot.Canvas.SceneFor(400, 300);
        plot.Canvas.Press(At((scene.PlotLeft, 100)));
        plot.Canvas.Touch(At((scene.PlotRight, 100)), false);
        plot.Canvas.Touch(At((scene.PlotRight, 100)), true);
        Assert.StartsWith("Selected 16", said[^1]);
    }

    [Fact]
    public void The_app_gives_its_own_content_for_an_empty_chart()
    {
        var own = new Label { Text = "Add a sale" };
        var plot = new KlyPlot { Definition = new(), EmptyContent = own };
        Assert.True(((ContentView)own.Parent).IsVisible);
        Assert.False(plot.EmptyLabel.IsVisible);
        plot.Definition = Bars;
        Assert.False(((ContentView)own.Parent).IsVisible);
        plot.Definition = new();
        plot.EmptyContent = null;
        Assert.True(plot.EmptyLabel.IsVisible);
    }

    [Fact]
    public void Patterns_give_each_series_a_texture()
    {
        static IEnumerable<int> Textures(KlyPlot plot) => plot.Canvas.SceneFor(400, 300).Layers.SelectMany(l => l.Nodes).OfType<ChartShapeNode>().Select(n => n.Style.Texture).Distinct();
        var plot = new KlyPlot { Definition = Bars };
        Assert.Equal([0], Textures(plot));
        plot.Patterns = true;
        Assert.Contains(1, Textures(plot));
        Assert.True(plot.Canvas.SceneFor(400, 300).Legend[1].Patterns);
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
