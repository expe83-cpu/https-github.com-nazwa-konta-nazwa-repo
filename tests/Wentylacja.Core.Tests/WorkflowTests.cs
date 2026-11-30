using Wentylacja.Core.Boq;
using Wentylacja.Core.Calc;
using Wentylacja.Core.Catalog;
using Wentylacja.Core.Geometry;
using Wentylacja.Core.Model;
using Wentylacja.Core.Network;
using Wentylacja.Core.Symbols;

namespace Wentylacja.Core.Tests;

public class WorkflowTests
{
    [Fact]
    public void Colebrook_friction_matches_textbook_inputs()
    {
        const double diameter = 0.2;
        const double velocity = 4.0;
        var reynolds = Friction.Reynolds(velocity, diameter);
        var lambda = Friction.ColebrookLambda(reynolds, Friction.SteelRoughnessM, diameter);
        var loss = Friction.FrictionLossPa(lambda, 1.0, diameter, velocity);
        Assert.InRange(reynolds, 52000, 54000);
        Assert.InRange(lambda, 0.022, 0.025);
        Assert.InRange(loss, 1.05, 1.16);
    }

    [Fact]
    public void Equivalent_diameter_of_400x200_is_about_305_mm()
    {
        var diameter = Friction.EquivalentDiameter(0.4, 0.2);
        Assert.InRange(diameter, 0.30, 0.31);
    }

    [Fact]
    public void Local_loss_uses_dynamic_pressure()
    {
        var loss = 1.0 * Friction.DynamicPressure(4.0);
        Assert.Equal(9.6, loss, 6);
        Assert.Equal(0.8, Friction.DamperZeta(0.2, 50), 6);
        Assert.Equal(0.2, Friction.DamperZeta(0.2, 100), 6);
    }

    [Fact]
    public void Path_inserts_straight_segments_and_a_90_degree_elbow()
    {
        var sharp = PathDesigner.Build(new[] { new Vec2(0, 0), new Vec2(1000, 0), new Vec2(1000, 1000) }, 0);
        Assert.Contains(sharp, piece => !piece.IsElbow && Math.Abs(piece.Length - 1000) < 1e-6);
        var elbow = Assert.Single(sharp, piece => piece.IsElbow);
        Assert.InRange(elbow.AngleDeg, 89, 91);

        var filleted = PathDesigner.Build(new[] { new Vec2(0, 0), new Vec2(1000, 0), new Vec2(1000, 1000) }, 200);
        var arc = Assert.Single(filleted, piece => piece.IsElbow);
        Assert.InRange(arc.Length, 200 * Math.PI / 2 - 0.1, 200 * Math.PI / 2 + 0.1);
        Assert.Equal(2, filleted.Count(piece => !piece.IsElbow));
        Assert.All(filleted.Where(piece => !piece.IsElbow), piece => Assert.InRange(piece.Length, 799, 801));
    }

    [Fact]
    public void Connected_tree_sums_terminal_flows_and_finds_critical_path()
    {
        var fan = Node("fan", DuctElementKind.Fan, DuctShape.Round, 250, 0, new[] { Out(new Vec2(0, 0)) }, source: true);
        var main = Node("main", DuctElementKind.Run, DuctShape.Round, 250, 10000, new[]
        {
            In(new Vec2(0, 0)),
            Out(new Vec2(10000, 0)),
            new Port { Role = "BRANCH", Position = new Vec2(5000, 0), Direction = new Vec2(0, 1) }
        }, zeta: 0.1);
        var left = Node("left", DuctElementKind.Grille, DuctShape.Rectangular, 400, 0, new[]
        {
            new Port { Role = "IN", Position = new Vec2(10000, 0), Direction = new Vec2(-1, 0) }
        }, terminal: true, flow: 200);
        var branch = Node("branch", DuctElementKind.Run, DuctShape.Round, 160, 5000, new[]
        {
            new Port { Role = "IN", Position = new Vec2(5000, 0), Direction = new Vec2(0, -1) },
            new Port { Role = "OUT", Position = new Vec2(5000, 5000), Direction = new Vec2(0, 1) }
        });
        var right = Node("right", DuctElementKind.Grille, DuctShape.Rectangular, 300, 0, new[]
        {
            new Port { Role = "IN", Position = new Vec2(5000, 5000), Direction = new Vec2(0, -1) }
        }, terminal: true, flow: 100);
        var result = NetworkCalculator.Calculate(new[] { fan, main, branch, left, right }, tolerance: 50);
        var mainResult = Assert.Single(result.Segments, segment => segment.Id == "main");
        var branchResult = Assert.Single(result.Segments, segment => segment.Id == "branch");
        Assert.Equal(300, mainResult.FlowM3h, 3);
        Assert.Equal(100, branchResult.FlowM3h, 3);
        Assert.True(mainResult.VelocityMs > 0);
        Assert.True(mainResult.FrictionPa > 0);
        Assert.Equal(2, result.Balances.Count);
        Assert.False(string.IsNullOrEmpty(result.CriticalTerminalId));
        Assert.All(result.Balances, balance => Assert.True(balance.ImbalancePa >= -1e-6));
        Assert.Contains(result.Segments, segment => segment.OnCriticalPath);
    }

    [Fact]
    public void Knr_groups_rectangular_ducts_by_perimeter_band()
    {
        var report = BoqReportBuilder.Build(BoqReportKind.Knr, new[]
        {
            new DuctRecord
            {
                SystemTag = "N1",
                ElementKind = DuctElementKind.Run,
                Shape = DuctShape.Rectangular,
                WidthMm = 400,
                HeightMm = 200,
                LengthMm = 10000,
                Countable = true,
                Role = DuctRecord.QuantityRole
            },
            new DuctRecord
            {
                SystemTag = "N1",
                ElementKind = DuctElementKind.Elbow,
                WidthMm = 400,
                HeightMm = 200,
                ElbowAngleDeg = 90,
                Countable = false,
                Role = DuctRecord.QuantityRole
            }
        });

        Assert.Contains(report.Rows, row => row.Size == BoqReportBuilder.PerimeterBand(2 * (400 + 200)) && row.AreaM2 > 0);
        Assert.DoesNotContain(report.Rows, row => row.Element.Contains("Kolano"));
        Assert.Equal("obwód 1000–1400 mm", BoqReportBuilder.PerimeterBand(1200));
    }

    [Fact]
    public void Catalog_uses_standard_round_series_and_generic_zeta()
    {
        var elbow = ElementCatalog.Find("elbow-round");
        Assert.NotNull(elbow);
        Assert.Contains(elbow!.Sizes, size => size == "Ø250");
        Assert.Equal("ogólny", elbow.Producer);
        Assert.True(elbow.DefaultZeta > 0);
        Assert.True(ElementCatalog.All.Count >= 20);
    }

    [Fact]
    public void Round_duct_symbol_has_in_and_out_connectors()
    {
        var symbol = SymbolFactory.Build(new DuctRecord
        {
            ElementKind = DuctElementKind.Run,
            Shape = DuctShape.Round,
            DiameterMm = 250,
            LengthMm = 1000,
            ViewCode = "PLAN"
        });
        Assert.Equal(2, symbol.Connectors.Count);
        Assert.Equal(1000, symbol.Connectors[1].Position.X, 3);
        Assert.True(symbol.Curves.Count >= 2);
    }

    [Fact]
    public void Codec_roundtrips_network_fields()
    {
        var original = new DuctRecord
        {
            SystemTag = "N1",
            ElementKind = DuctElementKind.Damper,
            Shape = DuctShape.Round,
            DiameterMm = 200,
            CatalogId = "damper",
            Countable = false,
            Zeta = 0.2,
            OpeningPercent = 50,
            IsTerminal = false,
            Connectors = "IN:0:0:-1:0;OUT:200:0:1:0",
            Role = DuctRecord.QuantityRole
        };
        Assert.True(DuctRecordCodec.TryDecode(DuctRecordCodec.Encode(original), out var decoded));
        Assert.Equal("damper", decoded.CatalogId);
        Assert.False(decoded.Countable);
        Assert.Equal(50, decoded.OpeningPercent, 3);
        Assert.Contains("OUT", decoded.Connectors, StringComparison.Ordinal);
    }

    private static PlacedElement Node(
        string id,
        DuctElementKind kind,
        DuctShape shape,
        double size,
        double length,
        Port[] ports,
        double zeta = 0,
        bool terminal = false,
        bool source = false,
        double flow = 0) => new()
    {
        Record = new DuctRecord
        {
            DuctId = id,
            SystemTag = "N1",
            ElementKind = kind,
            Shape = shape,
            DiameterMm = shape == DuctShape.Round ? size : 0,
            WidthMm = shape == DuctShape.Rectangular ? size : 0,
            HeightMm = shape == DuctShape.Rectangular ? size / 2 : 0,
            LengthMm = length,
            Zeta = zeta,
            IsTerminal = terminal,
            IsSource = source,
            AirflowM3h = flow,
            Role = DuctRecord.QuantityRole
        },
        Connectors = ports
    };

    private static Port In(Vec2 position) => new() { Role = "IN", Position = position, Direction = new Vec2(-1, 0) };

    private static Port Out(Vec2 position) => new() { Role = "OUT", Position = position, Direction = new Vec2(1, 0) };
}
