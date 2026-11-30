using System;
using Wentylacja.Core.Model;
using Wentylacja.Core.Settings;
using Wentylacja.Core.Systems;

namespace Wentylacja.Drawing;

internal static class RecordFactory
{
    public static DuctRecord Run(DuctSettings settings, double lengthUnits) =>
        Create(settings, DuctElementKind.Run, PlanShape(settings), lengthUnits, 0, 0, 0, 0);

    public static DuctRecord Elbow(DuctSettings settings, double lengthUnits) =>
        Create(settings, DuctElementKind.Elbow, PlanShape(settings), lengthUnits, 0, 0, 0, settings.ElbowAngleDeg);

    public static DuctRecord Tee(DuctSettings settings, double mainUnits, double branchUnits)
    {
        var shape = PlanShape(settings);
        return Create(
            settings,
            DuctElementKind.Tee,
            shape,
            mainUnits,
            branchUnits,
            shape == DuctShape.Round ? 0 : settings.BranchWidthMm,
            shape == DuctShape.Round ? 0 : settings.BranchHeightMm,
            0,
            shape == DuctShape.Round ? settings.BranchDiameterMm : 0);
    }

    public static DuctRecord Reducer(DuctSettings settings, double lengthUnits)
    {
        var shape = settings.ReducerShape switch
        {
            ReducerShape.RoundRound => DuctShape.Round,
            ReducerShape.RectRound => DuctShape.RectRound,
            _ => DuctShape.Rectangular
        };
        return Create(
            settings,
            DuctElementKind.Reducer,
            shape,
            lengthUnits,
            0,
            shape == DuctShape.Rectangular ? settings.Width2Mm : 0,
            shape == DuctShape.Rectangular ? settings.Height2Mm : 0,
            0,
            shape == DuctShape.Rectangular ? 0 : settings.Diameter2Mm);
    }

    public static DuctRecord Cap(DuctSettings settings) =>
        Create(settings, DuctElementKind.Cap, PlanShape(settings), 0, 0, 0, 0, 0);

    private static DuctShape PlanShape(DuctSettings settings) =>
        settings.Shape == DuctShape.Round ? DuctShape.Round : DuctShape.Rectangular;

    private static DuctRecord Create(
        DuctSettings settings,
        DuctElementKind kind,
        DuctShape shape,
        double lengthUnits,
        double branchUnits,
        double width2,
        double height2,
        int angle,
        double diameter2 = 0)
    {
        return new DuctRecord
        {
            SystemTag = LayerNames.SanitizeTag(settings.SystemTag),
            SystemKind = settings.SystemKind,
            ElementKind = kind,
            Shape = shape,
            WidthMm = settings.WidthMm,
            HeightMm = settings.HeightMm,
            DiameterMm = settings.DiameterMm,
            Width2Mm = width2,
            Height2Mm = height2,
            Diameter2Mm = diameter2,
            LengthMm = DrawingUnits.UnitsToMillimeters(lengthUnits, settings.DrawingUnit),
            BranchLengthMm = DrawingUnits.UnitsToMillimeters(branchUnits, settings.DrawingUnit),
            AirflowM3h = settings.AirflowM3h is > 0 ? settings.AirflowM3h : null,
            ElbowAngleDeg = angle,
            Role = DuctRecord.QuantityRole,
            DuctId = Guid.NewGuid().ToString("N")
        };
    }
}
