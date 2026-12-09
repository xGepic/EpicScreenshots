using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EpicScreenshots.Core;

namespace EpicScreenshots.Rendering;

public static class Bitmaps
{
    public static BitmapSource ToBitmapSource(this RawBitmap bmp)
    {
        var source = BitmapSource.Create(bmp.Width, bmp.Height, 96, 96, PixelFormats.Bgra32, null, bmp.Bgra, bmp.Width * 4);
        source.Freeze();
        return source;
    }
}

/// Draws in Capture pixels (1 unit = 1 pixel). The Editor shows Build's Drawing live;
/// Flatten rasterizes the same Drawing, so what you see is what you Copy.
public sealed class WpfRenderer : IRenderer
{
    // Blurred once per Capture, then every Blur Box shows its part of it.
    readonly ConditionalWeakTable<RawBitmap, BitmapSource> blurred = new();

    public RawBitmap Flatten(RawBitmap capture, IReadOnlyList<Annotation> annotations)
    {
        if (annotations.Count == 0) return capture;
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen()) dc.DrawDrawing(Build(capture, annotations));
        var target = new RenderTargetBitmap(capture.Width, capture.Height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        var bytes = new byte[capture.Width * capture.Height * 4];
        target.CopyPixels(bytes, capture.Width * 4, 0); // opaque, so premultiplied == straight
        return new RawBitmap(capture.Width, capture.Height, bytes);
    }

    public (double Width, double Height) MeasureText(string text, ToolStyle style)
    {
        var f = Format(text, style);
        var pad = Padding(style);
        return (Math.Ceiling(f.WidthIncludingTrailingWhitespace + 2 * pad), Math.Ceiling(f.Height + 2 * pad));
    }

    public static readonly FontFamily TextFont = new("Segoe UI");
    static readonly Typeface Font = new(TextFont, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    public static double Padding(ToolStyle s) => Math.Round(s.FontSize / 4);

    /// Text Box fill: black or white, whichever contrasts with the text color.
    public static Color TextFill(uint textColor)
    {
        var c = ColorOf(textColor);
        return 0.299 * c.R + 0.587 * c.G + 0.114 * c.B > 140 ? Color.FromArgb(0xE0, 0, 0, 0) : Color.FromArgb(0xE0, 255, 255, 255);
    }

    static FormattedText Format(string text, ToolStyle s) => new(text, System.Globalization.CultureInfo.CurrentUICulture,
        FlowDirection.LeftToRight, Font, s.FontSize, new SolidColorBrush(ColorOf(s.Color)), pixelsPerDip: 1);

    static void DrawText(DrawingContext dc, Annotation a)
    {
        if (a.Style.Fill)
            dc.DrawRectangle(new SolidColorBrush(TextFill(a.Style.Color)), null, new Rect(a.Left, a.Top, a.Right - a.Left, a.Bottom - a.Top));
        var pad = Padding(a.Style);
        dc.DrawText(Format(a.Text, a.Style), new Point(a.Start.X + pad, a.Start.Y + pad));
    }

    public Drawing Build(RawBitmap capture, IReadOnlyList<Annotation> annotations)
    {
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawImage(capture.ToBitmapSource(), new Rect(0, 0, capture.Width, capture.Height));
            var dim = Dim(capture, annotations);
            if (dim != null) dc.DrawGeometry(DimBrush, null, dim);
            foreach (var a in annotations)
                if (a.Kind == AnnotationKind.BlurBox) DrawBlurBox(dc, a, capture, dim);
                else if (a.Kind != AnnotationKind.Spotlight) Draw(dc, a);
        }
        group.ClipGeometry = new RectangleGeometry(new Rect(0, 0, capture.Width, capture.Height)); // bounds = the Capture
        group.Freeze();
        return group;
    }

    public static Color ColorOf(uint argb) => Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

    static void Draw(DrawingContext dc, Annotation a)
    {
        switch (a.Kind)
        {
            case AnnotationKind.Arrow: DrawArrow(dc, a); break;
            case AnnotationKind.TextBox: DrawText(dc, a); break;
            case AnnotationKind.NumberBadge: DrawNumberBadge(dc, a); break;
            default: DrawHighlightBox(dc, a); break;
        }
    }

    static readonly Brush DimBrush = new SolidColorBrush(Color.FromArgb(0x8C, 0, 0, 0)); // 55% black

    /// Spotlights: the Capture minus all of them, dimmed right above the Capture so other Annotations stay bright.
    static Geometry? Dim(RawBitmap capture, IReadOnlyList<Annotation> annotations)
    {
        Geometry? lit = null;
        foreach (var a in annotations.Where(a => a.Kind == AnnotationKind.Spotlight))
        {
            var r = new RectangleGeometry(new Rect(a.Left, a.Top, a.Right - a.Left, a.Bottom - a.Top));
            lit = lit == null ? r : new CombinedGeometry(GeometryCombineMode.Union, lit, r);
        }
        return lit == null ? null
            : new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(0, 0, capture.Width, capture.Height)), lit);
    }

    void DrawBlurBox(DrawingContext dc, Annotation a, RawBitmap capture, Geometry? dim)
    {
        var source = blurred.GetValue(capture, c => Blur.Strong(c).ToBitmapSource());
        dc.PushClip(new RectangleGeometry(new Rect(a.Left, a.Top, a.Right - a.Left, a.Bottom - a.Top)));
        dc.DrawImage(source, new Rect(0, 0, capture.Width, capture.Height));
        if (dim != null) dc.DrawGeometry(DimBrush, null, dim); // it replaces Capture pixels, so it takes the dim too
        dc.Pop();
    }

    static readonly Typeface BadgeFont = new(TextFont, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    /// A filled circle with its number centered, in black or white, whichever contrasts with the color.
    static void DrawNumberBadge(DrawingContext dc, Annotation a)
    {
        var color = ColorOf(a.Style.Color);
        var center = new Point((a.Left + a.Right) / 2, (a.Top + a.Bottom) / 2);
        double r = (a.Right - a.Left) / 2;
        dc.DrawEllipse(new SolidColorBrush(color), null, center, r, r);
        var ink = 0.299 * color.R + 0.587 * color.G + 0.114 * color.B > 160 ? Brushes.Black : Brushes.White;
        var text = new FormattedText(a.Text, System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            BadgeFont, a.Style.FontSize * (a.Text.Length > 2 ? 0.6 : 0.8), ink, pixelsPerDip: 1);
        dc.DrawText(text, new Point(center.X - text.Width / 2, center.Y - text.Height / 2));
    }

    static void DrawArrow(DrawingContext dc, Annotation a)
    {
        var brush = new SolidColorBrush(ColorOf(a.Style.Color));
        var t = a.Style.Thickness;
        Point start = new(a.Start.X, a.Start.Y), end = new(a.End.X, a.End.Y);
        var v = end - start;
        if (v.Length < 1) return;
        v.Normalize();
        var normal = new Vector(-v.Y, v.X);
        double length = Math.Min(4 * t + 8, (end - start).Length), halfWidth = 2 * t + 4;
        var headBase = end - v * length;
        dc.DrawLine(new Pen(brush, t), start, headBase + v * 1); // overlap the head so no seam shows
        var head = new StreamGeometry();
        using (var g = head.Open())
        {
            g.BeginFigure(end, isFilled: true, isClosed: true);
            g.LineTo(headBase + normal * halfWidth, true, false);
            g.LineTo(headBase - normal * halfWidth, true, false);
        }
        dc.DrawGeometry(brush, null, head);
    }

    static void DrawHighlightBox(DrawingContext dc, Annotation a)
    {
        var color = ColorOf(a.Style.Color);
        var t = a.Style.Thickness;
        // Outline drawn inside the box's bounds.
        var rect = new Rect(a.Left + t / 2, a.Top + t / 2, Math.Max(0, a.Right - a.Left - t), Math.Max(0, a.Bottom - a.Top - t));
        var fill = a.Style.Fill ? new SolidColorBrush(Color.FromArgb(0x40, color.R, color.G, color.B)) : null;
        var radius = a.Style.Rounded ? t * 2 + 4 : 0;
        dc.DrawRoundedRectangle(fill, new Pen(new SolidColorBrush(color), t), rect, radius, radius);
    }
}
