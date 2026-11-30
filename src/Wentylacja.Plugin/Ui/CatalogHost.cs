using System;
using System.Drawing;
using System.Windows.Forms;
using Autodesk.AutoCAD.Windows;
using Wentylacja.Core.Catalog;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace Wentylacja.Ui;

internal static class CatalogSession
{
    public static string SelectedId { get; set; } = "duct-rect";
}

internal static class CatalogHost
{
    private static readonly Guid PaletteId = new("8d5a2c11-6e40-4a7e-9c31-4b0e1f6a77d2");
    private static PaletteSet? _palette;

    public static void Show()
    {
        if (_palette == null)
        {
            _palette = new PaletteSet("Katalog elementów", "WENTKATALOG", PaletteId)
            {
                Style = PaletteSetStyles.ShowAutoHideButton | PaletteSetStyles.ShowCloseButton | PaletteSetStyles.Snappable,
                MinimumSize = new Size(240, 420),
                KeepFocus = true
            };
            _palette.Add("Elementy", new CatalogPalette());
        }

        _palette.Visible = true;
    }
}

internal sealed class CatalogPalette : UserControl
{
    public CatalogPalette()
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(6)
        };
        foreach (var item in ElementCatalog.All)
        {
            var button = new Button
            {
                Text = item.Name,
                Width = 210,
                Height = 32,
                TextAlign = ContentAlignment.MiddleLeft,
                Tag = item.Id
            };
            button.Click += (_, _) =>
            {
                CatalogSession.SelectedId = (string)button.Tag;
                var document = AcadApp.DocumentManager.MdiActiveDocument;
                document?.SendStringToExecute("WSTAW ", true, false, false);
            };
            flow.Controls.Add(button);
        }

        Controls.Add(flow);
    }
}
