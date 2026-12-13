namespace EpicScreenshots.Core;

/// Grabs every monitor at once, in physical pixels.
public interface IScreenGrabber
{
    IReadOnlyList<MonitorShot> GrabAll();

    /// The visible windows, topmost first, each with its visible child windows. Read right after GrabAll.
    IReadOnlyList<WindowArea> WindowAreas();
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
    /// Full paths and last-write times of the .png files directly in a folder.
    IReadOnlyList<(string Path, DateTime Modified)> PngFiles(string folder);
    /// Moves a file to the Recycle Bin. Throws IOException, UnauthorizedAccessException or OperationCanceledException when it can't.
    void Recycle(string path);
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

/// Flattens a Capture and its Annotations at the Capture's pixel resolution.
public interface IRenderer
{
    RawBitmap Flatten(RawBitmap capture, IReadOnlyList<Annotation> annotations);
    /// Size of a Text Box with this text, in Capture pixels.
    (double Width, double Height) MeasureText(string text, ToolStyle style);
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
    /// The Annotations and tool state changed; called after every Editor change.
    void UpdateEditor(EditorState state);

    /// A short note after a finishing action, such as "Copied 1040 × 600".
    void ShowNote(string message);
}

public sealed record EditorState(
    IReadOnlyList<Annotation> Annotations, Annotation? Selected, AnnotationKind Tool, ToolStyle Style, Annotation? EditingText);
