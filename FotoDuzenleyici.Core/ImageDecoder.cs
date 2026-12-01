using ImageMagick;
using SkiaSharp;

namespace FotoDuzenleyici.Core;

/// <summary>
/// Fotoğraf çözme, Windows ve Mac'te aynı kütüphanelerle (aynı dosya iki makinede aynı pikselleri, dolayısıyla aynı
/// hash'i ve kalite puanını verir). JPEG / PNG / WebP / GIF / BMP SkiaSharp ile (hızlı); HEIC / HEIF, TIFF ve RAW
/// Magick.NET ile (libheif, libtiff, LibRaw). RAW'da dosyanın içindeki önizleme kullanılır; yoksa ya da çok darsa
/// RAW tam çözülür. Renk profili uygulanmaz. Dosyaya yazmaz, hiçbir durumda istisna atmaz.
/// </summary>
public static class ImageDecoder
{
    /// <summary>RAW'ın gömülü önizlemesi bundan darsa (eski makinelerde 160 piksellik küçük resim) RAW tam çözülür.</summary>
    public const int RawMinPreviewWidth = 1024;

    static readonly HashSet<string> SkiaExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp" };

    internal static bool UsesSkia(string extension) => SkiaExtensions.Contains(extension);

    /// <summary>
    /// En fazla <paramref name="maxWidth"/> genişlikte çözer (yönden önceki genişlik, WPF'in DecodePixelWidth'i gibi),
    /// sonra EXIF yönünü uygular. <paramref name="maxWidth"/> ≤ 0 ya da <see cref="int.MaxValue"/>: tam çözünürlük.
    /// Görüntü büyütülmez. Çözülemezse null ve <paramref name="error"/>.
    /// </summary>
    public static DecodedImage? Decode(string path, int orientation, int maxWidth, out string? error)
    {
        error = null;
        try
        {
            if (!File.Exists(path)) { error = "Dosya yok"; return null; }
            var img = UsesSkia(Path.GetExtension(path)) ? DecodeSkia(path, maxWidth) : DecodeMagick(path, maxWidth);
            if (img is null) { error = "Çözülemedi"; return null; }
            return img.Oriented(orientation);
        }
        catch (Exception ex) { error = ex.Message; return null; }
    }

    /// <summary>Piksel boyutu (yönsüz); RAW'da algılayıcı boyutu. Okunamazsa null.</summary>
    public static (int Width, int Height)? ReadSize(string path)
    {
        try
        {
            if (UsesSkia(Path.GetExtension(path)))
            {
                using var fs = Open(path);
                using var codec = SKCodec.Create(fs);
                return codec is null ? null : (codec.Info.Width, codec.Info.Height);
            }
            using var img = new MagickImage();
            using (var fs = Open(path)) img.Ping(fs, Settings(path, rawPreview: false));
            return ((int)img.Width, (int)img.Height);
        }
        catch (Exception) { return null; }
    }

    static FileStream Open(string path) => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

    static int TargetWidth(int width, int maxWidth) =>
        maxWidth <= 0 || maxWidth >= width ? width : maxWidth;

    static DecodedImage? DecodeSkia(string path, int maxWidth)
    {
        using var fs = Open(path);
        using var codec = SKCodec.Create(fs);
        if (codec is null) return null;
        int w = codec.Info.Width, h = codec.Info.Height, tw = TargetWidth(w, maxWidth);
        int th = Math.Max(1, (int)Math.Round((double)h * tw / w));

        // JPEG çözücüsü 1/2, 1/4, 1/8 ölçeğinde doğrudan çözebilir; hedefin altına inmeyen en küçük ölçek seçilir.
        var size = codec.GetScaledDimensions((float)tw / w);
        if (size.Width < tw || size.Height < th) size = new SKSizeI(w, h);
        using var decoded = new SKBitmap(new SKImageInfo(size.Width, size.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul));
        var result = codec.GetPixels(decoded.Info, decoded.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput)) return null;

        if (size.Width == tw && size.Height == th) return FromBitmap(decoded);
        using var resized = decoded.Resize(new SKImageInfo(tw, th, SKColorType.Bgra8888, SKAlphaType.Unpremul),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        return resized is null ? null : FromBitmap(resized);
    }

    static DecodedImage FromBitmap(SKBitmap b)
    {
        var bytes = new byte[b.Width * b.Height * 4];
        if (b.RowBytes == b.Width * 4) System.Runtime.InteropServices.Marshal.Copy(b.GetPixels(), bytes, 0, bytes.Length);
        else
            for (int y = 0; y < b.Height; y++)
                System.Runtime.InteropServices.Marshal.Copy(b.GetPixels() + y * b.RowBytes, bytes, y * b.Width * 4, b.Width * 4);
        return new DecodedImage(b.Width, b.Height, bytes);
    }

    static bool IsRaw(string path) => FileClassifier.Classify(path) == FileKind.Raw;

    /// <summary>Akıştan okurken biçim uzantıdan söylenir (RAW biçimleri imzadan her zaman tanınmaz).</summary>
    static MagickReadSettings Settings(string path, bool rawPreview)
    {
        var s = new MagickReadSettings();
        if (Enum.TryParse<MagickFormat>(Path.GetExtension(path).TrimStart('.'), ignoreCase: true, out var f)) s.Format = f;
        if (rawPreview) s.SetDefine("dng:read-thumbnail", "true");
        return s;
    }

    static DecodedImage? DecodeMagick(string path, int maxWidth)
    {
        using var img = new MagickImage();
        bool raw = IsRaw(path);
        using (var fs = Open(path)) img.Read(fs, Settings(path, rawPreview: raw));
        if (raw && img.Width < RawMinPreviewWidth)
            using (var fs = Open(path)) img.Read(fs, Settings(path, rawPreview: false));

        if (img.ColorSpace == ColorSpace.CMYK) img.ColorSpace = ColorSpace.sRGB;
        int tw = TargetWidth((int)img.Width, maxWidth);
        if (tw < img.Width)
        {
            img.FilterType = FilterType.Triangle;
            img.Resize((uint)tw, 0);
        }
        return new DecodedImage((int)img.Width, (int)img.Height, img.ToByteArray(MagickFormat.Bgra));
    }
}
