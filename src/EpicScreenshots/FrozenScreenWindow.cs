using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using EpicScreenshots.Core;
using EpicScreenshots.Rendering;

namespace EpicScreenshots;

/// One borderless topmost window per monitor showing its frozen pixels; reports the drag in DIPs.
sealed class FrozenScreenWindow : Window
{
    readonly MonitorShot shot;
    readonly Action<DipPoint, DipPoint> regionDragged;
    readonly Path dim = new() { Fill = new SolidColorBrush(Color.FromArgb(0x80, 0, 0, 0)), IsHitTestVisible = false };
    readonly TextBlock readout = new()
    {
        Foreground = Brushes.White, Background = new SolidColorBrush(Color.FromArgb(0xC0, 0, 0, 0)),
        Padding = new Thickness(4, 1, 4, 1), IsHitTestVisible = false, Visibility = Visibility.Collapsed,
        HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
    };
    Point? start;

    public FrozenScreenWindow(MonitorShot shot, Action<DipPoint, DipPoint> regionDragged, Action cancelled)
    {
        this.shot = shot;
        this.regionDragged = regionDragged;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        Cursor = Cursors.Cross;
        Content = new Grid
        {
            Children = { new Image { Source = shot.Pixels.ToBitmapSource(), Stretch = Stretch.Fill }, dim, readout },
        };
        SourceInitialized += (_, _) => PlaceOnMonitor();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) cancelled(); };
    }

    void PlaceOnMonitor()
    {
        var b = shot.Bounds;
        Native.SetWindowPos(new WindowInteropHelper(this).Handle, Native.HWND_TOPMOST, b.X, b.Y, b.Width, b.Height, 0);
    }

    // Moving onto a monitor with another scale makes WPF resize the window; put it back on the exact pixels.
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        PlaceOnMonitor();
    }

    static DipPoint Dip(Point p) => new(p.X, p.Y);

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        start = e.GetPosition(this);
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (start is not { } s) return;
        var p = e.GetPosition(this);
        var r = Region.FromDrag(shot, Dip(s), Dip(p));
        var k = shot.DpiScale;
        dim.Data = new CombinedGeometry(GeometryCombineMode.Exclude,
            new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight)),
            new RectangleGeometry(new Rect(r.X / k, r.Y / k, r.Width / k, r.Height / k)));
        readout.Text = $"{r.Width} × {r.Height}";
        readout.Margin = new Thickness(Math.Min(p.X + 16, ActualWidth - 90), Math.Min(p.Y + 16, ActualHeight - 24), 0, 0);
        readout.Visibility = Visibility.Visible;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (start is not { } s) return;
        start = null;
        ReleaseMouseCapture();
        dim.Data = null;
        readout.Visibility = Visibility.Collapsed;
        regionDragged(Dip(s), Dip(e.GetPosition(this)));
    }
}
