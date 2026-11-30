using System.Linq;
using Autodesk.AutoCAD.Runtime;
using Wentylacja.Core.Geometry;
using Wentylacja.Core.Model;
using Wentylacja.Core.Settings;
using Wentylacja.Core.Sizing;
using Wentylacja.Core.Systems;
using Wentylacja.Drawing;
using Wentylacja.Ui;

namespace Wentylacja.Commands;

public sealed class FittingCommands
{
    [CommandMethod("KOLANO", CommandFlags.Modal)]
    public void Elbow()
    {
        CommandSupport.Run((document, editor) =>
        {
            var settings = SettingsStore.Current;
            editor.WriteMessage("\n" + CommandSupport.Summary(settings));
            if (!CommandSupport.PromptKeywordOrDefault(editor, "\nKąt kolana [90/45]", new[] { "90", "45" }, settings.ElbowAngleDeg == 45 ? "45" : "90", out var angleText))
                return;
            settings.ElbowAngleDeg = angleText == "45" ? 45 : 90;
            if (!CommandSupport.PromptKeywordOrDefault(editor, "\nZwrot [Lewo/Prawo]", new[] { "Lewo", "Prawo" }, settings.ElbowTurnLeft ? "Lewo" : "Prawo", out var side))
                return;
            settings.ElbowTurnLeft = side != "Prawo";
            if (!CommandSupport.EnsureValid(editor, settings))
                return;
            var half = CommandSupport.PlanHalfWidth(settings);
            var radius = CommandSupport.ElbowRadiusUnits(settings);
            if (radius <= half)
            {
                editor.WriteMessage("\nPromień kolana musi być większy niż połowa szerokości w rzucie. Zmień Promień albo wymiar.");
                return;
            }

            if (!CommandSupport.TryPickTwo(editor, "Początek osi kolana: ", "Kierunek kolana: ", out var start, out var directionPoint))
                return;
            var sweep = FittingBuilder.DegreesToRadians(settings.ElbowAngleDeg) * (settings.ElbowTurnLeft ? 1 : -1);
            var outline = FittingBuilder.Elbow(
                new Vec2(start.X, start.Y),
                new Vec2(directionPoint.X - start.X, directionPoint.Y - start.Y),
                sweep,
                half,
                radius);
            var record = RecordFactory.Elbow(settings, outline.CenterlineLength);
            CadDrawingService.Draw(
                document,
                settings,
                outline.Centerline,
                outline.WallGeometry().ToList(),
                record,
                outline.Warnings,
                start.Z,
                half);
        });
    }

    [CommandMethod("TROJNIK", CommandFlags.Modal)]
    public void Tee()
    {
        CommandSupport.Run((document, editor) =>
        {
            var settings = SettingsStore.Current;
            editor.WriteMessage("\n" + CommandSupport.Summary(settings));
            if (!CommandSupport.PromptSize(editor, settings))
                return;
            if (!PromptBranchSize(editor, settings))
                return;
            if (!CommandSupport.EnsureValid(editor, settings))
                return;
            if (!CommandSupport.TryPickThree(editor, out var mainStart, out var mainEnd, out var branchEnd))
                return;

            var mainHalf = CommandSupport.PlanHalfWidth(settings);
            var branchMm = settings.Shape == DuctShape.Round ? settings.BranchDiameterMm : settings.BranchWidthMm;
            var branchHalf = DrawingUnits.MillimetersToUnits(branchMm / 2.0, settings.DrawingUnit);
            var tee = FittingBuilder.Tee(
                new Vec2(mainStart.X, mainStart.Y),
                new Vec2(mainEnd.X, mainEnd.Y),
                new Vec2(branchEnd.X, branchEnd.Y),
                mainHalf,
                branchHalf);
            var record = RecordFactory.Tee(settings, tee.MainLength, tee.BranchLength);
            var centerline = new Curve2[] { tee.MainCenterline, tee.BranchCenterline };
            CadDrawingService.Draw(
                document,
                settings,
                centerline,
                tee.WallGeometry().ToList(),
                record,
                tee.Warnings,
                mainStart.Z,
                mainHalf);
        });
    }

    [CommandMethod("REDUKCJA", CommandFlags.Modal)]
    public void Reducer()
    {
        CommandSupport.Run((document, editor) =>
        {
            var settings = SettingsStore.Current;
            var current = settings.ReducerShape switch
            {
                ReducerShape.RoundRound => "Okragla",
                ReducerShape.RectRound => "Przejscie",
                _ => "Prost"
            };
            if (!CommandSupport.PromptKeywordOrDefault(
                    editor,
                    "\nRodzaj redukcji [Prost/Okragla/Przejscie]",
                    new[] { "Prost", "Okragla", "Przejscie" },
                    current,
                    out var kind))
                return;
            settings.ReducerShape = kind switch
            {
                "Okragla" => ReducerShape.RoundRound,
                "Przejscie" => ReducerShape.RectRound,
                _ => ReducerShape.RectRect
            };
            settings.Shape = settings.ReducerShape == ReducerShape.RoundRound ? DuctShape.Round : DuctShape.Rectangular;
            if (!CommandSupport.PromptSize(editor, settings))
                return;
            if (!CommandSupport.TryParseEndSize(editor, settings))
                return;
            if (!CommandSupport.EnsureValid(editor, settings))
                return;
            if (!CommandSupport.TryPickTwo(editor, "Początek redukcji: ", "Koniec redukcji: ", out var start, out var end))
                return;

            var startHalf = settings.ReducerShape == ReducerShape.RoundRound
                ? DrawingUnits.MillimetersToUnits(settings.DiameterMm / 2.0, settings.DrawingUnit)
                : DrawingUnits.MillimetersToUnits(settings.WidthMm / 2.0, settings.DrawingUnit);
            var endHalf = settings.ReducerShape == ReducerShape.RectRect
                ? DrawingUnits.MillimetersToUnits(settings.Width2Mm / 2.0, settings.DrawingUnit)
                : DrawingUnits.MillimetersToUnits(settings.Diameter2Mm / 2.0, settings.DrawingUnit);
            var outline = FittingBuilder.Reducer(
                new Vec2(start.X, start.Y),
                new Vec2(end.X, end.Y),
                startHalf,
                endHalf);
            var record = RecordFactory.Reducer(settings, outline.CenterlineLength);
            CadDrawingService.Draw(
                document,
                settings,
                outline.Centerline,
                outline.WallGeometry().ToList(),
                record,
                outline.Warnings,
                start.Z,
                startHalf);
        });
    }

    [CommandMethod("ZASLEPKA", CommandFlags.Modal)]
    public void Cap()
    {
        CommandSupport.Run((document, editor) =>
        {
            var settings = SettingsStore.Current;
            editor.WriteMessage("\n" + CommandSupport.Summary(settings));
            if (!CommandSupport.EnsureValid(editor, settings))
                return;
            if (!CommandSupport.TryPickTwo(editor, "Środek zaślepki: ", "Kierunek (oś kanału): ", out var point, out var direction))
                return;

            var half = CommandSupport.PlanHalfWidth(settings);
            var thickness = DrawingUnits.MillimetersToUnits(System.Math.Max(10, settings.PlanWidthMm * 0.05), settings.DrawingUnit);
            var outline = FittingBuilder.Cap(
                new Vec2(point.X, point.Y),
                new Vec2(direction.X - point.X, direction.Y - point.Y),
                half,
                thickness);
            var record = RecordFactory.Cap(settings);
            var axis = new Vec2(direction.X - point.X, direction.Y - point.Y);
            var rotation = axis.TryNormalize(out var dir) ? dir.Angle : 0;
            CadDrawingService.Draw(
                document,
                settings,
                System.Array.Empty<Curve2>(),
                outline.WallGeometry().ToList(),
                record,
                outline.Warnings,
                point.Z,
                half,
                new Vec2(point.X, point.Y) + (axis.TryNormalize(out var normal) ? normal.LeftNormal * (half + DrawingUnits.MillimetersToUnits(settings.TextHeightMm, settings.DrawingUnit) * 0.4) : Vec2.Zero),
                rotation);
        });
    }

    private static bool PromptBranchSize(Autodesk.AutoCAD.EditorInput.Editor editor, DuctSettings settings)
    {
        if (settings.Shape == DuctShape.Round)
        {
            var text = CommandSupport.PromptString(editor, "\nŚrednica odgałęzienia [mm]", "Ø" + NumberText.Flexible(settings.BranchDiameterMm));
            if (text == null)
                return false;
            if (!SizeText.TryParseDiameter(text, out var diameter))
            {
                editor.WriteMessage("\nNie rozpoznano średnicy odgałęzienia.");
                return false;
            }

            settings.BranchDiameterMm = diameter;
            return true;
        }

        var value = CommandSupport.PromptString(
            editor,
            "\nWymiar odgałęzienia [mm]",
            NumberText.Flexible(settings.BranchWidthMm) + "x" + NumberText.Flexible(settings.BranchHeightMm));
        if (value == null)
            return false;
        if (!SizeText.TryParseRectangular(value, out var width, out var height))
        {
            editor.WriteMessage("\nNie rozpoznano wymiaru odgałęzienia. Przykład: 200x100.");
            return false;
        }

        settings.BranchWidthMm = width;
        settings.BranchHeightMm = height;
        return true;
    }
}
