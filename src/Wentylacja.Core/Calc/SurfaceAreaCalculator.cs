using Wentylacja.Core.Model;

namespace Wentylacja.Core.Calc;

/// <summary>
/// Powierzchnia blachy do kosztorysu: obwód nominalny razy długość osi.
/// Redukcja używa średniego obwodu, zaślepka — pola przekroju, trójnik — sumy obu gałęzi.
/// </summary>
public static class SurfaceAreaCalculator
{
    public static bool IsSheetElement(DuctElementKind kind) => kind is
        DuctElementKind.Run or DuctElementKind.Elbow or DuctElementKind.Tee or DuctElementKind.Reducer
        or DuctElementKind.Cap or DuctElementKind.Flexible or DuctElementKind.Transition or DuctElementKind.Plenum;

    public static double LengthM(DuctRecord record)
    {
        if (!IsSheetElement(record.ElementKind) || record.ElementKind == DuctElementKind.Cap || record.ElementKind == DuctElementKind.Plenum)
            return record.ElementKind == DuctElementKind.Flexible || record.ElementKind == DuctElementKind.Run
                ? Math.Max(0, record.LengthMm) / 1000.0
                : (record.ElementKind is DuctElementKind.Elbow or DuctElementKind.Tee or DuctElementKind.Reducer or DuctElementKind.Transition
                    ? PositiveLength(record)
                    : 0);
        return PositiveLength(record);
    }

    private static double PositiveLength(DuctRecord record)
    {
        var length = record.LengthMm;
        if (record.ElementKind == DuctElementKind.Tee)
            length += record.BranchLengthMm;
        if (record.ElementKind == DuctElementKind.Cap || record.ElementKind == DuctElementKind.Plenum)
            length = 0;
        return Math.Max(0, length) / 1000.0;
    }

    public static double AreaM2(DuctRecord record) => record.ElementKind switch
    {
        DuctElementKind.Cap => CapArea(record),
        DuctElementKind.Plenum => PlenumArea(record),
        DuctElementKind.Tee => MainPerimeter(record) * (record.LengthMm / 1000.0)
            + BranchPerimeter(record) * (record.BranchLengthMm / 1000.0),
        DuctElementKind.Reducer or DuctElementKind.Transition => AveragePerimeter(record) * (record.LengthMm / 1000.0),
        DuctElementKind.Run or DuctElementKind.Elbow or DuctElementKind.Flexible => MainPerimeter(record) * (record.LengthMm / 1000.0),
        _ => 0
    };

    public static double PerimeterM(DuctShape shape, double widthMm, double heightMm, double diameterMm)
    {
        if (shape == DuctShape.Round)
            return Math.PI * (diameterMm / 1000.0);
        return 2.0 * ((widthMm + heightMm) / 1000.0);
    }

    private static double PlenumArea(DuctRecord record)
    {
        var w = record.WidthMm / 1000.0;
        var h = record.HeightMm / 1000.0;
        var d = Math.Max(record.LengthMm, record.DiameterMm) / 1000.0;
        if (w <= 0 || h <= 0 || d <= 0)
            return 0;
        return 2.0 * (w * h + w * d + h * d);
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
