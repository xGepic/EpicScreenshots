using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using EpicScreenshots.Core;

namespace EpicScreenshots;

/// Closing only hides it. Every change is stored right away.
public partial class SettingsWindow : Window
{
    readonly ISettingsStore settings;
    readonly CaptureHotkey hotkey;
    Core.Hotkey? pressed; // the combination typed into the hotkey field, not yet registered

    internal SettingsWindow(ISettingsStore settings, CaptureHotkey hotkey)
    {
        this.settings = settings;
        this.hotkey = hotkey;
        InitializeComponent();
        SourceInitialized += (_, _) => Native.UseDarkTitleBar(new System.Windows.Interop.WindowInteropHelper(this).Handle);
        IsVisibleChanged += (_, _) => { if (IsVisible) Load(); };
    }

    /// Set on Exit, so the app can really close the window.
    public bool AllowClose { get; set; }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!AllowClose) { e.Cancel = true; Hide(); }
        base.OnClosing(e);
    }

    void Load()
    {
        var s = settings.Load();
        Folder.Text = s.ScreenshotFolder;
        Hotkey.Text = CaptureHotkey.Describe(s.CaptureHotkey);
        DeleteAfterCopy.IsChecked = s.DeleteAfterCopy;
    }

    void ChangeFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Choose your Screenshot Folder", InitialDirectory = Folder.Text };
        if (dialog.ShowDialog(this) != true) return;
        settings.Save(settings.Load() with { ScreenshotFolder = dialog.FolderName });
        Load();
    }

    void DeleteAfterCopy_Click(object sender, RoutedEventArgs e) =>
        settings.Save(settings.Load() with { DeleteAfterCopy = DeleteAfterCopy.IsChecked == true });

    // While the field has focus the Capture Hotkey is off, so pressing it here rebinds instead of capturing.
    void Hotkey_GotFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        hotkey.Unregister();
        pressed = null;
        Hotkey.Text = "Press the new key combination…";
    }

    void Hotkey_KeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Tab && Keyboard.Modifiers == ModifierKeys.None) return; // keep Tab for leaving the field
        e.Handled = true;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
            return;
        // A plain letter, Esc or Enter as a global hotkey would take that key from every other app.
        if (Keyboard.Modifiers == ModifierKeys.None && key is not (Key.Snapshot or Key.Pause or Key.Scroll or >= Key.F1 and <= Key.F24))
            return;
        // ModifierKeys uses the same bits as RegisterHotKey's MOD_ALT, MOD_CONTROL, MOD_SHIFT, MOD_WIN.
        pressed = new Core.Hotkey((uint)Keyboard.Modifiers, (uint)KeyInterop.VirtualKeyFromKey(key));
        Hotkey.Text = CaptureHotkey.Describe(pressed);
    }

    // Windows only sends Print Screen's key-up to apps.
    void Hotkey_KeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Snapshot) Hotkey_KeyDown(sender, e);
    }

    void Hotkey_LostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        var old = settings.Load().CaptureHotkey;
        var wanted = pressed;
        pressed = null;
        Load();
        if (wanted == null || wanted == old) { hotkey.Register(old); return; } // failing here was already warned about at startup
        if (hotkey.Register(wanted))
        {
            settings.Save(settings.Load() with { CaptureHotkey = wanted });
            Load();
            return;
        }
        var oldBack = hotkey.Register(old);
        // Away from the field first, or closing the warning would put focus back and turn the hotkey off again.
        DeleteAfterCopy.Focus();
        MessageBox.Show(
            $"{CaptureHotkey.Describe(wanted)} could not be registered as the Capture Hotkey; another app may be using it. " +
            (oldBack ? $"{CaptureHotkey.Describe(old)} stays the Capture Hotkey." : CaptureHotkey.PrintScreenWarning),
            "EpicScreenshots", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
