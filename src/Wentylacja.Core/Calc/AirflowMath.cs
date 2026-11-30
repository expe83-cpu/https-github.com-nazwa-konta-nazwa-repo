using Wentylacja.Core.Model;

namespace Wentylacja.Core.Calc;

public static class AirflowMath
{
    public static bool TryCrossSectionM2(DuctRecord record, out double areaM2)
    {
        areaM2 = 0;
        if (record.ElementKind is DuctElementKind.Reducer or DuctElementKind.Cap)
            return false;
        if (record.Shape == DuctShape.RectRound)
            return false;
        if (record.Shape == DuctShape.Round)
        {
            if (record.DiameterMm <= 0)
                return false;
            var radius = record.DiameterMm / 2000.0;
            areaM2 = Math.PI * radius * radius;
            return areaM2 > 0;
        }

        if (record.WidthMm <= 0 || record.HeightMm <= 0)
            return false;
        areaM2 = record.WidthMm / 1000.0 * (record.HeightMm / 1000.0);
        return true;
    }

    /// <summary>v = Q / (3600 · A), gdzie Q jest w m³/h, A w m², v w m/s.</summary>
    public static bool TryVelocity(DuctRecord record, out double velocityMs)
    {
        velocityMs = 0;
        if (record.PositiveAirflow is not double flow)
            return false;
        if (!TryCrossSectionM2(record, out var area) || area <= 0)
            return false;
        velocityMs = flow / 3600.0 / area;
        return true;
    }
}
