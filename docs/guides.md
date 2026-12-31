# Guides

Each recipe is a `ChartDefinition`. Show it with `<KlyPlot Definition="chart" />` in Blazor, with [`KlyPlot` of Klyroo.Charts.Maui](../src/Klyroo.Charts.Maui/README.md) in a native app, or with `ChartSvg.Write` in a file. The options of a mark are set with `with { … }`.

Under each chart, a link leads to its whole code, and [options of the marks](mark-options.md) and [options of the chart](chart-options.md) draw every option beside its other values.

## Lines, areas and time

### Plot values over time

A date gives a time axis: a missing day leaves a gap of its size, and the ticks fall on whole days, weeks or months.

```csharp plot="OptionScaleTime"
var chart = new ChartDefinition
{
    Marks = [Mark.LineY(prices, p => p.Day, p => p.Close) with { ColorBy = p => p.Symbol, Curve = ChartCurve.Monotone }],
    Y = new() { Label = "Close", Format = "C0" },
};
```

A null or a `NaN` breaks the line. Rows are joined in the order of the axis; set `Sort = false` to join them in the order of the data.

### Show a range behind a line

`From` gives an area a lower side, so it is a band and not a stack:

```csharp plot="PlotAreaRange"
var chart = new ChartDefinition
{
    Marks =
    [
        Mark.AreaY(forecast, f => f.Day, f => f.High) with { From = f => f.Low, Label = "Range", Line = false },
        Mark.LineY(forecast, f => f.Day, f => f.Expected) with { Label = "Forecast" },
    ],
};
```

### Smooth a noisy series

```csharp plot="PlotLineMoving"
var mean = ChartTransform.MovingAverage(prices, p => p.Close, 14);
var chart = new ChartDefinition
{
    Marks =
    [
        Mark.LineY(prices, p => p.Day, p => p.Close) with { Label = "Price", Width = 1, Color = ChartColor.Muted },
        Mark.LineY(mean, m => m.Row.Day, m => m.Mean) with { Label = "14-day mean" },
    ],
};
```

## Bars and parts of a whole

### Stack, group or compare shares

Bars with a `ColorBy` stack. `Arrange` changes that: `ChartArrange.Group` puts them side by side, `Normalize` makes every bar 100 %, `Center` spreads areas around a middle line, and `Overlap` draws them over one another.

```csharp plot="OptionBarArrange"
var chart = new ChartDefinition
{
    Marks = [Mark.BarY(sales, s => s.Month, s => s.Revenue) with { ColorBy = s => s.Region, Arrange = ChartArrange.Normalize }],
};
```

### Rank long names

`BarX` takes the value first, then the category. Long names fit beside the bars:

```csharp plot="PlotBarHorizontal"
var chart = new ChartDefinition { Marks = [Mark.BarX(teams, t => t.Spend, t => t.Name)] };
```

### Show a donut with its total

```csharp plot="PlotDonut"
var chart = new ChartDefinition
{
    Marks = [Mark.Pie(browsers, b => b.Name, b => b.Visits) with { InnerRadius = 0.6, Center = "12.4K", CenterLabel = "visits" }],
};
```

### Explain a change with a waterfall

```csharp plot="PlotBarWaterfall"
var steps = ChartTransform.Waterfall(changes, c => c.Name, c => c.Amount, "Total");
var chart = new ChartDefinition
{
    Marks = [Mark.BarY(steps, s => s.Name, s => s.To) with { From = s => s.From, ColorBy = s => s.Kind.ToString() }],
};
```

### Fill an area by size

`Mark.Treemap` draws a tile per row. With `ColorBy`, the tiles of a group stay together.

```csharp plot="PlotTreemap"
var chart = new ChartDefinition { Marks = [Mark.Treemap(files, f => f.Name, f => f.Bytes) with { ColorBy = f => f.Folder }] };
```

## Relations and distributions

### Show the relation between two measures

```csharp plot="PlotRegression"
var fit = ChartTransform.LinearRegression(products, p => p.Price, p => p.Sold);
var chart = new ChartDefinition
{
    Marks =
    [
        Mark.Dot(products, p => p.Price, p => p.Sold) with { ColorBy = p => p.Family, Size = p => p.Margin, SizeLabel = "Margin", Detail = p => p.Name },
        Mark.LineY(fit?.Points ?? [], p => p.X, p => p.Y) with { Label = "Trend", Color = ChartColor.Neutral, Focusable = false },
    ],
    X = new() { Label = "Price" },
    Y = new() { Label = "Sold" },
};
```

### Show how values spread

A histogram is a transform and a mark:

```csharp plot="PlotHistogram"
var bins = ChartTransform.Bin(requests, r => r.Milliseconds);
var chart = new ChartDefinition { Marks = [Mark.RectY(bins, b => b.From, b => b.To, b => b.Count)] };
```

`Mark.BoxY` compares the spread of several categories. Give it every value; it finds the quartiles:

```csharp plot="PlotBox"
var chart = new ChartDefinition { Marks = [Mark.BoxY(requests, r => r.Service, r => r.Milliseconds)] };
```

### Compare two categories at once

`Mark.Cell` draws a heatmap. A number as color gives a scale of colors with its own legend; `Middle` makes it diverge:

```csharp plot="PlotHeatmapDiverging"
var chart = new ChartDefinition
{
    Marks = [Mark.Cell(visits, v => v.Hour, v => v.Day, v => v.Change) with { ShowValue = true }],
    Color = new() { Middle = 0, Label = "Change" },
};
```

### Compare profiles

```csharp plot="PlotRadar"
var chart = new ChartDefinition { Marks = [Mark.Radar(scores, s => s.Skill, s => s.Score) with { ColorBy = s => s.Player }] };
```

### Follow a flow

```csharp plot="PlotSankey"
var chart = new ChartDefinition { Marks = [Mark.Sankey(flows, f => f.Source, f => f.Target, f => f.Amount)] };
```

Flows that go round in a circle throw an `InvalidOperationException`: they have no order to draw.

## Annotations

### Mark a target, a range or a date

```csharp plot="PlotTarget"
var chart = new ChartDefinition
{
    Marks =
    [
        Mark.BandX(new DateTime(2026, 10, 10), new DateTime(2026, 10, 20), "Sale"),
        Mark.LineY(prices, p => p.Day, p => p.Close),
        Mark.RuleY(100, "Target"),
    ],
};
```

The order is the paint order: the band is behind the line, and the target over it. The description of the chart names all three.

### Draw something of your own

`Mark.Custom` gives you the place of the chart and its scales, and takes lines, rectangles, paths and texts that every renderer draws. The `ChartFrame` it receives has the sides of the plot, `X` and `Y` to place a value (null when the axis has no place for it) and the width of a band. Name the values it needs in `XValues` and `YValues` so that the axes make room for them:

```csharp plot="PlotNote"
var note = Mark.Custom(frame =>
[
    new ChartTextNode("Release", frame.X(3) ?? frame.Left, frame.Top + 10) { Strong = true, Color = ChartColor.Text },
]) with { XValues = [3] };
```

Return a `ChartLineNode`, a `ChartRectNode`, a `ChartTextNode` (a `ChartAnchor` says which end of the text is at the position) or a `ChartPathNode`. The last one takes a `ChartPath`, an outline you write with `MoveTo`, `LineTo`, `CurveTo`, `Arc` and `Close`. All but the text are painted by a `ChartStyle`: fill, gradient, stroke, dash and texture.

## Axes and colors

### Choose a scale

`X` and `Y` take a `ChartAxis`. `Scale` is worked out from the data unless you set it: `Log`, `Sqrt` and `Symlog` spread small values out.

```csharp plot="PlotLog"
var chart = new ChartDefinition
{
    Marks = [Mark.LineY(cases, c => c.Day, c => c.Count)],
    Y = new() { Scale = ChartScale.Log, Label = "Cases" },
};
```

`Min`, `Max`, `Zero`, `Nice`, `Reverse`, `Ticks`, `Grid` and `Domain` cover the rest. A log scale has no place for zero: use `Symlog` when the data has some.

### Format values

`Format` is a .NET format string, in the culture of the page. `Formatter` is a function, for units:

```csharp plot="OptionFormatter"
Y = new() { Formatter = (value, culture) => value.ToText("0.#", culture) + " km/h" }
```

It writes the ticks, the tooltip, the table and the description, so they never disagree.

### Choose colors

A color is a token of the theme or a hex value. A token follows the dark mode; a hex value does not.

```csharp plot="OptionPalette"
Color = new() { Domain = ["Europe", "Asia"], Palette = ["chart-2", "warning"] }
```

`Domain` fixes which color a series has, whatever the data of the day holds.

### Restyle the component

Every part of `KlyPlot` is a slot. Change it for the app in `AddKlyrooCharts`, whose `KlyrooChartsOptions` hold the classes in `Plot`, or for one chart with `Ui`, a `KlyPlotUi` with a property per slot:

```csharp plot="OptionUi"
builder.Services.AddKlyrooCharts(options => options.Plot.Slot("legend", "justify-start"));
```

```razor
<KlyPlot Definition="_chart" Ui="@(new() { Legend = "justify-start" })" />
```

## Interaction

### React to a click

`OnSelect` receives what was picked with the pointer, or with Enter:

```razor
<KlyPlot Definition="_chart" OnSelect="Open" />

@code {
    private void Open(ChartSelection selection)
    {
        if (selection.Row<Sale>() is { } sale) Navigation.NavigateTo($"/regions/{sale.Region}");
    }
}
```

In a chart with several series, the keyboard picks a whole column: `Point` is then null, and `Row<T>()` gives the row of its first value. Read `Group.Points` when you need all of them.

### Change what the pointer finds

`Focus = ChartFocus.X` gathers every value at one position in a tooltip, and `ChartFocus.Nearest` finds one item. `ChartFocus.None` removes the tooltip and the arrow keys: the description and the table stay.

```csharp plot="OptionFocus"
var chart = new ChartDefinition { Marks = [Mark.Dot(points, p => p.X, p => p.Y)], Focus = ChartFocus.Nearest };
```

### Update the data

Give `KlyPlot` another definition. It is immutable, so `with` keeps the rest:

```csharp
_chart = _chart with { Marks = [Mark.LineY(newRows, r => r.Day, r => r.Close)] };
```

## Large data

An SVG has one element per bar or dot, and the page has a table with every row. Past a few thousand values, reduce the data first. `Downsample` keeps the shape of a line, its ends and its peaks:

```csharp plot="PlotTime"
var drawn = ChartTransform.Downsample(readings, r => r.Time, r => r.Value, 800);
var chart = new ChartDefinition { Marks = [Mark.LineY(drawn, r => r.Time, r => r.Value)] };
```

For dots, use `ChartTransform.Bin` or a heatmap: thousands of dots over one another say less than their count.

## Export a chart

`ChartSvg.Write` makes a file with its colors in it, with no component and no browser:

```csharp plot="OptionSvgTheme"
var theme = ChartSvgTheme.Light.With("chart-1", "#0f766e");
var svg = ChartSvg.Write(chart.Render(800, 400), theme, "Revenue by region");
```

The texts of the data are escaped. The export uses the default colors of Klyroo.UI: a theme of your own does not reach it, so give it your brand colors with `With`.

## Test a chart

A definition is data, so a test needs no renderer:

```csharp
var scene = chart.Render(600, 300, new() { Culture = CultureInfo.InvariantCulture });
Assert.Equal("Feb: Europe 24,100, Asia 11,600", scene.Groups[1].Text);
```

Set the culture in a test: without it the texts follow the machine.
