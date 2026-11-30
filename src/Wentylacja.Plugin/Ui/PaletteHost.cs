using System;
using System.Drawing;
using Autodesk.AutoCAD.Windows;

namespace Wentylacja.Ui;

internal static class PaletteHost
{
    private static readonly Guid PaletteId = new("c3a1e7b2-6d44-4f1a-9a55-2b7e8f0d4c19");
    private static PaletteSet? _palette;
    private static PaletteControl? _control;

    public static void Show()
    {
        if (_palette == null)
        {
            _control = new PaletteControl();
            _palette = new PaletteSet("Wentylacja", "WENT", PaletteId)
            {
                Style = PaletteSetStyles.ShowAutoHideButton
                    | PaletteSetStyles.ShowCloseButton
                    | PaletteSetStyles.ShowPropertiesMenu
                    | PaletteSetStyles.Snappable,
                MinimumSize = new Size(300, 480),
                KeepFocus = true
            };
            _palette.Add("Ustawienia", _control);
        }

        _control?.LoadFrom(SettingsStore.Current);
        _palette.Visible = true;
    }

    public static void RefreshIfOpen()
    {
        if (_palette is { Visible: true })
            _control?.LoadFrom(SettingsStore.Current);
    }
}
