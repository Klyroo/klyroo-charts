namespace Klyroo.Charts;

/// <summary>Where the table with the chart's data goes.</summary>
public enum KlyChartTable
{
    /// <summary>Visually hidden, still read by assistive technology.</summary>
    Hidden,

    /// <summary>Shown under the chart.</summary>
    Visible,

    /// <summary>Behind a disclosure under the chart.</summary>
    Toggle,
}
