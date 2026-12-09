using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EpicScreenshots.Core;
using EpicScreenshots.Rendering;

namespace EpicScreenshots;


sealed class GdiScreenGrabber : IScreenGrabber
{
    public IReadOnlyList<MonitorShot> GrabAll()
    {
        var monitors = new List<(PixelRect Bounds, double Scale)>();
        Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (hMon, _, _, _) =>
        {
            var info = new Native.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<Native.MONITORINFO>() };
            Native.GetMonitorInfo(hMon, ref info);
            Native.GetDpiForMonitor(hMon, 0, out var dpi, out _);
            var r = info.rcMonitor;
            monitors.Add((new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top), dpi / 96.0));
            return true;
        }, IntPtr.Zero);

        return monitors.Select(m => new MonitorShot(m.Bounds, m.Scale, Grab(m.Bounds))).ToList();
    }

    public IReadOnlyList<WindowArea> WindowAreas()
    {
        var areas = new List<WindowArea>();
        Native.EnumWindows((hwnd, _) =>
        {
            if (!Native.IsWindowVisible(hwnd) || Native.IsIconic(hwnd)) return true;
            // Cloaked: hidden by DWM (other virtual desktops, suspended apps). Click-through: overlays nobody aims at.
            if (Native.DwmGetWindowAttribute(hwnd, Native.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return true;
            if ((Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE) & Native.WS_EX_TRANSPARENT) != 0) return true;
            // The visible frame, without the invisible resize borders GetWindowRect includes.
            if (Native.DwmGetWindowAttribute(hwnd, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out Native.RECT frame, System.Runtime.InteropServices.Marshal.SizeOf<Native.RECT>()) != 0
                && !Native.GetWindowRect(hwnd, out frame)) return true;
            var bounds = Rect(frame);
            if (bounds.IsEmpty) return true;
            var parts = new List<PixelRect>();
            Native.EnumChildWindows(hwnd, (child, _) =>
            {
                if (Native.IsWindowVisible(child) && Native.GetWindowRect(child, out var r) && Intersect(Rect(r), bounds) is { IsEmpty: false } part)
                    parts.Add(part);
                return true;
            }, IntPtr.Zero);
            areas.Add(new WindowArea(bounds, parts));
            return true;
        }, IntPtr.Zero);
        return areas;
    }

    static PixelRect Rect(Native.RECT r) => new(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);

    static PixelRect Intersect(PixelRect a, PixelRect b)
    {
        int left = Math.Max(a.X, b.X), top = Math.Max(a.Y, b.Y);
        return new PixelRect(left, top, Math.Min(a.X + a.Width, b.X + b.Width) - left, Math.Min(a.Y + a.Height, b.Y + b.Height) - top);
    }

    static RawBitmap Grab(PixelRect b)
    {
        var screen = Native.GetDC(IntPtr.Zero);
        var mem = Native.CreateCompatibleDC(screen);
        var hbm = Native.CreateCompatibleBitmap(screen, b.Width, b.Height);
        var old = Native.SelectObject(mem, hbm);
        try
        {
            Native.BitBlt(mem, 0, 0, b.Width, b.Height, screen, b.X, b.Y, Native.SRCCOPY | Native.CAPTUREBLT);
            Native.SelectObject(mem, old);
            var source = new FormatConvertedBitmap(
                Imaging.CreateBitmapSourceFromHBitmap(hbm, IntPtr.Zero, Int32Rect.Empty, null), PixelFormats.Bgra32, null, 0);
            var bytes = new byte[b.Width * b.Height * 4];
            source.CopyPixels(bytes, b.Width * 4, 0);
            return new RawBitmap(b.Width, b.Height, bytes);
        }
        finally
        {
            Native.DeleteObject(hbm);
            Native.DeleteDC(mem);
            Native.ReleaseDC(IntPtr.Zero, screen);
        }
    }
}

sealed class WpfClipboard : IClipboard
{
    public void SetImage(RawBitmap image) => Clipboard.SetImage(image.ToBitmapSource());
}

sealed class PngFileStore : IFileStore
{
    public bool DirectoryExists(string path) => Directory.Exists(path);
    public bool FileExists(string path) => File.Exists(path);

    public void WritePng(string path, RawBitmap image)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image.ToBitmapSource()));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }

    public IReadOnlyList<string> PngFiles(string folder) => Directory.GetFiles(folder, "*.png");

    // Keep 10 runs after the new file is safe, so a file that can't be recycled now (open elsewhere) just waits for the next save.
    public void Recycle(string path)
    {
        try
        {
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,
                Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException) { }
    }
}

sealed class DialogPickers : IPickers
{
    public string? PickFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Choose your Screenshot Folder" };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public string? PickSaveFile(string suggestedName)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog { FileName = suggestedName, Filter = "PNG image|*.png", DefaultExt = ".png" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
