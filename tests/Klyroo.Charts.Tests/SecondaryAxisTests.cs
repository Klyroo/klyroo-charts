using System.Globalization;
using Bunit;
using Klyroo.UI;
using Klyroo.UI.Theming;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Klyroo.Charts.Tests;

public class SecondaryAxisTests : BunitContext
{
    private static readonly ChartRenderOptions En = new() { Culture = CultureInfo.GetCultureInfo("en-US") };
    private sealed record Row(string Month, double Rain, double Celsius);
    private static readonly Row[] Rows = [new("Jan", 50, 5), new("Feb", 100, 10)];
    private static readonly ChartDefinition Climate = new()
    {
        Marks =
        [
            Mark.BarY(Rows, r => r.Month, r => r.Rain) with { Label = "Rain" },
            Mark.LineY(Rows, r => r.Month, r => r.Celsius) with { Label = "Temperature", Axis = ChartYAxis.Secondary },
        ],
        Y = new() { Label = "mm" },
        Y2 = new() { Label = "°C", Format = "0.0", Min = 0, Max = 10 },
    };

    private static List<ChartTextNode> Labels(ChartScene scene) => scene.Layers.Where(l => l.Kind == ChartLayerKind.Axis).SelectMany(l => l.Nodes).OfType<ChartTextNode>().ToList();

    [Fact]
    public void A_mark_on_the_second_axis_has_a_scale_of_its_own()
    {
        var scene = Climate.Render(600, 300, En);
        // Both reach the top of their own axis: 100 mm on one, 10 °C on the other.
        var rain = scene.Points.Single(p => p is { Title: "Feb", Series: "Rain" });
        var heat = scene.Points.Single(p => p is { Title: "Feb", Series: "Temperature" });
        Assert.Equal(rain.Y, heat.Y, 3);
        Assert.Equal((ChartYAxis.Primary, ChartYAxis.Secondary), (rain.Axis, heat.Axis));
        // Its labels are on the right of the plot, in its own format, and the plot makes room for them.
        var right = Labels(scene).Where(t => t.X > scene.PlotRight && t.Rotation == 0).ToList();
        Assert.Contains(right, t => t.Text == "10.0");
        Assert.Contains(Labels(scene), t => t is { Text: "°C", Rotation: 90 } && t.X > scene.PlotRight);
        Assert.All(right, t => Assert.True(t.X + Internal.ChartText.Width(t.Text) <= scene.Width));
        // One grid, that of the axis on the left.
        Assert.Equal(Labels(scene).Count(t => t.X < scene.PlotLeft && t.Rotation == 0), scene.Layers[0].Nodes.Count);
    }

    [Fact]
    public void A_chart_that_does_not_use_it_is_drawn_as_before()
    {
        var bars = new ChartDefinition { Marks = [Climate.Marks[0]] };
        Assert.Equal(ChartSvg.Write(bars.Render(600, 300, En)), ChartSvg.Write((bars with { Y2 = new() { Label = "unused" } }).Render(600, 300, En)));
    }

    [Fact]
    public void The_words_say_which_axis_a_series_is_read_on()
    {
        var scene = Climate.Render(600, 300, En);
        Assert.Equal("Bar chart with 2 data points from Jan to Feb. Series: Rain (50 to 100), Temperature (5.0 to 10.0). On the right axis: Temperature.", scene.Description);
        Assert.Equal(["Category", "Rain", "Temperature (right axis)"], scene.Table.Headers);
        Assert.Equal(["Feb", "100", "10.0"], scene.Table.Rows[1]);
        Assert.Equal(["Rain", "Temperature (right axis)"], scene.Legend.Select(l => l.Text));
        Assert.Equal("Temperature", scene.Legend[1].Name);
        Assert.Equal("Feb: Rain 100, Temperature 10.0", scene.Groups[1].Text);
        Assert.Contains("Temperature (right axis)</text>", ChartSvg.Write(scene));
    }

    [Fact]
    public void One_name_on_both_axes_keeps_two_columns_in_the_table()
    {
        var scene = new ChartDefinition
        {
            Marks = [Mark.LineY(Rows, r => r.Month, r => r.Rain) with { Label = "A" }, Mark.LineY(Rows, r => r.Month, r => r.Celsius) with { Label = "A", Axis = ChartYAxis.Secondary }],
        }.Render(600, 300, En);
        Assert.Equal(["Category", "A", "A (right axis)"], scene.Table.Headers);
        Assert.Equal(["Jan", "50", "5"], scene.Table.Rows[0]);
    }

    [Fact]
    public void Values_with_fields_say_their_axis_in_the_table()
    {
        var scene = new ChartDefinition
        {
            Marks = [Mark.Dot(Rows, r => r.Celsius, r => r.Rain), Mark.Dot(Rows, r => r.Celsius, r => r.Celsius) with { Axis = ChartYAxis.Secondary }],
            Y = new() { Label = "mm" },
            Y2 = new() { Label = "°C" },
        }.Render(600, 300, En);
        Assert.Contains("mm", scene.Table.Rows[0]);
        Assert.Contains(scene.Table.Rows, r => r.Contains("°C (right axis)"));
        Assert.All(scene.Table.Rows, r => Assert.Equal(scene.Table.Headers.Count, r.Count));
    }

    [Fact]
    public void A_rule_and_custom_shapes_follow_the_axis_they_choose()
    {
        ChartFrame? frame = null;
        var scene = (Climate with
        {
            Marks =
            [
                .. Climate.Marks,
                Mark.RuleY(5, "Frost") with { Axis = ChartYAxis.Secondary },
                Mark.Custom(f => { frame = f; return []; }) with { Axis = ChartYAxis.Secondary },
            ],
        }).Render(600, 300, En);
        var rule = scene.Layers.Single(l => l.Name == "rule").Nodes.OfType<ChartLineNode>().Single();
        Assert.Equal((scene.PlotTop + scene.PlotBottom) / 2, rule.Y1, 1);
        Assert.Equal(rule.Y1, frame!.Y(5)!.Value, 6);
        Assert.Contains("Frost at 5.0", scene.Description);
    }

    [Fact]
    public void An_axis_with_one_series_takes_its_color_when_there_are_two()
    {
        var scene = Climate.Render(600, 300, En);
        Assert.All(Labels(scene).Where(t => t.X > scene.PlotRight), t => Assert.Equal(new ChartColor("chart-2"), t.Color));
        // Alone, or shared by several series, it keeps the quiet color of a label.
        Assert.All(Labels(new ChartDefinition { Marks = [Climate.Marks[0]] }.Render(600, 300, En)), t => Assert.Equal(ChartColor.Muted, t.Color));
    }

    [Fact]
    public void The_component_shows_it_in_the_language_of_the_page()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        Services.AddKlyrooCharts();
        SetRendererInfo(new RendererInfo("Server", true));
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Climate));
        Assert.Contains("Temperature (right axis)", plot.Find("[data-slot=legend]").TextContent);
        Assert.Contains("On the right axis", plot.Find("[data-slot=plot]").GetAttribute("aria-label"));
        var french = Render<CascadingValue<KlyLocale>>(p => p.Add(c => c.Value, KlyLocales.All.First(l => l.Code == "fr")).AddChildContent<KlyPlot>(c => c.Add(k => k.Definition, Climate)));
        Assert.Contains("axe de droite", french.Find("thead").TextContent);
        // The entry still hides the series by its own name.
        plot.FindAll("[data-slot=legend] button")[1].Click();
        Assert.DoesNotContain("Temperature", plot.Find("thead").TextContent);
    }

    [Fact]
    public void An_app_can_change_the_words()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        Services.AddKlyrooCharts(o => o.Texts = (code, texts) => texts with { SecondarySeries = code + " {0} →" });
        SetRendererInfo(new RendererInfo("Server", true));
        Assert.Contains("en Temperature →", Render<KlyPlot>(p => p.Add(c => c.Definition, Climate)).Find("[data-slot=legend]").TextContent);
    }

    [Fact]
    public void Every_locale_has_its_words()
    {
        // The words Klyroo.UI does not have: a new one goes in this list and in every set.
        Func<ChartTexts, string>[] words =
        [
            t => t.SecondarySeries, t => t.SecondaryAxis,
            t => t.Panels, t => t.Panel, t => t.PanelHint, t => t.PanelHintRows,
            t => t.ZoomIn, t => t.ZoomOut, t => t.ResetZoom, t => t.MoveLeft, t => t.MoveRight, t => t.MoveUp, t => t.MoveDown,
            t => t.ZoomHint, t => t.BrushHint, t => t.RangeOf, t => t.Showing, t => t.ShowingAll, t => t.Selected, t => t.SelectionCleared,
        ];
        // A word that is the same in two languages.
        string[] same = ["es Panel"];
        var plain = new ChartTexts();
        foreach (var locale in KlyLocales.All)
        {
            Assert.Contains(locale.Code, Internal.PlotWords.Codes);
            if (locale.Code == "en") continue;
            var texts = Internal.PlotWords.Add(plain, locale.Code);
            foreach (var word in words)
            {
                string english = word(plain), own = word(texts);
                Assert.True(english != own || same.Contains($"{locale.Code} {own}"), $"{locale.Code}: {english}");
                for (var i = 0; i < 4; i++) Assert.Equal(english.Contains($"{{{i}}}", StringComparison.Ordinal), own.Contains($"{{{i}}}", StringComparison.Ordinal));
            }
        }
    }
}
