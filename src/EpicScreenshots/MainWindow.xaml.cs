using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using EpicScreenshots.Core;

namespace EpicScreenshots;

/// The app's home: Capture, Recent Captures, settings, keys. Closing only hides it. Every setting change is stored right away.
public partial class MainWindow : Window
{
    readonly ISettingsStore settings;
    readonly CaptureHotkey hotkey;
    Core.Hotkey? pressed; // the combination typed into the hotkey field, not yet registered

    readonly Action capture;

    internal MainWindow(ISettingsStore settings, CaptureHotkey hotkey, Action capture)
    {
        this.settings = settings;
        this.hotkey = hotkey;
        this.capture = capture;
        InitializeComponent();
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            Native.UseDarkTitleBar(hwnd);
            // No fade-out on Hide: a fading window would end up in the Capture.
            int disabled = 1;
            Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_TRANSITIONS_FORCEDISABLED, ref disabled, sizeof(int));
        };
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
        Folder.ToolTip = s.ScreenshotFolder;
        Hotkey.Text = CaptureHotkey.Describe(s.CaptureHotkey);
        DeleteAfterCopy.IsChecked = s.DeleteAfterCopy;
        KeepTen.IsChecked = s.KeepTen;
        HotkeyCap.Text = CaptureHotkey.Describe(s.CaptureHotkey);
        ShowKeys(CaptureHotkey.Describe(s.CaptureHotkey));
        ShowRecent(s.ScreenshotFolder);
    }

    void Capture_Click(object sender, RoutedEventArgs e) => capture();

    void OpenFolder_Click(object sender, RoutedEventArgs e) => App.OpenFolder(settings.Load().ScreenshotFolder);

    const int RecentCount = 12;

    void ShowRecent(string? folder)
    {
        var files = Directory.Exists(folder)
            ? new DirectoryInfo(folder).EnumerateFiles("*.png").OrderByDescending(f => f.LastWriteTime).Take(RecentCount).ToList()
            : [];
        Recent.ItemsSource = files.Select(Thumbnail).ToList();
        NoRecent.Visibility = files.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    static ListBoxItem Thumbnail(FileInfo file)
    {
        var item = new ListBoxItem
        {
            Tag = file.LastWriteTime.ToString("g"), ToolTip = file.Name, DataContext = file.FullName,
            Content = new Image { Source = Load(file.FullName) },
        };
        AutomationProperties.SetName(item, file.Name);
        return item;
    }

    void Thumb_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        var path = (string)((ListBoxItem)sender).DataContext;
        if (File.Exists(path)) Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        else ShowRecent(settings.Load().ScreenshotFolder); // gone since the list was built
    }

    /// Del: to the Recycle Bin (that is the undo, so no confirmation), then select the one that took its place.
    void Recent_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control && Recent.SelectedItem is ListBoxItem selected)
        {
            e.Handled = true;
            CopyToClipboard((string)selected.DataContext);
            return;
        }
        if (e.Key != Key.Delete || Recent.SelectedItem is not ListBoxItem item) return;
        e.Handled = true;
        var index = Recent.SelectedIndex;
        try
        {
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile((string)item.DataContext,
                Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            MessageBox.Show(this, $"{Path.GetFileName((string)item.DataContext)} could not be deleted: {ex.Message}", "EpicScreenshots",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        ShowRecent(settings.Load().ScreenshotFolder);
        if (Recent.Items.Count == 0) return;
        Recent.SelectedIndex = Math.Min(index, Recent.Items.Count - 1);
        // Keep keyboard focus on the list so the next Del works right away.
        Recent.UpdateLayout();
        (Recent.ItemContainerGenerator.ContainerFromIndex(Recent.SelectedIndex) as ListBoxItem)?.Focus();
    }

    /// The image itself (for chats and documents) and the file (for Explorer), so any paste target gets something.
    void CopyToClipboard(string path)
    {
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(path);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            var data = new DataObject();
            data.SetImage(image);
            data.SetFileDropList([path]);
            Clipboard.SetDataObject(data, copy: true);
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or System.Runtime.InteropServices.ExternalException)
        {
            MessageBox.Show(this, $"{Path.GetFileName(path)} could not be copied: {ex.Message}", "EpicScreenshots",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            ShowRecent(settings.Load().ScreenshotFolder);
        }
    }

    // Dragging a thumbnail out hands the file to whatever it is dropped on (a chat, an email, a folder).
    Point? dragFrom;
    ListBoxItem? dragItem;

    void Recent_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        dragFrom = e.GetPosition(Recent);
        dragItem = ItemsControl.ContainerFromElement(Recent, (DependencyObject)e.OriginalSource) as ListBoxItem;
    }

    void Recent_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || dragFrom is not { } from || dragItem is not { } item) return;
        var p = e.GetPosition(Recent);
        if (Math.Abs(p.X - from.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(p.Y - from.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        dragFrom = null;
        var path = (string)item.DataContext;
        if (File.Exists(path)) DragDrop.DoDragDrop(item, new DataObject(DataFormats.FileDrop, new[] { path }), DragDropEffects.Copy);
    }

    /// Decoded small and fully read, so the file isn't locked while it's shown.
    static BitmapSource? Load(string path)
    {
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(path);
            image.DecodePixelWidth = 264; // the thumbnail's width at 200% scaling
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is IOException or NotSupportedException or UnauthorizedAccessException)
        {
            return null; // unreadable file: an empty frame, still clickable
        }
    }

    void ShowKeys(string captureHotkey)
    {
        Keys.Children.Clear();
        Keys.RowDefinitions.Clear();
        (string[] Caps, string Does)[] rows =
        [
            ([captureHotkey], "Start a Capture, or a Retake while the Editor is open"),
            (["Shift"], "Hold while clicking, dragging or pressing Enter: Copy right away, no Editor"),
            (["Enter"], "Capture the outlined window or page"),
            (["Esc"], "Cancel the Region; during a Retake, back to the old Capture"),
            (["Del"], "Delete the selected Annotation or Recent Capture"),
            (["Ctrl+Z"], "Undo"),
            (["Ctrl+Y"], "Redo"),
            (["Ctrl+C"], "Copy and close the Editor, or copy the selected Recent Capture"),
            (["Double-click"], "Edit a Text Box"),
        ];
        foreach (var (caps, does) in rows)
        {
            var row = Keys.RowDefinitions.Count;
            Keys.RowDefinitions.Add(new RowDefinition());
            var capPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 12, 8), VerticalAlignment = VerticalAlignment.Top };
            foreach (var c in caps)
                capPanel.Children.Add(new Border { Style = (Style)FindResource("KeyCap"), Child = new TextBlock { Text = c, Foreground = (System.Windows.Media.Brush)FindResource("TextBrush") } });
            var text = new TextBlock { Text = does, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 8), Foreground = (System.Windows.Media.Brush)FindResource("MutedBrush") };
            Grid.SetRow(capPanel, row);
            Grid.SetRow(text, row);
            Grid.SetColumn(text, 1);
            Keys.Children.Add(capPanel);
            Keys.Children.Add(text);
        }
    }

    void ChangeFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Choose your Screenshot Folder", InitialDirectory = Folder.Text };
        if (dialog.ShowDialog(this) != true) return;
        settings.Save(settings.Load() with { ScreenshotFolder = dialog.FolderName });
        Load();
    }

    void KeepTen_Click(object sender, RoutedEventArgs e) =>
        settings.Save(settings.Load() with { KeepTen = KeepTen.IsChecked == true });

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
