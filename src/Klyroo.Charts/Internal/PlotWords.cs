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
            Panels = "Panneaux ({0}) : {1}.",
            Panel = "Panneau",
            PanelHint = "Les flèches haut et bas passent d'un panneau à l'autre.",
            PanelHintRows = "Les flèches gauche et droite passent d'un panneau à l'autre.",
        },
        ["de"] = t => t with
        {
            SecondarySeries = "{0} (rechte Achse)",
            SecondaryAxis = "Auf der rechten Achse: {0}.",
            Panels = "Teildiagramme ({0}): {1}.",
            Panel = "Teildiagramm",
            PanelHint = "Die Pfeiltasten nach oben und unten wechseln das Teildiagramm.",
            PanelHintRows = "Die Pfeiltasten nach links und rechts wechseln das Teildiagramm.",
        },
        ["es"] = t => t with
        {
            SecondarySeries = "{0} (eje derecho)",
            SecondaryAxis = "En el eje derecho: {0}.",
            Panels = "Paneles ({0}): {1}.",
            Panel = "Panel",
            PanelHint = "Las flechas arriba y abajo cambian de panel.",
            PanelHintRows = "Las flechas izquierda y derecha cambian de panel.",
        },
        ["it"] = t => t with
        {
            SecondarySeries = "{0} (asse destro)",
            SecondaryAxis = "Sull'asse destro: {0}.",
            Panels = "Riquadri ({0}): {1}.",
            Panel = "Riquadro",
            PanelHint = "Le frecce su e giù passano da un riquadro all'altro.",
            PanelHintRows = "Le frecce sinistra e destra passano da un riquadro all'altro.",
        },
        ["pt"] = t => t with
        {
            SecondarySeries = "{0} (eixo direito)",
            SecondaryAxis = "No eixo direito: {0}.",
            Panels = "Painéis ({0}): {1}.",
            Panel = "Painel",
            PanelHint = "As setas para cima e para baixo mudam de painel.",
            PanelHintRows = "As setas para a esquerda e para a direita mudam de painel.",
        },
        ["pt-BR"] = t => t with
        {
            SecondarySeries = "{0} (eixo direito)",
            SecondaryAxis = "No eixo direito: {0}.",
            Panels = "Painéis ({0}): {1}.",
            Panel = "Painel",
            PanelHint = "As setas para cima e para baixo mudam de painel.",
            PanelHintRows = "As setas para a esquerda e para a direita mudam de painel.",
        },
        ["nl"] = t => t with
        {
            SecondarySeries = "{0} (rechteras)",
            SecondaryAxis = "Op de rechteras: {0}.",
            Panels = "Panelen ({0}): {1}.",
            Panel = "Paneel",
            PanelHint = "De pijlen omhoog en omlaag gaan naar een ander paneel.",
            PanelHintRows = "De pijlen naar links en rechts gaan naar een ander paneel.",
        },
        ["ja"] = t => t with
        {
            SecondarySeries = "{0}（右軸）",
            SecondaryAxis = "右軸: {0}。",
            Panels = "パネル（{0}）: {1}。",
            Panel = "パネル",
            PanelHint = "上下の矢印キーでパネルを移動します。",
            PanelHintRows = "左右の矢印キーでパネルを移動します。",
        },
        ["zh-Hans"] = t => t with
        {
            SecondarySeries = "{0}（右轴）",
            SecondaryAxis = "右轴：{0}。",
            Panels = "面板（{0}）：{1}。",
            Panel = "面板",
            PanelHint = "按上下方向键可切换面板。",
            PanelHintRows = "按左右方向键可切换面板。",
        },
        ["ar"] = t => t with
        {
            SecondarySeries = "{0} (المحور الأيمن)",
            SecondaryAxis = "على المحور الأيمن: {0}.",
            Panels = "اللوحات ({0}): {1}.",
            Panel = "اللوحة",
            PanelHint = "ينقل السهمان لأعلى ولأسفل بين اللوحات.",
            PanelHintRows = "ينقل السهمان لليسار ولليمين بين اللوحات.",
        },
        ["ru"] = t => t with
        {
            SecondarySeries = "{0} (правая ось)",
            SecondaryAxis = "По правой оси: {0}.",
            Panels = "Панели ({0}): {1}.",
            Panel = "Панель",
            PanelHint = "Стрелки вверх и вниз переключают панели.",
            PanelHintRows = "Стрелки влево и вправо переключают панели.",
        },
    };

    /// <summary>The codes that have a set.</summary>
    public static IReadOnlyCollection<string> Codes => Sets.Keys;

    /// <summary>Adds the words of a locale to <paramref name="texts"/>.</summary>
    public static ChartTexts Add(ChartTexts texts, string code) => Sets[KlyLocales.ResolveCode(code, Sets.Keys)](texts);
}
