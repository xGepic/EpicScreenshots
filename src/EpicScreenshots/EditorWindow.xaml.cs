using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using EpicScreenshots.Core;
using WinForms = System.Windows.Forms;

namespace EpicScreenshots;

/// Opens at 0,0 (always on the primary display), then centers itself there.
public partial class EditorWindow : Window
{
    readonly CaptureSession session;

    public EditorWindow(CaptureSession session)
    {
        this.session = session;
        InitializeComponent();
        var work = WinForms.Screen.PrimaryScreen!.WorkingArea;
        SourceInitialized += (_, _) =>
        {
            var k = VisualTreeHelper.GetDpi(this).DpiScaleX;
            MaxWidth = work.Width / k;
            MaxHeight = work.Height / k;
        };
        // Recenter only while sizing to the Capture, not when the user resizes.
        SizeChanged += (_, _) => { if (SizeToContent != SizeToContent.Manual) CenterOnPrimary(); };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control) { session.Copy(); e.Handled = true; }
        };
        // Create the window now, at 0,0 on the primary display, so the DPI used for sizing is the primary's.
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        // No fade-out on Hide: a fading Editor would end up in the Retake's Frozen Screen.
        int disabled = 1;
        Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_TRANSITIONS_FORCEDISABLED, ref disabled, sizeof(int));
    }

    /// Shown at 100% (one image pixel per screen pixel); the Viewbox only ever scales down.
    public void SetCapture(RawBitmap capture)
    {
        var k = VisualTreeHelper.GetDpi(this).DpiScaleX;
        CaptureImage.Source = capture.ToBitmapSource();
        CaptureImage.Width = capture.Width / k;
        CaptureImage.Height = capture.Height / k;
        SizeToContent = SizeToContent.WidthAndHeight; // a user resize turned it off; a new Capture sizes afresh
    }

    void CenterOnPrimary()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;
        Native.GetWindowRect(hwnd, out var r);
        var work = WinForms.Screen.PrimaryScreen!.WorkingArea;
        var x = work.Left + Math.Max(0, (work.Width - (r.Right - r.Left)) / 2);
        var y = work.Top + Math.Max(0, (work.Height - (r.Bottom - r.Top)) / 2);
        Native.SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
    }

    void Copy_Click(object sender, RoutedEventArgs e) => session.Copy();
    void Save_Click(object sender, RoutedEventArgs e) => session.Save();
    void SaveAs_Click(object sender, RoutedEventArgs e) => session.SaveAs();
    void Retake_Click(object sender, RoutedEventArgs e) => session.Retake();
}
