namespace Wentylacja.Core.Geometry;

/// <summary>Punkt lub wektor na płaszczyźnie rysunku (jednostki rysunku).</summary>
public readonly record struct Vec2(double X, double Y)
{
    public static Vec2 Zero => new(0, 0);

    public double Length => Math.Sqrt(X * X + Y * Y);

    public double Angle => Math.Atan2(Y, X);

    public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);

    public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);

    public static Vec2 operator *(Vec2 a, double scale) => new(a.X * scale, a.Y * scale);

    public static Vec2 operator *(double scale, Vec2 a) => a * scale;

    public double Dot(Vec2 other) => X * other.X + Y * other.Y;

    public double Cross(Vec2 other) => X * other.Y - Y * other.X;

    public double Distance(Vec2 other) => (this - other).Length;

    public Vec2 Normalized
    {
        get
        {
            var length = Length;
            if (length < 1e-12)
                throw new InvalidOperationException("Nie można znormalizować wektora o długości zero.");
            return this * (1.0 / length);
        }
    }

    public bool TryNormalize(out Vec2 normalized)
    {
        var length = Length;
        if (length < 1e-12)
        {
            normalized = default;
            return false;
        }

        normalized = this * (1.0 / length);
        return true;
    }

    /// <summary>Jednostkowa normalna skierowana w lewo względem tego wektora.</summary>
    public Vec2 LeftNormal
    {
        get
        {
            var length = Length;
            if (length < 1e-12)
                throw new InvalidOperationException("Nie można wyznaczyć normalnej wektora o długości zero.");
            return new Vec2(-Y / length, X / length);
        }
    }

    public static Vec2 FromAngle(double radians) => new(Math.Cos(radians), Math.Sin(radians));

    public static bool TryLineIntersection(Vec2 originA, Vec2 directionA, Vec2 originB, Vec2 directionB, out Vec2 hit)
    {
        var denominator = directionA.Cross(directionB);
        if (Math.Abs(denominator) < 1e-12)
        {
            hit = default;
            return false;
        }

        var t = (originB - originA).Cross(directionB) / denominator;
        hit = originA + directionA * t;
        return true;
    }

    public static double DistanceToInfiniteLine(Vec2 point, Vec2 origin, Vec2 direction)
    {
        var dir = direction.Normalized;
        return Math.Abs((point - origin).Cross(dir));
    }
}
