using System.Text.RegularExpressions;

namespace EpicScreenshots.Core;

/// The user's Screenshot Folder: how Captures are named and written there, Keep 10, the Recent Captures
/// list and recycling one of them. Reads the folder and Keep 10 from settings on every call.
public sealed class ScreenshotFolder(IFileStore files, ISettingsStore settings, TimeProvider clock)
{
    string? Folder => settings.Load().ScreenshotFolder;

    /// False when no folder is set or it no longer exists; then the caller asks for a new one before Write.
    public bool Exists => Folder is { } f && files.DirectoryExists(f);

    /// A file name for a Capture taken now, without extension.
    public string FileName() => clock.GetLocalNow().ToString("yyyy-MM-dd_HH-mm-ss");

    /// Writes a Capture named by date and time, " (2)", " (3)"... on a clash, then runs Keep 10 if it is on.
    /// The folder must be set; it is not checked for existence, so a folder just picked is written to as is.
    public string Write(RawBitmap image)
    {
        var folder = Folder ?? throw new InvalidOperationException("No Screenshot Folder set.");
        var name = FileName();
        var path = Path.Combine(folder, name + ".png");
        for (var n = 2; files.FileExists(path); n++)
            path = Path.Combine(folder, $"{name} ({n}).png");
        files.WritePng(path, image);
        if (settings.Load().KeepTen) KeepNewest(folder, 10);
        return path;
    }

    /// Recent Captures: the newest PNG files in the folder by modified time, whoever named them. Empty if the folder is gone.
    public IReadOnlyList<(string Path, DateTime Modified)> Recent(int count) => Exists
        ? files.PngFiles(Folder!).OrderByDescending(f => f.Modified).Take(count).ToList()
        : [];

    /// Moves one file to the Recycle Bin. Throws IOException, UnauthorizedAccessException or OperationCanceledException when it can't.
    public void Recycle(string path) => files.Recycle(path);

    // "2026-12-08_14-30-05.png" or "2026-12-08_14-30-05 (2).png": the names FileName() makes, and nothing else.
    static readonly Regex OwnName = new(@"^(\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2})(?: \((\d+)\))?\.png$", RegexOptions.IgnoreCase);

    /// Keep 10: recycles all but the newest Captures EpicScreenshots named, oldest first. Other files stay.
    void KeepNewest(string folder, int count)
    {
        var own = files.PngFiles(folder)
            .Select(f => (f.Path, m: OwnName.Match(Path.GetFileName(f.Path))))
            .Where(f => f.m.Success)
            .OrderBy(f => f.m.Groups[1].Value, StringComparer.Ordinal)
            .ThenBy(f => f.m.Groups[2].Success ? int.Parse(f.m.Groups[2].Value) : 1)
            .Select(f => f.Path)
            .ToList();
        foreach (var path in own.Take(own.Count - count))
        {
            // The new file is already safe, so one that can't be recycled now (open elsewhere) just waits for the next save.
            try { files.Recycle(path); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException) { }
        }
    }
}
