namespace Klyroo.Charts.Maui;

/// <summary>What the user tapped in a <see cref="KlyPlot"/>.</summary>
/// <param name="selection">The group and the value under the finger.</param>
public sealed class KlyPlotSelectedEventArgs(ChartSelection selection) : EventArgs
{
    /// <summary>The group and the value under the finger.</summary>
    public ChartSelection Selection { get; } = selection;
}
