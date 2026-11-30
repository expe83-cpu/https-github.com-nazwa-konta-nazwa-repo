using System;
using System.IO;
using System.Text.Json;
using Wentylacja.Core.Settings;

namespace Wentylacja.Ui;

internal static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static DuctSettings Current { get; set; } = DuctSettings.CreateDefault();

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Wentylacja",
        "ustawienia.json");

    public static void Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return;
            var loaded = JsonSerializer.Deserialize<DuctSettings>(File.ReadAllText(FilePath), JsonOptions);
            if (loaded != null)
                Current = loaded;
        }
        catch (System.Exception)
        {
            Current = DuctSettings.CreateDefault();
        }
    }

    public static void Replace(DuctSettings settings)
    {
        Current = settings;
        Save();
    }

    public static void Save()
    {
        try
        {
            var directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, JsonOptions));
        }
        catch (System.Exception)
        {
            // Brak zapisu nie może przerwać rysowania.
        }
    }
}
