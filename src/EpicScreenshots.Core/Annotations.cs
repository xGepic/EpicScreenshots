namespace EpicScreenshots.Core;

public enum AnnotationKind { HighlightBox, Arrow, TextBox, BlurBox, NumberBadge, Spotlight }

/// A point in the Capture's own pixels.
public readonly record struct CapturePoint(double X, double Y)
{
    public CapturePoint Offset(double dx, double dy) => new(X + dx, Y + dy);
}

/// Tool Settings for one Annotation kind; each kind uses only the fields it needs.
/// Color is 0xAARRGGBB.
public sealed record ToolStyle(uint Color = 0xFFE53935, double Thickness = 4, bool Fill = false, bool Rounded = false, double FontSize = 24);

/// Boxes span Start..End; an Arrow points from Start to End; a Text Box's End is Start plus its measured size;
/// a Number Badge spans its circle and holds its number in Text.
public sealed record Annotation(AnnotationKind Kind, CapturePoint Start, CapturePoint End, ToolStyle Style, string Text = "")
{
    public double Left => Math.Min(Start.X, End.X);
    public double Top => Math.Min(Start.Y, End.Y);
    public double Right => Math.Max(Start.X, End.X);
    public double Bottom => Math.Max(Start.Y, End.Y);

    /// Drag points of a selected Annotation: a box's corners clockwise from top-left, an Arrow's
    /// Start and End. Text Boxes and Number Badges have none.
    public CapturePoint[] Handles => Kind switch
    {
        AnnotationKind.Arrow => [Start, End],
        AnnotationKind.TextBox or AnnotationKind.NumberBadge => [],
        _ => [new(Left, Top), new(Right, Top), new(Right, Bottom), new(Left, Bottom)],
    };
}
