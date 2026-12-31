# Getting started

In this tutorial you describe a chart, read what it says in a console app, then show it on a Blazor page and add a second mark to it.

## 1. Describe a chart

Add `Klyroo.Charts.Core` to any .NET 10 or .NET 11 project:

```bash
dotnet add package Klyroo.Charts.Core --prerelease
```

```csharp
using Klyroo.Charts;

Sale[] sales =
[
    new("Jan", "Europe", 21_300), new("Jan", "Asia", 8_300),
    new("Feb", "Europe", 24_100), new("Feb", "Asia", 11_600),
    new("Mar", "Europe", 26_800), new("Mar", "Asia", 14_900),
];

var chart = new ChartDefinition
{
    Marks = [Mark.BarY(sales, s => s.Month, s => s.Revenue) with { ColorBy = s => s.Region }],
    Y = new() { Label = "Revenue", Format = "C0" },
};

record Sale(string Month, string Region, decimal Revenue);
```

`Mark.BarY` takes the rows, then a lambda for each axis. `ColorBy` splits the bars into series. You said nothing about the axes but a label and a format: the texts gave a band per month, and the amounts a scale from zero.

## 2. Read it without a page

A definition has no size. `Render` lays it out for one, and gives a scene:

```csharp
var scene = chart.Render(640, 320);
Console.WriteLine(scene.Description);
Console.WriteLine(scene.Groups[0].Text);
File.WriteAllText("sales.svg", ChartSvg.Write(scene));
```

The description is what a screen reader says, a group is what one tooltip says, and `sales.svg` opens in any browser. A unit test can check all three.

## 3. Show it on a page

In a Blazor app where Klyroo.UI is set up, add the component package:

```bash
dotnet add package Klyroo.Charts --prerelease
```

Register it in `Program.cs`, and in the `.Client` project when you use WebAssembly or Auto:

```csharp
builder.Services.AddKlyrooCharts();
```

Add `@using Klyroo.Charts` to `_Imports.razor`, and the stylesheet to the `<head>`, after those of Klyroo.UI:

```razor
<link rel="stylesheet" href="@Assets["_content/Klyroo.Charts/klyroo-charts.css"]" />
```

Then the page:

```razor
@page "/sales"
@rendermode InteractiveServer

<KlyPlot Definition="_chart" AriaLabel="Revenue by region" Table="KlyChartTable.Toggle" />

@code {
    private static readonly Sale[] Sales =
    [
        new("Jan", "Europe", 21_300), new("Jan", "Asia", 8_300),
        new("Feb", "Europe", 24_100), new("Feb", "Asia", 11_600),
        new("Mar", "Europe", 26_800), new("Mar", "Asia", 14_900),
    ];

    private readonly ChartDefinition _chart = new()
    {
        Marks = [Mark.BarY(Sales, s => s.Month, s => s.Revenue) with { ColorBy = s => s.Region }],
        Y = new() { Label = "Revenue", Format = "C0" },
    };

    private sealed record Sale(string Month, string Region, decimal Revenue);
}
```

Point at a month, or press Tab and then the arrow keys. Click a name in the legend to hide it.

## 4. Add a mark

A target is one more mark. The axis makes room for it, and the description names it:

```csharp plot="PlotBarStacked"
Marks =
[
    Mark.BarY(Sales, s => s.Month, s => s.Revenue) with { ColorBy = s => s.Region },
    Mark.RuleY(45_000, "Target"),
],
```

## Next steps

- [Chart examples](examples.md): 73 charts to start from, with their code.
- [Guides](guides.md): a recipe for each kind of chart.
- [Options of the marks](mark-options.md) and [options of the chart](chart-options.md): each option drawn beside its other values.
- [Concepts](concepts.md): how a definition becomes a drawing.
