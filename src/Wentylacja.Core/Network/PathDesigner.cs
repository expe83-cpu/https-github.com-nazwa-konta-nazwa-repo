using Wentylacja.Core.Geometry;

namespace Wentylacja.Core.Network;

public sealed class PathPiece
{
    public bool IsElbow { get; init; }

    public Vec2 Start { get; init; }

    public Vec2 End { get; init; }

    public double DirectionRad { get; init; }

    public double Length { get; init; }

    public double AngleDeg { get; init; }

    public bool TurnLeft { get; init; }
}

/// <summary>Rozbija łamaną na odcinki proste i kolana o kącie wynikającym ze zmiany kierunku.</summary>
public static class PathDesigner
{
    public static IReadOnlyList<PathPiece> Build(IReadOnlyList<Vec2> points, double elbowRadius)
    {
        if (points == null)
            throw new ArgumentNullException(nameof(points));
        var cleaned = new List<Vec2>();
        foreach (var point in points)
        {
            if (cleaned.Count == 0 || cleaned[cleaned.Count - 1].Distance(point) > 1e-4)
                cleaned.Add(point);
        }

        if (cleaned.Count < 2)
            throw new ArgumentException("Podaj co najmniej dwa punkty.");

        var count = cleaned.Count;
        var length = new double[count - 1];
        var direction = new Vec2[count - 1];
        for (var i = 0; i < count - 1; i++)
        {
            var delta = cleaned[i + 1] - cleaned[i];
            length[i] = delta.Length;
            direction[i] = delta * (1.0 / length[i]);
        }

        var tangent = new double[count];
        var sweep = new double[count];
        var radius = elbowRadius < 0 ? 0 : elbowRadius;
        for (var i = 1; i < count - 1; i++)
        {
            var deflection = Math.Atan2(direction[i - 1].Cross(direction[i]), BclCompatClamp(direction[i - 1].Dot(direction[i])));
            sweep[i] = deflection;
            var absolute = Math.Abs(deflection);
            if (radius <= 0 || absolute < 1e-3 || absolute > Math.PI - 1e-3)
                continue;
            tangent[i] = radius * Math.Tan(absolute / 2.0);
        }

        for (var pass = 0; pass < 6; pass++)
        {
            var changed = false;
            for (var segment = 0; segment < count - 1; segment++)
            {
                var needed = tangent[segment] + tangent[segment + 1];
                if (needed <= length[segment] + 1e-6 || needed <= 0)
                    continue;
                var scale = length[segment] / needed;
                tangent[segment] *= scale;
                tangent[segment + 1] *= scale;
                changed = true;
            }

            if (!changed)
                break;
        }

        var pieces = new List<PathPiece>();
        for (var segment = 0; segment < count - 1; segment++)
        {
            var dir = direction[segment];
            var from = cleaned[segment] + dir * tangent[segment];
            var to = cleaned[segment + 1] - dir * tangent[segment + 1];
            var straight = from.Distance(to);
            if (straight > 1e-4)
            {
                pieces.Add(new PathPiece
                {
                    Start = from,
                    End = to,
                    DirectionRad = dir.Angle,
                    Length = straight
                });
            }

            var vertex = segment + 1;
            if (vertex >= count - 1 || tangent[vertex] <= 1e-6)
            {
                if (vertex < count - 1 && Math.Abs(sweep[vertex]) > 1e-3 && tangent[vertex] <= 1e-6)
                {
                    pieces.Add(new PathPiece
                    {
                        IsElbow = true,
                        Start = cleaned[vertex],
                        End = cleaned[vertex],
                        DirectionRad = direction[vertex - 1].Angle,
                        Length = 0,
                        AngleDeg = Math.Abs(sweep[vertex]) * 180.0 / Math.PI,
                        TurnLeft = sweep[vertex] > 0
                    });
                }

                continue;
            }

            var sign = Math.Sign(sweep[vertex]);
            var arcRadius = tangent[vertex] / Math.Tan(Math.Abs(sweep[vertex]) / 2.0);
            var start = cleaned[vertex] - direction[vertex - 1] * tangent[vertex];
            pieces.Add(new PathPiece
            {
                IsElbow = true,
                Start = start,
                End = cleaned[vertex] + direction[vertex] * tangent[vertex],
                DirectionRad = direction[vertex - 1].Angle,
                Length = arcRadius * Math.Abs(sweep[vertex]),
                AngleDeg = Math.Abs(sweep[vertex]) * 180.0 / Math.PI,
                TurnLeft = sign > 0
            });
        }

        return pieces;
    }

    private static double BclCompatClamp(double dot)
    {
        if (dot < -1)
            return -1;
        if (dot > 1)
            return 1;
        return dot;
    }
}
