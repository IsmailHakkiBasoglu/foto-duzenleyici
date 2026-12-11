using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.Tests;

/// <summary>Kart tanıma: kökünde DCIM olan disk fotoğraf makinesi kartıdır.</summary>
public class CameraCardsTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_card_" + Guid.NewGuid().ToString("N"));
    public CameraCardsTests() => Directory.CreateDirectory(_tmp);
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    string Disk(string name, bool dcim)
    {
        var p = Path.Combine(_tmp, name);
        Directory.CreateDirectory(dcim ? Path.Combine(p, "DCIM") : p);
        return p;
    }

    [Fact]
    public void Find_OnlyDisksWithDcim()
    {
        var card = Disk("kart", dcim: true);
        var stick = Disk("bellek", dcim: false);

        var found = CameraCards.Find(new[] { new MountedVolume(card, "NIKON D750"), new MountedVolume(stick, "USB") });

        var c = Assert.Single(found);
        Assert.Equal(card, c.Root);
        Assert.Equal("NIKON D750", c.Name);
    }

    [Fact]
    public void Find_DcimLowercase_StillCard()
    {
        var p = Path.Combine(_tmp, "kucuk");
        Directory.CreateDirectory(Path.Combine(p, "dcim"));
        // Windows ve Mac'te kart dosya sistemi (FAT / exFAT) büyük-küçük harf ayırmaz; Linux CI'da ayırır.
        Assert.Equal(OperatingSystem.IsLinux() ? 0 : 1, CameraCards.Find(new[] { new MountedVolume(p, null) }).Count);
    }

    [Fact]
    public void Find_NoLabel_UsesFolderOrDriveName()
    {
        var card = Disk("EOS_DIGITAL", dcim: true);
        Assert.Equal("EOS_DIGITAL", CameraCards.Find(new[] { new MountedVolume(card, " ") })[0].Name);
        Assert.Equal("E:", CameraCards.NameOf(@"E:\", null));
    }

    [Fact]
    public void Find_MissingDisk_Skipped() =>
        Assert.Empty(CameraCards.Find(new[] { new MountedVolume(Path.Combine(_tmp, "yok"), "X") }));

    [Theory]
    [InlineData("/Volumes/NIKON", true)]
    [InlineData("/Volumes/Macintosh HD", true)]
    [InlineData("/", false)]
    [InlineData("/System/Volumes/Data", false)]
    [InlineData("/private/var/vm", false)]
    public void MacCandidate_OnlyUnderVolumes(string root, bool expected) =>
        Assert.Equal(expected, CameraCards.IsMacCandidate(root));
}
