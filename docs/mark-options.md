# Options of the marks

Every option of every mark, drawn beside its other values, with its code. The [options of the chart](chart-options.md) are on their own page: axes, colors, component, transforms and files.

A mark is a record. You create it with a function of `Mark` and set its options with `with { … }`:

```csharp
Mark.LineY(rows, r => r.Day, r => r.Load) with { Curve = ChartCurve.Monotone, Points = true }
```

```text charts="themes"
The theme picker is on https://charts.klyroo.xyz/mark-options/
```

## Every mark

These options are on every mark that takes rows.

```text charts="shared-options"
See these options on https://charts.klyroo.xyz/mark-options/#every-mark
```

## Lines

`Mark.LineY` returns a `LineMark<T>`.

```text charts="line-options"
See these options on https://charts.klyroo.xyz/mark-options/#lines
```

## Areas

`Mark.AreaY` returns an `AreaMark<T>`.

```text charts="area-options"
See these options on https://charts.klyroo.xyz/mark-options/#areas
```

## Bars

`Mark.BarY` and `Mark.BarX` return a `BarMark<T>`.

```text charts="bar-options"
See these options on https://charts.klyroo.xyz/mark-options/#bars
```

## Dots

`Mark.Dot` returns a `DotMark<T>`.

```text charts="dot-options"
See these options on https://charts.klyroo.xyz/mark-options/#dots
```

## Cells and rectangles

`Mark.Cell` returns a `CellMark<T>`. `Mark.RectY` and `Mark.Rect` return a `RectMark<T>`.

```text charts="cell-options"
See these options on https://charts.klyroo.xyz/mark-options/#cells-and-rectangles
```

## Boxes

`Mark.BoxY` and `Mark.BoxX` return a `BoxMark<T>`.

```text charts="box-options"
See these options on https://charts.klyroo.xyz/mark-options/#boxes
```

## Rules, bands and links

`Mark.RuleY`, `Mark.RuleX`, `Mark.BandY` and `Mark.BandX` return a `RuleMark`. `Mark.Link` returns a `LinkMark<T>`.

```text charts="guide-options"
See these options on https://charts.klyroo.xyz/mark-options/#rules-bands-and-links
```

## Texts

`Mark.Text` returns a `TextMark<T>`.

```text charts="text-options"
See these options on https://charts.klyroo.xyz/mark-options/#texts
```

## Custom marks

`Mark.Custom` returns a `CustomMark`, which draws what you want with the scales of the chart.

```text charts="custom-options"
See these options on https://charts.klyroo.xyz/mark-options/#custom-marks
```

## Pies and treemaps

`Mark.Pie` returns a `PieMark<T>`, and `Mark.Treemap` a `TreemapMark<T>`.

```text charts="pie-options"
See these options on https://charts.klyroo.xyz/mark-options/#pies-and-treemaps
```

## Radars and flows

`Mark.Radar` returns a `RadarMark<T>`, and `Mark.Sankey` a `SankeyMark<T>`.

```text charts="flow-options"
See these options on https://charts.klyroo.xyz/mark-options/#radars-and-flows
```
