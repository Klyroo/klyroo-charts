# Klyroo.Charts.Maui

`KlyPlot` for native .NET MAUI apps: the chart definitions of `Klyroo.Charts.Core` drawn on a `GraphicsView`, with no web view and no Blazor. It is built from source and is not on NuGet, like the other native packages of Klyroo.

## Use

Reference the project next to a clone of `klyroo-ui`:

```xml
<ProjectReference Include="..\klyroo-charts\src\Klyroo.Charts.Maui\Klyroo.Charts.Maui.csproj" />
```

```csharp
using Klyroo.Charts;
using Klyroo.Charts.Maui;
using Klyroo.UI.Maui;

var plot = new KlyPlot
{
    Definition = new()
    {
        Marks = [Mark.BarY(sales, s => s.Month, s => s.Revenue) with { ColorBy = s => s.Region }],
        Y = new() { Label = "Revenue", Format = "C0" },
    },
    AccessibleName = "Revenue by region",
    Table = KlyChartTable.Toggle,
};
plot.Selected += (_, e) => Open(e.Selection.Row<Sale>());
```

Every property is bindable, so `Definition="{Binding Chart}"` works in XAML.

## Zoom and select

With `Zoom` on the definition, two fingers zoom and one moves the chart once it is zoomed. A finger that goes the other way scrolls the page. The buttons under the chart do the same for a keyboard or a screen reader: `ZoomControls="False"` removes them. With `Brush`, one finger selects, a tap clears, and two fingers zoom and move.

```csharp
var plot = new KlyPlot { Definition = chart with { Zoom = ChartAxes.X } };
plot.SetBinding(KlyPlot.ViewportProperty, static (Report r) => r.View, mode: BindingMode.TwoWay);
```

`Viewport` and `Brush` bind both ways, and raise `ViewportChanged` and `BrushChanged`.

## Empty charts and patterns

`EmptyContent` is a view to show when there is no data, in place of the words of `ChartTexts.NoData`:

```csharp
var plot = new KlyPlot { Definition = chart, EmptyContent = new KlyButton { Text = "Add a sale" } };
```

`Patterns` gives each series a texture and a dash as well as a color. Set it for every chart of an app in a style:

```xml
<Style TargetType="charts:KlyPlot">
    <Setter Property="Patterns" Value="True" />
</Style>
```

## Accessibility

The drawing has a generated description. A screen reader hears the value a finger reaches, what a zoom shows and what is selected. The entries of the legend, the zoom buttons and the button of the table are native buttons, so a keyboard and a screen reader can use them. The keyboard does not go through the values: offer the table with `Toggle` or `Visible`.

## Differences with the Blazor component

| | Blazor | Native |
| :--- | :--- | :--- |
| Height of the drawing | `Height` | `PlotHeight` |
| Accessible name | `AriaLabel` | `AccessibleName` |
| Selection | `OnSelect` | `Selected` |
| Words | from the locale of Klyroo.UI | in English, or `Texts` |
| Empty chart | `Empty` | `EmptyContent` |
| Patterns for the whole app | `KlyrooChartsOptions.Patterns` | a style that sets `Patterns` |
| Hidden table (`KlyChartTable.Hidden`) | in the page for a screen reader | not built: use `Toggle` or `Visible` |
| Arrow keys | yes | no |
| Reset of the zoom | the button, `0` or a double-click | the button |
| Selection with the keyboard | yes | no |
| Styles | `Ui`, `Class` and the theme slots | the colors of `KlyTheme` |

The `chart-1` to `chart-6` tokens follow primary, secondary, info, error, success and warning unless you register them with `KlyTheme.Register`.
