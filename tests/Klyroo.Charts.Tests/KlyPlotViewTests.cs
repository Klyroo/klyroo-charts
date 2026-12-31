using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Klyroo.Charts.Tests;

public class KlyPlotViewTests : BunitContext
{
    private static readonly ChartDefinition Plain = new() { Marks = [Mark.LineY(Enumerable.Range(0, 101), i => i, i => i % 7)], X = new() { Nice = false } };
    private static readonly ChartDefinition Zooms = Plain with { Zoom = ChartAxes.X };
    private static readonly ChartDefinition Brushes = Plain with { Brush = ChartAxes.X };

    public KlyPlotViewTests()
    {
        Services.AddKlyrooCharts();
        SetRendererInfo(new RendererInfo("Server", true));
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
    }

    private static JsonElement Payload(IRenderedComponent<KlyPlot> plot) => JsonDocument.Parse(plot.Find("kly-plot").GetAttribute("data-plot")!).RootElement;
    private static IElement Button(IRenderedComponent<KlyPlot> plot, string name) => plot.Find($"[data-slot=controls] [aria-label='{name}']");
    private static string? Said(IRenderedComponent<KlyPlot> plot) => plot.Find("[data-slot=view]").TextContent;

    [Fact]
    public async Task A_gesture_changes_what_shows_and_tells_the_app()
    {
        var views = new List<ChartViewport?>();
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Zooms).Add(c => c.ViewportChanged, v => views.Add(v)));
        Assert.Equal("x", plot.Find("kly-plot").GetAttribute("data-zoom"));
        Assert.False(plot.Find("kly-plot").HasAttribute("data-zoomed"));
        Assert.Equal(0, Payload(plot).GetProperty("z").GetProperty("x")[0].GetDouble());

        await plot.Find("kly-plot").TriggerEventAsync("onklyview", new KlyViewEventArgs { Left = 0.2, Right = 0.6, Request = 1 });
        Assert.Equal(20, views[^1]!.X!.From.Number, 0.5);
        Assert.Equal(60, views[^1]!.X!.To.Number, 0.5);
        Assert.True(plot.Find("kly-plot").HasAttribute("data-zoomed"));
        // The browser learns which request the drawing answers, and a screen reader hears the end of the gesture only.
        Assert.Equal(1, Payload(plot).GetProperty("n").GetInt32());
        Assert.Equal(0.2, Payload(plot).GetProperty("z").GetProperty("x")[0].GetDouble(), 0.01);
        Assert.Equal("", Said(plot));
        await plot.Find("kly-plot").TriggerEventAsync("onklyview", new KlyViewEventArgs { Left = 0.2, Right = 0.6, Request = 2, Done = true });
        Assert.Equal("Showing 20 to 60.", Said(plot));
        Assert.Single(views);
        Assert.Equal(2, Payload(plot).GetProperty("n").GetInt32());

        // Whatever the browser sends, the axis has the last word.
        await plot.Find("kly-plot").TriggerEventAsync("onklyview", new KlyViewEventArgs { Left = double.NaN, Right = 9, Request = 3 });
        await plot.Find("kly-plot").TriggerEventAsync("onklyview", new KlyViewEventArgs { Left = 0.9, Right = 0.1, Request = 4 });
        Assert.Single(views);
        await plot.Find("kly-plot").TriggerEventAsync("onklyview", new KlyViewEventArgs { Left = -5, Right = 7, Request = 5, Done = true });
        Assert.Null(views[^1]);
        Assert.Equal("Showing the whole chart.", Said(plot));
    }

    [Fact]
    public void The_buttons_do_it_without_a_gesture()
    {
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Zooms));
        Assert.Equal(["Move left", "Move right", "Zoom out", "Zoom in", "Reset zoom"], plot.FindAll("[data-slot=controls] button").Select(b => b.GetAttribute("aria-label")));
        // Not disabled: the button that stops working under the finger keeps the focus.
        Assert.Equal(["Zoom in"], plot.FindAll("[data-slot=controls] button").Where(b => !b.HasAttribute("aria-disabled")).Select(b => b.GetAttribute("aria-label")));
        Button(plot, "Zoom out").Click();
        Assert.False(plot.Find("kly-plot").HasAttribute("data-zoomed"));
        Button(plot, "Zoom in").Click();
        Assert.StartsWith("Showing 16", Said(plot));
        Button(plot, "Move right").Click();
        Assert.EndsWith("to 100.", Said(plot));
        Assert.True(Button(plot, "Move right").HasAttribute("aria-disabled"));
        Button(plot, "Reset zoom").Click();
        Assert.Equal("Showing the whole chart.", Said(plot));
        plot.Render(p => p.Add(c => c.ZoomControls, false));
        Assert.Empty(plot.FindAll("[data-slot=controls]"));
    }

    [Fact]
    public void The_app_decides_what_shows_and_a_render_for_another_reason_keeps_what_the_reader_did()
    {
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Zooms).Add(c => c.Viewport, new() { X = new(0, 40) }));
        Assert.Equal(0.4, Payload(plot).GetProperty("z").GetProperty("x")[1].GetDouble(), 0.01);
        Button(plot, "Reset zoom").Click();
        // Equal ranges are the same value, even in another object.
        plot.Render(p => p.Add(c => c.Viewport, new() { X = new(0, 40) }));
        Assert.Equal(1, Payload(plot).GetProperty("z").GetProperty("x")[1].GetDouble());
        plot.Render(p => p.Add(c => c.Viewport, new() { X = new(50, 60) }));
        Assert.Equal(0.5, Payload(plot).GetProperty("z").GetProperty("x")[0].GetDouble(), 0.01);
        plot.Render(p => p.Add(c => c.Viewport, null));
        Assert.Equal(0, Payload(plot).GetProperty("z").GetProperty("x")[0].GetDouble());
    }

    [Fact]
    public async Task A_selection_comes_in_values_of_the_data_and_clears()
    {
        var brushes = new List<ChartBrush?>();
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Brushes).Add(c => c.BrushChanged, b => brushes.Add(b)));
        Assert.Equal("x", plot.Find("kly-plot").GetAttribute("data-brush"));
        Assert.Empty(plot.FindAll("[data-slot=controls]"));
        Assert.Empty(plot.FindAll("[data-layer=brush]"));
        var sides = Payload(plot).GetProperty("b");
        double At(double share) => sides[0].GetDouble() + share * (sides[2].GetDouble() - sides[0].GetDouble());
        await plot.Find("kly-plot").TriggerEventAsync("onklybrush", new KlyBrushEventArgs { X1 = At(0.75), X2 = At(0.25), Y1 = 20, Y2 = 90, Request = 1 });
        Assert.Equal(25, brushes[^1]!.X!.From.Number, 0.5);
        Assert.Equal(75, brushes[^1]!.X!.To.Number, 0.5);
        Assert.Null(brushes[^1]!.Y);
        Assert.Single(plot.FindAll("[data-layer=brush]"));
        Assert.Equal("Selected 25 to 75.", Said(plot));
        await plot.Find("kly-plot").TriggerEventAsync("onklybrush", new KlyBrushEventArgs { Clear = true, Request = 2 });
        Assert.Null(brushes[^1]);
        Assert.Empty(plot.FindAll("[data-layer=brush]"));
        Assert.Equal("Selection cleared.", Said(plot));
        await plot.Find("kly-plot").TriggerEventAsync("onklybrush", new KlyBrushEventArgs { X1 = double.NaN, Request = 3 });
        Assert.Equal(2, brushes.Count);
    }

    [Fact]
    public void The_hint_says_the_keys_the_chart_has()
    {
        string Hint(ChartDefinition chart) => Render<KlyPlot>(p => p.Add(c => c.Definition, chart)).Find("[id$=-hint]").TextContent;
        Assert.DoesNotContain("zoom", Hint(Plain));
        Assert.Contains("Plus and minus zoom", Hint(Zooms));
        Assert.DoesNotContain("Shift", Hint(Zooms));
        Assert.Contains("Shift with an arrow key", Hint(Brushes));
    }

    [Fact]
    public void A_chart_without_the_options_has_the_markup_it_had()
    {
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Plain));
        Assert.DoesNotContain(plot.Find("kly-plot").Attributes, a => a.Name is "data-zoom" or "data-brush" or "data-zoomed" or "data-touch");
        Assert.Empty(plot.FindAll("[data-slot=controls], [data-slot=view], [data-move], [data-tick], [data-selection]"));
        Assert.DoesNotContain("select-none", plot.Find("svg").GetAttribute("class"));
        foreach (var key in new[] { "n", "z", "s", "k" }) Assert.False(Payload(plot).TryGetProperty(key, out _));
    }

    [Fact]
    public void A_static_page_draws_the_part_asked_for_and_offers_nothing_that_needs_a_browser()
    {
        SetRendererInfo(new RendererInfo("Static", false));
        var plot = Render<KlyPlot>(p => p.Add(c => c.Definition, Zooms with { Brush = ChartAxes.X }).Add(c => c.Viewport, new() { X = new(20, 60) }).Add(c => c.Brush, new() { X = new(30, 40) }));
        Assert.Single(plot.FindAll("[data-layer=brush]"));
        Assert.Empty(plot.FindAll("[data-slot=controls]"));
        Assert.False(plot.Find("kly-plot").HasAttribute("data-zoom"));
        Assert.False(Payload(plot).TryGetProperty("z", out _));
        Assert.Contains(plot.FindAll("[data-layer=axes] text"), t => t.TextContent == "60");
        Assert.DoesNotContain(plot.FindAll("[data-layer=axes] text"), t => t.TextContent == "100");
        Assert.Equal(102, plot.FindAll("table tr").Count);
    }
}
