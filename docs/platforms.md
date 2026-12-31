# Platforms

| | `Klyroo.Charts.Core` | `Klyroo.Charts` | `Klyroo.Charts.Maui` |
| :--- | :--- | :--- | :--- |
| Target frameworks | `net10.0`, `net11.0` | `net10.0`, `net11.0` | `net11.0`, with `-android`, `-ios`, `-maccatalyst` and `-windows` |
| `IsTrimmable` | true | true | not declared |
| `IsAotCompatible` | true | not declared | not declared |
| Depends on | nothing | Core, `Klyroo.UI` | Core, `Klyroo.UI.Maui` |

## Blazor render modes

| | Static SSR | Interactive Server, WebAssembly, Auto |
| :--- | :--- | :--- |
| Drawing, legend, table, description | yes | yes |
| Tooltip and arrow keys | yes, in the browser | yes, in the browser |
| Layout for the width of the container | no: drawn at `Width`, and shrinks in a narrower place | yes |
| Hide a series from the legend | no: the legend is plain text | yes |
| `OnSelect` | no | yes |
| Zoom, move and select by the reader | no | yes |
| `Viewport` and `Brush` set by the app | yes | yes |

The browser part is one module, `Klyroo.Charts.lib.module.js`, which Blazor loads by itself. It uses no `eval`, and the component writes no `style` attribute in its markup, so a strict Content-Security-Policy does not stop the drawing. The tooltip is placed from script, which such a policy allows.

With Interactive Server, a chart sends a message when its width changes, when the reader picks a value and while they zoom, one message at a time. Moving the pointer sends nothing.

## .NET MAUI

Two ways, for two kinds of app:

- **Blazor Hybrid**: use `Klyroo.Charts` as on the web.
- **Native**: use [`Klyroo.Charts.Maui`](../src/Klyroo.Charts.Maui/README.md), which draws on a `GraphicsView` with no web view.

## NativeAOT and trimming

`Klyroo.Charts.Core` has no reflection and passes the NativeAOT and trimming analyzers. `examples/HeadlessChartsExample` is published with NativeAOT by CI, with the whole library.
