using System.Globalization;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Bilgi paneli satırları ve Haritada aç bağlantısı.</summary>
public class InfoLinesTests
{
    public InfoLinesTests() => CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

    static MediaFile File(string make = "FUJIFILM", string model = "X-T5", int orientation = 1,
        DateSource src = DateSource.Exif, FileKind kind = FileKind.Photo) => new()
    {
        Path = TestPaths.W(@"D:\Arşiv\2026-08\2026-08-Foto\DSCF4471.JPG"),
        Size = (long)(14.2 * 1048576),
        Kind = kind,
        Taken = new DateTime(2026, 8, 14, 17, 32, 8),
        DateSource = src,
        Make = make,
        Model = model,
        Width = 7728,
        Height = 5152,
        Orientation = orientation,
    };

    static readonly MediaDetails Full = MediaDetails.Empty with
    {
        Lens = "XF33mmF1.4 R LM WR", FNumber = 2, ExposureSeconds = 0.004, Iso = 160, FocalLength = 33,
    };

    static string? Row(IReadOnlyList<InfoLine> l, string label) => l.FirstOrDefault(x => x.Label == label)?.Text;

    [Fact]
    public void Build_Photo_AllRows()
    {
        var l = InfoLines.Build(File(), Full);
        Assert.Equal(new[]
        {
            new InfoLine("Çekim", "14 Ağustos 2026 Cuma, 17:32:08"),
            new InfoLine("Makine", "FUJIFILM X-T5"),
            new InfoLine("Objektif", "XF33mmF1.4 R LM WR"),
            new InfoLine("Ayarlar", "f/2 · 1/250 sn · ISO 160 · 33 mm"),
            new InfoLine("Dosya", "7728 × 5152 · 14,2 MB"),
        }, l);
    }

    [Fact]
    public void Build_ModelStartsWithMake_NoRepeat() =>
        Assert.Equal("Canon EOS 250D", Row(InfoLines.Build(File("Canon", "Canon EOS 250D"), Full), "Makine"));

    [Fact]
    public void Build_FractionalFNumber() =>
        Assert.StartsWith("f/1,4 · ", Row(InfoLines.Build(File(), Full with { FNumber = 1.4 }), "Ayarlar"));

    [Theory]
    [InlineData(2.5, "2,5 sn")]
    [InlineData(1.0, "1 sn")]
    [InlineData(0.5, "1/2 sn")]
    [InlineData(1.0 / 60, "1/60 sn")]
    public void Build_Exposure(double seconds, string text) =>
        Assert.Contains(text, Row(InfoLines.Build(File(), Full with { ExposureSeconds = seconds }), "Ayarlar"));

    [Fact]
    public void Build_DateFromFileName_ShowsSource()
    {
        Assert.EndsWith(" (dosya adından)", Row(InfoLines.Build(File(src: DateSource.FileName), Full), "Çekim"));
        Assert.EndsWith(" (dosya zamanından)", Row(InfoLines.Build(File(src: DateSource.FileTime), Full), "Çekim"));
    }

    [Fact]
    public void Build_Rotated_SwapsDimensions() =>
        Assert.StartsWith("5152 × 7728", Row(InfoLines.Build(File(orientation: 6), Full), "Dosya"));

    [Fact]
    public void Build_Missing_RowsHidden()
    {
        var l = InfoLines.Build(File(), MediaDetails.Empty);
        Assert.Null(Row(l, "Objektif"));
        Assert.Null(Row(l, "Ayarlar"));
        Assert.NotNull(Row(l, "Dosya"));
    }

    [Fact]
    public void Build_Video_Duration()
    {
        var f = File(kind: FileKind.Video);
        f.Width = null; f.Height = null;
        var l = InfoLines.Build(f, MediaDetails.Empty with { Duration = TimeSpan.FromSeconds(42), Width = 1920, Height = 1080 });
        Assert.Equal("0:42", Row(l, "Süre"));
        Assert.StartsWith("1920 × 1080", Row(l, "Dosya"));
    }

    [Fact]
    public void Build_LongVideo_Hours() =>
        Assert.Equal("1:02:03", Row(InfoLines.Build(File(kind: FileKind.Video), MediaDetails.Empty with { Duration = new TimeSpan(1, 2, 3) }), "Süre"));

    [Fact]
    public void MapLink_Format()
    {
        var d = MediaDetails.Empty with { Latitude = 41.0082, Longitude = 28.9784 };
        Assert.Equal("41.00820, 28.97840", MapLink.Coordinates(d));
        Assert.Equal("https://www.openstreetmap.org/?mlat=41.00820&mlon=28.97840#map=16/41.00820/28.97840", MapLink.For(d));
    }

    [Fact]
    public void MapLink_Negative_InvariantDots()
    {
        var d = MediaDetails.Empty with { Latitude = -33.8688, Longitude = -151.2093 };
        Assert.Equal("-33.86880, -151.20930", MapLink.Coordinates(d));
        Assert.Equal("https://www.openstreetmap.org/?mlat=-33.86880&mlon=-151.20930#map=16/-33.86880/-151.20930", MapLink.For(d));
    }

    [Fact]
    public void MapLink_NoGps_Null()
    {
        Assert.Null(MapLink.Coordinates(MediaDetails.Empty));
        Assert.Null(MapLink.For(MediaDetails.Empty));
    }
}
