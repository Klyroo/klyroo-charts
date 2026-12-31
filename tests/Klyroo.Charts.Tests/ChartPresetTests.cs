using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Charts.Tests;

public sealed class ChartPresetTests : BunitContext
{
    private sealed record Step(string Name, double Value);

    [Theory]
    [InlineData(KlyChartType.Bar)]
    [InlineData(KlyChartType.Area)]
    [InlineData(KlyChartType.Line)]
    [InlineData(KlyChartType.Scatter)]
    [InlineData(KlyChartType.Donut)]
    [InlineData(KlyChartType.Funnel)]
    public void Presets_use_the_plot_and_preserve_rows(KlyChartType kind)
    {
        Services.AddKlyrooCharts();
        SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("Server", true));
        var chart = Render<KlyChart<Step, string>>(p => p
            .Add(c => c.Type, kind)
            .Add(c => c.Data, [new Step("January", 10), new Step("February", 5)])
            .Add(c => c.Index, s => s.Name)
            .Add(c => c.Categories, [new KlyChartCategory<Step>("Sales", s => s.Value)])
            .Add(c => c.AriaLabel, "Sales by month")
            .Add(c => c.Table, KlyChartTable.Toggle));
        Assert.Single(chart.FindComponents<KlyPlot>());
        Assert.Contains("Sales by month", chart.Markup);
        Assert.Equal(2, chart.FindAll("tbody tr").Count);
        Assert.Contains("January", chart.Find("tbody").TextContent);
        Assert.Contains("February", chart.Find("tbody").TextContent);
    }
}
