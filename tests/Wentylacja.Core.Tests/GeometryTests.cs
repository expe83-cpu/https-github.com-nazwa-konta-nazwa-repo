using Wentylacja.Core.Geometry;

namespace Wentylacja.Core.Tests;

public class GeometryTests
{
    private static readonly Vec2[] ElbowPoints = [new(0, 0), new(1000, 0), new(1000, 1000)];

    [Fact]
    public void Straight_run_is_two_parallel_lines()
    {
        var outline = DuctRunBuilder.Build([new(0, 0), new(1000, 0)], halfWidth: 100, elbowRadius: 0);

        Assert.Equal(1000, outline.CenterlineLength, 6);
        var left = Assert.IsType<Line2>(Assert.Single(outline.Left));
        var right = Assert.IsType<Line2>(Assert.Single(outline.Right));
        AssertNear(new Vec2(0, 100), left.A);
        AssertNear(new Vec2(1000, 100), left.B);
        AssertNear(new Vec2(0, -100), right.A);
        AssertNear(new Vec2(1000, -100), right.B);
        Assert.NotNull(outline.StartCap);
        Assert.Equal(200, outline.StartCap!.Length, 6);
        AssertContinuous(outline.Left);
        AssertContinuous(outline.Right);
    }

    [Fact]
    public void Fillet_90_matches_hand_calculated_centerline_and_walls()
    {
        var outline = DuctRunBuilder.Build(ElbowPoints, halfWidth: 100, elbowRadius: 200);

        Assert.Equal(1600 + 100 * Math.PI, outline.CenterlineLength, 6);
        Assert.Empty(outline.Warnings);
        Assert.Collection(
            outline.Centerline,
            line =>
            {
                var segment = Assert.IsType<Line2>(line);
                AssertNear(new Vec2(0, 0), segment.A);
                AssertNear(new Vec2(800, 0), segment.B);
            },
            arc =>
            {
                var elbow = Assert.IsType<Arc2>(arc);
                AssertNear(new Vec2(800, 200), elbow.Center);
                Assert.Equal(200, elbow.Radius, 6);
                Assert.Equal(-Math.PI / 2, elbow.StartAngle, 6);
                Assert.Equal(Math.PI / 2, elbow.Sweep, 6);
            },
            line =>
            {
                var segment = Assert.IsType<Line2>(line);
                AssertNear(new Vec2(1000, 200), segment.A);
                AssertNear(new Vec2(1000, 1000), segment.B);
            });

        Assert.Collection(
            outline.Left,
            line => AssertNear(new Vec2(800, 100), Assert.IsType<Line2>(line).B),
            arc => Assert.Equal(100, Assert.IsType<Arc2>(arc).Radius, 6),
            line => AssertNear(new Vec2(900, 200), Assert.IsType<Line2>(line).A));
        Assert.Collection(
            outline.Right,
            line => AssertNear(new Vec2(800, -100), Assert.IsType<Line2>(line).B),
            arc => Assert.Equal(300, Assert.IsType<Arc2>(arc).Radius, 6),
            line => AssertNear(new Vec2(1100, 200), Assert.IsType<Line2>(line).A));

        AssertContinuous(outline.Centerline);
        AssertContinuous(outline.Left);
        AssertContinuous(outline.Right);
        AssertCapsMeetWalls(outline);
    }

    [Fact]
    public void Miter_90_intersects_offset_lines()
    {
        var outline = DuctRunBuilder.Build(ElbowPoints, halfWidth: 100, elbowRadius: 0);

        Assert.Equal(2000, outline.CenterlineLength, 6);
        var leftA = Assert.IsType<Line2>(outline.Left[0]);
        var leftB = Assert.IsType<Line2>(outline.Left[1]);
        AssertNear(new Vec2(900, 100), leftA.B);
        AssertNear(new Vec2(900, 100), leftB.A);
        var rightA = Assert.IsType<Line2>(outline.Right[0]);
        var rightB = Assert.IsType<Line2>(outline.Right[1]);
        AssertNear(new Vec2(1100, -100), rightA.B);
        AssertNear(new Vec2(1100, -100), rightB.A);
        Assert.Equal(100, Vec2.DistanceToInfiniteLine(Mid(leftA), new Vec2(0, 0), new Vec2(1, 0)), 6);
        Assert.Equal(100, Vec2.DistanceToInfiniteLine(Mid(rightA), new Vec2(0, 0), new Vec2(1, 0)), 6);
        AssertContinuous(outline.Left);
        AssertContinuous(outline.Right);
    }

    [Fact]
    public void U_shape_fillets_keep_length_and_continuity()
    {
        var outline = DuctRunBuilder.Build(
            [new(0, 0), new(1000, 0), new(1000, 800), new(0, 800)],
            halfWidth: 100,
            elbowRadius: 150);

        var expected = 2200 + 150 * Math.PI;
        Assert.Equal(expected, outline.CenterlineLength, 5);
        AssertContinuous(outline.Centerline);
        AssertContinuous(outline.Left);
        AssertContinuous(outline.Right);
        Assert.Equal(2, outline.Centerline.OfType<Arc2>().Count());
    }

    [Fact]
    public void Radius_smaller_than_half_width_falls_back_to_miter()
    {
        var outline = DuctRunBuilder.Build(ElbowPoints, halfWidth: 100, elbowRadius: 50);

        Assert.DoesNotContain(outline.Centerline, curve => curve is Arc2);
        Assert.Contains(outline.Warnings, warning => warning.Contains("ostre połączenie", StringComparison.Ordinal));
        Assert.Equal(2000, outline.CenterlineLength, 6);
    }

    [Fact]
    public void Short_segment_shrinks_radius_instead_of_overlapping()
    {
        var outline = DuctRunBuilder.Build(
            [new(0, 0), new(1000, 0), new(1000, 300), new(0, 300)],
            halfWidth: 40,
            elbowRadius: 200);

        Assert.Contains(outline.Warnings, warning => warning.Contains("skrócono promień", StringComparison.Ordinal));
        AssertContinuous(outline.Centerline);
        AssertContinuous(outline.Left);
        Assert.All(outline.Centerline.OfType<Arc2>(), arc => Assert.True(arc.Radius > 40));
    }

    [Fact]
    public void Duplicate_points_are_ignored()
    {
        var outline = DuctRunBuilder.Build([new(0, 0), new(0, 0), new(500, 0)], 25, 0);
        Assert.Equal(500, outline.CenterlineLength, 6);
    }

    [Fact]
    public void Too_few_points_throw()
    {
        var error = Assert.Throws<ArgumentException>(() => DuctRunBuilder.Build([new(0, 0)], 10, 0));
        Assert.Contains("dwa", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Math.PI)]
    [InlineData(2.5)]
    [InlineData(-2.5)]
    public void Readable_rotation_stays_upright(double angle)
    {
        var rotation = LabelPlacement.ReadableRotation(angle);
        Assert.InRange(rotation, -Math.PI / 2 - 1e-9, Math.PI / 2 + 1e-9);
    }

    [Fact]
    public void Label_sits_beside_the_longest_straight_segment()
    {
        var outline = DuctRunBuilder.Build(ElbowPoints, 100, 200);
        var anchor = LabelPlacement.Place(outline.Centerline, 100, 20);
        AssertNear(new Vec2(400, 120), anchor.Position);
        Assert.Equal(0, anchor.Rotation, 6);
    }

    [Fact]
    public void Counter_clockwise_angles_cover_a_right_turn()
    {
        var (start, end) = AcadArcAngles.CounterClockwise(Math.PI / 2, -Math.PI / 2);
        Assert.Equal(0, start, 6);
        Assert.Equal(Math.PI / 2, end, 6);
    }

    private static Vec2 Mid(Line2 line) => line.A + (line.B - line.A) * 0.5;

    private static void AssertContinuous(IReadOnlyList<Curve2> curves)
    {
        for (var i = 1; i < curves.Count; i++)
            Assert.True(curves[i - 1].End.Distance(curves[i].Start) < 1e-6);
    }

    private static void AssertCapsMeetWalls(DuctOutline outline)
    {
        Assert.NotNull(outline.StartCap);
        Assert.NotNull(outline.EndCap);
        Assert.True(outline.StartCap!.Start.Distance(outline.Right[0].Start) < 1e-6
            || outline.StartCap.End.Distance(outline.Right[0].Start) < 1e-6);
        Assert.True(outline.StartCap.Start.Distance(outline.Left[0].Start) < 1e-6
            || outline.StartCap.End.Distance(outline.Left[0].Start) < 1e-6);
    }

    private static void AssertNear(Vec2 expected, Vec2 actual)
    {
        Assert.True(expected.Distance(actual) < 1e-6, $"Oczekiwano ({expected.X}, {expected.Y}), jest ({actual.X}, {actual.Y}).");
    }
}
