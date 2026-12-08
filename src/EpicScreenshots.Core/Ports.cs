namespace EpicScreenshots.Core;

/// Grabs every monitor at once, in physical pixels.
public interface IScreenGrabber
{
    IReadOnlyList<MonitorShot> GrabAll();
}

public interface IClipboard
{
    void SetImage(RawBitmap image);
}

public interface IFileStore
{
    bool DirectoryExists(string path);
    bool FileExists(string path);
    void WritePng(string path, RawBitmap image);
}

public interface ISettingsStore
{
    Settings Load();
    void Save(Settings settings);
}

public interface IPickers
{
    /// Null when cancelled.
    string? PickFolder();
    /// Null when cancelled.
    string? PickSaveFile(string suggestedName);
}

/// What the Shell shows. Calls are idempotent on the Shell side.
public interface ISessionView
{
    void ShowFrozenScreens(IReadOnlyList<MonitorShot> shots);
    void CloseFrozenScreens();
    /// Shows the Editor with this Capture, reusing an open or hidden Editor.
    void ShowEditor(RawBitmap capture);
    /// Must take the Editor off screen before returning, so the next grab doesn't contain it.
    void HideEditor();
    void CloseEditor();
}
