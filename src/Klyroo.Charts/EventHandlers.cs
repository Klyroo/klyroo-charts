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

/// <summary>Blazor event bindings for plot selection and responsive sizing.</summary>
[EventHandler("onklypick", typeof(KlyPickEventArgs), enableStopPropagation: true, enablePreventDefault: true)]
[EventHandler("onklyresize", typeof(KlyResizeEventArgs), enableStopPropagation: true, enablePreventDefault: true)]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class EventHandlers;
