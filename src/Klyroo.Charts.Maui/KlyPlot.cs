using System.Globalization;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using MauiGrid = Microsoft.Maui.Controls.Grid;
using MauiLabel = Microsoft.Maui.Controls.Label;

namespace Klyroo.Charts.Maui;

/// <summary>
/// Draws a <see cref="ChartDefinition"/> on a native canvas, with no WebView: the same definition as <c>KlyPlot</c> of Klyroo.Charts for Blazor gives the same
/// chart. A touch shows the tooltip of the nearest value and raises <see cref="Selected"/>, a tap on the legend hides a series, a generated description serves a
/// screen reader, and the numbers can be shown as a table. Two fingers zoom a chart with <see cref="ChartDefinition.Zoom"/>, and one selects a part of a chart with
/// <see cref="ChartDefinition.Brush"/>. For one line, area, bar, donut, funnel or scatter chart over a list, <c>KlyChart</c> of Klyroo.UI.Maui takes less code.
/// </summary>
public class KlyPlot : VerticalStackLayout
{
    /// <summary>Identifies <see cref="Definition"/>.</summary>
    public static readonly BindableProperty DefinitionProperty = Prop<ChartDefinition?>(nameof(Definition), null);
    /// <summary>Identifies <see cref="PlotHeight"/>.</summary>
    public static readonly BindableProperty PlotHeightProperty = Prop(nameof(PlotHeight), 320);
    /// <summary>Identifies <see cref="Table"/>.</summary>
    public static readonly BindableProperty TableProperty = Prop(nameof(Table), KlyChartTable.Hidden);
    /// <summary>Identifies <see cref="LegendToggle"/>.</summary>
    public static readonly BindableProperty LegendToggleProperty = Prop(nameof(LegendToggle), true);
    /// <summary>Identifies <see cref="AccessibleName"/>.</summary>
    public static readonly BindableProperty AccessibleNameProperty = Prop<string?>(nameof(AccessibleName), null);
    /// <summary>Identifies <see cref="Culture"/>.</summary>
    public static readonly BindableProperty CultureProperty = Prop<CultureInfo?>(nameof(Culture), null);
    /// <summary>Identifies <see cref="Texts"/>.</summary>
    public static readonly BindableProperty TextsProperty = Prop<ChartTexts?>(nameof(Texts), null);
    /// <summary>Identifies <see cref="Viewport"/>.</summary>
    public static readonly BindableProperty ViewportProperty = BindableProperty.Create(nameof(Viewport), typeof(ChartViewport), typeof(KlyPlot), null, BindingMode.TwoWay, propertyChanged: (b, _, v) => ((KlyPlot)b).OnViewportChanged((ChartViewport?)v));
    /// <summary>Identifies <see cref="Brush"/>.</summary>
    public static readonly BindableProperty BrushProperty = BindableProperty.Create(nameof(Brush), typeof(ChartBrush), typeof(KlyPlot), null, BindingMode.TwoWay, propertyChanged: (b, _, v) => ((KlyPlot)b).OnBrushChanged((ChartBrush?)v));
    /// <summary>Identifies <see cref="ZoomControls"/>.</summary>
    public static readonly BindableProperty ZoomControlsProperty = Prop(nameof(ZoomControls), true);

    // How much larger a button makes the drawing, as in Blazor.
    private const double Step = 1.5;

    private readonly PlotCanvas _canvas = new();
    private readonly MauiLabel _empty = new() { FontSize = 14, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true, IsVisible = false };
    private readonly FlexLayout _legend = new() { Wrap = FlexWrap.Wrap, JustifyContent = FlexJustify.Center, AlignItems = FlexAlignItems.Center, IsVisible = false, Margin = new Thickness(0, 8, 0, 0) };
    private readonly FlexLayout _controls = new() { Wrap = FlexWrap.Wrap, JustifyContent = FlexJustify.End, AlignItems = FlexAlignItems.Center, FlowDirection = FlowDirection.LeftToRight, IsVisible = false };
    private readonly VerticalStackLayout _table = new() { IsVisible = false };
    private readonly HashSet<string> _hidden = new(StringComparer.Ordinal);
    private readonly List<(View Button, Func<bool> Enabled)> _buttons = [];
    private (ChartAxes Axes, ChartTexts? Texts) _built;
    private ChartScene _scene = new();
    private bool _open;

    /// <summary>Creates an empty chart: set <see cref="Definition"/>.</summary>
    public KlyPlot()
    {
        Paint(_empty, KlyMauiTheme.TextMuted);
        _canvas.Picked += selection => Selected?.Invoke(this, new(selection));
        _canvas.Moved += view => Viewport = view;
        _canvas.Settled += () => PlotPlatform.Announce(_scene.ViewText);
        _canvas.Brushed += brush =>
        {
            Brush = brush;
            PlotPlatform.Announce(_scene.BrushText);
        };
        Children.Add(new MauiGrid { Children = { _canvas, _empty } });
        Children.Add(_controls);
        Children.Add(_legend);
        Children.Add(_table);
        Rebuild();
    }

    /// <summary>Raised when the user taps a value. In a chart grouped by column or by row, it names the value nearest to the finger.</summary>
    public event EventHandler<KlyPlotSelectedEventArgs>? Selected;

    /// <summary>Raised when <see cref="Viewport"/> changes: during a gesture, it follows the fingers.</summary>
    public event EventHandler<ChartViewport?>? ViewportChanged;

    /// <summary>Raised when <see cref="Brush"/> changes: the user selected a part of the chart, or cleared it (null).</summary>
    public event EventHandler<ChartBrush?>? BrushChanged;

    /// <summary>The chart.</summary>
    public ChartDefinition? Definition { get => (ChartDefinition?)GetValue(DefinitionProperty); set => SetValue(DefinitionProperty, value); }

    /// <summary>The height of the drawing in device units, without the legend and the table. The width is that of the container.</summary>
    public int PlotHeight { get => (int)GetValue(PlotHeightProperty); set => SetValue(PlotHeightProperty, value); }

    /// <summary>Where the table with the data goes: <c>Hidden</c> (none), <c>Visible</c> under the chart, or behind a <c>Toggle</c>.</summary>
    public KlyChartTable Table { get => (KlyChartTable)GetValue(TableProperty); set => SetValue(TableProperty, value); }

    /// <summary>Whether a tap on the legend hides and shows a series.</summary>
    public bool LegendToggle { get => (bool)GetValue(LegendToggleProperty); set => SetValue(LegendToggleProperty, value); }

    /// <summary>The name of the chart for a screen reader, said before the generated description.</summary>
    public string? AccessibleName { get => (string?)GetValue(AccessibleNameProperty); set => SetValue(AccessibleNameProperty, value); }

    /// <summary>The culture of the numbers and the dates. Defaults to the current culture.</summary>
    public CultureInfo? Culture { get => (CultureInfo?)GetValue(CultureProperty); set => SetValue(CultureProperty, value); }

    /// <summary>The words the chart writes by itself. They are in English by default.</summary>
    public ChartTexts? Texts { get => (ChartTexts?)GetValue(TextsProperty); set => SetValue(TextsProperty, value); }

    /// <summary>The part of the chart that shows, or null for all of it. The user changes it when the chart has <see cref="ChartDefinition.Zoom"/>, so it binds both ways.</summary>
    public ChartViewport? Viewport { get => (ChartViewport?)GetValue(ViewportProperty); set => SetValue(ViewportProperty, value); }

    /// <summary>What is selected, or null. The user changes it when the chart has <see cref="ChartDefinition.Brush"/>, so it binds both ways.</summary>
    public ChartBrush? Brush { get => (ChartBrush?)GetValue(BrushProperty); set => SetValue(BrushProperty, value); }

    /// <summary>
    /// Shows the buttons that zoom, move and reset, for a chart with <see cref="ChartDefinition.Zoom"/> (<see langword="true"/> by default). A user who cannot pinch, or has a
    /// keyboard, zooms with them: leave them out only when the page has its own.
    /// </summary>
    public bool ZoomControls { get => (bool)GetValue(ZoomControlsProperty); set => SetValue(ZoomControlsProperty, value); }

    internal PlotCanvas Canvas => _canvas;
    internal FlexLayout ControlsHost => _controls;
    internal FlexLayout LegendHost => _legend;
    internal VerticalStackLayout TableHost => _table;
    internal MauiLabel EmptyLabel => _empty;

    private static BindableProperty Prop<T>(string name, T? defaultValue) =>
        BindableProperty.Create(name, typeof(T), typeof(KlyPlot), defaultValue, propertyChanged: (b, _, _) => ((KlyPlot)b).Rebuild());

    internal void Toggle(string series)
    {
        if (!_hidden.Remove(series)) _hidden.Add(series);
        Rebuild();
    }

    private void Rebuild()
    {
        Refresh();
        BuildLegend(_scene, Texts ?? new());
        BuildTable(_scene, Texts ?? new());
    }

    // What changes with the part that shows. The legend and the table are those of all the data, and stay as they are under a finger that moves.
    private void Refresh()
    {
        var texts = Texts ?? new();
        _canvas.HeightRequest = PlotHeight;
        _canvas.Set(Definition ?? new(), new() { Culture = Culture ?? CultureInfo.CurrentCulture, HiddenSeries = _hidden.ToArray(), Texts = texts, Viewport = Viewport, Brush = Brush });
        // The legend, the table and the description do not depend on the width, which is not known before the first layout.
        _scene = _canvas.SceneFor(_canvas.Width > 0 ? _canvas.Width : 360, Math.Max(1, PlotHeight));
        SemanticProperties.SetDescription(_canvas, AccessibleName is { Length: > 0 } name ? $"{name}. {_scene.Description}" : _scene.Description);
        _empty.Text = texts.NoData;
        _empty.IsVisible = _scene.IsEmpty && _hidden.Count == 0;
        BuildControls(texts);
    }

    private void OnViewportChanged(ChartViewport? view)
    {
        Refresh();
        ViewportChanged?.Invoke(this, view);
    }

    private void OnBrushChanged(ChartBrush? brush)
    {
        Refresh();
        BrushChanged?.Invoke(this, brush);
    }

    private void BuildControls(ChartTexts texts)
    {
        var axes = ZoomControls ? _scene.Zoomable : ChartAxes.None;
        // The same buttons stay: one of them may be under a finger, or have the focus.
        if (_built != (axes, texts))
        {
            _built = (axes, texts);
            _buttons.Clear();
            _controls.Children.Clear();
            _controls.IsVisible = axes != ChartAxes.None;
            if (axes.HasFlag(ChartAxes.X))
            {
                Control(KlyIconNames.ArrowLeft, texts.MoveLeft, () => _scene.WindowX is { From: > 0 }, () => _scene.Pan(-0.5));
                Control(KlyIconNames.ArrowRight, texts.MoveRight, () => _scene.WindowX is { To: < 1 }, () => _scene.Pan(0.5));
            }
            if (axes.HasFlag(ChartAxes.Y))
            {
                Control(KlyIconNames.ArrowUp, texts.MoveUp, () => _scene.WindowY is { From: > 0 }, () => _scene.Pan(0, -0.5));
                Control(KlyIconNames.ArrowDown, texts.MoveDown, () => _scene.WindowY is { To: < 1 }, () => _scene.Pan(0, 0.5));
            }
            if (axes != ChartAxes.None)
            {
                Control(KlyIconNames.Minus, texts.ZoomOut, () => _scene.Viewport is not null, () => _scene.Zoom(1 / Step));
                Control(KlyIconNames.Plus, texts.ZoomIn, () => _scene.CanZoomIn, () => _scene.Zoom(Step));
                Control("rotate-ccw", texts.ResetZoom, () => _scene.Viewport is not null, () => _scene.Zoom(1e-9));
            }
        }
        foreach (var (button, enabled) in _buttons) button.IsEnabled = enabled();
    }

    // A real button, for the focus of a keyboard and a screen reader, with the icon over it.
    private void Control(string icon, string name, Func<bool> enabled, Func<ChartViewport?> next)
    {
        var button = new KlyButton { Variant = KlyButtonVariant.Ghost, Color = KlyColor.Neutral, WidthRequest = 40, HeightRequest = 40, Padding = 0 };
        SemanticProperties.SetDescription(button, name);
        ToolTipProperties.SetText(button, name);
        button.Clicked += (_, _) =>
        {
            Viewport = next();
            PlotPlatform.Announce(_scene.ViewText);
        };
        _buttons.Add((button, enabled));
        _controls.Children.Add(new MauiGrid { Children = { button, new KlyIcon { Name = icon, Size = KlySize.Sm, IconColor = KlyMauiTheme.TextMuted, HorizontalOptions = LayoutOptions.Center, InputTransparent = true } } });
    }

    private void BuildLegend(ChartScene scene, ChartTexts texts)
    {
        _legend.Children.Clear();
        _legend.IsVisible = scene.Legend.Count > 0 || scene.ColorLegend is not null;
        SemanticProperties.SetDescription(_legend, scene.Legend.Count > 0 ? texts.Legend : null);
        foreach (var item in scene.Legend)
        {
            // Hidden: a line through the name as well as the lighter color.
            var name = Text(item.Text, KlyMauiTheme.Text);
            name.TextDecorations = item.Hidden ? TextDecorations.Strikethrough : TextDecorations.None;
            var entry = new HorizontalStackLayout { Spacing = 6, Padding = new Thickness(8, 0), MinimumHeightRequest = LegendToggle ? 40 : 24, Opacity = item.Hidden ? 0.6 : 1, Children = { new PlotSwatch(item), name } };
            if (LegendToggle)
            {
                SemanticProperties.SetDescription(entry, item.Text);
                SemanticProperties.SetHint(entry, item.Hidden ? texts.ShowSeries : texts.HideSeries);
                var tap = new TapGestureRecognizer();
                tap.Tapped += (_, _) => Toggle(item.Name);
                entry.GestureRecognizers.Add(tap);
            }
            _legend.Children.Add(entry);
        }
        if (scene.ColorLegend is not { } scale) return;
        var bar = new HorizontalStackLayout { Spacing = 8, Children = { Text(scale.Min, KlyMauiTheme.TextMuted), new PlotScaleBar(scale.Steps), Text(scale.Max, KlyMauiTheme.TextMuted) } };
        if (scale.Label is not null) bar.Children.Insert(0, Text(scale.Label, KlyMauiTheme.Text));
        _legend.Children.Add(bar);
    }

    // Hidden has no table: the description tells a screen reader the range of each series.
    private void BuildTable(ChartScene scene, ChartTexts texts)
    {
        _table.Children.Clear();
        _table.IsVisible = Table != KlyChartTable.Hidden && scene.Table.Rows.Count > 0;
        if (!_table.IsVisible) return;
        if (Table == KlyChartTable.Toggle)
        {
            var button = new KlyButton { Text = texts.Table, Variant = KlyButtonVariant.Ghost, Color = KlyColor.Neutral, Size = KlySize.Sm, HorizontalOptions = LayoutOptions.Start };
            button.Clicked += (_, _) =>
            {
                _open = !_open;
                Rebuild();
            };
            _table.Children.Add(button);
            // Built when it opens: a long table takes time to lay out.
            if (!_open) return;
        }
        var grid = new MauiGrid();
        for (var c = 0; c < scene.Table.Headers.Count; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            Cell(grid, 0, c, scene.Table.Headers[c], true, scene.Table.RowHeaders);
        }
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (var r = 0; r < scene.Table.Rows.Count; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var c = 0; c < scene.Table.Rows[r].Count; c++) Cell(grid, r + 1, c, scene.Table.Rows[r][c], c < scene.Table.RowHeaders, scene.Table.RowHeaders);
        }
        var border = new Border { StrokeThickness = 1, Margin = new Thickness(0, 8, 0, 0), StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(KlyMauiTheme.Radius) }, Content = new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = grid } };
        border.SetAppTheme<Brush>(Border.StrokeProperty, new SolidColorBrush(KlyMauiTheme.Border.Light), new SolidColorBrush(KlyMauiTheme.Border.Dark));
        _table.Children.Add(border);
    }

    private static void Paint(MauiLabel label, KlyThemeColor color) => label.SetAppThemeColor(MauiLabel.TextColorProperty, color.Light, color.Dark);

    private static MauiLabel Text(string text, KlyThemeColor color)
    {
        var label = new MauiLabel { Text = text, FontSize = 12, VerticalOptions = LayoutOptions.Center };
        Paint(label, color);
        return label;
    }

    private static void Cell(MauiGrid grid, int row, int column, string text, bool header, int heads)
    {
        var label = new MauiLabel { Text = text, FontSize = 14, FontAttributes = header ? FontAttributes.Bold : FontAttributes.None, Padding = new Thickness(12, 8), HorizontalTextAlignment = column < heads ? TextAlignment.Start : TextAlignment.End };
        Paint(label, header ? KlyMauiTheme.TextHighlighted : KlyMauiTheme.Text);
        grid.Add(label, column, row);
    }
}
