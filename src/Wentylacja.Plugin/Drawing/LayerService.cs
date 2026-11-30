using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Wentylacja.Core.Settings;
using Wentylacja.Core.Systems;

namespace Wentylacja.Drawing;

internal static class LayerService
{
    public readonly record struct LayerSet(string Duct, string Axis, string Text);

    public static LayerSet EnsureSystemLayers(Database database, Transaction transaction, DuctSettings settings)
    {
        var names = new LayerSet(
            LayerNames.ForSystem(settings.SystemTag),
            LayerNames.Centerline(settings.SystemTag),
            LayerNames.Text(settings.SystemTag));
        Ensure(database, transaction, names.Duct, settings.LayerColorAci, centerline: false);
        Ensure(database, transaction, names.Axis, 8, centerline: true);
        Ensure(database, transaction, names.Text, 7, centerline: false);
        return names;
    }

    private static void Ensure(Database database, Transaction transaction, string name, short aci, bool centerline)
    {
        var table = (LayerTable)transaction.GetObject(database.LayerTableId, OpenMode.ForRead);
        if (table.Has(name))
        {
            if (centerline)
                TryAssignCenterLinetype(database, transaction, (LayerTableRecord)transaction.GetObject(table[name], OpenMode.ForWrite));
            return;
        }

        table.UpgradeOpen();
        var layer = new LayerTableRecord
        {
            Name = name,
            Color = Color.FromColorIndex(ColorMethod.ByAci, SystemPresets.NormalizeAci(aci))
        };
        table.Add(layer);
        transaction.AddNewlyCreatedDBObject(layer, true);
        if (centerline)
            TryAssignCenterLinetype(database, transaction, layer);
    }

    private static void TryAssignCenterLinetype(Database database, Transaction transaction, LayerTableRecord layer)
    {
        var linetypes = (LinetypeTable)transaction.GetObject(database.LinetypeTableId, OpenMode.ForRead);
        if (!linetypes.Has("CENTER"))
        {
            foreach (var file in new[] { "acadiso.lin", "acad.lin" })
            {
                try
                {
                    database.LoadLineTypeFile("CENTER", file);
                    break;
                }
                catch (System.Exception)
                {
                    // Zostaje linia ciągła, gdy plik wzorów nie jest dostępny.
                }
            }
        }

        if (linetypes.Has("CENTER"))
            layer.LinetypeObjectId = linetypes["CENTER"];
    }
}
