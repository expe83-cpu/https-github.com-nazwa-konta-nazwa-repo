namespace Wentylacja.Core.Calc;

/// <summary>
/// Strata liniowa Darcy–Weisbacha i współczynnik Colebrooka–White'a.
/// Powietrze 20°C, chropowatość blachy ocynkowanej 0,15 mm (kanał elastyczny 0,9 mm).
/// </summary>
public static class Friction
{
    public const double AirDensity = 1.2;

    public const double KinematicViscosity = 1.51e-5;

    public const double SteelRoughnessM = 0.00015;

    public const double FlexRoughnessM = 0.0009;

    public static double Reynolds(double velocityMs, double diameterM, double viscosity = KinematicViscosity)
    {
        if (velocityMs <= 0 || diameterM <= 0 || viscosity <= 0)
            return 0;
        return velocityMs * diameterM / viscosity;
    }

    public static double ColebrookLambda(double reynolds, double roughnessM, double diameterM)
    {
        if (reynolds <= 0 || diameterM <= 0)
            return 0;
        if (reynolds < 2300)
            return 64.0 / reynolds;

        var relative = Math.Max(0, roughnessM) / diameterM;
        var lambda = 0.02;
        for (var i = 0; i < 40; i++)
        {
            var root = Math.Sqrt(lambda);
            var rhs = -2.0 * Math.Log10(relative / 3.7 + 2.51 / (reynolds * root));
            if (rhs <= 0)
                break;
            var next = 1.0 / (rhs * rhs);
            if (Math.Abs(next - lambda) < 1e-10)
                return next;
            lambda = next;
        }

        return lambda;
    }

    public static double FrictionLossPa(double lambda, double lengthM, double diameterM, double velocityMs, double density = AirDensity)
    {
        if (lambda <= 0 || lengthM <= 0 || diameterM <= 0 || velocityMs <= 0)
            return 0;
        return lambda * (lengthM / diameterM) * density * velocityMs * velocityMs / 2.0;
    }

    /// <summary>Średnica równoważna Huebschera dla kanału prostokątnego.</summary>
    public static double EquivalentDiameter(double widthM, double heightM)
    {
        if (widthM <= 0 || heightM <= 0)
            return 0;
        return 1.30 * Math.Pow(widthM * heightM, 0.625) / Math.Pow(widthM + heightM, 0.25);
    }

    public static double DynamicPressure(double velocityMs, double density = AirDensity)
    {
        if (velocityMs <= 0)
            return 0;
        return density * velocityMs * velocityMs / 2.0;
    }

    public static double DamperZeta(double openZeta, double openingPercent)
    {
        var opening = openingPercent <= 0 ? 5.0 : Math.Min(openingPercent, 100.0);
        return Math.Max(0, openZeta) * Math.Pow(100.0 / opening, 2.0);
    }
}
