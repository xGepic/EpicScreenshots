namespace EpicScreenshots.Core;

/// The Annotations on one Capture: pointer gestures (draw, select, move, resize), delete and undo/redo.
/// Every finished change is one undo step.
sealed class AnnotationModel
{
    List<Annotation> items = [];
    readonly Stack<List<Annotation>> undo = new(), redo = new();
    Gesture? gesture;

    abstract record Gesture(CapturePoint From, List<Annotation> Before);
    sealed record Creating(CapturePoint From, List<Annotation> Before) : Gesture(From, Before);
    sealed record Moving(CapturePoint From, List<Annotation> Before, int Index, Annotation Original) : Gesture(From, Before);
    sealed record Resizing(CapturePoint From, List<Annotation> Before, int Index, Annotation Original, int Handle) : Gesture(From, Before);

    public IReadOnlyList<Annotation> Items => items;
    public int? Selected { get; private set; }

    /// How close (in Capture pixels) a press must be to an outline or handle to hit it.
    public double Tolerance { get; set; } = 6;

    public void PointerDown(CapturePoint p, AnnotationKind tool, ToolStyle style)
    {
        if (Selected is { } s && HandleAt(items[s], p) is { } h)
        {
            gesture = new Resizing(p, items, s, items[s], h);
            return;
        }
        var hit = HitTest(p);
        if (hit is { } i)
        {
            Selected = i;
            gesture = new Moving(p, items, i, items[i]);
            return;
        }
        Selected = null;
        gesture = new Creating(p, items);
        items = [.. items, new Annotation(tool, p, p, style)];
    }

    public void PointerMove(CapturePoint p)
    {
        switch (gesture)
        {
            case Creating:
                Replace(items.Count - 1, items[^1] with { End = p });
                break;
            case Moving m:
                Replace(m.Index, m.Original with
                {
                    Start = m.Original.Start.Offset(p.X - m.From.X, p.Y - m.From.Y),
                    End = m.Original.End.Offset(p.X - m.From.X, p.Y - m.From.Y),
                });
                break;
            case Resizing r:
                Replace(r.Index, MoveHandle(r.Original, r.Handle, p));
                break;
        }
    }

    int? HandleAt(Annotation a, CapturePoint p)
    {
        var handles = a.Handles;
        for (var i = 0; i < handles.Length; i++)
            if (Math.Abs(handles[i].X - p.X) <= Tolerance && Math.Abs(handles[i].Y - p.Y) <= Tolerance) return i;
        return null;
    }

    static Annotation MoveHandle(Annotation a, int handle, CapturePoint p) => a.Kind == AnnotationKind.Arrow
        ? (handle == 0 ? a with { Start = p } : a with { End = p })
        : a with { Start = a.Handles[(handle + 2) % 4], End = p }; // the opposite corner stays put

    public Annotation? SelectedAnnotation => Selected is { } s ? items[s] : null;

    public void Deselect() => Selected = null;

    /// Adds a finished Annotation and selects it.
    public void Add(Annotation a)
    {
        var before = items;
        items = [.. items, a];
        Selected = items.Count - 1;
        Commit(before);
    }

    public void Set(int index, Annotation a)
    {
        if (gesture != null || items[index] == a) return;
        var before = items;
        Replace(index, a);
        Commit(before);
    }

    public void Remove(int index)
    {
        if (gesture != null) return;
        var before = items;
        items = [.. items.Where((_, i) => i != index)];
        Selected = null;
        Commit(before);
    }

    public void Delete()
    {
        if (Selected is { } s) Remove(s);
    }

    public void Undo() => Step(undo, redo);
    public void Redo() => Step(redo, undo);

    void Step(Stack<List<Annotation>> from, Stack<List<Annotation>> to)
    {
        if (gesture != null || from.Count == 0) return;
        to.Push(items);
        items = from.Pop();
        Selected = null;
    }

    public void PointerUp(CapturePoint p)
    {
        if (gesture == null) return;
        PointerMove(p);
        var g = gesture;
        gesture = null;
        if (g is Creating)
        {
            var a = items[^1];
            if (a.Right - a.Left < 3 && a.Bottom - a.Top < 3) { items = g.Before; return; } // a click, not a drag
            Selected = items.Count - 1;
        }
        if (items.SequenceEqual(g.Before)) items = g.Before; // a click to select changes nothing
        else Commit(g.Before);
    }

    static double DistanceToSegment(CapturePoint p, CapturePoint a, CapturePoint b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, len2 = dx * dx + dy * dy;
        var k = len2 == 0 ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / len2, 0, 1);
        return Math.Sqrt(Math.Pow(p.X - a.X - k * dx, 2) + Math.Pow(p.Y - a.Y - k * dy, 2));
    }

    void Replace(int index, Annotation a)
    {
        var copy = new List<Annotation>(items) { [index] = a };
        items = copy;
    }

    void Commit(List<Annotation> before)
    {
        undo.Push(before);
        redo.Clear();
    }

    /// The topmost Annotation at p.
    public int? HitTest(CapturePoint p)
    {
        for (var i = items.Count - 1; i >= 0; i--)
            if (Hits(items[i], p)) return i;
        return null;
    }

    bool Hits(Annotation a, CapturePoint p)
    {
        var t = Tolerance;
        bool Inside(double inset) => p.X >= a.Left + inset && p.X <= a.Right - inset && p.Y >= a.Top + inset && p.Y <= a.Bottom - inset;
        return a.Kind switch
        {
            // An unfilled Highlight Box is hit on its outline only, so a new box can be drawn inside it.
            AnnotationKind.HighlightBox when !a.Style.Fill => Inside(-t) && !Inside(a.Style.Thickness + t),
            AnnotationKind.Spotlight => Inside(-t) && !Inside(t), // its edge, so other Annotations can be drawn inside
            AnnotationKind.Arrow => DistanceToSegment(p, a.Start, a.End) <= a.Style.Thickness / 2 + t,
            _ => Inside(-t),
        };
    }
}
