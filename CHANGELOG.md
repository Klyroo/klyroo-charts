# Changelog

All notable changes to this project are documented in this file. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.2.0-preview.1]

### Breaking

- Chart presets and `KlyChartTable` move from UI to Charts. Presets compile to plot marks and use the same keyboard handling and data table as `KlyPlot`. A funnel uses horizontal bars. Use `TimeGap` on line and area marks to break a series across missing intervals.

### Added

- [Chart examples](https://charts.klyroo.xyz/examples/): 68 charts with their code, in eight themes, light and dark. The page is `docs/examples.md`.
- Two pages draw every option beside its other values, 97 examples with their code: [options of the marks](https://charts.klyroo.xyz/mark-options/) and [options of the chart](https://charts.klyroo.xyz/chart-options/). The [documentation](https://charts.klyroo.xyz/documentation/) opens on all the charts, and each guide shows what it draws.
- A second y axis on the right: `Axis = ChartYAxis.Secondary` on a mark, and `ChartDefinition.Y2`. The legend, the tooltip, the table and the description say which series is read on it.
- Small multiples: `FacetBy` on a mark draws a panel for each value of a field, and `ChartDefinition.Facet` sets the columns, the order, the titles and whether the panels share their axes. The arrow keys, the table and the description know the panels.
- `ChartScene.Panels` and `PanelAt`, `Panel` on a layer, a point and a group, and `ChartTable.RowHeaders`.
- Zoom: `ChartDefinition.Zoom` lets the reader zoom and move a chart with the wheel, a drag, two fingers, the keyboard or buttons. `KlyPlot.Viewport` binds the part that shows, in values of the data, and `ZoomControls` removes the buttons. The browser previews a gesture while .NET draws.
- Selection: `ChartDefinition.Brush` lets the reader select a part of a chart, with the pointer or the keyboard. `KlyPlot.Brush` binds it, in values of the data.
- `ChartScene.InvertX`, `InvertY`, `Zoom`, `Pan` and `Select`, and `Viewport` and `Brush` of `ChartRenderOptions`, for exports and renderers of your own.
- The same in .NET MAUI: two fingers zoom, one moves or selects, and `Viewport` and `Brush` bind both ways.
- In .NET MAUI: `EmptyContent` for a chart without data, `Patterns`, and an announcement of the value a finger reaches.
- `Selection`, `Controls`, `Control` and `ControlIcon` of `KlyPlotUi`.
- `ChartLegendItem.Text` and `Axis`, and `ChartPoint.Axis`.
- `KlyrooChartsOptions.Texts`, to change the words of every chart.
- `KlyPlot.Animate`: the marks draw themselves in when the chart appears, unless the reader asks their system for less motion.
- `ChartStyle.Gradient` and `ChartGradient`, for a shape that fades or goes from one color to another.
- `AreaMark.Fade`: a surface alone fades toward its axis. `false` keeps one tone.
- `TextMark.Over` and `ChartTextNode.Over`: what is under a text, so that it is black or white over a shape, or has an edge over lines.
- `Patterns` of `ChartColorScale`, `ChartRenderOptions` and `KlyrooChartsOptions`: a texture, a dash and a symbol for each series.
- `KlyPlotUi.Halo`: the ring around the value the pointer is on.
- `ChartLegendItem.Dash`: the dash that the line of a series sets itself.

### Changed

- A new look for every chart, in Blazor, .NET MAUI and SVG files:
  - Colors are more vivid, have a contrast of 3 to 1 on the page, and are light and dark in turn, so that two series side by side differ in more than their hue. Shades between two colors are even to the eye.
  - Lines are 2.5 pixels wide, areas fade, bars and slices have rounded ends and a gap between them, bubbles are see-through discs, dots have a ring, treemap tiles are solid and Sankey ribbons go from the color of one step to that of the next.
  - The grid is quieter, and heatmaps have no axis lines around them.
  - A text over a shape is black or white, whichever has the higher contrast: 4.5 to 1 or more.
  - Pointing at a value fades the others, the tooltip glides from one to the next, and the crosshair is only on charts with lines or dots.
- Series no longer have a texture or a dash until you ask for `Patterns`. To keep them in every chart: `AddKlyrooCharts(options => options.Patterns = true)`.
- The defaults of `BarMark.Radius` (5), `BarMark.MaxWidth` (56), `CellMark.Radius` (4), `LineMark.Width` (2.5), `AreaMark.Opacity` (0.35, and 0.9 for a stack) and `ChartAxis.Padding`.
- The legend of the native `KlyPlot` is made of buttons, for a keyboard and a screen reader. The one that is pressed keeps the focus.
- `Klyroo.Charts.Maui` declares `IsTrimmable`.

### Fixed

- The summary, the table and the arrow keys of a bubble chart follow the order of the rows. They followed the sizes, because the largest bubble is drawn first.
- The size of a bubble without a `SizeLabel`, and so of every `KlyChart` scatter with a `Size`, is named "Size of Sedans" in the tooltip, the table and for a screen reader. It was a number alone. `ChartTexts.SizeOf` changes the words.
- In a published WebAssembly app, a chart follows the size of its container again, and a click, a zoom and a selection reach the app: trimming removed the arguments of these events.
- `KlyPlotUi.Halo` reaches the ring around a value. It had no effect.
- The legend shows the dash of a line that sets its own `Dash`: a solid line had a dashed entry.
- An area or a bar on an axis with `Zero = false` is cut at the edge of the plot. It went on below it, to the place of zero.
- A `Symlog` scale has its ticks on zero and on powers of ten. A wide scale had only one of them on each side.

## [0.1.0-preview.4]

The first release. It has the version of the other Klyroo packages, and works with Klyroo.UI 0.1.0-preview.4.

### Added

- `Klyroo.Charts.Core`: `ChartDefinition` with 21 mark factories (`Mark`), eight scales, a color scale for series and one for numbers, `ChartTransform`, and `ChartSvg` to write a chart as an SVG file. `ChartTable.Values` gives the numbers and dates behind the texts of the data table, for an export. No dependency, trimmable and NativeAOT compatible.
- `Klyroo.Charts`: `KlyPlot`, which draws a definition as SVG in every Blazor render mode, with a tooltip, keyboard navigation, a legend that hides series, a data table and a generated description in the languages of Klyroo.UI.
- `Klyroo.Charts.Maui`: `KlyPlot` for native .NET MAUI apps, which draws the same definition on a native canvas.
