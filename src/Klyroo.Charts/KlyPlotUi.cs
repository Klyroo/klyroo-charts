using Klyroo.UI.Theming;

namespace Klyroo.Charts;

/// <summary>Per-instance classes of the slots of <see cref="KlyPlot"/>, merged after the theme and the app configuration.</summary>
public sealed record KlyPlotUi : IKlySlotOverrides
{
    /// <summary>Classes merged into the <c>root</c> slot.</summary>
    public string? Root { get; init; }
    /// <summary>Classes merged into the <c>plot</c> slot.</summary>
    public string? Plot { get; init; }
    /// <summary>Classes merged into the <c>svg</c> slot.</summary>
    public string? Svg { get; init; }
    /// <summary>Classes merged into the <c>crosshair</c> slot.</summary>
    public string? Crosshair { get; init; }
    /// <summary>Classes merged into the <c>halo</c> slot.</summary>
    public string? Halo { get; init; }
    /// <summary>Classes merged into the <c>marker</c> slot.</summary>
    public string? Marker { get; init; }
    /// <summary>Classes merged into the <c>selection</c> slot.</summary>
    public string? Selection { get; init; }
    /// <summary>Classes merged into the <c>empty</c> slot.</summary>
    public string? Empty { get; init; }
    /// <summary>Classes merged into the <c>tooltip</c> slot.</summary>
    public string? Tooltip { get; init; }
    /// <summary>Classes merged into the <c>tooltipTitle</c> slot.</summary>
    public string? TooltipTitle { get; init; }
    /// <summary>Classes merged into the <c>tooltipRow</c> slot.</summary>
    public string? TooltipRow { get; init; }
    /// <summary>Classes merged into the <c>tooltipIndicator</c> slot.</summary>
    public string? TooltipIndicator { get; init; }
    /// <summary>Classes merged into the <c>tooltipLabel</c> slot.</summary>
    public string? TooltipLabel { get; init; }
    /// <summary>Classes merged into the <c>tooltipValue</c> slot.</summary>
    public string? TooltipValue { get; init; }
    /// <summary>Classes merged into the <c>controls</c> slot.</summary>
    public string? Controls { get; init; }
    /// <summary>Classes merged into the <c>control</c> slot.</summary>
    public string? Control { get; init; }
    /// <summary>Classes merged into the <c>controlIcon</c> slot.</summary>
    public string? ControlIcon { get; init; }
    /// <summary>Classes merged into the <c>legend</c> slot.</summary>
    public string? Legend { get; init; }
    /// <summary>Classes merged into the <c>legendItem</c> slot.</summary>
    public string? LegendItem { get; init; }
    /// <summary>Classes merged into the <c>legendButton</c> slot.</summary>
    public string? LegendButton { get; init; }
    /// <summary>Classes merged into the <c>legendSwatch</c> slot.</summary>
    public string? LegendSwatch { get; init; }
    /// <summary>Classes merged into the <c>legendLabel</c> slot.</summary>
    public string? LegendLabel { get; init; }
    /// <summary>Classes merged into the <c>scale</c> slot.</summary>
    public string? Scale { get; init; }
    /// <summary>Classes merged into the <c>scaleLabel</c> slot.</summary>
    public string? ScaleLabel { get; init; }
    /// <summary>Classes merged into the <c>scaleSteps</c> slot.</summary>
    public string? ScaleSteps { get; init; }
    /// <summary>Classes merged into the <c>details</c> slot.</summary>
    public string? Details { get; init; }
    /// <summary>Classes merged into the <c>summary</c> slot.</summary>
    public string? Summary { get; init; }
    /// <summary>Classes merged into the <c>tableWrapper</c> slot.</summary>
    public string? TableWrapper { get; init; }
    /// <summary>Classes merged into the <c>table</c> slot.</summary>
    public string? Table { get; init; }
    /// <summary>Classes merged into the <c>caption</c> slot.</summary>
    public string? Caption { get; init; }
    /// <summary>Classes merged into the <c>tr</c> slot.</summary>
    public string? Tr { get; init; }
    /// <summary>Classes merged into the <c>th</c> slot.</summary>
    public string? Th { get; init; }
    /// <summary>Classes merged into the <c>td</c> slot.</summary>
    public string? Td { get; init; }

    string? IKlySlotOverrides.For(string slot) => slot switch
    {
        "root" => Root,
        "plot" => Plot,
        "svg" => Svg,
        "crosshair" => Crosshair,
        "halo" => Halo,
        "marker" => Marker,
        "selection" => Selection,
        "empty" => Empty,
        "tooltip" => Tooltip,
        "tooltipTitle" => TooltipTitle,
        "tooltipRow" => TooltipRow,
        "tooltipIndicator" => TooltipIndicator,
        "tooltipLabel" => TooltipLabel,
        "tooltipValue" => TooltipValue,
        "controls" => Controls,
        "control" => Control,
        "controlIcon" => ControlIcon,
        "legend" => Legend,
        "legendItem" => LegendItem,
        "legendButton" => LegendButton,
        "legendSwatch" => LegendSwatch,
        "legendLabel" => LegendLabel,
        "scale" => Scale,
        "scaleLabel" => ScaleLabel,
        "scaleSteps" => ScaleSteps,
        "details" => Details,
        "summary" => Summary,
        "tableWrapper" => TableWrapper,
        "table" => Table,
        "caption" => Caption,
        "tr" => Tr,
        "th" => Th,
        "td" => Td,
        _ => null,
    };
}
