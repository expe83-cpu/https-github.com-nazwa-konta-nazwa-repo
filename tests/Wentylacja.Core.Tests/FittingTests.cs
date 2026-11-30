using Wentylacja.Core.Geometry;

namespace Wentylacja.Core.Tests;

public class FittingTests
{
    [Fact]
    public void Left_elbow_90_has_inner_and_outer_arcs()
    {
        var outline = FittingBuilder.Elbow(new Vec2(0, 0), new Vec2(1, 0), FittingBuilder.DegreesToRadians(90), 100, 200);

        var axis = Assert.IsType<Arc2>(Assert.Single(outline.Centerline));
        AssertNear(new Vec2(0, 200), axis.Center);
        AssertNear(new Vec2(200, 200), axis.End);
        Assert.Equal(100 * Math.PI, outline.CenterlineLength, 6);
        Assert.Equal(100, Assert.IsType<Arc2>(Assert.Single(outline.Left)).Radius, 6);
        Assert.Equal(300, Assert.IsType<Arc2>(Assert.Single(outline.Right)).Radius, 6);
        AssertContinuous(outline.Left);
        Assert.Equal(200, outline.StartCap!.Length, 6);
    }

    [Fact]
    public void Right_elbow_puts_the_inner_wall_on_the_right()
    {
        var outline = FittingBuilder.Elbow(new Vec2(0, 0), new Vec2(1, 0), -FittingBuilder.DegreesToRadians(90), 100, 200);
        var axis = Assert.IsType<Arc2>(Assert.Single(outline.Centerline));
        AssertNear(new Vec2(0, -200), axis.Center);
        AssertNear(new Vec2(200, -200), axis.End);
        Assert.Equal(300, Assert.IsType<Arc2>(Assert.Single(outline.Left)).Radius, 6);
        Assert.Equal(100, Assert.IsType<Arc2>(Assert.Single(outline.Right)).Radius, 6);
    }

    [Fact]
    public void Elbow_rejects_radius_that_closes_the_throat()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            FittingBuilder.Elbow(Vec2.Zero, new Vec2(1, 0), Math.PI / 2, 100, 100));
        Assert.Contains("Promień", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Reducer_tapers_between_two_widths()
    {
        var outline = FittingBuilder.Reducer(new Vec2(0, 0), new Vec2(500, 0), 200, 50);
        var left = Assert.IsType<Line2>(Assert.Single(outline.Left));
        var right = Assert.IsType<Line2>(Assert.Single(outline.Right));
        AssertNear(new Vec2(0, 200), left.A);
        AssertNear(new Vec2(500, 50), left.B);
        AssertNear(new Vec2(0, -200), right.A);
        AssertNear(new Vec2(500, -50), right.B);
        Assert.Equal(500, outline.CenterlineLength, 6);
        Assert.Empty(outline.Warnings);
    }

    [Fact]
    public void Cap_is_a_thin_rectangle_across_the_duct()
    {
        var outline = FittingBuilder.Cap(new Vec2(10, 20), new Vec2(1, 0), 100, 15);
        Assert.Empty(outline.Centerline);
        Assert.Equal(4, outline.Left.Count);
        Assert.Equal(200, outline.Left[0].Length, 6);
        Assert.Equal(15, outline.Left[1].Length, 6);
        Assert.Equal(0, outline.CenterlineLength, 6);
    }

    [Fact]
    public void Tee_opens_the_main_wall_by_the_branch_width()
    {
        var tee = FittingBuilder.Tee(new Vec2(0, 0), new Vec2(1000, 0), new Vec2(500, 400), 100, 50);

        Assert.Equal(1000, tee.MainLength, 6);
        Assert.Equal(300, tee.BranchLength, 6);
        Assert.Equal(300, tee.BranchCenterline.Length, 6);
        var near = tee.MainWalls[1].End;
        var far = tee.MainWalls[2].Start;
        Assert.Equal(100, near.Distance(far), 6);
        Assert.Equal(100, near.Y, 6);
        Assert.Equal(100, far.Y, 6);
        Assert.All(tee.BranchWalls, wall => Assert.Equal(300, wall.Length, 6));
        Assert.Equal(1000, tee.MainWalls[0].Length, 6);
        Assert.Equal(3, tee.Caps.Count);
        Assert.Empty(tee.Warnings);
    }

    [Fact]
    public void Tee_on_the_right_side_still_opens_by_the_branch_width()
    {
        var tee = FittingBuilder.Tee(new Vec2(0, 0), new Vec2(1000, 0), new Vec2(500, -400), 100, 50);
        var near = tee.MainWalls[1].End;
        var far = tee.MainWalls[2].Start;
        Assert.Equal(100, near.Distance(far), 6);
        Assert.Equal(-100, near.Y, 6);
        Assert.Equal(300, tee.BranchLength, 6);
    }

    private static void AssertContinuous(IReadOnlyList<Curve2> curves)
    {
        for (var i = 1; i < curves.Count; i++)
            Assert.True(curves[i - 1].End.Distance(curves[i].Start) < 1e-6);
    }

    private static void AssertNear(Vec2 expected, Vec2 actual) =>
        Assert.True(expected.Distance(actual) < 1e-6, $"Oczekiwano ({expected.X}, {expected.Y}), jest ({actual.X}, {actual.Y}).");
}
