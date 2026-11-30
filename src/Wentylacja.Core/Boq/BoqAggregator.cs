using Wentylacja.Core.Calc;
using Wentylacja.Core.Model;
using Wentylacja.Core.Sizing;

namespace Wentylacja.Core.Boq;

public sealed record BoqItem(
    string SystemTag,
    DuctElementKind ElementKind,
    string ElementName,
    string ShapeName,
    string SizeLabel,
    double LengthM,
    double AreaM2,
    int Count,
    double? AirflowM3h,
    double? VelocityMs);

public static class BoqAggregator
{
    public static IReadOnlyList<BoqItem> Aggregate(IEnumerable<DuctRecord> records)
    {
        if (records == null)
            throw new ArgumentNullException(nameof(records));
        var groups = new Dictionary<GroupKey, List<DuctRecord>>();
        foreach (var record in records)
        {
            if (!record.IsQuantity || !record.Countable)
                continue;
            var key = GroupKey.From(record);
            if (!groups.TryGetValue(key, out var list))
            {
                list = [];
                groups.Add(key, list);
            }

            list.Add(record);
        }

        var items = new List<BoqItem>(groups.Count);
        foreach (var pair in groups)
        {
            var list = pair.Value;
            var sample = list[0];
            var flow = UniformAirflow(list);
            double? velocity = null;
            if (flow is > 0 && AirflowMath.TryVelocity(sample with { AirflowM3h = flow }, out var computed))
                velocity = computed;

            items.Add(new BoqItem(
                sample.SystemTag,
                sample.ElementKind,
                DuctRecordCodec.PolishElement(sample.ElementKind, sample.ElbowAngleDeg),
                DuctRecordCodec.PolishShape(sample.Shape),
                SizeLabel.For(sample),
                list.Sum(SurfaceAreaCalculator.LengthM),
                list.Sum(SurfaceAreaCalculator.AreaM2),
                list.Count,
                flow,
                velocity));
        }

        items.Sort(static (left, right) =>
        {
            var bySystem = string.Compare(left.SystemTag, right.SystemTag, StringComparison.OrdinalIgnoreCase);
            if (bySystem != 0)
                return bySystem;
            var byKind = ((int)left.ElementKind).CompareTo((int)right.ElementKind);
            if (byKind != 0)
                return byKind;
            return string.Compare(left.SizeLabel, right.SizeLabel, StringComparison.OrdinalIgnoreCase);
        });
        return items;
    }

    private static double? UniformAirflow(List<DuctRecord> records)
    {
        double? flow = null;
        var first = true;
        foreach (var record in records)
        {
            var current = record.PositiveAirflow;
            if (first)
            {
                flow = current;
                first = false;
                continue;
            }

            if (flow is null && current is null)
                continue;
            if (flow is null || current is null || Math.Abs(flow.Value - current.Value) > 0.01)
                return null;
        }

        return flow;
    }

    private readonly record struct GroupKey(string System, DuctElementKind Kind, int Angle, DuctShape Shape, string Size)
    {
        public static GroupKey From(DuctRecord record) => new(
            record.SystemTag.Trim().ToUpperInvariant(),
            record.ElementKind,
            record.ElementKind == DuctElementKind.Elbow ? record.ElbowAngleDeg : 0,
            record.Shape,
            SizeLabel.For(record));
    }
}
