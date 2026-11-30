namespace Wentylacja.Core.Geometry;

/// <summary>
/// Buduje obrys kanału z punktów osi. Promień 0 daje ostre narożniki (przecięcie linii odsuniętych).
/// Promień dodatni wstawia łuk osi, o ile gardziel kolana ma dodatni promień.
/// </summary>
public static class DuctRunBuilder
{
    private const double PointTolerance = 1e-4;

    public static DuctOutline Build(IReadOnlyList<Vec2> points, double halfWidth, double elbowRadius)
    {
        if (halfWidth <= 0 || double.IsNaN(halfWidth) || double.IsInfinity(halfWidth))
            throw new ArgumentOutOfRangeException(nameof(halfWidth), "Połowa szerokości w rzucie musi być większa od zera.");
        if (double.IsNaN(elbowRadius) || double.IsInfinity(elbowRadius) || elbowRadius < 0)
            throw new ArgumentOutOfRangeException(nameof(elbowRadius), "Promień kolana nie może być ujemny.");
        if (points == null)
            throw new ArgumentNullException(nameof(points));

        var cleaned = Clean(points);
        if (cleaned.Count < 2)
            throw new ArgumentException("Podaj co najmniej dwa różne punkty.");

        var count = cleaned.Count;
        var segmentLength = new double[count - 1];
        var segmentDirection = new Vec2[count - 1];
        for (var i = 0; i < count - 1; i++)
        {
            var delta = cleaned[i + 1] - cleaned[i];
            segmentLength[i] = delta.Length;
            segmentDirection[i] = delta * (1.0 / segmentLength[i]);
        }

        var tangent = new double[count];
        var sweep = new double[count];
        var radius = new double[count];
        var warnings = new List<string>();

        for (var i = 1; i < count - 1; i++)
        {
            var incoming = segmentDirection[i - 1];
            var outgoing = segmentDirection[i];
            var deflection = Math.Atan2(incoming.Cross(outgoing), ClampDot(incoming.Dot(outgoing)));
            sweep[i] = deflection;
            var absolute = Math.Abs(deflection);
            if (elbowRadius <= 0 || absolute < 1e-4)
                continue;
            if (absolute > Math.PI - 1e-3)
            {
                warnings.Add($"Narożnik {i}: zbyt ostry zwrot, zastosowano ostre połączenie.");
                continue;
            }

            tangent[i] = elbowRadius * Math.Tan(absolute / 2.0);
            radius[i] = elbowRadius;
        }

        var warnedSegment = new bool[count - 1];
        for (var pass = 0; pass < 8; pass++)
        {
            var changed = false;
            for (var segment = 0; segment < count - 1; segment++)
            {
                var needed = tangent[segment] + tangent[segment + 1];
                var available = segmentLength[segment];
                if (needed <= available + 1e-6 || needed <= 0)
                    continue;

                var scale = available / needed;
                if (tangent[segment] > 0)
                    tangent[segment] *= scale;
                if (tangent[segment + 1] > 0)
                    tangent[segment + 1] *= scale;
                changed = true;
                if (!warnedSegment[segment])
                {
                    warnings.Add($"Odcinek {segment + 1}: skrócono promień kolana, aby zmieścił się na odcinku.");
                    warnedSegment[segment] = true;
                }
            }

            if (!changed)
                break;
        }

        for (var i = 1; i < count - 1; i++)
        {
            if (tangent[i] <= 1e-8)
            {
                radius[i] = 0;
                tangent[i] = 0;
                continue;
            }

            var absolute = Math.Abs(sweep[i]);
            var denominator = Math.Tan(absolute / 2.0);
            var fitted = denominator > 1e-10 ? tangent[i] / denominator : 0;
            if (fitted <= halfWidth + 1e-6)
            {
                tangent[i] = 0;
                radius[i] = 0;
                warnings.Add($"Narożnik {i}: promień jest zbyt mały dla szerokości {halfWidth * 2:0.###} — ostre połączenie.");
            }
            else
            {
                radius[i] = fitted;
            }
        }

        var centerline = new List<Curve2>();
        for (var segment = 0; segment < count - 1; segment++)
        {
            var direction = segmentDirection[segment];
            var from = cleaned[segment] + direction * tangent[segment];
            var to = cleaned[segment + 1] - direction * tangent[segment + 1];
            if (from.Distance(to) > 1e-6)
                centerline.Add(new Line2(from, to));

            var vertex = segment + 1;
            if (vertex >= count - 1 || tangent[vertex] <= 1e-8)
                continue;

            var sign = Math.Sign(sweep[vertex]);
            if (sign == 0)
                continue;

            var incoming = segmentDirection[vertex - 1];
            var tangentPoint = cleaned[vertex] - incoming * tangent[vertex];
            var arcRadius = radius[vertex];
            var arcCenter = tangentPoint + incoming.LeftNormal * (arcRadius * sign);
            var startAngle = Math.Atan2(tangentPoint.Y - arcCenter.Y, tangentPoint.X - arcCenter.X);
            centerline.Add(new Arc2(arcCenter, arcRadius, startAngle, sweep[vertex]));
        }

        if (centerline.Count == 0)
            throw new ArgumentException("Ścieżka kanału ma zerową długość.");

        var left = JoinWalls(OffsetPath(centerline, halfWidth, +1), halfWidth, warnings);
        var right = JoinWalls(OffsetPath(centerline, halfWidth, -1), halfWidth, warnings);
        Line2? startCap = null;
        Line2? endCap = null;
        if (left.Count > 0 && right.Count > 0)
        {
            startCap = new Line2(right[0].Start, left[0].Start);
            endCap = new Line2(left[^1].End, right[^1].End);
        }

        return new DuctOutline(centerline, left, right, startCap, endCap, warnings);
    }

    private static List<Vec2> Clean(IReadOnlyList<Vec2> points)
    {
        var result = new List<Vec2>(points.Count);
        foreach (var point in points)
        {
            if (double.IsNaN(point.X) || double.IsNaN(point.Y) || double.IsInfinity(point.X) || double.IsInfinity(point.Y))
                throw new ArgumentException("Współrzędne punktu są nieprawidłowe.");
            if (result.Count == 0 || result[^1].Distance(point) > PointTolerance)
                result.Add(point);
        }

        return result;
    }

    private static double ClampDot(double dot) => BclCompat.Clamp(dot, -1.0, 1.0);

    private static List<Curve2> OffsetPath(IReadOnlyList<Curve2> centerline, double halfWidth, int side)
    {
        var offset = new List<Curve2>(centerline.Count);
        foreach (var curve in centerline)
        {
            switch (curve)
            {
                case Line2 line:
                {
                    var normal = (line.B - line.A).LeftNormal * (halfWidth * side);
                    offset.Add(new Line2(line.A + normal, line.B + normal));
                    break;
                }
                case Arc2 arc:
                {
                    var turn = Math.Sign(arc.Sweep);
                    var wallRadius = arc.Radius - turn * side * halfWidth;
                    if (wallRadius <= 1e-4)
                    {
                        offset.Add(arc);
                        break;
                    }

                    offset.Add(new Arc2(arc.Center, wallRadius, arc.StartAngle, arc.Sweep));
                    break;
                }
            }
        }

        return offset;
    }

    private static List<Curve2> JoinWalls(List<Curve2> pieces, double halfWidth, List<string> warnings)
    {
        var joined = new List<Curve2>(pieces.Count + 2);
        foreach (var piece in pieces)
        {
            if (joined.Count == 0 || joined[^1] is not Line2 previous || piece is not Line2 next)
            {
                joined.Add(piece);
                continue;
            }

            if (previous.B.Distance(next.A) <= 1e-4)
            {
                joined.Add(next);
                continue;
            }

            var directionA = previous.B - previous.A;
            var directionB = next.B - next.A;
            if (directionA.TryNormalize(out var dirA)
                && directionB.TryNormalize(out var dirB)
                && Vec2.TryLineIntersection(previous.A, dirA, next.A, dirB, out var hit)
                && hit.Distance(previous.B) <= halfWidth * 30
                && hit.Distance(next.A) <= halfWidth * 30)
            {
                joined[^1] = previous with { B = hit };
                joined.Add(next with { A = hit });
                continue;
            }

            warnings.Add("Narożnik ścianki połączono ścięciem — kąt jest zbyt ostry dla czystego przecięcia.");
            if (previous.B.Distance(next.A) > 1e-4)
                joined.Add(new Line2(previous.B, next.A));
            joined.Add(next);
        }

        return joined;
    }
}
