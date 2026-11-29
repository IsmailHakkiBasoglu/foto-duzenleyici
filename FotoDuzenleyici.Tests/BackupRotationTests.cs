using System.Globalization;
using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>
/// Döndürme dosya tarihini korur; Yedekle değişikliği boyut + tarihle anladığı için döndürme günlüklerine de bakar.
/// </summary>
public class BackupRotationTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_brot_" + Guid.NewGuid().ToString("N"));
    readonly string _arc, _bak;

    public BackupRotationTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        _arc = Path.Combine(_tmp, "arsiv");
        _bak = Path.Combine(_tmp, "yedek");
        Directory.CreateDirectory(_arc);
        Directory.CreateDirectory(_bak);
    }

    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    string Photo()
    {
        var p = Path.Combine(_arc, "2026-08", "2026-08-Foto", "a.jpg");
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllBytes(p, TestMedia.Jpeg("Canon", new DateTime(2026, 8, 1), orientation: 1));
        return p;
    }

    void Rotate(string p, DateTime journalTimeUtc)
    {
        Assert.Null(OrientationWriter.Write(p, 1, 6));
        RotationJournal.Append(RotationJournal.NewPath(_arc, new DateTime(2026, 11, 30, 9, 0, 0)),
            new RotationEntry(p, OrientationWriter.Check(p).Offset, 1, 6, journalTimeUtc));
    }

    static string Rel(string p) => Path.Combine("2026-08", "2026-08-Foto", "a.jpg");

    [Fact]
    public void Backup_RotatedAfterBackup_Recopied()
    {
        var p = Photo();
        new ArchiveBackup().Run(_arc, _bak, new BackupOptions());
        Rotate(p, DateTime.UtcNow.AddMinutes(1));

        var preview = new ArchiveBackup().Preview(_arc, _bak, new BackupOptions());
        Assert.Equal(1, preview.Changed);

        new ArchiveBackup().Run(_arc, _bak, new BackupOptions());
        Assert.Equal(6, OrientationWriter.Check(Path.Combine(_bak, Rel(p))).Current);
    }

    [Fact]
    public void Backup_RotatedBeforeBackup_NotRecopied()
    {
        var p = Photo();
        Rotate(p, DateTime.UtcNow.AddHours(-1));
        new ArchiveBackup().Run(_arc, _bak, new BackupOptions());
        var preview = new ArchiveBackup().Preview(_arc, _bak, new BackupOptions());
        Assert.Equal(0, preview.Changed);
    }

    [Fact]
    public void Backup_UndoAfterBackup_Recopied()
    {
        var p = Photo();
        Rotate(p, DateTime.UtcNow.AddMinutes(-1));
        new ArchiveBackup().Run(_arc, _bak, new BackupOptions());
        Assert.Equal(6, OrientationWriter.Check(Path.Combine(_bak, Rel(p))).Current);

        var journal = RotationJournal.FindJournals(Path.Combine(_arc, "_Gunluk")).Single();
        Assert.Equal(1, RotationJournal.Undo(journal).Undone);

        new ArchiveBackup().Run(_arc, _bak, new BackupOptions());
        Assert.Equal(1, OrientationWriter.Check(Path.Combine(_bak, Rel(p))).Current);
    }

    [Fact]
    public void Repair_RotatedFile_Message()
    {
        var p = Photo();
        new ArchiveBackup().Run(_arc, _bak, new BackupOptions());
        File.Delete(Path.Combine(_bak, Rel(p)));
        Rotate(p, DateTime.UtcNow.AddMinutes(1));

        var b = new ArchiveBackup();
        var v = b.Verify(_bak);
        var r = b.Repair(_arc, _bak, v);
        Assert.Contains(r.NotRepaired, m => m.Contains("arşivde döndürüldü"));
    }
}
