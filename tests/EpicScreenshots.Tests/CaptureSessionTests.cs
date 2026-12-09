using EpicScreenshots.Core;
using EpicScreenshots.Rendering;

namespace EpicScreenshots.Tests;

public class CaptureSessionTests
{
    // Monitor 0: primary 1920x1080 at 100%. Monitor 1: 2560x1440 at 150%, to the right.
    readonly FakeScreenGrabber grabber = new(
        new MonitorShot(new PixelRect(0, 0, 1920, 1080), 1.0, Pattern.Monitor(0, 1920, 1080)),
        new MonitorShot(new PixelRect(1920, 0, 2560, 1440), 1.5, Pattern.Monitor(1, 2560, 1440)));
    readonly FakeClipboard clipboard = new();
    readonly FakeFileStore files = new();
    readonly FakeSettingsStore settings = new();
    readonly FakePickers pickers = new();
    readonly FakeView view = new();
    readonly FakeClock clock = new(new DateTimeOffset(2026, 12, 8, 14, 30, 5, TimeSpan.Zero));
    readonly CaptureSession session;

    public CaptureSessionTests()
    {
        files.Folders.Add(@"C:\Shots");
        settings.Stored = new Settings { ScreenshotFolder = @"C:\Shots" };
        session = new CaptureSession(grabber, clipboard, files, settings, pickers, view, clock, new WpfRenderer());
    }

    static void AssertCropOf(RawBitmap image, int monitor, int left, int top, int width, int height)
    {
        Assert.Equal((width, height), (image.Width, image.Height));
        var source = Pattern.Monitor(monitor, left + width, top + height);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                Assert.Equal(Pattern.At(source, left + x, top + y), Pattern.At(image, x, y));
    }

    [Fact]
    public void Drag_then_Copy_puts_exactly_the_Regions_pixels_on_the_clipboard()
    {
        session.HotkeyPressed();
        session.SelectRegion(0, new DipPoint(100, 50), new DipPoint(400, 250));
        session.Copy();

        var image = Assert.Single(clipboard.Images);
        AssertCropOf(image, monitor: 0, left: 100, top: 50, width: 300, height: 200);
        Assert.False(view.EditorVisible);
    }

    void CaptureOnPrimary()
    {
        session.HotkeyPressed();
        session.SelectRegion(0, new DipPoint(10, 20), new DipPoint(110, 70));
    }

    [Fact]
    public void Copy_also_writes_a_png_named_by_date_and_time_to_the_Screenshot_Folder()
    {
        CaptureOnPrimary();
        session.Copy();

        var (path, image) = Assert.Single(files.Files);
        Assert.Equal(@"C:\Shots\2026-12-08_14-30-05.png", path);
        Assert.Same(Assert.Single(clipboard.Images), image);
    }

    [Fact]
    public void Copy_with_Delete_After_Copy_on_writes_no_file()
    {
        settings.Stored = settings.Stored with { DeleteAfterCopy = true };
        CaptureOnPrimary();
        session.Copy();

        Assert.Empty(files.Files);
        Assert.Single(clipboard.Images);
    }

    [Fact]
    public void Two_Captures_in_the_same_second_do_not_overwrite_each_other()
    {
        CaptureOnPrimary();
        session.Copy();
        CaptureOnPrimary();
        session.Copy();

        Assert.Equal(2, files.Files.Count);
        Assert.Contains(@"C:\Shots\2026-12-08_14-30-05.png", files.Files.Keys);
        Assert.Contains(@"C:\Shots\2026-12-08_14-30-05 (2).png", files.Files.Keys);
    }

    [Fact]
    public void Save_writes_to_the_Screenshot_Folder_without_touching_the_clipboard_and_closes_the_Editor()
    {
        settings.Stored = settings.Stored with { DeleteAfterCopy = true }; // Save ignores it
        CaptureOnPrimary();
        session.Save();

        var (path, image) = Assert.Single(files.Files);
        Assert.Equal(@"C:\Shots\2026-12-08_14-30-05.png", path);
        AssertCropOf(image, monitor: 0, left: 10, top: 20, width: 100, height: 50);
        Assert.Empty(clipboard.Images);
        Assert.False(view.EditorVisible);
    }

    [Fact]
    public void Save_As_writes_to_the_chosen_path_and_closes_the_Editor()
    {
        pickers.SaveFileAnswers.Enqueue(@"E:\elsewhere\bug.png");
        CaptureOnPrimary();
        session.SaveAs();

        Assert.Equal("2026-12-08_14-30-05.png", Assert.Single(pickers.SuggestedNames));
        Assert.Equal(@"E:\elsewhere\bug.png", Assert.Single(files.Files).Key);
        Assert.Empty(clipboard.Images);
        Assert.False(view.EditorVisible);
    }

    [Fact]
    public void Cancelling_Save_As_keeps_the_Editor_open()
    {
        pickers.SaveFileAnswers.Enqueue(null);
        CaptureOnPrimary();
        session.SaveAs();

        Assert.Empty(files.Files);
        Assert.True(view.EditorVisible);

        session.Copy(); // the Capture is still there
        Assert.Single(clipboard.Images);
    }

    [Fact]
    public void Discard_writes_nothing_and_leaves_the_clipboard_alone()
    {
        CaptureOnPrimary();
        session.Discard();

        Assert.Empty(files.Files);
        Assert.Empty(clipboard.Images);
        Assert.False(view.EditorVisible);
    }

    [Fact]
    public void Save_with_a_missing_Screenshot_Folder_asks_for_a_new_one_and_writes_there()
    {
        files.Folders.Clear();
        pickers.FolderAnswers.Enqueue(@"D:\New");
        CaptureOnPrimary();
        session.Save();

        Assert.Equal(@"D:\New\2026-12-08_14-30-05.png", Assert.Single(files.Files).Key);
        Assert.Equal(@"D:\New", settings.Stored.ScreenshotFolder);
        Assert.False(view.EditorVisible);
    }

    [Fact]
    public void Save_with_a_missing_folder_and_the_picker_cancelled_keeps_the_Editor_open()
    {
        files.Folders.Clear();
        pickers.FolderAnswers.Enqueue(null);
        CaptureOnPrimary();
        session.Save();

        Assert.Empty(files.Files);
        Assert.True(view.EditorVisible);
        Assert.Equal(@"C:\Shots", settings.Stored.ScreenshotFolder);
    }

    [Fact]
    public void A_drag_past_the_monitor_edge_is_clamped_to_the_monitor_where_it_started()
    {
        session.HotkeyPressed();
        // From near the primary's right edge, 300 DIPs further right onto the next monitor.
        session.SelectRegion(0, new DipPoint(1800, 900), new DipPoint(2100, 1200));
        session.Copy();

        AssertCropOf(Assert.Single(clipboard.Images), monitor: 0, left: 1800, top: 900, width: 120, height: 180);
    }

    [Fact]
    public void A_drag_up_and_left_selects_the_same_Region()
    {
        session.HotkeyPressed();
        session.SelectRegion(0, new DipPoint(400, 250), new DipPoint(100, 50));
        session.Copy();

        AssertCropOf(Assert.Single(clipboard.Images), monitor: 0, left: 100, top: 50, width: 300, height: 200);
    }

    [Fact]
    public void On_a_150_percent_monitor_the_Capture_has_the_Regions_physical_pixel_size()
    {
        session.HotkeyPressed();
        session.SelectRegion(1, new DipPoint(100, 100), new DipPoint(300, 200));
        session.Copy();

        AssertCropOf(Assert.Single(clipboard.Images), monitor: 1, left: 150, top: 150, width: 300, height: 150);
    }

    [Fact]
    public void Esc_closes_the_Frozen_Screens_without_a_Capture()
    {
        session.HotkeyPressed();
        session.CancelRegion();

        Assert.False(view.FrozenScreensOpen);
        Assert.Equal(0, view.EditorOpens);

        session.Copy(); // nothing to copy: ignored
        Assert.Empty(clipboard.Images);
    }

    [Fact]
    public void A_click_without_a_drag_keeps_the_Frozen_Screens_open()
    {
        session.HotkeyPressed();
        session.SelectRegion(0, new DipPoint(100, 100), new DipPoint(100, 100));

        Assert.True(view.FrozenScreensOpen);
        Assert.Equal(0, view.EditorOpens);
    }

    public static TheoryData<string> RetakeTriggers => ["button", "hotkey"];

    void StartRetake(string trigger)
    {
        if (trigger == "button") session.Retake();
        else session.HotkeyPressed();
    }

    [Theory, MemberData(nameof(RetakeTriggers))]
    public void Retake_hides_the_Editor_before_the_screens_are_grabbed(string trigger)
    {
        grabber.EditorVisible = () => view.EditorVisible;
        CaptureOnPrimary();
        StartRetake(trigger);

        Assert.Equal([false, false], grabber.EditorVisibleAtGrab);
        Assert.True(view.FrozenScreensOpen);
    }

    [Theory, MemberData(nameof(RetakeTriggers))]
    public void Esc_during_Retake_brings_back_the_old_Capture(string trigger)
    {
        CaptureOnPrimary();
        StartRetake(trigger);
        session.CancelRegion();

        Assert.True(view.EditorVisible);
        session.Copy();
        AssertCropOf(Assert.Single(clipboard.Images), monitor: 0, left: 10, top: 20, width: 100, height: 50);
    }

    [Theory, MemberData(nameof(RetakeTriggers))]
    public void A_new_Region_during_Retake_replaces_the_old_Capture(string trigger)
    {
        CaptureOnPrimary();
        StartRetake(trigger);
        session.SelectRegion(1, new DipPoint(0, 0), new DipPoint(20, 10));
        session.Copy();

        AssertCropOf(Assert.Single(clipboard.Images), monitor: 1, left: 0, top: 0, width: 30, height: 15);
        Assert.Single(files.Files);
    }

    [Fact]
    public void Finishing_actions_during_Retake_are_ignored()
    {
        CaptureOnPrimary();
        session.Retake();
        session.Copy();
        session.Save();
        session.Discard();

        Assert.Empty(clipboard.Images);
        Assert.Empty(files.Files);
        session.CancelRegion();
        Assert.True(view.EditorVisible);
    }

    [Fact]
    public void Hotkey_while_the_Save_As_picker_is_open_is_ignored()
    {
        pickers.SaveFileAnswers.Enqueue(@"E:ug.png");
        pickers.WhilePrompting = session.HotkeyPressed;
        CaptureOnPrimary();
        session.SaveAs();

        Assert.Equal(1, grabber.Grabs);
        Assert.Single(files.Files);
        Assert.False(view.FrozenScreensOpen);
    }

    [Fact]
    public void Hotkey_while_the_Frozen_Screens_are_up_does_not_grab_again()
    {
        session.HotkeyPressed();
        session.HotkeyPressed();

        Assert.Equal(1, grabber.Grabs);
    }

    [Fact]
    public void First_start_with_the_folder_picker_cancelled_does_not_start()
    {
        settings.Stored = new Settings();
        pickers.FolderAnswers.Enqueue(null);

        Assert.False(session.Start());
        Assert.Null(settings.Stored.ScreenshotFolder);
    }

    [Fact]
    public void First_start_with_a_folder_chosen_stores_it()
    {
        settings.Stored = new Settings();
        pickers.FolderAnswers.Enqueue(@"D:\Pics");

        Assert.True(session.Start());
        Assert.Equal(@"D:\Pics", settings.Stored.ScreenshotFolder);
        Assert.False(settings.Stored.DeleteAfterCopy);
    }

    [Fact]
    public void Start_with_a_folder_set_does_not_ask()
    {
        Assert.True(session.Start());
        Assert.Equal(0, pickers.FolderPrompts);
    }

    // A browser on the primary monitor: the window, and its page area below tabs, address bar and bookmarks.
    static readonly WindowArea Browser = new(new PixelRect(100, 50, 800, 600),
        [new PixelRect(100, 50, 800, 120), new PixelRect(100, 170, 800, 480)]);

    [Fact]
    public void Clicking_a_Window_Area_captures_the_smallest_window_part_under_the_cursor()
    {
        grabber.Areas.Add(Browser);
        session.HotkeyPressed();
        session.SelectArea(0, new DipPoint(400, 300));
        session.Copy();

        AssertCropOf(Assert.Single(clipboard.Images), monitor: 0, left: 100, top: 170, width: 800, height: 480);
    }

    [Fact]
    public void The_topmost_window_wins_over_a_smaller_window_behind_it()
    {
        grabber.Areas.Add(new WindowArea(new PixelRect(0, 0, 1000, 800), []));   // on top, no parts
        grabber.Areas.Add(Browser);                                          // behind it
        session.HotkeyPressed();
        session.SelectArea(0, new DipPoint(400, 300));
        session.Copy();

        AssertCropOf(Assert.Single(clipboard.Images), monitor: 0, left: 0, top: 0, width: 1000, height: 800);
    }

    [Fact]
    public void A_Window_Area_on_a_scaled_monitor_is_clipped_to_that_monitor()
    {
        // A window hanging off the left edge of the 150% monitor (starts at x 1920 on the virtual desktop).
        grabber.Areas.Add(new WindowArea(new PixelRect(1720, 100, 700, 400), []));
        session.HotkeyPressed();
        Assert.Equal(new PixelRect(0, 100, 500, 400), session.AreaAt(1, new DipPoint(100, 100))); // 150 px, 150 px
        session.SelectArea(1, new DipPoint(100, 100));
        session.Copy();

        AssertCropOf(Assert.Single(clipboard.Images), monitor: 1, left: 0, top: 100, width: 500, height: 400);
    }

    [Fact]
    public void Clicking_where_there_is_no_Window_Area_captures_nothing_and_keeps_the_screens_frozen()
    {
        grabber.Areas.Add(Browser);
        session.HotkeyPressed();
        Assert.Null(session.AreaAt(0, new DipPoint(1500, 900)));
        session.SelectArea(0, new DipPoint(1500, 900));

        Assert.False(view.EditorVisible);
        session.SelectRegion(0, new DipPoint(10, 10), new DipPoint(60, 40)); // still frozen: a drag still works
        Assert.True(view.EditorVisible);
    }

    // Keep 10. The clock stands still, so the Captures are "…14-30-05.png", "… (2).png", "… (3).png" and so on.
    void CopyCaptures(int count)
    {
        for (var i = 0; i < count; i++) { CaptureOnPrimary(); session.Copy(); }
    }

    static readonly RawBitmap Tiny = new(1, 1, new byte[4]);

    [Fact]
    public void With_Keep_10_on_the_11th_Capture_sends_the_oldest_to_the_Recycle_Bin()
    {
        settings.Stored = settings.Stored with { KeepTen = true };
        CopyCaptures(11);

        Assert.Equal([@"C:\Shots\2026-12-08_14-30-05.png"], files.Recycled);
        Assert.Equal(10, files.Files.Count);
        Assert.Contains(@"C:\Shots\2026-12-08_14-30-05 (11).png", files.Files.Keys);
    }

    [Fact]
    public void Keep_10_never_touches_files_EpicScreenshots_did_not_name()
    {
        files.Files[@"C:\Shots\holiday.png"] = Tiny;
        files.Files[@"C:\Shots\2020-01-01 notes.png"] = Tiny;
        settings.Stored = settings.Stored with { KeepTen = true };
        CopyCaptures(12);

        Assert.Equal(2, files.Recycled.Count);
        Assert.Contains(@"C:\Shots\holiday.png", files.Files.Keys);
        Assert.Contains(@"C:\Shots\2020-01-01 notes.png", files.Files.Keys);
    }

    [Fact]
    public void Keep_10_is_off_on_first_start()
    {
        CopyCaptures(11);

        Assert.Empty(files.Recycled);
        Assert.Equal(11, files.Files.Count);
    }

    [Fact]
    public void Keep_10_prunes_after_Save_but_not_after_Save_As()
    {
        CopyCaptures(11);                               // with Keep 10 still off
        settings.Stored = settings.Stored with { KeepTen = true };

        CaptureOnPrimary();
        pickers.SaveFileAnswers.Enqueue(@"C:\Shots\special.png");
        session.SaveAs();
        Assert.Empty(files.Recycled);

        CaptureOnPrimary();
        session.Save();                                 // 12 own Captures now: the two oldest go
        Assert.Equal([@"C:\Shots\2026-12-08_14-30-05.png", @"C:\Shots\2026-12-08_14-30-05 (2).png"], files.Recycled);
    }

    // Finish notes. CaptureOnPrimary makes a 100 x 50 Capture.
    [Fact]
    public void Copy_Save_and_Save_As_each_leave_a_short_note()
    {
        CaptureOnPrimary();
        session.Copy();
        CaptureOnPrimary();
        session.Save();
        CaptureOnPrimary();
        pickers.SaveFileAnswers.Enqueue(@"E:\elsewhere\bug.png");
        session.SaveAs();

        Assert.Equal(["Copied 100 × 50", "Saved 100 × 50", "Saved 100 × 50"], view.Notes);
    }

    [Fact]
    public void Discard_and_a_cancelled_Save_As_leave_no_note()
    {
        CaptureOnPrimary();
        pickers.SaveFileAnswers.Enqueue(null);
        session.SaveAs();
        session.Discard();

        Assert.Empty(view.Notes);
    }

    // Instant Copy: Shift held on the Frozen Screen.
    [Fact]
    public void Shift_click_on_a_Window_Area_copies_it_without_opening_the_Editor()
    {
        grabber.Areas.Add(Browser);
        session.HotkeyPressed();
        session.SelectArea(0, new DipPoint(400, 300), instantCopy: true);

        AssertCropOf(Assert.Single(clipboard.Images), monitor: 0, left: 100, top: 170, width: 800, height: 480);
        Assert.Equal(0, view.EditorOpens);
        Assert.False(view.FrozenScreensOpen);
        Assert.Single(files.Files);                       // Copy's rules: the file too
        Assert.Equal(["Copied 800 × 480"], view.Notes);
    }

    [Fact]
    public void Shift_drag_copies_the_Region_without_opening_the_Editor_and_honors_Delete_After_Copy()
    {
        settings.Stored = settings.Stored with { DeleteAfterCopy = true };
        session.HotkeyPressed();
        session.SelectRegion(0, new DipPoint(100, 50), new DipPoint(400, 250), instantCopy: true);

        AssertCropOf(Assert.Single(clipboard.Images), monitor: 0, left: 100, top: 50, width: 300, height: 200);
        Assert.Equal(0, view.EditorOpens);
        Assert.Empty(files.Files);
    }
}
