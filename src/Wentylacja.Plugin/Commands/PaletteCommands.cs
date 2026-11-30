using Autodesk.AutoCAD.Runtime;
using Wentylacja.Ui;

namespace Wentylacja.Commands;

public sealed class PaletteCommands
{
    [CommandMethod("WENT", CommandFlags.Modal)]
    public void ShowPalette() => PaletteHost.Show();

    [CommandMethod("WENTPOMOC", CommandFlags.Modal)]
    public void Help()
    {
        CommandSupport.Run((_, editor) => editor.WriteMessage(CommandSupport.HelpText));
    }
}
