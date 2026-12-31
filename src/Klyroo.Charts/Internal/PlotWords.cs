namespace Klyroo.Charts.Internal;

/// <summary>
/// The words of a chart that the messages of Klyroo.UI do not have, one set per locale of <see cref="KlyLocales.All"/>. A component picks the set of its current
/// <see cref="KlyLocale.Code"/>, so "pt-PT" gets "pt" and an unknown language keeps the English of <see cref="ChartTexts"/>.
/// </summary>
internal static class PlotWords
{
    private static readonly Dictionary<string, Func<ChartTexts, ChartTexts>> Sets = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = t => t,
        ["fr"] = t => t with
        {
            SecondarySeries = "{0} (axe de droite)",
            SecondaryAxis = "Sur l'axe de droite : {0}.",
        },
        ["de"] = t => t with
        {
            SecondarySeries = "{0} (rechte Achse)",
            SecondaryAxis = "Auf der rechten Achse: {0}.",
        },
        ["es"] = t => t with
        {
            SecondarySeries = "{0} (eje derecho)",
            SecondaryAxis = "En el eje derecho: {0}.",
        },
        ["it"] = t => t with
        {
            SecondarySeries = "{0} (asse destro)",
            SecondaryAxis = "Sull'asse destro: {0}.",
        },
        ["pt"] = t => t with
        {
            SecondarySeries = "{0} (eixo direito)",
            SecondaryAxis = "No eixo direito: {0}.",
        },
        ["pt-BR"] = t => t with
        {
            SecondarySeries = "{0} (eixo direito)",
            SecondaryAxis = "No eixo direito: {0}.",
        },
        ["nl"] = t => t with
        {
            SecondarySeries = "{0} (rechteras)",
            SecondaryAxis = "Op de rechteras: {0}.",
        },
        ["ja"] = t => t with
        {
            SecondarySeries = "{0}（右軸）",
            SecondaryAxis = "右軸: {0}。",
        },
        ["zh-Hans"] = t => t with
        {
            SecondarySeries = "{0}（右轴）",
            SecondaryAxis = "右轴：{0}。",
        },
        ["ar"] = t => t with
        {
            SecondarySeries = "{0} (المحور الأيمن)",
            SecondaryAxis = "على المحور الأيمن: {0}.",
        },
        ["ru"] = t => t with
        {
            SecondarySeries = "{0} (правая ось)",
            SecondaryAxis = "По правой оси: {0}.",
        },
    };

    /// <summary>The codes that have a set.</summary>
    public static IReadOnlyCollection<string> Codes => Sets.Keys;

    /// <summary>Adds the words of a locale to <paramref name="texts"/>.</summary>
    public static ChartTexts Add(ChartTexts texts, string code) => Sets[KlyLocales.ResolveCode(code, Sets.Keys)](texts);
}
