using System.Globalization;

namespace Wentylacja.Core.Sizing;

public static class NumberText
{
    public static bool TryParseLoose(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var source = text.Trim().Replace(" ", "", StringComparison.Ordinal).Replace("\u00A0", "", StringComparison.Ordinal);
        var lastComma = source.LastIndexOf(',');
        var lastDot = source.LastIndexOf('.');
        if (lastComma >= 0 && lastDot >= 0)
        {
            source = lastComma > lastDot
                ? source.Replace(".", "", StringComparison.Ordinal).Replace(',', '.')
                : source.Replace(",", "", StringComparison.Ordinal);
        }
        else if (lastComma >= 0)
        {
            source = source.Replace(',', '.');
        }

        return double.TryParse(source, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !double.IsNaN(value)
            && !double.IsInfinity(value);
    }

    public static string Fixed(double value, int decimals)
    {
        var rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        return rounded.ToString("F" + decimals, CultureInfo.InvariantCulture).Replace('.', ',');
    }

    public static string Flexible(double value)
    {
        var rounded = Math.Round(value, 6, MidpointRounding.AwayFromZero);
        if (Math.Abs(rounded - Math.Round(rounded)) < 1e-6)
            return Math.Round(rounded).ToString("0", CultureInfo.InvariantCulture);
        return Fixed(rounded, 1);
    }

    public static string RoundTrip(double value) =>
        value.ToString("G17", CultureInfo.InvariantCulture);
}
