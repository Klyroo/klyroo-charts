# FAQ

## The chart has no colors, or its texts are unstyled

The Klyroo.UI stylesheets are missing, or `klyroo-charts.css` comes before them. See [Installation](../README.md#installation).

## The chart does not fill its container

It needs an interactive render mode to know the width. In static SSR it is drawn at `Width` (640 by default) and centered: set `Width` to the usual width of the place.

## No tooltip shows

The browser module did not load. Check that the page has the script of Blazor (`blazor.web.js` or its equivalent), and that nothing blocks `_content/Klyroo.Charts/Klyroo.Charts.lib.module.js`. A chart with `Focus = ChartFocus.None` has none by design.

## The chart does not zoom

`Zoom` and `Brush` need an interactive render mode. The wheel zooms with Ctrl, or once the chart has the focus: alone, it scrolls the page.

## The chart is laid out again on each render of the page

The definition is created in the markup or in a property. Keep it in a field, and replace it when the data changes.

## `InvalidOperationException` about a scale

An axis was given a scale that cannot place its values, such as texts on `ChartScale.Linear`. Remove `Scale` to let the data choose.

## A native chart throws for a color

`KlyTheme` of Klyroo.UI.Maui knows the semantic colors. The `chart-1` to `chart-6` tokens follow them. Register any other name with `KlyTheme.Register`.

## What is not included

- Drawing on a canvas or with WebGL in the browser. Reduce large data instead: see [Large data](guides.md#large-data).
- Animation between two states of the data (`Animate` is an entrance), maps and force-directed graphs.
- PNG or PDF export. `ChartSvg` writes an SVG that other tools convert.
- Arrow keys through the values in the native package: its legend, its zoom and its table have buttons, and a screen reader has the description and the table.
