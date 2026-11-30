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
            XField.TextField("ID=" + record.DuctId)
        ];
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
            DuctId = Optional(map, "ID") ?? ""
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
