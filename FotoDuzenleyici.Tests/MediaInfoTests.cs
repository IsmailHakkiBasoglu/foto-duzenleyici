using System.Globalization;
using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Görüntüleyici açılınca okunan EXIF ayrıntısı.</summary>
public class MediaInfoTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "fd_mi_" + Guid.NewGuid().ToString("N"));

    public MediaInfoTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        Directory.CreateDirectory(_dir);
    }

    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    string Put(string name, byte[] b)
    {
        var p = Path.Combine(_dir, name);
        File.WriteAllBytes(p, b);
        return p;
    }

    static readonly DateTime Taken = new(2026, 8, 14, 17, 32, 8);

    [Fact]
    public void Read_ExposureFields()
    {
        var p = Put("a.jpg", TestMedia.Jpeg("FUJIFILM", Taken, model: "X-T5", lens: "XF33mmF1.4 R LM WR",
            fNumber: (2, 1), exposure: (1, 250), iso: 160, focal: (33, 1)));
        var d = MediaInfo.Read(p);
        Assert.Equal("XF33mmF1.4 R LM WR", d.Lens);
        Assert.Equal(2.0, d.FNumber!.Value, 3);
        Assert.Equal(0.004, d.ExposureSeconds!.Value, 6);
        Assert.Equal(160, d.Iso);
        Assert.Equal(33.0, d.FocalLength!.Value, 3);
    }

    [Fact]
    public void Read_Gps_NorthEast()
    {
        var p = Put("a.jpg", TestMedia.Jpeg("Canon", Taken, gps: (41.0082, 28.9784)));
        var d = MediaInfo.Read(p);
        Assert.Equal(41.0082, d.Latitude!.Value, 4);
        Assert.Equal(28.9784, d.Longitude!.Value, 4);
    }

    [Fact]
    public void Read_Gps_SouthWestNegative()
    {
        var p = Put("a.jpg", TestMedia.Jpeg("Canon", Taken, gps: (-33.8688, -151.2093)));
        var d = MediaInfo.Read(p);
        Assert.Equal(-33.8688, d.Latitude!.Value, 4);
        Assert.Equal(-151.2093, d.Longitude!.Value, 4);
    }

    [Fact]
    public void Read_Missing_AllNull()
    {
        var d = MediaInfo.Read(Put("a.jpg", TestMedia.Jpeg("Canon", Taken)));
        Assert.Null(d.Lens);
        Assert.Null(d.FNumber);
        Assert.Null(d.ExposureSeconds);
        Assert.Null(d.Latitude);
        Assert.Null(d.Duration);
    }

    [Fact]
    public void Read_Video_Duration()
    {
        var d = MediaInfo.Read(Put("a.mp4", TestMedia.Mp4(new DateTime(2026, 8, 15, 7, 10, 0, DateTimeKind.Utc), durationMs: 42000)));
        Assert.Equal(TimeSpan.FromSeconds(42), d.Duration);
    }

    [Fact]
    public void Read_Garbage_Empty()
    {
        var p = Put("a.jpg", Enumerable.Range(0, 500).Select(i => (byte)(i * 7)).ToArray());
        Assert.Equal(MediaDetails.Empty, MediaInfo.Read(p));
    }

    [Fact]
    public void Read_MissingFile_Empty() =>
        Assert.Equal(MediaDetails.Empty, MediaInfo.Read(Path.Combine(_dir, "yok.jpg")));
}
