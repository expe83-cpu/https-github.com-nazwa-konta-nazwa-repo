using System.IO;
using System.Linq;
using System.Windows.Forms;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using Wentylacja.Core.Boq;
using Wentylacja.Core.Calc;
using Wentylacja.Core.Sizing;
using Wentylacja.Drawing;
using Wentylacja.Ui;

namespace Wentylacja.Commands;

public sealed class BoqCommands
{
    [CommandMethod("ZESTAWIENIE", CommandFlags.Modal)]
    public void Report()
    {
        CommandSupport.Run((document, editor) =>
        {
            var text = BoqTextFormatter.Format(Collect(document.Database));
            foreach (var line in text.Replace("\r\n", "\n").Split('\n'))
            {
                if (line.Length > 0)
                    editor.WriteMessage("\n" + line);
            }
        });
    }

    [CommandMethod("WENTCSV", CommandFlags.Modal)]
    public void ExportCsv()
    {
        CommandSupport.Run((document, editor) =>
        {
            var items = Collect(document.Database);
            using var dialog = new SaveFileDialog
            {
                Title = "Zapisz zestawienie wentylacji",
                Filter = "CSV (*.csv)|*.csv",
                FileName = "zestawienie-wentylacja.csv",
                AddExtension = true,
                OverwritePrompt = true,
                DefaultExt = "csv"
            };
            if (dialog.ShowDialog() != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
                return;

            File.WriteAllBytes(dialog.FileName, CsvExporter.ToBytes(items));
            editor.WriteMessage(
                $"\nZapisano {dialog.FileName}. Pozycji: {items.Count}, długość {NumberText.Fixed(items.Sum(item => item.LengthM), 2)} m, powierzchnia {NumberText.Fixed(items.Sum(item => item.AreaM2), 2)} m².");
        });
    }

    [CommandMethod("WENTWAR", CommandFlags.Modal)]
    public void EnsureLayers()
    {
        CommandSupport.Run((document, editor) =>
        {
            using (document.LockDocument())
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                var layers = LayerService.EnsureSystemLayers(document.Database, transaction, SettingsStore.Current);
                transaction.Commit();
                editor.WriteMessage($"\nWarstwy: {layers.Duct}, {layers.Axis}, {layers.Text}.");
            }
        });
    }

    private static System.Collections.Generic.IReadOnlyList<BoqItem> Collect(Database database)
    {
        var records = RecordStore.ReadQuantities(database).Where(record => record.IsQuantity);
        return BoqAggregator.Aggregate(records);
    }
}
