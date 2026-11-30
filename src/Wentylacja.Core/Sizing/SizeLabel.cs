using Wentylacja.Core.Model;

namespace Wentylacja.Core.Sizing;

public static class SizeLabel
{
    public static string Rectangular(double widthMm, double heightMm) =>
        NumberText.Flexible(widthMm) + "x" + NumberText.Flexible(heightMm);

    public static string Round(double diameterMm) => "Ø" + NumberText.Flexible(diameterMm);

    public static string For(DuctRecord record)
    {
        if (record.ElementKind == DuctElementKind.Reducer)
            return Transition(record);
        if (record.ElementKind == DuctElementKind.Tee)
            return Main(record) + " / " + Branch(record);
        return Main(record);
    }

    private static string Main(DuctRecord record) =>
        record.Shape == DuctShape.Round
            ? Round(record.DiameterMm)
            : Rectangular(record.WidthMm, record.HeightMm);

    private static string Branch(DuctRecord record)
    {
        if (record.Shape == DuctShape.Round)
            return Round(record.Diameter2Mm > 0 ? record.Diameter2Mm : record.DiameterMm);
        var width = record.Width2Mm > 0 ? record.Width2Mm : record.WidthMm;
        var height = record.Height2Mm > 0 ? record.Height2Mm : record.HeightMm;
        return Rectangular(width, height);
    }

    private static string Transition(DuctRecord record)
    {
        var start = record.Shape == DuctShape.Round
            ? Round(record.DiameterMm)
            : Rectangular(record.WidthMm, record.HeightMm);
        var end = record.Shape switch
        {
            DuctShape.Round => Round(record.Diameter2Mm),
            DuctShape.RectRound => Round(record.Diameter2Mm),
            _ => Rectangular(record.Width2Mm, record.Height2Mm)
        };
        return start + "/" + end;
    }
}
