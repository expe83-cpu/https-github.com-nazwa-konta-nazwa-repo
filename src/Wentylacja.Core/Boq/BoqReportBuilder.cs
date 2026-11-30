using System.Text;
using Wentylacja.Core.Calc;
using Wentylacja.Core.Geometry;
using Wentylacja.Core.Model;
using Wentylacja.Core.Sizing;

namespace Wentylacja.Core.Boq;

public enum BoqReportKind
{
    Classic,
    Knr,
    Manufacturer,
    Detailed,
    WithDrawings
}

public sealed class BoqReportRow
{
    public string System { get; init; } = "";

    public string Category { get; init; } = "";

    public string Element { get; init; } = "";

    public string Size { get; init; } = "";

    public string Producer { get; init; } = "";

    public string CatalogNumber { get; init; } = "";

    public double LengthM { get; init; }

    public double AreaM2 { get; init; }

    public int Count { get; init; }

    public string Text { get; init; } = "";
}

public sealed class FittingSketch
{
    public string Title { get; init; } = "";

    public string Size { get; init; } = "";

    public IReadOnlyList<Curve2> Curves { get; init; } = Array.Empty<Curve2>();

    public IReadOnlyList<string> Dimensions { get; init; } = Array.Empty<string>();
}

public sealed class BoqReport
{
    public string Title { get; init; } = "";

    public IReadOnlyList<BoqReportRow> Rows { get; init; } = Array.Empty<BoqReportRow>();

    public IReadOnlyList<FittingSketch> Sketches { get; init; } = Array.Empty<FittingSketch>();
}

public static class BoqReportBuilder
{
    public static BoqReport Build(BoqReportKind kind, IEnumerable<DuctRecord> records)
    {
        var list = new List<DuctRecord>();
        if (records != null)
        {
            foreach (var record in records)
            {
                if (record != null && record.IsQuantity && record.Countable)
                    list.Add(record);
            }
        }

        return kind switch
        {
            BoqReportKind.Knr => Knr(list),
            BoqReportKind.Manufacturer => ByProducer(list),
            BoqReportKind.Detailed => Detailed(list, withSketches: false),
            BoqReportKind.WithDrawings => Detailed(list, withSketches: true),
            _ => Classic(list)
        };
    }

    public static byte[] ToCsv(BoqReport report)
    {
        var builder = new StringBuilder();
        builder.Append("System;Kategoria;Element;Wymiar;Producent;Nr katalogowy;Długość [m];Powierzchnia [m²];Szt.;Opis\r\n");
        foreach (var row in report.Rows)
        {
            builder.Append(CsvExporter.Escape(row.System)).Append(';')
                .Append(CsvExporter.Escape(row.Category)).Append(';')
                .Append(CsvExporter.Escape(row.Element)).Append(';')
                .Append(CsvExporter.Escape(row.Size)).Append(';')
                .Append(CsvExporter.Escape(row.Producer)).Append(';')
                .Append(CsvExporter.Escape(row.CatalogNumber)).Append(';')
                .Append(NumberText.Fixed(row.LengthM, 2)).Append(';')
                .Append(NumberText.Fixed(row.AreaM2, 2)).Append(';')
                .Append(row.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(';')
                .Append(CsvExporter.Escape(row.Text)).Append("\r\n");
        }

        var body = Encoding.UTF8.GetBytes(builder.ToString());
        var bom = Encoding.UTF8.GetPreamble();
        var bytes = new byte[bom.Length + body.Length];
        bom.CopyTo(bytes, 0);
        body.CopyTo(bytes, bom.Length);
        return bytes;
    }

    public static string PerimeterBand(double perimeterMm)
    {
        if (perimeterMm <= 1000)
            return "obwód do 1000 mm";
        if (perimeterMm <= 1400)
            return "obwód 1000–1400 mm";
        if (perimeterMm <= 1800)
            return "obwód 1400–1800 mm";
        if (perimeterMm <= 2400)
            return "obwód 1800–2400 mm";
        return "obwód powyżej 2400 mm";
    }

    public static string ToText(BoqReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine(report.Title);
        foreach (var row in report.Rows)
        {
            builder.Append(row.System).Append(" | ")
                .Append(row.Category).Append(" | ")
                .Append(row.Element).Append(" | ")
                .Append(row.Size).Append(" | ")
                .Append(NumberText.Fixed(row.LengthM, 2)).Append(" m | ")
                .Append(NumberText.Fixed(row.AreaM2, 2)).Append(" m² | ")
                .Append(row.Count).AppendLine(" szt.");
        }

        if (report.Rows.Count == 0)
            builder.AppendLine("Brak pozycji do zestawienia.");
        return builder.ToString();
    }

    private static BoqReport Classic(List<DuctRecord> records)
    {
        var items = BoqAggregator.Aggregate(records);
        var rows = new List<BoqReportRow>();
        foreach (var item in items)
        {
            rows.Add(new BoqReportRow
            {
                System = item.SystemTag,
                Category = "Klasyczne",
                Element = item.ElementName,
                Size = item.SizeLabel,
                LengthM = item.LengthM,
                AreaM2 = item.AreaM2,
                Count = item.Count
            });
        }

        return new BoqReport { Title = "Zestawienie klasyczne", Rows = rows };
    }

    private static BoqReport Knr(List<DuctRecord> records)
    {
        var ducts = new Dictionary<string, BoqReportRow>();
        var fittings = new Dictionary<string, BoqReportRow>();
        foreach (var record in records)
        {
            var size = SizeLabel.For(record);
            if (record.ElementKind is DuctElementKind.Run or DuctElementKind.Flexible)
            {
                var band = record.Shape == DuctShape.Round
                    ? "Ø" + NumberText.Flexible(record.DiameterMm)
                    : PerimeterBand(2 * (record.WidthMm + record.HeightMm));
                var key = record.SystemTag + "|" + band;
                Add(ducts, key, new BoqReportRow
                {
                    System = record.SystemTag,
                    Category = "Kanały",
                    Element = record.ElementKind == DuctElementKind.Flexible ? "Kanał elastyczny" : "Kanał",
                    Size = band,
                    LengthM = SurfaceAreaCalculator.LengthM(record),
                    AreaM2 = SurfaceAreaCalculator.AreaM2(record),
                    Count = 1
                });
            }
            else
            {
                var key = record.SystemTag + "|" + DuctRecordCodec.PolishElement(record.ElementKind, record.ElbowAngleDeg) + "|" + size;
                Add(fittings, key, new BoqReportRow
                {
                    System = record.SystemTag,
                    Category = "Kształtki i osprzęt",
                    Element = DuctRecordCodec.PolishElement(record.ElementKind, record.ElbowAngleDeg),
                    Size = size,
                    AreaM2 = SurfaceAreaCalculator.AreaM2(record),
                    Count = 1
                });
            }
        }

        var rows = new List<BoqReportRow>();
        rows.AddRange(ducts.Values);
        rows.AddRange(fittings.Values);
        return new BoqReport { Title = "Zestawienie KNR", Rows = rows };
    }

    private static BoqReport ByProducer(List<DuctRecord> records)
    {
        var groups = new Dictionary<string, BoqReportRow>();
        foreach (var record in records)
        {
            var key = record.Producer + "|" + record.CatalogNumber + "|" + record.ElementKind + "|" + SizeLabel.For(record);
            Add(groups, key, new BoqReportRow
            {
                System = record.SystemTag,
                Category = record.Producer,
                Element = string.IsNullOrWhiteSpace(record.DisplayName) ? DuctRecordCodec.PolishElement(record.ElementKind) : record.DisplayName,
                Size = SizeLabel.For(record),
                Producer = record.Producer,
                CatalogNumber = record.CatalogNumber,
                LengthM = SurfaceAreaCalculator.LengthM(record),
                AreaM2 = SurfaceAreaCalculator.AreaM2(record),
                Count = 1,
                Text = record.BoqText
            });
        }

        return new BoqReport { Title = "Zestawienie wg producenta", Rows = groups.Values.ToList() };
    }

    private static BoqReport Detailed(List<DuctRecord> records, bool withSketches)
    {
        var groups = new Dictionary<string, BoqReportRow>();
        var sketches = new List<FittingSketch>();
        foreach (var record in records)
        {
            var key = record.SystemTag + "|" + record.ElementKind + "|" + SizeLabel.For(record) + "|" + record.ElbowAngleDeg;
            Add(groups, key, new BoqReportRow
            {
                System = record.SystemTag,
                Category = "Szczegółowe",
                Element = DuctRecordCodec.PolishElement(record.ElementKind, record.ElbowAngleDeg),
                Size = SizeLabel.For(record),
                LengthM = SurfaceAreaCalculator.LengthM(record),
                AreaM2 = SurfaceAreaCalculator.AreaM2(record),
                Count = 1,
                Text = record.BoqText
            });
            if (withSketches && record.Shape != DuctShape.Round && record.ElementKind is DuctElementKind.Elbow or DuctElementKind.Tee or DuctElementKind.Reducer or DuctElementKind.Transition or DuctElementKind.Plenum)
                sketches.Add(Sketch(record));
        }

        return new BoqReport
        {
            Title = withSketches ? "Zestawienie z rysunkami kształtek" : "Zestawienie szczegółowe",
            Rows = groups.Values.ToList(),
            Sketches = sketches
        };
    }

    private static FittingSketch Sketch(DuctRecord record)
    {
        var w = Math.Max(record.WidthMm, 200);
        var h = Math.Max(record.HeightMm, 100);
        var curves = new List<Curve2>
        {
            new Line2(new Vec2(0, 0), new Vec2(w, 0)),
            new Line2(new Vec2(w, 0), new Vec2(w, h)),
            new Line2(new Vec2(w, h), new Vec2(0, h)),
            new Line2(new Vec2(0, h), new Vec2(0, 0))
        };
        if (record.ElementKind == DuctElementKind.Elbow)
            curves.Add(new Arc2(new Vec2(0, 0), Math.Min(w, h) * 0.6, 0, Math.PI / 2));
        return new FittingSketch
        {
            Title = DuctRecordCodec.PolishElement(record.ElementKind, record.ElbowAngleDeg),
            Size = SizeLabel.For(record),
            Curves = curves,
            Dimensions = new[] { "a=" + NumberText.Flexible(w), "b=" + NumberText.Flexible(h) }
        };
    }

    private static void Add(Dictionary<string, BoqReportRow> groups, string key, BoqReportRow row)
    {
        if (!groups.TryGetValue(key, out var existing))
        {
            groups[key] = row;
            return;
        }

        groups[key] = new BoqReportRow
        {
            System = existing.System,
            Category = existing.Category,
            Element = existing.Element,
            Size = existing.Size,
            Producer = existing.Producer,
            CatalogNumber = existing.CatalogNumber,
            LengthM = existing.LengthM + row.LengthM,
            AreaM2 = existing.AreaM2 + row.AreaM2,
            Count = existing.Count + row.Count,
            Text = existing.Text
        };
    }
}
