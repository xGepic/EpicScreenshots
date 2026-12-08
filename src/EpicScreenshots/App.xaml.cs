using System.Windows;
using System.Windows.Interop;
using EpicScreenshots.Core;
using WinForms = System.Windows.Forms;

namespace EpicScreenshots;

public partial class App : Application
{
    Mutex? singleInstance;
    WinForms.NotifyIcon? tray;
    HwndSource? hotkeyWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        singleInstance = new Mutex(true, "EpicScreenshots.SingleInstance", out var first);
        if (!first) { Shutdown(); return; }

        // A failed write (disk full, no permission) must not kill the app and the open Capture with it.
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "EpicScreenshots", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        var view = new ShellView();
        var settings = new JsonSettingsStore(JsonSettingsStore.DefaultPath);
        var session = new CaptureSession(new GdiScreenGrabber(), new WpfClipboard(), new PngFileStore(),
            settings, new DialogPickers(), view, TimeProvider.System);
        view.Session = session;
        if (!session.Start()) { Shutdown(); return; }

        tray = new WinForms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "EpicScreenshots",
            Visible = true,
            ContextMenuStrip = new WinForms.ContextMenuStrip { Items = { { "Exit", null, (_, _) => Shutdown() } } },
        };

        // Message-only window that receives WM_HOTKEY.
        hotkeyWindow = new HwndSource(new HwndSourceParameters("EpicScreenshotsHotkey") { ParentWindow = -3 });
        hotkeyWindow.AddHook((IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled) =>
        {
            if (msg == Native.WM_HOTKEY) { session.HotkeyPressed(); handled = true; }
            return IntPtr.Zero;
        });
        var hotkey = settings.Load().CaptureHotkey;
        if (!Native.RegisterHotKey(hotkeyWindow.Handle, 1, hotkey.Modifiers | Native.MOD_NOREPEAT, hotkey.VirtualKey))
            MessageBox.Show(
                "The Capture Hotkey could not be registered. If it is Print Screen, turn off " +
                "Settings → Accessibility → Keyboard → \"Use the Print screen key to open screen capture\" and restart EpicScreenshots.",
                "EpicScreenshots", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (tray != null) tray.Visible = false; // otherwise a dead icon lingers until hovered
        hotkeyWindow?.Dispose();
        base.OnExit(e);
    }
}
