namespace Wentylacja.Core.Geometry;

public readonly record struct LabelAnchor(Vec2 Position, double Rotation);

public static class LabelPlacement
{
    public static LabelAnchor Place(IReadOnlyList<Curve2> centerline, double halfWidth, double gap)
    {
        if (centerline.Count == 0)
            return new LabelAnchor(Vec2.Zero, 0);

        Curve2 best = centerline[0];
        foreach (var curve in centerline)
        {
            if (curve is Line2 && (best is not Line2 || curve.Length > best.Length))
                best = curve;
        }

        if (best is Line2 line && line.Length > 1e-9)
        {
            var direction = (line.B - line.A).Normalized;
            var midpoint = line.A + (line.B - line.A) * 0.5;
            var position = midpoint + direction.LeftNormal * (halfWidth + gap);
            return new LabelAnchor(position, ReadableRotation(direction.Angle));
        }

        if (best is Arc2 arc && arc.Radius > 0)
        {
            var midAngle = arc.StartAngle + arc.Sweep * 0.5;
            var radial = Vec2.FromAngle(midAngle);
            var onArc = arc.Center + radial * arc.Radius;
            var position = onArc + radial * (halfWidth + gap);
            var tangent = arc.Sweep >= 0
                ? new Vec2(-radial.Y, radial.X)
                : new Vec2(radial.Y, -radial.X);
            return new LabelAnchor(position, ReadableRotation(tangent.Angle));
        }

        return new LabelAnchor(best.Start, 0);
    }

    /// <summary>Obrót tekstu w zakresie czytelnym: od -90° do 90°.</summary>
    public static double ReadableRotation(double angle)
    {
        var normalized = NormalizeSigned(angle);
        if (normalized > Math.PI / 2 || normalized < -Math.PI / 2)
            normalized = NormalizeSigned(normalized + Math.PI);
        return normalized;
    }

    private static double NormalizeSigned(double angle)
    {
        var value = angle % (Math.PI * 2);
        if (value <= -Math.PI)
            value += Math.PI * 2;
        if (value > Math.PI)
            value -= Math.PI * 2;
        return value;
    }
}
