---
name: klyroo-charts
description: Composable charts for .NET, Blazor and .NET MAUI with Klyroo.Charts - one typed ChartDefinition of marks and scales, drawn by KlyPlot or exported as SVG.
---

# Klyroo.Charts Skill

- One simple line, area, bar, donut, funnel or scatter chart over a list: use `KlyChart` of Klyroo.UI. Several marks in one chart, heatmaps, histograms, box plots, waterfalls, radar, treemap, sankey, log scales or SVG export: use `KlyPlot` of this library.
- Setup: `AddKlyrooCharts()`, `@using Klyroo.Charts`, and `_content/Klyroo.Charts/klyroo-charts.css` after the Klyroo.UI stylesheets.
- A chart is `new ChartDefinition { Marks = [...], X = new() {...}, Y = new() {...}, Color = new() {...} }`. Marks come from the `Mark` factory (`LineY`, `AreaY`, `BarY`, `BarX`, `Dot`, `RectY`, `Rect`, `Cell`, `BoxY`, `BoxX`, `RuleY`, `RuleX`, `BandY`, `BandX`, `Link`, `Text`, `Pie`, `Radar`, `Treemap`, `Sankey`, `Custom`) and take their options with `with { ColorBy = ..., Label = ..., Arrange = ... }`. The order of the marks is the paint order.
- `BarX` takes the value first, then the category. Bars and areas with `ColorBy` stack unless `Arrange` says otherwise.
- Hold the definition in a field: an instance created in the markup is laid out again on every render. Replace it to change the data.
- Colors are tokens (`"chart-1"`, `"primary"`, `"warning"`) or `"#rrggbb"`. Anything else throws.
- Transforms: `ChartTransform.Bin`, `MovingAverage`, `LinearRegression`, `Density`, `Quantile`, `Waterfall`, `Fold`, `Downsample`. Downsample a line past a few thousand rows.
- Hiding series from the legend, `OnSelect` and the responsive width need an interactive render mode; the tooltip and the arrow keys do not.
- Test without a renderer: `chart.Render(600, 300, new() { Culture = CultureInfo.InvariantCulture })`, then read `Groups[i].Text`, `Description` or `Table`.
- Native .NET MAUI: `Klyroo.Charts.Maui.KlyPlot` takes the same definition (`PlotHeight`, `AccessibleName`, `Selected`).
