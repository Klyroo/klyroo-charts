using System.ComponentModel;
using Microsoft.AspNetCore.Components;

namespace Klyroo.Charts;

/// <summary>Payload of the <c>kly-pick</c> browser event raised by <see cref="KlyPlot"/> when a bar, point or slice is clicked or chosen with Enter or Space.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class KlyPickEventArgs : EventArgs
{
    /// <summary>The position of the row in the data of the chart.</summary>
    public int Row { get; set; }

    /// <summary>The position of the series the pick landed on, or -1 when the browser could not tell (the chart then takes the first series that has a value in the row).</summary>
    public int Series { get; set; }
}

/// <summary>Payload of the <c>kly-resize</c> browser event raised by <see cref="KlyPlot"/> with the width it is given, so the chart draws itself at that width.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class KlyResizeEventArgs : EventArgs
{
    /// <summary>The width of the chart in CSS pixels.</summary>
    public int Width { get; set; }
}

/// <summary>Payload of the <c>kly-view</c> browser event raised by <see cref="KlyPlot"/> while the reader zooms or moves: the part of each axis to show, as shares of all of it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class KlyViewEventArgs : EventArgs
{
    /// <summary>The left end of the x axis, or null when it does not change.</summary>
    public double? Left { get; set; }
    /// <summary>The right end of the x axis.</summary>
    public double? Right { get; set; }
    /// <summary>The top end of the y axis, or null when it does not change.</summary>
    public double? Top { get; set; }
    /// <summary>The bottom end of the y axis.</summary>
    public double? Bottom { get; set; }
    /// <summary>The number of the request, which the next drawing gives back.</summary>
    public int Request { get; set; }
    /// <summary>Whether the gesture is over.</summary>
    public bool Done { get; set; }
}

/// <summary>Payload of the <c>kly-brush</c> browser event raised by <see cref="KlyPlot"/> when the reader selects: two corners in the drawing.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class KlyBrushEventArgs : EventArgs
{
    /// <summary>The x of the first corner.</summary>
    public double X1 { get; set; }
    /// <summary>The y of the first corner.</summary>
    public double Y1 { get; set; }
    /// <summary>The x of the second corner.</summary>
    public double X2 { get; set; }
    /// <summary>The y of the second corner.</summary>
    public double Y2 { get; set; }
    /// <summary>Whether the selection is cleared: the corners are then not used.</summary>
    public bool Clear { get; set; }
    /// <summary>The number of the request, which the next drawing gives back.</summary>
    public int Request { get; set; }
}

/// <summary>Blazor event bindings of <see cref="KlyPlot"/>: what is picked, the width, the zoom and the selection.</summary>
[EventHandler("onklypick", typeof(KlyPickEventArgs), enableStopPropagation: true, enablePreventDefault: true)]
[EventHandler("onklyresize", typeof(KlyResizeEventArgs), enableStopPropagation: true, enablePreventDefault: true)]
[EventHandler("onklyview", typeof(KlyViewEventArgs), enableStopPropagation: true, enablePreventDefault: true)]
[EventHandler("onklybrush", typeof(KlyBrushEventArgs), enableStopPropagation: true, enablePreventDefault: true)]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class EventHandlers;
