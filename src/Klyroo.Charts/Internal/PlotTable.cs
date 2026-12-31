using Klyroo.UI.Theming;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Klyroo.Charts.Internal;

/// <summary>The data table of a chart. It renders again only when the data, the classes or the caption change.</summary>
internal sealed class PlotTable : IComponent
{
    private RenderHandle _handle;
    private ChartTable? _table;
    private SlotSet? _slots;
    private string _caption = "";

    public void Attach(RenderHandle renderHandle) => _handle = renderHandle;

    public Task SetParametersAsync(ParameterView parameters)
    {
        var table = parameters.GetValueOrDefault<ChartTable>("Data")!;
        var slots = parameters.GetValueOrDefault<SlotSet>("Slots")!;
        var caption = parameters.GetValueOrDefault<string>("Caption")!;
        if (!ReferenceEquals(table, _table) || !ReferenceEquals(slots, _slots) || caption != _caption)
        {
            (_table, _slots, _caption) = (table, slots, caption);
            _handle.Render(Build);
        }
        return Task.CompletedTask;
    }

    private void Build(RenderTreeBuilder b)
    {
        var (table, slots) = (_table!, _slots!);
        b.OpenElement(0, "table");
        b.AddAttribute(1, "class", slots["table"]);
        b.OpenElement(2, "caption");
        b.AddAttribute(3, "class", slots["caption"]);
        b.AddContent(4, _caption);
        b.CloseElement();
        b.OpenElement(5, "thead");
        b.OpenElement(6, "tr");
        b.AddAttribute(7, "class", slots["tr"]);
        foreach (var header in table.Headers)
        {
            b.OpenElement(8, "th");
            b.AddAttribute(9, "scope", "col");
            b.AddAttribute(10, "class", slots["th"]);
            b.AddContent(11, header);
            b.CloseElement();
        }
        b.CloseElement();
        b.CloseElement();
        b.OpenElement(12, "tbody");
        foreach (var row in table.Rows)
        {
            b.OpenElement(13, "tr");
            b.AddAttribute(14, "class", slots["tr"]);
            for (var c = 0; c < row.Count; c++)
            {
                b.OpenElement(15, c < table.RowHeaders ? "th" : "td");
                if (c < table.RowHeaders) b.AddAttribute(16, "scope", "row");
                b.AddAttribute(17, "class", slots[c < table.RowHeaders ? "th" : "td"]);
                b.AddContent(18, row[c]);
                b.CloseElement();
            }
            b.CloseElement();
        }
        b.CloseElement();
        b.CloseElement();
    }
}
