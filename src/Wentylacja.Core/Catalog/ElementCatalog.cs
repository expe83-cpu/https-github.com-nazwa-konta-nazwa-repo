using Wentylacja.Core.Model;
using Wentylacja.Core.Sizing;

namespace Wentylacja.Core.Catalog;

public sealed class CatalogItem
{
    public string Id { get; init; } = "";

    public string Name { get; init; } = "";

    public DuctElementKind Kind { get; init; }

    public DuctShape Shape { get; init; }

    public string Producer { get; init; } = "ogólny";

    public string CatalogNumber { get; init; } = "EN";

    public double DefaultZeta { get; init; }

    public double NominalDropPa { get; init; }

    public double NominalFlowM3h { get; init; }

    public bool IsTerminal { get; init; }

    public bool IsSource { get; init; }

    public bool IsDuct { get; init; }

    public IReadOnlyList<string> Sizes { get; init; } = Array.Empty<string>();
}

/// <summary>Własna baza elementów ogólnych (szeregi PN-EN), bez bibliotek producentów.</summary>
public static class ElementCatalog
{
    private static readonly string[] RoundSizes = RoundSizeSeries.Standard.Select(size => "Ø" + NumberText.Flexible(size)).ToArray();

    private static readonly string[] RectSizes =
    [
        "200x100", "250x150", "300x150", "400x200", "500x250", "600x300", "800x400", "1000x500"
    ];

    public static IReadOnlyList<CatalogItem> All { get; } =
    [
        Item("duct-round", "Kanał okrągły", DuctElementKind.Run, DuctShape.Round, 0, duct: true, sizes: RoundSizes),
        Item("duct-rect", "Kanał prostokątny", DuctElementKind.Run, DuctShape.Rectangular, 0, duct: true, sizes: RectSizes),
        Item("flex", "Kanał elastyczny", DuctElementKind.Flexible, DuctShape.Round, 0.05, duct: true, sizes: RoundSizes, number: "FLEX"),
        Item("elbow-round", "Kolano okrągłe", DuctElementKind.Elbow, DuctShape.Round, 0.30, sizes: RoundSizes),
        Item("elbow-rect", "Kolano prostokątne", DuctElementKind.Elbow, DuctShape.Rectangular, 0.35, sizes: RectSizes),
        Item("tee-round", "Trójnik okrągły", DuctElementKind.Tee, DuctShape.Round, 1.0, sizes: RoundSizes),
        Item("tee-rect", "Trójnik prostokątny", DuctElementKind.Tee, DuctShape.Rectangular, 1.1, sizes: RectSizes),
        Item("red-round", "Redukcja okrągła", DuctElementKind.Reducer, DuctShape.Round, 0.25, sizes: RoundSizes),
        Item("red-rect", "Redukcja prostokątna", DuctElementKind.Reducer, DuctShape.Rectangular, 0.30, sizes: RectSizes),
        Item("transition", "Przejście prostokąt–koło", DuctElementKind.Transition, DuctShape.RectRound, 0.35, sizes: RectSizes),
        Item("cap-round", "Zaślepka okrągła", DuctElementKind.Cap, DuctShape.Round, 0, sizes: RoundSizes),
        Item("cap-rect", "Zaślepka prostokątna", DuctElementKind.Cap, DuctShape.Rectangular, 0, sizes: RectSizes),
        Item("plenum", "Skrzynka rozprężna", DuctElementKind.Plenum, DuctShape.Rectangular, 0.50, sizes: ["400x400", "600x400", "800x500"]),
        Item("grille", "Kratka / nawiewnik", DuctElementKind.Grille, DuctShape.Rectangular, 2.0, terminal: true, sizes: ["300x150", "400x150", "500x200", "600x200"]),
        Item("damper", "Przepustnica", DuctElementKind.Damper, DuctShape.Round, 0.20, sizes: RoundSizes),
        Item("fire-damper", "Przepustnica przeciwpożarowa", DuctElementKind.FireDamper, DuctShape.Rectangular, 0.30, sizes: RectSizes, number: "PPOZ"),
        Item("silencer", "Tłumik", DuctElementKind.Silencer, DuctShape.Round, 0.60, sizes: RoundSizes),
        Item("fan", "Wentylator", DuctElementKind.Fan, DuctShape.Round, 0, source: true, sizes: RoundSizes, number: "WENT"),
        Item("filter", "Filtr", DuctElementKind.Filter, DuctShape.Rectangular, 0, drop: 80, flow: 1000, sizes: ["400x200", "600x300", "800x400"]),
        Item("coil", "Nagrzewnica / chłodnica", DuctElementKind.Coil, DuctShape.Rectangular, 0, drop: 60, flow: 1000, sizes: ["400x200", "600x300", "800x400"]),
        Item("flex-conn", "Łącznik elastyczny", DuctElementKind.FlexConnector, DuctShape.Round, 0.15, sizes: RoundSizes),
        Item("custom", "Element własny", DuctElementKind.Custom, DuctShape.Rectangular, 0, sizes: ["400x200"])
    ];

    public static CatalogItem? Find(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;
        foreach (var item in All)
        {
            if (string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase))
                return item;
        }

        return null;
    }

    private static CatalogItem Item(
        string id,
        string name,
        DuctElementKind kind,
        DuctShape shape,
        double zeta,
        bool duct = false,
        bool terminal = false,
        bool source = false,
        double drop = 0,
        double flow = 0,
        string number = "EN",
        string[]? sizes = null) => new()
    {
        Id = id,
        Name = name,
        Kind = kind,
        Shape = shape,
        DefaultZeta = zeta,
        IsDuct = duct,
        IsTerminal = terminal,
        IsSource = source,
        NominalDropPa = drop,
        NominalFlowM3h = flow,
        CatalogNumber = number,
        Sizes = sizes ?? Array.Empty<string>()
    };
}
