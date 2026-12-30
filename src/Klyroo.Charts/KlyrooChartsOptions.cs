using Klyroo.UI.Theming;

namespace Klyroo.Charts;

/// <summary>
/// Options of Klyroo.Charts, set with <c>services.AddKlyrooCharts(options =&gt; ...)</c>. It is an extension of <see cref="KlyrooOptions"/>
/// (<see cref="KlyrooOptions.Extension{T}"/>), so configure it in code shared by the server and the WebAssembly client.
/// </summary>
public sealed class KlyrooChartsOptions
{
    /// <summary>The classes of each slot of <see cref="KlyPlot"/>. Change one with <c>options.Plot.Slot("legend", "mt-6")</c>.</summary>
    public ComponentTheme Plot { get; } = PlotTheme.Create();
}
