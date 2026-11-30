using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Wentylacja.Core.Geometry;
using Wentylacja.Core.Model;
using Wentylacja.Core.Settings;
using Wentylacja.Core.Sizing;
using Wentylacja.Core.Systems;
using Wentylacja.Ui;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace Wentylacja.Commands;

internal static class CommandSupport
{
    public const string HelpText =
        "\nPolecenia Wentylacja:" +
        "\n  WENT         paleta ustawień" +
        "\n  WENTPOMOC    ta lista" +
        "\n  KANAL        ciąg kanału według kształtu z palety" +
        "\n  KANALP       ciąg prostokątny (szerokość x wysokość, mm)" +
        "\n  KANALO       ciąg okrągły (średnica, mm)" +
        "\n  KOLANO       kolano 90° lub 45°" +
        "\n  TROJNIK      trójnik / odgałęzienie" +
        "\n  REDUKCJA     redukcja lub przejście prostokąt–koło" +
        "\n  ZASLEPKA     zaślepka" +
        "\n  ZESTAWIENIE  zestawienie długości i powierzchni" +
        "\n  WENTCSV      eksport zestawienia do CSV (średnik, UTF-8)" +
        "\n  WENTWAR      utwórz warstwy bieżącego systemu" +
        "\n  WENTKATALOG  katalog elementów (wstawianie)" +
        "\n  WSTAW        wstaw element z katalogu, jig kursora" +
        "\n  SR / PR      projektowanie po ścieżce, okrągła / prostokątna" +
        "\n  OPISPRZESUN  przesuń opis" +
        "\n  OPISZAMROZ   zamroź opisy" +
        "\n  OPISODMROZ   odblokuj opisy" +
        "\n  EDYCJA       zmień element" +
        "\n  EDYCJAGRUPA  zmiana grupowa, w tym liczenie w zestawieniu" +
        "\n  DOPASUJ      dopasuj kanał do kształtki" +
        "\n  ELEMENTWLASNY  geometria użytkownika jako element" +
        "\n  OBLICZ       straty ciśnienia sieci" +
        "\n  SPRAWDZ      strata elementu i narastająco" +
        "\n  ZESTTAB      tabela zestawienia w rysunku" +
        "\nSłowa w trakcie rysowania (bez polskich znaków): Szerokosc, System, Przeplyw, Promien, Os, Etykiety." +
        "\nJednostka rysunku (mm, cm, m) jest na palecie. Wymiary wpisuje się zawsze w milimetrach.\n";

    public static void Run(Action<Document, Editor> body)
    {
        var document = AcadApp.DocumentManager.MdiActiveDocument;
        if (document == null)
            return;
        try
        {
            body(document, document.Editor);
            SettingsStore.Save();
            PaletteHost.RefreshIfOpen();
        }
        catch (System.Exception exception)
        {
            document.Editor.WriteMessage("\nWentylacja: " + exception.Message);
        }
    }

    public static string Summary(DuctSettings settings)
    {
        var size = settings.Shape == DuctShape.Round
            ? "Ø" + NumberText.Flexible(settings.DiameterMm)
            : NumberText.Flexible(settings.WidthMm) + "x" + NumberText.Flexible(settings.HeightMm);
        var flow = settings.AirflowM3h is > 0 ? NumberText.Flexible(settings.AirflowM3h.Value) + " m³/h" : "brak przepływu";
        return $"Bieżące: {size} mm, {settings.SystemTag} ({SystemPresets.PolishName(settings.SystemKind)}), {flow}, R={NumberText.Flexible(settings.ElbowRadiusMm)} mm, oś={(settings.DrawCenterline ? "tak" : "nie")}.";
    }

    public static bool TryPickPolyline(Editor editor, DuctSettings settings, out List<Point3d> points)
    {
        points = new List<Point3d>();
        var first = new PromptPointOptions(string.Empty) { AllowNone = false };
        first.Keywords.Add("Szerokosc", "Szerokosc", "Szerokość");
        first.Keywords.Add("System", "System", "System");
        first.Keywords.Add("Przeplyw", "Przeplyw", "Przepływ");
        first.Keywords.Add("Promien", "Promien", "Promień");
        first.Keywords.Add("Os", "Os", "Oś");
        first.Keywords.Add("Etykiety", "Etykiety", "Etykiety");
        first.AppendKeywordsToMessage = false;

        while (true)
        {
            first.Message = "\n" + Summary(settings) + "\nPunkt początkowy lub [Szerokosc/System/Przeplyw/Promien/Os/Etykiety]: ";
            var result = editor.GetPoint(first);
            if (result.Status == PromptStatus.Keyword)
            {
                if (!ApplyKeyword(editor, settings, result.StringResult))
                    return false;
                continue;
            }

            if (result.Status != PromptStatus.OK)
                return false;
            points.Add(result.Value);
            break;
        }

        while (true)
        {
            var next = new PromptPointOptions("\nNastępny punkt lub Enter, aby zakończyć: ")
            {
                AllowNone = true,
                UseBasePoint = true,
                BasePoint = points[^1],
                UseDashedLine = true
            };
            var result = editor.GetPoint(next);
            if (result.Status == PromptStatus.None)
                break;
            if (result.Status != PromptStatus.OK)
                return false;
            points.Add(result.Value);
        }

        if (points.Count < 2)
        {
            editor.WriteMessage("\nPotrzebne są co najmniej dwa punkty.");
            return false;
        }

        return true;
    }

    public static bool TryPickTwo(Editor editor, string firstPrompt, string secondPrompt, out Point3d start, out Point3d end)
    {
        start = Point3d.Origin;
        end = Point3d.Origin;
        var first = editor.GetPoint(new PromptPointOptions("\n" + firstPrompt));
        if (first.Status != PromptStatus.OK)
            return false;
        var secondOptions = new PromptPointOptions("\n" + secondPrompt)
        {
            UseBasePoint = true,
            BasePoint = first.Value,
            UseDashedLine = true
        };
        var second = editor.GetPoint(secondOptions);
        if (second.Status != PromptStatus.OK)
            return false;
        start = first.Value;
        end = second.Value;
        return true;
    }

    public static bool TryPickThree(Editor editor, out Point3d a, out Point3d b, out Point3d c)
    {
        a = b = c = Point3d.Origin;
        if (!TryPickTwo(editor, "Początek przewodu głównego: ", "Koniec przewodu głównego: ", out a, out b))
            return false;
        var branch = new PromptPointOptions("\nKoniec odgałęzienia: ")
        {
            UseBasePoint = true,
            BasePoint = new Point3d((a.X + b.X) / 2, (a.Y + b.Y) / 2, a.Z),
            UseDashedLine = true
        };
        var result = editor.GetPoint(branch);
        if (result.Status != PromptStatus.OK)
            return false;
        c = result.Value;
        return true;
    }

    public static List<Vec2> ToPlan(IReadOnlyList<Point3d> points)
    {
        var list = new List<Vec2>(points.Count);
        foreach (var point in points)
            list.Add(new Vec2(point.X, point.Y));
        return list;
    }

    public static double PlanHalfWidth(DuctSettings settings)
    {
        var millimeters = settings.Shape == DuctShape.Round ? settings.DiameterMm : settings.WidthMm;
        return DrawingUnits.MillimetersToUnits(millimeters / 2.0, settings.DrawingUnit);
    }

    public static double ElbowRadiusUnits(DuctSettings settings) =>
        DrawingUnits.MillimetersToUnits(settings.ElbowRadiusMm, settings.DrawingUnit);

    public static void WarnNonStandardDiameter(Editor editor, DuctSettings settings)
    {
        if (settings.Shape != DuctShape.Round || RoundSizeSeries.IsStandard(settings.DiameterMm))
            return;
        editor.WriteMessage(
            $"\nUwaga: średnica {NumberText.Flexible(settings.DiameterMm)} mm jest spoza typoszeregu. Najbliższa: Ø{NumberText.Flexible(RoundSizeSeries.Nearest(settings.DiameterMm))}.");
    }

    public static bool EnsureValid(Editor editor, DuctSettings settings)
    {
        var errors = SettingsValidator.ValidateRun(settings);
        if (errors.Count == 0)
            return true;
        foreach (var error in errors)
            editor.WriteMessage("\n" + error);
        return false;
    }

    private static bool ApplyKeyword(Editor editor, DuctSettings settings, string keyword)
    {
        switch (keyword)
        {
            case "Szerokosc":
                return PromptSize(editor, settings);
            case "System":
                return PromptSystem(editor, settings);
            case "Przeplyw":
                return PromptAirflow(editor, settings);
            case "Promien":
                return PromptRadius(editor, settings);
            case "Os":
                settings.DrawCenterline = !settings.DrawCenterline;
                editor.WriteMessage(settings.DrawCenterline ? "\nOś będzie rysowana." : "\nOś ukryta. Długość i tak trafi do zestawienia.");
                return true;
            case "Etykiety":
                return PromptLabels(editor, settings);
            default:
                return true;
        }
    }

    public static bool PromptSize(Editor editor, DuctSettings settings)
    {
        if (settings.Shape == DuctShape.Round)
        {
            var current = "Ø" + NumberText.Flexible(settings.DiameterMm);
            var text = PromptString(editor, "\nŚrednica [mm]", current);
            if (text == null)
                return false;
            if (!SizeText.TryParseDiameter(text, out var diameter))
            {
                editor.WriteMessage("\nNie rozpoznano średnicy. Przykład: 250 albo Ø250.");
                return true;
            }

            settings.DiameterMm = diameter;
            return true;
        }

        var rectangular = NumberText.Flexible(settings.WidthMm) + "x" + NumberText.Flexible(settings.HeightMm);
        var value = PromptString(editor, "\nSzerokość x wysokość [mm]", rectangular);
        if (value == null)
            return false;
        if (!SizeText.TryParseRectangular(value, out var width, out var height))
        {
            editor.WriteMessage("\nNie rozpoznano wymiaru. Przykład: 400x200.");
            return true;
        }

        settings.WidthMm = width;
        settings.HeightMm = height;
        return true;
    }

    public static bool PromptSystem(Editor editor, DuctSettings settings)
    {
        var tag = PromptString(editor, "\nOznaczenie systemu", settings.SystemTag);
        if (tag == null)
            return false;
        if (!string.IsNullOrWhiteSpace(tag))
            settings.SystemTag = tag.Trim();

        var kind = new PromptKeywordOptions("\nRodzaj [Nawiew/Wywiew/Wyciag/Inne]: ") { AllowNone = true };
        kind.Keywords.Add("Nawiew");
        kind.Keywords.Add("Wywiew");
        kind.Keywords.Add("Wyciag", "Wyciag", "Wyciąg");
        kind.Keywords.Add("Inne");
        kind.Keywords.Default = settings.SystemKind switch
        {
            SystemKind.Wywiew => "Wywiew",
            SystemKind.Wyciag => "Wyciag",
            SystemKind.Inne => "Inne",
            _ => "Nawiew"
        };
        var result = editor.GetKeywords(kind);
        if (result.Status == PromptStatus.OK)
        {
            settings.SystemKind = result.StringResult switch
            {
                "Wywiew" => SystemKind.Wywiew,
                "Wyciag" => SystemKind.Wyciag,
                "Inne" => SystemKind.Inne,
                _ => SystemKind.Nawiew
            };
            settings.LayerColorAci = SystemPresets.DefaultColor(settings.SystemKind);
        }

        return result.Status is PromptStatus.OK or PromptStatus.None;
    }

    public static bool PromptAirflow(Editor editor, DuctSettings settings)
    {
        var options = new PromptDoubleOptions("\nPrzepływ [m³/h], 0 = brak: ")
        {
            AllowNegative = false,
            AllowZero = true,
            AllowNone = true,
            DefaultValue = settings.AirflowM3h ?? 0,
            UseDefaultValue = true
        };
        var result = editor.GetDouble(options);
        if (result.Status == PromptStatus.None)
            return true;
        if (result.Status != PromptStatus.OK)
            return false;
        settings.AirflowM3h = result.Value > 0 ? result.Value : null;
        return true;
    }

    public static bool PromptRadius(Editor editor, DuctSettings settings)
    {
        var options = new PromptDoubleOptions("\nPromień osi kolana [mm], 0 = ostry narożnik: ")
        {
            AllowNegative = false,
            AllowZero = true,
            AllowNone = true,
            DefaultValue = settings.ElbowRadiusMm,
            UseDefaultValue = true
        };
        var result = editor.GetDouble(options);
        if (result.Status == PromptStatus.None)
            return true;
        if (result.Status != PromptStatus.OK)
            return false;
        settings.ElbowRadiusMm = result.Value;
        return true;
    }

    private static bool PromptLabels(Editor editor, DuctSettings settings)
    {
        var options = new PromptKeywordOptions("\nEtykiety [Przeplyw/Predkosc/System]: ") { AllowNone = true };
        options.Keywords.Add("Przeplyw", "Przeplyw", "Przepływ");
        options.Keywords.Add("Predkosc", "Predkosc", "Prędkość");
        options.Keywords.Add("System");
        var result = editor.GetKeywords(options);
        if (result.Status == PromptStatus.None)
            return true;
        if (result.Status != PromptStatus.OK)
            return false;
        switch (result.StringResult)
        {
            case "Przeplyw":
                settings.LabelAirflow = !settings.LabelAirflow;
                break;
            case "Predkosc":
                settings.LabelVelocity = !settings.LabelVelocity;
                break;
            default:
                settings.LabelSystem = !settings.LabelSystem;
                break;
        }

        return true;
    }

    public static string? PromptString(Editor editor, string message, string current)
    {
        var options = new PromptStringOptions(message + " <" + current + ">: ")
        {
            AllowSpaces = true,
            DefaultValue = current,
            UseDefaultValue = true
        };
        var result = editor.GetString(options);
        if (result.Status == PromptStatus.None)
            return current;
        if (result.Status != PromptStatus.OK)
            return null;
        return string.IsNullOrWhiteSpace(result.StringResult) ? current : result.StringResult;
    }

    public static bool PromptKeywordOrDefault(Editor editor, string message, string[] globals, string current, out string chosen)
    {
        chosen = current;
        var options = new PromptKeywordOptions(message + " <" + current + ">: ") { AllowNone = true };
        foreach (var word in globals)
            options.Keywords.Add(word);
        options.Keywords.Default = current;
        var result = editor.GetKeywords(options);
        if (result.Status == PromptStatus.None)
            return true;
        if (result.Status != PromptStatus.OK)
            return false;
        chosen = result.StringResult;
        return true;
    }

    public static bool TryParseEndSize(Editor editor, DuctSettings settings)
    {
        if (settings.ReducerShape == ReducerShape.RoundRound || settings.ReducerShape == ReducerShape.RectRound)
        {
            var text = PromptString(editor, "\nŚrednica końcowa [mm]", "Ø" + NumberText.Flexible(settings.Diameter2Mm));
            if (text == null)
                return false;
            if (!SizeText.TryParseDiameter(text, out var diameter))
            {
                editor.WriteMessage("\nNie rozpoznano średnicy końcowej.");
                return false;
            }

            settings.Diameter2Mm = diameter;
            return true;
        }

        var value = PromptString(
            editor,
            "\nWymiar końcowy [mm]",
            NumberText.Flexible(settings.Width2Mm) + "x" + NumberText.Flexible(settings.Height2Mm));
        if (value == null)
            return false;
        if (!SizeText.TryParseRectangular(value, out var width, out var height))
        {
            editor.WriteMessage("\nNie rozpoznano wymiaru końcowego. Przykład: 200x100.");
            return false;
        }

        settings.Width2Mm = width;
        settings.Height2Mm = height;
        return true;
    }
}
