using System;
using System.IO;
using Wentylacja.Core.Settings;

namespace Wentylacja.Ui;

internal static class SettingsStore
{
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
            if (SettingsJson.TryDeserialize(File.ReadAllText(FilePath), out var loaded))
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
            File.WriteAllText(FilePath, SettingsJson.Serialize(Current));
        }
        catch (System.Exception)
        {
            // Brak zapisu nie może przerwać rysowania.
        }
    }
}
