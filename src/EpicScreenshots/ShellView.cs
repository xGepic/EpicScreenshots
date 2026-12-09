using EpicScreenshots.Core;
using EpicScreenshots.Rendering;

namespace EpicScreenshots;

/// Turns the Capture Session's view calls into windows, and window input into session calls.
sealed class ShellView(WpfRenderer renderer) : ISessionView
{
    readonly List<FrozenScreenWindow> frozen = [];
    EditorWindow? editor;

    public CaptureSession Session { get; set; } = null!;

    public void ShowFrozenScreens(IReadOnlyList<MonitorShot> shots)
    {
        for (var i = 0; i < shots.Count; i++)
        {
            var index = i;
            frozen.Add(new FrozenScreenWindow(shots[i],
                (start, end, instant) => Session.SelectRegion(index, start, end, instant),
                p => Session.AreaAt(index, p),
                (p, instant) => Session.SelectArea(index, p, instant),
                () => Session.CancelRegion()));
        }
        frozen.ForEach(w => w.Show());
        // Activate the one under the mouse so Esc reaches it and the first click starts a drag.
        var cursor = System.Windows.Forms.Cursor.Position;
        var underCursor = Math.Max(0, shots.ToList().FindIndex(s => s.Bounds.Contains(cursor.X, cursor.Y)));
        frozen[underCursor].Activate();
    }

    public void CloseFrozenScreens()
    {
        frozen.ForEach(w => w.Close());
        frozen.Clear();
    }

    public void ShowEditor(RawBitmap capture)
    {
        if (editor == null)
        {
            editor = new EditorWindow(Session, renderer);
            var mine = editor;
            // X: the window is already closing, so forget it before Discard asks us to close it.
            mine.Closed += (_, _) => { if (editor == mine) { editor = null; Session.Discard(); } };
        }
        editor.SetCapture(capture);
        editor.Show();
        editor.Activate();
    }

    public void HideEditor()
    {
        editor?.Hide();
        Native.DwmFlush(); // wait until the hidden Editor is gone from the composed screen
    }

    public void UpdateEditor(EditorState state) => editor?.Update(state);

    NoteWindow? note;

    public void ShowNote(string message)
    {
        note?.Close();
        note = new NoteWindow(message);
        note.Closed += (_, _) => note = null;
        note.Show();
    }

    public void CloseEditor()
    {
        var w = editor;
        editor = null;
        w?.Close();
    }
}
