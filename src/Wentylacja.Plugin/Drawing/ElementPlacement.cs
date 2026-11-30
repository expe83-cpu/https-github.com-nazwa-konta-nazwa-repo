using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.GraphicsInterface;
using Wentylacja.Core.Geometry;
using Wentylacja.Core.Model;
using Wentylacja.Core.Network;
using Wentylacja.Core.Settings;
using Wentylacja.Core.Symbols;

namespace Wentylacja.Drawing;

internal static class ElementPlacement
{
    public static bool DragInsert(Editor editor, SymbolGeometry symbol, out Point3d position, out double rotation)
    {
        position = Point3d.Origin;
        rotation = 0;
        var preview = new SymbolJig(SymbolFactory.Tessellate(symbol.Curves));
        var drag = editor.Drag(preview);
        if (drag.Status != PromptStatus.OK)
            return false;
        position = preview.Point;
        var angle = new PromptDoubleOptions("\nKąt wstawienia [stopnie] <0>: ")
        {
            AllowNone = true,
            DefaultValue = 0,
            UseDefaultValue = true
        };
        var result = editor.GetDouble(angle);
        if (result.Status == PromptStatus.OK)
            rotation = result.Value * Math.PI / 180.0;
        return result.Status is PromptStatus.OK or PromptStatus.None;
    }

    public static void Commit(
        Autodesk.AutoCAD.ApplicationServices.Document document,
        DuctSettings settings,
        DuctRecord record,
        SymbolGeometry symbol,
        Vec2 origin,
        double rotation,
        double elevation,
        bool mirrorY = false)
    {
        var geometry = mirrorY ? Mirror(symbol) : symbol;
        var curves = new List<Curve2>();
        foreach (var curve in geometry.Curves)
            curves.Add(Transform(curve, origin, rotation));
        var world = ConnectorCodec.ToWorld(geometry.Connectors, origin, rotation);
        var stored = record with
        {
            DuctId = string.IsNullOrWhiteSpace(record.DuctId) ? Guid.NewGuid().ToString("N") : record.DuctId,
            Connectors = ConnectorCodec.Format(world),
            InsertionX = origin.X,
            InsertionY = origin.Y,
            RotationRad = rotation,
            Role = DuctRecord.QuantityRole
        };
        var label = ConnectorCodec.TransformPoint(geometry.LabelPoint, origin, rotation);
        CadDrawingService.Draw(
            document,
            settings,
            Array.Empty<Curve2>(),
            curves,
            stored,
            Array.Empty<string>(),
            elevation,
            0,
            label,
            rotation,
            includeLabel: !stored.LabelFrozen);
    }

    private static SymbolGeometry Mirror(SymbolGeometry symbol)
    {
        var curves = new List<Curve2>();
        foreach (var curve in symbol.Curves)
        {
            if (curve is Line2 line)
                curves.Add(new Line2(Flip(line.A), Flip(line.B)));
            else if (curve is Arc2 arc)
                curves.Add(new Arc2(Flip(arc.Center), arc.Radius, -arc.StartAngle, -arc.Sweep));
        }

        var ports = new List<Port>();
        foreach (var port in symbol.Connectors)
        {
            ports.Add(new Port
            {
                Role = port.Role,
                Position = Flip(port.Position),
                Direction = new Vec2(port.Direction.X, -port.Direction.Y)
            });
        }

        return new SymbolGeometry { Curves = curves, Connectors = ports, LabelPoint = Flip(symbol.LabelPoint) };
    }

    private static Vec2 Flip(Vec2 point) => new(point.X, -point.Y);

    private static Curve2 Transform(Curve2 curve, Vec2 origin, double rotation)
    {
        if (curve is Line2 line)
            return new Line2(ConnectorCodec.TransformPoint(line.A, origin, rotation), ConnectorCodec.TransformPoint(line.B, origin, rotation));
        if (curve is Arc2 arc)
            return new Arc2(ConnectorCodec.TransformPoint(arc.Center, origin, rotation), arc.Radius, arc.StartAngle + rotation, arc.Sweep);
        return curve;
    }
}

internal sealed class SymbolJig : DrawJig
{
    private readonly IReadOnlyList<Line2> _lines;
    private Point3d _point;

    public SymbolJig(IReadOnlyList<Line2> lines) => _lines = lines;

    public Point3d Point => _point;

    protected override SamplerStatus Sampler(JigPrompts prompts)
    {
        var options = new JigPromptPointOptions("\nWskaż punkt wstawienia: ");
        var result = prompts.AcquirePoint(options);
        if (result.Status != PromptStatus.OK)
            return SamplerStatus.Cancel;
        if (_point.DistanceTo(result.Value) < 1e-4)
            return SamplerStatus.NoChange;
        _point = result.Value;
        return SamplerStatus.OK;
    }

    protected override bool WorldDraw(WorldDraw draw)
    {
        foreach (var line in _lines)
        {
            draw.Geometry.WorldLine(
                new Point3d(_point.X + line.A.X, _point.Y + line.A.Y, _point.Z),
                new Point3d(_point.X + line.B.X, _point.Y + line.B.Y, _point.Z));
        }

        return true;
    }
}
