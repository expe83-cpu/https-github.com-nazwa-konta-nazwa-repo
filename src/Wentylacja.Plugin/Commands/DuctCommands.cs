using System.Linq;
using Autodesk.AutoCAD.Runtime;
using Wentylacja.Core.Geometry;
using Wentylacja.Core.Model;
using Wentylacja.Core.Settings;
using Wentylacja.Drawing;
using Wentylacja.Ui;

namespace Wentylacja.Commands;

public sealed class DuctCommands
{
    [CommandMethod("KANAL", CommandFlags.Modal)]
    public void DuctFromPalette() => DrawRun(SettingsStore.Current.Shape);

    [CommandMethod("KANALP", CommandFlags.Modal)]
    public void RectangularDuct() => DrawRun(DuctShape.Rectangular);

    [CommandMethod("KANALO", CommandFlags.Modal)]
    public void RoundDuct() => DrawRun(DuctShape.Round);

    private static void DrawRun(DuctShape shape)
    {
        CommandSupport.Run((document, editor) =>
        {
            var settings = SettingsStore.Current;
            settings.Shape = shape == DuctShape.Round ? DuctShape.Round : DuctShape.Rectangular;
            if (!CommandSupport.EnsureValid(editor, settings))
                return;
            if (!CommandSupport.TryPickPolyline(editor, settings, out var picked))
                return;

            CommandSupport.WarnNonStandardDiameter(editor, settings);
            var outline = DuctRunBuilder.Build(
                CommandSupport.ToPlan(picked),
                CommandSupport.PlanHalfWidth(settings),
                CommandSupport.ElbowRadiusUnits(settings));
            var record = RecordFactory.Run(settings, outline.CenterlineLength);
            var walls = outline.Left.Concat(outline.Right).ToList();
            if (settings.CloseEnds)
            {
                if (outline.StartCap != null)
                    walls.Add(outline.StartCap);
                if (outline.EndCap != null)
                    walls.Add(outline.EndCap);
            }

            CadDrawingService.Draw(
                document,
                settings,
                outline.Centerline,
                walls,
                record,
                outline.Warnings,
                picked[0].Z,
                CommandSupport.PlanHalfWidth(settings));
        });
    }
}
