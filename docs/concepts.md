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

A lambda returns a `ChartValue`, which numbers, dates and texts convert to. A null, a `NaN` or an infinity is a missing value: a line breaks there, and nothing is drawn.

## Scales

All the marks of a chart share two axes and one set of colors. Each mark says which values it needs, then the scale is made to hold them all: this is why a rule at 55 000 makes room for itself. Bars and areas are read by their length, so their axis starts at zero; lines and dots are read by their position, so theirs does not have to. `Zero` changes either.

An axis has one scale. There is no second y axis: two scales side by side suggest a relation that depends only on how they were stretched. Use two charts, or normalize the values.

Text widths are estimated, slightly wide, because the server has no font. Labels that would overlap are tilted, thinned out or shortened.

## Focus

The pointer and the arrow keys move between **groups**: every value of a column for lines and vertical bars, of a row for horizontal bars, or one item for dots, cells and slices. A group is one tooltip, and one sentence for a screen reader. In Blazor, the groups are written in the page, so the browser answers without asking the server. Only a pick and a new width are sent.

## Accessibility

- The drawing has a generated name, or yours, and the numbers are in a table: hidden from view by default, visible or behind a button with `Table`. `ChartScene.Table` holds that table: `Rows` are the texts, and `Values` the numbers and dates they were written from, for an export.
- Series differ by dash, symbol and texture, not by color alone.
- The chart takes the focus once. The arrow keys, Home and End move, Escape closes the tooltip, and each move is announced.
- A hidden series has its name struck through in the legend, and its button says it is not pressed.

## Design decisions

- **Server-drawn SVG rather than a canvas**: it renders in static SSR, stays sharp when printed and follows the theme with CSS. The price is one element per value: see [Large data](guides.md#large-data).
- **Colors are names**: `ChartColor` takes a token or `#rrggbb` and nothing else, so a color that comes from data cannot carry CSS into the page.
- **No animation**: a chart that moves is harder to read and to test, and some readers cannot stand it.
- **The words come from Klyroo.UI**: the description, the hints and the table are in the 12 languages of Klyroo.UI. The native package and the core are in English until you set `ChartTexts`.
