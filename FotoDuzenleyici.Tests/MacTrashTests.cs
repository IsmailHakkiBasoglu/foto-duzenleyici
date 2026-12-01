using System.Runtime.Versioning;
using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.Tests;

/// <summary>macOS Çöp Sepeti ve ortak kutu: kalıcı silme yok, gidemeyen dosya yerinde kalır.</summary>
public class MacTrashTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_trash_" + Guid.NewGuid().ToString("N"));
    public MacTrashTests() => Directory.CreateDirectory(_tmp);
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    string Make(string rel, string content = "x")
    {
        var p = Path.Combine(_tmp, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, content);
        return p;
    }

    /// <summary>Çöpe atar ve testin kendi dosyasını Çöp Sepeti'nden temizler (kullanıcının çöpünde test artığı kalmasın).</summary>
    [SupportedOSPlatform("macos")]
    static bool SendAndClean(string p)
    {
        bool ok = MacTrash.Instance.Send(p, out var trashed);
        if (trashed is not null) { Assert.True(File.Exists(trashed), trashed); File.Delete(trashed); }
        return ok;
    }

    [MacFact, SupportedOSPlatform("macos")]
    public void MacTrash_Send_RemovesFromOrigin()
    {
        var p = Make("a.jpg");
        Assert.True(MacTrash.Instance.CanRecycle(p, 1));
        Assert.True(SendAndClean(p));
        Assert.False(File.Exists(p));
    }

    [MacFact, SupportedOSPlatform("macos")]
    public void MacTrash_MissingFile_ReturnsFalse() =>
        Assert.False(MacTrash.Instance.Send(Path.Combine(_tmp, "yok.jpg")));

    [MacFact, SupportedOSPlatform("macos")]
    public void MacTrash_TurkishPath_Sends()
    {
        var p = Make(Path.Combine("Şubat", "İzmir çarşı.jpg"));
        Assert.True(SendAndClean(p));
        Assert.False(File.Exists(p));
    }

    [Fact]
    public void RecycleBins_Current_IsPlatformBin()
    {
        var bin = RecycleBins.Current;
        if (OperatingSystem.IsWindows()) Assert.IsType<WindowsRecycleBin>(bin);
        else if (OperatingSystem.IsMacOS()) Assert.IsType<MacTrash>(bin);
    }

    sealed class RefusingBin : IRecycleBin
    {
        public bool CanRecycle(string path, long size) => true;
        public bool Send(string path) => false;
    }

    [Fact]
    public void Executor_SourceNotRecyclable_CopyDone_SourceKept()
    {
        var src = Make(Path.Combine("kaynak", "a.pdf"), "ICERIK");
        var item = new PlanItem
        {
            File = new MediaFile { Path = src, Kind = FileKind.Pdf },
            TargetDir = Path.Combine(_tmp, "arsiv"), TargetName = "a.pdf", Action = PlanAction.Move,
        };

        var journal = Path.Combine(_tmp, "_Gunluk", "j.jsonl");
        var r = new Executor(journal, Executor.RecycleWith(new RefusingBin())).Run(new[] { item });

        // Kopya doğrulandı: iş yapıldı sayılır; kaynak çöpe gidemediği için yerinde kalır ve uyarı yazılır.
        Assert.Equal((1, 0), (r.Done, r.Failed));
        Assert.Contains(r.Errors, e => e.Contains("yerinde bırakıldı"));
        Assert.Equal("ICERIK", File.ReadAllText(src));
        Assert.Equal("ICERIK", File.ReadAllText(Path.Combine(_tmp, "arsiv", "a.pdf")));
        var last = Executor.FinalStates(journal).Single();
        Assert.Equal("Copied", last.State);
        Assert.True(last.KeepSource); // devamda yeniden denenmez
    }
}
