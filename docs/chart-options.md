# Options of the chart

Every option that does not belong to a mark, drawn beside its other values, with its code: scales, axes, colors, the Blazor component, transforms and files. The [options of the marks](mark-options.md) are on their own page.

```text charts="themes"
The theme picker is on https://charts.klyroo.xyz/chart-options/
```

## Scales

`X` and `Y` of a definition take a `ChartAxis`, whose scale is worked out from the data until you choose one.

```text charts="scale-options"
See these options on https://charts.klyroo.xyz/chart-options/#scales
```

## Axes

The other options of a `ChartAxis` are about what the reader sees of it.

```text charts="axis-options"
See these options on https://charts.klyroo.xyz/chart-options/#axes
```

## Colors

`Color` of a definition takes a `ChartColorScale`.

```text charts="color-options"
See these options on https://charts.klyroo.xyz/chart-options/#colors
```

## The chart

These options are on the `ChartDefinition` itself.

```text charts="chart-options"
See these options on https://charts.klyroo.xyz/chart-options/#the-chart
```

## The Blazor component

These are parameters of `KlyPlot`.

```text charts="component-options"
See these options on https://charts.klyroo.xyz/chart-options/#the-blazor-component
```

## Transforms

A function of `ChartTransform` prepares the rows of a mark.

```text charts="transform-options"
See these options on https://charts.klyroo.xyz/chart-options/#transforms
```

## Files

`ChartSvg.Write` writes a chart as an SVG file, with no component and no browser. A `ChartSvgTheme` gives its colors and its font, and `ChartRenderOptions` the rest.

```text charts="export-options"
See these options on https://charts.klyroo.xyz/chart-options/#files
```
