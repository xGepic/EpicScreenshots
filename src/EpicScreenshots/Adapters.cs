using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EpicScreenshots.Core;

namespace EpicScreenshots;

static class Bitmaps
{
    public static BitmapSource ToBitmapSource(this RawBitmap bmp, double dpiScale = 1.0)
    {
        var source = BitmapSource.Create(bmp.Width, bmp.Height, 96 * dpiScale, 96 * dpiScale,
            PixelFormats.Bgra32, null, bmp.Bgra, bmp.Width * 4);
        source.Freeze();
        return source;
    }
}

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
