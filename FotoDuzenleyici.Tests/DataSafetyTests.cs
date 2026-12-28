using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Kullanıcı dosyası ezilmez, gözden geçirilmemiş sürüm atılmaz, günlüksüz değişiklik yapılmaz.</summary>
public class DataSafetyTests : IDisposable
{
    readonly string _root = Directory.CreateTempSubdirectory("fd_guven_").FullName;
    public void Dispose() { try { Directory.Delete(_root, true); } catch { } }
    string P(string n) => Path.Combine(_root, n);

    [Fact]
    public void Report_NeverOverwrites_NumbersName()
    {
        File.WriteAllText(P("r.csv"), "A;B\n1;2;notum\n");
        Assert.Equal(P("r-2.csv"), PlanCsv.WriteReport(P("r.csv"), "A;B\n5;6\n"));
        Assert.Equal(P("r-3.csv"), PlanCsv.WriteReport(P("r.csv"), "A;B\n7;8\n"));
        Assert.Equal(P("yeni.csv"), PlanCsv.WriteReport(P("yeni.csv"), "A;B\n"));
        Assert.Equal("A;B\n1;2;notum\n", File.ReadAllText(P("r.csv")));
        Assert.Equal("A;B\n5;6\n", File.ReadAllText(P("r-2.csv")));
    }

    [Fact]
    public void Discard_ModifiedUnknown_SizeStillChecked()
    {
        File.WriteAllText(P("a.jpg"), "YENI SURUM");
        var bin = new FakeBin();
        var r = Discarder.Run(Discarder.Plan([new MediaFile { Path = P("a.jpg"), Size = 1 }], _root, bin), _root, bin, P("log"));
        Assert.Empty(bin.Sent);
        Assert.Single(r.Failed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Discard_FileChangedAfterReview_Kept(bool recycles)
    {
        var p = P("a.jpg");
        File.WriteAllText(p, "ESKI");
        var fi = new FileInfo(p);
        var file = new MediaFile { Path = p, Size = fi.Length, Kind = FileKind.Photo, Modified = fi.LastWriteTime };
        var bin = new FakeBin { Can = (_, _) => recycles };
        var steps = Discarder.Plan([file], _root, bin);
        File.WriteAllText(p, "YENI SURUM");

        var r = Discarder.Run(steps, _root, bin, P("log"));

        Assert.Equal("YENI SURUM", File.ReadAllText(p));
        Assert.Empty(bin.Sent);
        Assert.Empty(r.Done);
        Assert.Contains("değiş", Assert.Single(r.Failed).Error);
    }

    [Fact]
    public void Discard_RecordsIntentBeforeSending()
    {
        File.WriteAllText(P("a.jpg"), "A");
        string? atSend = null;
        var bin = new FakeBin();
        bin.SendFunc = p =>
        {
            using var r = new StreamReader(new FileStream(Directory.GetFiles(P("log")).Single(), FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            atSend = r.ReadToEnd();
            File.Delete(p);
            return true;
        };
        Discarder.Run(Discarder.Plan([new MediaFile { Path = P("a.jpg"), Size = 1 }], _root, bin), _root, bin, P("log"));
        Assert.Contains("Started", atSend);
    }

    [Fact]
    public void RotationUndo_JournalNotWritable_FileUntouched()
    {
        var p = P("x.jpg");
        File.WriteAllBytes(p, TestMedia.Jpeg("FUJIFILM", new DateTime(2026, 8, 14), model: "X-T5", orientation: 6));
        var before = File.ReadAllBytes(p);
        var now = new DateTime(2026, 8, 14, 10, 0, 0);
        var j = RotationJournal.NewPath(_root, now.AddDays(-1));
        RotationJournal.Append(j, new RotationEntry(p, OrientationWriter.Check(p).Offset, 1, 6, DateTime.UtcNow));
        Directory.CreateDirectory(RotationJournal.NewPath(_root, now)); // aynı adlı klasör: günlük yazılamaz

        var r = RotationJournal.Undo(j, now);

        Assert.Equal(0, r.Undone);
        Assert.Single(r.Skipped);
        Assert.Equal(before, File.ReadAllBytes(p));
    }

    /// <summary>Yazılamayan döndürmenin satırı iptal: aynı döndürme başka programda yapılırsa Geri Al ona dokunmaz.</summary>
    [Fact]
    public void RotationWrite_Fails_LineCancelled_LaterOutsideRotationKept()
    {
        var p = P("x.jpg");
        File.WriteAllBytes(p, TestMedia.Jpeg("FUJIFILM", new DateTime(2026, 8, 14), model: "X-T5", orientation: 3));
        var j = RotationJournal.NewPath(_root, new DateTime(2026, 8, 14));
        var off = OrientationWriter.Check(p).Offset;

        Assert.NotNull(RotationJournal.Write(j, new RotationEntry(p, off, 1, 6, DateTime.UtcNow))); // yön 1 değil: yazılmaz
        Assert.Null(OrientationWriter.Write(p, 3, 6)); // başka program

        Assert.Empty(RotationJournal.Read(j));
        Assert.Equal(0, RotationJournal.Undo(j).Undone);
        Assert.Equal(6, OrientationWriter.Check(p).Current);
    }

    [Fact]
    public void ResumeMove_FileReplacedMeanwhile_NotMoved()
    {
        File.WriteAllText(P("a.jpg"), "ESKI");
        var target = Path.Combine(_root, CleanSession.RejectsFolder, Discarder.SubFolder, "a.jpg");
        var journal = Path.Combine(_root, CleanSession.RejectsFolder, "_Gunluk", "ayikla-1.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(journal)!);
        File.WriteAllText(journal, System.Text.Json.JsonSerializer.Serialize(new JournalEntry
            { Source = P("a.jpg"), Target = target, Action = "Discard", State = "Planned", Move = true, Size = 4 }) + "\n");
        File.WriteAllText(P("a.jpg"), "YENI SURUM");

        var r = new Executor(journal).Resume();

        Assert.Equal(1, r.Failed);
        Assert.Equal("YENI SURUM", File.ReadAllText(P("a.jpg")));
        Assert.False(File.Exists(target));
    }
}
