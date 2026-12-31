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

## One chart from a list of rows

`KlyChart` maps a list of rows to a line, area, bar, donut, funnel or scatter chart, and draws it with `KlyPlot`. Use it when one preset is enough, and `KlyPlot` with a `ChartDefinition` for anything else on this page.

### React to a click on a KlyChart

Goal: drill down when the user picks a bar, a point or a slice.

`KlyChart.OnSelect` is raised by a click on a bar, a point of a line or area chart or a donut slice, and by Enter or Space on the row the arrow keys have moved the focus to. Only a chart with a handler is clickable: it gets a pointer cursor, and its keyboard hint says that Enter selects.

```razor
<KlyChart TItem="Sale" TIndex="string" Data="_sales" Index="@(s => s.Month)" Categories="_categories" Type="KlyChartType.Bar" OnSelect="Pick" />

@code {
    private void Pick(KlyChartSelectEventArgs<Sale, string> pick) => Filter = $"{pick.Index}: {pick.SeriesKey} = {pick.Value}";
}
```

`KlyChart<TItem, TIndex>` has two type arguments: the row type and the type of the x value that `Index` returns (a `string`, a `DateOnly`, a number). Blazor infers both from `Data` and `Index`, so you can leave `TItem` and `TIndex` out when you have no handler. A handler written as a method group, as above, needs them spelled out because Blazor cannot infer through it; with inferred types write the handler as a lambda that names the argument type: `OnSelect="@((KlyChartSelectEventArgs<Sale, DateOnly> pick) => Pick(pick))"`.

The arguments carry the position of the row (`Row`), its `Index` (the x value, typed as `TIndex`), the `SeriesKey` and `SeriesIndex` of the series that was picked, its `Value` (null for a gap) and the row `Item`. A click on a bar reports the bar under the pointer, a click on a line or area chart the series whose point is nearest the pointer, a slice the single category; from the keyboard, with several series, no series is named (`SeriesIndex` is -1, `SeriesKey` and `Value` are null) and your handler chooses from `Item`, while a chart with one series always names it. Enter and Space select the row the arrow keys are on, not the one the pointer hovers. The pick is reported by the browser, so it needs an interactive render, and it needs `Tooltip` (the default), since the row of the keyboard is the highlighted one.

### Place the rows of a KlyChart in time

Goal: draw readings at their date and time, so a missing day shows as a gap instead of being squeezed out.

By default `KlyChart` gives every row an even slot, in the order of the data, whatever its index. `IndexScale="KlyChartIndexScale.Time"` places each row of a line, area or bar chart at its date and time instead: the index is a `DateTime`, `DateTimeOffset` or `DateOnly` (nullable or not).

```razor
<KlyChart Data="_readings" Index="@(r => r.At)" Categories="_categories" IndexScale="KlyChartIndexScale.Time" TimeGap="TimeSpan.FromHours(1)" />
```

- The ticks fall on whole seconds, minutes, hours, days, weeks (from the first day of the week of the culture), months or years, about one every 100 pixels, and are labeled in the patterns of the culture of the chart: `9:00 AM`, `Mar 2` (`2 mars` in French), `Oct 2025` then `Nov`. A tick at midnight on an axis of hours names the day. `IndexFormat` replaces those labels, and the tooltip and the table name the time of day when a value has one.
- Rows are joined from the earliest to the latest, whatever their order in the data, and the table lists them in that order. A row whose index is null is left out of the drawing and stays in the table. A `DateTimeOffset` is placed at its instant, read in the offset of the first value.
- `TimeGap` breaks a line or an area where two neighbors are farther apart than it, as a missing value does, so an outage reads as a hole. Without it every neighbor is joined.
- Bars are as wide as the two closest rows allow, so the first and the last bar fit.
- `KlyChartIndexScale.Linear` does the same with a number as the index, on nice ticks.

An index that the scale cannot place (a `string` with `Time`) keeps the even slots.

### Draw a scatter chart with a KlyChart

Goal: plot one measure against another, such as the consumption of cars against their weight, with a third as the size of the marks.

`Type="KlyChartType.Scatter"` draws one mark per value: across at the index of its row, up at its value. The index is placed by its number, or by its date and time (the `IndexScale` it gets by default; any other index keeps even slots), the value axis fits the values without starting at zero, and the grid runs both ways. Each category is a series with marks of its own shape (circle, square, triangle, diamond) as well as its color. A `Size` on a category turns its marks into bubbles: the area grows with the size, from a third of the largest bubble for the smallest size to the largest one.

```razor
<KlyChart Type="KlyChartType.Scatter" Data="_cars" Index="@(c => c.Weight)" XLabel="Weight (t)" YLabel="Miles per gallon"
          Categories="@([new KlyChartCategory<Car>("mpg", c => c.Mpg) { Label = "Consumption", Size = c => c.Horsepower }])" />
```

The tooltip names the axis (`Weight (t): 3.1`) and gives the value and the size, the data table has a column for the size (`Size of Consumption`), and the arrow keys go through the marks from left to right. `OnSelect` reports the mark that was clicked, its series and its value. A row may leave a series empty (a null value): give each series its own rows to plot series measured at different points.

Every mark is an element of the page, with a hit area and a tip. The chart draws all of them, so for thousands of points sample the data first (keep every n-th row, or aggregate into bins): Largest-Triangle-Three-Buckets, which suits a line, does not apply to a cloud of points.

### Add references to a KlyChart

Goal: draw a target line, a normal range or a release date over the data, as Recharts' `ReferenceLine` and `ReferenceArea` or the thresholds of a Grafana panel do.

`References` takes lines and bands of the value axis, `IndexReferences` lines and bands of the index axis. A band is drawn behind the series and a line, dashed, over them, each with its label at the end, in the neutral color unless it has its own `Color`.

```razor
<KlyChart Data="_readings" Index="@(r => r.At)" Categories="_categories" IndexScale="KlyChartIndexScale.Time"
          References="@([new KlyChartReference(250, "Target"), new KlyChartReference(90, 140, "Normal") { Color = KlyColor.Success }])"
          IndexReferences="@([new KlyChartIndexReference<DateTime>(new DateTime(2026, 3, 9), "Release")])" />
```

- The value axis stretches to include every value reference, so a target above every value is still drawn. An index reference on an axis placed by value (`IndexScale`, or a scatter chart) stretches that axis too; on a category axis it stands at the row whose index equals it (a band covers the rows from one end to the other), and one that matches no row is left out.
- On horizontal bars the value axis lies across, so a value line stands up and an index line lies across.
- They are not data, so they are not in the tooltip or in the rows of the table. The chart names them with their values (`Reference lines: Target at 250, Normal from 90 to 140.`) in its description for a screen reader and in the caption of its data table. A reference without a label is called `Reference` there and has no text on the plot.
- A donut and a funnel ignore them.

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

### Show two units over the same axis

Rain in millimeters and a temperature in degrees do not fit one scale. `Axis = ChartYAxis.Secondary` reads a mark on a second axis, on the right, which `Y2` describes:

```csharp plot="PlotSecondAxis"
var chart = new ChartDefinition
{
    Marks =
    [
        Mark.BarY(climate, c => c.Month, c => c.Rain) with { Label = "Rain" },
        Mark.LineY(climate, c => c.Month, c => c.Celsius) with { Label = "Temperature", Axis = ChartYAxis.Secondary },
    ],
    Y = new() { Label = "Rain (mm)" },
    Y2 = new() { Label = "Temperature (°C)" },
};
```

The legend, the description and the table say which series is on the right axis. An axis that a single series is read on has its texts in the color of that series. A `Mark.RuleY` takes `Axis` too, for a target in the second unit.

Two scales side by side suggest a relation that depends on how each one is stretched. For two measures in the same unit keep one axis, and for more than two draw [a panel for each](#draw-a-panel-for-each-value).

### Draw a panel for each value

Seven lines in one plot cross each other. Seven small plots, side by side, compare at a glance. `FacetBy` of a mark cuts the chart in one panel per value of a field:

```csharp plot="PlotFacets"
var chart = new ChartDefinition
{
    Marks =
    [
        Mark.LineY(usage, u => u.Month, u => u.Energy) with { FacetBy = u => u.Country },
        Mark.RuleY(50, "Goal"),
    ],
    Facet = new() { Label = "Country" },
};
```

A mark without `FacetBy`, here the goal, is in every panel. `Facet` lays them out:

- `Columns` sets how many are side by side. Without it the chart picks a number for its size, so a phone gets fewer. Give a chart with many panels a larger `Height`.
- `Domain` lists the panels in your order. A value without data keeps an empty panel.
- `SharedX` and `SharedY` are on: the same height means the same value everywhere, and the labels are written once, at the edge. `SharedY = false` fits each panel to its own values, to compare shapes and not amounts.
- `Label` names the field in the data table, and `Format` or `Formatter` writes the titles.

The colors, the legend and the tooltip work as in one plot. The left and right arrow keys go through the values, and up and down go to the same place of the next panel. In a chart of horizontal bars it is the other way round.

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

### Zoom and move

`Zoom` of a chart says in which directions it zooms: `X`, `Y` or `XY`.

```csharp plot="PlotZoom"
var chart = new ChartDefinition
{
    Marks = [Mark.LineY(readings, r => r.Time, r => r.Value)],
    Zoom = ChartAxes.X,
};
```

It needs an interactive render mode. The buttons under the chart do everything the gestures do:

| | Pointer | Touch | Keyboard, with the focus on the chart |
| :--- | :--- | :--- | :--- |
| Zoom | the wheel with Ctrl or ⌘, or alone once the chart has the focus | two fingers | `+` and `-` |
| Move | drag | one finger | Page Up and Page Down, with Shift for up and down |
| Show everything | double-click | the button | `0` |

The wheel alone scrolls the page as long as the reader is not in the chart. The arrow keys go on past the edge, and the chart follows. A scale of categories shows whole ones. A chart with panels zooms all of them, in the directions they share.

The data table and the description keep all the data: a zoom changes what is on screen, not what the chart says.

### Control the zoom from C#

`Viewport` is the part that shows, in values of your data, or null for all of it. Bind it to follow the reader, or to change it yourself:

```razor
<KlyPlot Definition="_chart" @bind-Viewport="_view" ZoomControls="false" />
<KlyButton OnClick="LastMonth">Last month</KlyButton>
<KlyButton OnClick="() => _view = null">Everything</KlyButton>

@code {
    private ChartViewport? _view;

    private void LastMonth() => _view = new() { X = new(DateTime.Today.AddMonths(-1), DateTime.Today) };
}
```

A `ChartRange` has two ends, dates, numbers or categories, and an axis without one shows all of it. `ZoomControls="false"` removes the buttons: do it only when the page has its own, for readers who cannot drag or pinch. Without `Zoom`, `Viewport` still chooses what the chart shows, also in static SSR.

### Select a range

`Brush` lets the reader draw over the chart, across `X`, `Y` or `XY`. The selection comes in values of your data:

```razor plot="PlotBrush"
<KlyPlot Definition="_chart" @bind-Brush="_brush" />
<p>@_sales.Count(s => _brush?.X is not { } range || range.Contains(s.Day)) sales</p>

@code {
    private ChartBrush? _brush;
    private readonly ChartDefinition _chart = new() { Marks = [Mark.LineY(_sales, s => s.Day, s => s.Revenue)], Brush = ChartAxes.X };
}
```

With the keyboard, Shift and an arrow key select from the current value, and Escape clears. A click beside the selection clears it too. On categories, `Values` of the range lists those inside. In a chart with panels, `Facet` is the value of the panel.

A chart can have both options: a drag then selects, and Shift with a drag, or two fingers, moves. Selecting with the pointer takes a drag, so for a range that readers must set, put two fields beside the chart and bind them to the same value.

### Zoom a chart from an overview

The selection of a small chart is the viewport of a large one:

```razor plot="PlotOverview"
<KlyPlot Definition="_detail" Viewport="_view" ViewportChanged="v => _view = v" AriaLabel="Price" />
<KlyPlot Definition="_overview" Height="90" AriaLabel="Period shown"
         Brush="@(_view is null ? null : new() { X = _view.X })"
         BrushChanged="b => _view = b is null ? null : new() { X = b.X }" />

@code {
    private ChartViewport? _view;

    private static readonly ChartDefinition _detail = new()
    {
        Marks = [Mark.LineY(_prices, p => p.Day, p => p.Close)],
        Zoom = ChartAxes.X,
    };

    private static readonly ChartDefinition _overview = new()
    {
        Marks = [Mark.AreaY(_prices, p => p.Day, p => p.Close)],
        Y = new() { Visible = false, Grid = false },
        Brush = ChartAxes.X,
    };
}
```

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

`ChartRenderOptions` takes a `Viewport` and a `Brush`, to export what is on screen. The texts of the data are escaped. The export uses the default colors of Klyroo.UI: a theme of your own does not reach it, so give it your brand colors with `With`.

## Test a chart

A definition is data, so a test needs no renderer:

```csharp
var scene = chart.Render(600, 300, new() { Culture = CultureInfo.InvariantCulture });
Assert.Equal("Feb: Europe 24,100, Asia 11,600", scene.Groups[1].Text);
```

Set the culture in a test: without it the texts follow the machine.
