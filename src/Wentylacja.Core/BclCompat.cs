using System.Text;

namespace Wentylacja.Core;

/// <summary>Metody BCL obecne w .NET 8, a niedostępne w .NET Standard 2.0 / .NET Framework 4.8.</summary>
internal static class BclCompat
{
    public static string ReplaceIgnoreCase(string source, string oldValue, string newValue)
    {
        if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(oldValue))
            return source ?? string.Empty;

        var start = 0;
        var result = new StringBuilder(source.Length);
        while (true)
        {
            var index = source.IndexOf(oldValue, start, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                result.Append(source, start, source.Length - start);
                return result.ToString();
            }

            result.Append(source, start, index - start);
            result.Append(newValue);
            start = index + oldValue.Length;
        }
    }

    public static double Clamp(double value, double min, double max)
    {
        if (value < min)
            return min;
        if (value > max)
            return max;
        return value;
    }
}
