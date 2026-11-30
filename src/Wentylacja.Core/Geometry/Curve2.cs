namespace Wentylacja.Core.Geometry;

public abstract record Curve2
{
    public abstract double Length { get; }

    public abstract Vec2 Start { get; }

    public abstract Vec2 End { get; }
}

public sealed record Line2(Vec2 A, Vec2 B) : Curve2
{
    public override double Length => A.Distance(B);

    public override Vec2 Start => A;

    public override Vec2 End => B;
}

/// <summary>
/// Łuk o kącie początkowym <see cref="StartAngle"/> i skierowanym kącie rozwarcia <see cref="Sweep"/>
/// (dodatni = przeciwnie do ruchu wskazówek).
/// </summary>
public sealed record Arc2(Vec2 Center, double Radius, double StartAngle, double Sweep) : Curve2
{
    public override double Length => Math.Abs(Radius * Sweep);

    public override Vec2 Start => PointAt(StartAngle);

    public override Vec2 End => PointAt(StartAngle + Sweep);

    public Vec2 PointAt(double angle) => Center + Vec2.FromAngle(angle) * Radius;

    public double Bulge => Math.Tan(Sweep / 4.0);
}

/// <summary>
/// AutoCAD rysuje łuk zawsze przeciwnie do ruchu wskazówek, od kąta początkowego do końcowego.
/// </summary>
public static class AcadArcAngles
{
    public static (double Start, double End) CounterClockwise(double startAngle, double sweep)
    {
        var start = startAngle;
        var end = startAngle + sweep;
        if (sweep < 0)
            (start, end) = (end, start);
        return (Normalize(start), Normalize(end));
    }

    public static double Normalize(double angle)
    {
        var full = Math.PI * 2;
        var value = angle % full;
        if (value < 0)
            value += full;
        return value;
    }
}
