using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

public class JournalRootsTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_roots_" + Guid.NewGuid().ToString("N"));

    public JournalRootsTests() => Directory.CreateDirectory(_tmp);
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch (IOException) { } }

    string P(params string[] parts) => Path.Combine([_tmp, .. parts]);

    static JournalHeader Header(params string[] paths) =>
        new(2, paths.Select((p, i) => new JournalRoot(i.ToString(), p)).ToList());

    [Fact]
    public void HomeOf_Gunluk() =>
        Assert.Equal(P("Arsiv"), JournalRoots.HomeOf(P("Arsiv", "_Gunluk", "islem-1.jsonl")));

    [Fact]
    public void HomeOf_TemizleGunlugu() =>
        Assert.Equal(P("Kok"), JournalRoots.HomeOf(P("Kok", "_Ayiklananlar", "_Gunluk", "t.jsonl")));

    [Fact]
    public void Encode_UnderHome()
    {
        var r = JournalRoots.Create(P("Arsiv", "_Gunluk", "x.jsonl"), [P("Arsiv", "2026-01", "2026-01-Foto", "a.jpg")]);
        Assert.Equal("0:2026-01/2026-01-Foto/a.jpg", r.Encode(P("Arsiv", "2026-01", "2026-01-Foto", "a.jpg")));
    }

    [Fact]
    public void Encode_LongestRoot()
    {
        // Ev A/Arsiv; kökler A ve A/alt: A/alt/x.jpg alt kökle kodlanır... ama alt, A'nın içinde olduğundan atılır.
        // En uzun kök kuralı ev ile dış kök arasında sınanır: kaynak A, ev A/Arsiv.
        var r = JournalRoots.Create(P("A", "Arsiv", "_Gunluk", "x.jsonl"), [P("A", "b.jpg")], [P("A")]);
        Assert.Equal("0:x.jpg", r.Encode(P("A", "Arsiv", "x.jpg")));
        Assert.Equal("1:b.jpg", r.Encode(P("A", "b.jpg")));
    }

    [Fact]
    public void Create_AddsFolderForUncoveredPath()
    {
        var r = JournalRoots.Create(P("Arsiv", "_Gunluk", "x.jsonl"), [P("Kamera", "DCIM", "a.jpg")]);
        Assert.Equal(2, r.Header.Roots.Count);
        Assert.Equal(P("Kamera", "DCIM"), r.Header.Roots[1].Path);
        Assert.Equal("1:a.jpg", r.Encode(P("Kamera", "DCIM", "a.jpg")));
    }

    [Fact]
    public void Create_DropsNestedRoot()
    {
        var r = JournalRoots.Create(P("Arsiv", "_Gunluk", "x.jsonl"), [], [P("K"), P("K", "alt"), P("Arsiv", "ic")]);
        Assert.Equal(new[] { P("Arsiv"), P("K") }, r.Header.Roots.Select(x => x.Path));
        Assert.Equal(new[] { "0", "1" }, r.Header.Roots.Select(x => x.Id));
    }

    [Fact]
    public void RoundTrip_TurkishSpaces()
    {
        var journal = P("Arsiv", "_Gunluk", "x.jsonl");
        var file = P("Arsiv", "Fotoğraflar", "Şubat Tatili", "İzmir 1.jpg");
        var r = JournalRoots.Create(journal, [file]);
        var stored = r.Encode(file);
        Assert.Equal("0:Fotoğraflar/Şubat Tatili/İzmir 1.jpg", stored);
        Assert.Equal(file, JournalRoots.Resolve(journal, r.Header, null).Decode(stored));
    }

    [Fact]
    public void Resolve_HomeFromJournalLocation()
    {
        var r = JournalRoots.Resolve(P("Arsiv", "_Gunluk", "x.jsonl"), Header(@"Q:\FdArsiv"), null);
        Assert.Equal(P("Arsiv", "a.jpg"), r.Decode("0:a.jpg"));
        Assert.Empty(r.Unresolved);
    }

    [Fact]
    public void Resolve_MissingRoot_AsksLocate()
    {
        Directory.CreateDirectory(P("Kamera"));
        string? asked = null;
        var r = JournalRoots.Resolve(P("Arsiv", "_Gunluk", "x.jsonl"), Header(@"Q:\FdArsiv", @"Q:\FdKamera"),
            root => { asked = root; return P("Kamera"); });
        Assert.Equal(@"Q:\FdKamera", asked);
        Assert.Equal(P("Kamera", "a.jpg"), r.Decode("1:a.jpg"));
        Assert.True(r.WasRelocated("1:a.jpg"));
        Assert.False(r.WasRelocated("0:a.jpg"));
    }

    [Fact]
    public void Resolve_ExistingRoot_NotAsked()
    {
        Directory.CreateDirectory(P("Kamera"));
        var r = JournalRoots.Resolve(P("Arsiv", "_Gunluk", "x.jsonl"), Header(P("Arsiv"), P("Kamera")),
            _ => throw new InvalidOperationException("sorulmamalı"));
        Assert.Equal(P("Kamera", "a.jpg"), r.Decode("1:a.jpg"));
        Assert.False(r.WasRelocated("1:a.jpg"));
    }

    [Fact]
    public void Resolve_MissingRoot_NoLocate_Unresolved()
    {
        var r = JournalRoots.Resolve(P("Arsiv", "_Gunluk", "x.jsonl"), Header(@"Q:\FdArsiv", @"Q:\FdKamera"), null);
        Assert.Null(r.Decode("1:a.jpg"));
        Assert.Equal(new[] { @"Q:\FdKamera" }, r.Unresolved);
    }

    [Fact]
    public void Resolve_LocateReturnsMissingFolder_Unresolved()
    {
        var r = JournalRoots.Resolve(P("Arsiv", "_Gunluk", "x.jsonl"), Header(@"Q:\FdArsiv", @"Q:\FdKamera"),
            _ => P("yok"));
        Assert.Null(r.Decode("1:a.jpg"));
        Assert.Equal(new[] { @"Q:\FdKamera" }, r.Unresolved);
    }

    [Theory]
    [InlineData("a.jpg")]
    [InlineData("9:x")]
    [InlineData("")]
    [InlineData("0:../disari.jpg")]
    [InlineData(@"E:\Arsiv\a.jpg")]
    public void Decode_Malformed_Null(string stored)
    {
        var r = JournalRoots.Resolve(P("Arsiv", "_Gunluk", "x.jsonl"), Header(@"Q:\FdArsiv"), null);
        Assert.Null(r.Decode(stored));
    }

    [MacFact]
    public void Legacy_WindowsPathOnMac_MapsByArchiveName()
    {
        var journal = P("Arsiv", "_Gunluk", "islem.jsonl");
        Assert.Equal(P("Arsiv", "2026-01", "a.jpg"), JournalRoots.DecodeLegacy(@"E:\Arsiv\2026-01\a.jpg", journal));
        Assert.Equal(P("Arsiv", "2026-01", "a.jpg"), JournalRoots.DecodeLegacy(@"E:\Yedek\arsiv\2026-01\a.jpg", journal));
        Assert.Null(JournalRoots.DecodeLegacy(@"D:\Kamera\b.jpg", journal));
        Assert.Equal("/Users/x/a.jpg", JournalRoots.DecodeLegacy("/Users/x/a.jpg", journal));
    }

    [WindowsFact]
    public void Legacy_OnWindows_AsIs() =>
        Assert.Equal(@"D:\Kamera\b.jpg", JournalRoots.DecodeLegacy(@"D:\Kamera\b.jpg", P("Arsiv", "_Gunluk", "x.jsonl")));

    [WindowsFact]
    public void Resolve_UnixRootOnWindows_Asked()
    {
        // Mac'te yazılmış "/Users/…" kökü Windows'ta geçerli sürücüye göre var gibi görünebilir: yine sorulmalı.
        var kamera = P("Kamera");
        Directory.CreateDirectory(kamera);
        var unixLike = kamera[2..].Replace('\\', '/');
        string? asked = null;
        var r = JournalRoots.Resolve(P("Arsiv", "_Gunluk", "x.jsonl"), Header(@"Q:\FdArsiv", unixLike), root => { asked = root; return kamera; });
        Assert.Equal(unixLike, asked);
        Assert.True(r.WasRelocated("1:a.jpg"));
    }
}
