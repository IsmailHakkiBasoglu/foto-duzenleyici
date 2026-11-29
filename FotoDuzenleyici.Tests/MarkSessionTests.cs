using System.Globalization;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Ay görünümünden ayrılan işaret oturumu: işaret, Gözden geçir, atma.</summary>
public class MarkSessionTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "fd_ms_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();

    public MarkSessionTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        Directory.CreateDirectory(_root);
        _f.Bin = new FakeBin();
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, true); } catch { }
        try { Directory.Delete(_root + "_log", true); } catch { }
    }

    MonthPhoto Photo(string name, int size = 100)
    {
        var p = Path.Combine(_root, name);
        File.WriteAllBytes(p, new byte[size]);
        var f = new MediaFile { Path = p, Size = size, Kind = FileKind.Photo, Taken = new DateTime(2026, 8, 1), DateSource = DateSource.Exif };
        return new MonthPhoto(f, Array.Empty<MediaFile>(), false);
    }

    MarkSession Session(IReadOnlyList<MonthPhoto> all)
    {
        var s = new MarkSession(_f.Services, _root, _root + "_log", () => all);
        s.Refresh();
        return s;
    }

    [Fact]
    public void Marks_CountAcrossHiddenFrames()
    {
        var shown = Photo("a.jpg");
        var hidden = Photo("b.jpg");
        var s = Session([shown, hidden]);
        hidden.Marked = true;
        Assert.Equal(1, s.MarkedCount);
        Assert.True(s.HasMarked);
    }

    [Fact]
    public void MarkChange_RaisesCountChanged()
    {
        var a = Photo("a.jpg");
        var s = Session([a]);
        var changed = new List<string?>();
        s.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        a.Marked = true;
        Assert.Contains(nameof(MarkSession.MarkedCount), changed);
    }

    [Fact]
    public async Task Discard_RaisesFinished_RecordsDiscarded()
    {
        var a = Photo("a.jpg");
        var b = Photo("b.jpg");
        var c = Photo("c.jpg");
        var s = Session([a, b, c]);
        a.Marked = true;
        b.Marked = true;
        int finished = 0;
        s.DiscardFinished += _ => finished++;

        s.OpenReviewCommand.Execute(null);
        await s.DiscardCommand.ExecuteAsync(null);

        Assert.Equal(1, finished);
        Assert.Equal(2, s.Discarded.Count);
        Assert.False(a.Marked);
        Assert.False(b.Marked);
        Assert.False(File.Exists(a.File.Path));
        Assert.True(File.Exists(c.File.Path));
        Assert.Equal("2 dosya atıldı", s.ResultMessage);
    }

    [Fact]
    public void DropMarks_ClearsAndClosesReview()
    {
        var a = Photo("a.jpg");
        var s = Session([a]);
        a.Marked = true;
        s.OpenReviewCommand.Execute(null);
        Assert.True(s.IsReview);

        s.DropMarksCommand.Execute(null);

        Assert.False(a.Marked);
        Assert.False(s.IsReview);
        Assert.True(File.Exists(a.File.Path));
    }

    [Fact]
    public void CancelReview_KeepsMarks_RaisesEvent()
    {
        var a = Photo("a.jpg");
        var s = Session([a]);
        a.Marked = true;
        int cancelled = 0;
        s.ReviewCancelled += () => cancelled++;
        s.OpenReviewCommand.Execute(null);
        s.CancelReviewCommand.Execute(null);
        Assert.True(a.Marked);
        Assert.False(s.IsReview);
        Assert.Equal(1, cancelled);
    }

    [Fact]
    public void ReviewGroups_ByMonth_HeaderOnlyWhenMany()
    {
        var a = Photo("a.jpg");
        var b = Photo("b.jpg");
        var c = new MonthPhoto(new MediaFile { Path = Path.Combine(_root, "c.jpg"), Size = 1, Kind = FileKind.Photo, Taken = new DateTime(2026, 7, 3) },
            Array.Empty<MediaFile>(), false);
        File.WriteAllBytes(c.File.Path, new byte[1]);
        var s = Session([a, b, c]);
        a.Marked = true;
        s.OpenReviewCommand.Execute(null);
        var one = Assert.Single(s.ReviewGroups);
        Assert.False(one.ShowHeader);

        c.Marked = true;
        s.CancelReviewCommand.Execute(null);
        s.OpenReviewCommand.Execute(null);
        Assert.Equal(new[] { "Ağustos 2026", "Temmuz 2026" }, s.ReviewGroups.Select(g => g.Header));
        Assert.All(s.ReviewGroups, g => Assert.True(g.ShowHeader));
        Assert.Equal("Atılacaklar", s.ReviewTitle);
    }

    [Fact]
    public void LeaveQuestion_WhenMarked()
    {
        var a = Photo("a.jpg");
        var s = Session([a]);
        Assert.Null(s.LeaveQuestion);
        a.Marked = true;
        Assert.Equal("1 dosya atılmak üzere işaretli. Bırakıp çıkılsın mı?", s.LeaveQuestion);
    }
}
