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
    MainWindow? mainWindow;
    CaptureSession? session;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, "EpicScreenshots.ShowMainWindow");
        singleInstance = new Mutex(true, "EpicScreenshots.SingleInstance", out var first);
        if (!first)
        {
            // A second launch (e.g. the desktop icon while the app sits in the tray) brings up the running one's Main Window.
            Native.AllowSetForegroundWindow(Native.ASFW_ANY);
            showSignal.Set();
            Shutdown();
            return;
        }

        // A failed write (disk full, no permission) must not kill the app and the open Capture with it.
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "EpicScreenshots", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        var renderer = new WpfRenderer();
        var view = new ShellView(renderer);
        var settings = new JsonSettingsStore(JsonSettingsStore.DefaultPath);
        var files = new PngFileStore();
        session = new CaptureSession(new GdiScreenGrabber(), new WpfClipboard(), files,
            settings, new DialogPickers(), view, TimeProvider.System, renderer);
        view.Session = session;
        if (!session.Start()) { Shutdown(); return; }

        hotkey = new CaptureHotkey(StartCapture);
        mainWindow = new MainWindow(settings, new ScreenshotFolder(files, settings, TimeProvider.System), hotkey, StartCapture);
        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("Capture", null, (_, _) => StartCapture());
        menu.Items.Add("Open Screenshot Folder", null, (_, _) => OpenFolder(settings.Load().ScreenshotFolder));
        menu.Items.Add("Settings", null, (_, _) => ShowMainWindow());
        menu.Items.Add("Exit", null, (_, _) => { mainWindow.AllowClose = true; Shutdown(); });
        tray = new WinForms.NotifyIcon
        {
            Icon = TrayIcon(), Text = "EpicScreenshots", Visible = true, ContextMenuStrip = menu,
        };
        tray.MouseClick += (_, args) => { if (args.Button == WinForms.MouseButtons.Left) ShowMainWindow(); };
        // The auto-start shortcut passes --tray: start quietly in the tray.
        if (!e.Args.Contains("--tray", StringComparer.OrdinalIgnoreCase)) ShowMainWindow();
        ThreadPool.RegisterWaitForSingleObject(showSignal, (_, _) => Dispatcher.InvokeAsync(ShowMainWindow), null, -1, false);

        var wanted = settings.Load().CaptureHotkey;
        if (!hotkey.Register(wanted))
            MessageBox.Show(
                $"{CaptureHotkey.Describe(wanted)} could not be registered as the Capture Hotkey. {CaptureHotkey.PrintScreenWarning} " +
                "Until then, use Capture in the tray menu.",
                "EpicScreenshots", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    /// The small frame of app.ico, picked for the current DPI so the tray gets the pixel-snapped 16/20/24 px art.
    static System.Drawing.Icon TrayIcon()
    {
        using var stream = GetResourceStream(new Uri("pack://application:,,,/EpicScreenshots;component/app.ico")).Stream;
        return new System.Drawing.Icon(stream, WinForms.SystemInformation.SmallIconSize);
    }

    void ShowMainWindow()
    {
        mainWindow!.Show();
        if (mainWindow.WindowState == WindowState.Minimized) mainWindow.WindowState = WindowState.Normal;
        mainWindow.Activate();
    }

    /// Every Capture starts here, so the Main Window is never in it. It stays hidden afterwards.
    void StartCapture()
    {
        // A modal dialog of the Main Window (folder picker, hotkey warning) is open: like the session's own pickers, ignore.
        if (mainWindow!.IsVisible && !Native.IsWindowEnabled(new System.Windows.Interop.WindowInteropHelper(mainWindow).Handle)) return;
        if (mainWindow.IsVisible)
        {
            mainWindow.Hide();
            Native.DwmFlush(); // wait until the hidden window is gone from the composed screen
        }
        session!.HotkeyPressed();
    }

    internal static void OpenFolder(string? folder)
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
