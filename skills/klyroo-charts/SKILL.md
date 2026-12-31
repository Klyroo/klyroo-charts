---
name: klyroo-charts
description: Composable charts for .NET, Blazor and .NET MAUI with Klyroo.Charts - one typed ChartDefinition of marks and scales, drawn by KlyPlot or exported as SVG.
---

# Klyroo.Charts Skill

- One simple line, area, bar, donut, funnel or scatter chart over a list: use `KlyChart`. Several marks in one chart, heatmaps, histograms, box plots, waterfalls, radar, treemap, sankey, log scales or SVG export: use `KlyPlot`. Both are in this library.
- Setup: `AddKlyrooCharts()`, `@using Klyroo.Charts`, and `_content/Klyroo.Charts/klyroo-charts.css` after the Klyroo.UI stylesheets.
- A chart is `new ChartDefinition { Marks = [...], X = new() {...}, Y = new() {...}, Color = new() {...} }`. Marks come from the `Mark` factory (`LineY`, `AreaY`, `BarY`, `BarX`, `Dot`, `RectY`, `Rect`, `Cell`, `BoxY`, `BoxX`, `RuleY`, `RuleX`, `BandY`, `BandX`, `Link`, `Text`, `Pie`, `Radar`, `Treemap`, `Sankey`, `Custom`) and take their options with `with { ColorBy = ..., Label = ..., Arrange = ... }`. The order of the marks is the paint order.
- Two units over one x: `Axis = ChartYAxis.Secondary` on a mark, and `Y2 = new() { Label = ... }` on the definition. Avoid it for two measures in the same unit.
- Small multiples: `FacetBy = r => r.Country` on a mark, and `Facet = new() { Columns = 3, SharedY = true, Label = "Country" }` on the definition. A mark without `FacetBy` is in every panel. Do not draw one `KlyPlot` per value.
- Zoom and selection: `Zoom = ChartAxes.X` and `Brush = ChartAxes.X` on the definition, `@bind-Viewport` and `@bind-Brush` on `KlyPlot`. Ranges are in values of the data: `new ChartViewport { X = new(from, to) }`. Keep `ZoomControls` unless the page has its own buttons.
- `BarX` takes the value first, then the category. Bars and areas with `ColorBy` stack unless `Arrange` says otherwise.
- Hold the definition in a field: an instance created in the markup is laid out again on every render. Replace it to change the data.
- Colors are tokens (`"chart-1"`, `"primary"`, `"warning"`) or `"#rrggbb"`. Anything else throws. The chart picks a vivid tone of each token by itself: do not lighten or darken them.
- The defaults are the finished look: no need to set `Radius`, `Width`, `Opacity` or `Fade`. A text over a bar or a tile takes `Over = "chart-1"` (the color under it) to be black or white. `Color = new() { Patterns = true }` adds textures and dashes, for print or for readers who need them. `<KlyPlot Animate="true">` is an entrance.
- Every option is drawn at https://charts.klyroo.xyz/mark-options/ and https://charts.klyroo.xyz/chart-options/.
- Transforms: `ChartTransform.Bin`, `MovingAverage`, `LinearRegression`, `Density`, `Quantile`, `Waterfall`, `Fold`, `Downsample`. Downsample a line past a few thousand rows.
- Hiding series from the legend, `OnSelect`, zoom, selection and the responsive width need an interactive render mode; the tooltip and the arrow keys do not.
- Test without a renderer: `chart.Render(600, 300, new() { Culture = CultureInfo.InvariantCulture })`, then read `Groups[i].Text`, `Description` or `Table`.
- Native .NET MAUI: `Klyroo.Charts.Maui.KlyPlot` takes the same definition (`PlotHeight`, `AccessibleName`, `Selected`).
