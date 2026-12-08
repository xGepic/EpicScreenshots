using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using EpicScreenshots.Core;
using EpicScreenshots.Rendering;
using WinForms = System.Windows.Forms;

namespace EpicScreenshots;

/// Opens at 0,0 (always on the primary display), then centers itself there.
/// Forwards pointer, keyboard and toolbar input to the session and draws whatever EditorState says.
public partial class EditorWindow : Window
{
    static readonly (string Name, uint Color)[] PresetColors =
    [
        ("Red", 0xFFE53935), ("Orange", 0xFFFB8C00), ("Yellow", 0xFFFDD835), ("Green", 0xFF43A047),
        ("Blue", 0xFF1E88E5), ("Black", 0xFF000000), ("White", 0xFFFFFFFF),
    ];

    readonly CaptureSession session;
    readonly WpfRenderer renderer;
    RawBitmap? capture;
    EditorState? state;
    TextBox? textField;
    bool syncing;

    public EditorWindow(CaptureSession session, WpfRenderer renderer)
    {
        this.session = session;
        this.renderer = renderer;
        InitializeComponent();
        Presets.ItemsSource = PresetColors.Select(p =>
        {
            var b = new Button { Width = 24, Height = 24, Padding = new Thickness(0), Background = new SolidColorBrush(WpfRenderer.ColorOf(p.Color)), ToolTip = p.Name };
            AutomationProperties.SetName(b, p.Name);
            b.Click += (_, _) => SetStyle(s => s with { Color = p.Color });
            return b;
        }).ToList();
        Thickness.ItemsSource = new double[] { 2, 4, 6, 8, 12 };
        FontSizes.ItemsSource = new double[] { 14, 18, 24, 32, 48 };

        var work = WinForms.Screen.PrimaryScreen!.WorkingArea;
        SourceInitialized += (_, _) =>
        {
            var k = VisualTreeHelper.GetDpi(this).DpiScaleX;
            MaxWidth = work.Width / k;
            MaxHeight = work.Height / k;
        };
        // Recenter only while sizing to the Capture, not when the user resizes.
        SizeChanged += (_, _) => { if (SizeToContent != SizeToContent.Manual) CenterOnPrimary(); };
        Zoom.SizeChanged += (_, _) => DrawOverlay(); // handles keep their screen size
        KeyDown += OnKeyDown;
        // Create the window now, at 0,0 on the primary display, so the DPI used for sizing is the primary's.
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        // No fade-out on Hide: a fading Editor would end up in the Retake's Frozen Screen.
        int disabled = 1;
        Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_TRANSITIONS_FORCEDISABLED, ref disabled, sizeof(int));
    }

    /// Shown at 100% (one Capture pixel per screen pixel); the Viewbox only ever scales down.
    public void SetCapture(RawBitmap capture)
    {
        this.capture = capture;
        var k = VisualTreeHelper.GetDpi(this).DpiScaleX;
        Surface.Width = capture.Width;
        Surface.Height = capture.Height;
        Zoom.MaxWidth = capture.Width / k;
        Zoom.MaxHeight = capture.Height / k;
        SizeToContent = SizeToContent.WidthAndHeight; // a user resize turned it off; a new Capture sizes afresh
    }

    public void Update(EditorState s)
    {
        state = s;
        Picture.Source = new DrawingImage(renderer.Build(capture!, s.Annotations));
        DrawOverlay();
        SyncControls(s);
    }

    /// DIPs per Capture pixel at the current zoom.
    double Scale => capture != null && Zoom.ActualWidth > 0 ? Zoom.ActualWidth / capture.Width : 1;

    void DrawOverlay()
    {
        if (state == null) return;
        foreach (var child in SelectionLayer.Children.OfType<UIElement>().Where(c => c != textField).ToList())
            SelectionLayer.Children.Remove(child);

        if (state.EditingText is { } t && textField == null) ShowTextField(t);
        if (state.EditingText == null && textField != null)
        {
            var field = textField;
            textField = null; // before removing: losing focus commits, and there is nothing left to commit
            SelectionLayer.Children.Remove(field);
        }

        if (state.Selected is not { } a) return;
        var px = 1 / Scale; // one DIP, in Capture pixels
        if (a.Kind != AnnotationKind.Arrow)
            Add(new Rectangle
            {
                Width = a.Right - a.Left, Height = a.Bottom - a.Top, Stroke = Brushes.DodgerBlue,
                StrokeThickness = px, StrokeDashArray = [4, 3], IsHitTestVisible = false,
            }, a.Left, a.Top);
        foreach (var h in a.Handles)
            Add(new Rectangle
            {
                Width = 9 * px, Height = 9 * px, Fill = Brushes.White, Stroke = Brushes.DodgerBlue,
                StrokeThickness = px, IsHitTestVisible = false,
            }, h.X - 4.5 * px, h.Y - 4.5 * px);
    }

    void Add(UIElement e, double left, double top)
    {
        Canvas.SetLeft(e, left);
        Canvas.SetTop(e, top);
        SelectionLayer.Children.Add(e);
    }

    void ShowTextField(Annotation t)
    {
        var pad = WpfRenderer.Padding(t.Style);
        textField = new TextBox
        {
            Text = t.Text, FontFamily = WpfRenderer.TextFont, FontSize = t.Style.FontSize,
            Foreground = new SolidColorBrush(WpfRenderer.ColorOf(t.Style.Color)),
            Background = t.Style.Fill ? new SolidColorBrush(WpfRenderer.TextFill(t.Style.Color)) : Brushes.Transparent,
            BorderBrush = Brushes.DodgerBlue, BorderThickness = new Thickness(1 / Scale),
            Padding = new Thickness(Math.Max(0, pad - 2)), AcceptsReturn = true, MinWidth = t.Style.FontSize,
        };
        AutomationProperties.SetName(textField, "Text Box text");
        textField.LostKeyboardFocus += (_, _) => CommitText();
        textField.KeyDown += (_, e) => { if (e.Key == Key.Escape) { CommitText(); e.Handled = true; } };
        Add(textField, t.Start.X, t.Start.Y);
        var field = textField;
        Dispatcher.BeginInvoke(() => { field.Focus(); field.CaretIndex = field.Text.Length; }, System.Windows.Threading.DispatcherPriority.Input);
    }

    void CommitText()
    {
        if (textField is { } f) session.CommitText(f.Text);
    }

    void SyncControls(EditorState s)
    {
        syncing = true;
        HighlightTool.IsChecked = s.Tool == AnnotationKind.HighlightBox;
        ArrowTool.IsChecked = s.Tool == AnnotationKind.Arrow;
        TextTool.IsChecked = s.Tool == AnnotationKind.TextBox;
        BlurTool.IsChecked = s.Tool == AnnotationKind.BlurBox;

        Visibility Show(bool on) => on ? Visibility.Visible : Visibility.Collapsed;
        ColorControls.Visibility = Show(s.Tool != AnnotationKind.BlurBox);
        ThicknessControls.Visibility = Show(s.Tool is AnnotationKind.HighlightBox or AnnotationKind.Arrow);
        FontSizeControls.Visibility = Show(s.Tool == AnnotationKind.TextBox);
        Fill.Visibility = Show(s.Tool is AnnotationKind.HighlightBox or AnnotationKind.TextBox);
        Rounded.Visibility = Show(s.Tool == AnnotationKind.HighlightBox);

        Thickness.SelectedItem = s.Style.Thickness;
        FontSizes.SelectedItem = s.Style.FontSize;
        Fill.IsChecked = s.Style.Fill;
        Rounded.IsChecked = s.Style.Rounded;
        syncing = false;
    }

    void SetStyle(Func<ToolStyle, ToolStyle> change)
    {
        if (!syncing && state != null) session.SetStyle(change(state.Style));
    }

    void Style_Changed(object sender, RoutedEventArgs e) => SetStyle(s => s with
    {
        Thickness = Thickness.SelectedItem as double? ?? s.Thickness,
        FontSize = FontSizes.SelectedItem as double? ?? s.FontSize,
        Fill = Fill.IsChecked == true,
        Rounded = Rounded.IsChecked == true,
    });

    void CustomColor_Click(object sender, RoutedEventArgs e)
    {
        if (state == null) return;
        var c = state.Style.Color;
        using var dialog = new WinForms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb((int)c) };
        if (dialog.ShowDialog() == WinForms.DialogResult.OK)
            SetStyle(s => s with { Color = (uint)dialog.Color.ToArgb() | 0xFF000000 });
    }

    void Tool_Click(object sender, RoutedEventArgs e) => session.SelectTool(
        sender == ArrowTool ? AnnotationKind.Arrow :
        sender == TextTool ? AnnotationKind.TextBox :
        sender == BlurTool ? AnnotationKind.BlurBox : AnnotationKind.HighlightBox);

    CapturePoint At(MouseEventArgs e)
    {
        var p = e.GetPosition(Surface);
        return new CapturePoint(p.X, p.Y);
    }

    void Surface_MouseDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (textField != null) { CommitText(); return; } // a click outside ends typing
        if (e.ClickCount == 2) { session.EditText(At(e)); return; }
        session.HitTolerance = 6 / Scale;
        Surface.CaptureMouse();
        session.PointerDown(At(e));
    }

    void Surface_MouseMove(object sender, MouseEventArgs e)
    {
        if (Surface.IsMouseCaptured) session.PointerMove(At(e));
    }

    void Surface_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!Surface.IsMouseCaptured) return;
        Surface.ReleaseMouseCapture();
        session.PointerUp(At(e));
    }

    void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.FocusedElement is TextBox) return; // typing: the text field owns the keys
        var ctrl = Keyboard.Modifiers == ModifierKeys.Control;
        if (e.Key == Key.Delete) session.Delete();
        else if (ctrl && e.Key == Key.Z) session.Undo();
        else if (ctrl && e.Key == Key.Y) session.Redo();
        else if (ctrl && e.Key == Key.C) session.Copy();
        else return;
        e.Handled = true;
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

    // Access keys (Alt+C...) click without moving focus, so commit typed text first.
    void Copy_Click(object sender, RoutedEventArgs e) { CommitText(); session.Copy(); }
    void Save_Click(object sender, RoutedEventArgs e) { CommitText(); session.Save(); }
    void SaveAs_Click(object sender, RoutedEventArgs e) { CommitText(); session.SaveAs(); }
    void Retake_Click(object sender, RoutedEventArgs e) { CommitText(); session.Retake(); }
}
