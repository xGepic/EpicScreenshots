using System.Windows.Input;
using System.Windows.Interop;
using EpicScreenshots.Core;

namespace EpicScreenshots;

/// The registered Capture Hotkey, on a message-only window that receives WM_HOTKEY.
sealed class CaptureHotkey : IDisposable
{
    const int Id = 1;
    readonly HwndSource window = new(new HwndSourceParameters("EpicScreenshotsHotkey") { ParentWindow = -3 });

    public CaptureHotkey(Action pressed)
    {
        window.AddHook((IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled) =>
        {
            if (msg == Native.WM_HOTKEY) { pressed(); handled = true; }
            return IntPtr.Zero;
        });
    }

    Hotkey? registered;

    /// Replaces the registered hotkey. False (and nothing registered) when Windows refuses it.
    public bool Register(Hotkey hotkey)
    {
        Unregister();
        if (!Native.RegisterHotKey(window.Handle, Id, hotkey.Modifiers | Native.MOD_NOREPEAT, hotkey.VirtualKey)) return false;
        registered = hotkey;
        return true;
    }

    public void Unregister()
    {
        if (registered != null) Native.UnregisterHotKey(window.Handle, Id);
        registered = null;
    }

    public void Dispose() => window.Dispose();

    public const string PrintScreenWarning =
        "If it is Print Screen, turn off Settings → Accessibility → Keyboard → " +
        "\"Use the Print screen key to open screen capture\" in Windows, or pick another key in EpicScreenshots' Settings.";

    public static string Describe(Hotkey h)
    {
        var parts = new List<string>();
        if ((h.Modifiers & 2) != 0) parts.Add("Ctrl");
        if ((h.Modifiers & 1) != 0) parts.Add("Alt");
        if ((h.Modifiers & 4) != 0) parts.Add("Shift");
        if ((h.Modifiers & 8) != 0) parts.Add("Win");
        var key = KeyInterop.KeyFromVirtualKey((int)h.VirtualKey);
        parts.Add(key == Key.Snapshot ? "Print Screen" : key.ToString());
        return string.Join(" + ", parts);
    }
}
