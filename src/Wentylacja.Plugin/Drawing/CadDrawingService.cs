using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Wentylacja.Core.Boq;
using Wentylacja.Core.Calc;
using Wentylacja.Core.Geometry;
using Wentylacja.Core.Labels;
using Wentylacja.Core.Model;
using Wentylacja.Core.Settings;
using Wentylacja.Core.Sizing;
using Wentylacja.Core.Systems;

namespace Wentylacja.Drawing;

internal static class CadDrawingService
{
    public static void Draw(
        Document document,
        DuctSettings settings,
        IReadOnlyList<Curve2> centerline,
        IReadOnlyList<Curve2> walls,
        DuctRecord quantity,
        IReadOnlyList<string> warnings,
        double elevation,
        double halfWidthUnits,
        Vec2? labelPoint = null,
        double labelRotation = 0,
        bool includeLabel = true)
    {
        using (document.LockDocument())
        using (var transaction = document.Database.TransactionManager.StartTransaction())
        {
            RecordStore.EnsureApp(document.Database, transaction);
            var layers = LayerService.EnsureSystemLayers(document.Database, transaction, settings);
            var space = (BlockTableRecord)transaction.GetObject(document.Database.CurrentSpaceId, OpenMode.ForWrite);
            var ids = new ObjectIdCollection();
            Entity? carrier = null;

            if (settings.DrawCenterline)
            {
                foreach (var curve in centerline)
                {
                    var entity = ToEntity(curve, elevation);
                    ApplyCountableColor(entity, quantity);
                    entity.Layer = layers.Axis;
                    Add(space, transaction, entity, ids);
                    var role = carrier == null ? DuctRecord.QuantityRole : "CENTER";
                    if (carrier == null)
                        carrier = entity;
                    RecordStore.Attach(entity, transaction, quantity with { Role = role });
                }
            }

            foreach (var curve in walls)
            {
                var entity = ToEntity(curve, elevation);
                ApplyCountableColor(entity, quantity);
                entity.Layer = layers.Duct;
                Add(space, transaction, entity, ids);
                if (carrier == null)
                {
                    carrier = entity;
                    RecordStore.Attach(entity, transaction, quantity);
                }
                else
                {
                    RecordStore.Attach(entity, transaction, quantity with { Role = "WALL" });
                }
            }

            var label = includeLabel && !quantity.LabelFrozen
                ? CreateLabel(settings, quantity, centerline, halfWidthUnits, elevation, layers.Text, labelPoint, labelRotation)
                : null;
            if (label != null)
            {
                Add(space, transaction, label, ids);
                label.AdjustAlignment(document.Database);
                RecordStore.Attach(label, transaction, quantity with { Role = "LABEL" });
            }

            if (carrier == null)
                throw new InvalidOperationException("Brak geometrii do narysowania.");

            var groups = (DBDictionary)transaction.GetObject(document.Database.GroupDictionaryId, OpenMode.ForWrite);
            var group = new Group(quantity.SystemTag + " " + SizeLabel.For(quantity), true);
            groups.SetAt("WENT" + quantity.DuctId, group);
            transaction.AddNewlyCreatedDBObject(group, true);
            group.Append(ids);
            transaction.Commit();
        }

        var editor = document.Editor;
        foreach (var warning in warnings)
            editor.WriteMessage("\nUwaga: " + warning);
        editor.WriteMessage(
            $"\nNarysowano: {quantity.SystemTag} {SizeLabel.For(quantity)}, długość {NumberText.Fixed(SurfaceAreaCalculator.LengthM(quantity), 2)} m, powierzchnia {NumberText.Fixed(SurfaceAreaCalculator.AreaM2(quantity), 2)} m².");
    }

    private static void ApplyCountableColor(Entity entity, DuctRecord record)
    {
        if (!record.Countable)
            entity.Color = Color.FromColorIndex(ColorMethod.ByAci, 8);
    }

    private static void Add(BlockTableRecord space, Transaction transaction, Entity entity, ObjectIdCollection ids)
    {
        var id = space.AppendEntity(entity);
        transaction.AddNewlyCreatedDBObject(entity, true);
        ids.Add(id);
    }

    private static Entity ToEntity(Curve2 curve, double elevation)
    {
        switch (curve)
        {
            case Line2 line:
                return new Line(Point(line.A, elevation), Point(line.B, elevation));
            case Arc2 arc:
                var (start, end) = AcadArcAngles.CounterClockwise(arc.StartAngle, arc.Sweep);
                return new Arc(Point(arc.Center, elevation), Vector3d.ZAxis, arc.Radius, start, end);
            default:
                throw new InvalidOperationException("Nieobsługiwana krzywa.");
        }
    }

    private static DBText? CreateLabel(
        DuctSettings settings,
        DuctRecord quantity,
        IReadOnlyList<Curve2> centerline,
        double halfWidthUnits,
        double elevation,
        string layer,
        Vec2? labelPoint,
        double labelRotation)
    {
        var text = LabelText.Build(quantity, new LabelOptions
        {
            IncludeSystem = settings.LabelSystem,
            IncludeAirflow = settings.LabelAirflow,
            IncludeVelocity = settings.LabelVelocity
        });
        if (string.IsNullOrWhiteSpace(text))
            return null;

        double rotation;
        Vec2 position;
        if (labelPoint is Vec2 forced)
        {
            position = forced;
            rotation = labelRotation;
        }
        else if (centerline.Count > 0)
        {
            var height = DrawingUnits.MillimetersToUnits(settings.TextHeightMm, settings.DrawingUnit);
            var anchor = LabelPlacement.Place(centerline, halfWidthUnits, height * 0.35);
            position = anchor.Position;
            rotation = anchor.Rotation;
        }
        else
        {
            return null;
        }

        var dbText = new DBText
        {
            Layer = layer,
            Height = DrawingUnits.MillimetersToUnits(settings.TextHeightMm, settings.DrawingUnit),
            TextString = text,
            Rotation = LabelPlacement.ReadableRotation(rotation),
            HorizontalMode = TextHorizontalMode.TextCenter,
            VerticalMode = TextVerticalMode.TextBottom
        };
        var anchorPoint = Point(position, elevation);
        dbText.AlignmentPoint = anchorPoint;
        dbText.Position = anchorPoint;
        return dbText;
    }

    private static Point3d Point(Vec2 point, double elevation) => new(point.X, point.Y, elevation);
}
