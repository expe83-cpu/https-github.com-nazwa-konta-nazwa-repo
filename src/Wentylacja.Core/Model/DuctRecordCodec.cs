using System.Globalization;
using Wentylacja.Core.Sizing;

namespace Wentylacja.Core.Model;

public readonly record struct XField(int Code, string Text)
{
    public const int RegAppCode = 1001;
    public const int TextCode = 1000;

    public static XField TextField(string text) => new(TextCode, text);

    public static XField App(string name) => new(RegAppCode, name);
}

/// <summary>Zapis i odczyt rekordu kanału jako pól XData/XRecord, bez typów AutoCAD.</summary>
public static class DuctRecordCodec
{
    public static IReadOnlyList<XField> Encode(DuctRecord record)
    {
        return
        [
            XField.TextField("V=1"),
            XField.TextField("K=" + KindCode(record.ElementKind)),
            XField.TextField("S=" + ShapeCode(record.Shape)),
            XField.TextField("SYS=" + record.SystemTag),
            XField.TextField("SK=" + SystemCode(record.SystemKind)),
            XField.TextField("W=" + NumberText.RoundTrip(record.WidthMm)),
            XField.TextField("H=" + NumberText.RoundTrip(record.HeightMm)),
            XField.TextField("D=" + NumberText.RoundTrip(record.DiameterMm)),
            XField.TextField("W2=" + NumberText.RoundTrip(record.Width2Mm)),
            XField.TextField("H2=" + NumberText.RoundTrip(record.Height2Mm)),
            XField.TextField("D2=" + NumberText.RoundTrip(record.Diameter2Mm)),
            XField.TextField("L=" + NumberText.RoundTrip(record.LengthMm)),
            XField.TextField("L2=" + NumberText.RoundTrip(record.BranchLengthMm)),
            XField.TextField("Q=" + (record.PositiveAirflow is double flow ? NumberText.RoundTrip(flow) : "")),
            XField.TextField("ANG=" + record.ElbowAngleDeg.ToString(CultureInfo.InvariantCulture)),
            XField.TextField("ROLE=" + (string.IsNullOrWhiteSpace(record.Role) ? DuctRecord.QuantityRole : record.Role)),
            XField.TextField("ID=" + record.DuctId),
            XField.TextField("CAT=" + Clip(record.CatalogId, 40)),
            XField.TextField("VIEW=" + Clip(record.ViewCode, 12)),
            XField.TextField("SYM=" + Clip(record.InstallationSymbol, 40)),
            XField.TextField("NUM=" + Clip(record.ElementNumber, 40)),
            XField.TextField("COUNT=" + (record.Countable ? "1" : "0")),
            XField.TextField("ZETA=" + NumberText.RoundTrip(record.Zeta)),
            XField.TextField("OPEN=" + NumberText.RoundTrip(record.OpeningPercent)),
            XField.TextField("NAME=" + Clip(record.DisplayName, 80)),
            XField.TextField("CNO=" + Clip(record.CatalogNumber, 40)),
            XField.TextField("PROD=" + Clip(record.Producer, 40)),
            XField.TextField("BOQ=" + Clip(record.BoqText, 80)),
            XField.TextField("QNOM=" + NumberText.RoundTrip(record.NominalFlowM3h)),
            XField.TextField("DPNOM=" + NumberText.RoundTrip(record.NominalDropPa)),
            XField.TextField("FROZEN=" + (record.LabelFrozen ? "1" : "0")),
            XField.TextField("CONN=" + Clip(record.Connectors, 220)),
            XField.TextField("IX=" + NumberText.RoundTrip(record.InsertionX)),
            XField.TextField("IY=" + NumberText.RoundTrip(record.InsertionY)),
            XField.TextField("ROT=" + NumberText.RoundTrip(record.RotationRad)),
            XField.TextField("TERM=" + (record.IsTerminal ? "1" : "0")),
            XField.TextField("SRC=" + (record.IsSource ? "1" : "0"))
        ];
    }

    private static string Clip(string? value, int max)
    {
        var text = value ?? "";
        return text.Length <= max ? text : text.Substring(0, max);
    }

    public static bool TryDecode(IEnumerable<XField> fields, out DuctRecord record)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in fields)
        {
            if (field.Code == XField.RegAppCode || string.IsNullOrEmpty(field.Text))
                continue;
            var separator = field.Text.IndexOf('=');
            if (separator <= 0)
                continue;
            map[field.Text[..separator]] = field.Text[(separator + 1)..];
        }

        if (!map.ContainsKey("K") || !map.ContainsKey("SYS"))
        {
            record = new DuctRecord();
            return false;
        }

        record = new DuctRecord
        {
            ElementKind = ParseKind(Optional(map, "K")),
            Shape = ParseShape(Optional(map, "S")),
            SystemTag = string.IsNullOrWhiteSpace(Optional(map, "SYS")) ? "S1" : map["SYS"],
            SystemKind = ParseSystem(Optional(map, "SK")),
            WidthMm = Parse(map, "W"),
            HeightMm = Parse(map, "H"),
            DiameterMm = Parse(map, "D"),
            Width2Mm = Parse(map, "W2"),
            Height2Mm = Parse(map, "H2"),
            Diameter2Mm = Parse(map, "D2"),
            LengthMm = Parse(map, "L"),
            BranchLengthMm = Parse(map, "L2"),
            AirflowM3h = map.TryGetValue("Q", out var flow) && NumberText.TryParseLoose(flow, out var airflow) && airflow > 0
                ? airflow
                : null,
            ElbowAngleDeg = (int)Math.Round(Parse(map, "ANG")),
            Role = Optional(map, "ROLE") ?? DuctRecord.QuantityRole,
            DuctId = Optional(map, "ID") ?? "",
            CatalogId = Optional(map, "CAT") ?? "",
            ViewCode = string.IsNullOrWhiteSpace(Optional(map, "VIEW")) ? "PLAN" : Optional(map, "VIEW")!,
            InstallationSymbol = Optional(map, "SYM") ?? "",
            ElementNumber = Optional(map, "NUM") ?? "",
            Countable = Optional(map, "COUNT") != "0",
            Zeta = Parse(map, "ZETA"),
            OpeningPercent = map.ContainsKey("OPEN") ? Parse(map, "OPEN") : 100,
            DisplayName = Optional(map, "NAME") ?? "",
            CatalogNumber = Optional(map, "CNO") ?? "",
            Producer = string.IsNullOrWhiteSpace(Optional(map, "PROD")) ? "ogólny" : Optional(map, "PROD")!,
            BoqText = Optional(map, "BOQ") ?? "",
            NominalFlowM3h = Parse(map, "QNOM"),
            NominalDropPa = Parse(map, "DPNOM"),
            LabelFrozen = Optional(map, "FROZEN") == "1",
            Connectors = Optional(map, "CONN") ?? "",
            InsertionX = Parse(map, "IX"),
            InsertionY = Parse(map, "IY"),
            RotationRad = Parse(map, "ROT"),
            IsTerminal = Optional(map, "TERM") == "1",
            IsSource = Optional(map, "SRC") == "1"
        };
        return true;
    }

    private static string? Optional(Dictionary<string, string> map, string key) =>
        map.TryGetValue(key, out var value) ? value : null;

    private static double Parse(Dictionary<string, string> map, string key) =>
        map.TryGetValue(key, out var text) && NumberText.TryParseLoose(text, out var value) ? value : 0;

    public static string KindCode(DuctElementKind kind) => kind switch
    {
        DuctElementKind.Elbow => "ELBOW",
        DuctElementKind.Tee => "TEE",
        DuctElementKind.Reducer => "REDUCER",
        DuctElementKind.Cap => "CAP",
        DuctElementKind.Plenum => "PLENUM",
        DuctElementKind.Flexible => "FLEX",
        DuctElementKind.Transition => "TRANSITION",
        DuctElementKind.Grille => "GRILLE",
        DuctElementKind.Damper => "DAMPER",
        DuctElementKind.FireDamper => "FIREDAMPER",
        DuctElementKind.Silencer => "SILENCER",
        DuctElementKind.Fan => "FAN",
        DuctElementKind.Filter => "FILTER",
        DuctElementKind.Coil => "COIL",
        DuctElementKind.FlexConnector => "FLEXCONN",
        DuctElementKind.Custom => "CUSTOM",
        _ => "RUN"
    };

    public static string ShapeCode(DuctShape shape) => shape switch
    {
        DuctShape.Round => "ROUND",
        DuctShape.RectRound => "RECTROUND",
        _ => "RECT"
    };

    public static string SystemCode(SystemKind kind) => kind switch
    {
        SystemKind.Wywiew => "WYWIEW",
        SystemKind.Wyciag => "WYCIAG",
        SystemKind.Inne => "INNE",
        _ => "NAWIEW"
    };

    public static string PolishElement(DuctElementKind kind, int elbowAngleDeg = 0) => kind switch
    {
        DuctElementKind.Elbow => elbowAngleDeg > 0 ? $"Kolano {elbowAngleDeg}" : "Kolano",
        DuctElementKind.Tee => "Trójnik",
        DuctElementKind.Reducer => "Redukcja",
        DuctElementKind.Cap => "Zaślepka",
        DuctElementKind.Plenum => "Skrzynka rozprężna",
        DuctElementKind.Flexible => "Kanał elastyczny",
        DuctElementKind.Transition => "Przejście",
        DuctElementKind.Grille => "Kratka / nawiewnik",
        DuctElementKind.Damper => "Przepustnica",
        DuctElementKind.FireDamper => "Przepustnica ppoż.",
        DuctElementKind.Silencer => "Tłumik",
        DuctElementKind.Fan => "Wentylator",
        DuctElementKind.Filter => "Filtr",
        DuctElementKind.Coil => "Nagrzewnica / chłodnica",
        DuctElementKind.FlexConnector => "Łącznik elastyczny",
        DuctElementKind.Custom => "Element własny",
        _ => "Kanał"
    };

    public static string PolishShape(DuctShape shape) => shape switch
    {
        DuctShape.Round => "Okrągły",
        DuctShape.RectRound => "Przejście",
        _ => "Prostokątny"
    };

    private static DuctElementKind ParseKind(string? code) => code?.ToUpperInvariant() switch
    {
        "ELBOW" => DuctElementKind.Elbow,
        "TEE" => DuctElementKind.Tee,
        "REDUCER" => DuctElementKind.Reducer,
        "CAP" => DuctElementKind.Cap,
        "PLENUM" => DuctElementKind.Plenum,
        "FLEX" => DuctElementKind.Flexible,
        "TRANSITION" => DuctElementKind.Transition,
        "GRILLE" => DuctElementKind.Grille,
        "DAMPER" => DuctElementKind.Damper,
        "FIREDAMPER" => DuctElementKind.FireDamper,
        "SILENCER" => DuctElementKind.Silencer,
        "FAN" => DuctElementKind.Fan,
        "FILTER" => DuctElementKind.Filter,
        "COIL" => DuctElementKind.Coil,
        "FLEXCONN" => DuctElementKind.FlexConnector,
        "CUSTOM" => DuctElementKind.Custom,
        _ => DuctElementKind.Run
    };

    private static DuctShape ParseShape(string? code) => code?.ToUpperInvariant() switch
    {
        "ROUND" => DuctShape.Round,
        "RECTROUND" => DuctShape.RectRound,
        _ => DuctShape.Rectangular
    };

    private static SystemKind ParseSystem(string? code) => code?.ToUpperInvariant() switch
    {
        "WYWIEW" => SystemKind.Wywiew,
        "WYCIAG" => SystemKind.Wyciag,
        "INNE" => SystemKind.Inne,
        _ => SystemKind.Nawiew
    };
}
