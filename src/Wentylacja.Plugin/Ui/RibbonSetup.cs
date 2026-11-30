using System;
using System.Windows.Controls;
using System.Windows.Input;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.Windows;

namespace Wentylacja.Ui;

internal static class RibbonSetup
{
    private const string TabId = "WENTYLACJA_TAB";

    public static bool TryInstall()
    {
        var ribbon = ComponentManager.Ribbon;
        if (ribbon == null)
            return false;

        foreach (RibbonTab existing in ribbon.Tabs)
        {
            if (existing.Id == TabId)
                return true;
        }

        var tab = new RibbonTab
        {
            Title = "Wentylacja",
            Id = TabId
        };
        ribbon.Tabs.Add(tab);
        tab.Panels.Add(Panel("WENT_START", "Start", Button("Paleta", "WENT"), Button("Pomoc", "WENTPOMOC")));
        tab.Panels.Add(Panel("WENT_KANALY", "Kanały", Button("Kanał prostokątny", "KANALP"), Button("Kanał okrągły", "KANALO")));
        tab.Panels.Add(Panel(
            "WENT_KSZTALT",
            "Kształtki",
            Button("Kolano", "KOLANO"),
            Button("Trójnik", "TROJNIK"),
            Button("Redukcja", "REDUKCJA"),
            Button("Zaślepka", "ZASLEPKA")));
        tab.Panels.Add(Panel(
            "WENT_ZEST",
            "Zestawienie",
            Button("Zestawienie", "ZESTAWIENIE"),
            Button("Tabela", "ZESTTAB"),
            Button("Eksport CSV", "WENTCSV")));
        tab.Panels.Add(Panel(
            "WENT_PROJEKT",
            "Projekt",
            Button("Katalog", "WENTKATALOG"),
            Button("Ścieżka okrągła", "SR"),
            Button("Ścieżka prostokątna", "PR"),
            Button("Edycja", "EDYCJA"),
            Button("Oblicz", "OBLICZ")));
        return true;
    }

    private static RibbonPanel Panel(string id, string title, params RibbonButton[] buttons)
    {
        var source = new RibbonPanelSource
        {
            Title = title,
            Id = id
        };
        foreach (var button in buttons)
            source.Items.Add(button);
        return new RibbonPanel { Source = source };
    }

    private static RibbonButton Button(string text, string command)
    {
        var macro = command.EndsWith(" ", StringComparison.Ordinal) ? command : command + " ";
        return new RibbonButton
        {
            Text = text,
            ShowText = true,
            ShowImage = false,
            Size = RibbonItemSize.Large,
            Orientation = Orientation.Vertical,
            CommandParameter = macro,
            CommandHandler = new AcadRibbonCommand(macro),
            Id = "WENT_BTN_" + command.Trim()
        };
    }

    private sealed class AcadRibbonCommand : ICommand
    {
        private readonly string _command;

        public AcadRibbonCommand(string command) => _command = command;

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            var document = Application.DocumentManager.MdiActiveDocument;
            document?.SendStringToExecute(_command, true, false, false);
        }
    }
}
