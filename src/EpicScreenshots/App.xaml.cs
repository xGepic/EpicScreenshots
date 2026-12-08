using System.Windows;
using EpicScreenshots.Core;
using EpicScreenshots.Rendering;
using WinForms = System.Windows.Forms;

namespace EpicScreenshots;

public partial class App : Application
{
    Mutex? singleInstance;
    WinForms.NotifyIcon? tray;
    CaptureHotkey? hotkey;
    SettingsWindow? settingsWindow;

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

        var renderer = new WpfRenderer();
        var view = new ShellView(renderer);
        var settings = new JsonSettingsStore(JsonSettingsStore.DefaultPath);
        var session = new CaptureSession(new GdiScreenGrabber(), new WpfClipboard(), new PngFileStore(),
            settings, new DialogPickers(), view, TimeProvider.System, renderer);
        view.Session = session;
        if (!session.Start()) { Shutdown(); return; }

        hotkey = new CaptureHotkey(session.HotkeyPressed);
        settingsWindow = new SettingsWindow(settings, hotkey);
        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("Capture", null, (_, _) => session.HotkeyPressed());
        menu.Items.Add("Open Screenshot Folder", null, (_, _) => OpenFolder(settings.Load().ScreenshotFolder));
        menu.Items.Add("Settings", null, (_, _) => { settingsWindow.Show(); settingsWindow.Activate(); });
        menu.Items.Add("Exit", null, (_, _) => { settingsWindow.AllowClose = true; Shutdown(); });
        tray = new WinForms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application, Text = "EpicScreenshots", Visible = true, ContextMenuStrip = menu,
        };

        var wanted = settings.Load().CaptureHotkey;
        if (!hotkey.Register(wanted))
            MessageBox.Show(
                $"{CaptureHotkey.Describe(wanted)} could not be registered as the Capture Hotkey. {CaptureHotkey.PrintScreenWarning} " +
                "Until then, use Capture in the tray menu.",
                "EpicScreenshots", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    static void OpenFolder(string? folder)
    {
        if (System.IO.Directory.Exists(folder))
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder) { UseShellExecute = true });
        else
            MessageBox.Show("The Screenshot Folder no longer exists. Choose a new one in Settings.", "EpicScreenshots");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (tray != null) tray.Visible = false; // otherwise a dead icon lingers until hovered
        hotkey?.Dispose();
        base.OnExit(e);
    }
}
