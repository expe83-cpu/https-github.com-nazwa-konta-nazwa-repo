using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Wentylacja.Core.Model;

namespace Wentylacja.Core.Settings;

/// <summary>
/// Zapis ustawień palety bez System.Text.Json, żeby wariant .NET Framework 4.8
/// nie dociągał dodatkowych bibliotek do katalogu AutoCAD.
/// </summary>
public static class SettingsJson
{
    private static readonly Regex Pair = new(
        "\"(?<k>[^\"]+)\"\\s*:\\s*(?<v>null|true|false|\"(?:\\\\.|[^\"\\\\])*\"|-?(?:\\d+\\.?\\d*|\\.\\d+)(?:[eE][+-]?\\d+)?)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static string Serialize(DuctSettings settings)
    {
        var builder = new StringBuilder();
        builder.AppendLine("{");
        WriteEnum(builder, "Shape", settings.Shape);
        WriteNumber(builder, "WidthMm", settings.WidthMm);
        WriteNumber(builder, "HeightMm", settings.HeightMm);
        WriteNumber(builder, "DiameterMm", settings.DiameterMm);
        WriteNumber(builder, "Width2Mm", settings.Width2Mm);
        WriteNumber(builder, "Height2Mm", settings.Height2Mm);
        WriteNumber(builder, "Diameter2Mm", settings.Diameter2Mm);
        WriteNumber(builder, "BranchWidthMm", settings.BranchWidthMm);
        WriteNumber(builder, "BranchHeightMm", settings.BranchHeightMm);
        WriteNumber(builder, "BranchDiameterMm", settings.BranchDiameterMm);
        WriteString(builder, "SystemTag", settings.SystemTag);
        WriteEnum(builder, "SystemKind", settings.SystemKind);
        WriteNumber(builder, "LayerColorAci", settings.LayerColorAci);
        WriteNullable(builder, "AirflowM3h", settings.AirflowM3h);
        WriteNumber(builder, "ElbowRadiusMm", settings.ElbowRadiusMm);
        WriteNumber(builder, "ElbowAngleDeg", settings.ElbowAngleDeg);
        WriteBool(builder, "ElbowTurnLeft", settings.ElbowTurnLeft);
        WriteBool(builder, "DrawCenterline", settings.DrawCenterline);
        WriteBool(builder, "CloseEnds", settings.CloseEnds);
        WriteBool(builder, "LabelAirflow", settings.LabelAirflow);
        WriteBool(builder, "LabelVelocity", settings.LabelVelocity);
        WriteBool(builder, "LabelSystem", settings.LabelSystem);
        WriteNumber(builder, "TextHeightMm", settings.TextHeightMm);
        WriteEnum(builder, "DrawingUnit", settings.DrawingUnit);
        WriteEnum(builder, "ReducerShape", settings.ReducerShape, last: true);
        builder.AppendLine("}");
        return builder.ToString();
    }

    public static bool TryDeserialize(string? json, out DuctSettings settings)
    {
        settings = DuctSettings.CreateDefault();
        if (string.IsNullOrWhiteSpace(json))
            return false;

        var found = false;
        foreach (Match match in Pair.Matches(json))
        {
            found = true;
            Apply(settings, match.Groups["k"].Value, match.Groups["v"].Value);
        }

        return found;
    }

    private static void Apply(DuctSettings settings, string key, string raw)
    {
        switch (key)
        {
            case "Shape":
                if (TryEnum(raw, out DuctShape shape))
                    settings.Shape = shape;
                break;
            case "WidthMm":
                settings.WidthMm = Number(raw, settings.WidthMm);
                break;
            case "HeightMm":
                settings.HeightMm = Number(raw, settings.HeightMm);
                break;
            case "DiameterMm":
                settings.DiameterMm = Number(raw, settings.DiameterMm);
                break;
            case "Width2Mm":
                settings.Width2Mm = Number(raw, settings.Width2Mm);
                break;
            case "Height2Mm":
                settings.Height2Mm = Number(raw, settings.Height2Mm);
                break;
            case "Diameter2Mm":
                settings.Diameter2Mm = Number(raw, settings.Diameter2Mm);
                break;
            case "BranchWidthMm":
                settings.BranchWidthMm = Number(raw, settings.BranchWidthMm);
                break;
            case "BranchHeightMm":
                settings.BranchHeightMm = Number(raw, settings.BranchHeightMm);
                break;
            case "BranchDiameterMm":
                settings.BranchDiameterMm = Number(raw, settings.BranchDiameterMm);
                break;
            case "SystemTag":
                settings.SystemTag = Unquote(raw);
                break;
            case "SystemKind":
                if (TryEnum(raw, out SystemKind kind))
                    settings.SystemKind = kind;
                break;
            case "LayerColorAci":
                settings.LayerColorAci = (short)Number(raw, settings.LayerColorAci);
                break;
            case "AirflowM3h":
                settings.AirflowM3h = raw == "null" ? null : Number(raw, 0);
                break;
            case "ElbowRadiusMm":
                settings.ElbowRadiusMm = Number(raw, settings.ElbowRadiusMm);
                break;
            case "ElbowAngleDeg":
                settings.ElbowAngleDeg = (int)Number(raw, settings.ElbowAngleDeg);
                break;
            case "ElbowTurnLeft":
                settings.ElbowTurnLeft = Bool(raw, settings.ElbowTurnLeft);
                break;
            case "DrawCenterline":
                settings.DrawCenterline = Bool(raw, settings.DrawCenterline);
                break;
            case "CloseEnds":
                settings.CloseEnds = Bool(raw, settings.CloseEnds);
                break;
            case "LabelAirflow":
                settings.LabelAirflow = Bool(raw, settings.LabelAirflow);
                break;
            case "LabelVelocity":
                settings.LabelVelocity = Bool(raw, settings.LabelVelocity);
                break;
            case "LabelSystem":
                settings.LabelSystem = Bool(raw, settings.LabelSystem);
                break;
            case "TextHeightMm":
                settings.TextHeightMm = Number(raw, settings.TextHeightMm);
                break;
            case "DrawingUnit":
                if (TryEnum(raw, out DrawingUnit unit))
                    settings.DrawingUnit = unit;
                break;
            case "ReducerShape":
                if (TryEnum(raw, out ReducerShape reducer))
                    settings.ReducerShape = reducer;
                break;
        }
    }

    private static void WriteEnum<T>(StringBuilder builder, string name, T value, bool last = false)
        where T : struct =>
        WriteRaw(builder, name, "\"" + value + "\"", last);

    private static void WriteString(StringBuilder builder, string name, string value) =>
        WriteRaw(builder, name, "\"" + Escape(value) + "\"");

    private static void WriteNumber(StringBuilder builder, string name, double value) =>
        WriteRaw(builder, name, value.ToString("G17", CultureInfo.InvariantCulture));

    private static void WriteNullable(StringBuilder builder, string name, double? value) =>
        WriteRaw(builder, name, value is double number ? number.ToString("G17", CultureInfo.InvariantCulture) : "null");

    private static void WriteBool(StringBuilder builder, string name, bool value) =>
        WriteRaw(builder, name, value ? "true" : "false");

    private static void WriteRaw(StringBuilder builder, string name, string value, bool last = false)
    {
        builder.Append("  \"").Append(name).Append("\": ").Append(value);
        builder.AppendLine(last ? string.Empty : ",");
    }

    private static double Number(string raw, double fallback) =>
        double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;

    private static bool Bool(string raw, bool fallback) =>
        raw == "true" ? true : raw == "false" ? false : fallback;

    private static bool TryEnum<T>(string raw, out T value)
        where T : struct =>
        Enum.TryParse(Unquote(raw), ignoreCase: true, out value);

    private static string Unquote(string raw)
    {
        if (raw.Length < 2 || raw[0] != '"')
            return raw;
        return Unescape(raw.Substring(1, raw.Length - 2));
    }

    private static string Escape(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            switch (character)
            {
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                default:
                    builder.Append(character);
                    break;
            }
        }

        return builder.ToString();
    }

    private static string Unescape(string value)
    {
        var builder = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] != '\\' || i + 1 >= value.Length)
            {
                builder.Append(value[i]);
                continue;
            }

            var next = value[++i];
            builder.Append(next switch
            {
                '"' => '"',
                '\\' => '\\',
                'n' => '\n',
                'r' => '\r',
                't' => '\t',
                _ => next
            });
        }

        return builder.ToString();
    }
}
