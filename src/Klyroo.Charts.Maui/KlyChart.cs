using System.Globalization;

namespace Klyroo.Charts.Maui;

/// <summary>A native plot configured with a typed preset.</summary>
public partial class KlyChart<TItem, TIndex> : ContentView
{
    /// <summary>Raised when the user selects a plotted value.</summary>
    public event EventHandler<KlyChartSelectEventArgs<TItem, TIndex>>? Selected;

    /// <summary>Content over the hole of the donut.</summary>
    public View? Center { get; init; }

    /// <summary>Input rows in display order.</summary>
    public IReadOnlyList<TItem> Data { get; init; } = [];
    /// <summary>Reads the index of a row.</summary>
    public Func<TItem, TIndex> Index { get; init; } = default!;
    /// <summary>Series to draw.</summary>
    public IReadOnlyList<KlyChartCategory<TItem>> Categories { get; init; } = [];
    /// <summary>Chart preset.</summary>
    public KlyChartType Type { get; init; }
    /// <summary>Interpolation for lines and areas.</summary>
    public KlyChartCurve Curve { get; init; }
    /// <summary>How to interpret row indices.</summary>
    public KlyChartIndexScale? IndexScale { get; init; }
    /// <summary>Break a time series across longer intervals.</summary>
    public TimeSpan? TimeGap { get; init; }
    /// <summary>Label each value in the plot.</summary>
    public bool ShowLabels { get; init; }
    /// <summary>Show markers on lines.</summary>
    public bool Points { get; init; }
    /// <summary>Draw bars horizontally.</summary>
    public bool Horizontal { get; init; }
    /// <summary>Stack bars or areas.</summary>
    public bool Stacked { get; init; }
    /// <summary>Show a legend.</summary>
    public bool? Legend { get; init; }
    /// <summary>Plot height in pixels.</summary>
    public int PlotHeight { get; init; } = 320;
    /// <summary>Plot width in pixels.</summary>
    public int PlotWidth { get; init; } = 640;
    /// <summary>Donut ring thickness in pixels.</summary>
    public int Thickness { get; init; } = 36;
    /// <summary>Accessible name.</summary>
    public string? AccessibleName { get; init; }
    /// <summary>Index axis title.</summary>
    public string? XLabel { get; init; }
    /// <summary>Value axis title.</summary>
    public string? YLabel { get; init; }
    /// <summary>Formatting culture.</summary>
    public CultureInfo? Culture { get; init; }
    /// <summary>Formats axis values.</summary>
    public Func<double, string>? Format { get; init; }
    /// <summary>Data table visibility.</summary>
    public KlyChartTable Table { get; init; }
    /// <summary>Series palette.</summary>
    public IReadOnlyList<KlyColor>? Colors { get; init; }
    /// <summary>Value guides.</summary>
    public IReadOnlyList<KlyChartReference>? References { get; init; }
    /// <summary>Index guides.</summary>
    public IReadOnlyList<KlyChartIndexReference<TIndex>>? IndexReferences { get; init; }

    /// <inheritdoc />
    protected override void OnParentSet()
    {
        base.OnParentSet();
        if (Parent is null || Content is not null) return;
        CompilePreset();
        var plot = new KlyPlot { Definition = _definition, PlotHeight = PlotHeight, MaximumWidthRequest = PlotWidth,
            AccessibleName = AccessibleName, Table = Table, Culture = Culture };
        plot.Selected += (_, e) =>
        {
            if (e.Selection.Row<Point>() is not { } point) return;
            var item = Data[point.Row];
            var named = e.Selection.Point is not null || e.Selection.Group.Points.Count == 1;
            Selected?.Invoke(this, new(point.Row, Index(item), named ? Categories[point.Series].Key : null,
                named ? point.Series : -1, named ? point.Y : null, item));
        };
        if (Type == KlyChartType.Donut && Center is { } center)
        {
            center.InputTransparent = true;
            center.VerticalOptions = LayoutOptions.Center;
            center.HorizontalOptions = LayoutOptions.Center;
            Content = new Grid { Children = { plot, center } };
        }
        else Content = plot;
    }
}
