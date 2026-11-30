using Wentylacja.Core.Model;

namespace Wentylacja.Core.Calc;

/// <summary>
/// Powierzchnia blachy do kosztorysu: obwód nominalny razy długość osi.
/// Redukcja używa średniego obwodu, zaślepka — pola przekroju, trójnik — sumy obu gałęzi.
/// </summary>
public static class SurfaceAreaCalculator
{
    public static double LengthM(DuctRecord record)
    {
        var length = record.LengthMm;
        if (record.ElementKind == DuctElementKind.Tee)
            length += record.BranchLengthMm;
        if (record.ElementKind == DuctElementKind.Cap)
            length = 0;
        return Math.Max(0, length) / 1000.0;
    }

    public static double AreaM2(DuctRecord record) => record.ElementKind switch
    {
        DuctElementKind.Cap => CapArea(record),
        DuctElementKind.Tee => MainPerimeter(record) * (record.LengthMm / 1000.0)
            + BranchPerimeter(record) * (record.BranchLengthMm / 1000.0),
        DuctElementKind.Reducer => AveragePerimeter(record) * (record.LengthMm / 1000.0),
        _ => MainPerimeter(record) * (record.LengthMm / 1000.0)
    };

    public static double PerimeterM(DuctShape shape, double widthMm, double heightMm, double diameterMm)
    {
        if (shape == DuctShape.Round)
            return Math.PI * (diameterMm / 1000.0);
        return 2.0 * ((widthMm + heightMm) / 1000.0);
    }

    private static double CapArea(DuctRecord record)
    {
        if (record.Shape == DuctShape.Round)
        {
            var radius = record.DiameterMm / 2000.0;
            return Math.PI * radius * radius;
        }

        return record.WidthMm / 1000.0 * (record.HeightMm / 1000.0);
    }

    private static double MainPerimeter(DuctRecord record) =>
        record.Shape == DuctShape.Round
            ? PerimeterM(DuctShape.Round, 0, 0, record.DiameterMm)
            : PerimeterM(DuctShape.Rectangular, record.WidthMm, record.HeightMm, 0);

    private static double BranchPerimeter(DuctRecord record) =>
        record.Shape == DuctShape.Round
            ? PerimeterM(DuctShape.Round, 0, 0, record.Diameter2Mm)
            : PerimeterM(DuctShape.Rectangular, record.Width2Mm, record.Height2Mm, 0);

    private static double AveragePerimeter(DuctRecord record)
    {
        var start = record.Shape == DuctShape.Round
            ? PerimeterM(DuctShape.Round, 0, 0, record.DiameterMm)
            : PerimeterM(DuctShape.Rectangular, record.WidthMm, record.HeightMm, 0);
        var end = record.Shape switch
        {
            DuctShape.Round => PerimeterM(DuctShape.Round, 0, 0, record.Diameter2Mm),
            DuctShape.RectRound => PerimeterM(DuctShape.Round, 0, 0, record.Diameter2Mm),
            _ => PerimeterM(DuctShape.Rectangular, record.Width2Mm, record.Height2Mm, 0)
        };
        return (start + end) / 2.0;
    }
}
