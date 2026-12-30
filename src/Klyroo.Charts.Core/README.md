# Klyroo.Charts.Core

The headless part of [Klyroo.Charts](https://github.com/klyroo/klyroo-charts): chart definitions, scales, layout, transforms and SVG export. It has no dependency and no reflection, and runs in console apps, workers, minimal APIs and tests. Use the `Klyroo.Charts` package for the Blazor component.

## Install

```bash
dotnet add package Klyroo.Charts.Core --prerelease
```

## Use

```csharp
using Klyroo.Charts;

var chart = new ChartDefinition
{
    Marks = [Mark.LineY(readings, r => r.Time, r => r.Celsius), Mark.RuleY(30, "Limit")],
    Y = new() { Label = "°C" },
};

var scene = chart.Render(800, 400);
Console.WriteLine(scene.Description);
File.WriteAllText("readings.svg", ChartSvg.Write(scene, ChartSvgTheme.Dark));
```

See the [guides](https://github.com/klyroo/klyroo-charts/blob/main/docs/guides.md) for every kind of chart.
