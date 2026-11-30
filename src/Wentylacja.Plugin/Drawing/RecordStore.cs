using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Wentylacja.Core.Model;

namespace Wentylacja.Drawing;

internal static class RecordStore
{
    public static void EnsureApp(Database database, Transaction transaction)
    {
        var table = (RegAppTable)transaction.GetObject(database.RegAppTableId, OpenMode.ForRead);
        if (table.Has(DuctRecord.AppName))
            return;

        table.UpgradeOpen();
        var record = new RegAppTableRecord { Name = DuctRecord.AppName };
        table.Add(record);
        transaction.AddNewlyCreatedDBObject(record, true);
    }

    public static void Attach(Entity entity, Transaction transaction, DuctRecord record)
    {
        var fields = DuctRecordCodec.Encode(record);
        var xdata = new List<TypedValue>
        {
            new((int)DxfCode.ExtendedDataRegAppName, DuctRecord.AppName)
        };
        xdata.AddRange(fields.Select(field => new TypedValue((int)DxfCode.ExtendedDataAsciiString, field.Text)));
        entity.XData = new ResultBuffer(xdata.ToArray());

        if (!record.IsQuantity)
            return;

        if (entity.ExtensionDictionary == ObjectId.Null)
            entity.CreateExtensionDictionary();
        var dictionary = (DBDictionary)transaction.GetObject(entity.ExtensionDictionary, OpenMode.ForWrite);
        var xrecord = new Xrecord
        {
            Data = new ResultBuffer(fields.Select(field => new TypedValue(field.Code, field.Text)).ToArray())
        };
        dictionary.SetAt(DuctRecord.AppName, xrecord);
        transaction.AddNewlyCreatedDBObject(xrecord, true);
    }

    public static List<DuctRecord> ReadQuantities(Database database)
    {
        var records = new List<DuctRecord>();
        using var transaction = database.TransactionManager.StartTransaction();
        var blocks = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForRead);
        foreach (ObjectId blockId in blocks)
        {
            if (transaction.GetObject(blockId, OpenMode.ForRead) is not BlockTableRecord block || !block.IsLayout)
                continue;
            foreach (ObjectId id in block)
            {
                if (transaction.GetObject(id, OpenMode.ForRead) is not Entity entity)
                    continue;
                using var data = entity.GetXDataForApplication(DuctRecord.AppName);
                if (data == null)
                    continue;
                var fields = data.AsArray().Select(value => new XField(value.TypeCode, value.Value?.ToString() ?? ""));
                if (DuctRecordCodec.TryDecode(fields, out var record))
                    records.Add(record);
            }
        }

        transaction.Commit();
        return records;
    }
}
