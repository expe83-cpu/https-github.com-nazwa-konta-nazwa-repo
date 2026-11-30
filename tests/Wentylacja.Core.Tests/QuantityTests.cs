using System.Text;
using Wentylacja.Core.Boq;
using Wentylacja.Core.Calc;
using Wentylacja.Core.Labels;
using Wentylacja.Core.Model;
using Wentylacja.Core.Settings;
using Wentylacja.Core.Sizing;
using Wentylacja.Core.Systems;

namespace Wentylacja.Core.Tests;

public class QuantityTests
{
    [Fact]
    public void Rectangular_surface_and_velocity_match_knr_formula()
    {
        var record = RectRun(lengthMm: 10_000, airflow: 1440);
        Assert.Equal(0.08, AirflowMath.TryCrossSectionM2(record, out var area) ? area : 0, 9);
        Assert.True(AirflowMath.TryVelocity(record, out var velocity));
        Assert.Equal(5, velocity, 9);
        Assert.Equal(12, SurfaceAreaCalculator.AreaM2(record), 9);
        Assert.Equal(10, SurfaceAreaCalculator.LengthM(record), 9);
    }

    [Fact]
    public void Round_surface_uses_circumference()
    {
        var record = new DuctRecord
        {
            Shape = DuctShape.Round,
            DiameterMm = 250,
            LengthMm = 10_000,
            ElementKind = DuctElementKind.Run
        };
        Assert.Equal(Math.PI * 0.25 * 10, SurfaceAreaCalculator.AreaM2(record), 9);
    }

    [Fact]
    public void Reducer_uses_average_perimeter()
    {
        var rect = new DuctRecord
        {
            ElementKind = DuctElementKind.Reducer,
            Shape = DuctShape.Rectangular,
            WidthMm = 400,
            HeightMm = 200,
            Width2Mm = 200,
            Height2Mm = 100,
            LengthMm = 1000
        };
        Assert.Equal(0.9, SurfaceAreaCalculator.AreaM2(rect), 9);

        var transition = rect with { Shape = DuctShape.RectRound, Diameter2Mm = 250, Width2Mm = 0, Height2Mm = 0 };
        var expected = (1.2 + Math.PI * 0.25) / 2.0;
        Assert.Equal(expected, SurfaceAreaCalculator.AreaM2(transition), 9);
    }

    [Fact]
    public void Elbow_area_is_perimeter_times_arc_length()
    {
        var lengthMm = 400 * Math.PI / 2;
        var record = RectRun(lengthMm, airflow: null) with
        {
            ElementKind = DuctElementKind.Elbow,
            ElbowAngleDeg = 90
        };
        Assert.Equal(1.2 * (lengthMm / 1000.0), SurfaceAreaCalculator.AreaM2(record), 9);
    }

    [Fact]
    public void Tee_adds_branch_area_and_cap_uses_face_area()
    {
        var tee = new DuctRecord
        {
            ElementKind = DuctElementKind.Tee,
            Shape = DuctShape.Rectangular,
            WidthMm = 400,
            HeightMm = 200,
            Width2Mm = 200,
            Height2Mm = 100,
            LengthMm = 2000,
            BranchLengthMm = 500
        };
        Assert.Equal(2.5, SurfaceAreaCalculator.LengthM(tee), 9);
        Assert.Equal(2.7, SurfaceAreaCalculator.AreaM2(tee), 9);

        var cap = new DuctRecord
        {
            ElementKind = DuctElementKind.Cap,
            Shape = DuctShape.Round,
            DiameterMm = 250
        };
        Assert.Equal(0, SurfaceAreaCalculator.LengthM(cap), 9);
        Assert.Equal(Math.PI * 0.125 * 0.125, SurfaceAreaCalculator.AreaM2(cap), 9);
    }

    [Fact]
    public void Boq_groups_by_system_and_size_and_skips_non_quantity_roles()
    {
        var records = new[]
        {
            RectRun(5000, 1440),
            RectRun(7000, 1440),
            RectRun(1000, 1440) with { Role = "WALL" },
            RectRun(4000, 900) with { SystemTag = "W1", SystemKind = SystemKind.Wywiew, WidthMm = 300, HeightMm = 150 },
            new DuctRecord
            {
                ElementKind = DuctElementKind.Elbow,
                ElbowAngleDeg = 90,
                SystemTag = "N1",
                WidthMm = 400,
                HeightMm = 200,
                LengthMm = 628.3185307179586,
                AirflowM3h = 1440
            }
        };

        var items = BoqAggregator.Aggregate(records);
        Assert.Equal(3, items.Count);
        var supply = Assert.Single(items, item => item.SystemTag == "N1" && item.ElementKind == DuctElementKind.Run);
        Assert.Equal(2, supply.Count);
        Assert.Equal(12, supply.LengthM, 9);
        Assert.Equal(14.4, supply.AreaM2, 9);
        Assert.Equal(1440, supply.AirflowM3h);
        Assert.Equal(5, supply.VelocityMs!.Value, 6);
        Assert.Equal("400x200", supply.SizeLabel);

        var elbow = Assert.Single(items, item => item.ElementName == "Kolano 90");
        Assert.Equal(5, elbow.VelocityMs!.Value, 6);

        var exhaust = Assert.Single(items, item => item.SystemTag == "W1");
        Assert.Equal("300x150", exhaust.SizeLabel);
        Assert.DoesNotContain(items, item => item.LengthM == 1);
    }

    [Fact]
    public void Mixed_airflow_is_not_shown_as_a_single_velocity()
    {
        var items = BoqAggregator.Aggregate(
        [
            RectRun(1000, 1000),
            RectRun(1000, 2000)
        ]);
        var item = Assert.Single(items);
        Assert.Null(item.AirflowM3h);
        Assert.Null(item.VelocityMs);
        Assert.Equal(2, item.Count);
    }

    [Fact]
    public void Text_report_contains_total_and_polish_headers()
    {
        var text = BoqTextFormatter.Format(BoqAggregator.Aggregate([RectRun(10_000, 1440)]));
        Assert.Contains("Zestawienie kanałów wentylacyjnych", text, StringComparison.Ordinal);
        Assert.Contains("Powierzchnia [m²]", text, StringComparison.Ordinal);
        Assert.Contains("12,00", text, StringComparison.Ordinal);
        Assert.Contains("RAZEM", text, StringComparison.Ordinal);
        Assert.Contains("5,00", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Csv_is_semicolon_separated_utf8_bom_with_decimal_comma()
    {
        var bytes = CsvExporter.ToBytes(BoqAggregator.Aggregate(
        [
            RectRun(10_000, 1440) with { SystemTag = "N;1" }
        ]));

        Assert.Equal(0xEF, bytes[0]);
        Assert.Equal(0xBB, bytes[1]);
        Assert.Equal(0xBF, bytes[2]);
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("System;Element;Kształt;Wymiar;Długość [m];Powierzchnia [m²]", text, StringComparison.Ordinal);
        Assert.Contains("\"N;1\";Kanał;Prostokątny;400x200;10,00;12,00;1;1440;5,00\r\n", text, StringComparison.Ordinal);
        Assert.Contains("\r\nRAZEM;", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\nN;", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Csv_neutralizes_formula_injection()
    {
        Assert.Equal("'=N1", CsvExporter.Escape("=N1"));
        Assert.Equal("\"a;b\"", CsvExporter.Escape("a;b"));
    }

    [Fact]
    public void Codec_roundtrip_keeps_quantity_data()
    {
        var original = new DuctRecord
        {
            SystemTag = "EF1",
            SystemKind = SystemKind.Wyciag,
            ElementKind = DuctElementKind.Tee,
            Shape = DuctShape.Round,
            DiameterMm = 315,
            Diameter2Mm = 160,
            LengthMm = 2500.5,
            BranchLengthMm = 400.25,
            AirflowM3h = 1800,
            ElbowAngleDeg = 0,
            Role = DuctRecord.QuantityRole,
            DuctId = "abc"
        };

        var fields = new List<XField> { XField.App(DuctRecord.AppName) };
        fields.AddRange(DuctRecordCodec.Encode(original));
        Assert.True(DuctRecordCodec.TryDecode(fields, out var decoded));
        Assert.Equal(original.SystemTag, decoded.SystemTag);
        Assert.Equal(original.SystemKind, decoded.SystemKind);
        Assert.Equal(original.ElementKind, decoded.ElementKind);
        Assert.Equal(original.Shape, decoded.Shape);
        Assert.Equal(original.DiameterMm, decoded.DiameterMm);
        Assert.Equal(original.Diameter2Mm, decoded.Diameter2Mm);
        Assert.Equal(original.LengthMm, decoded.LengthMm, 9);
        Assert.Equal(original.BranchLengthMm, decoded.BranchLengthMm, 9);
        Assert.Equal(original.AirflowM3h, decoded.AirflowM3h);
        Assert.True(decoded.IsQuantity);
        Assert.Equal("abc", decoded.DuctId);
    }

    [Fact]
    public void Label_includes_size_flow_and_velocity()
    {
        var text = LabelText.Build(RectRun(1000, 1440));
        Assert.Equal("N1  400x200  1440 m³/h  5,00 m/s", text);
        var plain = LabelText.Build(RectRun(1000, null), new LabelOptions
        {
            IncludeSystem = false,
            IncludeAirflow = true,
            IncludeVelocity = true
        });
        Assert.Equal("400x200", plain);
    }

    [Fact]
    public void Round_label_uses_diameter_sign()
    {
        var text = SizeLabel.For(new DuctRecord
        {
            Shape = DuctShape.Round,
            DiameterMm = 250,
            ElementKind = DuctElementKind.Run
        });
        Assert.Equal("Ø250", text);
    }

    [Theory]
    [InlineData("400x200", 400, 200)]
    [InlineData("400 x 200", 400, 200)]
    [InlineData("400X200 mm", 400, 200)]
    [InlineData("1 000 × 500", 1000, 500)]
    [InlineData("400,5*200", 400.5, 200)]
    public void Rectangular_parser_accepts_estimator_input(string text, double width, double height)
    {
        Assert.True(SizeText.TryParseRectangular(text, out var parsedWidth, out var parsedHeight));
        Assert.Equal(width, parsedWidth, 6);
        Assert.Equal(height, parsedHeight, 6);
    }

    [Theory]
    [InlineData("250", 250)]
    [InlineData("Ø250", 250)]
    [InlineData("d160", 160)]
    [InlineData("fi 315 mm", 315)]
    public void Diameter_parser_accepts_estimator_input(string text, double diameter)
    {
        Assert.True(SizeText.TryParseDiameter(text, out var parsed));
        Assert.Equal(diameter, parsed, 6);
    }

    [Fact]
    public void Round_series_nearest_breaks_ties_upward()
    {
        Assert.Equal(new[] { 100d, 125, 160, 200, 250, 315, 400, 500, 630, 800, 1000 }, RoundSizeSeries.Standard);
        Assert.True(RoundSizeSeries.IsStandard(250));
        Assert.False(RoundSizeSeries.IsStandard(180));
        Assert.Equal(100, RoundSizeSeries.Nearest(112));
        Assert.Equal(125, RoundSizeSeries.Nearest(113));
        Assert.Equal(200, RoundSizeSeries.Nearest(180));
        Assert.Equal(100, RoundSizeSeries.Nearest(90));
        Assert.Equal(1000, RoundSizeSeries.Nearest(5000));
    }

    [Fact]
    public void Layers_follow_the_system_tag_and_presets()
    {
        Assert.Equal("WENT_N1", LayerNames.ForSystem("n1"));
        Assert.Equal("WENT_N_1", LayerNames.ForSystem("n 1"));
        Assert.Equal("WENT_WYCIĄG_OS", LayerNames.Centerline("Wyciąg"));
        Assert.Equal("WENT_A_B_OPIS", LayerNames.Text("a/b"));
        Assert.Equal("S1", LayerNames.SanitizeTag("   "));
        Assert.Equal(5, SystemPresets.DefaultColor(SystemKind.Nawiew));
        Assert.Equal(1, SystemPresets.DefaultColor(SystemKind.Wywiew));
        Assert.Equal(30, SystemPresets.DefaultColor(SystemKind.Wyciag));
        Assert.Equal("EF1", SystemPresets.DefaultTag(SystemKind.Wyciag));
        Assert.Equal(10_000, DrawingUnits.UnitsToMillimeters(10, DrawingUnit.Meter), 9);
        Assert.Equal(0.4, DrawingUnits.MillimetersToUnits(400, DrawingUnit.Meter), 9);
    }

    [Fact]
    public void Settings_json_roundtrips_without_system_text_json()
    {
        var settings = DuctSettings.CreateDefault();
        settings.Shape = DuctShape.Round;
        settings.SystemTag = "W\"1";
        settings.SystemKind = SystemKind.Wywiew;
        settings.AirflowM3h = 1440;
        settings.ElbowTurnLeft = false;
        settings.DrawingUnit = DrawingUnit.Meter;
        settings.ReducerShape = ReducerShape.RectRound;

        var json = SettingsJson.Serialize(settings);
        Assert.Contains("\"SystemTag\": \"W\\\"1\"", json, StringComparison.Ordinal);
        Assert.True(SettingsJson.TryDeserialize(json, out var loaded));
        Assert.Equal(DuctShape.Round, loaded.Shape);
        Assert.Equal("W\"1", loaded.SystemTag);
        Assert.Equal(SystemKind.Wywiew, loaded.SystemKind);
        Assert.Equal(1440, loaded.AirflowM3h);
        Assert.False(loaded.ElbowTurnLeft);
        Assert.Equal(DrawingUnit.Meter, loaded.DrawingUnit);
        Assert.Equal(ReducerShape.RectRound, loaded.ReducerShape);
        Assert.Equal(400, loaded.WidthMm, 6);
    }

    private static DuctRecord RectRun(double lengthMm, double? airflow) => new()
    {
        SystemTag = "N1",
        SystemKind = SystemKind.Nawiew,
        ElementKind = DuctElementKind.Run,
        Shape = DuctShape.Rectangular,
        WidthMm = 400,
        HeightMm = 200,
        LengthMm = lengthMm,
        AirflowM3h = airflow,
        Role = DuctRecord.QuantityRole
    };
}
