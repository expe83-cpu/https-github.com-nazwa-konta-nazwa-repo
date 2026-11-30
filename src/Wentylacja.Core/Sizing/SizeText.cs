using System.Text.RegularExpressions;

namespace Wentylacja.Core.Sizing;

public static class SizeText
{
    private static readonly Regex SplitterRegex = new(@"\s*[xX×*]\s*", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool TryParseRectangular(string? text, out double width, out double height)
    {
        width = 0;
        height = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var source = BclCompat.ReplaceIgnoreCase(text!.Trim(), "mm", "").Trim();
        var parts = SplitterRegex.Split(source);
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

        var source = BclCompat.ReplaceIgnoreCase(text!.Trim(), "mm", "");
        source = source.Replace("Ø", "").Replace("ø", "").Replace("⌀", "");
        source = BclCompat.ReplaceIgnoreCase(source, "śr.", "");
        source = BclCompat.ReplaceIgnoreCase(source, "śr", "");
        source = BclCompat.ReplaceIgnoreCase(source, "sr.", "");
        source = BclCompat.ReplaceIgnoreCase(source, "sr", "");
        source = BclCompat.ReplaceIgnoreCase(source, "fi", "").Trim();
        if (source.Length > 1 && (source[0] == 'd' || source[0] == 'D') && !char.IsLetter(source[1]))
            source = source[1..];

        return NumberText.TryParseLoose(source, out diameter) && diameter > 0;
    }
}
