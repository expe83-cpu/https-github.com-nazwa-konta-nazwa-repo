using System.Text.RegularExpressions;

namespace Wentylacja.Core.Sizing;

public static partial class SizeText
{
    public static bool TryParseRectangular(string? text, out double width, out double height)
    {
        width = 0;
        height = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var source = text.Trim().Replace("mm", "", StringComparison.OrdinalIgnoreCase).Trim();
        var parts = Splitter().Split(source);
        if (parts.Length != 2)
            return false;
        return NumberText.TryParseLoose(parts[0], out width)
            && NumberText.TryParseLoose(parts[1], out height)
            && width > 0
            && height > 0;
    }

    public static bool TryParseDiameter(string? text, out double diameter)
    {
        diameter = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var source = text.Trim()
            .Replace("mm", "", StringComparison.OrdinalIgnoreCase)
            .Replace("Ø", "", StringComparison.Ordinal)
            .Replace("ø", "", StringComparison.Ordinal)
            .Replace("⌀", "", StringComparison.Ordinal)
            .Replace("śr.", "", StringComparison.OrdinalIgnoreCase)
            .Replace("śr", "", StringComparison.OrdinalIgnoreCase)
            .Replace("sr.", "", StringComparison.OrdinalIgnoreCase)
            .Replace("sr", "", StringComparison.OrdinalIgnoreCase)
            .Replace("fi", "", StringComparison.OrdinalIgnoreCase)
            .Trim();
        if (source.Length > 1 && (source[0] == 'd' || source[0] == 'D') && !char.IsLetter(source[1]))
            source = source[1..];

        return NumberText.TryParseLoose(source, out diameter) && diameter > 0;
    }

    [GeneratedRegex(@"\s*[xX×*]\s*", RegexOptions.CultureInvariant)]
    private static partial Regex Splitter();
}
