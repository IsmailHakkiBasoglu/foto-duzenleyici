using FotoDuzenleyici.Core;
using ImageMagick;

namespace FotoDuzenleyici.Tests;

/// <summary>Windows ve Mac'te aynı çözücü: JPEG/PNG SkiaSharp, HEIC/TIFF/RAW Magick.NET.</summary>
public class ImageDecoderTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_dec_" + Guid.NewGuid().ToString("N"));
    public ImageDecoderTests() => Directory.CreateDirectory(_tmp);
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    static string Heic => Path.Combine(AppContext.BaseDirectory, "Data", "kucuk.heic");

    string Put(string name, byte[] bytes)
    {
        var p = Path.Combine(_tmp, name);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllBytes(p, bytes);
        return p;
    }

    string Tiff(string name, int w, int h)
    {
        var p = Path.Combine(_tmp, name);
        using var img = new MagickImage(MagickColors.SteelBlue, (uint)w, (uint)h);
        img.Format = MagickFormat.Tiff;
        img.Write(p);
        return p;
    }

    DecodedImage D(string path, int orientation = 1, int maxWidth = 0)
    {
        var img = ImageDecoder.Decode(path, orientation, maxWidth, out var error);
        Assert.True(img is not null, error);
        return img!;
    }

    [Fact]
    public void Decode_Jpeg_MaxWidth256_Is256Wide()
    {
        var img = D(Put("a.jpg", TestImages.PatternJpeg(1600, 1200, seed: 1)), maxWidth: 256);
        Assert.Equal((256, 192), (img.Width, img.Height));
        Assert.Equal(256 * 192 * 4, img.Bgra.Length);
    }

    [Fact]
    public void Decode_Orientation6_SwapsSides()
    {
        var img = D(Put("a.jpg", TestImages.PatternJpeg(400, 300, seed: 1)), orientation: 6);
        Assert.Equal((300, 400), (img.Width, img.Height));
    }

    [Fact]
    public void Decode_NeverUpscales()
    {
        var img = D(Put("a.jpg", TestImages.PatternJpeg(200, 100, seed: 1)), maxWidth: 1024);
        Assert.Equal((200, 100), (img.Width, img.Height));
    }

    [Fact]
    public void Decode_Heic_Works() => Assert.Equal((480, 320), (D(Heic).Width, D(Heic).Height));

    [Fact]
    public void Decode_Tiff_Works()
    {
        var img = D(Tiff("a.tif", 640, 480));
        Assert.Equal((640, 480), (img.Width, img.Height));
    }

    [Fact]
    public void Decode_WideTiff_RespectsMaxWidth()
    {
        var img = D(Tiff("panorama.tiff", 12000, 2000), maxWidth: 256);
        Assert.Equal(256, img.Width);
        Assert.InRange(img.Height, 42, 43);
    }

    [Fact]
    public void Decode_TruncatedHeic_ReturnsNullWithError()
    {
        var bytes = File.ReadAllBytes(Heic);
        var p = Put("yarim.heic", bytes.Take(bytes.Length * 4 / 10).ToArray());
        Assert.Null(ImageDecoder.Decode(p, 1, 256, out var error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void Decode_TruncatedTiff_ReturnsNullWithError()
    {
        var bytes = File.ReadAllBytes(Tiff("tam.tif", 640, 480));
        var p = Put("yarim.tif", bytes.Take(bytes.Length * 4 / 10).ToArray());
        Assert.Null(ImageDecoder.Decode(p, 1, 256, out var error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void Decode_TurkishPath_Works()
    {
        var p = Put(Path.Combine("Fotoğraflar", "Şubat", "İzmir.jpg"), TestImages.PatternJpeg(300, 200, seed: 2));
        Assert.Equal(300, D(p).Width);
    }

    [Fact]
    public void Decode_MissingFile_ReturnsNullWithError()
    {
        Assert.Null(ImageDecoder.Decode(Path.Combine(_tmp, "yok.jpg"), 1, 256, out var error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void UsesSkia_IsCaseInsensitive()
    {
        Assert.True(ImageDecoder.UsesSkia(".JPG"));
        Assert.False(ImageDecoder.UsesSkia(".HEIC"));
        Assert.False(ImageDecoder.UsesSkia(".Cr3"));
    }

    [Fact]
    public void ReadSize_Jpeg() =>
        Assert.Equal((1600, 1200), ImageDecoder.ReadSize(Put("a.jpg", TestImages.PatternJpeg(1600, 1200, seed: 1))));

    [Fact]
    public void ReadSize_Heic() => Assert.Equal((480, 320), ImageDecoder.ReadSize(Heic));

    [Fact]
    public void ToGray_KnownPixel()
    {
        var img = new DecodedImage(1, 1, new byte[] { 10, 200, 50, 255 });
        Assert.Equal((byte)((299 * 50 + 587 * 200 + 114 * 10 + 500) / 1000), img.ToGray()[0]);
    }

    [Fact]
    public void Oriented_1_ReturnsSameInstance()
    {
        var img = new DecodedImage(1, 1, new byte[4]);
        Assert.Same(img, img.Oriented(1));
        Assert.Same(img, img.Oriented(0));
    }

    [Theory]
    [InlineData("a.DCR")]
    [InlineData("a.kdc")]
    [InlineData("a.K25")]
    [InlineData("a.nrw")]
    public void Classify_KodakAndNikonRaw_IsRaw(string name) => Assert.Equal(FileKind.Raw, FileClassifier.Classify(name));

    [Fact]
    public void HashCache_DefaultPath_IsVersion2() => Assert.EndsWith("benzerlik-onbellek-2.json", HashCache.DefaultPath);

    [Fact]
    public void QualityCache_DefaultPath_IsVersion2() => Assert.EndsWith("kalite-onbellek-2.json", QualityCache.DefaultPath);
}
