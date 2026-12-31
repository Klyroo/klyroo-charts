# Klyroo.Charts

Composable charts for .NET developers: describe a chart once with typed marks and scales, and draw it in Blazor, in native .NET MAUI or in an SVG file.

[![CI](https://github.com/klyroo/klyroo-charts/actions/workflows/ci.yml/badge.svg)](https://github.com/klyroo/klyroo-charts/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/klyroo/klyroo-charts/blob/main/LICENSE) [![Docs](https://img.shields.io/badge/docs-charts.klyroo.xyz-3b82f6)](https://charts.klyroo.xyz/) [![Discord](https://img.shields.io/badge/discord-join%20the%20community-5865F2?logo=discord&logoColor=white)](https://klyroo.xyz/discord/)

**[Documentation](https://charts.klyroo.xyz/)** · **[Chart examples](https://charts.klyroo.xyz/examples/)** · [Getting started](docs/getting-started.md) · [Guides](docs/guides.md) · [Concepts](docs/concepts.md) · [Contributing](CONTRIBUTING.md) · **[Discord](https://klyroo.xyz/discord/)**

Most chart components ask you to pick a kind of chart, then fight its options. Klyroo.Charts has no kinds: a chart is a list of **marks** (bars, lines, dots, rules, cells…) over two **scales**. Put a target line over stacked bars, a regression through a scatter plot or a forecast band behind a line by adding a mark, not by looking for an option. The architecture is inspired by [TanStack Charts](https://tanstack.com/charts/latest); the code, the renderers and the API are written for .NET.

```csharp
var chart = new ChartDefinition
{
    Marks =
    [
        Mark.BarY(sales, s => s.Month, s => s.Revenue) with { ColorBy = s => s.Region },
        Mark.RuleY(55_000, "Target"),
    ],
    Y = new() { Label = "Revenue", Format = "C0" },
};
```

```razor
<KlyPlot Definition="chart" AriaLabel="Revenue by region" />
```

## KlyChart or KlyPlot?

[Klyroo.UI](https://github.com/klyroo/klyroo-ui) already has `KlyChart`, and it stays the shortest way to one line, area, bar, donut, funnel or scatter chart over a list. Use `KlyPlot` when you need several kinds of marks in one chart, a kind `KlyChart` does not draw (heatmap, histogram, box plot, candlesticks, waterfall, radar, treemap, sankey), another scale (log, square root, symlog), colors along a range of numbers, or the chart as an SVG file. Both follow the same theme and sit side by side.

## Features

- **A grammar, not a list of kinds**: 21 mark factories over shared scales. Each mark has its own rows and typed lambdas, so marks over different data share one chart.
- **One definition, three renderers**: SVG in Blazor, a native canvas in .NET MAUI without a web view, and a standalone SVG file for a report, an e-mail or a test.
- **Works without JavaScript**: the server draws the chart in static SSR. A small module, loaded by Blazor, adds the tooltip and the arrow keys in the browser, with no round trip.
- **Accessible by default**: a generated description, a data table, keyboard navigation with announcements, colors with enough contrast that differ in lightness as well as in hue, and textures and dashes when you ask for them.
- **Themed by tokens**: colors are names such as `chart-1` or `primary`, so a chart follows the theme and the dark mode of Klyroo.UI. A color that is neither a token nor a hex value is refused.
- **Scales that read well**: linear, log, square root, symlog, time, band and point, with round ticks in the culture of the page, labels that never overlap, and margins measured from them.
- **Transforms included**: bins, moving average, linear regression, density, quantiles, waterfall, folding and downsampling, as plain functions over your rows.
- **Headless core**: `Klyroo.Charts.Core` has no dependency and no reflection. It is trimmable, NativeAOT compatible, and testable without a renderer.

## Packages

| Package | Description |
| :--- | :--- |
| `Klyroo.Charts.Core` | Chart definitions, scales, layout, transforms and SVG export. No UI dependency. |
| `Klyroo.Charts` | `KlyPlot` for Blazor Web Apps and .NET MAUI Blazor Hybrid. Depends on `Klyroo.Charts.Core` and `Klyroo.UI`. |

For native .NET MAUI apps without a `BlazorWebView`, the repository also includes [`Klyroo.Charts.Maui`](src/Klyroo.Charts.Maui/README.md) (built from source over `Klyroo.Charts.Core` and `Klyroo.UI.Maui`).

## Prerequisites

- **The .NET 10 or .NET 11 SDK**, and an app that targets `net10.0` or `net11.0`.
- **For `Klyroo.Charts`, a Blazor app with Klyroo.UI set up**: its stylesheets in `<head>` and `<KlyApp>` around the body, as described in the [Klyroo.UI installation](https://github.com/klyroo/klyroo-ui#installation).
- **An interactive render mode** for a chart that follows the width of its container, for the legend that hides series and for `OnSelect`. Static SSR has the drawing, the tooltip, the arrow keys and the table.

To build this repository you need the .NET 11 SDK and a clone of `klyroo-ui` in the same parent folder. See [Contributing](CONTRIBUTING.md).

## Installation

```bash
dotnet add package Klyroo.Charts --prerelease
```

Register the services in `Program.cs` (and in the `.Client` project with WebAssembly or Auto), or in `MauiProgram.cs` of a Blazor Hybrid app:

```csharp
using Klyroo.Charts;

builder.Services.AddKlyrooCharts();
```

Add `@using Klyroo.Charts` to `_Imports.razor`, and the stylesheet after those of Klyroo.UI:

```razor
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.preflight.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.Charts/klyroo-charts.css"]" />
```

## Documentation

| | |
| :--- | :--- |
| [Getting started](docs/getting-started.md) | A first chart, step by step |
| [Guides](docs/guides.md) | One recipe per kind of chart and per task |
| [Concepts](docs/concepts.md) | Marks, scales, scenes and the design decisions |
| [Platforms](docs/platforms.md) | Render modes, .NET MAUI, NativeAOT |
| [FAQ](docs/faq.md) | Troubleshooting and limitations |

## Klyroo ecosystem

Klyroo is a family of independent .NET libraries that compose. Each one has its own repository, versions and releases.

| Library | Description |
| :--- | :--- |
| [Klyroo.UI](https://github.com/klyroo/klyroo-ui) | Accessible Blazor components for the web and .NET MAUI Blazor Hybrid, styled with Tailwind CSS v4 |
| [Klyroo.Query](https://github.com/klyroo/klyroo-query) | Typed query model, URL state sync, and IQueryable / EF Core execution |
| [Klyroo.Table](https://github.com/klyroo/klyroo-table) | Data lists with table and card-grid layouts, filters, selection and actions |
| [Klyroo.Form](https://github.com/klyroo/klyroo-form) | Schema-driven forms, validation and wizards |
| **[Klyroo.Charts](https://github.com/klyroo/klyroo-charts)** | Composable charts from one typed definition, for Blazor, native .NET MAUI and SVG files |
| [Klyroo.Dashboard](https://github.com/klyroo/klyroo-dashboard) | Dashboard controller, filters and Blazor blocks: stats, gauges, charts, tables and feeds |
| [Klyroo.Display](https://github.com/klyroo/klyroo-display) | Code highlighting, secret and file list components, media player controls and file preview |
| [Klyroo.Spreadsheet](https://github.com/klyroo/klyroo-spreadsheet) | Import wizard for CSV, TSV, Excel and pasted data, with column and value mapping |
| [Klyroo.Agent](https://github.com/klyroo/klyroo-agent) | Bridge that lets AI agents read and act on Klyroo forms, dashboards and imports |
| [Klyroo.Hotkey](https://github.com/klyroo/klyroo-hotkey) | Server-side .NET client for Hotkey cloud browsers, human handoffs and signed webhooks |
| [Klyroo.Stack](https://github.com/klyroo/klyroo-stack) | Meta-package, MCP documentation server and `dotnet new` templates |

## Contributing

Klyroo.Charts is new and in preview: what is missing or surprising in the API is the most useful thing you can tell us now. A few places to start:

- **Improve the documentation.** Every page of [charts.klyroo.xyz](https://charts.klyroo.xyz/) has an "Edit this page" link to its Markdown file in `docs/`.
- **Join the community on [Discord](https://klyroo.xyz/discord/).** Ask for help, show what you build with Klyroo, and talk with the people who write it.
- **Report what surprised you.** A bug report with a minimal reproduction, or a question in [Discussions](https://github.com/Klyroo/klyroo-charts/discussions), shows us where the library or its docs fall short.

[CONTRIBUTING.md](https://github.com/klyroo/klyroo-charts/blob/main/CONTRIBUTING.md) walks you from a fresh clone to an open pull request, with a map of the code. Please follow the [code of conduct](https://github.com/klyroo/klyroo-charts/blob/main/CODE_OF_CONDUCT.md), and report security issues privately as described in [SECURITY.md](https://github.com/klyroo/klyroo-charts/blob/main/SECURITY.md).

## License

[MIT](https://github.com/klyroo/klyroo-charts/blob/main/LICENSE)
