using Wentylacja.Core.Calc;
using Wentylacja.Core.Geometry;
using Wentylacja.Core.Model;

namespace Wentylacja.Core.Network;

public sealed class PlacedElement
{
    public DuctRecord Record { get; init; } = new();

    public IReadOnlyList<Port> Connectors { get; init; } = Array.Empty<Port>();
}

public sealed class SegmentResult
{
    public string Id { get; init; } = "";

    public string Name { get; init; } = "";

    public double FlowM3h { get; init; }

    public double VelocityMs { get; init; }

    public double FrictionPa { get; init; }

    public double LocalPa { get; init; }

    public double TotalPa { get; init; }

    public double CumulativeFromSourcePa { get; init; }

    public bool OnCriticalPath { get; init; }
}

public sealed class TerminalBalance
{
    public string Id { get; init; } = "";

    public string Name { get; init; } = "";

    public double RequiredM3h { get; init; }

    public double PathPa { get; init; }

    public double ImbalancePa { get; init; }
}

public sealed class NetworkResult
{
    public IReadOnlyList<SegmentResult> Segments { get; init; } = Array.Empty<SegmentResult>();

    public string CriticalTerminalId { get; init; } = "";

    public double CriticalPa { get; init; }

    public IReadOnlyList<TerminalBalance> Balances { get; init; } = Array.Empty<TerminalBalance>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public static class NetworkCalculator
{
    public static NetworkResult Calculate(IReadOnlyList<PlacedElement> elements, double tolerance = 80)
    {
        if (elements == null)
            throw new ArgumentNullException(nameof(elements));
        var warnings = new List<string>();
        var nodes = new List<PlacedElement>();
        foreach (var element in elements)
        {
            if (element?.Record == null || !element.Record.IsQuantity)
                continue;
            nodes.Add(element);
        }

        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < nodes.Count; i++)
        {
            var id = string.IsNullOrWhiteSpace(nodes[i].Record.DuctId) ? "E" + i : nodes[i].Record.DuctId;
            if (!index.ContainsKey(id))
                index[id] = i;
        }

        var neighbors = new List<int>[nodes.Count];
        for (var i = 0; i < nodes.Count; i++)
            neighbors[i] = new List<int>();

        for (var i = 0; i < nodes.Count; i++)
        {
            for (var j = i + 1; j < nodes.Count; j++)
            {
                if (!PortsMatch(nodes[i].Connectors, nodes[j].Connectors, tolerance))
                    continue;
                neighbors[i].Add(j);
                neighbors[j].Add(i);
            }
        }

        var sources = new List<int>();
        for (var i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].Record.IsSource || nodes[i].Record.ElementKind == DuctElementKind.Fan)
                sources.Add(i);
        }

        if (sources.Count == 0)
        {
            warnings.Add("Brak wentylatora — za źródło przyjęto elementy bez sąsiada od strony wlotu.");
            for (var i = 0; i < nodes.Count; i++)
            {
                if (neighbors[i].Count <= 1 && !nodes[i].Record.IsTerminal)
                    sources.Add(i);
            }
        }

        if (sources.Count == 0 && nodes.Count > 0)
            sources.Add(0);

        var parent = new int[nodes.Count];
        for (var i = 0; i < parent.Length; i++)
            parent[i] = -1;
        var children = new List<int>[nodes.Count];
        for (var i = 0; i < nodes.Count; i++)
            children[i] = new List<int>();
        var seen = new bool[nodes.Count];
        var queue = new Queue<int>();
        foreach (var source in sources)
        {
            if (seen[source])
                continue;
            seen[source] = true;
            queue.Enqueue(source);
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var next in neighbors[current])
            {
                if (seen[next])
                {
                    if (parent[next] != current && parent[current] != next)
                        warnings.Add("Wykryto oczko w sieci — gałąź pominięta przy rozpływie.");
                    continue;
                }

                seen[next] = true;
                parent[next] = current;
                children[current].Add(next);
                queue.Enqueue(next);
            }
        }

        var flow = new double[nodes.Count];
        var order = new List<int>();
        Depth(sources, children, order);
        for (var i = order.Count - 1; i >= 0; i--)
        {
            var node = order[i];
            var record = nodes[node].Record;
            if (record.IsTerminal || record.ElementKind == DuctElementKind.Grille)
                flow[node] = record.PositiveAirflow ?? 0;
            foreach (var child in children[node])
                flow[node] += flow[child];
        }

        var friction = new double[nodes.Count];
        var local = new double[nodes.Count];
        var velocity = new double[nodes.Count];
        for (var i = 0; i < nodes.Count; i++)
        {
            var loss = Loss(nodes[i].Record, flow[i]);
            friction[i] = loss.Friction;
            local[i] = loss.Local;
            velocity[i] = loss.Velocity;
        }

        var cumulative = new double[nodes.Count];
        foreach (var source in sources)
            Walk(source, 0, children, friction, local, cumulative);

        var criticalId = "";
        var critical = 0.0;
        var balances = new List<TerminalBalance>();
        for (var i = 0; i < nodes.Count; i++)
        {
            var record = nodes[i].Record;
            if (!record.IsTerminal && record.ElementKind != DuctElementKind.Grille)
                continue;
            if (cumulative[i] > critical)
            {
                critical = cumulative[i];
                criticalId = IdOf(record, i);
            }
        }

        for (var i = 0; i < nodes.Count; i++)
        {
            var record = nodes[i].Record;
            if (!record.IsTerminal && record.ElementKind != DuctElementKind.Grille)
                continue;
            balances.Add(new TerminalBalance
            {
                Id = IdOf(record, i),
                Name = string.IsNullOrWhiteSpace(record.DisplayName) ? DuctRecordCodec.PolishElement(record.ElementKind) : record.DisplayName,
                RequiredM3h = record.PositiveAirflow ?? 0,
                PathPa = cumulative[i],
                ImbalancePa = critical - cumulative[i]
            });
        }

        var criticalNodes = new HashSet<int>();
        for (var i = 0; i < nodes.Count; i++)
        {
            if (!string.Equals(IdOf(nodes[i].Record, i), criticalId, StringComparison.OrdinalIgnoreCase))
                continue;
            var cursor = i;
            while (cursor >= 0)
            {
                criticalNodes.Add(cursor);
                cursor = parent[cursor];
            }
        }

        var segments = new List<SegmentResult>(nodes.Count);
        for (var i = 0; i < nodes.Count; i++)
        {
            var record = nodes[i].Record;
            segments.Add(new SegmentResult
            {
                Id = IdOf(record, i),
                Name = string.IsNullOrWhiteSpace(record.DisplayName) ? DuctRecordCodec.PolishElement(record.ElementKind, record.ElbowAngleDeg) : record.DisplayName,
                FlowM3h = flow[i],
                VelocityMs = velocity[i],
                FrictionPa = friction[i],
                LocalPa = local[i],
                TotalPa = friction[i] + local[i],
                CumulativeFromSourcePa = cumulative[i],
                OnCriticalPath = criticalNodes.Contains(i)
            });
        }

        return new NetworkResult
        {
            Segments = segments,
            CriticalTerminalId = criticalId,
            CriticalPa = critical,
            Balances = balances,
            Warnings = warnings
        };
    }

    private static void Depth(List<int> sources, List<int>[] children, List<int> order)
    {
        var stack = new Stack<int>();
        foreach (var source in sources)
            stack.Push(source);
        var guard = 0;
        while (stack.Count > 0 && guard++ < 100000)
        {
            var node = stack.Pop();
            order.Add(node);
            foreach (var child in children[node])
                stack.Push(child);
        }
    }

    private static void Walk(int node, double incoming, List<int>[] children, double[] friction, double[] local, double[] cumulative)
    {
        cumulative[node] = incoming + friction[node] + local[node];
        foreach (var child in children[node])
            Walk(child, cumulative[node], children, friction, local, cumulative);
    }

    private static bool PortsMatch(IReadOnlyList<Port> left, IReadOnlyList<Port> right, double tolerance)
    {
        foreach (var a in left)
        {
            foreach (var b in right)
            {
                if (a.Position.Distance(b.Position) > tolerance)
                    continue;
                if (a.Direction.Length < 1e-6 || b.Direction.Length < 1e-6)
                    return true;
                if (a.Direction.Normalized.Dot(b.Direction.Normalized) < -0.5)
                    return true;
            }
        }

        return false;
    }

    private static (double Friction, double Local, double Velocity) Loss(DuctRecord record, double flowM3h)
    {
        var area = CrossSection(record);
        var velocity = area > 0 && flowM3h > 0 ? flowM3h / 3600.0 / area : 0;
        if (record.NominalDropPa > 0)
        {
            var ratio = record.NominalFlowM3h > 0 ? flowM3h / record.NominalFlowM3h : 1;
            return (0, record.NominalDropPa * ratio * ratio, velocity);
        }

        var diameter = HydraulicDiameter(record);
        var rough = record.ElementKind == DuctElementKind.Flexible ? Friction.FlexRoughnessM : Friction.SteelRoughnessM;
        var reynolds = Friction.Reynolds(velocity, diameter);
        var lambda = Friction.ColebrookLambda(reynolds, rough, diameter);
        var friction = Friction.FrictionLossPa(lambda, Math.Max(0, record.LengthMm) / 1000.0, diameter, velocity);
        var zeta = record.ElementKind is DuctElementKind.Damper or DuctElementKind.FireDamper
            ? Friction.DamperZeta(record.Zeta <= 0 ? 0.2 : record.Zeta, record.OpeningPercent)
            : record.Zeta;
        var local = zeta * Friction.DynamicPressure(velocity);
        return (friction, local, velocity);
    }

    private static double CrossSection(DuctRecord record)
    {
        if (record.Shape == DuctShape.Round || record.ElementKind == DuctElementKind.Flexible)
        {
            var diameter = record.DiameterMm / 1000.0;
            return diameter > 0 ? Math.PI * diameter * diameter / 4.0 : 0;
        }

        var width = record.WidthMm / 1000.0;
        var height = record.HeightMm / 1000.0;
        return width > 0 && height > 0 ? width * height : 0;
    }

    private static double HydraulicDiameter(DuctRecord record)
    {
        if (record.Shape == DuctShape.Round || record.ElementKind == DuctElementKind.Flexible)
            return record.DiameterMm / 1000.0;
        return Friction.EquivalentDiameter(record.WidthMm / 1000.0, record.HeightMm / 1000.0);
    }

    private static string IdOf(DuctRecord record, int index) =>
        string.IsNullOrWhiteSpace(record.DuctId) ? "E" + index : record.DuctId;
}
