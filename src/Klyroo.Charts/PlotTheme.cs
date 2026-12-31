using Klyroo.UI.Theming;

namespace Klyroo.Charts;

/// <summary>The default classes of <see cref="KlyPlot"/>. Colors come from <c>data-color</c> (the <c>--kly-color*</c> variables), as in Klyroo.UI. The slots shared with <c>KlyChart</c> have its classes, so the two sit side by side.</summary>
internal static class PlotTheme
{
    private const string Focus = "focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--klyroo-primary-text)";

    // --kly-plot-color, the color of a shape: that of the theme, as vivid as it can be with a contrast of 3 to 1 on the page, and light and dark in turn from one series to the
    // next, so that two neighbors differ for a reader who does not tell their hues apart. The numbers are those of Tone in Klyroo.Charts.Core, for the SVG export and .NET MAUI.
    // They are classes, and not a stylesheet, so that an app that compiles its own Tailwind has them too.
    private const string Tones =
        "[--kly-plot-shift:0] [.dark_&]:[--kly-plot-shift:0.18] [&_[data-color]]:[--kly-plot-color:var(--kly-color-text)] " +
        "[&_:is([data-color=chart-2],[data-color=secondary])]:[--kly-plot-low:0.44] [&_:is([data-color=chart-4],[data-color=error])]:[--kly-plot-low:0.52] [&_:is([data-color=chart-6],[data-color=warning])]:[--kly-plot-low:0.56] " +
        "[&_:is([data-color=chart-1],[data-color=primary],[data-color=chart-3],[data-color=info],[data-color=chart-5],[data-color=success])]:[--kly-plot-low:0.6] " +
        "supports-[color:oklch(from_red_l_c_h)]:[&_[data-color]:not([data-color=neutral])]:[--kly-plot-color:oklch(from_var(--kly-color)_calc(clamp(var(--kly-plot-low,0.57),l_-_var(--kly-plot-shift),var(--kly-plot-low,0.57)_+_0.05)_+_var(--kly-plot-shift))_min(0.21,c_*_1.35)_h)]";

    // Animate: the marks open from the left, or grow in place when they have no axis to follow.
    private const string Entrance =
        "motion-safe:data-[animate=wipe]:[&_[data-mark]]:[clip-path:inset(-1rem)] motion-safe:data-[animate=wipe]:[&_[data-mark]]:[transition:clip-path_900ms_cubic-bezier(0.22,1,0.36,1)] motion-safe:data-[animate=wipe]:[&_[data-mark]]:starting:[clip-path:inset(-1rem_100%_-1rem_-1rem)] " +
        "motion-safe:data-[animate=grow]:[&_[data-mark]]:[transform-box:fill-box] motion-safe:data-[animate=grow]:[&_[data-mark]]:origin-center motion-safe:data-[animate=grow]:[&_[data-mark]]:[transition:opacity_600ms,scale_600ms_cubic-bezier(0.22,1,0.36,1)] motion-safe:data-[animate=grow]:[&_[data-mark]]:starting:[opacity:0] motion-safe:data-[animate=grow]:[&_[data-mark]]:starting:[scale:0.94]";

    public static ComponentTheme Create() =>
        new ComponentTheme("plot", "root", "plot", "svg", "crosshair", "halo", "marker", "selection", "empty", "tooltip", "tooltipTitle", "tooltipRow", "tooltipIndicator", "tooltipLabel", "tooltipValue", "status", "controls", "control", "controlIcon",
                "legend", "legendItem", "legendButton", "legendSwatch", "legendLabel", "scale", "scaleLabel", "scaleSteps", "details", "summary", "tableWrapper", "table", "caption", "tr", "th", "td")
            .Slot("root", "group/plot relative block w-full text-(--klyroo-text) " + Tones + " " + Entrance)
            .Slot("plot", "relative w-full rounded-sm " + Focus)
            .Slot("svg", "block w-full touch-pan-y overflow-visible group-data-selectable/plot:cursor-pointer data-focused:[&_[data-point]:not([data-active])]:opacity-50 motion-safe:[&_[data-point]]:transition-opacity")
            .Slot("crosshair", "pointer-events-none stroke-(--klyroo-border-accented) opacity-70")
            .Slot("halo", "pointer-events-none fill-(--kly-plot-color) opacity-20")
            .Slot("marker", "pointer-events-none fill-(--kly-plot-color) stroke-(--klyroo-bg) stroke-2")
            .Slot("selection", "pointer-events-none fill-(--kly-plot-color)/14 stroke-(--kly-plot-color)/80")
            .Slot("empty", "pointer-events-none absolute inset-0 flex items-center justify-center text-sm text-(--klyroo-text-muted)")
            .Slot("tooltip", "pointer-events-none invisible absolute left-0 top-0 z-10 w-max min-w-36 max-w-full rounded-lg border border-(--klyroo-border) bg-(--klyroo-bg-overlay) px-3 py-2 text-xs text-(--klyroo-text) opacity-0 shadow-xl " +
                             "data-[state=open]:visible data-[state=open]:opacity-100 motion-safe:transition-[opacity,transform] motion-safe:duration-150 motion-safe:ease-out")
            .Slot("tooltipTitle", "mb-1.5 font-semibold text-(--klyroo-text-highlighted)")
            .Slot("tooltipRow", "flex items-center gap-2 leading-5")
            .Slot("tooltipIndicator", "size-2.5 shrink-0 rounded-[3px] bg-(--kly-plot-color)")
            .Slot("tooltipLabel", "text-(--klyroo-text-muted)")
            .Slot("tooltipValue", "ms-auto ps-4 font-semibold tabular-nums text-(--klyroo-text-highlighted)")
            .Slot("status", "sr-only")
            // The order of the arrows is that of the plot, which runs from left to right in every language.
            .Slot("controls", "mt-2 flex items-center justify-end gap-1")
            .Slot("control", "inline-flex size-7 cursor-pointer items-center justify-center rounded-(--klyroo-radius) text-(--klyroo-text-muted) hover:bg-(--klyroo-bg-elevated) hover:text-(--klyroo-text-highlighted) aria-disabled:cursor-default aria-disabled:opacity-40 aria-disabled:hover:bg-transparent aria-disabled:hover:text-(--klyroo-text-muted) " + Focus)
            .Slot("controlIcon", "size-4 shrink-0")
            .Slot("legend", "mt-3 flex flex-wrap items-center justify-center gap-x-5 gap-y-1.5 text-xs text-(--klyroo-text-muted)")
            .Slot("legendItem", "flex items-center gap-1.5")
            // A target of 24 pixels (WCAG 2.5.8), and a line through the name as well as the lighter color once the series is hidden.
            .Slot("legendButton", "flex min-h-6 cursor-pointer items-center gap-1.5 rounded-sm aria-[pressed=false]:line-through aria-[pressed=false]:[&_svg]:opacity-40 " + Focus)
            .Slot("legendSwatch", "h-3 w-5 shrink-0 overflow-visible")
            .Slot("legendLabel", "text-(--klyroo-text)")
            .Slot("scale", "mt-3 flex flex-wrap items-center justify-center gap-2 text-xs tabular-nums text-(--klyroo-text-muted)")
            .Slot("scaleLabel", "text-(--klyroo-text)")
            .Slot("scaleSteps", "h-2 w-40 max-w-full rounded-full")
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
            // Up and down scrolls the page unless the chart needs it. While it is moved, before .NET draws it again, lines keep their width.
            .Variant("gestures", "on", "svg", "select-none group-data-[touch=none]/plot:touch-none group-data-zoomed/plot:cursor-grab group-data-brush/plot:cursor-crosshair data-moving:cursor-grabbing data-moving:[&_[data-move]_*]:[vector-effect:non-scaling-stroke]")
            .Default("table", "hidden");
}
