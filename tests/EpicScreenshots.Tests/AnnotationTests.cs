using EpicScreenshots.Core;
using EpicScreenshots.Rendering;

namespace EpicScreenshots.Tests;

/// Annotations, checked through what Copy puts on the clipboard. The Capture is plain gray.
public class AnnotationTests
{
    const uint Gray = 0xFF808080;
    static readonly (byte R, byte G, byte B) Red = (0xE5, 0x39, 0x35); // default Highlight Box color

    readonly FakeScreenGrabber grabber = new(new MonitorShot(new PixelRect(0, 0, 400, 300), 1.0, Solid(400, 300, Gray)));
    readonly FakeClipboard clipboard = new();
    readonly FakeFileStore files = new();
    readonly FakeSettingsStore settings = new();
    readonly FakePickers pickers = new();
    readonly FakeView view = new();
    CaptureSession session;

    public AnnotationTests()
    {
        files.Folders.Add(@"C:\Shots");
        settings.Stored = new Settings { ScreenshotFolder = @"C:\Shots", DeleteAfterCopy = true };
        session = NewSession();
        StartCapture();
    }

    CaptureSession NewSession() => new(grabber, clipboard, files, settings, pickers, view,
        new FakeClock(DateTimeOffset.UnixEpoch), new WpfRenderer());

    /// A 200x150 Capture from the top-left corner of the gray monitor.
    void StartCapture()
    {
        session.HotkeyPressed();
        session.SelectRegion(0, new DipPoint(0, 0), new DipPoint(200, 150));
    }

    static RawBitmap Solid(int w, int h, uint argb)
    {
        var bmp = new RawBitmap(w, h, new byte[w * h * 4]);
        for (var i = 0; i < bmp.Bgra.Length; i += 4)
            (bmp.Bgra[i], bmp.Bgra[i + 1], bmp.Bgra[i + 2], bmp.Bgra[i + 3]) =
                ((byte)argb, (byte)(argb >> 8), (byte)(argb >> 16), 255);
        return bmp;
    }

    void Drag(double x1, double y1, double x2, double y2)
    {
        session.PointerDown(new CapturePoint(x1, y1));
        session.PointerMove(new CapturePoint((x1 + x2) / 2, (y1 + y2) / 2));
        session.PointerMove(new CapturePoint(x2, y2));
        session.PointerUp(new CapturePoint(x2, y2));
    }

    RawBitmap CopyOutput()
    {
        session.Copy();
        return clipboard.Images[^1];
    }

    static (byte R, byte G, byte B) Rgb(RawBitmap bmp, int x, int y)
    {
        var (b, g, r) = Pattern.At(bmp, x, y);
        return (r, g, b);
    }

    static void AssertColor((byte R, byte G, byte B) expected, RawBitmap bmp, int x, int y, int tolerance = 8)
    {
        var actual = Rgb(bmp, x, y);
        Assert.True(Math.Abs(actual.R - expected.R) <= tolerance && Math.Abs(actual.G - expected.G) <= tolerance
            && Math.Abs(actual.B - expected.B) <= tolerance, $"({x},{y}) is {actual}, expected about {expected}");
    }

    static readonly (byte, byte, byte) GrayRgb = (0x80, 0x80, 0x80);

    [Fact]
    public void A_Highlight_Box_outlines_its_area_in_the_Copy_output()
    {
        Drag(20, 20, 120, 80);
        var output = CopyOutput();

        Assert.Equal((200, 150), (output.Width, output.Height));
        AssertColor(Red, output, 21, 50);   // left edge
        AssertColor(Red, output, 118, 50);  // right edge
        AssertColor(Red, output, 70, 21);   // top edge
        AssertColor(GrayRgb, output, 70, 50); // inside: no fill by default
        AssertColor(GrayRgb, output, 10, 10); // outside
    }

    [Fact]
    public void Dragging_a_Highlight_Box_by_its_outline_moves_it()
    {
        Drag(20, 20, 120, 80);
        Drag(21, 50, 61, 70); // grab the left edge, move by (40, 20)
        var output = CopyOutput();

        AssertColor(GrayRgb, output, 21, 50);
        AssertColor(Red, output, 61, 70);   // new left edge
        AssertColor(Red, output, 158, 70);  // new right edge
        Assert.Equal(GrayRgb, Rgb(output, 100, 70)); // still no fill
    }

    [Fact]
    public void Dragging_a_corner_of_the_selected_Highlight_Box_resizes_it()
    {
        Drag(20, 20, 120, 80); // a new box is selected
        Drag(120, 80, 160, 120); // bottom-right corner
        var output = CopyOutput();

        AssertColor(GrayRgb, output, 118, 50); // old right edge
        AssertColor(Red, output, 158, 100);    // new right edge
        AssertColor(Red, output, 21, 100);     // left edge got longer
    }

    [Fact]
    public void Del_deletes_the_selected_Annotation()
    {
        Drag(20, 20, 120, 80);
        Drag(140, 20, 190, 60);
        session.PointerDown(new CapturePoint(21, 50)); // select the first again
        session.PointerUp(new CapturePoint(21, 50));
        session.Delete();
        var output = CopyOutput();

        AssertColor(GrayRgb, output, 21, 50);
        AssertColor(Red, output, 141, 40);
    }

    [Fact]
    public void Undo_and_Redo_step_through_draw_move_and_delete()
    {
        Drag(20, 20, 120, 80);     // draw
        Drag(21, 50, 61, 50);      // move right by 40
        session.Delete();          // delete
        session.Undo();            // back: moved box
        session.Undo();            // back: original box
        session.Undo();            // back: nothing
        session.Redo();            // original box again
        var output = CopyOutput();

        AssertColor(Red, output, 21, 50);
        AssertColor(GrayRgb, output, 61, 50);
    }

    [Fact]
    public void A_new_change_after_Undo_clears_Redo()
    {
        Drag(20, 20, 120, 80);
        session.Undo();
        Drag(140, 20, 190, 60);
        session.Redo(); // nothing to redo
        var output = CopyOutput();

        AssertColor(GrayRgb, output, 21, 50);
        AssertColor(Red, output, 141, 40);
    }

    [Fact]
    public void Save_and_Save_As_include_the_Annotations()
    {
        Drag(20, 20, 120, 80);
        session.Save();
        StartCapture();
        Drag(20, 20, 120, 80);
        pickers.SaveFileAnswers.Enqueue(@"E:\x.png");
        session.SaveAs();

        Assert.Equal(2, files.Files.Count);
        Assert.All(files.Files.Values, f => AssertColor(Red, f, 21, 50));
    }

    [Fact]
    public void Esc_during_Retake_keeps_the_Annotations_and_a_new_Region_drops_them()
    {
        Drag(20, 20, 120, 80);
        session.Retake();
        session.CancelRegion();
        AssertColor(Red, CopyOutput(), 21, 50);

        StartCapture();
        Drag(20, 20, 120, 80);
        session.Retake();
        StartCapture();
        AssertColor(GrayRgb, CopyOutput(), 21, 50);
    }

    static readonly (byte R, byte G, byte B) Blue = (0x1E, 0x88, 0xE5);
    static readonly ToolStyle BlueThick = new(Color: 0xFF1E88E5, Thickness: 10);

    [Fact]
    public void A_new_Highlight_Box_uses_the_chosen_color_and_thickness()
    {
        session.SetStyle(BlueThick);
        Drag(20, 20, 120, 80);
        var output = CopyOutput();

        AssertColor(Blue, output, 28, 50); // 10 px thick
        AssertColor(GrayRgb, output, 32, 50);
    }

    [Fact]
    public void Restyling_the_selected_Annotation_shows_in_the_output_and_can_be_undone()
    {
        Drag(20, 20, 120, 80);
        session.SetStyle(BlueThick);
        session.Undo();
        var undone = CopyOutput();
        AssertColor(Red, undone, 21, 50);
        AssertColor(GrayRgb, undone, 28, 50);

        StartCapture();
        Drag(20, 20, 120, 80); // drawn blue now: Tool Settings remember the restyle
        AssertColor(Blue, CopyOutput(), 28, 50);
    }

    [Fact]
    public void Fill_tints_the_inside_without_hiding_it()
    {
        session.SetStyle(new ToolStyle(Fill: true));
        Drag(20, 20, 120, 80);
        var (r, g, b) = Rgb(CopyOutput(), 70, 50);

        Assert.True(r > 0x90 && r < 0xE0 && g < 0x80, $"inside is ({r},{g},{b})"); // reddish gray
    }

    [Fact]
    public void Rounded_corners_leave_the_outer_corner_pixel_untouched()
    {
        Drag(20, 20, 120, 80);
        AssertColor(Red, CopyOutput(), 20, 20);

        StartCapture();
        session.SetStyle(new ToolStyle(Rounded: true));
        Drag(20, 20, 120, 80);
        var output = CopyOutput();
        AssertColor(GrayRgb, output, 20, 20);
        AssertColor(Red, output, 21, 50);
    }

    [Fact]
    public void Tool_Settings_survive_a_new_Capture_and_a_restart()
    {
        session.SetStyle(BlueThick);
        StartCapture();
        Assert.Equal(BlueThick, session.Style);

        session = NewSession(); // same settings store
        StartCapture();
        Assert.Equal(BlueThick, session.Style);
        Drag(20, 20, 120, 80);
        AssertColor(Blue, CopyOutput(), 28, 50);
    }

    [Fact]
    public void Selecting_an_Annotation_shows_its_style_and_kind()
    {
        session.SetStyle(BlueThick);
        Drag(20, 20, 120, 80);
        session.SelectTool(AnnotationKind.Arrow);
        session.PointerDown(new CapturePoint(25, 50));
        session.PointerUp(new CapturePoint(25, 50));

        Assert.Equal(AnnotationKind.HighlightBox, session.Tool);
        Assert.Equal(BlueThick, session.Style);
    }

    [Fact]
    public void An_Arrow_draws_a_shaft_and_a_head_at_its_end()
    {
        session.SelectTool(AnnotationKind.Arrow);
        Drag(20, 75, 180, 75);
        var output = CopyOutput();

        AssertColor(Red, output, 60, 75);       // shaft
        AssertColor(GrayRgb, output, 60, 85);   // beside the shaft
        AssertColor(Red, output, 165, 79);      // head is wider than the shaft
        AssertColor(GrayRgb, output, 30, 80);   // tail is not
    }

    [Fact]
    public void Dragging_an_Arrows_end_point_moves_just_that_end()
    {
        session.SelectTool(AnnotationKind.Arrow);
        Drag(20, 75, 180, 75);
        Drag(180, 75, 180, 140); // end point down; the arrow is now diagonal
        var output = CopyOutput();

        AssertColor(GrayRgb, output, 120, 75);
        AssertColor(Red, output, 100, 108);  // on the new line, (20,75) -> (180,140)
    }

    [Fact]
    public void An_Arrow_can_be_moved_by_its_shaft_and_restyled()
    {
        session.SelectTool(AnnotationKind.Arrow);
        Drag(20, 75, 180, 75);
        session.SelectTool(AnnotationKind.HighlightBox);
        Drag(100, 76, 100, 116); // grab the shaft, move down 40
        session.SetStyle(BlueThick);
        var output = CopyOutput();

        AssertColor(GrayRgb, output, 60, 75);
        AssertColor(Blue, output, 60, 119); // 10 px thick around y = 115
    }

    /// Black and white 2 px stripes: like small text, as high-contrast as it gets.
    void CaptureStripes()
    {
        var w = 400; var h = 300;
        var bmp = new RawBitmap(w, h, new byte[w * h * 4]);
        for (var i = 0; i < w * h; i++)
        {
            var v = (byte)(i % w / 2 % 2 == 0 ? 0 : 255);
            (bmp.Bgra[i * 4], bmp.Bgra[i * 4 + 1], bmp.Bgra[i * 4 + 2], bmp.Bgra[i * 4 + 3]) = (v, v, v, 255);
        }
        grabber.Shots[0] = grabber.Shots[0] with { Pixels = bmp };
        session.Discard();
        StartCapture();
    }

    [Fact]
    public void A_Blur_Box_flattens_high_contrast_content_under_it()
    {
        CaptureStripes();
        session.SelectTool(AnnotationKind.BlurBox);
        Drag(40, 40, 160, 110);
        var output = CopyOutput();

        var values = from y in Enumerable.Range(45, 60) from x in Enumerable.Range(45, 110) select Rgb(output, x, y).R;
        Assert.True(values.Max() - values.Min() < 16, $"range {values.Min()}..{values.Max()}");
        Assert.True(Math.Abs(Rgb(output, 20, 20).R - Rgb(output, 22, 20).R) == 255); // outside: still sharp
    }

    [Fact]
    public void A_Blur_Box_flattens_large_text_strokes_too()
    {
        // 12 px black and white stripes: strokes of a ~70 px heading.
        var w = 400; var h = 300;
        var bmp = new RawBitmap(w, h, new byte[w * h * 4]);
        for (var i = 0; i < w * h; i++)
        {
            var v = (byte)(i % w / 12 % 2 == 0 ? 0 : 255);
            (bmp.Bgra[i * 4], bmp.Bgra[i * 4 + 1], bmp.Bgra[i * 4 + 2], bmp.Bgra[i * 4 + 3]) = (v, v, v, 255);
        }
        grabber.Shots[0] = grabber.Shots[0] with { Pixels = bmp };
        session.Discard();
        StartCapture();
        session.SelectTool(AnnotationKind.BlurBox);
        Drag(20, 20, 180, 130);
        var output = CopyOutput();

        var values = from y in Enumerable.Range(30, 90) from x in Enumerable.Range(30, 140) select Rgb(output, x, y).R;
        Assert.True(values.Max() - values.Min() < 24, $"range {values.Min()}..{values.Max()}");
    }

    [Fact]
    public void A_filled_Highlight_Box_is_selected_by_clicking_inside_it()
    {
        session.SetStyle(new ToolStyle(Fill: true));
        Drag(20, 20, 120, 80);
        Drag(70, 50, 70, 100); // from inside: moves it down 50
        var output = CopyOutput();

        AssertColor(GrayRgb, output, 21, 40);
        AssertColor(Red, output, 21, 110);
    }

    [Fact]
    public void A_Blur_Box_can_be_moved_resized_and_deleted()
    {
        CaptureStripes();
        session.SelectTool(AnnotationKind.BlurBox);
        Drag(40, 40, 100, 100);
        Drag(70, 70, 120, 70);       // drag from inside: moved right by 50 -> (90,40)-(150,100)
        Drag(150, 100, 190, 140);    // bottom-right corner -> (90,40)-(190,140)
        bool Sharp(RawBitmap o, int x, int y) => Math.Abs(Rgb(o, x, y).R - Rgb(o, x + 2, y).R) == 255;

        var output = CopyOutput();
        Assert.True(Sharp(output, 50, 70));
        Assert.False(Sharp(output, 170, 120));

        StartCapture();
        Drag(40, 40, 100, 100);
        session.Delete();
        Assert.True(Sharp(CopyOutput(), 70, 70));
    }

    void PlaceText(double x, double y, string text)
    {
        session.SelectTool(AnnotationKind.TextBox);
        session.PointerDown(new CapturePoint(x, y));
        session.PointerUp(new CapturePoint(x, y));
        session.CommitText(text);
    }

    static int ChangedPixels(RawBitmap a, RawBitmap b, int left, int top, int right, int bottom) =>
        (from y in Enumerable.Range(top, bottom - top) from x in Enumerable.Range(left, right - left)
         where Pattern.At(a, x, y) != Pattern.At(b, x, y) select 1).Count();

    RawBitmap PlainCapture()
    {
        StartCapture();
        return CopyOutput();
    }

    [Fact]
    public void A_Text_Box_puts_text_at_the_click_and_its_fill_covers_its_bounds()
    {
        var plain = PlainCapture();

        StartCapture();
        PlaceText(20, 20, "Hello");
        var text = CopyOutput();
        Assert.InRange(ChangedPixels(plain, text, 20, 20, 120, 60), 30, 2000); // glyphs, not a filled block
        Assert.Equal(0, ChangedPixels(plain, text, 0, 80, 200, 150));

        StartCapture();
        session.SetStyle(new ToolStyle(Fill: true));
        PlaceText(20, 20, "Hello");
        var filled = CopyOutput();
        Assert.True(ChangedPixels(plain, filled, 22, 22, 40, 30) > 100); // background, even between glyphs
    }

    [Fact]
    public void Editing_a_Text_Box_and_undoing_restores_the_old_text()
    {
        StartCapture();
        PlaceText(20, 20, "Hello");
        var hello = CopyOutput();

        StartCapture();
        PlaceText(20, 20, "Hello");
        session.EditText(new CapturePoint(30, 30));
        session.CommitText("Goodbye, world");
        var goodbye = CopyOutput();
        Assert.NotEqual(hello.Bgra, goodbye.Bgra);

        StartCapture();
        PlaceText(20, 20, "Hello");
        session.EditText(new CapturePoint(30, 30));
        session.CommitText("Goodbye, world");
        session.Undo();
        Assert.Equal(hello.Bgra, CopyOutput().Bgra);
    }

    [Fact]
    public void While_typing_the_Editor_shows_the_Text_Box_as_a_field_not_as_an_Annotation()
    {
        PlaceText(20, 20, "Hello");
        session.EditText(new CapturePoint(30, 30));

        Assert.Equal("Hello", view.State!.EditingText!.Text);
        Assert.Empty(view.State.Annotations);

        session.CommitText("Hi");
        Assert.Null(view.State.EditingText);
        Assert.Equal("Hi", Assert.Single(view.State.Annotations).Text);
    }

    [Fact]
    public void An_empty_Text_Box_is_not_added_and_emptying_one_deletes_it()
    {
        var plain = PlainCapture();

        StartCapture();
        PlaceText(20, 20, "");
        Assert.Equal(plain.Bgra, CopyOutput().Bgra);

        StartCapture();
        PlaceText(20, 20, "Hello");
        session.EditText(new CapturePoint(30, 30));
        session.CommitText("");
        Assert.Equal(plain.Bgra, CopyOutput().Bgra);
    }

    [Fact]
    public void A_Text_Box_can_be_moved_and_restyled()
    {
        StartCapture();
        PlaceText(20, 90, "Hello");
        var expected = CopyOutput();

        StartCapture();
        PlaceText(20, 20, "Hello");
        Drag(30, 30, 30, 100); // move down 70
        var moved = CopyOutput();
        Assert.Equal(expected.Bgra, moved.Bgra);

        StartCapture();
        PlaceText(20, 20, "Hello");
        session.SetStyle(new ToolStyle(FontSize: 48));
        var bigger = CopyOutput();
        var plain = PlainCapture();
        Assert.True(ChangedPixels(plain, bigger, 20, 20, 200, 90) > ChangedPixels(plain, expected, 20, 90, 200, 150));
    }

    [Fact]
    public void Several_Highlight_Boxes_can_be_drawn_and_dragging_inside_one_draws_another()
    {
        Drag(20, 20, 180, 140);
        Drag(60, 60, 100, 100); // inside the first box, away from its outline
        var output = CopyOutput();

        AssertColor(Red, output, 21, 80);
        AssertColor(Red, output, 61, 80);
    }

    // Number Badges. Default size 24: a 36 px circle centered on the click.
    void Click(double x, double y)
    {
        session.PointerDown(new CapturePoint(x, y));
        session.PointerUp(new CapturePoint(x, y));
    }

    string[] BadgeNumbers() => view.State!.Annotations.Where(a => a.Kind == AnnotationKind.NumberBadge).Select(a => a.Text).ToArray();

    [Fact]
    public void Each_click_with_the_Number_Badge_tool_places_the_next_number()
    {
        session.SelectTool(AnnotationKind.NumberBadge);
        Click(30, 30);
        Click(90, 30);
        Click(150, 30);

        Assert.Equal(["1", "2", "3"], BadgeNumbers());
    }

    [Fact]
    public void After_deleting_a_badge_the_next_one_is_still_one_more_than_the_highest()
    {
        session.SelectTool(AnnotationKind.NumberBadge);
        Click(30, 30);
        Click(90, 30);
        Click(150, 30);
        Click(90, 30);              // selects badge 2
        session.Delete();
        session.SelectTool(AnnotationKind.NumberBadge);
        Click(90, 100);

        Assert.Equal(["1", "3", "4"], BadgeNumbers());
    }

    [Fact]
    public void Placing_a_badge_is_one_undo_step()
    {
        session.SelectTool(AnnotationKind.NumberBadge);
        Click(30, 30);
        Click(90, 30);
        session.Undo();

        Assert.Equal(["1"], BadgeNumbers());
    }

    [Fact]
    public void A_Number_Badge_is_a_filled_circle_in_its_color_in_the_Copy_output()
    {
        session.SelectTool(AnnotationKind.NumberBadge);
        Click(100, 75);
        var output = CopyOutput();

        AssertColor(Red, output, 100 - 13, 75);      // inside the circle, left of the number
        AssertColor(GrayRgb, output, 100 - 22, 75);  // outside its 18 px radius
    }

    // Spotlight: everything outside is dimmed (gray 0x80 becomes about 0x39 under 55% black).
    static readonly (byte, byte, byte) DimmedGray = (0x39, 0x39, 0x39);

    [Fact]
    public void A_Spotlight_dims_everything_outside_it_and_leaves_the_inside_alone()
    {
        session.SelectTool(AnnotationKind.Spotlight);
        Drag(50, 40, 150, 110);
        var output = CopyOutput();

        AssertColor(GrayRgb, output, 100, 75);
        AssertColor(DimmedGray, output, 20, 20);
        AssertColor(DimmedGray, output, 180, 130);
    }

    [Fact]
    public void Several_Spotlights_all_stay_bright()
    {
        session.SelectTool(AnnotationKind.Spotlight);
        Drag(10, 10, 60, 60);
        Drag(120, 80, 190, 140);
        var output = CopyOutput();

        AssertColor(GrayRgb, output, 35, 35);
        AssertColor(GrayRgb, output, 155, 110);
        AssertColor(DimmedGray, output, 90, 70);
    }

    [Fact]
    public void Other_Annotations_stay_bright_outside_a_Spotlight()
    {
        Drag(10, 10, 60, 60);                  // a red Highlight Box, drawn first
        session.SelectTool(AnnotationKind.Spotlight);
        Drag(100, 60, 190, 140);
        var output = CopyOutput();

        AssertColor(Red, output, 11, 30);      // on the box's 4 px outline
    }
}
