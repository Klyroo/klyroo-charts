# Concepts

## From a definition to a drawing

```mermaid
flowchart LR
    D["ChartDefinition<br/>marks, axes, colors"] -->|"Render(width, height)"| S["ChartScene<br/>shapes, texts, groups"]
    S --> B["KlyPlot (Blazor)<br/>SVG"]
    S --> M["KlyPlot (.NET MAUI)<br/>native canvas"]
    S --> F["ChartSvg<br/>file"]
```

A **definition** says what the chart means and knows nothing of pixels. It is an immutable record: keep it in a static field, a view model or a test.

`Render` compiles it for a size into a **scene**: lines, rectangles, paths and texts at their place, the values the reader can reach, the legend, the table and the description. Everything that needs thought happens there, once. A renderer only draws, which is why the same definition gives the same chart in Blazor and in a native app.

## Marks

A mark turns rows into shapes. It has its own rows, and a typed lambda per channel (`x`, `y`, `ColorBy`, `Size`…): no property names as text, no reflection. The rows are copied, so changing your list does not change a chart on screen: give it a new definition.

A lambda returns a `ChartValue`, which numbers, dates and texts convert to. A null, a `NaN` or an infinity is a missing value: a line breaks there, and nothing is drawn. Its `ChartValueKind` (number, date or category) chooses the scale of an axis that does not ask for one.

You create a mark with `Mark` and set its options with `with { ... }`. Each factory returns a record of its own, which inherits `ChartMark`:

| Record | Created by | Draws |
| :--- | :--- | :--- |
| `LineMark<T>` | `Mark.LineY` | Values joined by a line, one line per series |
| `AreaMark<T>` | `Mark.AreaY` | The surface under values, or between two values |
| `BarMark<T>` | `Mark.BarY`, `Mark.BarX` | One bar per value |
| `DotMark<T>` | `Mark.Dot` | One symbol per row, or a bubble with `Size` |
| `RectMark<T>` | `Mark.RectY`, `Mark.Rect` | A rectangle between two values: a histogram, a region |
| `CellMark<T>` | `Mark.Cell` | A cell per pair of categories, colored by a value |
| `BoxMark<T>` | `Mark.BoxY`, `Mark.BoxX` | The spread of the values of each category |
| `RuleMark` | `Mark.RuleY`, `Mark.RuleX`, `Mark.BandY`, `Mark.BandX` | A line at a value, or a band between two |
| `LinkMark<T>` | `Mark.Link` | A segment per row between two places |
| `TextMark<T>` | `Mark.Text` | A text per row |
| `PieMark<T>` | `Mark.Pie` | Slices of a disc or of a ring |
| `RadarMark<T>` | `Mark.Radar` | An outline per series around a center |
| `TreemapMark<T>` | `Mark.Treemap` | Tiles whose area is their value |
| `SankeyMark<T>` | `Mark.Sankey` | Ribbons whose width is their value |
| `CustomMark` | `Mark.Custom` | Shapes of your own |

## Transforms

A transform is a function of `ChartTransform` that turns your rows into the rows of a mark. Most keep your rows or return places (`ChartXY`), and four have a result of their own:

- `Bin` returns a `ChartBin<T>` per interval: `From`, `To`, and the rows in it.
- `LinearRegression` returns a `ChartRegression`: the slope, the intercept, how much of the variation the line accounts for, and the two ends of the line for `Mark.LineY`.
- `Waterfall` returns a `ChartWaterfallStep` per step, with the running total before and after it. Its `ChartWaterfallKind` says whether it adds, takes away or is the total: color the bars by it.
- `Fold` returns a `ChartFold<T>` per row and per measure, for a chart with one series per property of a row.

## Scales

All the marks of a chart share two axes and one set of colors. Each mark says which values it needs, then the scale is made to hold them all: this is why a rule at 55 000 makes room for itself. Bars and areas are read by their length, so their axis starts at zero; lines and dots are read by their position, so theirs does not have to. `Zero` changes either.

A chart has one y axis until a mark asks for the second one with `Axis = ChartYAxis.Secondary`. `Y2` describes it, and it is drawn on the right without a grid. Each y axis has its own scale, and all the marks share the x axis. Use it for two units over the same x, and with care: two scales side by side suggest a relation that depends only on how they were stretched. Two charts, or normalized values, are often easier to read.

`FacetBy` of a mark cuts a chart in panels, one per value of a field. It stays one chart: one set of colors, one legend, one table, and axes that the panels share unless `Facet` says otherwise.

Text widths are estimated, slightly wide, because the server has no font. Labels that would overlap are tilted, thinned out or shortened.

`Margin` of a definition is a `ChartMargin`: set a side to line several charts up, and leave the others to be measured. `Color` is a `ChartColorScale`: it gives colors to the series, or along a range of numbers.

## Inside a scene

You read a scene in a test, in an export, or in a renderer of your own. `Render` takes a size and, when they matter, `ChartRenderOptions`: the culture, the words the chart writes and the series to leave out.

- `Layers`: each `ChartLayer` holds shapes drawn together, and its `ChartLayerKind` says whether they are the grid, a mark, an axis or a selection. A shape is a `ChartNode`: a text, or a `ChartShapeNode` with a style. An outline is a `ChartPath`, made of `ChartPathStep` values whose `ChartPathVerb` is a move, a line, a curve or a close.
- `Panels`: a `ChartPanel` per plot, with its title and its sides. A chart that is not cut has one. A layer, a point and a group say which panel they are in with `Panel`.
- `Viewport` and `Brush`: the part that shows and the selection. `InvertX` and `InvertY` give the value at a position, `Zoom` and `Pan` the next viewport and `Select` a selection, for a renderer of your own.
- `Groups`: each `ChartFocusGroup` is a tooltip, with a `ChartTooltipRow` per line and its text as one sentence. Its `ChartPoint` values have the place, the color and the row of your data, and a `ChartField` for each other thing the tooltip says.
- `Legend`: a `ChartLegendItem` per series, whose `ChartLegendShape` is a line, a filled square, a symbol, a disc for bubbles or a tint. A chart colored by numbers has a `ChartColorLegend` in `ColorLegend` instead.
- `Table`: a `ChartTable`. `Rows` are the texts, and `Values` the numbers and dates they were written from, for an export.
- `Description`: what the chart shows, in a sentence.

## Focus

The pointer and the arrow keys move between **groups**: every value of a column for lines and vertical bars, of a row for horizontal bars, or one item for dots, cells and slices. A group is one tooltip, and one sentence for a screen reader. In Blazor, the groups are written in the page, so the browser answers without asking the server. Only a pick, a new width, a zoom and a selection are sent.

## Accessibility

- The drawing has a generated name, or yours, and the numbers are in a table: hidden from view by default, visible or behind a button with `Table`.
- Two series side by side differ in lightness as well as in hue, a gap separates bars, slices and stacked areas, and every shape has a contrast of 3 to 1 with the page. `Patterns` adds a texture, a dash and a symbol to each series, for a print in black and white or readers who need them: see [below](#textures-and-dashes).
- The chart takes the focus once. The arrow keys, Home and End move, Escape closes the tooltip, and each move is announced.
- A chart that zooms has a button and a key for each gesture, and one that selects has keys. What shows and what is selected are announced: see [Zoom and move](guides.md#zoom-and-move).
- A hidden series has its name struck through in the legend, and its button says it is not pressed.

## Colors on a chart

A theme of Klyroo.UI has colors made for buttons and texts. On a chart they are thin lines and large surfaces, so a chart gives each one a tone of its own:

- **Vivid**: as saturated as the hue allows, with a contrast of 3 to 1 on the page in light and dark mode.
- **Light and dark in turn**: `chart-2` is darker than `chart-1`, and `chart-3` lighter again. Two neighbors then differ for a reader who does not tell their hues apart, and in a gray print.
- **Black or white texts**: a value written on a shape takes the one with the higher contrast. `Over` of a `Mark.Text` asks for the same.

A surface alone fades toward its axis, which is a `ChartGradient` in the `ChartStyle` of a shape: `To` is the other color, `Opacity` that of its end, and `Across` runs it from left to right instead of top to bottom.

The tones are the same in Blazor, in .NET MAUI and in a file. In Blazor, a color of your own wins with one line of CSS:

```css
kly-plot [data-color='chart-1'] { --kly-plot-color: #2563eb; }
```

### Textures and dashes

`Patterns = true` in the `Color` of a chart gives each series a texture, a dash and a symbol. For every chart of an app, turn it on in its options, or in a style in .NET MAUI:

```csharp
builder.Services.AddKlyrooCharts(options => options.Patterns = true);
```

## Design decisions

- **Server-drawn SVG rather than a canvas**: it renders in static SSR, stays sharp when printed and follows the theme with CSS. The price is one element per value: see [Large data](guides.md#large-data).
- **Colors are names**: `ChartColor` takes a token or `#rrggbb` and nothing else, so a color that comes from data cannot carry CSS into the page.
- **Still by default**: a chart that moves is harder to read and to test, and some readers cannot stand it. `Animate` draws the marks in once, and never for a reader who asks their system for less motion.
- **Solid by default**: textures and dashes make a drawing heavier for everyone, so they are a choice. What tells series apart without them is in [Accessibility](#accessibility).
- **A zoom is drawn by .NET**: while a gesture lasts, the browser moves and stretches the drawing it has, and .NET draws the next one with its ticks. One request is on its way at a time, so a slow connection draws less often and does not fall behind.
- **The wheel scrolls the page**: a chart that takes it traps the reader. Ctrl, or the focus, says they mean the chart.
- **The words come from Klyroo.UI**: the description, the hints and the table are in the 12 languages of Klyroo.UI. The native package and the core are in English until you set `ChartTexts`.
