using System.Globalization;
using System.Text;
using Wentylacja.Core.Model;

namespace Wentylacja.Core.Systems;

public static class SystemPresets
{
    public static short DefaultColor(SystemKind kind) => kind switch
    {
        SystemKind.Nawiew => 5,
        SystemKind.Wywiew => 1,
        SystemKind.Wyciag => 30,
        _ => 7
    };

    public static string DefaultTag(SystemKind kind) => kind switch
    {
        SystemKind.Nawiew => "N1",
        SystemKind.Wywiew => "W1",
        SystemKind.Wyciag => "EF1",
        _ => "S1"
    };

    public static string PolishName(SystemKind kind) => kind switch
    {
        SystemKind.Nawiew => "Nawiew",
        SystemKind.Wywiew => "Wywiew",
        SystemKind.Wyciag => "Wyciąg",
        _ => "Inne"
    };

    public static short NormalizeAci(int color)
    {
        if (color < 1)
            return 1;
        if (color > 255)
            return 255;
        return (short)color;
    }
}

public static class LayerNames
{
    public static string SanitizeTag(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return "S1";

        var builder = new StringBuilder(tag.Length);
        foreach (var character in tag.Trim())
        {
            if (char.IsLetterOrDigit(character) || character is '_' or '-')
                builder.Append(char.ToUpper(character, CultureInfo.InvariantCulture));
            else
                builder.Append('_');
        }

        var sanitized = builder.ToString().Trim('_');
        while (sanitized.Contains("__", StringComparison.Ordinal))
            sanitized = sanitized.Replace("__", "_", StringComparison.Ordinal);
        if (sanitized.Length == 0)
            return "S1";
        return sanitized.Length <= 64 ? sanitized : sanitized[..64];
    }

    public static string ForSystem(string? tag) => "WENT_" + SanitizeTag(tag);

    public static string Centerline(string? tag) => ForSystem(tag) + "_OS";

    public static string Text(string? tag) => ForSystem(tag) + "_OPIS";
}

public static class DrawingUnits
{
    public static double UnitsPerMillimeter(DrawingUnit unit) => unit switch
    {
        DrawingUnit.Centimeter => 0.1,
        DrawingUnit.Meter => 0.001,
        _ => 1.0
    };

    public static double MillimetersToUnits(double millimeters, DrawingUnit unit) =>
        millimeters * UnitsPerMillimeter(unit);

    public static double UnitsToMillimeters(double units, DrawingUnit unit)
    {
        var factor = UnitsPerMillimeter(unit);
        return factor == 0 ? units : units / factor;
    }

    public static string PolishName(DrawingUnit unit) => unit switch
    {
        DrawingUnit.Centimeter => "cm",
        DrawingUnit.Meter => "m",
        _ => "mm"
    };
}
