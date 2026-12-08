using System.Text.Json;

namespace EpicScreenshots.Core;

public sealed class JsonSettingsStore(string filePath) : ISettingsStore
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EpicScreenshots", "settings.json");

    public Settings Load()
    {
        try
        {
            return File.Exists(filePath)
                ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(filePath), Options) ?? new()
                : new();
        }
        catch (JsonException)
        {
            return new(); // shortcut: a corrupt file means first start again; back it up if users ever hand-edit it
        }
    }

    public void Save(Settings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        var temp = filePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
        File.Move(temp, filePath, overwrite: true); // no half-written settings on a crash
    }
}
