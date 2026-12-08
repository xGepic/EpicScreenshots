namespace EpicScreenshots.Core;

/// Owns the flow from a Capture request to a finished Capture. No UI types: the Shell
/// forwards user input here and renders whatever the session asks of ISessionView.
public sealed class CaptureSession(
    IScreenGrabber grabber,
    IClipboard clipboard,
    IFileStore files,
    ISettingsStore settings,
    IPickers pickers,
    ISessionView view,
    TimeProvider clock)
{
    IReadOnlyList<MonitorShot>? frozen;
    RawBitmap? capture;
    bool prompting; // a modal picker is open; the hotkey still arrives on the UI thread

    /// False when the user cancelled choosing a Screenshot Folder: the app must exit.
    public bool Start()
    {
        return settings.Load().ScreenshotFolder != null || AskForScreenshotFolder() != null;
    }

    /// Stores and returns the chosen folder; null when cancelled.
    string? AskForScreenshotFolder()
    {
        var folder = Prompt(pickers.PickFolder);
        if (folder != null) settings.Save(settings.Load() with { ScreenshotFolder = folder });
        return folder;
    }

    string? Prompt(Func<string?> picker)
    {
        prompting = true;
        try { return picker(); }
        finally { prompting = false; }
    }

    /// The Capture Hotkey. While the Editor is open it is a Retake, so there is only ever one Editor.
    public void HotkeyPressed()
    {
        if (frozen != null || prompting) return;
        if (capture != null) view.HideEditor();
        frozen = grabber.GrabAll();
        view.ShowFrozenScreens(frozen);
    }

    /// Freezes the screens again. The current Capture survives until a new Region is dragged.
    public void Retake()
    {
        if (Editing) HotkeyPressed();
    }

    /// A finished drag on one monitor's Frozen Screen, in DIPs relative to that monitor.
    public void SelectRegion(int monitorIndex, DipPoint start, DipPoint end)
    {
        if (frozen == null) return;
        var monitor = frozen[monitorIndex];
        var region = Region.FromDrag(monitor, start, end);
        if (region.IsEmpty) return;
        capture = monitor.Pixels.Crop(region);
        frozen = null;
        view.CloseFrozenScreens();
        view.ShowEditor(capture);
    }

    /// Esc on a Frozen Screen.
    public void CancelRegion()
    {
        if (frozen == null) return;
        frozen = null;
        view.CloseFrozenScreens();
        if (capture != null) view.ShowEditor(capture); // Retake cancelled: old Capture back
    }

    bool Editing => capture != null && frozen == null;

    public void Copy()
    {
        if (!Editing) return;
        clipboard.SetImage(capture!);
        // The clipboard already holds the Capture, so a cancelled folder prompt loses nothing.
        if (!settings.Load().DeleteAfterCopy) WriteToScreenshotFolder();
        Finish();
    }

    public void Save()
    {
        if (Editing && WriteToScreenshotFolder()) Finish();
    }

    public void SaveAs()
    {
        if (!Editing) return;
        var path = Prompt(() => pickers.PickSaveFile(FileName() + ".png"));
        if (path == null) return;
        files.WritePng(path, capture!);
        Finish();
    }

    /// The Editor's X.
    public void Discard()
    {
        if (Editing) Finish();
    }

    void Finish()
    {
        capture = null;
        view.CloseEditor();
    }

    string FileName() => clock.GetLocalNow().ToString("yyyy-MM-dd_HH-mm-ss");

    /// False when the folder is gone and the user cancelled choosing a new one.
    bool WriteToScreenshotFolder()
    {
        var folder = settings.Load().ScreenshotFolder;
        if (folder == null || !files.DirectoryExists(folder))
        {
            folder = AskForScreenshotFolder();
            if (folder == null) return false;
        }
        var name = FileName();
        var path = Path.Combine(folder, name + ".png");
        for (var n = 2; files.FileExists(path); n++)
            path = Path.Combine(folder, $"{name} ({n}).png");
        files.WritePng(path, capture!);
        return true;
    }
}
