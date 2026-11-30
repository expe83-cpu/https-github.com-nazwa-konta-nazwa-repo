using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Wentylacja.Core.Boq;
using Wentylacja.Core.Catalog;
using Wentylacja.Core.Geometry;
using Wentylacja.Core.Model;
using Wentylacja.Core.Network;
using Wentylacja.Core.Settings;
using Wentylacja.Core.Sizing;
using Wentylacja.Core.Symbols;
using Wentylacja.Drawing;
using Wentylacja.Ui;

namespace Wentylacja.Commands;

public sealed class WorkflowCommands
{
    [CommandMethod("WENTKATALOG", CommandFlags.Modal)]
    public void Catalog() => CatalogHost.Show();

    [CommandMethod("WSTAW", CommandFlags.Modal)]
    public void Insert()
    {
        CommandSupport.Run((document, editor) =>
        {
            var item = ElementCatalog.Find(CatalogSession.SelectedId) ?? ElementCatalog.Find("duct-rect");
            if (item == null)
                return;
            using var form = new ElementForm(item);
            if (form.ShowDialog() != DialogResult.OK)
                return;
            var record = form.Apply(Template(item));
            var symbol = SymbolFactory.Build(record);
            if (!ElementPlacement.DragInsert(editor, symbol, out var point, out var rotation))
                return;
            ElementPlacement.Commit(document, SettingsStore.Current, record, symbol, new Vec2(point.X, point.Y), rotation, point.Z);
            editor.WriteMessage("\nWstawiono: " + item.Name + ".");
        });
    }

    [CommandMethod("SR", CommandFlags.Modal)]
    public void RoundPath() => DrawPath(round: true);

    [CommandMethod("PR", CommandFlags.Modal)]
    public void RectPath() => DrawPath(round: false);

    [CommandMethod("OPISPRZESUN", CommandFlags.Modal)]
    public void MoveLabel()
    {
        CommandSupport.Run((document, editor) =>
        {
            var picked = editor.GetEntity(new PromptEntityOptions("\nWskaż opis do przesunięcia: "));
            if (picked.Status != PromptStatus.OK)
                return;
            using var transaction = document.Database.TransactionManager.StartTransaction();
            if (transaction.GetObject(picked.ObjectId, OpenMode.ForRead) is not DBText text)
            {
                editor.WriteMessage("\nTo nie jest tekst opisu.");
                return;
            }

            if (!RecordStore.TryRead(text, out var record))
            {
                editor.WriteMessage("\nOpis nie pochodzi z wtyczki.");
                return;
            }

            var point = editor.GetPoint(new PromptPointOptions("\nNowe położenie opisu: "));
            if (point.Status != PromptStatus.OK)
                return;
            text.UpgradeOpen();
            text.Position = point.Value;
            text.AlignmentPoint = point.Value;
            text.AdjustAlignment(document.Database);
            RecordStore.Attach(text, transaction, record with { LabelFrozen = true, Role = "LABEL" });
            transaction.Commit();
            editor.WriteMessage("\nOpis przesunięty i zamrożony.");
        });
    }

    [CommandMethod("OPISZAMROZ", CommandFlags.Modal)]
    public void FreezeLabels() => SetFrozen(true);

    [CommandMethod("OPISODMROZ", CommandFlags.Modal)]
    public void UnfreezeLabels() => SetFrozen(false);

    [CommandMethod("EDYCJA", CommandFlags.Modal)]
    public void Edit()
    {
        CommandSupport.Run((document, editor) =>
        {
            var picked = editor.GetEntity(new PromptEntityOptions("\nWskaż element do edycji: "));
            if (picked.Status != PromptStatus.OK)
                return;
            DuctRecord record;
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                var entity = transaction.GetObject(picked.ObjectId, OpenMode.ForRead) as Entity;
                if (entity == null || !RecordStore.TryRead(entity, out record) || string.IsNullOrWhiteSpace(record.DuctId))
                {
                    editor.WriteMessage("\nElement nie pochodzi z wtyczki.");
                    return;
                }

                transaction.Commit();
            }

            var item = ElementCatalog.Find(record.CatalogId) ?? InferItem(record);
            using var form = new ElementForm(item, record);
            if (form.ShowDialog() != DialogResult.OK)
                return;
            var updated = form.Apply(record) with { DuctId = record.DuctId, LabelFrozen = record.LabelFrozen };
            RecordStore.EraseByDuctId(document.Database, record.DuctId);
            var symbol = SymbolFactory.Build(updated);
            ElementPlacement.Commit(
                document,
                SettingsStore.Current,
                updated,
                symbol,
                new Vec2(record.InsertionX, record.InsertionY),
                record.RotationRad,
                0);
            editor.WriteMessage("\nZaktualizowano element.");
        });
    }

    [CommandMethod("EDYCJAGRUPA", CommandFlags.Modal)]
    public void EditGroup()
    {
        CommandSupport.Run((document, editor) =>
        {
            var selection = editor.GetSelection();
            if (selection.Status != PromptStatus.OK)
                return;
            var records = new List<DuctRecord>();
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                foreach (SelectedObject selected in selection.Value)
                {
                    if (selected == null)
                        continue;
                    if (transaction.GetObject(selected.ObjectId, OpenMode.ForRead) is Entity entity
                        && RecordStore.TryRead(entity, out var record)
                        && record.IsQuantity)
                        records.Add(record);
                }

                transaction.Commit();
            }

            if (records.Count == 0)
            {
                editor.WriteMessage("\nBrak elementów wtyczki w wyborze.");
                return;
            }

            var item = InferItem(records[0]);
            using var form = new ElementForm(item, records[0]);
            if (form.ShowDialog() != DialogResult.OK)
                return;
            foreach (var record in records)
            {
                var updated = form.Apply(record) with
                {
                    DuctId = record.DuctId,
                    ElementKind = record.ElementKind,
                    CatalogId = string.IsNullOrWhiteSpace(record.CatalogId) ? item.Id : record.CatalogId,
                    InsertionX = record.InsertionX,
                    InsertionY = record.InsertionY,
                    RotationRad = record.RotationRad,
                    Connectors = record.Connectors,
                    LengthMm = record.LengthMm,
                    LabelFrozen = record.LabelFrozen
                };
                RecordStore.EraseByDuctId(document.Database, record.DuctId);
                ElementPlacement.Commit(document, SettingsStore.Current, updated, SymbolFactory.Build(updated), new Vec2(record.InsertionX, record.InsertionY), record.RotationRad, 0);
            }

            editor.WriteMessage("\nZmieniono elementów: " + records.Count + ". Nieliczalne są szare.");
        });
    }

    [CommandMethod("DOPASUJ", CommandFlags.Modal)]
    public void FitDuct()
    {
        CommandSupport.Run((document, editor) =>
        {
            var fittingPick = editor.GetEntity(new PromptEntityOptions("\nWskaż kształtkę: "));
            var ductPick = editor.GetEntity(new PromptEntityOptions("\nWskaż kanał do dopasowania: "));
            if (fittingPick.Status != PromptStatus.OK || ductPick.Status != PromptStatus.OK)
                return;
            var hasFitting = false;
            var hasDuct = false;
            var fitting = new DuctRecord();
            var duct = new DuctRecord();
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                if (transaction.GetObject(fittingPick.ObjectId, OpenMode.ForRead) is Entity fittingEntity)
                    hasFitting = RecordStore.TryRead(fittingEntity, out fitting);
                if (transaction.GetObject(ductPick.ObjectId, OpenMode.ForRead) is Entity ductEntity)
                    hasDuct = RecordStore.TryRead(ductEntity, out duct);
                transaction.Commit();
            }

            if (!hasFitting || !hasDuct || !duct.IsQuantity)
            {
                editor.WriteMessage("\nWskaż elementy narysowane wtyczką.");
                return;
            }

            var fittingPorts = ConnectorCodec.Parse(fitting.Connectors);
            var ductPorts = ConnectorCodec.Parse(duct.Connectors);
            if (fittingPorts.Count == 0 || ductPorts.Count < 2)
            {
                editor.WriteMessage("\nBrak punktów przyłączeniowych. Narysuj elementy poleceniem WSTAW, SR lub PR.");
                return;
            }

            Port nearestFitting = fittingPorts[0];
            Port nearestDuct = ductPorts[0];
            var best = double.MaxValue;
            foreach (var port in fittingPorts)
            {
                foreach (var ductPort in ductPorts)
                {
                    var distance = port.Position.Distance(ductPort.Position);
                    if (distance < best)
                    {
                        best = distance;
                        nearestFitting = port;
                        nearestDuct = ductPort;
                    }
                }
            }

            var far = ductPorts[0];
            var farDistance = 0.0;
            foreach (var port in ductPorts)
            {
                var distance = port.Position.Distance(nearestDuct.Position);
                if (distance > farDistance)
                {
                    farDistance = distance;
                    far = port;
                }
            }

            var updated = duct with
            {
                Shape = fitting.Shape == DuctShape.RectRound ? DuctShape.Rectangular : fitting.Shape,
                WidthMm = fitting.WidthMm,
                HeightMm = fitting.HeightMm,
                DiameterMm = fitting.DiameterMm,
                LengthMm = far.Position.Distance(nearestFitting.Position),
                ViewCode = "PLAN"
            };
            var direction = nearestFitting.Position - far.Position;
            var rotation = direction.Length < 1e-6 ? duct.RotationRad : direction.Angle;
            RecordStore.EraseByDuctId(document.Database, duct.DuctId);
            ElementPlacement.Commit(document, SettingsStore.Current, updated, SymbolFactory.Build(updated), far.Position, rotation, 0);
            editor.WriteMessage("\nDopasowano przekrój i długość kanału do kształtki.");
        });
    }

    [CommandMethod("ELEMENTWLASNY", CommandFlags.Modal)]
    public void CustomElement()
    {
        CommandSupport.Run((document, editor) =>
        {
            var selection = editor.GetSelection();
            if (selection.Status != PromptStatus.OK || selection.Value.Count == 0)
                return;
            var ports = new List<Port>();
            editor.WriteMessage("\nWskaż punkty przyłączenia. Enter kończy.");
            while (true)
            {
                var point = editor.GetPoint(new PromptPointOptions("\nPunkt przyłączenia lub Enter: ") { AllowNone = true });
                if (point.Status != PromptStatus.OK)
                    break;
                var direction = editor.GetPoint(new PromptPointOptions("\nKierunek na zewnątrz: ")
                {
                    UseBasePoint = true,
                    BasePoint = point.Value,
                    UseDashedLine = true
                });
                if (direction.Status != PromptStatus.OK)
                    break;
                var vector = new Vec2(direction.Value.X - point.Value.X, direction.Value.Y - point.Value.Y);
                ports.Add(new Port
                {
                    Role = ports.Count == 0 ? "IN" : "OUT",
                    Position = new Vec2(point.Value.X, point.Value.Y),
                    Direction = vector.Length < 1e-6 ? new Vec2(1, 0) : vector.Normalized
                });
            }

            var item = ElementCatalog.Find("custom")!;
            using var form = new ElementForm(item);
            if (form.ShowDialog() != DialogResult.OK)
                return;
            var record = form.Apply(Template(item)) with
            {
                ElementKind = DuctElementKind.Custom,
                Connectors = ConnectorCodec.Format(ports),
                DuctId = Guid.NewGuid().ToString("N")
            };
            using var transaction = document.Database.TransactionManager.StartTransaction();
            RecordStore.EnsureApp(document.Database, transaction);
            var ids = new ObjectIdCollection();
            var first = true;
            foreach (SelectedObject selected in selection.Value)
            {
                if (selected == null || transaction.GetObject(selected.ObjectId, OpenMode.ForWrite) is not Entity entity)
                    continue;
                RecordStore.Attach(entity, transaction, first ? record : record with { Role = "PART" });
                if (!record.Countable)
                    entity.Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, 8);
                ids.Add(entity.ObjectId);
                first = false;
            }

            if (ids.Count > 0)
            {
                var groups = (DBDictionary)transaction.GetObject(document.Database.GroupDictionaryId, OpenMode.ForWrite);
                var group = new Group("Element własny", true);
                groups.SetAt("WENT" + record.DuctId, group);
                transaction.AddNewlyCreatedDBObject(group, true);
                group.Append(ids);
            }

            transaction.Commit();
            editor.WriteMessage("\nZapisano element własny. Weźmie udział w obliczeniach i zestawieniu.");
        });
    }

    [CommandMethod("OBLICZ", CommandFlags.Modal)]
    public void Calculate()
    {
        CommandSupport.Run((document, editor) =>
        {
            var result = NetworkCalculator.Calculate(ReadPlaced(document.Database), 80);
            foreach (var warning in result.Warnings)
                editor.WriteMessage("\nUwaga: " + warning);
            editor.WriteMessage("\nKrytyczny odbiornik: " + result.CriticalTerminalId + ", spadek " + result.CriticalPa.ToString("0.0") + " Pa.");
            foreach (var balance in result.Balances)
                editor.WriteMessage("\n  " + balance.Name + " " + balance.RequiredM3h.ToString("0") + " m³/h, ścieżka " + balance.PathPa.ToString("0.0") + " Pa, niedobór " + balance.ImbalancePa.ToString("0.0") + " Pa.");
            var point = editor.GetPoint(new PromptPointOptions("\nPunkt tabeli wyników lub Enter, aby pominąć: ") { AllowNone = true });
            if (point.Status == PromptStatus.OK)
                TableDrawer.DrawResults(document, point.Value, result);
        });
    }

    [CommandMethod("SPRAWDZ", CommandFlags.Modal)]
    public void Inspect()
    {
        CommandSupport.Run((document, editor) =>
        {
            var picked = editor.GetEntity(new PromptEntityOptions("\nWskaż element: "));
            if (picked.Status != PromptStatus.OK)
                return;
            string? id = null;
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                if (transaction.GetObject(picked.ObjectId, OpenMode.ForRead) is Entity entity && RecordStore.TryRead(entity, out var record))
                    id = record.DuctId;
                transaction.Commit();
            }

            if (string.IsNullOrWhiteSpace(id))
            {
                editor.WriteMessage("\nTo nie jest element wtyczki.");
                return;
            }

            var result = NetworkCalculator.Calculate(ReadPlaced(document.Database), 80);
            foreach (var segment in result.Segments)
            {
                if (!string.Equals(segment.Id, id, StringComparison.OrdinalIgnoreCase))
                    continue;
                editor.WriteMessage(
                    "\n" + segment.Name
                    + ": przepływ " + segment.FlowM3h.ToString("0") + " m³/h"
                    + ", prędkość " + segment.VelocityMs.ToString("0.00") + " m/s"
                    + ", strata miejscowa " + segment.LocalPa.ToString("0.0") + " Pa"
                    + ", tarcie " + segment.FrictionPa.ToString("0.0") + " Pa"
                    + ", narastająco od wentylatora " + segment.CumulativeFromSourcePa.ToString("0.0") + " Pa.");
                return;
            }

            editor.WriteMessage("\nElement nie wszedł do sieci. Sprawdź punkty przyłączenia.");
        });
    }

    [CommandMethod("ZESTTAB", CommandFlags.Modal)]
    public void Table()
    {
        CommandSupport.Run((document, editor) =>
        {
            var kind = PromptReport(editor);
            var report = BoqReportBuilder.Build(kind, RecordStore.ReadQuantities(document.Database));
            editor.WriteMessage("\n" + BoqReportBuilder.ToText(report).Replace("\r\n", "\n").Replace("\n", "\n"));
            var point = editor.GetPoint(new PromptPointOptions("\nPunkt wstawienia tabeli: "));
            if (point.Status != PromptStatus.OK)
                return;
            TableDrawer.DrawReport(document, point.Value, report);
        });
    }

    private static void DrawPath(bool round)
    {
        CommandSupport.Run((document, editor) =>
        {
            var item = ElementCatalog.Find(round ? "duct-round" : "duct-rect")!;
            var elbowItem = ElementCatalog.Find(round ? "elbow-round" : "elbow-rect")!;
            var record = Template(item);
            record = record with
            {
                WidthMm = SettingsStore.Current.WidthMm,
                HeightMm = SettingsStore.Current.HeightMm,
                DiameterMm = SettingsStore.Current.DiameterMm,
                Zeta = 0
            };
            using (var form = new ElementForm(item, record))
            {
                if (form.ShowDialog() != DialogResult.OK)
                    return;
                record = form.Apply(record);
            }

            var points = new List<Point3d>();
            while (true)
            {
                var options = new PromptPointOptions(points.Count == 0
                    ? "\nPunkt ścieżki lub [Zmien]: "
                    : "\nNastępny punkt, [Zmien] albo Enter: ")
                { AllowNone = points.Count > 0 };
                options.Keywords.Add("Zmien");
                if (points.Count > 0)
                {
                    options.UseBasePoint = true;
                    options.BasePoint = points[points.Count - 1];
                    options.UseDashedLine = true;
                }

                var result = editor.GetPoint(options);
                if (result.Status == PromptStatus.Keyword)
                {
                    using var again = new ElementForm(item, record);
                    if (again.ShowDialog() == DialogResult.OK)
                        record = again.Apply(record);
                    continue;
                }

                if (result.Status != PromptStatus.OK)
                    break;
                points.Add(result.Value);
            }

            if (points.Count < 2)
            {
                editor.WriteMessage("\nPotrzebne są co najmniej dwa punkty.");
                return;
            }

            var radius = SettingsStore.Current.ElbowRadiusMm;
            var pieces = PathDesigner.Build(points.ConvertAll(point => new Vec2(point.X, point.Y)), radius);
            foreach (var piece in pieces)
            {
                var pieceRecord = piece.IsElbow
                    ? record with { ElementKind = DuctElementKind.Elbow, CatalogId = elbowItem.Id, LengthMm = piece.Length, ElbowAngleDeg = (int)Math.Round(piece.AngleDeg), Zeta = elbowItem.DefaultZeta, DuctId = "" }
                    : record with { ElementKind = item.Kind, LengthMm = piece.Length, Zeta = 0, DuctId = "" };
                var symbol = SymbolFactory.Build(pieceRecord);
                ElementPlacement.Commit(document, SettingsStore.Current, pieceRecord, symbol, piece.Start, piece.DirectionRad, points[0].Z, mirrorY: piece.IsElbow && !piece.TurnLeft);
            }

            editor.WriteMessage("\nNarysowano odcinków: " + pieces.Count + ".");
        });
    }

    private static void SetFrozen(bool frozen)
    {
        CommandSupport.Run((document, editor) =>
        {
            var selection = editor.GetSelection();
            if (selection.Status != PromptStatus.OK)
                return;
            var count = 0;
            using var transaction = document.Database.TransactionManager.StartTransaction();
            foreach (SelectedObject selected in selection.Value)
            {
                if (selected == null || transaction.GetObject(selected.ObjectId, OpenMode.ForWrite) is not Entity entity)
                    continue;
                if (!RecordStore.TryRead(entity, out var record))
                    continue;
                RecordStore.Attach(entity, transaction, record with { LabelFrozen = frozen });
                count++;
            }

            transaction.Commit();
            editor.WriteMessage(frozen ? "\nZamrożono opisy: " + count + "." : "\nOdblokowano opisy: " + count + ".");
        });
    }

    private static BoqReportKind PromptReport(Editor editor)
    {
        var options = new PromptKeywordOptions("\nRodzaj zestawienia [Klasyczne/Knr/Producent/Szczegolowe/Rysunki] <Klasyczne>: ")
        {
            AllowNone = true
        };
        options.Keywords.Add("Klasyczne");
        options.Keywords.Add("Knr");
        options.Keywords.Add("Producent");
        options.Keywords.Add("Szczegolowe");
        options.Keywords.Add("Rysunki");
        var result = editor.GetKeywords(options);
        if (result.Status != PromptStatus.OK)
            return BoqReportKind.Classic;
        return result.StringResult switch
        {
            "Knr" => BoqReportKind.Knr,
            "Producent" => BoqReportKind.Manufacturer,
            "Szczegolowe" => BoqReportKind.Detailed,
            "Rysunki" => BoqReportKind.WithDrawings,
            _ => BoqReportKind.Classic
        };
    }

    private static List<PlacedElement> ReadPlaced(Database database)
    {
        var placed = new List<PlacedElement>();
        foreach (var record in RecordStore.ReadQuantities(database))
        {
            if (!record.IsQuantity)
                continue;
            placed.Add(new PlacedElement
            {
                Record = record,
                Connectors = ConnectorCodec.Parse(record.Connectors)
            });
        }

        return placed;
    }

    private static DuctRecord Template(CatalogItem item) => new()
    {
        SystemTag = SettingsStore.Current.SystemTag,
        SystemKind = SettingsStore.Current.SystemKind,
        ElementKind = item.Kind,
        Shape = item.Shape,
        CatalogId = item.Id,
        DisplayName = item.Name,
        Producer = item.Producer,
        CatalogNumber = item.CatalogNumber,
        Zeta = item.DefaultZeta,
        NominalDropPa = item.NominalDropPa,
        NominalFlowM3h = item.NominalFlowM3h,
        IsTerminal = item.IsTerminal,
        IsSource = item.IsSource,
        WidthMm = SettingsStore.Current.WidthMm,
        HeightMm = SettingsStore.Current.HeightMm,
        DiameterMm = SettingsStore.Current.DiameterMm,
        ElbowAngleDeg = 90,
        OpeningPercent = 100,
        Countable = true,
        Role = DuctRecord.QuantityRole
    };

    private static CatalogItem InferItem(DuctRecord record)
    {
        var found = ElementCatalog.Find(record.CatalogId);
        if (found != null)
            return found;
        foreach (var item in ElementCatalog.All)
        {
            if (item.Kind == record.ElementKind && item.Shape == record.Shape)
                return item;
        }

        return ElementCatalog.Find("custom")!;
    }
}
