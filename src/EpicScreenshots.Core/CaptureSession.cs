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
    TimeProvider clock,
    IRenderer renderer)
{
    IReadOnlyList<MonitorShot>? frozen;
    IReadOnlyList<WindowArea> areas = [];
    RawBitmap? capture;
    AnnotationModel annotations = new();
    AnnotationKind tool = AnnotationKind.HighlightBox;
    (Annotation Box, int? Index)? textEdit; // a Text Box being typed into; Index is null for a new one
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
        areas = grabber.WindowAreas();
        view.ShowFrozenScreens(frozen);
    }

    /// Freezes the screens again. The current Capture survives until a new Region is dragged.
    public void Retake()
    {
        if (Editing) HotkeyPressed();
    }

    /// A finished drag on one monitor's Frozen Screen, in DIPs relative to that monitor.
    /// With instantCopy (Shift held) it is Copied right away, without the Editor.
    public void SelectRegion(int monitorIndex, DipPoint start, DipPoint end, bool instantCopy = false)
    {
        if (frozen == null) return;
        Capture(frozen[monitorIndex], Region.FromDrag(frozen[monitorIndex], start, end), instantCopy);
    }

    /// The Window Area at a point on one monitor's Frozen Screen (for the outline), in that monitor's pixels.
    public PixelRect? AreaAt(int monitorIndex, DipPoint p) =>
        frozen == null ? null : Region.AreaAt(frozen[monitorIndex], areas, p);

    /// A click or Enter on a Frozen Screen: captures the Window Area at p.
    public void SelectArea(int monitorIndex, DipPoint p, bool instantCopy = false)
    {
        if (frozen == null || AreaAt(monitorIndex, p) is not { } area) return;
        Capture(frozen[monitorIndex], area, instantCopy);
    }

    void Capture(MonitorShot monitor, PixelRect region, bool instantCopy)
    {
        if (region.IsEmpty) return;
        capture = monitor.Pixels.Crop(region);
        annotations = new();
        textEdit = null;
        frozen = null;
        view.CloseFrozenScreens();
        if (instantCopy) { Copy(); return; } // Instant Copy: Copy's rules, no Editor
        view.ShowEditor(capture);
        Changed();
    }

    /// Esc on a Frozen Screen.
    public void CancelRegion()
    {
        if (frozen == null) return;
        frozen = null;
        view.CloseFrozenScreens();
        if (capture == null) return;
        view.ShowEditor(capture); // Retake cancelled: old Capture back
        Changed();
    }

    bool Editing => capture != null && frozen == null;

    /// The tool new Annotations are drawn with; follows the kind of a selected Annotation.
    public AnnotationKind Tool => tool;

    /// The selected Annotation's style, or else the current tool's Tool Settings.
    public ToolStyle Style => annotations.SelectedAnnotation?.Style ?? StyleFor(tool);

    ToolStyle StyleFor(AnnotationKind kind) => settings.Load().ToolSettings?.GetValueOrDefault(kind) ?? new ToolStyle();

    /// How close (in Capture pixels) a press must be to an outline or handle to hit it.
    public double HitTolerance { set => annotations.Tolerance = value; }

    /// Tells the Editor what to show. The Text Box being typed into is left out of Annotations:
    /// the Editor shows it as a text field instead.
    void Changed() => view.UpdateEditor(new EditorState(
        annotations.Items.Where((_, i) => textEdit?.Index != i).ToList(),
        textEdit == null ? annotations.SelectedAnnotation : null, tool, Style, textEdit?.Box));

    bool Annotating => Editing && textEdit == null;

    public void SelectTool(AnnotationKind kind)
    {
        if (!Annotating) return;
        tool = kind;
        annotations.Deselect();
        Changed();
    }

    /// Sets the current tool's Tool Settings and restyles the selected Annotation, if any.
    public void SetStyle(ToolStyle style)
    {
        if (!Annotating) return;
        var all = new Dictionary<AnnotationKind, ToolStyle>(settings.Load().ToolSettings ?? new Dictionary<AnnotationKind, ToolStyle>())
        {
            [tool] = style,
        };
        settings.Save(settings.Load() with { ToolSettings = all });
        if (annotations.Selected is { } i) annotations.Set(i, Fit(annotations.Items[i] with { Style = style }));
        Changed();
    }

    /// A Text Box's bounds follow its text and font size; a Number Badge's circle follows its size, around the same center.
    Annotation Fit(Annotation a)
    {
        if (a.Kind == AnnotationKind.NumberBadge)
        {
            double r = a.Style.FontSize * 0.75, cx = (a.Left + a.Right) / 2, cy = (a.Top + a.Bottom) / 2;
            return a with { Start = new(cx - r, cy - r), End = new(cx + r, cy + r) };
        }
        if (a.Kind != AnnotationKind.TextBox) return a;
        var (w, h) = renderer.MeasureText(a.Text, a.Style);
        return a with { End = a.Start.Offset(w, h) };
    }

    public void PointerDown(CapturePoint p)
    {
        if (!Annotating) return;
        if (tool == AnnotationKind.TextBox && annotations.HitTest(p) == null)
        {
            annotations.Deselect();
            textEdit = (new Annotation(AnnotationKind.TextBox, p, p, StyleFor(tool)), null);
        }
        else if (tool == AnnotationKind.NumberBadge && annotations.HitTest(p) == null)
        {
            // One more than the highest badge, so deleting or undoing never repeats a number by accident.
            var next = annotations.Items.Where(a => a.Kind == AnnotationKind.NumberBadge).Select(a => int.Parse(a.Text)).DefaultIfEmpty(0).Max() + 1;
            annotations.Add(Fit(new Annotation(AnnotationKind.NumberBadge, p, p, StyleFor(tool), next.ToString())));
        }
        else
        {
            annotations.PointerDown(p, tool, StyleFor(tool));
            if (annotations.SelectedAnnotation is { } a) tool = a.Kind;
        }
        Changed();
    }

    public void PointerMove(CapturePoint p) => Annotate(() => annotations.PointerMove(p));
    public void PointerUp(CapturePoint p) => Annotate(() => annotations.PointerUp(p));
    public void Delete() => Annotate(annotations.Delete);
    public void Undo() => Annotate(annotations.Undo);
    public void Redo() => Annotate(annotations.Redo);

    void Annotate(Action change)
    {
        if (!Annotating) return;
        change();
        Changed();
    }

    /// Double-click: start editing the Text Box at p, if there is one.
    public void EditText(CapturePoint p)
    {
        if (!Annotating) return;
        if (annotations.HitTest(p) is { } i && annotations.Items[i].Kind == AnnotationKind.TextBox)
        {
            textEdit = (annotations.Items[i], i);
            Changed();
        }
    }

    /// Ends typing into a Text Box. Empty text drops a new Text Box and deletes an existing one.
    public void CommitText(string text)
    {
        if (textEdit is not { } edit) return;
        var (box, index) = edit;
        textEdit = null;
        if (index is not { } i)
        {
            if (text.Length > 0) annotations.Add(Fit(box with { Text = text }));
        }
        else if (text.Length == 0) annotations.Remove(i);
        else annotations.Set(i, Fit(box with { Text = text }));
        Changed();
    }

    RawBitmap Output() => renderer.Flatten(capture!, annotations.Items);

    public void Copy()
    {
        if (!Editing) return;
        var output = Output();
        clipboard.SetImage(output);
        // The clipboard already holds the Capture, so a cancelled folder prompt loses nothing.
        if (!settings.Load().DeleteAfterCopy) WriteToScreenshotFolder(output);
        Finish($"Copied {output.Width} × {output.Height}");
    }

    public void Save()
    {
        if (!Editing) return;
        var output = Output();
        if (WriteToScreenshotFolder(output)) Finish($"Saved {output.Width} × {output.Height}");
    }

    public void SaveAs()
    {
        if (!Editing) return;
        var path = Prompt(() => pickers.PickSaveFile(FileName() + ".png"));
        if (path == null) return;
        var output = Output();
        files.WritePng(path, output);
        Finish($"Saved {output.Width} × {output.Height}");
    }

    /// The Editor's X.
    public void Discard()
    {
        if (Editing) Finish();
    }

    void Finish(string? note = null)
    {
        capture = null;
        view.CloseEditor();
        if (note != null) view.ShowNote(note);
    }

    string FileName() => clock.GetLocalNow().ToString("yyyy-MM-dd_HH-mm-ss");

    /// False when the folder is gone and the user cancelled choosing a new one.
    bool WriteToScreenshotFolder(RawBitmap output)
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
        files.WritePng(path, output);
        if (settings.Load().KeepTen) KeepNewest(folder, 10);
        return true;
    }

    // "2026-12-08_14-30-05.png" or "2026-12-08_14-30-05 (2).png": the names FileName() makes, and nothing else.
    static readonly System.Text.RegularExpressions.Regex OwnName =
        new(@"^(\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2})(?: \((\d+)\))?\.png$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// Keep 10: recycles all but the newest Captures EpicScreenshots named, oldest first. Other files stay.
    void KeepNewest(string folder, int count)
    {
        var own = files.PngFiles(folder)
            .Select(path => (path, m: OwnName.Match(Path.GetFileName(path))))
            .Where(f => f.m.Success)
            .OrderBy(f => f.m.Groups[1].Value, StringComparer.Ordinal)
            .ThenBy(f => f.m.Groups[2].Success ? int.Parse(f.m.Groups[2].Value) : 1)
            .Select(f => f.path)
            .ToList();
        foreach (var path in own.Take(own.Count - count)) files.Recycle(path);
    }
}
