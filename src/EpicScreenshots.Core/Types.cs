namespace EpicScreenshots.Core;

/// 32-bit BGRA pixels, top-down, stride = Width * 4.
public sealed record RawBitmap(int Width, int Height, byte[] Bgra)
{
    public RawBitmap Crop(PixelRect r)
    {
        var bytes = new byte[r.Width * r.Height * 4];
        for (var y = 0; y < r.Height; y++)
            Buffer.BlockCopy(Bgra, ((r.Y + y) * Width + r.X) * 4, bytes, y * r.Width * 4, r.Width * 4);
        return new RawBitmap(r.Width, r.Height, bytes);
    }
}

public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    public bool IsEmpty => Width <= 0 || Height <= 0;
    public bool Contains(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
}

/// A point in device-independent units, relative to a monitor's top-left corner.
public readonly record struct DipPoint(double X, double Y);

/// One monitor of the Frozen Screen. Bounds are physical pixels on the virtual desktop.
public sealed record MonitorShot(PixelRect Bounds, double DpiScale, RawBitmap Pixels);

/// A top-level window and its child windows (Parts), in physical pixels on the virtual desktop.
public sealed record WindowArea(PixelRect Bounds, IReadOnlyList<PixelRect> Parts);

/// A Win32 RegisterHotKey combination. Default: Print Screen, no modifiers.
public sealed record Hotkey(uint Modifiers = 0, uint VirtualKey = 0x2C);

public sealed record Settings
{
    public string? ScreenshotFolder { get; init; }
    public Hotkey CaptureHotkey { get; init; } = new();
    public bool DeleteAfterCopy { get; init; }
    /// Keep 10: after each Capture saved to the Screenshot Folder, recycle all but the newest 10 Captures there.
    public bool KeepTen { get; init; }
    /// Tool Settings: the last style chosen per Annotation kind. Missing kinds use ToolStyle's defaults.
    public IReadOnlyDictionary<AnnotationKind, ToolStyle>? ToolSettings { get; init; }
}

public static class Region
{
    /// The Window Area under a point on one monitor, in that monitor's physical pixels: the smallest part
    /// under the point in the topmost window there (or the whole window), clipped to the monitor. Null if none.
    public static PixelRect? AreaAt(MonitorShot monitor, IReadOnlyList<WindowArea> areas, DipPoint p)
    {
        var b = monitor.Bounds;
        int x = b.X + (int)Math.Floor(p.X * monitor.DpiScale), y = b.Y + (int)Math.Floor(p.Y * monitor.DpiScale);
        if (areas.FirstOrDefault(a => a.Bounds.Contains(x, y)) is not { } window) return null;
        var area = window.Parts.Where(r => r.Contains(x, y)).OrderBy(r => (long)r.Width * r.Height).FirstOrDefault(window.Bounds);
        int left = Math.Max(area.X, b.X), top = Math.Max(area.Y, b.Y);
        int right = Math.Min(area.X + area.Width, b.X + b.Width), bottom = Math.Min(area.Y + area.Height, b.Y + b.Height);
        return right <= left || bottom <= top ? null : new PixelRect(left - b.X, top - b.Y, right - left, bottom - top);
    }

    /// The Region a drag on one monitor's Frozen Screen selects, in that monitor's physical pixels.
    /// The end point is clamped to the monitor, so a Region never crosses screens.
    public static PixelRect FromDrag(MonitorShot monitor, DipPoint start, DipPoint end)
    {
        int Px(double dip, int max) => Math.Clamp((int)Math.Round(dip * monitor.DpiScale), 0, max);
        int x1 = Px(start.X, monitor.Bounds.Width), x2 = Px(end.X, monitor.Bounds.Width);
        int y1 = Px(start.Y, monitor.Bounds.Height), y2 = Px(end.Y, monitor.Bounds.Height);
        return new PixelRect(Math.Min(x1, x2), Math.Min(y1, y2), Math.Abs(x2 - x1), Math.Abs(y2 - y1));
    }
}
