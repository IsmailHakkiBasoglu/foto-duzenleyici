using System.Globalization;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Görüntüleyici: gezinme, seriler, işaret, RAW, bilgi paneli, döndürme, kapanış.</summary>
public class ViewerViewModelTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "fd_vw_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();
    readonly DateTime _now = new(2026, 11, 30, 9, 5, 7);
    MediaDetails _details = MediaDetails.Empty;

    public ViewerViewModelTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, true); } catch { }
        try { Directory.Delete(_root + "_log", true); } catch { }
    }

    int _n;

    MonthPhoto Photo(int second = 0, FileKind kind = FileKind.Photo, IReadOnlyList<MediaFile>? raws = null)
    {
        var name = $"{++_n:D4}" + (kind == FileKind.Video ? ".mp4" : ".jpg");
        var p = Path.Combine(_root, name);
        var taken = new DateTime(2026, 8, 14, 10, 0, 0).AddSeconds(second);
        File.WriteAllBytes(p, kind == FileKind.Video ? TestMedia.Mp4(taken) : TestMedia.Jpeg("FUJIFILM", taken, model: "X-T5", orientation: 1));
        var f = new MediaFile
        {
            Path = p, Size = new FileInfo(p).Length, Kind = kind, Taken = taken, DateSource = DateSource.Exif,
            Make = "FUJIFILM", Model = "X-T5", Orientation = 1,
        };
        return new MonthPhoto(f, raws ?? Array.Empty<MediaFile>(), false);
    }

    MediaFile Raw()
    {
        var p = Path.Combine(_root, $"{++_n:D4}.raf");
        File.WriteAllBytes(p, new byte[10]);
        return new MediaFile { Path = p, Size = 10, Kind = FileKind.Raw };
    }

    List<MonthPhoto> Photos(int n) => Enumerable.Range(0, n).Select(i => Photo(i * 60)).ToList();

    /// <summary>Galerideki gibi yığın: seri karelerine Burst atanır, başa StackCount.</summary>
    static MonthPhoto Stack(List<MonthPhoto> frames)
    {
        foreach (var f in frames) f.Burst = frames;
        frames[0].StackCount = frames.Count;
        return frames[0];
    }

    ViewerViewModel Viewer(IReadOnlyList<MonthPhoto> items, MonthPhoto? start = null, IReadOnlyList<MonthPhoto>? all = null)
    {
        var marks = new MarkSession(_f.Services, _root, _root + "_log", () => all ?? items);
        marks.Refresh();
        return new ViewerViewModel(_f.Services, _f.Settings.Stored, items, start ?? items[0], marks, _root, _ => _details, () => _now);
    }

    // ── Gezinme ──────────────────────────────────────────────────

    [Fact]
    public void Next_Previous_Bounds()
    {
        var p = Photos(3);
        var v = Viewer(p);
        v.PreviousCommand.Execute(null);
        Assert.Same(p[0], v.Current);
        v.NextCommand.Execute(null);
        v.NextCommand.Execute(null);
        v.NextCommand.Execute(null);
        Assert.Same(p[2], v.Current);
        v.FirstCommand.Execute(null);
        Assert.Same(p[0], v.Current);
        v.LastCommand.Execute(null);
        Assert.Same(p[2], v.Current);
    }

    [Fact]
    public void Position_Text()
    {
        var p = Enumerable.Range(0, 1284).Select(_ => new MonthPhoto(new MediaFile { Path = TestPaths.W($@"C:\x\{Guid.NewGuid():N}.png"), Kind = FileKind.Photo }, Array.Empty<MediaFile>(), false)).ToList();
        var v = Viewer(p, p[2]);
        Assert.Equal("3 / 1.284", v.Position);
        Assert.Same(p[3], v.Next1);
    }

    [Fact]
    public void StackItem_ShowsFirstFrame_BurstNav()
    {
        var burst = Enumerable.Range(0, 12).Select(i => Photo(i)).ToList();
        var head = Stack(burst);
        var after = Photo(100);
        var v = Viewer([head, after]);

        Assert.Same(burst[0], v.Current);
        Assert.True(v.HasBurst);
        Assert.Equal("1 / 12", v.BurstPosition);
        v.BurstNextCommand.Execute(null);
        Assert.Same(burst[1], v.Current);
        Assert.Equal("2 / 12", v.BurstPosition);
        Assert.Equal("1 / 2", v.Position);
        v.NextCommand.Execute(null);
        Assert.Same(after, v.Current);
        Assert.False(v.HasBurst);
        v.PreviousCommand.Execute(null);
        Assert.Same(burst[0], v.Current);
    }

    [Fact]
    public void UnstackedBurstFrame_StripStillWorks()
    {
        var burst = Enumerable.Range(0, 3).Select(i => Photo(i)).ToList();
        foreach (var f in burst) f.Burst = burst;
        var v = Viewer(burst);
        Assert.True(v.HasBurst);
        v.BurstNextCommand.Execute(null);
        Assert.Same(burst[1], v.Current);
        Assert.Equal("2 / 3", v.Position);
        v.ShowFrameCommand.Execute(burst[2]);
        Assert.Equal("3 / 3", v.Position);
    }

    [Fact]
    public void Start_HiddenFrame_OpensItsStack()
    {
        var burst = Enumerable.Range(0, 4).Select(i => Photo(i)).ToList();
        var head = Stack(burst);
        var v = Viewer([Photo(100), head], burst[2]);
        Assert.Same(burst[2], v.Current);
        Assert.Equal("2 / 2", v.Position);
    }

    // ── İşaret ───────────────────────────────────────────────────

    [Fact]
    public void MarkAndNext_MarksShownFrameOnly()
    {
        var burst = Enumerable.Range(0, 3).Select(i => Photo(i)).ToList();
        var head = Stack(burst);
        var v = Viewer([head], all: burst);
        v.BurstNextCommand.Execute(null);
        v.MarkAndNextCommand.Execute(null);

        Assert.False(burst[0].Marked);
        Assert.True(burst[1].Marked);
        Assert.Equal(1, v.Marks.MarkedCount);
        Assert.Same(burst[2], v.Current); // seride sonraki kareye geçer
    }

    [Fact]
    public void DiscardAndKeep_SetMarks()
    {
        var p = Photos(2);
        var v = Viewer(p);
        v.DiscardAndNextCommand.Execute(null);
        Assert.True(p[0].Marked);
        Assert.Same(p[1], v.Current);
        v.PreviousCommand.Execute(null);
        v.KeepAndNextCommand.Execute(null);
        Assert.False(p[0].Marked);
    }

    // ── RAW ──────────────────────────────────────────────────────

    [Fact]
    public void ToggleRaw_OnlyWithRaw()
    {
        var raw = Raw();
        var a = Photo(0);
        var b = Photo(60, raws: [raw]);
        var v = Viewer([a, b]);
        v.ToggleRawCommand.Execute(null);
        Assert.False(v.ShowingRaw);
        Assert.Same(a.File, v.DisplayFile);

        v.NextCommand.Execute(null);
        v.ToggleRawCommand.Execute(null);
        Assert.True(v.ShowingRaw);
        Assert.Same(raw, v.DisplayFile);
        Assert.False(v.CanRotate);
        Assert.Equal("RAW döndürülmez", v.RotateReason);

        v.PreviousCommand.Execute(null);
        Assert.False(v.ShowingRaw);
    }

    // ── Bilgi paneli ─────────────────────────────────────────────

    [Fact]
    public void ToggleInfo_PersistsSetting()
    {
        Assert.True(_f.Settings.Stored.ViewerInfoOpen);
        var v = Viewer(Photos(1));
        Assert.True(v.IsInfoOpen);
        v.ToggleInfoCommand.Execute(null);
        Assert.False(v.IsInfoOpen);
        Assert.False(_f.Settings.Stored.ViewerInfoOpen);
        Assert.True(_f.Settings.Saves > 0);
    }

    [Fact]
    public void InfoRows_FromDetails()
    {
        _details = MediaDetails.Empty with { Iso = 160 };
        var v = Viewer(Photos(1));
        Assert.Contains(v.InfoRows, r => r.Label == "Ayarlar" && r.Text == "ISO 160");
        Assert.Equal(Path.GetDirectoryName(v.Current!.File.Path), v.Folder);
    }

    [Fact]
    public void OpenMap_CallsShell()
    {
        var v = Viewer(Photos(1));
        Assert.Null(v.Coordinates);
        Assert.False(v.OpenMapCommand.CanExecute(null));

        _details = MediaDetails.Empty with { Latitude = 41.0082, Longitude = 28.9784 };
        var w = Viewer(Photos(1));
        Assert.Equal("41.00820, 28.97840", w.Coordinates);
        Assert.True(w.OpenMapCommand.CanExecute(null));
        w.OpenMapCommand.Execute(null);
        Assert.Equal(["https://www.openstreetmap.org/?mlat=41.00820&mlon=28.97840#map=16/41.00820/28.97840"], _f.Shell.Urls);
    }

    [Fact]
    public void RevealAndOpenDefault_UseShell()
    {
        var v = Viewer(Photos(1));
        v.RevealFileCommand.Execute(null);
        v.OpenDefaultCommand.Execute(null);
        Assert.Equal([v.Current!.File.Path], _f.Shell.Revealed);
        Assert.Equal([v.Current!.File.Path], _f.Shell.Files);
    }

    // ── Döndürme ─────────────────────────────────────────────────

    [Fact]
    public void RotateRight_WritesJournalAndUpdates()
    {
        var v = Viewer(Photos(1));
        var f = v.Current!.File;
        Assert.True(v.CanRotate, v.RotateReason);
        int rotated = 0;
        v.FileRotated += x => { Assert.Same(f, x); rotated++; };

        v.RotateRightCommand.Execute(null);

        Assert.True(v.RotateError is null, v.RotateError);
        Assert.Equal(6, f.Orientation);
        Assert.Equal(6, OrientationWriter.Check(f.Path).Current);
        Assert.Equal(1, rotated);
        Assert.Equal(Path.Combine(_root, "_Gunluk", "Dondur-20261130-090507.jsonl"), v.JournalPath);
        var e = Assert.Single(RotationJournal.Read(v.JournalPath!));
        Assert.Equal((1, 6), (e.From, e.To));

        v.RotateLeftCommand.Execute(null);
        v.MirrorCommand.Execute(null);
        Assert.Equal(2, f.Orientation);
        Assert.Equal(3, RotationJournal.Read(v.JournalPath!).Count);
    }

    [Fact]
    public void Rotate_Video_Disabled()
    {
        var v = Viewer([Photo(0, FileKind.Video)]);
        Assert.False(v.CanRotate);
        Assert.Equal("Videolar döndürülmez", v.RotateReason);
        v.RotateRightCommand.Execute(null);
        Assert.Null(v.JournalPath);
    }

    [Fact]
    public void Rotate_WriteFails_NoJournalLine()
    {
        var v = Viewer(Photos(1));
        var f = v.Current!.File;
        using (new FileStream(f.Path, FileMode.Open, FileAccess.Read, FileShare.None))
            v.RotateRightCommand.Execute(null);
        Assert.NotNull(v.RotateError);
        Assert.Null(v.JournalPath);
        Assert.Equal(1, f.Orientation);

        v.RotateRightCommand.Execute(null);
        Assert.Null(v.RotateError);
        Assert.Equal(6, f.Orientation);
    }

    // ── Kapanış ──────────────────────────────────────────────────

    [Fact]
    public void Close_RaisesCloseRequested()
    {
        var v = Viewer(Photos(1));
        int closed = 0;
        v.CloseRequested += () => closed++;
        v.CloseCommand.Execute(null);
        Assert.Equal(1, closed);
    }

    // ── Ay görünümü ──────────────────────────────────────────────

    async Task<MonthViewModel> Month(params (string name, int second)[] files)
    {
        var dir = Path.Combine(_root, "2026-08");
        Directory.CreateDirectory(dir);
        var list = new List<MediaFile>();
        foreach (var (name, sec) in files)
        {
            var p = Path.Combine(dir, name);
            var t = new DateTime(2026, 8, 14, 10, 0, 0).AddSeconds(sec);
            File.WriteAllBytes(p, TestMedia.Jpeg("FUJIFILM", t, model: "X-T5", orientation: 1));
            list.Add(new MediaFile { Path = p, Size = new FileInfo(p).Length, Kind = FileKind.Photo, Taken = t, DateSource = DateSource.Exif, Make = "FUJIFILM", Model = "X-T5" });
        }
        var vm = new MonthViewModel(_f.Services, _f.Settings.Stored, _root, TimelineMethod.FolderNames, 2026, 8,
            new[] { dir }, KindFilter.Photo, logDir: _root + "_log", preloaded: list);
        await vm.LoadAsync();
        return vm;
    }

    [Fact]
    public async Task Month_BurstLinksAssigned()
    {
        var vm = await Month(("a.jpg", 0), ("b.jpg", 1), ("c.jpg", 2), ("d.jpg", 300));
        Assert.Equal(4, vm.Photos.Count);
        Assert.All(vm.Photos.Take(3), p => Assert.Equal(3, p.Burst.Count));
        Assert.Empty(vm.Photos[3].Burst);
        Assert.All(vm.Photos, p => Assert.False(p.IsStack));
    }

    [Fact]
    public async Task Month_StartTriage_CreatesViewer_CloseKeepsMarks()
    {
        var vm = await Month(("a.jpg", 0), ("b.jpg", 100));
        vm.StartTriageCommand.Execute(vm.Photos[0]);
        Assert.NotNull(vm.Viewer);
        Assert.True(vm.IsTriage);

        vm.Viewer!.MarkAndNextCommand.Execute(null);
        Assert.Same(vm.Photos[1], vm.Current);
        vm.Viewer.CloseCommand.Execute(null);

        Assert.Null(vm.Viewer);
        Assert.False(vm.IsTriage);
        Assert.False(vm.IsReview);
        Assert.Equal(1, vm.MarkedCount);
        Assert.Same(vm.Photos[1], vm.Current);
    }

    /// <summary>Başka programda döndürülmüş dosya: günlüğe satır düşmez, Geri Al o döndürmeyi bozmaz.</summary>
    [Fact]
    public void Rotate_ChangedElsewhere_NotTouched_NoJournal()
    {
        var v = Viewer(Photos(1));
        var f = v.Current!.File;
        Assert.Null(OrientationWriter.Write(f.Path, 1, 6));

        v.RotateRightCommand.Execute(null);

        Assert.Contains("başka bir programda", v.RotateError);
        Assert.Null(v.JournalPath);
        Assert.Equal(6, OrientationWriter.Check(f.Path).Current);
    }
}
