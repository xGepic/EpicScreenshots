using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using EpicScreenshots.Core;
using EpicScreenshots.Rendering;

namespace EpicScreenshots;

/// One borderless topmost window per monitor showing its frozen pixels. Hovering outlines the Window Area
/// under the crosshair; a click or Enter reports it, a drag reports the Region. Points are DIPs.
/// Each report says whether Shift was held (Instant Copy).
sealed class FrozenScreenWindow : Window
{
    readonly MonitorShot shot;
    readonly Action<DipPoint, DipPoint, bool> regionDragged;
    readonly Func<DipPoint, PixelRect?> areaAt;
    readonly Action<DipPoint, bool> areaChosen;
    // Window Area outline: the action blue of the selection handles, on top of the dimmed rest.
    readonly Rectangle outline = new()
    {
        Stroke = new SolidColorBrush(Color.FromRgb(0x1F, 0x6F, 0xEB)), StrokeThickness = 2, IsHitTestVisible = false,
        HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed,
    };
    readonly Path dim = new() { Fill = new SolidColorBrush(Color.FromArgb(0x80, 0, 0, 0)), IsHitTestVisible = false };
    readonly TextBlock readout = new()
    {
        Foreground = Brushes.White, Background = new SolidColorBrush(Color.FromArgb(0xC0, 0, 0, 0)),
        Padding = new Thickness(4, 1, 4, 1), IsHitTestVisible = false, Visibility = Visibility.Collapsed,
        HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
    };
    Point? start;

    public FrozenScreenWindow(MonitorShot shot, Action<DipPoint, DipPoint, bool> regionDragged,
        Func<DipPoint, PixelRect?> areaAt, Action<DipPoint, bool> areaChosen, Action cancelled)
    {
        this.shot = shot;
        this.regionDragged = regionDragged;
        this.areaAt = areaAt;
        this.areaChosen = areaChosen;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        Cursor = Cursors.Cross;
        Content = new Grid
        {
            Children = { new Image { Source = shot.Pixels.ToBitmapSource(), Stretch = Stretch.Fill }, dim, outline, readout },
        };
        SourceInitialized += (_, _) => PlaceOnMonitor();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) cancelled();
            else if (e.Key == Key.Enter && start == null) areaChosen(Dip(Mouse.GetPosition(this)), Shift);
        };
        // Keys go to the monitor the mouse is on, so Enter takes the Window Area outlined there.
        MouseEnter += (_, _) => Activate();
        // Outline what's under the crosshair right away, without waiting for the first move.
        ContentRendered += (_, _) =>
        {
            var p = Mouse.GetPosition(this);
            if (p.X >= 0 && p.Y >= 0 && p.X < ActualWidth && p.Y < ActualHeight) ShowArea(p);
        };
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

    static bool Shift => (Keyboard.Modifiers & ModifierKeys.Shift) != 0;

    // Less than this is a click on a Window Area, not a drag.
    static bool IsDrag(Point a, Point b) =>
        Math.Abs(b.X - a.X) >= SystemParameters.MinimumHorizontalDragDistance || Math.Abs(b.Y - a.Y) >= SystemParameters.MinimumVerticalDragDistance;

    void ShowArea(Point p)
    {
        if (areaAt(Dip(p)) is not { } r) { outline.Visibility = Visibility.Collapsed; dim.Data = null; return; }
        var k = shot.DpiScale;
        var box = new Rect(r.X / k, r.Y / k, r.Width / k, r.Height / k);
        outline.Margin = new Thickness(box.X, box.Y, 0, 0);
        outline.Width = box.Width;
        outline.Height = box.Height;
        outline.Visibility = Visibility.Visible;
        Dim(box);
    }

    void Dim(Rect keep) => dim.Data = new CombinedGeometry(GeometryCombineMode.Exclude,
        new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight)), new RectangleGeometry(keep));

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        if (start != null) return;
        outline.Visibility = Visibility.Collapsed;
        dim.Data = null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p = e.GetPosition(this);
        if (start is not { } s) { ShowArea(p); return; }
        if (!IsDrag(s, p)) return; // still a click: keep the Window Area outlined
        outline.Visibility = Visibility.Collapsed;
        var r = Region.FromDrag(shot, Dip(s), Dip(p));
        var k = shot.DpiScale;
        Dim(new Rect(r.X / k, r.Y / k, r.Width / k, r.Height / k));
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
        var p = e.GetPosition(this);
        if (IsDrag(s, p)) regionDragged(Dip(s), Dip(p), Shift);
        else { areaChosen(Dip(s), Shift); ShowArea(p); } // no Window Area there: the screens stay frozen, outline back
    }
}
