using System.Globalization;
using System.Text;
using Wentylacja.Core.Geometry;

namespace Wentylacja.Core.Network;

public sealed class Port
{
    public string Role { get; init; } = "OUT";

    public Vec2 Position { get; init; }

    public Vec2 Direction { get; init; }
}

public static class ConnectorCodec
{
    public static string Format(IReadOnlyList<Port> ports)
    {
        var builder = new StringBuilder();
        foreach (var port in ports)
        {
            if (builder.Length > 0)
                builder.Append(';');
            builder.Append(port.Role)
                .Append(':').Append(Num(port.Position.X))
                .Append(':').Append(Num(port.Position.Y))
                .Append(':').Append(Num(port.Direction.X))
                .Append(':').Append(Num(port.Direction.Y));
        }

        var text = builder.ToString();
        return text.Length <= 220 ? text : text.Substring(0, 220);
    }

    public static IReadOnlyList<Port> Parse(string? text)
    {
        var result = new List<Port>();
        if (string.IsNullOrWhiteSpace(text))
            return result;
        foreach (var part in text!.Split(';'))
        {
            var bits = part.Split(':');
            if (bits.Length < 5)
                continue;
            if (!double.TryParse(bits[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var x)
                || !double.TryParse(bits[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var y)
                || !double.TryParse(bits[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var dx)
                || !double.TryParse(bits[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var dy))
                continue;
            result.Add(new Port
            {
                Role = bits[0],
                Position = new Vec2(x, y),
                Direction = new Vec2(dx, dy)
            });
        }

        return result;
    }

    public static Vec2 TransformPoint(Vec2 local, Vec2 origin, double rotation)
    {
        var cos = Math.Cos(rotation);
        var sin = Math.Sin(rotation);
        return new Vec2(origin.X + local.X * cos - local.Y * sin, origin.Y + local.X * sin + local.Y * cos);
    }

    public static Vec2 TransformVector(Vec2 local, double rotation)
    {
        var cos = Math.Cos(rotation);
        var sin = Math.Sin(rotation);
        return new Vec2(local.X * cos - local.Y * sin, local.X * sin + local.Y * cos);
    }

    public static IReadOnlyList<Port> ToWorld(IReadOnlyList<Port> local, Vec2 origin, double rotation)
    {
        var world = new List<Port>(local.Count);
        foreach (var port in local)
        {
            world.Add(new Port
            {
                Role = port.Role,
                Position = TransformPoint(port.Position, origin, rotation),
                Direction = TransformVector(port.Direction, rotation)
            });
        }

        return world;
    }

    private static string Num(double value) => Math.Round(value, 1).ToString("0.#", CultureInfo.InvariantCulture);
}
