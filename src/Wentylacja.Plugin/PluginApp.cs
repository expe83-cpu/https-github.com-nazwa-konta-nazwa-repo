using System;
using Autodesk.AutoCAD.Runtime;
using Wentylacja.Commands;
using Wentylacja.Ui;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: ExtensionApplication(typeof(Wentylacja.WentylacjaApp))]
[assembly: CommandClass(typeof(PaletteCommands))]
[assembly: CommandClass(typeof(DuctCommands))]
[assembly: CommandClass(typeof(FittingCommands))]
[assembly: CommandClass(typeof(BoqCommands))]
[assembly: CommandClass(typeof(WorkflowCommands))]

namespace Wentylacja;

public sealed class WentylacjaApp : IExtensionApplication
{
    private int _idleTries;

    public void Initialize()
    {
        SettingsStore.Load();
        var editor = AcadApp.DocumentManager.MdiActiveDocument?.Editor;
        editor?.WriteMessage("\nWentylacja 1.1: WENT — paleta, KANALP / KANALO — ciąg kanału, WENTPOMOC — polecenia.\n");
        AcadApp.Idle += OnIdle;
    }

    public void Terminate()
    {
        AcadApp.Idle -= OnIdle;
    }

    private void OnIdle(object? sender, EventArgs e)
    {
        _idleTries++;
        var installed = false;
        try
        {
            installed = RibbonSetup.TryInstall();
        }
        catch (System.Exception ex)
        {
            AcadApp.Idle -= OnIdle;
            AcadApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(
                $"\nWentylacja: nie udało się dodać wstążki ({ex.Message}). Użyj polecenia WENT.\n");
            return;
        }

        if (installed || _idleTries > 30)
            AcadApp.Idle -= OnIdle;
        if (!installed && _idleTries > 30)
        {
            AcadApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(
                "\nWentylacja: wstążka niedostępna (klasyczny obszar roboczy). Użyj polecenia WENT.\n");
        }
    }
}
