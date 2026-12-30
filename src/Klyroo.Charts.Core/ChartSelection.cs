namespace Klyroo.Charts;

/// <summary>What the reader picked in a chart: a click, a tap, or Enter on the group the arrow keys are on.</summary>
/// <param name="Group">The column, the row or the item that was picked.</param>
/// <param name="Point">The value nearest to the pointer. Null when the keyboard picked a group of several values, which names none of them.</param>
public sealed record ChartSelection(ChartFocusGroup Group, ChartPoint? Point)
{
    /// <summary>The row behind <see cref="Point"/>, or behind the first value of the group, when it is a <typeparamref name="T"/>; else null.</summary>
    /// <typeparam name="T">The type of the rows of the mark.</typeparam>
    public T? Row<T>() where T : class => (Point ?? Group.Points[0]).Datum as T;
}
