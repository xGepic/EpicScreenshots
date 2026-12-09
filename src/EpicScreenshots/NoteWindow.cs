using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace EpicScreenshots;

/// A short note above the tray after Copy, Save and Save As. It never takes focus, lets clicks through,
/// and is left out of screen captures, so it can't end up in the next Capture.
sealed class NoteWindow : Window
{
    public NoteWindow(string message)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        SizeToContent = SizeToContent.WidthAndHeight;
        Style = (Style)FindResource("DarkWindow");
        Background = Brushes.Transparent;
        Content = new Border
        {
            Background = (Brush)FindResource("ElevatedBrush"), BorderBrush = (Brush)FindResource("SeamBrush"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(14, 10, 16, 10),
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children =
                {
                    new Path
                    {
                        Data = Geometry.Parse("M2,8.5 L6,12.5 L14,3.5"), Width = 16, Height = 16, Margin = new Thickness(0, 0, 10, 0),
                        Stroke = (Brush)FindResource("AccentBrush"), StrokeThickness = 2,
                        StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
                    },
                    new TextBlock { Text = message, VerticalAlignment = VerticalAlignment.Center },
                },
            },
        };
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            var ex = Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE);
            Native.SetWindowLongPtr(hwnd, Native.GWL_EXSTYLE, ex | Native.WS_EX_NOACTIVATE | (nint)Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW);
            Native.SetWindowDisplayAffinity(hwnd, Native.WDA_EXCLUDEFROMCAPTURE);
        };
        // Bottom right of the primary display's work area, just above the tray.
        SizeChanged += (_, _) =>
        {
            var work = SystemParameters.WorkArea;
            Left = work.Right - ActualWidth - 12;
            Top = work.Bottom - ActualHeight - 12;
        };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        timer.Tick += (_, _) => Close();
        Closed += (_, _) => timer.Stop(); // also when a newer note replaces this one
        timer.Start();
    }
}
