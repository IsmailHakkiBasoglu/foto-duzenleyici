using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Gelen kutusu: yalnız gelen kutusundaki dosyalar arşive yerleşir, arşivdeki dağınık dosyaya dokunulmaz.</summary>
public class InboxTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_inbox_" + Guid.NewGuid().ToString("N"));
    readonly string _in, _ar;
    readonly List<string> _recycled = new();
    static readonly DateTime When = new(2024, 7, 3, 10, 0, 0);

    public InboxTests()
    {
        _in = Path.Combine(_tmp, "gelen");
        _ar = Path.Combine(_tmp, "arsiv");
        Directory.CreateDirectory(_in);
        Directory.CreateDirectory(_ar);
    }
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    static string Make(string dir, string rel, string content)
    {
        var p = Path.Combine(dir, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, content);
        File.SetCreationTime(p, When);
        File.SetLastWriteTime(p, When);
        return p;
    }

    PlanOptions Opt => new() { DestinationRoot = _ar };

    InboxResult Place() => Inbox.Place(_in, Inbox.Snapshot(_in), Opt, p => { _recycled.Add(p); File.Delete(p); }, new DateTime(2026, 12, 11, 9, 0, 0));

    List<string> ArchiveFiles() => Directory.EnumerateFiles(_ar, "*", SearchOption.AllDirectories)
        .Where(p => !p.Contains(Path.DirectorySeparatorChar + "_Gunluk" + Path.DirectorySeparatorChar)).ToList();

    [Fact]
    public void Place_MovesInboxFiles_IntoArchive_EmptiesInbox()
    {
        var a = Make(_in, "a.jpg", "A");
        var b = Make(_in, Path.Combine("alt", "b.jpg"), "BB");

        var r = Place();

        Assert.Equal(2, r.Moved);
        Assert.Equal(0, r.Duplicates);
        Assert.Equal(0, r.Failed);
        Assert.False(File.Exists(a));
        Assert.False(File.Exists(b));
        Assert.Equal(new[] { a, b }.Order(), _recycled.Order());
        var placed = ArchiveFiles();
        Assert.Equal(2, placed.Count);
        Assert.All(placed, p => Assert.Contains("2024-07", p));
        Assert.True(File.Exists(r.Journal));
        Assert.StartsWith(Path.Combine(_ar, "_Gunluk", "gelen-"), r.Journal);
    }

    [Fact]
    public void Place_LeavesMisplacedArchiveFilesAlone()
    {
        var loose = Make(_ar, "dagınık.jpg", "ESKI");
        Make(_in, "a.jpg", "A");

        Place();

        Assert.True(File.Exists(loose));
        Assert.Equal("ESKI", File.ReadAllText(loose));
    }

    [Fact]
    public void Place_CopyOfArchivedFile_GoesToDuplicates_ArchiveCopyKept()
    {
        Make(_in, "ilk.jpg", "AYNI");
        Place();
        var kept = Assert.Single(ArchiveFiles());

        var again = Make(_in, "yine.jpg", "AYNI");
        var r = Place();

        Assert.Equal(0, r.Moved);
        Assert.Equal(1, r.Duplicates);
        Assert.False(File.Exists(again));
        Assert.True(File.Exists(kept));
        Assert.Contains(ArchiveFiles(), p => p.Contains(Path.DirectorySeparatorChar + "_Tekrarlar" + Path.DirectorySeparatorChar));
    }

    [Fact]
    public void Place_Nothing_NoJournal()
    {
        Make(_in, "not.txt", "belge değil medya değil");
        var r = Place();
        Assert.Equal(0, r.Moved + r.Duplicates + r.Failed);
        Assert.Null(r.Journal);
        Assert.False(Directory.Exists(Path.Combine(_ar, "_Gunluk")));
    }

    [Fact]
    public void Place_ThenUndo_ReturnsFileToInbox()
    {
        var a = Make(_in, "a.jpg", "A");
        var r = Place();
        Executor.Undo(r.Journal!, recycle: p => File.Delete(p));
        Assert.True(File.Exists(a));
        Assert.Empty(ArchiveFiles());
    }

    [Fact]
    public void Snapshot_MediaOnly_SortedByPath()
    {
        Make(_in, "b.jpg", "B");
        Make(_in, Path.Combine("alt", "a.mp4"), "AA");
        Make(_in, "inen.jpg.crdownload", "x");
        Make(_in, ".DS_Store", "x");
        Make(_in, "not.txt", "x");

        var s = Inbox.Snapshot(_in);

        Assert.Equal(new[] { Path.Combine(_in, "alt", "a.mp4"), Path.Combine(_in, "b.jpg") }, s.Select(e => e.Path));
        Assert.Equal(2, s[0].Size);
    }

    [Fact]
    public void Snapshot_MissingFolder_Empty() =>
        Assert.Empty(Inbox.Snapshot(Path.Combine(_tmp, "yok")));

    [Fact]
    public void Problem_SameOrNested_Reported()
    {
        Assert.Null(Inbox.Problem(_in, _ar));
        Assert.NotNull(Inbox.Problem(_ar, _ar));
        Assert.NotNull(Inbox.Problem(Path.Combine(_ar, "gelen"), _ar));
        Assert.NotNull(Inbox.Problem(_tmp, _ar));
    }

    /// <summary>Pencere kapanınca yarım kalan yerleştirme: kalanları yeni iş üstlenir, eski günlük "yarım" görünmez.</summary>
    [Fact]
    public void Place_AfterInterruptedRun_OldJournalNotLeftUnfinished()
    {
        Make(_in, "a.jpg", "A");
        Make(_in, "b.jpg", "BB");
        using var cts = new CancellationTokenSource();
        Assert.ThrowsAny<OperationCanceledException>(() =>
            Inbox.Place(_in, Inbox.Snapshot(_in), Opt, p => { File.Delete(p); cts.Cancel(); }, new DateTime(2026, 12, 11, 8, 0, 0), cts.Token));
        Assert.Single(Executor.FindUnfinished(_ar));

        var r = Place();

        Assert.Equal(1, r.Moved);
        Assert.Empty(Executor.FindUnfinished(_ar));
        Assert.Empty(Inbox.Snapshot(_in));
    }

    /// <summary>Kullanıcının aynı klasörden başlatıp durdurduğu Düzenle: günlüğü kapanmaz, bekleyen dosyasına dokunulmaz.</summary>
    [Fact]
    public void Place_UsersUnfinishedOrganize_FilesWait()
    {
        Make(_in, "x.jpg", "X");
        Make(_in, "y.jpg", "YY");
        var session = new OrganizeSession([_in], Opt);
        session.Scan();
        var journal = Path.Combine(_ar, "_Gunluk", "islem-1.jsonl");
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => new Executor(journal).Run(session.BuildPlan().Items, false, null, cts.Token));
        Make(_in, "a.jpg", "AAA");

        var r = Place();

        Assert.Equal(1, r.Moved);
        Assert.Equal(2, r.Waiting);
        Assert.Equal(2, Executor.Pending(journal).Count);
        Assert.Equal(2, Inbox.Snapshot(_in).Count);
    }

    /// <summary>Çöpe gittikten sonra, sonucu yazılmadan çökme: devralınınca dosya Geri Al'dan düşmez.</summary>
    [Fact]
    public void Place_AfterCrash_StartedFile_StillUndoable()
    {
        Make(_in, "a.jpg", "A");
        Make(_in, "b.jpg", "BB");
        using var cts = new CancellationTokenSource();
        string? gone = null;
        Assert.ThrowsAny<OperationCanceledException>(() => Inbox.Place(_in, Inbox.Snapshot(_in), Opt,
            p => { gone = p; File.Delete(p); cts.Cancel(); }, new DateTime(2026, 12, 11, 8, 0, 0), cts.Token));
        var old = Assert.Single(Executor.FindUnfinished(_ar)).Journal;
        File.WriteAllLines(old, File.ReadAllLines(old)[..^1]); // "Recycled" satırı yazılamamış

        Place();
        Assert.Empty(Executor.FindUnfinished(_ar));
        Executor.Undo(old, recycle: File.Delete);

        Assert.True(File.Exists(gone));
    }

    [Fact]
    public void Place_OnlySettledFiles_OthersWait()
    {
        var a = Make(_in, "a.jpg", "A");
        var b = Make(_in, "b.jpg", "B");
        var settled = Inbox.Snapshot(_in);
        File.AppendAllText(b, "sürüyor");
        var c = Make(_in, "c.jpg", "C");

        var r = Inbox.Place(_in, settled, Opt, File.Delete, DateTime.Now);

        Assert.Equal(1, r.Moved);
        Assert.False(File.Exists(a));
        Assert.True(File.Exists(b));
        Assert.True(File.Exists(c));
    }

    [Fact]
    public void Place_SameSecond_SeparateJournals()
    {
        Make(_in, "a.jpg", "A");
        var first = Place();
        Make(_in, "b.jpg", "B");
        var second = Place();
        Assert.NotEqual(first.Journal, second.Journal);
        Assert.Single(Executor.FinalStates(second.Journal!));
    }

    [Fact]
    public void Place_UsersTempLikeFile_Survives()
    {
        Make(_in, "a.jpg", "A");
        var target = Place();
        var placed = Assert.Single(ArchiveFiles());
        Executor.Undo(target.Journal!, recycle: File.Delete);
        Directory.CreateDirectory(Path.GetDirectoryName(placed)!);
        File.WriteAllText(placed + ".kopya_tmp", "KULLANICININ");
        File.WriteAllText(Path.Combine(_in, "a.jpg.geri_tmp"), "KULLANICININ");

        var r = Place();
        Executor.Undo(r.Journal!, recycle: File.Delete);

        Assert.Equal("KULLANICININ", File.ReadAllText(placed + ".kopya_tmp"));
        Assert.Equal("KULLANICININ", File.ReadAllText(Path.Combine(_in, "a.jpg.geri_tmp")));
    }

    [Fact]
    public void Problem_LinkToArchive_Reported()
    {
        var link = Path.Combine(_tmp, "bag");
        try { Directory.CreateSymbolicLink(link, _ar); }
        catch (IOException) { return; } // Windows'ta geliştirici kipi kapalı
        Assert.NotNull(Inbox.Problem(link, _ar));
        Assert.NotNull(Inbox.Problem(Path.Combine(link, "alt"), _ar));
        Assert.Throws<InvalidOperationException>(() => Inbox.Place(link, [], Opt, File.Delete, DateTime.Now));
    }

    [Fact]
    public void Snapshot_SkipsPdf_AndLinkedFolders()
    {
        Make(_in, "fatura.pdf", "P");
        Make(_ar, "x.jpg", "X");
        try { Directory.CreateSymbolicLink(Path.Combine(_in, "bag"), _ar); } catch (IOException) { }
        Assert.Empty(Inbox.Snapshot(_in));
    }

    /// <summary>Kopyalandıktan sonra, çöpe gitmeden eşitleme uygulaması dosyayı değiştirdi: yeni hâli yerinde kalır.</summary>
    [Fact]
    public void Resume_SourceChangedAfterCopy_SourceKept()
    {
        var a = Make(_in, "a.jpg", "ESKI");
        var session = new OrganizeSession([_in], Opt);
        session.Scan();
        var item = Assert.Single(session.BuildPlan().Items);
        item.File.Sha256 = DuplicateFinder.Hash(a);
        var journal = Path.Combine(_ar, "_Gunluk", "islem-1.jsonl");
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => new Executor(journal).Run([item], true, null, cts.Token));
        Directory.CreateDirectory(item.TargetDir);
        File.Copy(a, item.TargetPath);
        File.WriteAllText(a, "YENI");

        var r = new Executor(journal, File.Delete).Resume();

        Assert.Equal("YENI", File.ReadAllText(a));
        Assert.Contains(r.Errors, e => e.Contains(Executor.ChangedNote));
    }

    /// <summary>İlk dosya kopyalanırken sıradaki yeniden yazılırsa yeni sürüm iki yoklamayı beklemeden taşınmaz.</summary>
    [Fact]
    public void Place_NextFileRewrittenDuringRun_NotTouched()
    {
        Make(_in, "a.jpg", "A");
        Make(_in, "b.jpg", "BB");
        string? other = null;
        var r = Inbox.Place(_in, Inbox.Snapshot(_in), Opt, p =>
        {
            File.Delete(p);
            if (other is null) File.WriteAllText(other = Path.Combine(_in, p.EndsWith("a.jpg") ? "b.jpg" : "a.jpg"), "YENI SURUM");
        }, DateTime.Now);
        Assert.Equal(1, r.Moved);
        Assert.Equal(1, r.Failed);
        Assert.Equal("YENI SURUM", File.ReadAllText(other!));
    }

    [Fact]
    public void Place_UsersUnfinishedOrganize_SeenThroughLink_FilesWait()
    {
        var x = Make(_in, "x.jpg", "X");
        var session = new OrganizeSession([_in], Opt);
        session.Scan();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() =>
            new Executor(Path.Combine(_ar, "_Gunluk", "islem-1.jsonl")).Run(session.BuildPlan().Items, false, null, cts.Token));
        var link = Path.Combine(_tmp, "bag");
        try { Directory.CreateSymbolicLink(link, _in); } catch (IOException) { return; }

        var r = Inbox.Place(link, Inbox.Snapshot(link), Opt, File.Delete, DateTime.Now);

        Assert.Equal(1, r.Waiting);
        Assert.True(File.Exists(x));
    }

    [Fact]
    public void Place_VeryLongName_Works()
    {
        Make(_in, new string('u', 236) + ".jpg", "A");
        Assert.Equal(1, Inbox.Place(_in, Inbox.Snapshot(_in), new PlanOptions { DestinationRoot = _ar, RenameWithDate = false },
            File.Delete, DateTime.Now).Moved);
    }

    /// <summary>Aynı çökme, ama vazgeçilmeden doğrudan Geri Al: dosya yine döner.</summary>
    [Fact]
    public void Undo_AfterCrash_StartedFile_Returns()
    {
        var a = Make(_in, "a.jpg", "A");
        var j = Place().Journal!;
        File.WriteAllLines(j, File.ReadAllLines(j)[..^1]);
        Assert.False(File.Exists(a));

        var r = Executor.Undo(j, recycle: File.Delete);

        Assert.Equal(1, r.Done);
        Assert.Equal("A", File.ReadAllText(a));
        Assert.Empty(ArchiveFiles());
    }

    [Fact]
    public void Undo_AfterCrash_ThenResume_DoesNotMoveAgain()
    {
        var a = Make(_in, "a.jpg", "A");
        var j = Place().Journal!;
        File.WriteAllLines(j, File.ReadAllLines(j)[..^1]);
        Executor.Undo(j, recycle: File.Delete);

        Assert.Empty(Executor.Pending(j));
        new Executor(j, File.Delete).Resume();

        Assert.True(File.Exists(a));
        Assert.Empty(ArchiveFiles());
    }

    /// <summary>Düzenle yarım kaldıktan sonra disk başka yoldan bağlandı: günlükteki kök bulunamasa da bekleyen dosya tanınır.</summary>
    [Fact]
    public void Place_UsersUnfinishedOrganize_RootMovedElsewhere_FilesWait()
    {
        var old = Path.Combine(_tmp, "eski-yol");
        Make(old, "x.jpg", "X");
        var session = new OrganizeSession([old], Opt);
        session.Scan();
        var journal = Path.Combine(_ar, "_Gunluk", "islem-1.jsonl");
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => new Executor(journal, roots: [old]).Run(session.BuildPlan().Items, true, null, cts.Token));
        Directory.Delete(_in);
        Directory.Move(old, _in);
        Make(_in, "a.jpg", "AAA");
        Make(_in, Path.Combine("alt", "x.jpg"), "BASKA BOY"); // adı aynı, dosya başka

        var r = Place();

        Assert.Equal(2, r.Moved);
        Assert.Equal(1, r.Waiting);
        Assert.True(File.Exists(Path.Combine(_in, "x.jpg")));
    }

    /// <summary>Günlük satırı bozulmuş ya da elle değiştirilmişse adı uygulamanın vermediği dosya silinmez.</summary>
    [Theory]
    [InlineData("tatil.jpg")]
    [InlineData(".fd-tatil.kopya_tmp")]
    public void Abandon_TempNameNotOurs_FileSurvives(string name)
    {
        var x = Make(_in, "x.jpg", "X");
        var session = new OrganizeSession([_in], Opt);
        session.Scan();
        var item = session.BuildPlan().Items.Single();
        var journal = Path.Combine(_ar, "_Gunluk", "islem-1.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(journal)!);
        File.WriteAllText(journal, System.Text.Json.JsonSerializer.Serialize(new JournalEntry
            { Source = x, Target = item.TargetPath!, Action = "Move", State = "Started", Temp = name }) + "\n");
        var mine = Make(Path.GetDirectoryName(item.TargetPath!)!, name, "KULLANICININ");

        Executor.Abandon(journal);

        Assert.True(File.Exists(mine));
    }

    /// <summary>Başlıksız eski günlük: mutlak yol diski yokken de çözülmüş sayılır, bekleyen dosya yine tanınır.</summary>
    [Fact]
    public void Place_OldJournalWithoutHeader_SourceElsewhere_FileWaits()
    {
        var x = Make(_in, "x.jpg", "X");
        var journal = Path.Combine(_ar, "_Gunluk", "islem-1.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(journal)!);
        File.WriteAllText(journal, System.Text.Json.JsonSerializer.Serialize(new JournalEntry
            { Source = Path.Combine(_tmp, "eski-kart", "x.jpg"), Target = Path.Combine(_ar, "2024", "x.jpg"), Action = "Move", State = "Planned" }) + "\n");

        var r = Place();

        Assert.Equal((0, 1), (r.Moved, r.Waiting));
        Assert.True(File.Exists(x));
    }

    [Fact]
    public void Place_ArchiveMissing_NotCreated_SourceKept()
    {
        var x = Make(_in, "x.jpg", "X");
        Directory.Delete(_ar);

        Assert.Throws<DirectoryNotFoundException>(() => Place());

        Assert.False(Directory.Exists(_ar));
        Assert.True(File.Exists(x));
    }

    /// <summary>Komut satırından Geri Al: kutu ayarlarda kapanır, öbür ayarlar kalır; ilgisiz iş kutuya dokunmaz.</summary>
    [Fact]
    public void TurnOffFor_OnlyWhenFilesReturnToInbox()
    {
        var path = Path.Combine(_tmp, "ayarlar.json");
        var json = System.Text.Json.JsonSerializer.Serialize(new { Theme = "Koyu", InboxFolder = _in, InboxArchive = _ar });
        File.WriteAllText(path, json);

        Assert.Null(Inbox.TurnOffFor(path, [Path.Combine(_tmp, "baska", "a.jpg")]));
        Assert.Equal(json, File.ReadAllText(path));

        Assert.Equal(_in, Inbox.TurnOffFor(path, [Path.Combine(_in, "a.jpg")]));
        var s = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
        Assert.Null(s["InboxFolder"]);
        Assert.Null(s["InboxArchive"]);
        Assert.Equal("Koyu", (string?)s["Theme"]);
        Assert.Null(Inbox.TurnOffFor(Path.Combine(_tmp, "yok.json"), [Path.Combine(_in, "a.jpg")]));
    }
}
