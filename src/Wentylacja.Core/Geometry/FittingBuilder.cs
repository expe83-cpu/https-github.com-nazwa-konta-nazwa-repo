namespace Wentylacja.Core.Geometry;

public static class FittingBuilder
{
    public static DuctOutline Elbow(Vec2 start, Vec2 direction, double sweepRadians, double halfWidth, double radius)
    {
        if (halfWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(halfWidth), "Połowa szerokości w rzucie musi być większa od zera.");
        if (radius <= halfWidth)
            throw new ArgumentException("Promień kolana musi być większy niż połowa szerokości w rzucie.");

        var absolute = Math.Abs(sweepRadians);
        if (absolute < DegreesToRadians(1) || absolute > Math.PI - 1e-3)
            throw new ArgumentException("Kąt kolana musi być pomiędzy 1° a 179°.");
        if (!direction.TryNormalize(out var dir))
            throw new ArgumentException("Kierunek kolana ma zerową długość.");

        var sign = Math.Sign(sweepRadians);
        var center = start + dir.LeftNormal * (radius * sign);
        var startAngle = Math.Atan2(start.Y - center.Y, start.X - center.X);
        var axis = new Arc2(center, radius, startAngle, sweepRadians);
        var left = new Arc2(center, radius - sign * halfWidth, startAngle, sweepRadians);
        var right = new Arc2(center, radius + sign * halfWidth, startAngle, sweepRadians);
        return new DuctOutline(
            new Curve2[] { axis },
            new Curve2[] { left },
            new Curve2[] { right },
            new Line2(right.Start, left.Start),
            new Line2(left.End, right.End));
    }

    public static DuctOutline Reducer(Vec2 start, Vec2 end, double halfWidthStart, double halfWidthEnd)
    {
        if (halfWidthStart <= 0 || halfWidthEnd <= 0)
            throw new ArgumentOutOfRangeException(nameof(halfWidthStart), "Szerokości redukcji muszą być większe od zera.");

        var delta = end - start;
        if (!delta.TryNormalize(out var direction))
            throw new ArgumentException("Redukcja ma zerową długość.");

        var normal = direction.LeftNormal;
        var leftStart = start + normal * halfWidthStart;
        var leftEnd = end + normal * halfWidthEnd;
        var rightStart = start - normal * halfWidthStart;
        var rightEnd = end - normal * halfWidthEnd;
        var warnings = new List<string>();
        if (Math.Abs(halfWidthStart - halfWidthEnd) <= 1e-6)
            warnings.Add("Jednakowe szerokości — rysuję odcinek prosty.");

        return new DuctOutline(
            new Curve2[] { new Line2(start, end) },
            new Curve2[] { new Line2(leftStart, leftEnd) },
            new Curve2[] { new Line2(rightStart, rightEnd) },
            new Line2(rightStart, leftStart),
            new Line2(leftEnd, rightEnd),
            warnings);
    }

    public static DuctOutline Cap(Vec2 point, Vec2 direction, double halfWidth, double thickness)
    {
        if (halfWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(halfWidth), "Połowa szerokości zaślepki musi być większa od zera.");
        if (!direction.TryNormalize(out var dir))
            throw new ArgumentException("Kierunek zaślepki ma zerową długość.");
        if (thickness <= 0)
            thickness = Math.Max(halfWidth * 0.12, 1e-3);

        var normal = dir.LeftNormal;
        var outerLeft = point + normal * halfWidth;
        var outerRight = point - normal * halfWidth;
        var innerLeft = outerLeft - dir * thickness;
        var innerRight = outerRight - dir * thickness;
        var rectangle = new Curve2[]
        {
            new Line2(outerLeft, outerRight),
            new Line2(outerRight, innerRight),
            new Line2(innerRight, innerLeft),
            new Line2(innerLeft, outerLeft)
        };
        return new DuctOutline(Array.Empty<Curve2>(), rectangle, Array.Empty<Curve2>(), null, null);
    }

    public static TeeOutline Tee(
        Vec2 mainStart,
        Vec2 mainEnd,
        Vec2 branchEnd,
        double mainHalfWidth,
        double branchHalfWidth)
    {
        if (mainHalfWidth <= 0 || branchHalfWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(mainHalfWidth), "Szerokości trójnika muszą być większe od zera.");

        var axis = mainEnd - mainStart;
        var mainLength = axis.Length;
        if (mainLength < 1e-6)
            throw new ArgumentException("Przewód główny trójnika ma zerową długość.");

        var direction = axis * (1.0 / mainLength);
        var left = direction.LeftNormal;
        var warnings = new List<string>();
        var margin = branchHalfWidth;
        if (mainLength <= branchHalfWidth * 2 + 1e-6)
        {
            warnings.Add("Przewód główny jest krótszy niż szerokość odgałęzienia.");
            margin = Math.Max(0, mainLength * 0.5 - 1e-3);
        }

        var rawT = (branchEnd - mainStart).Dot(direction);
        var station = BclCompat.Clamp(rawT, margin, Math.Max(margin, mainLength - margin));
        var foot = mainStart + direction * station;
        var sideCross = direction.Cross(branchEnd - foot);
        var side = sideCross >= 0 ? 1.0 : -1.0;
        if (Math.Abs(sideCross) < 1e-8)
            warnings.Add("Punkt odgałęzienia leży na osi — przyjęto stronę lewą.");

        var branchDirection = left * side;
        var reach = (branchEnd - foot).Dot(branchDirection);
        var minimumReach = mainHalfWidth + Math.Max(branchHalfWidth * 2, mainHalfWidth);
        if (reach < mainHalfWidth + branchHalfWidth)
        {
            reach = minimumReach;
            warnings.Add("Wydłużono odgałęzienie, aby symbol był czytelny.");
        }

        var tip = foot + branchDirection * reach;
        var exposed = reach - mainHalfWidth;
        var branchNormal = branchDirection.LeftNormal;
        var openCenter = foot + branchDirection * mainHalfWidth;
        var openPositive = openCenter + branchNormal * branchHalfWidth;
        var openNegative = openCenter - branchNormal * branchHalfWidth;
        var tipPositive = tip + branchNormal * branchHalfWidth;
        var tipNegative = tip - branchNormal * branchHalfWidth;

        var branchSign = side;
        var otherSign = -side;
        var wallStart = mainStart + left * (mainHalfWidth * branchSign);
        var wallEnd = mainEnd + left * (mainHalfWidth * branchSign);
        var otherStart = mainStart + left * (mainHalfWidth * otherSign);
        var otherEnd = mainEnd + left * (mainHalfWidth * otherSign);

        var positiveStation = (openPositive - mainStart).Dot(direction);
        var negativeStation = (openNegative - mainStart).Dot(direction);
        var nearOpen = positiveStation <= negativeStation ? openPositive : openNegative;
        var farOpen = positiveStation <= negativeStation ? openNegative : openPositive;
        var nearTip = positiveStation <= negativeStation ? tipPositive : tipNegative;
        var farTip = positiveStation <= negativeStation ? tipNegative : tipPositive;

        var mainWalls = new List<Curve2>
        {
            new Line2(otherStart, otherEnd),
            new Line2(wallStart, nearOpen),
            new Line2(farOpen, wallEnd)
        };
        var branchWalls = new List<Curve2>
        {
            new Line2(nearOpen, nearTip),
            new Line2(farOpen, farTip)
        };
        var caps = new List<Curve2>
        {
            new Line2(otherStart, wallStart),
            new Line2(wallEnd, otherEnd),
            new Line2(nearTip, farTip)
        };

        return new TeeOutline(
            mainWalls,
            branchWalls,
            caps,
            new Line2(mainStart, mainEnd),
            new Line2(openCenter, tip),
            mainLength,
            exposed,
            warnings);
    }

    public static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
}
