using System.Globalization;
using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Döndürme günlüğü: yazma, okuma, tanıma ve geri alma.</summary>
public class RotationJournalTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "fd_rj_" + Guid.NewGuid().ToString("N"));

    public RotationJournalTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        Directory.CreateDirectory(_dir);
    }

    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    string Jpeg(string name = "x.jpg")
    {
        var p = Path.Combine(_dir, name);
        File.WriteAllBytes(p, TestMedia.Jpeg("Canon", new DateTime(2026, 8, 1, 10, 0, 0), orientation: 1));
        return p;
    }

    string Journal => Path.Combine(_dir, "_Gunluk", "Dondur-20261130-090507.jsonl");

    void Rotate(string journal, string path, int from, int to)
    {
        Assert.Null(OrientationWriter.Write(path, from, to));
        RotationJournal.Append(journal, new RotationEntry(path, OrientationWriter.Check(path).Offset, from, to, DateTime.UtcNow));
    }

    [Fact]
    public void NewPath_Format() =>
        Assert.Equal(TestPaths.W(@"C:\a\_Gunluk\Dondur-20261130-090507.jsonl"), RotationJournal.NewPath(TestPaths.W(@"C:\a"), new DateTime(2026, 11, 30, 9, 5, 7)));

    [Fact]
    public void AppendRead_RoundTrip()
    {
        RotationJournal.Append(Journal, new RotationEntry(TestPaths.W(@"C:\a.jpg"), 30, 1, 6, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        RotationJournal.Append(Journal, new RotationEntry(TestPaths.W(@"C:\b.jpg"), 40, 6, 3, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)));
        var l = RotationJournal.Read(Journal);
        Assert.Equal(2, l.Count);
        Assert.Equal(TestPaths.W(@"C:\a.jpg"), l[0].Path);
        Assert.Equal(30, l[0].Offset);
        Assert.Equal(6, l[0].To);
        Assert.Equal(3, l[1].To);

        File.AppendAllText(Journal, "{bozuk satır\n");
        Assert.Equal(2, RotationJournal.Read(Journal).Count);
        Assert.Contains("\"offset\"", File.ReadAllText(Journal));
    }

    [Fact]
    public void IsRotationJournal_TrueForOurs_FalseForExecutorJournal()
    {
        RotationJournal.Append(Journal, new RotationEntry(TestPaths.W(@"C:\a.jpg"), 30, 1, 6, DateTime.UtcNow));
        Assert.True(RotationJournal.IsRotationJournal(Journal));

        var other = Path.Combine(_dir, "_Gunluk", "2026-11-30_090000.jsonl");
        File.WriteAllText(other, "{\"Source\":\"C:\\\\a.jpg\",\"Target\":\"C:\\\\b.jpg\",\"Action\":0}\n");
        Assert.False(RotationJournal.IsRotationJournal(other));

        var renamed = Path.Combine(_dir, "_Gunluk", "Dondur-sahte.jsonl");
        File.WriteAllText(renamed, "{\"Source\":\"C:\\\\a.jpg\"}\n");
        Assert.False(RotationJournal.IsRotationJournal(renamed));
    }

    [Fact]
    public void FindJournals_OnlyRotationJournals()
    {
        RotationJournal.Append(Journal, new RotationEntry(TestPaths.W(@"C:\a.jpg"), 30, 1, 6, DateTime.UtcNow));
        File.WriteAllText(Path.Combine(_dir, "_Gunluk", "2026-11-30_090000.jsonl"), "{}\n");
        Assert.Equal([Journal], RotationJournal.FindJournals(Path.Combine(_dir, "_Gunluk")));
        Assert.Empty(RotationJournal.FindJournals(Path.Combine(_dir, "yok")));
    }

    [Fact]
    public void Undo_RestoresFromValues_LastFirst()
    {
        var p = Jpeg();
        Rotate(Journal, p, 1, 6);
        Rotate(Journal, p, 6, 3);
        var r = RotationJournal.Undo(Journal);
        Assert.Equal(2, r.Undone);
        Assert.Empty(r.Skipped);
        Assert.Equal(1, OrientationWriter.Check(p).Current);
    }

    [Fact]
    public void Undo_ChangedFile_Skipped()
    {
        var p = Jpeg();
        Rotate(Journal, p, 1, 6);
        Assert.Null(OrientationWriter.Write(p, 6, 3)); // günlüğe yazılmadan, dışarıda değişmiş gibi
        var r = RotationJournal.Undo(Journal);
        Assert.Equal(0, r.Undone);
        Assert.Contains(r.Skipped, s => s.StartsWith("x.jpg"));
        Assert.Equal(3, OrientationWriter.Check(p).Current);
    }

    [Fact]
    public void Undo_MissingFile_Skipped()
    {
        var p = Jpeg();
        Rotate(Journal, p, 1, 6);
        File.Delete(p);
        var r = RotationJournal.Undo(Journal);
        Assert.Equal(0, r.Undone);
        Assert.Contains(r.Skipped, s => s.Contains("artık yok"));
    }

    [Fact]
    public void Rotation_Append_WritesRelativePath()
    {
        var f = Path.Combine(_dir, "2026-08", "Şubat Tatili", "x.jpg");
        RotationJournal.Append(Journal, new RotationEntry(f, 10, 1, 6, DateTime.UtcNow));
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllLines(Journal)[0]);
        Assert.Equal("2026-08/Şubat Tatili/x.jpg", doc.RootElement.GetProperty("path").GetString());
        Assert.Equal(f, RotationJournal.Read(Journal).Single().Path);
    }

    [Fact]
    public void Rotation_ArchiveMoved_UndoStillWorks()
    {
        var p = Jpeg();
        Rotate(Journal, p, 1, 6);
        var moved = _dir + "_tasindi";
        Directory.Move(_dir, moved);
        try
        {
            var journal = Path.Combine(moved, "_Gunluk", Path.GetFileName(Journal));
            var r = RotationJournal.Undo(journal);
            Assert.Equal(1, r.Undone);
            Assert.Equal(1, OrientationWriter.Check(Path.Combine(moved, "x.jpg")).Current);
        }
        finally { Directory.Move(moved, _dir); }
    }

    [Fact]
    public void Rotation_LegacyAbsoluteLine_StillReads()
    {
        var p = Jpeg();
        Assert.Null(OrientationWriter.Write(p, 1, 6));
        Directory.CreateDirectory(Path.GetDirectoryName(Journal)!);
        var line = System.Text.Json.JsonSerializer.Serialize(new { path = p, offset = OrientationWriter.Check(p).Offset, from = 1, to = 6, time = DateTime.UtcNow });
        File.WriteAllText(Journal, line + "\n");
        Assert.Equal(p, RotationJournal.Read(Journal).Single().Path);
        Assert.Equal(1, RotationJournal.Undo(Journal).Undone);
    }

    [MacFact]
    public void Rotation_WindowsLineOtherArchive_ReportsNotFound()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Journal)!);
        File.WriteAllText(Journal, "{\"path\":\"D:\\\\Baska\\\\y.jpg\",\"offset\":10,\"from\":1,\"to\":6,\"time\":\"2026-01-01T00:00:00Z\"}\n");
        var r = RotationJournal.Undo(Journal);
        Assert.Equal(0, r.Undone);
        Assert.Equal("y.jpg: bu makinede bulunamadı", r.Skipped.Single());
    }
}
