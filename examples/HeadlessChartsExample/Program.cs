using System.Globalization;
using Klyroo.Charts;

// Klyroo.Charts.Core without a page: a worker lays a chart out, reads what it says and writes it as an SVG file for a report or an e-mail.
// Run it with: dotnet run --project examples/HeadlessChartsExample
Sale[] sales =
[
    new("Jan", "Europe", 21_300), new("Jan", "Americas", 18_900), new("Jan", "Asia", 8_300),
    new("Feb", "Europe", 24_100), new("Feb", "Americas", 17_200), new("Feb", "Asia", 11_600),
    new("Mar", "Europe", 26_800), new("Mar", "Americas", 19_500), new("Mar", "Asia", 14_900),
];

var chart = new ChartDefinition
{
    Marks =
    [
        Mark.BarY(sales, s => s.Month, s => s.Revenue) with { ColorBy = s => s.Region },
        Mark.RuleY(55_000, "Target"),
    ],
    Y = new() { Label = "Revenue", Format = "$#,0" },
};

var scene = chart.Render(640, 320, new() { Culture = CultureInfo.InvariantCulture });
Console.WriteLine(scene.Description);
foreach (var month in scene.Groups) Console.WriteLine(month.Text);

var file = Path.Combine(AppContext.BaseDirectory, "revenue.svg");
File.WriteAllText(file, ChartSvg.Write(scene, ChartSvgTheme.Light, "Revenue by region"));
Console.WriteLine($"Wrote {new FileInfo(file).Length:N0} bytes to {file}");

internal sealed record Sale(string Month, string Region, decimal Revenue);
