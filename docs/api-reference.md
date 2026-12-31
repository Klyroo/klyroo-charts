# Klyroo.Charts API reference

> Generated from the compiled assemblies and their XML documentation. Do not edit by hand.

## Klyroo.Charts.Core

Static classes and extensions (3) · Classes (2) · Records (44) · Structs (6) · Enums (11)

### Static classes and extensions

#### `ChartSvg`

`Klyroo.Charts` · service

Writes a scene as a standalone SVG file, with its colors in it: for an e-mail, a PDF, a report made by a worker, or an image a test compares.

| Property | Type | Description |
| :--- | :--- | :--- |
| `static Textures` | `IReadOnlyList<string?>` | The lines of each texture, over a tile of 8 by 8 pixels: none, a hatch, dots and the other hatch. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `static Swatch(ChartLegendItem item, double x = 0, double y = 6)` | `IReadOnlyList<ChartNode>` | What a legend shows beside the name of a series, in a box of 20 by 12 pixels: its line, its color with its texture, or its symbol. |
| `static Write(ChartScene scene, ChartSvgTheme? theme = null, string? title = null)` | `string` | Writes the scene. |

#### `ChartTransform`

`Klyroo.Charts` · service

Turns rows into the rows a mark needs. Each is a plain function over your data: it can run in a query handler, be cached, or be tested alone.

| Method | Returns | Description |
| :--- | :--- | :--- |
| `static Bin<T>(IEnumerable<T> rows, Func<T, double> value, int? count = null)` | `IReadOnlyList<ChartBin<T>>` | Counts values by intervals of a round size, for a histogram. An interval with no row is kept, so a hole in the data shows. |
| `static Density(IEnumerable<double> values, int points = 100, double? bandwidth = null)` | `IReadOnlyList<ChartXY>` | A smooth curve of where values are (a kernel density), for an area mark. The surface under it is 1. |
| `static Downsample<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, double> y, int count)` | `IReadOnlyList<T>` | Keeps the rows that carry the shape of a long series (largest triangle three buckets): its peaks and its dips stay. Use it before a line mark over many thousands of rows, one series at a time: a screen has fewer pixels than that, and every shape costs the browser time. |
| `static Fold<T>(IEnumerable<T> rows, params ReadOnlySpan<(string, Func<T, double?>)> measures)` | `IReadOnlyList<ChartFold<T>>` | Turns several measures of a row into series: one result per row and measure, for `ColorBy = f => f.Series`. |
| `static LinearRegression<T>(IEnumerable<T> rows, Func<T, double> x, Func<T, double> y)` | `ChartRegression?` | The straight line closest to the values (least squares), or null with fewer than two positions. |
| `static MovingAverage<T>(IEnumerable<T> rows, Func<T, double?> value, int window)` | `IReadOnlyList<(T, double?)>` | The mean of each value and of the ones before it. The first values, which have too few before them, are null. |
| `static Quantile(IReadOnlyList<double> sorted, double share)` | `double` | The value below which a share of the values are, between the two closest ones when it falls between them. |
| `static Waterfall<T>(IEnumerable<T> rows, Func<T, string> name, Func<T, double> change, string? total = null)` | `IReadOnlyList<ChartWaterfallStep>` | Changes one after the other and their total, for a bar mark with `From = s => s.From` and `ColorBy = s => s.Kind.ToString()`. |

#### `Mark`

`Klyroo.Charts` · service

Creates the marks of a `ChartDefinition`. Each takes its own rows and typed lambdas for its channels, so marks over different data share one chart, and its options are set with `with`: `Mark.LineY(rows, r => r.Day, r => r.Price) with { ColorBy = r => r.Symbol }`.

| Method | Returns | Description |
| :--- | :--- | :--- |
| `static AreaY<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y)` | `AreaMark<T>` | The surface under values, stacked by series. With `AreaMark.From`, the surface between two values. |
| `static BandX(ChartValue from, ChartValue to, string? label = null)` | `RuleMark` | A band between two values of the x axis: a period. |
| `static BandY(ChartValue from, ChartValue to, string? label = null)` | `RuleMark` | A band between two values of the y axis: a normal range. |
| `static BarX<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y)` | `BarMark<T>` | Horizontal bars, stacked by series. Long names fit beside them. |
| `static BarY<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y)` | `BarMark<T>` | Vertical bars, stacked by series. |
| `static BoxX<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y)` | `BoxMark<T>` | The spread of the values of each category, as horizontal boxes. |
| `static BoxY<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y)` | `BoxMark<T>` | The spread of the values of each category, as vertical boxes. Give it every value: it finds the quartiles. |
| `static Cell<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y, Func<T, ChartValue> value)` | `CellMark<T>` | A cell per pair of categories: a heatmap. |
| `static Custom(Func<ChartFrame, IEnumerable<ChartNode>> draw)` | `CustomMark` | Shapes of your own, in the coordinates of the chart: lines, rectangles, paths and texts that every renderer draws. |
| `static Dot<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y)` | `DotMark<T>` | A symbol per row, for the relation between two measures. |
| `static LineY<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y)` | `LineMark<T>` | Values joined by a line. A missing value breaks the line. |
| `static Link<T>(IEnumerable<T> rows, Func<T, ChartValue> x1, Func<T, ChartValue> y1, Func<T, ChartValue> x2, Func<T, ChartValue> y2)` | `LinkMark<T>` | A segment per row between two places. It takes no focus unless `ChartMark.Focusable` is set. |
| `static Pie<T>(IEnumerable<T> rows, Func<T, ChartValue> name, Func<T, ChartValue> value)` | `PieMark<T>` | The parts of a whole as slices, clockwise from the top in the order of the rows. |
| `static Radar<T>(IEnumerable<T> rows, Func<T, ChartValue> spoke, Func<T, ChartValue> value)` | `RadarMark<T>` | Several measures around a center, one outline per series. |
| `static Rect<T>(IEnumerable<T> rows, Func<T, ChartValue> x1, Func<T, ChartValue> x2, Func<T, ChartValue> y1, Func<T, ChartValue> y2)` | `RectMark<T>` | A rectangle between two values on each axis. |
| `static RectY<T>(IEnumerable<T> rows, Func<T, ChartValue> x1, Func<T, ChartValue> x2, Func<T, ChartValue> y)` | `RectMark<T>` | A bar from one x to another, up from zero: a histogram over the result of `ChartTransform.Bin`. |
| `static RuleX(ChartValue value, string? label = null)` | `RuleMark` | A line up the plot at a value of the x axis: the day of a release. |
| `static RuleY(ChartValue value, string? label = null)` | `RuleMark` | A line across the plot at a value of the y axis: a target. |
| `static Sankey<T>(IEnumerable<T> rows, Func<T, ChartValue> source, Func<T, ChartValue> target, Func<T, ChartValue> value)` | `SankeyMark<T>` | Quantities that flow from one step to the next. |
| `static Text<T>(IEnumerable<T> rows, Func<T, ChartValue> x, Func<T, ChartValue> y, Func<T, string?> text)` | `TextMark<T>` | A text per row. |
| `static Treemap<T>(IEnumerable<T> rows, Func<T, ChartValue> name, Func<T, ChartValue> value)` | `TreemapMark<T>` | The parts of a whole as tiles. With `ChartMark.ColorBy`, the tiles of a group stay together. |

### Classes

#### `ChartFrame`

`Klyroo.Charts` · class

The place of a chart in its scene: the sides of the plot, and where each value goes. A `Mark.Custom` mark draws with it.

| Property | Type | Description |
| :--- | :--- | :--- |
| `BandHeight` | `double` | The height a bar takes on the y axis, 0 when the axis has no bands. |
| `BandWidth` | `double` | The width a bar takes on the x axis, 0 when the axis has no bands. |
| `Bottom` | `double` | The bottom side of the plot. |
| `Left` | `double` | The left side of the plot. |
| `Right` | `double` | The right side of the plot. |
| `Top` | `double` | The top side of the plot. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `X(ChartValue value)` | `double?` | The x of a value (the middle of its band for a category), or null when the axis has no place for it. |
| `Y(ChartValue value)` | `double?` | The y of a value (the middle of its band for a category), or null when the axis has no place for it. |

#### `ChartPath`

`Klyroo.Charts` · class

An outline made of lines and cubic curves, the two shapes every renderer draws.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Steps` | `IReadOnlyList<ChartPathStep>` | The steps in order. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `Arc(double cx, double cy, double radius, double from, double to, bool move = false)` | `ChartPath` | Draws a part of a circle, from the last point when there is one. |
| `Close()` | `ChartPath` | Goes back to the start of the outline. |
| `CurveTo(double x1, double y1, double x2, double y2, double x, double y)` | `ChartPath` | Draws a cubic curve through two control points. |
| `LineTo(double x, double y)` | `ChartPath` | Draws a straight line. |
| `MoveTo(double x, double y)` | `ChartPath` | Starts a new outline. |
| `static Number(double value)` | `string` | A coordinate with at most two decimals, in the form SVG reads. |
| `static Symbol(int slot, double x, double y, double radius)` | `ChartPath` | The symbol of a series: a disc, a square, a triangle or a diamond, by its position. |
| `ToSvg()` | `string` | The path as the `d` attribute of an SVG path, with two decimals. |

### Records

#### `AreaMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

The surface under values, or between two values. Created by `Mark.AreaY`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Arrange` (init) | `ChartArrange` | How the series share a position: stacked by default. |
| `Curve` (init) | `ChartCurve` | The shape of the edge between two values. |
| `Fade` (init) | `bool` | Whether the surface fades toward the axis. Series stacked on one another, and a surface between two values, are flat. |
| `From` (init) | `Func<T, ChartValue>?` | The lower edge, for a surface between two values: a range, a margin of error. Without it the surface starts at zero. |
| `Line` (init) | `bool` | Whether to draw a line along the upper edge. |
| `Opacity` (init) | `double` | The opacity of the surface at its top, from 0 to 1. By default 0.35, and 0.9 for series stacked on one another, which nothing shows through. |
| `TimeGap` (init) | `TimeSpan?` | Break the path when consecutive time coordinates are farther apart than this interval. |

#### `BarMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

One bar per value. Created by `Mark.BarY` and `Mark.BarX`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Arrange` (init) | `ChartArrange` | How the series share a category: stacked by default. |
| `From` (init) | `Func<T, ChartValue>?` | Where the bar starts, for a bar between two values: a range, a task of a schedule, a step of a waterfall. Without it the bar starts at zero. |
| `MaxWidth` (init) | `double` | The widest a bar gets, in pixels. |
| `Radius` (init) | `double` | The radius of the corners at the end of a bar. |

#### `BoxMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

The spread of the values of each category: the median, the middle half, the reach of the ordinary values and the outliers. Created by `Mark.BoxY` and `Mark.BoxX`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `MaxWidth` (init) | `double` | The widest a box gets, in pixels. |

#### `CellMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

A cell per pair of categories, colored by a value: a heatmap. Created by `Mark.Cell`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Radius` (init) | `double` | The radius of the corners. |
| `ShowValue` (init) | `bool` | Whether to write the value in its cell, where it fits. |

#### `ChartAxis`

`Klyroo.Charts` · record

An axis of a chart and its scale. Every member is optional: an axis that is not described is worked out from the data.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Domain` (init) | `IReadOnlyList<ChartValue>?` | The categories in order, for a scale of categories. One with no data keeps its place, and one that is not listed is left out. Without it: texts in the order of the data, numbers and dates in ascending order. |
| `Format` (init) | `string?` | A .NET format string for the values, such as `"C0"`, `"P1"` or `"MMM yyyy"`, written in the culture of the chart. |
| `Formatter` (init) | `Func<ChartValue, CultureInfo, string>?` | Writes the values in place of `ChartAxis.Format`. It receives the culture of the chart. |
| `Grid` (init) | `bool?` | Whether to draw a grid line at each tick. By default only the axis of the values has a grid. |
| `Label` (init) | `string?` | A title along the axis. It also names the values in the tooltip and in the data table. |
| `Max` (init) | `ChartValue` | The highest value of a scale of numbers or dates. |
| `Min` (init) | `ChartValue` | The lowest value of a scale of numbers or dates. Marks beyond it are cut at the edge of the plot. |
| `Nice` (init) | `bool?` | Whether the ends of the scale move out to round values. By default they do for numbers and not for dates. |
| `Padding` (init) | `double?` | The share of a band left empty between two categories, from 0 to 0.95. Defaults to 0.28, and to 0.06 between the cells of a heatmap. |
| `Reverse` (init) | `bool` | Runs the axis the other way. |
| `Scale` (init) | `ChartScale` | The scale. `ChartScale.Auto` picks one from the data. |
| `Ticks` (init) | `int?` | About how many ticks to draw. The scale keeps round values, and labels never overlap. |
| `Visible` (init) | `bool` | Whether to draw the labels of the ticks and the line of the axis. |
| `Zero` (init) | `bool?` | Whether a scale of numbers includes zero. By default it does under bars and areas, whose length is read from zero, and not under lines and dots. |

#### `ChartBin<T>`

`Klyroo.Charts` · record

An interval and the rows in it, made by `ChartTransform.Bin`.

| Constructor | Description |
| :--- | :--- |
| `ChartBin<T>(double From, double To, IReadOnlyList<T> Rows)` | An interval and the rows in it, made by `ChartTransform.Bin`. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Count` | `int` | The number of rows. |
| `From` (init) | `double` | The start of the interval, which it includes. |
| `Rows` (init) | `IReadOnlyList<T>` | The rows whose value is in it. |
| `To` (init) | `double` | The end of the interval, which only the last one includes. |

#### `ChartColorLegend`

`Klyroo.Charts` · record

The legend of a scale of numbers.

| Constructor | Description |
| :--- | :--- |
| `ChartColorLegend(string? Label, string Min, string Max, IReadOnlyList<ChartColor> Steps)` | The legend of a scale of numbers. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Label` (init) | `string?` | What the color stands for. |
| `Max` (init) | `string` | The highest value as text. |
| `Min` (init) | `string` | The lowest value as text. |
| `Steps` (init) | `IReadOnlyList<ChartColor>` | Colors from the lowest value to the highest. |

#### `ChartColorScale`

`Klyroo.Charts` · record

How the colors of a chart are given out: to series, or along a range of numbers.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Domain` (init) | `IReadOnlyList<ChartValue>?` | The series in order, which fixes the color of each one whatever the data holds. A series that is not listed comes after them. |
| `Format` (init) | `string?` | A .NET format string for the numbers of the scale. |
| `High` (init) | `ChartColor` | The color of the high end of a scale of numbers. The low end fades into the background of the page. |
| `Label` (init) | `string?` | What the color stands for, in the tooltip, the legend and the data table. |
| `Low` (init) | `ChartColor` | The color of the values below `ChartColorScale.Middle`, which makes the scale diverge from it. |
| `Max` (init) | `double?` | The highest number of the scale. Defaults to the highest of the data. |
| `Middle` (init) | `double?` | The value the scale diverges from, such as 0 for a change. Without it the scale goes from the lowest value to the highest. |
| `Min` (init) | `double?` | The lowest number of the scale. Defaults to the lowest of the data. |
| `Palette` (init) | `IReadOnlyList<ChartColor>?` | The colors of the series in order. Defaults to `ChartColor.Palette`. |
| `Patterns` (init) | `bool` | Whether the series also differ by a texture, a dash and a symbol, for a print in black and white or a reader who does not tell the colors apart. Off by default: the colors of two series in a row are also apart in lightness, and the legend, the tooltip and the data table name every series. |

#### `ChartDefinition`

`Klyroo.Charts` · record

A chart, described once and drawn anywhere: marks in paint order over two axes and a color scale. It is immutable and holds no size, no theme and no renderer, so one definition can be a `static readonly` field, a view model property or a test, and be shown by Blazor, by .NET MAUI or as an SVG file.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Color` (init) | `ChartColorScale` | The colors. |
| `Focus` (init) | `ChartFocus` | What the pointer and the arrow keys move between. |
| `Legend` (init) | `bool?` | Whether to show the legend. By default it shows for several series and for a scale of numbers. |
| `Margin` (init) | `ChartMargin` | The space around the plot, when the measured one does not fit. |
| `Marks` (init) | `IReadOnlyList<ChartMark>` | What to draw, in paint order: the last mark is on top. |
| `X` (init) | `ChartAxis` | The horizontal axis. |
| `Y` (init) | `ChartAxis` | The vertical axis. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `Render(double width, double height, ChartRenderOptions? options = null)` | `ChartScene` | Lays the chart out for a size: the scene holds shapes and texts at their place, with no reference to a renderer. |

#### `ChartFocusGroup`

`Klyroo.Charts` · record

The values that share a tooltip: a column, a row or one item.

| Constructor | Description |
| :--- | :--- |
| `ChartFocusGroup(string Title, double X, double Y, IReadOnlyList<ChartPoint> Points, IReadOnlyList<ChartTooltipRow> Rows)` | The values that share a tooltip: a column, a row or one item. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Points` (init) | `IReadOnlyList<ChartPoint>` | The values. |
| `Rows` (init) | `IReadOnlyList<ChartTooltipRow>` | The lines of the tooltip, one per value, or the fields of a single item. The color is that of the value. |
| `Text` | `string` | The tooltip as one sentence, for a screen reader. |
| `Title` (init) | `string` | What the tooltip is about. |
| `X` (init) | `double` | The x the tooltip points at. |
| `Y` (init) | `double` | The y the tooltip points at. |

#### `ChartFold<T>`

`Klyroo.Charts` · record

A value of one of several measures of a row, made by `ChartTransform.Fold`.

| Constructor | Description |
| :--- | :--- |
| `ChartFold<T>(T Row, string Series, double? Value)` | A value of one of several measures of a row, made by `ChartTransform.Fold`. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Row` (init) | `T` | The row. |
| `Series` (init) | `string` | The name of the measure. |
| `Value` (init) | `double?` | Its value in the row. |

#### `ChartGradient`

`Klyroo.Charts` · record

The far side of a fill that changes along the shape. It starts from `ChartStyle.Fill` with its `ChartStyle.FillOpacity`.

| Constructor | Description |
| :--- | :--- |
| `ChartGradient(ChartColor To, double Opacity = 0, bool Across = false)` | The far side of a fill that changes along the shape. It starts from `ChartStyle.Fill` with its `ChartStyle.FillOpacity`. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Across` (init) | `bool` | Goes from left to right instead of from top to bottom. |
| `Opacity` (init) | `double` | The opacity at the far side, from 0 to 1. |
| `To` (init) | `ChartColor` | The color at the far side. |

#### `ChartLayer`

`Klyroo.Charts` · record

Shapes drawn together.

| Constructor | Description |
| :--- | :--- |
| `ChartLayer(ChartLayerKind Kind, string Name, bool Clip, IReadOnlyList<ChartNode> Nodes)` | Shapes drawn together. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Clip` (init) | `bool` | Whether the shapes are cut at the edges of the plot. |
| `Kind` (init) | `ChartLayerKind` | What the layer holds. |
| `Name` (init) | `string` | A name for tests and styles: the id of the mark, or its kind. |
| `Nodes` (init) | `IReadOnlyList<ChartNode>` | The shapes in paint order. |

#### `ChartLegendItem`

`Klyroo.Charts` · record

A series in the legend.

| Constructor | Description |
| :--- | :--- |
| `ChartLegendItem(string Name, ChartColor Color, int Slot, ChartLegendShape Shape, bool Hidden)` | A series in the legend. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Color` (init) | `ChartColor` | Its color. |
| `Dash` (init) | `IReadOnlyList<float>?` | The dashes and gaps the line of the series sets itself, or null when it sets none. An empty list is a solid line. |
| `Hidden` (init) | `bool` | Whether the series is left out of the drawing. |
| `Name` (init) | `string` | The name of the series. |
| `Patterns` (init) | `bool` | Whether the series also differ by a texture and a dash, which come from `ChartLegendItem.Slot`: see `ChartColorScale.Patterns`. |
| `Shape` (init) | `ChartLegendShape` | What to show beside the name. |
| `Slot` (init) | `int` | Its position among the series, which sets its symbol, and its dash or its texture when the chart has patterns. |

#### `ChartLineNode`

`Klyroo.Charts` · record · inherits `ChartShapeNode`

A straight line.

| Constructor | Description |
| :--- | :--- |
| `ChartLineNode(double X1, double Y1, double X2, double Y2)` | A straight line. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `X1` (init) | `double` | The x of the start. |
| `X2` (init) | `double` | The x of the end. |
| `Y1` (init) | `double` | The y of the start. |
| `Y2` (init) | `double` | The y of the end. |

#### `ChartMargin`

`Klyroo.Charts` · record

The space around the plot, in pixels. A side that is not set is measured from the labels it has to hold.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Bottom` (init) | `double?` | The space below the plot. |
| `Left` (init) | `double?` | The space left of the plot. |
| `Right` (init) | `double?` | The space right of the plot. |
| `Top` (init) | `double?` | The space above the plot. |

#### `ChartMark`

`Klyroo.Charts` · record

One layer of a chart: rows, and how each becomes a shape. Create marks with `Mark` and set their options with `with { ... }`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Color` (init) | `ChartColor?` | The color of the mark. Defaults to the palette of the chart, in the order of the series. |
| `Focusable` (init) | `bool` | Whether the pointer and the keyboard reach the values of the mark, and the data table lists them. |
| `Id` (init) | `string?` | The name of the layer in the drawing, for styles and tests. |
| `Label` (init) | `string?` | The name of the series the mark draws, in the legend, the tooltip and the data table. Not used when the mark gets its series from its rows (`ColorBy`). |

#### `ChartMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark`

A mark over rows of `T`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `ColorBy` (init) | `Func<T, ChartValue>?` | What splits the rows in series, each with its color. Cells, rectangles and dots also take a number, which picks a color along a scale. |
| `Detail` (init) | `Func<T, string?>?` | A text the tooltip adds to a value, such as the name of the item a dot stands for. |
| `Rows` | `IReadOnlyList<T>` | The rows. |

#### `ChartNode`

`Klyroo.Charts` · record

One thing to draw, at its place in the scene.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Point` (init) | `int` | The position in `ChartScene.Points` of the value this shape stands for, or -1. |

#### `ChartPathNode`

`Klyroo.Charts` · record · inherits `ChartShapeNode`

Any shape, as a path.

| Constructor | Description |
| :--- | :--- |
| `ChartPathNode(ChartPath Path)` | Any shape, as a path. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Path` (init) | `ChartPath` | The outline. |

#### `ChartPoint`

`Klyroo.Charts` · record

One value of the data the reader can reach with the pointer or the keyboard.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Color` (init) | `ChartColor` | The color of the value. |
| `Datum` (init) | `object?` | The row the value comes from. |
| `Fields` (init) | `IReadOnlyList<ChartField>` | What else the tooltip says about the value. |
| `Index` | `int` | The position in `ChartScene.Points`. |
| `Label` (init) | `string` | What the value measures: the label of its axis, or an empty text. |
| `Marker` (init) | `bool` | Whether to put a dot on the value while it has the focus. |
| `Number` (init) | `double?` | The value as a number, or null when it is not one. |
| `Series` (init) | `string?` | The series, or null when the chart does not name one. |
| `Title` (init) | `string` | What names the value: its position on the index axis, or its own name. |
| `Value` (init) | `string` | The value as text. |
| `X` (init) | `double` | The x of the value. |
| `Y` (init) | `double` | The y of the value. |

#### `ChartRectNode`

`Klyroo.Charts` · record · inherits `ChartShapeNode`

A rectangle.

| Constructor | Description |
| :--- | :--- |
| `ChartRectNode(double X, double Y, double Width, double Height, double Radius = 0)` | A rectangle. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Height` (init) | `double` | The height. |
| `Radius` (init) | `double` | The radius of the corners. |
| `Width` (init) | `double` | The width. |
| `X` (init) | `double` | The left side. |
| `Y` (init) | `double` | The top side. |

#### `ChartRegression`

`Klyroo.Charts` · record

A straight line fitted to values, made by `ChartTransform.LinearRegression`.

| Constructor | Description |
| :--- | :--- |
| `ChartRegression(double Slope, double Intercept, double RSquared, IReadOnlyList<ChartXY> Points)` | A straight line fitted to values, made by `ChartTransform.LinearRegression`. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Intercept` (init) | `double` | The value at zero. |
| `Points` (init) | `IReadOnlyList<ChartXY>` | The two ends of the line, for a `Mark.LineY` mark. |
| `RSquared` (init) | `double` | The share of the variation the line accounts for, from 0 to 1. |
| `Slope` (init) | `double` | How much the value changes for one unit of x. |

#### `ChartRenderOptions`

`Klyroo.Charts` · record

What changes between two drawings of one definition, apart from the size.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Culture` (init) | `CultureInfo?` | The culture of every number and date. Null is the current culture. |
| `HiddenSeries` (init) | `IReadOnlyCollection<string>` | The names of the series to leave out, as an interactive legend does. The other series keep their color. |
| `Patterns` (init) | `bool` | Gives every series a texture, a dash and a symbol as well as a color, whatever `ChartColorScale.Patterns` says. |
| `Texts` (init) | `ChartTexts` | The words the chart writes by itself. |

#### `ChartScene`

`Klyroo.Charts` · record

A chart laid out for a size: what to draw, in order, and what the reader can reach. It knows nothing of the renderer.

| Property | Type | Description |
| :--- | :--- | :--- |
| `ColorLegend` (init) | `ChartColorLegend?` | The scale of numbers the colors follow, or null. |
| `Description` (init) | `string` | A sentence that says what the chart shows, for a reader who does not see it. |
| `Focus` (init) | `ChartFocus` | How `ChartScene.Groups` are made: by column, by row, by item or not at all. |
| `Groups` (init) | `IReadOnlyList<ChartFocusGroup>` | The values by tooltip, in the order the arrow keys follow. |
| `Height` (init) | `double` | The height in pixels. |
| `IsEmpty` (init) | `bool` | Whether there is nothing to draw: no row, or no row with a value. |
| `Layers` (init) | `IReadOnlyList<ChartLayer>` | The layers in paint order. |
| `Legend` (init) | `IReadOnlyList<ChartLegendItem>` | The series, empty when the chart shows no legend. |
| `PlotBottom` (init) | `double` | The bottom side of the plot. |
| `PlotLeft` (init) | `double` | The left side of the plot. |
| `PlotRight` (init) | `double` | The right side of the plot. |
| `PlotTop` (init) | `double` | The top side of the plot. |
| `Points` (init) | `IReadOnlyList<ChartPoint>` | The values the reader can reach. |
| `Table` (init) | `ChartTable` | The data as a table. |
| `Width` (init) | `double` | The width in pixels. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `GroupAt(double x, double y, double reach = 40)` | `int` | The tooltip for a position, or -1: the item under it, else the nearest column, row or item within reach. |
| `PointAt(int group, double x, double y)` | `ChartPoint` | The value of a group nearest to a position: the bar or the slice under it, else the closest value. |

#### `ChartSelection`

`Klyroo.Charts` · record

What the reader picked in a chart: a click, a tap, or Enter on the group the arrow keys are on.

| Constructor | Description |
| :--- | :--- |
| `ChartSelection(ChartFocusGroup Group, ChartPoint? Point)` | What the reader picked in a chart: a click, a tap, or Enter on the group the arrow keys are on. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Group` (init) | `ChartFocusGroup` | The column, the row or the item that was picked. |
| `Point` (init) | `ChartPoint?` | The value nearest to the pointer. Null when the keyboard picked a group of several values, which names none of them. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `Row<T>()` | `T?` | The row behind `ChartSelection.Point`, or behind the first value of the group, when it is a `T`; else null. |

#### `ChartShapeNode`

`Klyroo.Charts` · record · inherits `ChartNode`

A shape with a style.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Style` (init) | `ChartStyle` | How the shape is painted. |

#### `ChartStyle`

`Klyroo.Charts` · record

How a shape is painted.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Dash` (init) | `IReadOnlyList<float>?` | The lengths of the dashes and the gaps of the stroke, or null for a solid one. |
| `Fill` (init) | `ChartColor?` | The fill, or null for none. |
| `FillOpacity` (init) | `double` | The opacity of the fill, from 0 to 1. |
| `Gradient` (init) | `ChartGradient?` | What the fill turns into from one side to the other, or null for a flat one. A texture has none. |
| `Stroke` (init) | `ChartColor?` | The stroke, or null for none. |
| `StrokeOpacity` (init) | `double` | The opacity of the stroke, from 0 to 1. |
| `StrokeWidth` (init) | `double` | The width of the stroke in pixels. |
| `Texture` (init) | `int` | The texture of the fill (0 plain, 1 hatch, 2 dots, 3 the other hatch), which tells series apart without their color. |

#### `ChartSvgTheme`

`Klyroo.Charts` · record

The colors of an exported chart, by token.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Background` (init) | `bool` | Whether to paint the background of the page behind the chart. |
| `static Dark` | `ChartSvgTheme` | The default colors of Klyroo.UI on a dark page. |
| `FontFamily` (init) | `string` | The font family of the texts. |
| `static Light` | `ChartSvgTheme` | The default colors of Klyroo.UI on a light page. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `Resolve(ChartColor color)` | `string` | The hex value of the color of a shape. A token the theme does not know takes the primary color. |
| `With(string token, string hex)` | `ChartSvgTheme` | The same theme with another value for a token, such as `primary`, `chart-1` or `background`. |

#### `ChartTable`

`Klyroo.Charts` · record

The data of a chart as a table, which every renderer offers beside the drawing.

| Constructor | Description |
| :--- | :--- |
| `ChartTable(IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows)` | The data of a chart as a table, which every renderer offers beside the drawing. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Headers` (init) | `IReadOnlyList<string>` | The header of each column. |
| `Rows` (init) | `IReadOnlyList<IReadOnlyList<string>>` | The cells of each row. The first one names the row. |
| `Values` (init) | `IReadOnlyList<IReadOnlyList<ChartValue>>` | The cells of `ChartTable.Rows` before they are written: a number, a date, or the text itself when the cell has no single value (a range, a share). Use it to export or to sort the data, where `ChartTable.Rows` holds rounded texts in the culture of the chart. |

#### `ChartTextNode`

`Klyroo.Charts` · record · inherits `ChartNode`

A text on one line, centered vertically on its position.

| Constructor | Description |
| :--- | :--- |
| `ChartTextNode(string Text, double X, double Y)` | A text on one line, centered vertically on its position. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Anchor` (init) | `ChartAnchor` | Which part of the text is at `ChartTextNode.X`. |
| `Color` (init) | `ChartColor` | The color of the text. |
| `Over` (init) | `ChartColor?` | What the text is drawn over, when it can be something else than the page. Over the color of a shape, the text is black or white, whichever reads better, in place of `ChartTextNode.Color`. Over `ChartColor.Background`, it keeps its color and gets an edge in the color of the page, for lines that pass under it. |
| `Rotation` (init) | `double` | The rotation around the position, in degrees, clockwise. |
| `Size` (init) | `double` | The size of the text in pixels. |
| `Strong` (init) | `bool` | Draws the text in a heavier weight. |
| `Text` (init) | `string` | The text. |
| `X` (init) | `double` | The x of the anchor. |
| `Y` (init) | `double` | The y of the middle of the text. |

#### `ChartTexts`

`Klyroo.Charts` · record

The words a chart writes by itself, in English by default. `KlyPlot` of Klyroo.Charts takes them from the locale of Klyroo.UI; for .NET MAUI, or a chart rendered without a component, set them here.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Area` (init) | `string` | The kind of a chart whose main mark is an area. |
| `Bar` (init) | `string` | The kind of a chart whose main mark is a vertical bar. |
| `BarHorizontal` (init) | `string` | The kind of a chart whose main mark is a horizontal bar. |
| `Category` (init) | `string` | The header of the first column of the data table when the axis has no label. |
| `Donut` (init) | `string` | The kind of a pie or donut chart. |
| `HideSeries` (init) | `string` | What a tap on a series of the legend does while the series is shown, for a screen reader. |
| `Legend` (init) | `string` | The name of the legend for a screen reader. |
| `Line` (init) | `string` | The kind of a chart whose main mark is a line. |
| `NoData` (init) | `string` | What a chart without data shows. |
| `Range` (init) | `string` | One series. {0} name, {1} lowest value, {2} highest value. |
| `ReferenceBand` (init) | `string` | One band. {0} its label, {1} one end, {2} the other. |
| `ReferenceLine` (init) | `string` | One line. {0} its label, {1} its value. |
| `References` (init) | `string` | The rules of the chart. {0} the rules, each in `ChartTexts.ReferenceLine` or `ChartTexts.ReferenceBand`. |
| `Scatter` (init) | `string` | The kind of a chart whose main mark is a dot. |
| `ShowSeries` (init) | `string` | What a tap on a series of the legend does while the series is hidden, for a screen reader. |
| `Slice` (init) | `string` | One slice. {0} name, {1} value, {2} share. |
| `Summary` (init) | `string` | The description. {0} kind, {1} number of points, {2} first, {3} last, {4} the series, each in `ChartTexts.Range`. |
| `SummaryDonut` (init) | `string` | The description of a pie. {0} kind, {1} the slices, each in `ChartTexts.Slice`. |
| `Table` (init) | `string` | The button that opens the data table. |
| `Value` (init) | `string` | The name of the values when neither the axis nor a series names them. |

#### `ChartWaterfallStep`

`Klyroo.Charts` · record

A step of a waterfall, made by `ChartTransform.Waterfall`.

| Constructor | Description |
| :--- | :--- |
| `ChartWaterfallStep(string Name, double From, double To, ChartWaterfallKind Kind)` | A step of a waterfall, made by `ChartTransform.Waterfall`. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `From` (init) | `double` | The running total before it, or zero for the final total. |
| `Kind` (init) | `ChartWaterfallKind` | Whether it adds, takes away or is the total. |
| `Name` (init) | `string` | The name of the step. |
| `To` (init) | `double` | The running total after it. |

#### `CustomMark`

`Klyroo.Charts` · record · inherits `ChartMark`

Shapes of your own, placed with the scales of the chart. Created by `Mark.Custom`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `XValues` (init) | `IReadOnlyList<ChartValue>` | Values the x axis has to hold, when no other mark brings them. |
| `YValues` (init) | `IReadOnlyList<ChartValue>` | Values the y axis has to hold, when no other mark brings them. |

#### `DotMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

One symbol per row, at two values: a scatter chart, or bubbles with `DotMark.Size`. Created by `Mark.Dot`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Radius` (init) | `double?` | The radius of a symbol in pixels, or of the largest one with `DotMark.Size` (22 then). |
| `Size` (init) | `Func<T, ChartValue>?` | A third measure, which sets the area of the symbol: twice the size looks twice as large. A missing or negative size gets the smallest symbol. |
| `SizeLabel` (init) | `string?` | What `DotMark.Size` measures, in the tooltip and the data table. |

#### `LineMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

Values joined by a line, one line per series. Created by `Mark.LineY`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Curve` (init) | `ChartCurve` | The shape of the line between two values. |
| `Dash` (init) | `IReadOnlyList<float>?` | The dashes and gaps of the line. By default a line is solid, unless the chart has `ChartColorScale.Patterns`: each series then has its own dash, and an empty list keeps this one solid. |
| `Points` (init) | `bool` | Whether to draw a symbol on each value. |
| `Sort` (init) | `bool` | Whether the values are joined in the order of the x axis. Turn it off to join them in the order of the rows: a path between two measures over time. |
| `TimeGap` (init) | `TimeSpan?` | Break the path when consecutive time coordinates are farther apart than this interval. |
| `Width` (init) | `double` | The width of the line in pixels. |

#### `LinkMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

A segment per row between two places: the wick of a candle, a change between two dates, an arrow. Created by `Mark.Link`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Arrow` (init) | `bool` | Whether to draw a head at the second place. |
| `Width` (init) | `double` | The width of the segment in pixels. |

#### `PieMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

The parts of a whole as slices of a disc, or of a ring with `PieMark.InnerRadius`. It has no axis. Created by `Mark.Pie`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Center` (init) | `string?` | A text in the hole, such as the total. |
| `CenterLabel` (init) | `string?` | A smaller text under `PieMark.Center`. |
| `InnerRadius` (init) | `double` | The radius of the hole, as a share of the radius of the disc from 0 (a pie) to 0.95. |
| `ShowShare` (init) | `bool` | Whether to write its share on each slice that has room for it. |

#### `RadarMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

Several measures of a few things around a center, one outline per series. It has no axis: every spoke has the same scale from zero. Created by `Mark.Radar`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Max` (init) | `double?` | The value of the outer ring. Defaults to a round value above the data. |

#### `RectMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

A rectangle between two values on each axis: the bars of a histogram, or any region. Created by `Mark.RectY` and `Mark.Rect`.

#### `RuleMark`

`Klyroo.Charts` · record · inherits `ChartMark`

A line across the plot at a value, or a band between two: a target, a threshold, a period. Created by `Mark.RuleY`, `Mark.RuleX`, `Mark.BandY` and `Mark.BandX`.

#### `SankeyMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

Quantities that flow from one step to the next, as ribbons whose width is their value. It has no axis. Created by `Mark.Sankey`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `NodeGap` (init) | `double` | The space between two steps of a column, in pixels. |
| `NodeWidth` (init) | `double` | The width of a step in pixels. |

#### `TextMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

A text per row: the label of a value. Created by `Mark.Text`.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Anchor` (init) | `ChartAnchor` | Which part of the text is at the value. |
| `Dx` (init) | `double` | How far right of the value the text is, in pixels. |
| `Dy` (init) | `double` | How far below the value the text is, in pixels. A negative number is above. |
| `Over` (init) | `ChartColor?` | What the text is over. The color of a shape makes the text black or white, whichever reads better on it; `ChartColor.Background` gives the text an edge in the color of the page, so that a line can pass under it. |
| `Size` (init) | `double` | The size of the text in pixels. |
| `Strong` (init) | `bool` | Draws the text in a heavier weight. |

#### `TreemapMark<T>`

`Klyroo.Charts` · record · inherits `ChartMark<T>`

The parts of a whole as tiles whose area is their value. It has no axis. Created by `Mark.Treemap`.

### Structs

#### `ChartColor`

`Klyroo.Charts` · struct

A color of a chart: the name of a Klyroo color token (`"primary"`, `"chart-2"`, a color the app registered) or a hex value (`"#2563eb"`). A token follows the theme, light or dark, in Blazor, in .NET MAUI and in an exported SVG; prefer it to a hex value.

| Constructor | Description |
| :--- | :--- |
| `ChartColor(string value)` | Creates a color from a token name or a `#rrggbb` value. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `static Background` | `ChartColor` | The background of the page. |
| `static Border` | `ChartColor` | The color of grid lines. |
| `static BorderAccented` | `ChartColor` | The color of axis lines. |
| `static Highlighted` | `ChartColor` | The color of headings and emphasis. |
| `IsHexValue` | `bool` | Whether `ChartColor.Value` is a hex value rather than a token. |
| `static Muted` | `ChartColor` | The color of secondary text, which axis labels use. |
| `static Neutral` | `ChartColor` | The neutral semantic color. |
| `static Palette` | `IReadOnlyList<ChartColor>` | The default series colors, in order: the six chart tokens of Klyroo.UI, then the neutral color. |
| `Strength` | `double` | How much of the color there is over the background of the page, from 0 (the background) to 1 (the color). A sequential color scale varies it. |
| `static Text` | `ChartColor` | The default text color. |
| `Value` | `string` | The token name or the hex value. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `WithStrength(double strength)` | `ChartColor` | The same color mixed into the background of the page. |

| Operator | Returns | Description |
| :--- | :--- | :--- |
| `implicit operator ChartColor(string value)` | `ChartColor` | Converts a token name or a hex value. |

#### `ChartField`

`Klyroo.Charts` · struct

A name and its value, in a tooltip or a table.

| Constructor | Description |
| :--- | :--- |
| `ChartField(string Label, string Value)` | A name and its value, in a tooltip or a table. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Label` (init) | `string` | The name, which can be empty. |
| `Value` (init) | `string` | The value as text. |

#### `ChartPathStep`

`Klyroo.Charts` · struct

A step of a path: a verb, the two control points of a curve and the end point.

| Constructor | Description |
| :--- | :--- |
| `ChartPathStep(ChartPathVerb Verb, double X1, double Y1, double X2, double Y2, double X, double Y)` | A step of a path: a verb, the two control points of a curve and the end point. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Verb` (init) | `ChartPathVerb` | What the step does. |
| `X` (init) | `double` | The x of the end point. |
| `X1` (init) | `double` | The x of the first control point. |
| `X2` (init) | `double` | The x of the second control point. |
| `Y` (init) | `double` | The y of the end point. |
| `Y1` (init) | `double` | The y of the first control point. |
| `Y2` (init) | `double` | The y of the second control point. |

#### `ChartTooltipRow`

`Klyroo.Charts` · struct

A line of a tooltip.

| Constructor | Description |
| :--- | :--- |
| `ChartTooltipRow(string Label, string Value, ChartColor? Color)` | A line of a tooltip. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Color` (init) | `ChartColor?` | The color of the series, or null for a line that has none. |
| `Label` (init) | `string` | The series or the name of the field. |
| `Value` (init) | `string` | The value as text. |

#### `ChartValue`

`Klyroo.Charts` · struct

One value read from a row by a channel of a mark: a number, a date or a text. Channels are typed lambdas (`r => r.Revenue`) and the conversions below turn their result into this type, with no reflection and no boxing, so a chart works with NativeAOT and trimming.

| Property | Type | Description |
| :--- | :--- | :--- |
| `IsNone` | `bool` | Whether there is no value. |
| `Kind` | `ChartValueKind` | What the value is. |
| `Number` | `double` | The value on a numeric scale: the number itself, the ticks of a date, or `Double.NaN` for a text or no value. |
| `Time` | `DateTime` | The date and time of a `ChartValueKind.Time` value, as the clock showed it; the default date for any other kind. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `CompareTo(ChartValue other)` | `int` | Orders no value first, then numbers, dates and texts, each in its own order. |
| `static Of(double value)` | `ChartValue` | A number. One that is not finite becomes no value. |
| `static Of(DateTime value)` | `ChartValue` | A date and time, as its clock shows it: the kind and the offset are not used. |
| `static Of(string? value)` | `ChartValue` | A text, or no value for null. |
| `ToText(string? format, CultureInfo culture)` | `string` | The value as a reader sees it. |

| Operator | Returns | Description |
| :--- | :--- | :--- |
| `implicit operator ChartValue(double value)` | `ChartValue` | Converts a number. |
| `implicit operator ChartValue(double? value)` | `ChartValue` | Converts a number, or null to no value. |
| `implicit operator ChartValue(float value)` | `ChartValue` | Converts a number. |
| `implicit operator ChartValue(float? value)` | `ChartValue` | Converts a number, or null to no value. |
| `implicit operator ChartValue(decimal value)` | `ChartValue` | Converts a number. |
| `implicit operator ChartValue(decimal? value)` | `ChartValue` | Converts a number, or null to no value. |
| `implicit operator ChartValue(int value)` | `ChartValue` | Converts a number. |
| `implicit operator ChartValue(int? value)` | `ChartValue` | Converts a number, or null to no value. |
| `implicit operator ChartValue(long value)` | `ChartValue` | Converts a number. |
| `implicit operator ChartValue(long? value)` | `ChartValue` | Converts a number, or null to no value. |
| `implicit operator ChartValue(DateTime value)` | `ChartValue` | Converts a date and time. |
| `implicit operator ChartValue(DateTime? value)` | `ChartValue` | Converts a date and time, or null to no value. |
| `implicit operator ChartValue(DateTimeOffset value)` | `ChartValue` | Converts a date and time with its offset: the chart shows the time of its own clock. |
| `implicit operator ChartValue(DateTimeOffset? value)` | `ChartValue` | Converts a date and time with its offset, or null to no value. |
| `implicit operator ChartValue(DateOnly value)` | `ChartValue` | Converts a date. |
| `implicit operator ChartValue(DateOnly? value)` | `ChartValue` | Converts a date, or null to no value. |
| `implicit operator ChartValue(string? value)` | `ChartValue` | Converts a text, or null to no value. |

#### `ChartXY`

`Klyroo.Charts` · struct

A place on a computed line or curve.

| Constructor | Description |
| :--- | :--- |
| `ChartXY(double X, double Y)` | A place on a computed line or curve. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `X` (init) | `double` | The position. |
| `Y` (init) | `double` | The value. |

### Enums

#### `ChartAnchor`

`Klyroo.Charts` · enum

Where a text sits around its position.

| Value | Description |
| :--- | :--- |
| `Start` | The text starts at the position. |
| `Middle` | The text is centered on the position. |
| `End` | The text ends at the position. |

#### `ChartArrange`

`Klyroo.Charts` · enum

How the series of a bar or area mark share a position.

| Value | Description |
| :--- | :--- |
| `Auto` | Stacked, or drawn from `From` when the mark has one. |
| `Stack` | On top of one another. |
| `Normalize` | On top of one another, as shares of their total. |
| `Center` | Stacked around the middle, as a stream. For areas. |
| `Group` | Side by side. For bars. |
| `Overlap` | Each from zero, over one another. |

#### `ChartCurve`

`Klyroo.Charts` · enum

The shape of a line between two values.

| Value | Description |
| :--- | :--- |
| `Linear` | Straight. |
| `Monotone` | Smooth, and never above or below the values it joins. |
| `Step` | Flat, with the change half way between two values. |
| `StepAfter` | Flat until the next value: the value holds until it changes. |
| `StepBefore` | Flat from the value before: the value was reached at the start of the interval. |

#### `ChartFocus`

`Klyroo.Charts` · enum

What the pointer and the arrow keys move between.

| Value | Description |
| :--- | :--- |
| `Auto` | Chosen from the marks: by column for lines, areas and vertical bars, by row for horizontal bars, by item for the others. |
| `X` | Every value at the nearest x position, together in one tooltip. |
| `Y` | Every value at the nearest y position, together in one tooltip. |
| `Nearest` | The nearest item in both directions. |
| `None` | Nothing: no tooltip, no keyboard movement and no selection. |

#### `ChartLayerKind`

`Klyroo.Charts` · enum

What a layer of a scene holds.

| Value | Description |
| :--- | :--- |
| `Grid` | The grid, under everything else. |
| `Mark` | The shapes of one mark. |
| `Axis` | The lines, labels and titles of the axes. |

#### `ChartLegendShape`

`Klyroo.Charts` · enum

What the legend shows beside the name of a series.

| Value | Description |
| :--- | :--- |
| `Line` | A piece of line with its dash. |
| `Fill` | A square of its color, with its texture if it has one. |
| `Symbol` | The symbol of its dots. |
| `Tint` | A light square with an outline. |
| `Disc` | A disc, as the bubbles of a chart. |

#### `ChartPathVerb`

`Klyroo.Charts` · enum

A step of a `ChartPath`.

| Value | Description |
| :--- | :--- |
| `Move` | Starts a new outline at the end point. |
| `Line` | A straight line to the end point. |
| `Curve` | A cubic curve to the end point, through two control points. |
| `Close` | A line back to the start of the outline. |

#### `ChartScale`

`Klyroo.Charts` · enum

The scale that places the values of an axis.

| Value | Description |
| :--- | :--- |
| `Auto` | Chosen from the data: categories for texts and under bars, time for dates, linear for numbers. |
| `Linear` | Numbers at even distances. |
| `Log` | Numbers by order of magnitude. A value at or below zero has no place on it and is not drawn. |
| `Sqrt` | The square root of numbers, which spreads small values out. Negative values mirror positive ones. |
| `Symlog` | Close to linear around zero and logarithmic away from it: a log scale that takes zero and negative values. |
| `Time` | Dates and times, with ticks on whole minutes, hours, days, weeks, months or years. |
| `Band` | One band per category, as wide as a bar. |
| `Point` | One position per category, without a width. |

#### `ChartValueKind`

`Klyroo.Charts` · enum

What a `ChartValue` holds, which decides the scale an axis picks when none is asked for.

| Value | Description |
| :--- | :--- |
| `None` | No value: a null, or a number that is not finite. A line breaks there and a bar is not drawn. |
| `Number` | A number, placed on a linear scale by default. |
| `Time` | A date and time, placed on a time scale by default. |
| `Category` | A text, placed on a scale of categories. |

#### `ChartWaterfallKind`

`Klyroo.Charts` · enum

What a step of a waterfall does.

| Value | Description |
| :--- | :--- |
| `Increase` | Adds to the running total. |
| `Decrease` | Takes from the running total. |
| `Total` | The final total. |

#### `KlyChartTable`

`Klyroo.Charts` · enum

Where the table with the chart's data goes.

| Value | Description |
| :--- | :--- |
| `Hidden` | Visually hidden, still read by assistive technology. |
| `Visible` | Shown under the chart. |
| `Toggle` | Behind a disclosure under the chart. |

## Klyroo.Charts

Components (2) · Static classes and extensions (1) · Classes (1) · Records (5) · Enums (3)

### Components

#### `KlyChart<TItem, TIndex>`

`Klyroo.Charts` · component · inherits `ComponentBase`

Compiles typed rows and series into a plot definition.

| Parameter | Type | Description |
| :--- | :--- | :--- |
| `AdditionalAttributes` | `IReadOnlyDictionary<string, object>?` | Extra wrapper attributes. |
| `AriaLabel` | `string?` | Accessible name. |
| `Categories` | `IReadOnlyList<KlyChartCategory<TItem>>` | Series to draw. |
| `Center` | `RenderFragment?` | Content inside the donut. |
| `Class` | `string?` | Wrapper classes. |
| `Colors` | `IReadOnlyList<KlyColor>?` | Series palette. |
| `Culture` | `CultureInfo?` | Formatting culture. |
| `Curve` | `KlyChartCurve` | Interpolation for lines and areas. |
| `Data` | `IReadOnlyList<TItem>` | Input rows in display order. |
| `Format` | `Func<double, string>?` | Formats axis values. |
| `Height` | `int` | Plot height in pixels. |
| `Horizontal` | `bool` | Draw bars horizontally. |
| `Index` | `Func<TItem, TIndex>` | Reads the index of a row. |
| `IndexReferences` | `IReadOnlyList<KlyChartIndexReference<TIndex>>?` | Index guides. |
| `IndexScale` | `KlyChartIndexScale?` | How to interpret row indices. |
| `Legend` | `bool?` | Show a legend. |
| `OnSelect` | `EventCallback<KlyChartSelectEventArgs<TItem, TIndex>>` | Raised when a row is picked. |
| `Points` | `bool` | Show markers on lines. |
| `References` | `IReadOnlyList<KlyChartReference>?` | Value guides. |
| `ShowLabels` | `bool` | Label each value in the plot. |
| `Stacked` | `bool` | Stack bars or areas. |
| `Table` | `KlyChartTable` | Data table visibility. |
| `Thickness` | `int` | Donut ring thickness in pixels. |
| `TimeGap` | `TimeSpan?` | Break a time series across longer intervals. |
| `Type` | `KlyChartType` | Chart preset. |
| `Width` | `int` | Plot width in pixels. |
| `XLabel` | `string?` | Index axis title. |
| `YLabel` | `string?` | Value axis title. |

#### `KlyPlot`

`Klyroo.Charts` · component · inherits `KlyComponentBase`

Draws a `ChartDefinition` as SVG, in every render mode: marks, axes, legend, tooltip, keyboard navigation, a generated description and a data table. For one line, area, bar, donut, funnel or scatter chart over a list, `KlyChart` of Klyroo.UI takes less code.

| Parameter | Type | Description |
| :--- | :--- | :--- |
| `Animate` | `bool` | Draws the marks in when the chart appears (`false` by default). A reader who asks their system for less motion sees the chart at once. |
| `AriaDescription` | `string?` | A longer description for a screen reader, in place of the generated one. |
| `AriaLabel` | `string?` | The accessible name of the chart, and the caption of its table. Without it, the generated description is the name. |
| `Culture` | `CultureInfo?` | The culture of the numbers and the dates. Defaults to the one of the locale in effect. |
| `Definition` | `ChartDefinition` | The chart. Keep it in a field and replace it when the data changes: the same instance is not laid out again when the page renders for another reason. |
| `Empty` | `RenderFragment?` | What to show in place of a chart without data. Defaults to a short text in the locale of the page. |
| `Height` | `int` | The height of the drawing in pixels, without the legend and the table. |
| `LegendToggle` | `bool` | Lets the reader hide and show a series from the legend (`true` by default). It needs an interactive render mode; without it the legend is plain text. |
| `OnSelect` | `EventCallback<ChartSelection>` | Raised by a click, a tap, or Enter or Space on the group the arrow keys are on. It needs an interactive render mode. Only a chart with a handler shows a pointer cursor and tells a screen reader that Enter selects. |
| `Responsive` | `bool` | Lays the chart out again for the width it is given, so that texts and lines keep their size (`true` by default). It needs an interactive render mode. |
| `Table` | `KlyChartTable` | Where the table with the data goes. It is always rendered; by default only a screen reader finds it. |
| `Ui` | `KlyPlotUi?` | Per-instance classes of the slots, see `KlyPlotUi`. |
| `Width` | `int` | The width the server draws for, in pixels, before the browser reports the real one. Without scripts the drawing keeps it, and shrinks in a narrower place. |

Also accepts the parameters of `KlyComponentBase`.

### Static classes and extensions

#### `KlyrooChartsServiceCollectionExtensions`

`Klyroo.Charts` · service

Registration of Klyroo.Charts.

| Method | Returns | Description |
| :--- | :--- | :--- |
| `static AddKlyrooCharts(IServiceCollection services, Action<KlyrooChartsOptions>? configure = null)` | `IServiceCollection` | Registers what `KlyPlot` needs: the `KlyrooChartsOptions`, and Klyroo.UI through `AddKlyrooUi()`, so a second call to `AddKlyrooUi()` is not needed. |

### Classes

#### `KlyrooChartsOptions`

`Klyroo.Charts` · class

Options of Klyroo.Charts, set with `services.AddKlyrooCharts(options => ...)`. It is an extension of `KlyrooOptions` (`KlyrooOptions.Extension`), so configure it in code shared by the server and the WebAssembly client.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Patterns` (get, set) | `bool` | Gives the series of every chart a texture, a dash and a symbol as well as a color, for an app that has to be read without its colors. One chart asks for them with `ChartColorScale.Patterns`. |
| `Plot` | `ComponentTheme` | The classes of each slot of `KlyPlot`. Change one with `options.Plot.Slot("legend", "mt-6")`. |

### Records

#### `KlyChartCategory<TItem>`

`Klyroo.Charts` · record

One series of a chart: where its value comes from in a row, and how it is named and colored.

| Constructor | Description |
| :--- | :--- |
| `KlyChartCategory<TItem>(string Key, Func<TItem, double?> Value)` | One series of a chart: where its value comes from in a row, and how it is named and colored. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Color` (init) | `KlyColor?` | The color of the series, through the `--kly-color` tokens. Defaults to the chart's palette, in order. |
| `Key` (init) | `string` | Identifies the series. Also its name when there is no `KlyChartCategory.Label`. |
| `Label` (init) | `string?` | The name shown in the legend, the tooltip and the table. Defaults to `KlyChartCategory.Key`. |
| `OverlayLine` (init) | `bool` | Draw this series as a line over a vertical bar chart. |
| `Size` (init) | `Func<TItem, double?>?` | Opt-in, for `KlyChartType.Scatter`: a third measure of the row that sets the area of its mark (a bubble chart). The largest size of the chart gets the largest bubble and the area grows with the size, so a size twice as large looks twice as large; a missing, zero or negative size gets the smallest mark. The tooltip and the table show it. Other chart types ignore it. |
| `Value` (init) | `Func<TItem, double?>` | The value of the series in a row. `null` leaves a gap. |

#### `KlyChartIndexReference<TIndex>`

`Klyroo.Charts` · record

A reference line or band on the index axis of a `KlyChart` (`IndexReferences`): a release date, a weekend, an incident. On an axis placed by value (`IndexScale`, or a scatter chart) it stands at its value and the axis stretches to include it; on a category axis it stands at the row whose index equals it (a band covers the rows from one to the other), and one that matches no row is left out.

| Constructor | Description |
| :--- | :--- |
| `KlyChartIndexReference<TIndex>(TIndex at, string? label = null)` | A line at an index. |
| `KlyChartIndexReference<TIndex>(TIndex from, TIndex to, string? label = null)` | A band from one index to another. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Color` (init) | `KlyColor?` | The color of the line or band, through the `--kly-color` tokens. Defaults to neutral. |
| `From` (init) | `TIndex` | The index of a line, or one end of a band. |
| `IsBand` (init) | `bool` | Whether it is a band from `KlyChartIndexReference.From` to `KlyChartIndexReference.To` rather than a line. |
| `Label` (init) | `string?` | The text beside the line or in the band, and its name in the description of the chart. Without it, the chart calls it a reference. |
| `To` (init) | `TIndex` | The index of a line, or the other end of a band. |

#### `KlyChartReference`

`Klyroo.Charts` · record

A reference line or band on the value axis of a `KlyChart` (`References`): a target, a threshold, a normal range. It is drawn across the plot behind the series (a band) or over them (a line, dashed), with its label at the end, the value axis stretches to include it, and the chart describes it to a screen reader and in the caption of its data table.

| Constructor | Description |
| :--- | :--- |
| `KlyChartReference(double value, string? label = null)` | A line at a value. |
| `KlyChartReference(double from, double to, string? label = null)` | A band from one value to another. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Color` (init) | `KlyColor?` | The color of the line or band, through the `--kly-color` tokens. Defaults to neutral. |
| `From` (init) | `double` | The value of a line, or one end of a band. |
| `IsBand` (init) | `bool` | Whether it is a band from `KlyChartReference.From` to `KlyChartReference.To` rather than a line. |
| `Label` (init) | `string?` | The text beside the line or in the band, and its name in the description of the chart. Without it, the chart calls it a reference. |
| `To` (init) | `double` | The value of a line, or the other end of a band. |

#### `KlyChartSelectEventArgs<TItem, TIndex>`

`Klyroo.Charts` · record

What `KlyChart` reports: the row of the bar, point or slice that was clicked or chosen with Enter or Space.

| Constructor | Description |
| :--- | :--- |
| `KlyChartSelectEventArgs<TItem, TIndex>(int Row, TIndex Index, string? SeriesKey, int SeriesIndex, double? Value, TItem Item)` | What `KlyChart` reports: the row of the bar, point or slice that was clicked or chosen with Enter or Space. |

| Property | Type | Description |
| :--- | :--- | :--- |
| `Index` (init) | `TIndex` | The value of the row on the x axis (`KlyChart.Index`): a date, a number, a label. The label of the slice with a donut. |
| `Item` (init) | `TItem` | The row of `KlyChart.Data`. |
| `Row` (init) | `int` | The position of the row in `KlyChart.Data`. |
| `SeriesIndex` (init) | `int` | The position of that series in `KlyChart.Categories`, or -1 when the chart has none or the pick named none. |
| `SeriesKey` (init) | `string?` | The `KlyChartCategory.Key` of the series that was picked (the only category of a donut or of a chart with one series), or null when the chart has none or the pick named none (the keyboard on a chart with several series: the handler chooses from `Item`). |
| `Value` (init) | `double?` | The value of that series in the row, or null for a gap or when no series was named. |

#### `KlyPlotUi`

`Klyroo.Charts` · record

Per-instance classes of the slots of `KlyPlot`, merged after the theme and the app configuration.

| Property | Type | Description |
| :--- | :--- | :--- |
| `Caption` (init) | `string?` | Classes merged into the `caption` slot. |
| `Crosshair` (init) | `string?` | Classes merged into the `crosshair` slot. |
| `Details` (init) | `string?` | Classes merged into the `details` slot. |
| `Empty` (init) | `string?` | Classes merged into the `empty` slot. |
| `Halo` (init) | `string?` | Classes merged into the `halo` slot. |
| `Legend` (init) | `string?` | Classes merged into the `legend` slot. |
| `LegendButton` (init) | `string?` | Classes merged into the `legendButton` slot. |
| `LegendItem` (init) | `string?` | Classes merged into the `legendItem` slot. |
| `LegendLabel` (init) | `string?` | Classes merged into the `legendLabel` slot. |
| `LegendSwatch` (init) | `string?` | Classes merged into the `legendSwatch` slot. |
| `Marker` (init) | `string?` | Classes merged into the `marker` slot. |
| `Plot` (init) | `string?` | Classes merged into the `plot` slot. |
| `Root` (init) | `string?` | Classes merged into the `root` slot. |
| `Scale` (init) | `string?` | Classes merged into the `scale` slot. |
| `ScaleLabel` (init) | `string?` | Classes merged into the `scaleLabel` slot. |
| `ScaleSteps` (init) | `string?` | Classes merged into the `scaleSteps` slot. |
| `Summary` (init) | `string?` | Classes merged into the `summary` slot. |
| `Svg` (init) | `string?` | Classes merged into the `svg` slot. |
| `Table` (init) | `string?` | Classes merged into the `table` slot. |
| `TableWrapper` (init) | `string?` | Classes merged into the `tableWrapper` slot. |
| `Td` (init) | `string?` | Classes merged into the `td` slot. |
| `Th` (init) | `string?` | Classes merged into the `th` slot. |
| `Tooltip` (init) | `string?` | Classes merged into the `tooltip` slot. |
| `TooltipIndicator` (init) | `string?` | Classes merged into the `tooltipIndicator` slot. |
| `TooltipLabel` (init) | `string?` | Classes merged into the `tooltipLabel` slot. |
| `TooltipRow` (init) | `string?` | Classes merged into the `tooltipRow` slot. |
| `TooltipTitle` (init) | `string?` | Classes merged into the `tooltipTitle` slot. |
| `TooltipValue` (init) | `string?` | Classes merged into the `tooltipValue` slot. |
| `Tr` (init) | `string?` | Classes merged into the `tr` slot. |

### Enums

#### `KlyChartCurve`

`Klyroo.Charts` · enum

The shape of the line between values of a line or area chart.

| Value | Description |
| :--- | :--- |
| `Linear` | Straight segments between values. |
| `Monotone` | A smooth curve that never overshoots the values. |
| `Step` | The line holds each value until the next one, with right angles. |

#### `KlyChartIndexScale`

`Klyroo.Charts` · enum

How `KlyChart` places its rows along the index axis (`IndexScale`).

| Value | Description |
| :--- | :--- |
| `Category` | One even slot per row, in the order of the data, each labeled with its index: the chart of a list of categories. |
| `Linear` | Each row at its number (an index of a built-in numeric type) on a linear scale rounded out to nice ticks. Rows are joined from the lowest index to the highest, whatever their order in the data. |
| `Time` | Each row at its date and time (an index of type `DateTime`, `DateTimeOffset` or `DateOnly`, nullable or not) on a time scale: a missing day leaves a wider gap, and the ticks fall on whole minutes, hours, days, weeks, months or years labeled for the culture of the chart. Rows are joined from the earliest to the latest, whatever their order in the data. |

#### `KlyChartType`

`Klyroo.Charts` · enum

The kind of chart `KlyChart` draws.

| Value | Description |
| :--- | :--- |
| `Line` | Values joined by a line. |
| `Area` | Values joined by a line with the area under it filled. |
| `Bar` | One bar per value, vertical or, with `Horizontal`, horizontal. |
| `Donut` | One slice per row, sized by the first category. |
| `Funnel` | One horizontal bar per row, sized by the first category relative to the largest one, with the share kept from the previous step: a conversion funnel. Rows are the steps in order. |
| `Scatter` | One mark per value, at the index of its row across and at the value up: the relation between two measures. The index is placed by its number or its date (`IndexScale` defaults to `KlyChartIndexScale.Linear` or `KlyChartIndexScale.Time` for it), the value axis fits the values without starting at zero, and a category with a `KlyChartCategory.Size` draws bubbles. Every mark can be reached with the pointer and the arrow keys. |
