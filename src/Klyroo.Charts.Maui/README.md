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

## Differences with the Blazor component

| | Blazor | Native |
| :--- | :--- | :--- |
| Height of the drawing | `Height` | `PlotHeight` |
| Accessible name | `AriaLabel` | `AccessibleName` |
| Selection | `OnSelect` | `Selected` |
| Words | from the locale of Klyroo.UI | in English, or `Texts` |
| Hidden table (`KlyChartTable.Hidden`) | in the page for a screen reader | not built: use `Toggle` or `Visible` |
| Arrow keys | yes | no |
| Styles | `Ui`, `Class` and the theme slots | the colors of `KlyTheme` |

The `chart-1` to `chart-6` tokens follow primary, secondary, info, error, success and warning unless you register them with `KlyTheme.Register`.
