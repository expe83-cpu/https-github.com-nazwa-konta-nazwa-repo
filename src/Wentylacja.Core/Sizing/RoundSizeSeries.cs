namespace Wentylacja.Core.Sizing;

/// <summary>Typoszereg średnic kanałów okrągłych stosowany w instalacjach wentylacyjnych.</summary>
public static class RoundSizeSeries
{
    public static readonly double[] Standard = [100, 125, 160, 200, 250, 315, 400, 500, 630, 800, 1000];

    public static bool IsStandard(double diameterMm, double toleranceMm = 0.1)
    {
        if (diameterMm <= 0 || double.IsNaN(diameterMm))
            return false;
        foreach (var size in Standard)
        {
            if (Math.Abs(size - diameterMm) <= toleranceMm)
                return true;
        }

        return false;
    }

    /// <summary>Najbliższa średnica z typoszeregu. Przy remisie wybierana jest większa.</summary>
    public static double Nearest(double diameterMm)
    {
        if (diameterMm <= 0 || double.IsNaN(diameterMm) || double.IsInfinity(diameterMm))
            throw new ArgumentOutOfRangeException(nameof(diameterMm), "Średnica musi być większa od zera.");

        var best = Standard[0];
        var bestDistance = Math.Abs(diameterMm - best);
        for (var i = 1; i < Standard.Length; i++)
        {
            var distance = Math.Abs(diameterMm - Standard[i]);
            if (distance < bestDistance - 1e-9 || (Math.Abs(distance - bestDistance) <= 1e-9 && Standard[i] > best))
            {
                best = Standard[i];
                bestDistance = distance;
            }
        }

        return best;
    }
}
