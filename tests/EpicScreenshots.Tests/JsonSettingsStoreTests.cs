using EpicScreenshots.Core;

namespace EpicScreenshots.Tests;

public class JsonSettingsStoreTests : IDisposable
{
    readonly string dir = Path.Combine(Path.GetTempPath(), "EpicScreenshotsTests", Guid.NewGuid().ToString("N"));
    string FilePath => Path.Combine(dir, "settings.json");

    [Fact]
    public void No_file_gives_defaults()
    {
        var loaded = new JsonSettingsStore(FilePath).Load();

        Assert.Null(loaded.ScreenshotFolder);
        Assert.False(loaded.DeleteAfterCopy);
        Assert.Equal(new Hotkey(0, 0x2C), loaded.CaptureHotkey);
    }

    [Fact]
    public void Saved_settings_survive_a_restart()
    {
        var saved = new Settings { ScreenshotFolder = @"D:\Pics", DeleteAfterCopy = true, CaptureHotkey = new Hotkey(2, 0x53) };
        new JsonSettingsStore(FilePath).Save(saved);

        Assert.Equal(saved, new JsonSettingsStore(FilePath).Load());
    }

    [Fact]
    public void A_corrupt_file_gives_defaults()
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(FilePath, "{ not json");

        Assert.Null(new JsonSettingsStore(FilePath).Load().ScreenshotFolder);
    }

    public void Dispose()
    {
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
    }
}
