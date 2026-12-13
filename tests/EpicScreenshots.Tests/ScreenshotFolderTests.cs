using EpicScreenshots.Core;

namespace EpicScreenshots.Tests;

/// Recent Captures and recycling one of them. Naming, clashes and Keep 10 are tested through the Capture Session.
public class ScreenshotFolderTests
{
    readonly FakeFileStore files = new();
    readonly FakeSettingsStore settings = new() { Stored = new Settings { ScreenshotFolder = @"C:\Shots" } };
    readonly ScreenshotFolder folder;
    static readonly RawBitmap Tiny = new(1, 1, new byte[4]);

    public ScreenshotFolderTests()
    {
        files.Folders.Add(@"C:\Shots");
        folder = new ScreenshotFolder(files, settings, new FakeClock(new DateTimeOffset(2026, 12, 8, 14, 30, 5, TimeSpan.Zero)));
    }

    void Add(string path, int minute)
    {
        files.Files[path] = Tiny;
        files.Modified[path] = new DateTime(2026, 12, 8, 14, minute, 0);
    }

    [Fact]
    public void Recent_Captures_are_the_newest_pngs_by_modified_time_whoever_named_them()
    {
        Add(@"C:\Shots\2026-12-08_14-00-00.png", 1);
        Add(@"C:\Shots\holiday.png", 3);
        Add(@"C:\Shots\2026-12-08_14-02-00.png", 2);
        Add(@"C:\Other\newer.png", 9);

        Assert.Equal([@"C:\Shots\holiday.png", @"C:\Shots\2026-12-08_14-02-00.png"], folder.Recent(2).Select(f => f.Path));
        Assert.Equal(new DateTime(2026, 12, 8, 14, 3, 0), folder.Recent(1)[0].Modified);
    }

    [Fact]
    public void Recent_Captures_of_a_missing_folder_are_empty()
    {
        Add(@"C:\Shots\a.png", 1);
        files.Folders.Clear();

        Assert.Empty(folder.Recent(12));
    }

    [Fact]
    public void Recycle_sends_the_file_to_the_Recycle_Bin()
    {
        Add(@"C:\Shots\a.png", 1);
        folder.Recycle(@"C:\Shots\a.png");

        Assert.Equal([@"C:\Shots\a.png"], files.Recycled);
        Assert.Empty(folder.Recent(12));
    }

    [Fact]
    public void Recycle_of_a_file_in_use_throws_so_Del_can_say_so()
    {
        Add(@"C:\Shots\a.png", 1);
        files.Locked.Add(@"C:\Shots\a.png");

        Assert.Throws<IOException>(() => folder.Recycle(@"C:\Shots\a.png"));
    }

    [Fact]
    public void Keep_10_skips_a_file_in_use_and_still_writes_the_new_Capture()
    {
        settings.Stored = settings.Stored with { KeepTen = true };
        for (var i = 1; i <= 10; i++) Add($@"C:\Shots\2026-12-08_14-00-{i:00}.png", i);
        files.Locked.Add(@"C:\Shots\2026-12-08_14-00-01.png");

        var path = folder.Write(Tiny);

        Assert.Equal(@"C:\Shots\2026-12-08_14-30-05.png", path);
        Assert.Contains(path, files.Files.Keys);
        Assert.Empty(files.Recycled);
    }
}
