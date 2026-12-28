using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Bu bilgisayardan yazılamayan disk (Mac'te NTFS): yazan işlemler başlamadan durur, hiçbir dosya değişmez.</summary>
public class ReadOnlyDiskTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_ro_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();

    public ReadOnlyDiskTests()
    {
        Directory.CreateDirectory(_tmp);
        var bin = Path.Combine(_tmp, "_cop");
        Directory.CreateDirectory(bin);
        _f.Recycle = p => File.Move(p, Path.Combine(bin, Guid.NewGuid().ToString("N")));
        _f.Bin = new FakeBin();
    }

    public void Dispose()
    {
        try { Directory.Delete(_tmp, true); } catch { }
        try { Directory.Delete(_tmp + "_log", true); } catch { }
    }

    string Make(string rel, string content)
    {
        var p = Path.Combine(_tmp, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, content);
        return p;
    }

    static PlanItem Item(string src, string targetDir) => new()
    {
        File = new MediaFile { Path = src, Size = new FileInfo(src).Length, Kind = FileKind.Pdf },
        Action = PlanAction.Move, TargetDir = targetDir, TargetName = Path.GetFileName(src),
    };

    string Archive => Path.Combine(_tmp, "arsiv");
    string Journal => Path.Combine(Archive, "_Gunluk", "islem-1.jsonl");

    [Fact]
    public void CanWrite_TempFolder_True()
    {
        Assert.True(PathUtil.CanWrite(_tmp));
        Assert.Empty(Directory.GetFileSystemEntries(_tmp).Where(e => Path.GetFileName(e).StartsWith(".fd-")));
    }

    [Fact]
    public void CanWrite_MissingFolder_UsesNearestExisting()
    {
        Assert.True(PathUtil.CanWrite(Path.Combine(_tmp, "yok", "daha da yok")));
        Assert.False(Directory.Exists(Path.Combine(_tmp, "yok")));
    }

    [MacFact]
    public void CanWrite_ReadOnlyFolder_False()
    {
        var d = Path.Combine(_tmp, "salt");
        Directory.CreateDirectory(d);
        File.SetUnixFileMode(d, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try { Assert.False(PathUtil.CanWrite(d)); }
        finally { File.SetUnixFileMode(d, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute); }
    }

    [Fact]
    public async Task Apply_ReadOnlyArchive_DoesNotStart()
    {
        var a = Make(Path.Combine("k", "a.pdf"), "A");
        _f.CanWrite = d => !PathUtil.IsUnder(d, Archive);
        var vm = new ApplyStepViewModel(_f.Services, Archive);

        await vm.RunAsync([Item(a, Path.Combine(Archive, "2024-03"))], Journal, recycle: true);

        Assert.StartsWith(Services.ReadOnlyMessage, vm.ErrorMessage);
        Assert.Contains(Archive, vm.ErrorMessage);
        Assert.Null(vm.Result);
        Assert.True(File.Exists(a));
        Assert.False(Directory.Exists(Archive));
    }

    [Fact]
    public async Task Apply_ReadOnlySource_WithRecycle_DoesNotStart()
    {
        var a = Make(Path.Combine("k", "a.pdf"), "A");
        var k = Path.Combine(_tmp, "k");
        _f.CanWrite = d => !PathUtil.IsUnder(d, k);
        var vm = new ApplyStepViewModel(_f.Services, Archive);

        await vm.RunAsync([Item(a, Path.Combine(Archive, "2024-03"))], Journal, recycle: true, roots: [k]);

        Assert.StartsWith(Services.ReadOnlyMessage, vm.ErrorMessage);
        Assert.True(File.Exists(a));
    }

    [Fact]
    public async Task Undo_ReadOnlyArchive_DoesNotStart()
    {
        var a = Make(Path.Combine("k", "a.pdf"), "A");
        await new ApplyStepViewModel(_f.Services, Archive).RunAsync([Item(a, Path.Combine(Archive, "2024-03"))], Journal, recycle: true);
        var target = Path.Combine(Archive, "2024-03", "a.pdf");
        Assert.True(File.Exists(target));

        _f.CanWrite = _ => false;
        var vm = new ApplyStepViewModel(_f.Services, Archive);
        await vm.UndoAsync(Journal);

        Assert.StartsWith(Services.ReadOnlyMessage, vm.ErrorMessage);
        Assert.True(File.Exists(target));
        Assert.False(File.Exists(a));
    }

    [Fact]
    public async Task MarkSession_ReadOnlyRoot_DoesNotDiscard()
    {
        var p = Make("a.jpg", "A");
        var f = new MediaFile { Path = p, Size = 1, Kind = FileKind.Photo, Taken = new DateTime(2026, 8, 1), DateSource = DateSource.Exif };
        var photo = new MonthPhoto(f, Array.Empty<MediaFile>(), false);
        _f.CanWrite = _ => false;
        var s = new MarkSession(_f.Services, _tmp, _tmp + "_log", () => [photo]);
        s.Refresh();
        photo.Marked = true;

        s.OpenReviewCommand.Execute(null);
        await s.DiscardCommand.ExecuteAsync(null);

        Assert.True(File.Exists(p));
        Assert.Empty(s.Discarded);
        Assert.StartsWith(Services.ReadOnlyMessage, s.ResultMessage);
    }

    [Fact]
    public void Viewer_Rotate_ReadOnly_NotWritten()
    {
        var p = Path.Combine(_tmp, "x.jpg");
        var taken = new DateTime(2026, 8, 14, 10, 0, 0);
        File.WriteAllBytes(p, TestMedia.Jpeg("FUJIFILM", taken, model: "X-T5", orientation: 1));
        var before = File.ReadAllBytes(p);
        var f = new MediaFile { Path = p, Size = before.Length, Kind = FileKind.Photo, Taken = taken, DateSource = DateSource.Exif, Orientation = 1 };
        var items = new List<MonthPhoto> { new(f, Array.Empty<MediaFile>(), false) };
        _f.CanWrite = _ => false;
        var marks = new MarkSession(_f.Services, _tmp, _tmp + "_log", () => items);
        var v = new ViewerViewModel(_f.Services, _f.Settings.Stored, items, items[0], marks, _tmp, _ => MediaDetails.Empty, () => taken);

        Assert.False(v.CanRotate);
        Assert.StartsWith(Services.ReadOnlyMessage, v.RotateReason);
        v.RotateRightCommand.Execute(null);

        Assert.Equal(before, File.ReadAllBytes(p));
        Assert.Null(v.JournalPath);
    }

    /// <summary>Gelen kutusu yerleşirken atma ve döndürme başlamaz: aynı dosyada iki iş çakışmasın.</summary>
    [Fact]
    public async Task InboxBusy_BlocksDiscardAndRotate()
    {
        var p = Path.Combine(_tmp, "x.jpg");
        var taken = new DateTime(2026, 8, 14, 10, 0, 0);
        File.WriteAllBytes(p, TestMedia.Jpeg("FUJIFILM", taken, model: "X-T5", orientation: 1));
        var before = File.ReadAllBytes(p);
        var f = new MediaFile { Path = p, Size = before.Length, Kind = FileKind.Photo, Taken = taken, DateSource = DateSource.Exif, Orientation = 1 };
        var items = new List<MonthPhoto> { new(f, Array.Empty<MediaFile>(), false) };
        var services = _f.Services;
        var marks = new MarkSession(services, _tmp, _tmp + "_log", () => items);
        var v = new ViewerViewModel(services, _f.Settings.Stored, items, items[0], marks, _tmp, _ => MediaDetails.Empty, () => taken);
        marks.Refresh();
        items[0].Marked = true;
        marks.OpenReviewCommand.Execute(null);
        services.Busy = "dolu";

        v.RotateRightCommand.Execute(null);
        await marks.DiscardCommand.ExecuteAsync(null);

        Assert.Equal("dolu", v.RotateError);
        Assert.Equal("dolu", marks.ResultMessage);
        Assert.Equal(before, File.ReadAllBytes(p));
        Assert.Empty(marks.Discarded);
    }
}
