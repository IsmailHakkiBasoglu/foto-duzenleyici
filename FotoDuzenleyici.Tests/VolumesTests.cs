using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.Tests;

/// <summary>Disk kimliği: Mac'te her yolun kökü "/" görünür; disk, bağlama noktasından bulunur.</summary>
public class VolumesTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_vol_" + Guid.NewGuid().ToString("N"));
    public VolumesTests() => Directory.CreateDirectory(_tmp);
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    static readonly string[] Mounts = { "/", "/System/Volumes/Data", "/Volumes/Arsiv" };

    [Fact]
    public void RootOf_ExternalDisk() =>
        Assert.Equal("/Volumes/Arsiv", Volumes.RootOf("/Volumes/Arsiv/2026-01/a.jpg", Mounts));

    [Fact]
    public void RootOf_PrefixNotMount() =>
        Assert.Equal("/Volumes/Arsiv2", Volumes.RootOf("/Volumes/Arsiv2/x", Mounts)); // takılı değil: kendi diski sayılır

    [Fact]
    public void RootOf_Home_IsRoot() =>
        Assert.Equal("/", Volumes.RootOf("/Users/ben/Resimler/a.jpg", Mounts));

    [Fact]
    public void RootOf_MountItself() =>
        Assert.Equal("/Volumes/Arsiv", Volumes.RootOf("/Volumes/Arsiv", Mounts));

    [Fact]
    public void RootOf_CaseInsensitive() =>
        Assert.Equal("/Volumes/Arsiv", Volumes.RootOf("/Volumes/ARSIV/a.jpg", Mounts));

    [Fact]
    public void SameVolume_HomeAndExternal_False() =>
        Assert.False(Volumes.SameVolume(Path.Combine(_tmp, "a.jpg"), TestPaths.Drive("FdYokDisk", "a.jpg")));

    [Fact]
    public void SameVolume_SameFolderTree_True() =>
        Assert.True(Volumes.SameVolume(Path.Combine(_tmp, "a", "x.jpg"), Path.Combine(_tmp, "b", "y.jpg")));

    [Fact]
    public void FreeSpace_TempFolder_Known() => Assert.True(Volumes.FreeSpace(_tmp) > 0);

    [Fact]
    public void Executor_Move_AcrossVolumes_Refuses()
    {
        var src = Path.Combine(_tmp, "a.pdf");
        File.WriteAllText(src, "ICERIK");
        var item = new PlanItem
        {
            File = new MediaFile { Path = src, Kind = FileKind.Pdf },
            TargetDir = TestPaths.Drive("FdYokDisk", "_Ayiklananlar", "Tekrarlar"), TargetName = "a.pdf",
            Action = PlanAction.Duplicate,
        };

        var r = new Executor(Path.Combine(_tmp, "_Gunluk", "t.jsonl")).Run(new[] { item }, move: true);

        Assert.Equal(1, r.Failed);
        Assert.Contains(r.Errors, e => e.Contains("Farklı disk"));
        Assert.Equal("ICERIK", File.ReadAllText(src));
    }
}
