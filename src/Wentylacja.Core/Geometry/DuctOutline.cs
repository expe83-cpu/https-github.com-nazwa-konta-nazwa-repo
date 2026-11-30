namespace Wentylacja.Core.Geometry;

/// <summary>Obrys 2D kanału: oś, dwie ścianki i opcjonalne zamknięcia końców.</summary>
public sealed class DuctOutline
{
    public DuctOutline(
        IReadOnlyList<Curve2> centerline,
        IReadOnlyList<Curve2> left,
        IReadOnlyList<Curve2> right,
        Curve2? startCap,
        Curve2? endCap,
        IReadOnlyList<string>? warnings = null)
    {
        Centerline = centerline;
        Left = left;
        Right = right;
        StartCap = startCap;
        EndCap = endCap;
        Warnings = warnings ?? Array.Empty<string>();
        CenterlineLength = centerline.Sum(curve => curve.Length);
    }

    public IReadOnlyList<Curve2> Centerline { get; }

    public IReadOnlyList<Curve2> Left { get; }

    public IReadOnlyList<Curve2> Right { get; }

    public Curve2? StartCap { get; }

    public Curve2? EndCap { get; }

    public IReadOnlyList<string> Warnings { get; }

    public double CenterlineLength { get; }

    public IEnumerable<Curve2> WallGeometry()
    {
        foreach (var curve in Left)
            yield return curve;
        foreach (var curve in Right)
            yield return curve;
        if (StartCap is not null)
            yield return StartCap;
        if (EndCap is not null)
            yield return EndCap;
    }
}

/// <summary>Trójnik: przewód główny z wycięciem oraz odgałęzienie.</summary>
public sealed class TeeOutline
{
    public TeeOutline(
        IReadOnlyList<Curve2> mainWalls,
        IReadOnlyList<Curve2> branchWalls,
        IReadOnlyList<Curve2> caps,
        Curve2 mainCenterline,
        Curve2 branchCenterline,
        double mainLength,
        double branchLength,
        IReadOnlyList<string>? warnings = null)
    {
        MainWalls = mainWalls;
        BranchWalls = branchWalls;
        Caps = caps;
        MainCenterline = mainCenterline;
        BranchCenterline = branchCenterline;
        MainLength = mainLength;
        BranchLength = branchLength;
        Warnings = warnings ?? Array.Empty<string>();
    }

    public IReadOnlyList<Curve2> MainWalls { get; }

    public IReadOnlyList<Curve2> BranchWalls { get; }

    public IReadOnlyList<Curve2> Caps { get; }

    public Curve2 MainCenterline { get; }

    public Curve2 BranchCenterline { get; }

    public double MainLength { get; }

    public double BranchLength { get; }

    public IReadOnlyList<string> Warnings { get; }

    public IEnumerable<Curve2> WallGeometry()
    {
        foreach (var curve in MainWalls)
            yield return curve;
        foreach (var curve in BranchWalls)
            yield return curve;
        foreach (var curve in Caps)
            yield return curve;
    }
}
