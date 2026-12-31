# Chart

A line, area, bar, scatter or donut chart drawn as SVG by the server, with a tooltip, a legend and a data table, on a category, time or number axis, with reference lines and bands.

## Examples

### Lines and areas

Hover a column, or focus a chart and use the arrow keys, Home and End. The values are announced as the focus moves.

```razor demo="ChartLineExample"
@* The chart is drawn by the server as SVG. Hover a column, or focus a chart and use the arrow keys, to see the values. *@
<div class="grid w-full gap-8 md:grid-cols-2">
    <div>
        <p class="mb-2 text-sm font-medium text-(--klyroo-text-highlighted)">Line, with points and a smooth curve</p>
        <KlyChart TItem="Visit" TIndex="string" Data="_data" Index="@(v => v.Month)" Categories="_categories" Points Curve="KlyChartCurve.Monotone"
                 XLabel="Month" YLabel="Visitors" Width="420" Height="260" data-testid="chart-line" />
    </div>
    <div>
        <p class="mb-2 text-sm font-medium text-(--klyroo-text-highlighted)">Stacked area</p>
        <KlyChart TItem="Visit" TIndex="string" Data="_data" Index="@(v => v.Month)" Categories="_categories" Type="KlyChartType.Area" Stacked
                 Width="420" Height="260" AriaLabel="Visitors by month, desktop and mobile stacked" data-testid="chart-area" />
    </div>
</div>

@code {
    private sealed record Visit(string Month, double Desktop, double Mobile);

    private static readonly Visit[] _data =
    [
        new("Jan", 186, 80), new("Feb", 305, 200), new("Mar", 237, 120),
        new("Apr", 73, 190), new("May", 209, 130), new("Jun", 214, 140),
    ];

    private static readonly KlyChartCategory<Visit>[] _categories =
    [
        new("desktop", v => v.Desktop) { Label = "Desktop" },
        new("mobile", v => v.Mobile) { Label = "Mobile" },
    ];
}
```

### Bars

Grouped, stacked and horizontal. The data table is behind a disclosure; by default it is visually hidden but still read by screen readers.

```razor demo="ChartBarExample"
@* Series differ by fill pattern as well as by color. The data table of the first chart is shown behind a disclosure. *@
<div class="grid w-full gap-8 md:grid-cols-2">
    <div>
        <p class="mb-2 text-sm font-medium text-(--klyroo-text-highlighted)">Grouped</p>
        <KlyChart TItem="Sale" TIndex="string" Data="_data" Index="@(s => s.Quarter)" Categories="_categories" Type="KlyChartType.Bar"
                 Format="Money" Table="KlyChartTable.Toggle" Width="420" Height="260" data-testid="chart-bar" />
    </div>
    <div>
        <p class="mb-2 text-sm font-medium text-(--klyroo-text-highlighted)">Stacked and horizontal</p>
        <KlyChart TItem="Sale" TIndex="string" Data="_data" Index="@(s => s.Quarter)" Categories="_categories" Type="KlyChartType.Bar"
                 Stacked Horizontal Format="Money" Width="420" Height="260" data-testid="chart-bar-horizontal" />
    </div>
</div>

@code {
    private static string Money(double value) => "$" + value.ToString("N0");

    private sealed record Sale(string Quarter, double Online, double Store);

    private static readonly Sale[] _data =
    [
        new("Q1", 4200, 3100), new("Q2", 5100, 2800), new("Q3", 4700, 3600), new("Q4", 6900, 4100),
    ];

    private static readonly KlyChartCategory<Sale>[] _categories =
    [
        new("online", s => s.Online) { Label = "Online" },
        new("store", s => s.Store) { Label = "Store", Color = KlyColor.Info },
    ];
}
```

### Donut

One slice per row, sized by the first category. Series differ by fill pattern as well as by color.

```razor demo="ChartDonutExample"
@* A donut has one slice per row, sized by the first category. The Center fragment sits over the hole. *@
<div class="w-full">
    <KlyChart TItem="Browser" TIndex="string" Data="_data" Index="@(b => b.Name)" Categories="_categories" Type="KlyChartType.Donut"
             Height="260" Thickness="36" data-testid="chart-donut">
        <Center>
            <span class="text-2xl font-semibold text-(--klyroo-text-highlighted)">@_data.Sum(b => b.Share)%</span>
            <span class="text-xs text-(--klyroo-text-muted)">of visits</span>
        </Center>
    </KlyChart>
</div>

@code {
    private sealed record Browser(string Name, double Share);

    private static readonly Browser[] _data =
    [
        new("Chrome", 54), new("Safari", 24), new("Firefox", 9), new("Edge", 8), new("Other", 5),
    ];

    private static readonly KlyChartCategory<Browser>[] _categories = [new("share", b => b.Share) { Label = "Share of visits" }];
}
```

### Funnel

Type=Funnel draws one bar per row, sized by the first category relative to the largest step, with the share of the previous step, as a list of steps.

```razor demo="ChartFunnelExample"
<div class="w-full max-w-lg">
    <KlyChart TItem="Step" TIndex="string" Type="KlyChartType.Funnel" Data="_steps" Index="@(s => s.Label)"
              Categories="@(new[] { new KlyChartCategory<Step>("count", s => s.Count) { Label = "Visitors" } })" Width="480" Height="260" />
</div>

@code {
    private sealed record Step(string Label, double Count);

    private static readonly Step[] _steps = [new("Visits", 1000), new("Signups", 240), new("Trials", 90), new("Paid", 36)];
}
```

### Time axis and reference lines

IndexScale=Time places each row at its DateTime, DateTimeOffset or DateOnly instead of an even slot, with ticks on whole minutes, hours, days, weeks, months or years labeled in the culture of the chart; Linear does the same with a numeric index. TimeGap breaks the line where two readings are farther apart than it. References draws a dashed line at a value or a band between two (KlyChartReference), and IndexReferences a line or a band on the index axis (KlyChartIndexReference): the axes stretch to include them, and the description read by a screen reader and the caption of the data table name them with their values.

```razor demo="ChartTimeExample"
@* The CPU of a server, read every 30 minutes, placed at its time (IndexScale Time): the readings missing between 11:00 and 12:30 leave a gap of their own width, and
   TimeGap breaks the line there. The ticks fall on whole hours, labeled in the culture of the chart. References draws the alert threshold as a dashed line and
   the normal range as a band, IndexReferences the deployment at 10:00; the chart names them for a screen reader after its description. *@
<div class="w-full" data-testid="chart-time">
    <KlyChart TItem="Reading" TIndex="DateTime" Data="_readings" Index="@(r => r.At)" Categories="_categories" Points
              IndexScale="KlyChartIndexScale.Time" TimeGap="TimeSpan.FromHours(1)" Format="@(v => $"{v:0}%")"
              References="_references" IndexReferences="_deployments" XLabel="Time" YLabel="CPU" Height="280" />
</div>

@code {
    private sealed record Reading(DateTime At, double Cpu);

    private static readonly DateTime Morning = new(2026, 3, 2, 8, 0, 0);

    // Every 30 minutes from 8:00 to 15:00, except 11:30 to 12:00: the agent was down.
    private static readonly Reading[] _readings =
    [
        .. Enumerable.Range(0, 15)
            .Where(i => i is not (7 or 8))
            .Select(i => new Reading(Morning.AddMinutes(30 * i), 35 + 20 * Math.Sin(i / 2.0) + (i == 4 ? 30 : 0))),
    ];

    private static readonly KlyChartCategory<Reading>[] _categories = [new("cpu", r => Math.Round(r.Cpu)) { Label = "CPU" }];

    private static readonly KlyChartReference[] _references =
    [
        new(80, "Alert") { Color = KlyColor.Error },
        new(20, 60, "Normal") { Color = KlyColor.Success },
    ];

    private static readonly KlyChartIndexReference<DateTime>[] _deployments = [new(Morning.AddHours(2), "Deploy")];
}
```

### Scatter and bubbles

Type=Scatter draws one mark per value, across at the index of its row (a number or a date) and up at its value, on a value axis that fits the values, with a grid both ways. Each series has a shape of its own as well as a color, and a null value leaves a row out of a series. Size on a category turns its marks into bubbles whose area grows with the size. The tooltip, the arrow keys, OnSelect and the data table (with a Size of column) work as on the other charts.

```razor demo="ChartScatterExample"
@* One mark per car (Type Scatter): across at its weight, the index of its row, up at its consumption. Each category is a series with a shape of its own as well as
   a color, and a row leaves the other series empty (a null value). Size turns the marks into bubbles whose area grows with the horsepower. Hover a mark or focus the
   chart and use the arrow keys: the tooltip names the axis and the size, and the data table has a Size of column. *@
<div class="w-full" data-testid="chart-scatter">
    <KlyChart TItem="Car" TIndex="double" Type="KlyChartType.Scatter" Data="_cars" Index="@(c => c.Weight)" Categories="_categories"
              XLabel="Weight (t)" YLabel="Miles per gallon" Height="300" />
</div>

@code {
    private sealed record Car(string Model, string Body, double Weight, double Mpg, double Horsepower);

    private static readonly Car[] _cars =
    [
        new("City hatchback", "Sedan", 1.1, 44, 90),
        new("Compact sedan", "Sedan", 1.3, 38, 120),
        new("Family sedan", "Sedan", 1.5, 33, 160),
        new("Executive sedan", "Sedan", 1.8, 27, 250),
        new("Compact SUV", "SUV", 1.6, 30, 150),
        new("Mid-size SUV", "SUV", 2.0, 24, 220),
        new("Large SUV", "SUV", 2.5, 18, 340),
    ];

    private static readonly KlyChartCategory<Car>[] _categories =
    [
        new("sedan", c => c.Body == "Sedan" ? c.Mpg : null) { Label = "Sedans", Size = c => c.Horsepower },
        new("suv", c => c.Body == "SUV" ? c.Mpg : null) { Label = "SUVs", Size = c => c.Horsepower },
    ];
}
```

### Selection

OnSelect reports the row, its index, the series, the value and the row item when a bar, point or slice is clicked, or chosen with Enter or Space on the row the arrow keys are on. Only a chart with a handler is clickable: it gets a pointer cursor and a keyboard hint that says Enter selects.

```razor demo="ChartSelectExample"
@* OnSelect makes the bars, points and slices selectable: a click, or Enter and Space on the row the arrow keys are on. *@
<div class="grid w-full gap-8 md:grid-cols-2">
    <div>
        <p class="mb-2 text-sm font-medium text-(--klyroo-text-highlighted)">Bars</p>
        <KlyChart TItem="Sale" TIndex="string" Data="_data" Index="@(s => s.Quarter)" Categories="_categories" Type="KlyChartType.Bar"
                 OnSelect="@(e => _picked = e)" Width="420" Height="260" data-testid="chart-select-bar" />
    </div>
    <div>
        <p class="mb-2 text-sm font-medium text-(--klyroo-text-highlighted)">Donut</p>
        <KlyChart TItem="Sale" TIndex="string" Data="_data" Index="@(s => s.Quarter)" Categories="_slices" Type="KlyChartType.Donut"
                 OnSelect="@(e => _picked = e)" Height="260" Thickness="36" data-testid="chart-select-donut" />
    </div>
</div>
<p class="mt-4 text-sm text-(--klyroo-text-muted)" data-testid="chart-select-state">
    @(_picked is null ? "Nothing selected." : $"Selected {_picked.Index} ({_picked.SeriesKey}): {_picked.Value:N0}, row {_picked.Row} of {_data.Length}.")
</p>

@code {
    private sealed record Sale(string Quarter, double Online, double Store);

    private KlyChartSelectEventArgs<Sale, string>? _picked;

    private static readonly Sale[] _data =
    [
        new("Q1", 4200, 3100), new("Q2", 5100, 2800), new("Q3", 4700, 3600), new("Q4", 6900, 4100),
    ];

    // With several series, a click on a bar reports the bar under the pointer; from the keyboard, with several series, no series is named (SeriesKey is null) and Item is the row to work from.
    private static readonly KlyChartCategory<Sale>[] _categories =
    [
        new("online", s => s.Online) { Label = "Online" },
        new("store", s => s.Store) { Label = "Store", Color = KlyColor.Info },
    ];

    private static readonly KlyChartCategory<Sale>[] _slices = [new("online", s => s.Online) { Label = "Online sales" }];
}
```

## API

### `KlyChart<TItem, TIndex>`

Compiles typed rows and series into a plot definition.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `AriaLabel` | `string` |  | Accessible name. |
| `Categories` (required) | `IReadOnlyList<KlyChartCategory<TItem>>` |  | Series to draw. |
| `Class` | `string` |  | Wrapper classes. |
| `Colors` | `IReadOnlyList<KlyColor>` |  | Series palette. |
| `Culture` | `CultureInfo` |  | Formatting culture. |
| `Curve` | `KlyChartCurve` | `KlyChartCurve.Linear` | Interpolation for lines and areas. Values: `Linear`, `Monotone`, `Step`. |
| `Data` (required) | `IReadOnlyList<TItem>` |  | Input rows in display order. |
| `Format` | `Func<Double, string>` |  | Formats axis values. |
| `Height` | `int` | `320` | Plot height in pixels. |
| `Horizontal` | `bool` | `false` | Draw bars horizontally. |
| `Index` (required) | `Func<TItem, TIndex>` |  | Reads the index of a row. |
| `IndexReferences` | `IReadOnlyList<KlyChartIndexReference<TIndex>>` |  | Index guides. |
| `IndexScale` | `KlyChartIndexScale?` |  | How to interpret row indices. Values: `Category`, `Linear`, `Time`. |
| `Legend` | `bool?` |  | Show a legend. |
| `Points` | `bool` | `false` | Show markers on lines. |
| `References` | `IReadOnlyList<KlyChartReference>` |  | Value guides. |
| `ShowLabels` | `bool` | `false` | Label each value in the plot. |
| `Stacked` | `bool` | `false` | Stack bars or areas. |
| `Table` | `KlyChartTable` | `KlyChartTable.Hidden` | Data table visibility. Values: `Hidden`, `Visible`, `Toggle`. |
| `Thickness` | `int` | `36` | Donut ring thickness in pixels. |
| `TimeGap` | `TimeSpan?` |  | Break a time series across longer intervals. |
| `Type` | `KlyChartType` | `KlyChartType.Line` | Chart preset. Values: `Line`, `Area`, `Bar`, `Donut`, `Funnel`, `Scatter`. |
| `Width` | `int` | `640` | Plot width in pixels. |
| `XLabel` | `string` |  | Index axis title. |
| `YLabel` | `string` |  | Value axis title. |

#### Events

| Name | Type | Description |
| :--- | :--- | :--- |
| `OnSelect` | `EventCallback<KlyChartSelectEventArgs<TItem, TIndex>>` | Raised when a row is picked. |

#### Slots

| Name | Type | Description |
| :--- | :--- | :--- |
| `Center` | `RenderFragment` | Content inside the donut. |

### `KlyPlot`

Draws a ChartDefinition as SVG, in every render mode: marks, axes, legend, tooltip, keyboard navigation, a generated description and a data table. For one line, area, bar, donut, funnel or scatter chart over a list, KlyChart of Klyroo.UI takes less code.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Animate` | `bool` | `false` | Draws the marks in when the chart appears ( false by default). A reader who asks their system for less motion sees the chart at once. |
| `AriaDescription` | `string` |  | A longer description for a screen reader, in place of the generated one. |
| `AriaLabel` | `string` |  | The accessible name of the chart, and the caption of its table. Without it, the generated description is the name. |
| `Brush` (`@bind-Brush`) | `ChartBrush` |  | What is selected, or null. Bind it ( @bind-Brush ) to use what the reader selects with Brush . |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Culture` | `CultureInfo` |  | The culture of the numbers and the dates. Defaults to the one of the locale in effect. |
| `Definition` (required) | `ChartDefinition` |  | The chart. Keep it in a field and replace it when the data changes: the same instance is not laid out again when the page renders for another reason. |
| `Height` | `int` | `320` | The height of the drawing in pixels, without the legend and the table. |
| `LegendToggle` | `bool` | `true` | Lets the reader hide and show a series from the legend ( true by default). It needs an interactive render mode; without it the legend is plain text. |
| `Responsive` | `bool` | `true` | Lays the chart out again for the width it is given, so that texts and lines keep their size ( true by default). It needs an interactive render mode. |
| `Table` | `KlyChartTable` | `KlyChartTable.Hidden` | Where the table with the data goes. It is always rendered; by default only a screen reader finds it. Values: `Hidden`, `Visible`, `Toggle`. |
| `Ui` | `KlyPlotUi` |  | Per-instance classes of the slots, see KlyPlotUi . |
| `Viewport` (`@bind-Viewport`) | `ChartViewport` |  | The part of the chart to show, or null for all of it. Bind it ( @bind-Viewport ) to follow what the reader does with Zoom , or set it alone to choose where the chart opens. |
| `Width` | `int` | `640` | The width the server draws for, in pixels, before the browser reports the real one. Without scripts the drawing keeps it, and shrinks in a narrower place. |
| `ZoomControls` | `bool` | `true` | Shows the buttons that zoom, move and reset, for a chart with Zoom ( true by default). Without them, a reader who cannot drag, pinch or type has no way to zoom: leave them out only when the page has its own. |

#### Events

| Name | Type | Description |
| :--- | :--- | :--- |
| `OnSelect` | `EventCallback<ChartSelection>` | Raised by a click, a tap, or Enter or Space on the group the arrow keys are on. It needs an interactive render mode. Only a chart with a handler shows a pointer cursor and tells a screen reader that Enter selects. |

#### Slots

| Name | Type | Description |
| :--- | :--- | :--- |
| `Empty` | `RenderFragment` | What to show in place of a chart without data. Defaults to a short text in the locale of the page. |

#### Ui slots

`Ui` takes a `KlyPlotUi` with one class string per slot, merged after the theme.

| Slot | Styles |
| :--- | :--- |
| `Root` | Classes merged into the root slot. |
| `Plot` | Classes merged into the plot slot. |
| `Svg` | Classes merged into the svg slot. |
| `Crosshair` | Classes merged into the crosshair slot. |
| `Halo` | Classes merged into the halo slot. |
| `Marker` | Classes merged into the marker slot. |
| `Selection` | Classes merged into the selection slot. |
| `Empty` | Classes merged into the empty slot. |
| `Tooltip` | Classes merged into the tooltip slot. |
| `TooltipTitle` | Classes merged into the tooltipTitle slot. |
| `TooltipRow` | Classes merged into the tooltipRow slot. |
| `TooltipIndicator` | Classes merged into the tooltipIndicator slot. |
| `TooltipLabel` | Classes merged into the tooltipLabel slot. |
| `TooltipValue` | Classes merged into the tooltipValue slot. |
| `Controls` | Classes merged into the controls slot. |
| `Control` | Classes merged into the control slot. |
| `ControlIcon` | Classes merged into the controlIcon slot. |
| `Legend` | Classes merged into the legend slot. |
| `LegendItem` | Classes merged into the legendItem slot. |
| `LegendButton` | Classes merged into the legendButton slot. |
| `LegendSwatch` | Classes merged into the legendSwatch slot. |
| `LegendLabel` | Classes merged into the legendLabel slot. |
| `Scale` | Classes merged into the scale slot. |
| `ScaleLabel` | Classes merged into the scaleLabel slot. |
| `ScaleSteps` | Classes merged into the scaleSteps slot. |
| `Details` | Classes merged into the details slot. |
| `Summary` | Classes merged into the summary slot. |
| `TableWrapper` | Classes merged into the tableWrapper slot. |
| `Table` | Classes merged into the table slot. |
| `Caption` | Classes merged into the caption slot. |
| `Tr` | Classes merged into the tr slot. |
| `Th` | Classes merged into the th slot. |
| `Td` | Classes merged into the td slot. |
