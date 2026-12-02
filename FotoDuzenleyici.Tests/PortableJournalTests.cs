using System.Text.Json;
using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>
/// Günlükler makineler arasında: "öbür makine", başlıktaki kök yolları bu makinede olmayan yollarla (<c>Q:\…</c>)
/// değiştirilip klasörler taşınarak benzetilir.
/// </summary>
public class PortableJournalTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_portable_" + Guid.NewGuid().ToString("N"));
    readonly string _bin;

    public PortableJournalTests()
    {
        Directory.CreateDirectory(_tmp);
        _bin = Path.Combine(_tmp, "_cop");
        Directory.CreateDirectory(_bin);
    }
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch (IOException) { } }

    string P(params string[] parts) => Path.Combine([_tmp, .. parts]);

    void FakeRecycle(string path) =>
        File.Move(path, Path.Combine(_bin, Guid.NewGuid().ToString("N") + "_" + Path.GetFileName(path)));

    static string Make(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    static PlanItem Copy(string src, string target) => new()
    {
        File = new MediaFile { Path = src, Kind = FileKind.Photo, Sha256 = DuplicateFinder.Hash(src) },
        TargetDir = Path.GetDirectoryName(target)!, TargetName = Path.GetFileName(target), Action = PlanAction.Move,
    };

    static PlanItem Move(string src, string target) => new()
    {
        File = new MediaFile { Path = src, Kind = FileKind.Photo },
        TargetDir = Path.GetDirectoryName(target)!, TargetName = Path.GetFileName(target), Action = PlanAction.Duplicate,
    };

    /// <summary>Başlıktaki kök yollarını sırayla verilenlerle değiştirir (öbür makinenin yolları).</summary>
    static void RewriteHeader(string journal, params string[] rootPaths)
    {
        var lines = File.ReadAllLines(journal);
        var h = JsonSerializer.Deserialize<JournalHeader>(lines[0])!;
        Assert.Equal(rootPaths.Length, h.Roots.Count);
        lines[0] = JsonSerializer.Serialize(h with { Roots = h.Roots.Select((r, i) => r with { Path = rootPaths[i] }).ToList() });
        File.WriteAllLines(journal, lines);
    }

    /// <summary>Düzenle: Kamera'dan Arsiv'e iki dosya; kaynaklar çöpe.</summary>
    (string journal, string[] targets) Organize(string baseDir)
    {
        var a = Make(Path.Combine(baseDir, "Kamera", "DCIM", "a.jpg"), "AAAA");
        var b = Make(Path.Combine(baseDir, "Kamera", "b.jpg"), "BBBBBB");
        var journal = Path.Combine(baseDir, "Arsiv", "_Gunluk", "islem.jsonl");
        var ta = Path.Combine(baseDir, "Arsiv", "2026-01", "a.jpg");
        var tb = Path.Combine(baseDir, "Arsiv", "2026-01", "b.jpg");
        var r = new Executor(journal, FakeRecycle, [Path.Combine(baseDir, "Kamera")]).Run([Copy(a, ta), Copy(b, tb)]);
        Assert.Equal(2, r.Done);
        return (journal, [ta, tb]);
    }

    [Fact]
    public void NewJournal_HasHeader_AndRelativePaths()
    {
        var (journal, _) = Organize(P("A"));
        var lines = File.ReadAllLines(journal);
        var h = JsonSerializer.Deserialize<JournalHeader>(lines[0])!;
        Assert.Equal(2, h.FormatVersion);
        Assert.Equal(new[] { "0", "1" }, h.Roots.Select(r => r.Id));
        Assert.Equal(P("A", "Kamera"), h.Roots[1].Path);
        var e = JsonSerializer.Deserialize<JournalEntry>(lines[1])!;
        Assert.Equal("0:2026-01/a.jpg", e.Target);
        Assert.Equal("1:DCIM/a.jpg", e.Source);
        Assert.Equal(4, e.Size);
    }

    [Fact]
    public void Undo_ArchiveMovedToOtherMachine_Works()
    {
        Organize(P("A"));
        Directory.Move(P("A"), P("B"));
        var journal = P("B", "Arsiv", "_Gunluk", "islem.jsonl");
        RewriteHeader(journal, @"Q:\FdArsiv", @"Q:\FdKamera");

        var u = Executor.Undo(journal, recycle: FakeRecycle, locate: _ => P("B", "Kamera"));

        Assert.Equal(2, u.Done);
        Assert.Empty(u.NotFoundHere);
        Assert.Equal("AAAA", File.ReadAllText(P("B", "Kamera", "DCIM", "a.jpg")));
        Assert.Equal("BBBBBB", File.ReadAllText(P("B", "Kamera", "b.jpg")));
        Assert.False(File.Exists(P("B", "Arsiv", "2026-01", "a.jpg")));
    }

    [Fact]
    public void Undo_SourceRootMissing_NoLocate_ReportsNotFound()
    {
        var (journal, targets) = Organize(P("A"));
        RewriteHeader(journal, @"Q:\FdArsiv", @"Q:\FdKamera");

        var u = Executor.Undo(journal, recycle: FakeRecycle);

        Assert.Equal(new[] { @"Q:\FdKamera" }, u.NotFoundHere);
        Assert.Equal(0, u.Done);
        Assert.Equal(2, u.Skipped);
        Assert.All(targets, t => Assert.True(File.Exists(t)));
        Assert.Equal(new[] { @"Q:\FdKamera" }, Executor.UnresolvedRoots(journal));
    }

    [Fact]
    public void Undo_WrongLocatedRoot_NothingMoved()
    {
        // Temizle ikinci kökte: K2'nin dosyası K2/_Ayiklananlar'a taşındı.
        var k1 = P("K1"); var k2 = P("K2");
        Make(P("K1", "x.jpg"), "X");
        var src = Make(P("K2", "y.jpg"), "YYYY");
        var moved = P("K2", "_Ayiklananlar", "Tekrarlar", "y.jpg");
        var journal = P("K1", "_Ayiklananlar", "_Gunluk", "temizlik.jsonl");
        Assert.Equal(1, new Executor(journal, roots: [k1, k2]).Run([Move(src, moved)], move: true).Done);
        RewriteHeader(journal, @"Q:\K1", @"Q:\K2");

        // Kullanıcı yanlış klasörü gösterir: aynı adda ama başka bir dosya var.
        var wrong = P("Baska");
        var impostor = Make(P("Baska", "_Ayiklananlar", "Tekrarlar", "y.jpg"), "BASKA-ICERIK");

        var u = Executor.Undo(journal, recycle: FakeRecycle, locate: _ => wrong);

        Assert.Equal(0, u.Done);
        Assert.Equal(1, u.Failed);
        Assert.Contains(u.Errors, e => e.Contains("beklenen dosya değil"));
        Assert.True(File.Exists(impostor));
        Assert.False(File.Exists(P("Baska", "y.jpg")));
        Assert.True(File.Exists(moved));
    }

    [Fact]
    public void Undo_WrongLocatedRoot_CopyDoesNotOverwrite()
    {
        var (journal, targets) = Organize(P("A"));
        RewriteHeader(journal, @"Q:\FdArsiv", @"Q:\FdKamera");
        var wrong = P("Baska");
        Make(P("Baska", "b.jpg"), "BASKA");

        var u = Executor.Undo(journal, recycle: FakeRecycle, locate: _ => wrong);

        Assert.Equal("BASKA", File.ReadAllText(P("Baska", "b.jpg")));
        Assert.True(File.Exists(targets[1])); // eşi olan satır atlandı, arşivdeki kopya yerinde
        Assert.Equal(1, u.Skipped);
    }

    [Fact]
    public void Resume_PartlyOnOtherMachine_ContinuesRemaining()
    {
        // Yarım günlük: 3 dosya planlandı, ilki bitti, sonra süreç durdu.
        var files = new[] { "a.jpg", "b.jpg", "c.jpg" }.Select(n => Make(P("A", "Kamera", n), n.ToUpperInvariant())).ToArray();
        var journal = P("A", "Arsiv", "_Gunluk", "islem.jsonl");
        var items = files.Select(f => Copy(f, P("A", "Arsiv", "2026-01", Path.GetFileName(f)))).ToList();
        int calls = 0;
        var cts = new CancellationTokenSource();
        var r1 = Record.Exception(() => new Executor(journal, FakeRecycle, [P("A", "Kamera")]).Run(items,
            progress: new SyncProgress(p => { if (calls++ == 1) cts.Cancel(); }), ct: cts.Token));
        Assert.IsType<OperationCanceledException>(r1);
        Assert.Equal(2, Executor.Pending(journal).Count);

        Directory.Move(P("A"), P("B"));
        journal = P("B", "Arsiv", "_Gunluk", "islem.jsonl");
        RewriteHeader(journal, @"Q:\FdArsiv", @"Q:\FdKamera");
        var found = Executor.FindUnfinishedIn(P("B", "Arsiv", "_Gunluk"));
        Assert.Equal(2, found.Single().Remaining); // kök bulunmadan da bitmemiş iş görünür

        var r2 = new Executor(journal, FakeRecycle).WithLocate(_ => P("B", "Kamera")).Resume();

        Assert.Equal(2, r2.Done);
        Assert.Empty(Executor.Pending(journal, _ => P("B", "Kamera")));
        Assert.True(File.Exists(P("B", "Arsiv", "2026-01", "c.jpg")));
        var appended = File.ReadAllLines(journal).Skip(1).Select(l => JsonSerializer.Deserialize<JournalEntry>(l)!).ToList();
        Assert.All(appended, e => Assert.StartsWith("1:", e.Source));
    }

    [Fact]
    public void Clean_MultiRoot_JournalCoversBothRoots()
    {
        var k1 = P("K1"); var k2 = P("K2");
        var s1 = Make(P("K1", "x.jpg"), "X"); var s2 = Make(P("K2", "alt", "y.jpg"), "Y");
        var journal = P("K1", "_Ayiklananlar", "_Gunluk", "temizlik.jsonl");
        new Executor(journal, roots: [k1, k2]).Run(
            [Move(s1, P("K1", "_Ayiklananlar", "Tekrarlar", "x.jpg")), Move(s2, P("K2", "_Ayiklananlar", "Tekrarlar", "alt", "y.jpg"))],
            move: true);

        var lines = File.ReadAllLines(journal);
        var h = JsonSerializer.Deserialize<JournalHeader>(lines[0])!;
        Assert.Equal(new[] { k1, k2 }, h.Roots.Select(r => r.Path));
        Assert.Contains(lines.Skip(1), l => JsonSerializer.Deserialize<JournalEntry>(l)!.Source == "1:alt/y.jpg");

        var u = Executor.Undo(journal, recycle: _ => throw new InvalidOperationException());
        Assert.Equal(2, u.Done);
        Assert.True(File.Exists(s1));
        Assert.True(File.Exists(s2));
    }

    [MacFact]
    public void Legacy_DriveRootArchive_ResolvesOnMacVolume() =>
        Assert.Equal("/Volumes/FdTest/2026-01/a.jpg",
            JournalRoots.DecodeLegacy(@"E:\2026-01\a.jpg", "/Volumes/FdTest/_Gunluk/islem.jsonl"));

    [Fact]
    public void LegacyJournal_StillUndoes()
    {
        var src = P("Kamera", "a.jpg");
        var target = Make(P("Arsiv", "2026-01", "a.jpg"), "AAAA");
        var journal = P("Arsiv", "_Gunluk", "eski.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(journal)!);
        var e = new JournalEntry { Source = src, Target = target, Action = "Copy", Sha256 = DuplicateFinder.Hash(target), State = "Recycled" };
        File.WriteAllText(journal, JsonSerializer.Serialize(e) + "\n");

        var u = Executor.Undo(journal, recycle: FakeRecycle);

        Assert.Equal(1, u.Done);
        Assert.Equal("AAAA", File.ReadAllText(src));
    }

    [Fact]
    public void Read_TruncatedLastLine_Ignored()
    {
        var (journal, _) = Organize(P("A"));
        File.AppendAllText(journal, "{\"Source\":\"1:a.j");
        Assert.Equal(2, Executor.FinalStates(journal).Count);
        Assert.Empty(Executor.FindUnfinishedIn(Path.GetDirectoryName(journal)!));
    }

    [Fact]
    public void Read_TruncatedHeader_NoEntries_NoCrash()
    {
        var journal = Make(P("Arsiv", "_Gunluk", "yarim.jsonl"), "{\"FormatVersion\":2,\"Roots\":[{\"Id\":\"0\",\"Pa");
        Assert.Empty(Executor.ReadJournal(journal));
        Assert.Empty(Executor.FindUnfinishedIn(P("Arsiv", "_Gunluk")));
        Assert.Equal(0, Executor.Undo(journal, recycle: FakeRecycle).Done);
    }

    [Fact]
    public void Discard_RecycleJournal_IsPortable()
    {
        var f = Make(P("Arsiv", "2026-01", "a.jpg"), "A");
        var bin = new FolderBin(_bin);
        var res = Discarder.Run([new DiscardStep(new MediaFile { Path = f, Kind = FileKind.Photo }, DiscardRoute.RecycleBin, null)],
            P("Arsiv"), bin, P("Arsiv", "_Gunluk"));
        var lines = File.ReadAllLines(res.RecycleJournal!);
        Assert.Contains("\"FormatVersion\"", lines[0]);
        Assert.Equal("0:2026-01/a.jpg", JsonSerializer.Deserialize<JournalEntry>(lines[1])!.Source);
    }

    sealed class FolderBin(string dir) : IRecycleBin
    {
        public bool CanRecycle(string path, long size) => true;
        public bool Send(string path) { File.Move(path, Path.Combine(dir, Guid.NewGuid().ToString("N"))); return true; }
    }

    sealed class SyncProgress(Action<(int, int, string)> a) : IProgress<(int done, int total, string current)>
    {
        public void Report((int done, int total, string current) v) => a(v);
    }

    // ── Gözden geçirmeden: tahmin yok ─────────────────────────────

    [MacFact]
    public void Legacy_DriveRoot_ForeignDrive_NotGuessed()
    {
        const string j = "/Volumes/FdTest/_Gunluk/x.jsonl";
        Assert.Equal("E:", JournalRoots.LegacyPrefix(@"E:\2024\a.jpg", j));
        Assert.Equal("/Volumes/FdTest/2024/a.jpg", JournalRoots.DecodeLegacy(@"E:\2024\a.jpg", j, "E:"));
        Assert.Null(JournalRoots.DecodeLegacy(@"D:\Kamera\b.jpg", j, "E:"));
    }

    [MacFact]
    public void LegacyJournal_OtherDriveWithArchiveName_NotGuessed()
    {
        // Eski günlük: arşiv E:\Arsiv; kaynak başka sürücüde ama yolunda da "Arsiv" geçiyor.
        var target = Make(P("Arsiv", "2026", "a.jpg"), "AAAA");
        var journal = P("Arsiv", "_Gunluk", "eski.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(journal)!);
        var e = new JournalEntry { Source = @"D:\Arsiv\Kamera\a.jpg", Target = @"E:\Arsiv\2026\a.jpg", Action = "Move",
            Sha256 = DuplicateFinder.Hash(target), State = "Recycled" };
        File.WriteAllText(journal, JsonSerializer.Serialize(e) + "\n");

        var u = Executor.Undo(journal, recycle: FakeRecycle);

        Assert.Equal(0, u.Done);
        Assert.NotEmpty(u.NotFoundHere);
        Assert.False(Directory.Exists(P("Arsiv", "Kamera")));
        Assert.True(File.Exists(target));
        Assert.Empty(Executor.UnresolvedRoots(journal)); // eski günlükte klasör sorulmaz: cevap kullanılamaz
    }

    [Fact]
    public void Resume_WrongLocatedRoot_CopyNotDone()
    {
        var src = Make(P("A", "Kamera", "DCIM", "a.jpg"), "AAAA");
        var journal = P("A", "Arsiv", "_Gunluk", "islem.jsonl");
        var item = new PlanItem
        {
            File = new MediaFile { Path = src, Kind = FileKind.Photo }, // eşi olmayan dosyanın hash'i planda yok
            TargetDir = P("A", "Arsiv", "2026"), TargetName = "a.jpg", Action = PlanAction.Move,
        };
        var cts = new CancellationTokenSource(); cts.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() =>
            new Executor(journal, FakeRecycle, [P("A", "Kamera")]).Run([item], ct: cts.Token));
        Directory.Move(P("A"), P("B"));
        journal = P("B", "Arsiv", "_Gunluk", "islem.jsonl");
        RewriteHeader(journal, @"Q:\FdArsiv", @"Q:\FdKamera");
        var impostor = Make(P("Baska", "DCIM", "a.jpg"), "BASKA-KART");

        var r = new Executor(journal, FakeRecycle).WithLocate(_ => P("Baska")).Resume();

        Assert.Equal(1, r.Failed);
        Assert.True(File.Exists(impostor));
        Assert.False(File.Exists(P("B", "Arsiv", "2026", "a.jpg")));
    }
}
