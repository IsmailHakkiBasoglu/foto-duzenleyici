using System.Globalization;
using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Seri çekim gruplama: aynı makine, ≤ 2 s arayla, en az 3 kare, yalnız EXIF tarihli fotoğraflar.</summary>
public class BurstsTests
{
    public BurstsTests() => CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

    static int _n;

    static MediaFile F(int sec, string model = "X-T5", string? serial = null, string? subSec = null,
        FileKind kind = FileKind.Photo, DateSource src = DateSource.Exif) => new()
    {
        Path = TestPaths.W($@"C:\a\{++_n:D4}.jpg"),
        Kind = kind,
        Taken = new DateTime(2026, 8, 14, 10, 0, 0).AddSeconds(sec),
        DateSource = src,
        Make = "FUJIFILM",
        Model = model,
        Serial = serial,
        SubSec = subSec,
    };

    [Fact]
    public void Group_ThreeWithinTwoSeconds_OneGroup()
    {
        var a = new[] { F(0), F(1), F(3) };
        var g = Assert.Single(Bursts.Group(a));
        Assert.Equal(a, g);
    }

    [Fact]
    public void Group_GapOverTwo_Splits()
    {
        var a = new[] { F(0), F(1), F(4), F(5), F(6) };
        var g = Assert.Single(Bursts.Group(a));
        Assert.Equal(a[2..], g);
    }

    [Fact]
    public void Group_TwoFrames_NoGroup() => Assert.Empty(Bursts.Group([F(0), F(1)]));

    [Fact]
    public void Group_DifferentCamera_Splits()
    {
        var a = new[] { F(0), F(0, "X-E4"), F(1), F(1, "X-E4"), F(2), F(30, "X-E4") };
        var g = Assert.Single(Bursts.Group(a));
        Assert.Equal(new[] { a[0], a[2], a[4] }, g);
    }

    [Fact]
    public void Group_SameModelDifferentSerial_Splits()
    {
        var a = new[] { F(0, serial: "1"), F(1, serial: "2"), F(2, serial: "1"), F(3, serial: "2") };
        Assert.Empty(Bursts.Group(a));
    }

    [Fact]
    public void Group_SubSecSameSecond()
    {
        var c = F(0, subSec: "70");
        var a = F(0, subSec: "10");
        var b = F(0, subSec: "40");
        var g = Assert.Single(Bursts.Group([c, a, b]));
        Assert.Equal(new[] { a, b, c }, g);
    }

    [Fact]
    public void Group_NonExifDate_Excluded()
    {
        var a = new[] { F(0), F(1, src: DateSource.FileName), F(2), F(3) };
        var g = Assert.Single(Bursts.Group(a));
        Assert.Equal(new[] { a[0], a[2], a[3] }, g);
    }

    [Fact]
    public void Group_VideosAndRaw_Ignored()
    {
        var a = new[] { F(0, kind: FileKind.Raw), F(1, kind: FileKind.Video), F(2, kind: FileKind.Raw) };
        Assert.Empty(Bursts.Group(a));
    }

    [Fact]
    public void Group_TwoBursts_TimeOrdered()
    {
        var a = new[] { F(20), F(21), F(22), F(0), F(1), F(2) };
        var g = Bursts.Group(a);
        Assert.Equal(2, g.Count);
        Assert.Equal(a[3], g[0][0]);
        Assert.Equal(a[0], g[1][0]);
    }
}
