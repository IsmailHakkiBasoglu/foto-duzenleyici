using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Windows'un kendi küçük resmi (videolar için): hata durumunda null, asla istisna yok.</summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public class ShellThumbnailTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "fd_sth_" + Guid.NewGuid().ToString("N"));

    public ShellThumbnailTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    [WindowsFact]
    public void Get_MissingFile_Null()
    {
        Assert.Null(ShellThumbnail.Get(Path.Combine(_dir, "yok.mp4"), 256));
    }

    [WindowsFact]
    public void Get_Jpeg_ReturnsPixels()
    {
        var p = Path.Combine(_dir, "a.jpg");
        File.WriteAllBytes(p, TestImages.PatternJpeg(64, 48, seed: 1));

        var b = ShellThumbnail.Get(p, 256);

        Assert.NotNull(b);
        Assert.True(b!.Width > 0 && b.Height > 0);
        Assert.Equal(b.Width * b.Height * 4, b.Bgra.Length);
    }

    [WindowsFact]
    public void DefaultDecode_Video_UsesShell_NoThrowWhenNoCodec()
    {
        var p = Path.Combine(_dir, "bozuk.mp4");
        File.WriteAllBytes(p, new byte[] { 1, 2, 3, 4 });

        var ex = Record.Exception(() => ThumbnailLoader.DefaultDecoder(ShellThumbnail.Get)(new MediaFile { Path = p, Kind = FileKind.Video }));

        Assert.Null(ex);
    }

    [WindowsFact]
    public void DefaultDecode_VideoWithJpegContent_GetsShellImage()
    {
        // Kabuk küçük resmi içerik türüne değil dosyaya bakar: .mp4 uzantılı geçerli bir video yoksa bile çağrı yapılır.
        // Burada JPG'yi video olarak işaretleyip kabuk yolunun seçildiğini (çözücünün değil) kanıtlıyoruz: .jpg dosyası.
        var p = Path.Combine(_dir, "kare.jpg");
        File.WriteAllBytes(p, TestImages.PatternJpeg(64, 48, seed: 2));

        var img = ThumbnailLoader.DefaultDecoder(ShellThumbnail.Get)(new MediaFile { Path = p, Kind = FileKind.Video });

        Assert.NotNull(img);
    }
}
