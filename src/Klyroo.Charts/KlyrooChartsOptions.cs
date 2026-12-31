using Klyroo.UI.Theming;

namespace Klyroo.Charts;

/// <summary>
/// Options of Klyroo.Charts, set with <c>services.AddKlyrooCharts(options =&gt; ...)</c>. It is an extension of <see cref="KlyrooOptions"/>
/// (<see cref="KlyrooOptions.Extension{T}"/>), so configure it in code shared by the server and the WebAssembly client.
/// </summary>
public sealed class KlyrooChartsOptions : Klyroo.UI.Theming.IKlyThemeExtension
{
    IEnumerable<Klyroo.UI.Theming.ComponentTheme> Klyroo.UI.Theming.IKlyThemeExtension.AllThemes => [Plot];

    /// <summary>The classes of each slot of <see cref="KlyPlot"/>. Change one with <c>options.Plot.Slot("legend", "mt-6")</c>.</summary>
    public ComponentTheme Plot { get; } = PlotTheme.Create();

    /// <summary>
    /// Gives the series of every chart a texture, a dash and a symbol as well as a color, for an app that has to be read without its colors. One chart asks for them with
    /// <see cref="ChartColorScale.Patterns"/>.
    /// </summary>
    public bool Patterns { get; set; }

    /// <summary>
    /// Changes the words of every chart. It receives the code of the locale in effect (<c>"fr"</c>) and the words in that language, and returns the ones to use, usually
    /// <c>(code, texts) =&gt; texts with { ... }</c>.
    /// </summary>
    public Func<string, ChartTexts, ChartTexts>? Texts { get; set; }
}
