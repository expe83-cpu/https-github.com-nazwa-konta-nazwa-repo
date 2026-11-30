using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Wentylacja.Core.Boq;
using Wentylacja.Core.Geometry;
using Wentylacja.Core.Network;
using Wentylacja.Core.Sizing;

namespace Wentylacja.Drawing;

internal static class TableDrawer
{
    public static void DrawReport(Document document, Point3d origin, BoqReport report)
    {
        var headers = new[] { "System", "Kategoria", "Element", "Wymiar", "Długość m", "Pow. m²", "Szt." };
        var rows = new string[report.Rows.Count][];
        for (var i = 0; i < report.Rows.Count; i++)
        {
            var row = report.Rows[i];
            rows[i] = new[]
            {
                row.System, row.Category, row.Element, row.Size,
                NumberText.Fixed(row.LengthM, 2), NumberText.Fixed(row.AreaM2, 2), row.Count.ToString()
            };
        }

        Draw(document, origin, report.Title, headers, rows);
        if (report.Sketches.Count == 0)
            return;
        using (document.LockDocument())
        using (var transaction = document.Database.TransactionManager.StartTransaction())
        {
            var space = (BlockTableRecord)transaction.GetObject(document.Database.CurrentSpaceId, OpenMode.ForWrite);
            var x = origin.X;
            var y = origin.Y - 800 - report.Rows.Count * 280;
            foreach (var sketch in report.Sketches)
            {
                var note = new DBText { Position = new Point3d(x, y + 500, 0), Height = 80, TextString = sketch.Title + " " + sketch.Size };
                space.AppendEntity(note);
                transaction.AddNewlyCreatedDBObject(note, true);
                foreach (var curve in sketch.Curves)
                {
                    Entity entity = curve is Line2 line
                        ? new Line(Scale(line.A, x, y - 200, 0.4), Scale(line.B, x, y - 200, 0.4))
                        : new Line(Scale(curve.Start, x, y - 200, 0.4), Scale(curve.End, x, y - 200, 0.4));
                    space.AppendEntity(entity);
                    transaction.AddNewlyCreatedDBObject(entity, true);
                }

                var dimensionY = y - 280;
                foreach (var dimension in sketch.Dimensions)
                {
                    var text = new DBText { Position = new Point3d(x, dimensionY, 0), Height = 70, TextString = dimension };
                    space.AppendEntity(text);
                    transaction.AddNewlyCreatedDBObject(text, true);
                    dimensionY -= 90;
                }

                x += 1200;
            }

            transaction.Commit();
        }
    }

    public static void DrawResults(Document document, Point3d origin, NetworkResult result)
    {
        var headers = new[] { "Element", "Przepływ", "v m/s", "Tarcie Pa", "Miejscowe Pa", "Narastająco", "Krytyczna" };
        var rows = new string[result.Segments.Count][];
        for (var i = 0; i < result.Segments.Count; i++)
        {
            var segment = result.Segments[i];
            rows[i] = new[]
            {
                segment.Name,
                NumberText.Fixed(segment.FlowM3h, 0),
                NumberText.Fixed(segment.VelocityMs, 2),
                NumberText.Fixed(segment.FrictionPa, 1),
                NumberText.Fixed(segment.LocalPa, 1),
                NumberText.Fixed(segment.CumulativeFromSourcePa, 1),
                segment.OnCriticalPath ? "tak" : ""
            };
        }

        Draw(document, origin, "Obliczenia strat ciśnienia", headers, rows);
    }

    private static void Draw(Document document, Point3d origin, string title, string[] headers, string[][] rows)
    {
        using (document.LockDocument())
        using (var transaction = document.Database.TransactionManager.StartTransaction())
        {
            var space = (BlockTableRecord)transaction.GetObject(document.Database.CurrentSpaceId, OpenMode.ForWrite);
            var table = new Table();
            table.SetSize(rows.Length + 2, headers.Length);
            table.Position = origin;
            table.SetRowHeight(250);
            table.SetColumnWidth(900);
            table.Cells[0, 0].TextString = title;
            for (var column = 0; column < headers.Length; column++)
                table.Cells[1, column].TextString = headers[column];
            for (var row = 0; row < rows.Length; row++)
            {
                for (var column = 0; column < headers.Length && column < rows[row].Length; column++)
                    table.Cells[row + 2, column].TextString = rows[row][column] ?? "";
            }

            space.AppendEntity(table);
            transaction.AddNewlyCreatedDBObject(table, true);
            transaction.Commit();
        }
    }

    private static Point3d Scale(Vec2 point, double originX, double originY, double factor) =>
        new(originX + point.X * factor, originY + point.Y * factor, 0);
}
