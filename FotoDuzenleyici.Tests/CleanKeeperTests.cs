using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Temizle: kopyada kalan konum (öncelikli klasör → en eski) ve _Ayiklananlar'ın taranmaması.</summary>
public class CleanKeeperTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_cleankeep_" + Guid.NewGuid().ToString("N"));
    public CleanKeeperTests() => Directory.CreateDirectory(_tmp);
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    static MediaFile F(string path, int day) =>
        new() { Path = path, Kind = FileKind.Photo, Size = 10, Created = new DateTime(2024, 1, day) };

    static DuplicateGroup G(params MediaFile[] m) => new() { Keeper = m[0], Copies = m.Skip(1).ToList() };

    static readonly string[] Priority = { TestPaths.W(@"D:\Aile") };
    static bool Pref(MediaFile f) => DuplicateKeeper.InAny(f, Priority);

    [Fact]
    public void PriorityFolder_BeatsOldest()
    {
        var oldest = F(TestPaths.W(@"E:\Indirilenler\a.jpg"), 1);
        var fam = F(TestPaths.W(@"D:\Aile\2024\a.jpg"), 9);
        Assert.Same(fam, DuplicateKeeper.Choose(G(oldest, fam), Pref));
    }

    [Fact]
    public void NoPriorityMatch_OldestKept()
    {
        var oldest = F(TestPaths.W(@"E:\x\a.jpg"), 1);
        var other = F(TestPaths.W(@"F:\y\a.jpg"), 9);
        Assert.Same(oldest, DuplicateKeeper.Choose(G(oldest, other), Pref));
    }

    [Fact]
    public void UserChoice_BeatsPriority()
    {
        var fam = F(TestPaths.W(@"D:\Aile\a.jpg"), 1);
        var other = F(TestPaths.W(@"F:\y\a.jpg"), 9);
        Assert.Same(other, DuplicateKeeper.Choose(G(fam, other), Pref, new HashSet<MediaFile> { other }));
    }

    [Fact]
    public void InAny_DoesNotConfuseSiblingPrefix()
    {
        Assert.False(DuplicateKeeper.InAny(F(TestPaths.W(@"D:\Aile2\a.jpg"), 1), Priority));
        Assert.True(DuplicateKeeper.InAny(F(TestPaths.W(@"d:\aile\a.jpg"), 1), Priority));
        Assert.True(DuplicateKeeper.InAny(F(TestPaths.W(@"E:\a.jpg"), 1), new[] { TestPaths.W(@"E:\") }));
    }

    [Fact]
    public void Scanner_SkipsRejectsFolder_AtAnyDepth()
    {
        void Make(string rel) { var p = Path.Combine(_tmp, rel); Directory.CreateDirectory(Path.GetDirectoryName(p)!); File.WriteAllText(p, rel); }
        Make(TestPaths.W(@"kok\_Ayiklananlar\a.pdf"));
        Make(TestPaths.W(@"kok\alt\_Ayiklananlar\Tekrarlar\b.pdf"));
        Make(TestPaths.W(@"kok\c.pdf"));
        var files = new Scanner(new ScanOptions { Roots = { Path.Combine(_tmp, "kok") }, IncludedKinds = { FileKind.Pdf } }).Scan();
        Assert.Equal(new[] { "c.pdf" }, files.Select(f => f.FileName));
    }
}
