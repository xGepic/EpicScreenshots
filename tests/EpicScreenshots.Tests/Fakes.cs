using EpicScreenshots.Core;

namespace EpicScreenshots.Tests;

/// Every pixel encodes its monitor and position, so any crop can be checked exactly.
static class Pattern
{
    public static RawBitmap Monitor(int monitor, int width, int height)
    {
        var bmp = new RawBitmap(width, height, new byte[width * height * 4]);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var i = (y * width + x) * 4;
                bmp.Bgra[i] = (byte)x;
                bmp.Bgra[i + 1] = (byte)y;
                bmp.Bgra[i + 2] = (byte)(monitor * 50 + x / 256 + y / 256 * 8);
                bmp.Bgra[i + 3] = 255;
            }
        return bmp;
    }

    public static (byte B, byte G, byte R) At(RawBitmap bmp, int x, int y)
    {
        var i = (y * bmp.Width + x) * 4;
        return (bmp.Bgra[i], bmp.Bgra[i + 1], bmp.Bgra[i + 2]);
    }
}

class FakeScreenGrabber(params MonitorShot[] shots) : IScreenGrabber
{
    public MonitorShot[] Shots { get; } = shots;
    public int Grabs { get; private set; }
    public Func<bool>? EditorVisible { get; set; }
    public List<bool> EditorVisibleAtGrab { get; } = [];

    /// Topmost first, as the real grabber reports them.
    public List<WindowArea> Areas { get; } = [];
    public IReadOnlyList<WindowArea> WindowAreas() => Areas;

    public IReadOnlyList<MonitorShot> GrabAll()
    {
        Grabs++;
        if (EditorVisible != null) EditorVisibleAtGrab.Add(EditorVisible());
        return Shots;
    }
}

class FakeClipboard : IClipboard
{
    public List<RawBitmap> Images { get; } = [];
    public void SetImage(RawBitmap image) => Images.Add(image);
}

class FakeFileStore : IFileStore
{
    public HashSet<string> Folders { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, RawBitmap> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool DirectoryExists(string path) => Folders.Contains(path);
    public bool FileExists(string path) => Files.ContainsKey(path);
    /// Last-write times; a file written without one counts as written at DateTime.MinValue.
    public Dictionary<string, DateTime> Modified { get; } = new(StringComparer.OrdinalIgnoreCase);
    public void WritePng(string path, RawBitmap image) => Files[path] = image;
    public List<string> Recycled { get; } = [];
    /// Recycling these throws, like a file open in another app.
    public HashSet<string> Locked { get; } = new(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyList<(string Path, DateTime Modified)> PngFiles(string folder) => Files.Keys
        .Where(p => string.Equals(Path.GetDirectoryName(p), folder, StringComparison.OrdinalIgnoreCase) && p.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        .Select(p => (p, Modified.GetValueOrDefault(p)))
        .ToList();
    public void Recycle(string path)
    {
        if (Locked.Contains(path)) throw new IOException($"{path} is in use.");
        Files.Remove(path);
        Recycled.Add(path);
    }
}

class FakeSettingsStore : ISettingsStore
{
    public Settings Stored { get; set; } = new();
    public Settings Load() => Stored;
    public void Save(Settings settings) => Stored = settings;
}

class FakePickers : IPickers
{
    public Queue<string?> FolderAnswers { get; } = new();
    public Queue<string?> SaveFileAnswers { get; } = new();
    public int FolderPrompts { get; private set; }
    public List<string> SuggestedNames { get; } = [];
    /// Runs while a picker is open, like a hotkey arriving during a modal dialog.
    public Action? WhilePrompting { get; set; }

    public string? PickFolder() { FolderPrompts++; WhilePrompting?.Invoke(); return FolderAnswers.Dequeue(); }
    public string? PickSaveFile(string suggestedName) { SuggestedNames.Add(suggestedName); WhilePrompting?.Invoke(); return SaveFileAnswers.Dequeue(); }
}

class FakeView : ISessionView
{
    public bool FrozenScreensOpen { get; private set; }
    public bool EditorVisible { get; private set; }
    public int EditorOpens { get; private set; }

    public void ShowFrozenScreens(IReadOnlyList<MonitorShot> shots) => FrozenScreensOpen = true;
    public void CloseFrozenScreens() => FrozenScreensOpen = false;
    public void ShowEditor(RawBitmap capture) { EditorOpens++; EditorVisible = true; }
    public void HideEditor() => EditorVisible = false;
    public void CloseEditor() => EditorVisible = false;
    public EditorState? State { get; private set; }
    public void UpdateEditor(EditorState state) => State = state;
    public List<string> Notes { get; } = [];
    public void ShowNote(string message) => Notes.Add(message);
}

class FakeClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
