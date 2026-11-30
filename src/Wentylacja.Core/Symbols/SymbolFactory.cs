using Wentylacja.Core.Geometry;
using Wentylacja.Core.Model;
using Wentylacja.Core.Network;

namespace Wentylacja.Core.Symbols;

public sealed class SymbolGeometry
{
    public IReadOnlyList<Curve2> Curves { get; init; } = Array.Empty<Curve2>();

    public IReadOnlyList<Port> Connectors { get; init; } = Array.Empty<Port>();

    public Vec2 LabelPoint { get; init; }
}

public static class SymbolFactory
{
    public static SymbolGeometry Build(DuctRecord record)
    {
        var view = (record.ViewCode ?? "PLAN").ToUpperInvariant();
        var length = record.LengthMm > 1 ? record.LengthMm : DefaultLength(record);
        var half = Half(record, view);
        var angle = record.ElbowAngleDeg == 0 ? 90 : record.ElbowAngleDeg;
        return record.ElementKind switch
        {
            DuctElementKind.Elbow => Elbow(half, Math.Max(record.WidthMm, record.DiameterMm), Math.Abs(angle) < 1 ? 90 : Math.Abs(angle), view),
            DuctElementKind.Tee => Tee(half, record.Shape == DuctShape.Round ? record.Diameter2Mm / 2.0 : record.Width2Mm / 2.0, view),
            DuctElementKind.Reducer or DuctElementKind.Transition => Reducer(half, EndHalf(record, view), length),
            DuctElementKind.Cap => Cap(half),
            DuctElementKind.Plenum => Box(record.WidthMm, record.HeightMm, true),
            DuctElementKind.Flexible => Flex(length, half),
            DuctElementKind.Grille => Grille(record.WidthMm, record.HeightMm),
            DuctElementKind.Damper or DuctElementKind.FireDamper => Damper(half, record.ElementKind == DuctElementKind.FireDamper),
            DuctElementKind.Silencer => Silencer(half),
            DuctElementKind.Fan => Fan(half),
            DuctElementKind.Filter or DuctElementKind.Coil => Appliance(record.WidthMm, record.HeightMm, record.ElementKind == DuctElementKind.Coil),
            DuctElementKind.FlexConnector => Bellows(half),
            DuctElementKind.Custom => new SymbolGeometry(),
            _ => view == "SECTION" ? Section(record) : Duct(length, half)
        };
    }

    public static IReadOnlyList<Line2> Tessellate(IReadOnlyList<Curve2> curves, int steps = 8)
    {
        var lines = new List<Line2>();
        foreach (var curve in curves)
        {
            if (curve is Line2 line)
            {
                lines.Add(line);
                continue;
            }

            if (curve is Arc2 arc && steps > 1)
            {
                var previous = arc.Start;
                for (var i = 1; i <= steps; i++)
                {
                    var point = arc.PointAt(arc.StartAngle + arc.Sweep * i / steps);
                    lines.Add(new Line2(previous, point));
                    previous = point;
                }
            }
        }

        return lines;
    }

    private static SymbolGeometry Duct(double length, double half)
    {
        var curves = new List<Curve2>
        {
            new Line2(new Vec2(0, half), new Vec2(length, half)),
            new Line2(new Vec2(0, -half), new Vec2(length, -half))
        };
        return new SymbolGeometry
        {
            Curves = curves,
            Connectors = new[] { In(new Vec2(0, 0)), Out(new Vec2(length, 0)) },
            LabelPoint = new Vec2(length / 2.0, half + 40)
        };
    }

    private static SymbolGeometry Elbow(double half, double size, double angleDeg, string view)
    {
        if (view == "SECTION")
            return SectionRaw(half * 2, half * 2, round: half > 0);
        var radius = Math.Max(size, half * 2);
        var sweep = angleDeg * Math.PI / 180.0;
        var center = new Vec2(0, radius);
        var startAngle = -Math.PI / 2.0;
        var curves = new List<Curve2>
        {
            new Arc2(center, radius, startAngle, sweep),
            new Arc2(center, Math.Max(1, radius - half), startAngle, sweep),
            new Arc2(center, radius + half, startAngle, sweep)
        };
        var end = new Arc2(center, radius, startAngle, sweep).End;
        var endDir = Vec2.FromAngle(startAngle + sweep + Math.PI / 2.0);
        return new SymbolGeometry
        {
            Curves = curves,
            Connectors = new[]
            {
                In(new Vec2(0, 0)),
                new Port { Role = "OUT", Position = end, Direction = endDir }
            },
            LabelPoint = center + new Vec2(radius * 0.3, 0)
        };
    }

    private static SymbolGeometry Tee(double mainHalf, double branchHalf, string view)
    {
        if (view == "SECTION")
            return SectionRaw(mainHalf * 2, mainHalf * 2, false);
        var branch = branchHalf > 1 ? branchHalf : mainHalf * 0.6;
        var length = Math.Max(600, mainHalf * 6);
        var mid = length / 2.0;
        var curves = new List<Curve2>
        {
            new Line2(new Vec2(0, -mainHalf), new Vec2(length, -mainHalf)),
            new Line2(new Vec2(0, mainHalf), new Vec2(mid - branch, mainHalf)),
            new Line2(new Vec2(mid + branch, mainHalf), new Vec2(length, mainHalf)),
            new Line2(new Vec2(mid - branch, mainHalf), new Vec2(mid - branch, mainHalf + length * 0.45)),
            new Line2(new Vec2(mid + branch, mainHalf), new Vec2(mid + branch, mainHalf + length * 0.45))
        };
        return new SymbolGeometry
        {
            Curves = curves,
            Connectors = new[]
            {
                In(new Vec2(0, 0)),
                Out(new Vec2(length, 0)),
                new Port { Role = "BRANCH", Position = new Vec2(mid, mainHalf + length * 0.45), Direction = new Vec2(0, 1) }
            },
            LabelPoint = new Vec2(mid, -mainHalf - 60)
        };
    }

    private static SymbolGeometry Reducer(double halfStart, double halfEnd, double length)
    {
        var end = halfEnd > 1 ? halfEnd : halfStart * 0.6;
        return new SymbolGeometry
        {
            Curves = new List<Curve2>
            {
                new Line2(new Vec2(0, halfStart), new Vec2(length, end)),
                new Line2(new Vec2(0, -halfStart), new Vec2(length, -end)),
                new Line2(new Vec2(0, -halfStart), new Vec2(0, halfStart)),
                new Line2(new Vec2(length, -end), new Vec2(length, end))
            },
            Connectors = new[] { In(new Vec2(0, 0)), Out(new Vec2(length, 0)) },
            LabelPoint = new Vec2(length / 2.0, Math.Max(halfStart, end) + 40)
        };
    }

    private static SymbolGeometry Cap(double half)
    {
        var thickness = Math.Max(20, half * 0.15);
        return new SymbolGeometry
        {
            Curves = new List<Curve2>
            {
                new Line2(new Vec2(0, half), new Vec2(0, -half)),
                new Line2(new Vec2(thickness, half), new Vec2(thickness, -half)),
                new Line2(new Vec2(0, half), new Vec2(thickness, half)),
                new Line2(new Vec2(0, -half), new Vec2(thickness, -half))
            },
            Connectors = new[] { In(new Vec2(0, 0)) },
            LabelPoint = new Vec2(0, half + 40)
        };
    }

    private static SymbolGeometry Box(double width, double height, bool plenum)
    {
        var w = width > 1 ? width : 600;
        var h = height > 1 ? height : 400;
        return new SymbolGeometry
        {
            Curves = Rectangle(0, -h / 2, w, h / 2),
            Connectors = new[] { In(new Vec2(0, 0)), Out(new Vec2(w, 0)) },
            LabelPoint = new Vec2(w / 2, h / 2 + 40)
        };
    }

    private static SymbolGeometry Flex(double length, double half)
    {
        var curves = new List<Curve2>();
        var steps = 8;
        var previousTop = new Vec2(0, half);
        var previousBottom = new Vec2(0, -half);
        for (var i = 1; i <= steps; i++)
        {
            var x = length * i / steps;
            var wave = (i % 2 == 0 ? 0.35 : -0.35) * half;
            var top = new Vec2(x, half + wave);
            var bottom = new Vec2(x, -half + wave);
            curves.Add(new Line2(previousTop, top));
            curves.Add(new Line2(previousBottom, bottom));
            previousTop = top;
            previousBottom = bottom;
        }

        return new SymbolGeometry
        {
            Curves = curves,
            Connectors = new[] { In(new Vec2(0, 0)), Out(new Vec2(length, 0)) },
            LabelPoint = new Vec2(length / 2.0, half + 50)
        };
    }

    private static SymbolGeometry Grille(double width, double height)
    {
        var w = width > 1 ? width : 400;
        var h = height > 1 ? height : 150;
        var curves = Rectangle(-w / 2, -h / 2, w / 2, h / 2);
        curves.Add(new Line2(new Vec2(-w / 2, -h / 2), new Vec2(w / 2, h / 2)));
        curves.Add(new Line2(new Vec2(-w / 2, h / 2), new Vec2(w / 2, -h / 2)));
        return new SymbolGeometry
        {
            Curves = curves,
            Connectors = new[] { new Port { Role = "IN", Position = new Vec2(-w / 2, 0), Direction = new Vec2(-1, 0) } },
            LabelPoint = new Vec2(0, h / 2 + 40)
        };
    }

    private static SymbolGeometry Damper(double half, bool fire)
    {
        var length = Math.Max(80, half);
        var curves = new List<Curve2>
        {
            new Line2(new Vec2(0, half), new Vec2(length, half)),
            new Line2(new Vec2(0, -half), new Vec2(length, -half)),
            new Line2(new Vec2(0, -half), new Vec2(length, half))
        };
        if (fire)
            curves.Add(new Line2(new Vec2(length * 0.5, -half), new Vec2(length * 0.5, half)));
        return new SymbolGeometry
        {
            Curves = curves,
            Connectors = new[] { In(new Vec2(0, 0)), Out(new Vec2(length, 0)) },
            LabelPoint = new Vec2(length / 2.0, half + 40)
        };
    }

    private static SymbolGeometry Silencer(double half)
    {
        var length = Math.Max(600, half * 6);
        var curves = Rectangle(0, -half, length, half);
        curves.Add(new Line2(new Vec2(length * 0.3, -half), new Vec2(length * 0.3, half)));
        curves.Add(new Line2(new Vec2(length * 0.6, -half), new Vec2(length * 0.6, half)));
        return new SymbolGeometry
        {
            Curves = curves,
            Connectors = new[] { In(new Vec2(0, 0)), Out(new Vec2(length, 0)) },
            LabelPoint = new Vec2(length / 2.0, half + 40)
        };
    }

    private static SymbolGeometry Fan(double half)
    {
        var radius = half > 1 ? half : 150;
        var curves = new List<Curve2>();
        var center = new Vec2(radius, 0);
        const int steps = 12;
        var previous = center + new Vec2(radius, 0);
        for (var i = 1; i <= steps; i++)
        {
            var angle = Math.PI * 2 * i / steps;
            var point = center + Vec2.FromAngle(angle) * radius;
            curves.Add(new Line2(previous, point));
            previous = point;
        }

        curves.Add(new Line2(new Vec2(radius * 0.4, -radius * 0.45), new Vec2(radius * 1.5, 0)));
        curves.Add(new Line2(new Vec2(radius * 0.4, radius * 0.45), new Vec2(radius * 1.5, 0)));
        return new SymbolGeometry
        {
            Curves = curves,
            Connectors = new[] { Out(new Vec2(radius * 2, 0)) },
            LabelPoint = new Vec2(radius, radius + 40)
        };
    }

    private static SymbolGeometry Appliance(double width, double height, bool coil)
    {
        var w = width > 1 ? width : 600;
        var h = height > 1 ? height : 300;
        var curves = Rectangle(0, -h / 2, w, h / 2);
        if (coil)
        {
            var previous = new Vec2(w * 0.15, 0);
            for (var i = 1; i <= 6; i++)
            {
                var point = new Vec2(w * (0.15 + 0.7 * i / 6.0), (i % 2 == 0 ? -1 : 1) * h * 0.25);
                curves.Add(new Line2(previous, point));
                previous = point;
            }
        }
        else
        {
            curves.Add(new Line2(new Vec2(w * 0.3, -h / 2), new Vec2(w * 0.3, h / 2)));
            curves.Add(new Line2(new Vec2(w * 0.6, -h / 2), new Vec2(w * 0.6, h / 2)));
        }

        return new SymbolGeometry
        {
            Curves = curves,
            Connectors = new[] { In(new Vec2(0, 0)), Out(new Vec2(w, 0)) },
            LabelPoint = new Vec2(w / 2, h / 2 + 40)
        };
    }

    private static SymbolGeometry Bellows(double half)
    {
        var length = Math.Max(120, half);
        var curves = new List<Curve2>();
        for (var i = 0; i < 4; i++)
        {
            var x = length * i / 3.0;
            var extra = i % 2 == 0 ? 0 : half * 0.35;
            curves.Add(new Line2(new Vec2(x, -(half + extra)), new Vec2(x, half + extra)));
        }

        return new SymbolGeometry
        {
            Curves = curves,
            Connectors = new[] { In(new Vec2(0, 0)), Out(new Vec2(length, 0)) },
            LabelPoint = new Vec2(length / 2.0, half + 50)
        };
    }

    private static SymbolGeometry Section(DuctRecord record)
    {
        var round = record.Shape == DuctShape.Round;
        var width = round ? record.DiameterMm : record.WidthMm;
        var height = round ? record.DiameterMm : record.HeightMm;
        return SectionRaw(width, height, round);
    }

    private static SymbolGeometry SectionRaw(double width, double height, bool round)
    {
        if (round)
        {
            var radius = Math.Max(width, 100) / 2.0;
            var curves = new List<Curve2>();
            var previous = new Vec2(radius, 0);
            const int steps = 16;
            for (var i = 1; i <= steps; i++)
            {
                var point = Vec2.FromAngle(Math.PI * 2 * i / steps) * radius;
                curves.Add(new Line2(previous, point));
                previous = point;
            }

            return new SymbolGeometry
            {
                Curves = curves,
                Connectors = new[] { In(new Vec2(-radius, 0)), Out(new Vec2(radius, 0)) },
                LabelPoint = new Vec2(0, radius + 40)
            };
        }

        var w = width > 1 ? width : 400;
        var h = height > 1 ? height : 200;
        return new SymbolGeometry
        {
            Curves = Rectangle(-w / 2, -h / 2, w / 2, h / 2),
            Connectors = new[] { In(new Vec2(-w / 2, 0)), Out(new Vec2(w / 2, 0)) },
            LabelPoint = new Vec2(0, h / 2 + 40)
        };
    }

    private static List<Curve2> Rectangle(double x1, double y1, double x2, double y2) => new()
    {
        new Line2(new Vec2(x1, y1), new Vec2(x2, y1)),
        new Line2(new Vec2(x2, y1), new Vec2(x2, y2)),
        new Line2(new Vec2(x2, y2), new Vec2(x1, y2)),
        new Line2(new Vec2(x1, y2), new Vec2(x1, y1))
    };

    private static Port In(Vec2 position) => new() { Role = "IN", Position = position, Direction = new Vec2(-1, 0) };

    private static Port Out(Vec2 position) => new() { Role = "OUT", Position = position, Direction = new Vec2(1, 0) };

    private static double Half(DuctRecord record, string view)
    {
        if (view == "SIDE" && record.Shape != DuctShape.Round && record.HeightMm > 0)
            return record.HeightMm / 2.0;
        if (record.Shape == DuctShape.Round || record.Shape == DuctShape.RectRound && record.ElementKind == DuctElementKind.Run && record.DiameterMm > 0 && record.WidthMm <= 0)
            return record.DiameterMm / 2.0;
        if (record.Shape == DuctShape.Round)
            return Math.Max(record.DiameterMm, 100) / 2.0;
        return Math.Max(record.WidthMm, 100) / 2.0;
    }

    private static double EndHalf(DuctRecord record, string view)
    {
        if (record.Shape == DuctShape.Round)
            return record.Diameter2Mm / 2.0;
        if (record.ElementKind == DuctElementKind.Transition || record.Shape == DuctShape.RectRound)
            return record.Diameter2Mm / 2.0;
        return view == "SIDE" ? record.Height2Mm / 2.0 : record.Width2Mm / 2.0;
    }

    private static double DefaultLength(DuctRecord record) => record.ElementKind switch
    {
        DuctElementKind.Run or DuctElementKind.Flexible => 1000,
        DuctElementKind.Reducer or DuctElementKind.Transition => 400,
        DuctElementKind.Plenum => Math.Max(record.WidthMm, 400),
        _ => 0
    };
}
