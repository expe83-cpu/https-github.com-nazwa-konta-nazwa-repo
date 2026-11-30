using Wentylacja.Core.Model;
using Wentylacja.Core.Systems;

namespace Wentylacja.Core.Settings;

public sealed class DuctSettings
{
    public DuctShape Shape { get; set; } = DuctShape.Rectangular;

    public double WidthMm { get; set; } = 400;

    public double HeightMm { get; set; } = 200;

    public double DiameterMm { get; set; } = 250;

    public double Width2Mm { get; set; } = 200;

    public double Height2Mm { get; set; } = 100;

    public double Diameter2Mm { get; set; } = 160;

    public double BranchWidthMm { get; set; } = 200;

    public double BranchHeightMm { get; set; } = 100;

    public double BranchDiameterMm { get; set; } = 160;

    public string SystemTag { get; set; } = "N1";

    public SystemKind SystemKind { get; set; } = SystemKind.Nawiew;

    public short LayerColorAci { get; set; } = 5;

    public double? AirflowM3h { get; set; }

    public double ElbowRadiusMm { get; set; } = 400;

    public int ElbowAngleDeg { get; set; } = 90;

    public bool ElbowTurnLeft { get; set; } = true;

    public bool DrawCenterline { get; set; } = true;

    public bool CloseEnds { get; set; } = true;

    public bool LabelAirflow { get; set; } = true;

    public bool LabelVelocity { get; set; } = true;

    public bool LabelSystem { get; set; } = true;

    public double TextHeightMm { get; set; } = 150;

    public DrawingUnit DrawingUnit { get; set; } = DrawingUnit.Millimeter;

    public ReducerShape ReducerShape { get; set; } = ReducerShape.RectRect;

    public double PlanWidthMm => Shape == DuctShape.Round ? DiameterMm : WidthMm;

    public static DuctSettings CreateDefault() => new();

    public DuctSettings Clone() => new()
    {
        Shape = Shape,
        WidthMm = WidthMm,
        HeightMm = HeightMm,
        DiameterMm = DiameterMm,
        Width2Mm = Width2Mm,
        Height2Mm = Height2Mm,
        Diameter2Mm = Diameter2Mm,
        BranchWidthMm = BranchWidthMm,
        BranchHeightMm = BranchHeightMm,
        BranchDiameterMm = BranchDiameterMm,
        SystemTag = SystemTag,
        SystemKind = SystemKind,
        LayerColorAci = LayerColorAci,
        AirflowM3h = AirflowM3h,
        ElbowRadiusMm = ElbowRadiusMm,
        ElbowAngleDeg = ElbowAngleDeg,
        ElbowTurnLeft = ElbowTurnLeft,
        DrawCenterline = DrawCenterline,
        CloseEnds = CloseEnds,
        LabelAirflow = LabelAirflow,
        LabelVelocity = LabelVelocity,
        LabelSystem = LabelSystem,
        TextHeightMm = TextHeightMm,
        DrawingUnit = DrawingUnit,
        ReducerShape = ReducerShape
    };
}

public static class SettingsValidator
{
    public static IReadOnlyList<string> ValidateRun(DuctSettings settings)
    {
        var errors = new List<string>();
        if (settings.Shape == DuctShape.Round)
        {
            if (settings.DiameterMm <= 0)
                errors.Add("Średnica musi być większa od zera.");
        }
        else if (settings.WidthMm <= 0 || settings.HeightMm <= 0)
        {
            errors.Add("Szerokość i wysokość muszą być większe od zera.");
        }

        if (settings.ElbowRadiusMm < 0)
            errors.Add("Promień kolana nie może być ujemny.");
        if (string.IsNullOrWhiteSpace(settings.SystemTag))
            errors.Add("Podaj oznaczenie systemu.");
        if (settings.TextHeightMm <= 0)
            errors.Add("Wysokość tekstu musi być większa od zera.");
        if (settings.AirflowM3h is < 0)
            errors.Add("Przepływ nie może być ujemny.");
        return errors;
    }
}
