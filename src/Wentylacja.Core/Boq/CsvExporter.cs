using System.Text;
using Wentylacja.Core.Sizing;

namespace Wentylacja.Core.Boq;

public static class CsvExporter
{
    public static byte[] ToBytes(IReadOnlyList<BoqItem> items, bool includeTotal = true)
    {
        var builder = new StringBuilder();
        builder.Append("System;Element;Kształt;Wymiar;Długość [m];Powierzchnia [m²];Szt.;Przepływ [m³/h];Prędkość [m/s]\r\n");
        foreach (var item in items)
            AppendRow(builder, item.SystemTag, item.ElementName, item.ShapeName, item.SizeLabel, item.LengthM, item.AreaM2, item.Count, item.AirflowM3h, item.VelocityMs);
        if (includeTotal)
        {
            AppendRow(
                builder,
                "RAZEM",
                "",
                "",
                "",
                items.Sum(item => item.LengthM),
                items.Sum(item => item.AreaM2),
                items.Sum(item => item.Count),
                null,
                null);
        }

        var body = Encoding.UTF8.GetBytes(builder.ToString());
        var bom = Encoding.UTF8.GetPreamble();
        var result = new byte[bom.Length + body.Length];
        bom.CopyTo(result, 0);
        body.CopyTo(result, bom.Length);
        return result;
    }

    private static void AppendRow(
        StringBuilder builder,
        string system,
        string element,
        string shape,
        string size,
        double lengthM,
        double areaM2,
        int count,
        double? airflow,
        double? velocity)
    {
        builder.Append(Escape(system)).Append(';')
            .Append(Escape(element)).Append(';')
            .Append(Escape(shape)).Append(';')
            .Append(Escape(size)).Append(';')
            .Append(NumberText.Fixed(lengthM, 2)).Append(';')
            .Append(NumberText.Fixed(areaM2, 2)).Append(';')
            .Append(count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(';')
            .Append(airflow is double flow ? NumberText.Flexible(flow) : "").Append(';')
            .Append(velocity is double speed ? NumberText.Fixed(speed, 2) : "")
            .Append("\r\n");
    }

    public static string Escape(string? value)
    {
        var text = value ?? "";
        if (text.Length > 0 && text[0] is '=' or '+' or '-' or '@')
            text = "'" + text;
        if (text.Contains(';') || text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
            return "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        return text;
    }
}
