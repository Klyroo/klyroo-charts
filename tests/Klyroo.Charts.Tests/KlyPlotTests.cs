using System.Text.Json;
using Bunit;
using Klyroo.UI;
using Klyroo.UI.Theming;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Charts.Tests;

public class KlyPlotTests : BunitContext
{
    private sealed record Row(string Month, string Site, double Value);
    private static readonly Row[] Rows = [new("Jan", "A", 10), new("Jan", "B", 30), new("Feb", "A", 20), new("Feb", "B", 5)];
    private static readonly ChartDefinition Bars = new() { Marks = [Mark.BarY(Rows, r => r.Month, r => r.Value) with { ColorBy = r => r.Site }] };

    public KlyPlotTests()
    {
        Services.AddKlyrooCharts(o => o.Plot.Slot("legend", "from-options"));
        SetRendererInfo(new RendererInfo("Server", true));
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
    }

    [Fact]
    public void Draws_the_chart_with_a_name_a_table_and_theme_colors()
    {
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Bars));
        Assert.Equal(4, plot.FindAll("[data-layer] [data-point]").Count);
        Assert.StartsWith("Bar chart with 2 data points", plot.Find("[data-slot=plot]").GetAttribute("aria-label"));
        Assert.Equal(2, plot.FindAll("tbody tr").Count);
        Assert.Contains("from-options", plot.Find("[data-slot=legend]").ClassName);
        Assert.Equal("chart-1", plot.Find("[data-point='0']").GetAttribute("data-color"));
        Assert.Equal("var(--kly-plot-color)", plot.Find("[data-point='0']").GetAttribute("fill"));
        Assert.Empty(plot.FindAll("pattern"));
        Assert.DoesNotContain("style=", plot.Markup);
    }

    [Fact]
    public void Patterns_for_the_whole_app_draw_textures()
    {
        Services.AddKlyrooCharts(o => o.Patterns = true);
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Bars));
        // The second series has a texture whose pattern is in the drawing.
        var fill = plot.FindAll("[data-layer] [data-point]").Select(r => r.GetAttribute("fill")!).First(f => f.StartsWith("url(#", StringComparison.Ordinal));
        Assert.NotNull(plot.Find("pattern#" + fill[5..^1]));
        Assert.DoesNotContain("style=", plot.Markup);
    }

    [Fact]
    public void A_gradient_is_in_the_drawing_that_uses_it()
    {
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, new ChartDefinition { Marks = [Mark.AreaY(Rows.Where(r => r.Site == "A"), r => r.Month, r => r.Value)] }));
        var fill = plot.FindAll("[data-mark] path").Select(e => e.GetAttribute("fill") ?? "").First(f => f.StartsWith("url(#", StringComparison.Ordinal));
        Assert.NotNull(plot.Find("linearGradient#" + fill[5..^1]));
        Assert.DoesNotContain("style=", plot.Markup);
    }

    [Fact]
    public void The_entrance_is_a_choice_and_follows_the_axes()
    {
        Assert.False(Render<KlyPlot>(p => p.Add(c => c.Definition, Bars)).Find("kly-plot").HasAttribute("data-animate"));
        Assert.Equal("wipe", Render<KlyPlot>(p => p.Add(c => c.Definition, Bars).Add(c => c.Animate, true)).Find("kly-plot").GetAttribute("data-animate"));
        var pie = new ChartDefinition { Marks = [Mark.Pie(Rows[..2], r => r.Site, r => r.Value)] };
        Assert.Equal("grow", Render<KlyPlot>(p => p.Add(c => c.Definition, pie).Add(c => c.Animate, true)).Find("kly-plot").GetAttribute("data-animate"));
    }

    [Fact]
    public void The_browser_gets_the_texts_and_places_of_the_scene()
    {
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Bars).Add(c => c.Width, 700));
        using var data = JsonDocument.Parse(plot.Find("kly-plot").GetAttribute("data-plot")!);
        var scene = Bars.Render(700, 320);
        Assert.Equal("x", data.RootElement.GetProperty("f").GetString());
        var group = data.RootElement.GetProperty("g")[1];
        Assert.Equal("Feb", group.GetProperty("t").GetString());
        Assert.Equal("20", group.GetProperty("r")[0][1].GetString());
        Assert.Equal(scene.Groups[1].X, group.GetProperty("x").GetDouble(), 1);
        Assert.Equal(4, group.GetProperty("p")[0].GetProperty("h").GetArrayLength());
    }

    [Fact]
    public void A_click_in_the_legend_hides_the_series()
    {
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Bars));
        var button = plot.FindAll("[data-slot=legend] button")[0];
        Assert.Equal("true", button.GetAttribute("aria-pressed"));
        button.Click();
        Assert.Equal(2, plot.FindAll("[data-layer] [data-point]").Count);
        Assert.Equal("false", plot.FindAll("[data-slot=legend] button")[0].GetAttribute("aria-pressed"));
        plot.FindAll("[data-slot=legend] button")[1].Click();
        Assert.Empty(plot.FindAll("[data-layer] [data-point]"));
        Assert.Empty(plot.FindAll("[data-slot=empty]"));
        plot.FindAll("[data-slot=legend] button")[0].Click();
        Assert.Equal(2, plot.FindAll("[data-layer] [data-point]").Count);
    }

    [Fact]
    public void Static_rendering_has_no_dead_buttons()
    {
        SetRendererInfo(new RendererInfo("Static", false));
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Bars).Add(c => c.OnSelect, _ => { }));
        Assert.Empty(plot.FindAll("button"));
        Assert.False(plot.Find("kly-plot").HasAttribute("data-selectable"));
        // The tooltip and the arrow keys are of the browser: they work there too.
        Assert.Equal("0", plot.Find("[data-slot=plot]").GetAttribute("tabindex"));
    }

    [Fact]
    public async Task A_pick_gives_the_group_the_value_and_the_row()
    {
        ChartSelection? picked = null;
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Bars).Add(c => c.OnSelect, s => picked = s));
        await plot.Find("kly-plot").TriggerEventAsync("onklypick", new KlyPickEventArgs { Row = 1, Series = 1 });
        Assert.Same(Rows[3], picked!.Row<Row>());
        await plot.Find("kly-plot").TriggerEventAsync("onklypick", new KlyPickEventArgs { Row = 0, Series = -1 });
        Assert.Null(picked.Point);
        Assert.Equal("Jan", picked.Group.Title);
        picked = null;
        // What the browser sends is not trusted.
        await plot.Find("kly-plot").TriggerEventAsync("onklypick", new KlyPickEventArgs { Row = 99, Series = 0 });
        Assert.Null(picked);
    }

    [Fact]
    public async Task The_width_of_the_browser_lays_the_chart_out_again_within_limits()
    {
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Bars));
        Assert.Equal("0 0 640 320", plot.Find("[data-slot=plot] > svg").GetAttribute("viewBox"));
        await plot.Find("kly-plot").TriggerEventAsync("onklyresize", new KlyResizeEventArgs { Width = 900 });
        Assert.Equal("0 0 900 320", plot.Find("[data-slot=plot] > svg").GetAttribute("viewBox"));
        await plot.Find("kly-plot").TriggerEventAsync("onklyresize", new KlyResizeEventArgs { Width = int.MaxValue });
        Assert.Equal("0 0 8192 320", plot.Find("[data-slot=plot] > svg").GetAttribute("viewBox"));
        await plot.Find("kly-plot").TriggerEventAsync("onklyresize", new KlyResizeEventArgs { Width = -5 });
        Assert.Equal("0 0 160 320", plot.Find("[data-slot=plot] > svg").GetAttribute("viewBox"));
    }

    [Fact]
    public void The_texts_are_in_the_language_of_the_page()
    {
        var plot = Render<CascadingValue<KlyLocale>>(p => p.Add(c => c.Value, KlyLocales.All.First(l => l.Code == "fr")).AddChildContent<KlyPlot>(c => c.Add(k => k.Definition, new ChartDefinition())));
        Assert.DoesNotContain("No data", plot.Find("[data-slot=empty]").TextContent);
        var bars = Render<CascadingValue<KlyLocale>>(p => p.Add(c => c.Value, KlyLocales.All.First(l => l.Code == "fr")).AddChildContent<KlyPlot>(c => c.Add(k => k.Definition, Bars)));
        Assert.DoesNotContain("data points", bars.Find("[data-slot=plot]").GetAttribute("aria-label"));
    }

    [Fact]
    public void Text_from_the_data_is_never_markup()
    {
        var evil = new ChartDefinition { Marks = [Mark.BarY(new[] { "<img src=x onerror=alert(1)>" }, r => r, _ => 1) with { ColorBy = r => r }], Legend = true };
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, evil));
        Assert.Empty(plot.FindAll("img"));
    }

    [Fact]
    public void Every_slot_can_be_overridden()
    {
        var overrides = (IKlySlotOverrides)new KlyPlotUi { Root = "x-root", Svg = "x-svg", ScaleSteps = "x-steps" };
        foreach (var slot in new KlyrooChartsOptions().Plot.Slots.Keys.Where(s => s != "status"))
        {
            Assert.NotNull(typeof(KlyPlotUi).GetProperty(char.ToUpperInvariant(slot[0]) + slot[1..]));
        }
        Assert.Equal("x-steps", overrides.For("scaleSteps"));
        // Each property reaches its own slot.
        foreach (var slot in new KlyrooChartsOptions().Plot.Slots.Keys.Where(s => s != "status"))
        {
            var ui = new KlyPlotUi();
            typeof(KlyPlotUi).GetProperty(char.ToUpperInvariant(slot[0]) + slot[1..])!.SetValue(ui, "x-" + slot);
            Assert.Equal("x-" + slot, ((IKlySlotOverrides)ui).For(slot));
        }
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Bars).Add(c => c.Ui, new KlyPlotUi { Svg = "x-svg" }).Add(c => c.Class, "x-class"));
        Assert.Contains("x-svg", plot.Find("[data-slot=plot] > svg").ClassName);
        Assert.Contains("x-class", plot.Find("kly-plot").ClassName);
    }

    [Fact]
    public void Options_registered_by_hand_are_refused()
    {
        var services = new ServiceCollection().AddSingleton(new KlyrooChartsOptions());
        Assert.Throws<InvalidOperationException>(() => services.AddKlyrooCharts());
    }

    [Fact]
    public void The_stylesheet_has_the_classes_of_the_theme()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "Klyroo.Charts.slnx"))) root = Path.GetDirectoryName(root)!;
        var css = File.ReadAllText(Path.Combine(root, "src/Klyroo.Charts/wwwroot/klyroo-charts.css"));
        foreach (var name in new[] { "touch-pan-y", "min-h-6", "h-3", "tabular-nums" }) Assert.Contains("." + name, css);
    }
}
