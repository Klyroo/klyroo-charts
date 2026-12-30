using Klyroo.UI.Theming;

namespace Klyroo.Charts;

/// <summary>The default classes of <see cref="KlyPlot"/>. Colors come from <c>data-color</c> (the <c>--kly-color*</c> variables), as in Klyroo.UI. The slots shared with <c>KlyChart</c> have its classes, so the two sit side by side.</summary>
internal static class PlotTheme
{
    private const string Focus = "focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--klyroo-primary-text)";

    public static ComponentTheme Create() =>
        new ComponentTheme("plot", "root", "plot", "svg", "crosshair", "marker", "empty", "tooltip", "tooltipTitle", "tooltipRow", "tooltipIndicator", "tooltipLabel", "tooltipValue", "status",
                "legend", "legendItem", "legendButton", "legendSwatch", "legendLabel", "scale", "scaleLabel", "scaleSteps", "details", "summary", "tableWrapper", "table", "caption", "tr", "th", "td")
            .Slot("root", "group/plot relative block w-full text-(--klyroo-text)")
            .Slot("plot", "relative w-full rounded-sm " + Focus)
            .Slot("svg", "block w-full touch-pan-y overflow-visible group-data-selectable/plot:cursor-pointer [&_[data-active]]:opacity-70 motion-safe:[&_[data-point]]:transition-opacity")
            .Slot("crosshair", "pointer-events-none stroke-(--klyroo-border-accented)")
            .Slot("marker", "pointer-events-none fill-(--klyroo-bg) stroke-(--kly-color-text) stroke-2")
            .Slot("empty", "pointer-events-none absolute inset-0 flex items-center justify-center text-sm text-(--klyroo-text-muted)")
            .Slot("tooltip", "pointer-events-none invisible absolute left-0 top-0 z-10 w-max min-w-32 max-w-full rounded-(--klyroo-radius) border border-(--klyroo-border) bg-(--klyroo-bg-overlay) px-2.5 py-1.5 text-xs text-(--klyroo-text) opacity-0 shadow-lg " +
                             "data-[state=open]:visible data-[state=open]:opacity-100 motion-safe:transition-opacity")
            .Slot("tooltipTitle", "mb-1 font-medium text-(--klyroo-text-highlighted)")
            .Slot("tooltipRow", "flex items-center gap-2")
            .Slot("tooltipIndicator", "size-2.5 shrink-0 rounded-[2px] bg-(--kly-color-text)")
            .Slot("tooltipLabel", "text-(--klyroo-text-muted)")
            .Slot("tooltipValue", "ms-auto ps-3 font-mono font-medium tabular-nums text-(--klyroo-text-highlighted)")
            .Slot("status", "sr-only")
            .Slot("legend", "mt-3 flex flex-wrap items-center justify-center gap-x-4 gap-y-1.5 text-xs text-(--klyroo-text-muted)")
            .Slot("legendItem", "flex items-center gap-1.5")
            // A target of 24 pixels (WCAG 2.5.8), and a line through the name as well as the lighter color once the series is hidden.
            .Slot("legendButton", "flex min-h-6 cursor-pointer items-center gap-1.5 rounded-sm aria-[pressed=false]:line-through aria-[pressed=false]:[&_svg]:opacity-40 " + Focus)
            .Slot("legendSwatch", "h-3 w-5 shrink-0 overflow-visible")
            .Slot("legendLabel", "text-(--klyroo-text)")
            .Slot("scale", "mt-3 flex flex-wrap items-center justify-center gap-2 text-xs tabular-nums text-(--klyroo-text-muted)")
            .Slot("scaleLabel", "text-(--klyroo-text)")
            .Slot("scaleSteps", "h-3 w-36 max-w-full rounded-sm")
            .Slot("details", "mt-4 text-sm")
            .Slot("summary", "w-fit cursor-pointer rounded-sm font-medium text-(--klyroo-text) " + Focus)
            .Slot("table", "min-w-full text-sm")
            .Slot("caption", "sr-only")
            .Slot("tr", "border-b border-(--klyroo-border) last:border-b-0")
            .Slot("th", "px-3 py-2 text-start font-semibold text-(--klyroo-text-highlighted)")
            .Slot("td", "px-3 py-2 tabular-nums text-(--klyroo-text)")
            .Variant("table", "hidden", "tableWrapper", "sr-only")
            .Variant("table", "visible", "tableWrapper", "mt-4 overflow-x-auto rounded-(--klyroo-radius) border border-(--klyroo-border)")
            .Variant("table", "toggle", "tableWrapper", "mt-2 overflow-x-auto rounded-(--klyroo-radius) border border-(--klyroo-border)")
            .Default("table", "hidden");
}
