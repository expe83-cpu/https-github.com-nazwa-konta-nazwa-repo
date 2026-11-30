namespace Wentylacja.Core.Model;

/// <summary>
/// Dane elementu zapisywane przy rysowaniu. Wymiary i długości są w milimetrach,
/// przepływ w m³/h. Powierzchnia do kosztorysu liczona jest z tych wartości.
/// </summary>
public sealed record DuctRecord
{
    public const string AppName = "WENTYLACJA";
    public const string QuantityRole = "QTY";

    public string SystemTag { get; init; } = "N1";

    public SystemKind SystemKind { get; init; } = SystemKind.Nawiew;

    public DuctElementKind ElementKind { get; init; } = DuctElementKind.Run;

    public DuctShape Shape { get; init; } = DuctShape.Rectangular;

    public double WidthMm { get; init; }

    public double HeightMm { get; init; }

    public double DiameterMm { get; init; }

    public double Width2Mm { get; init; }

    public double Height2Mm { get; init; }

    public double Diameter2Mm { get; init; }

    public double LengthMm { get; init; }

    public double BranchLengthMm { get; init; }

    public double? AirflowM3h { get; init; }

    public int ElbowAngleDeg { get; init; }

    public string Role { get; init; } = QuantityRole;

    public string DuctId { get; init; } = "";

    public string CatalogId { get; init; } = "";

    public string ViewCode { get; init; } = "PLAN";

    public string InstallationSymbol { get; init; } = "";

    public string ElementNumber { get; init; } = "";

    public bool Countable { get; init; } = true;

    public double Zeta { get; init; }

    public double OpeningPercent { get; init; } = 100;

    public string DisplayName { get; init; } = "";

    public string CatalogNumber { get; init; } = "";

    public string Producer { get; init; } = "ogólny";

    public string BoqText { get; init; } = "";

    public double NominalFlowM3h { get; init; }

    public double NominalDropPa { get; init; }

    public bool LabelFrozen { get; init; }

    public string Connectors { get; init; } = "";

    public double InsertionX { get; init; }

    public double InsertionY { get; init; }

    public double RotationRad { get; init; }

    public bool IsTerminal { get; init; }

    public bool IsSource { get; init; }

    public bool IsQuantity => string.Equals(Role, QuantityRole, StringComparison.OrdinalIgnoreCase);

    public double? PositiveAirflow => AirflowM3h is > 0 ? AirflowM3h : null;
}
