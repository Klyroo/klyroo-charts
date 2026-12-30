# Changelog

All notable changes to this project are documented in this file. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- [Chart examples](https://charts.klyroo.xyz/examples/): 68 charts with their code, in eight themes, light and dark. The page is `docs/examples.md`.
- `ChartLegendItem.Dash`: the dash that the line of a series sets itself.

### Fixed

- The legend shows the dash of a line that sets its own `Dash`: a solid line had a dashed entry.
- An area or a bar on an axis with `Zero = false` is cut at the edge of the plot. It went on below it, to the place of zero.
- A `Symlog` scale has its ticks on zero and on powers of ten. A wide scale had only one of them on each side.

## [0.1.0-preview.4]

The first release. It has the version of the other Klyroo packages, and works with Klyroo.UI 0.1.0-preview.4.

### Added

- `Klyroo.Charts.Core`: `ChartDefinition` with 21 mark factories (`Mark`), eight scales, a color scale for series and one for numbers, `ChartTransform`, and `ChartSvg` to write a chart as an SVG file. `ChartTable.Values` gives the numbers and dates behind the texts of the data table, for an export. No dependency, trimmable and NativeAOT compatible.
- `Klyroo.Charts`: `KlyPlot`, which draws a definition as SVG in every Blazor render mode, with a tooltip, keyboard navigation, a legend that hides series, a data table and a generated description in the languages of Klyroo.UI.
- `Klyroo.Charts.Maui`: `KlyPlot` for native .NET MAUI apps, which draws the same definition on a native canvas.
