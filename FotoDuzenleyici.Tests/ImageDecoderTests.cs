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

    /// <summary>
    /// Resim verisi olmayan JPEG (yalnız EXIF): çökmeden null döner, aynı anda birkaç iş parçacığında da
    /// (küçük resim yükleyicisi ve görüntüleyici birlikte). Windows'ta SkiaSharp 4.158 bu dosyada süreci çökertiyordu (0xC0000005); 3.119 çökmez.
    /// </summary>
    [Fact]
    public void Decode_ExifOnlyJpeg_ParallelReturnsNull()
    {
        var p = Put("bos.jpg", TestMedia.Jpeg("FUJIFILM", new DateTime(2026, 8, 14, 10, 0, 0), model: "X-T5", orientation: 1));
        Parallel.For(0, 200, new ParallelOptions { MaxDegreeOfParallelism = 8 }, _ =>
        {
            Assert.Null(ImageDecoder.Decode(p, 1, 256, out var error));
            Assert.False(string.IsNullOrEmpty(error));
            Assert.Null(ImageDecoder.ReadSize(p));
        });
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

    // --- Gözden geçirme düzeltmeleri ---

    static string DikeyHeic => Path.Combine(AppContext.BaseDirectory, "Data", "dikey-irot.heic");

    [Fact]
    public void Heic_IphonePortrait_RotatedOnce()
    {
        // iPhone dikey çekimi: algılayıcı yönünde 400×300, HEIF irot + EXIF yönü 6. libheif irot'u uygular; yön bir daha uygulanmamalı.
        var o = Scanner.ReadFile(DikeyHeic).Orientation;
        Assert.Equal(6, o);
        var img = D(DikeyHeic, orientation: o);
        Assert.Equal((300, 400), (img.Width, img.Height));
    }

    [Fact]
    public void JpegContent_NamedHeic_Decodes()
    {
        var img = D(Put("aslinda-jpeg.heic", TestImages.PatternJpeg(320, 240, seed: 3)));
        Assert.Equal((320, 240), (img.Width, img.Height));
    }

    [Fact]
    public void HeicContent_NamedJpg_Decodes()
    {
        var img = D(Put("aslinda-heic.jpg", File.ReadAllBytes(Heic)));
        Assert.Equal((480, 320), (img.Width, img.Height));
    }

    [Fact]
    public void Decode_TurkishPath_Heic_Works()
    {
        var p = Put(Path.Combine("Fotoğraflar", "Şubat", "İzmir.heic"), File.ReadAllBytes(Heic));
        Assert.Equal(480, D(p, maxWidth: 256).Width + 224);
    }
}

/// <summary>Magick çözmeleri: geçici kopya yok, eşzamanlılık sınırlı (öbür testlerle aynı anda koşmaz).</summary>
[Collection("Bellek")]
public class ImageDecoderResourceTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_decres_" + Guid.NewGuid().ToString("N"));
    public ImageDecoderResourceTests() => Directory.CreateDirectory(_tmp);
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    [Fact]
    public void Heic_Decode_WritesNoTempCopy()
    {
        var heic = Path.Combine(AppContext.BaseDirectory, "Data", "kucuk.heic");
        int created = 0;
        using var w = new FileSystemWatcher(Path.GetTempPath()) { IncludeSubdirectories = false, EnableRaisingEvents = true };
        w.Created += (_, e) => { if (Path.GetFileName(e.FullPath).StartsWith("magick", StringComparison.OrdinalIgnoreCase)) Interlocked.Increment(ref created); };
        for (int i = 0; i < 3; i++) Assert.NotNull(ImageDecoder.Decode(heic, 1, 256, out _));
        Thread.Sleep(500); // izleyici olayları geç gelebilir
        Assert.Equal(0, created);
    }

    [Fact]
    public void MagickDecodes_AreLimited()
    {
        var p = Path.Combine(_tmp, "buyuk.tif");
        using (var img = new MagickImage(MagickColors.SteelBlue, 3000, 2000)) { img.Format = MagickFormat.Tiff; img.Write(p); }
        ImageDecoder.ResetMagickPeak();
        Parallel.For(0, 8, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i => ImageDecoder.Decode(p, 1, 256, out _));
        Assert.InRange(ImageDecoder.MagickPeak, 1, ImageDecoder.MagickConcurrency);
    }
}
