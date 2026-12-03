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

    /// <summary>Aynı anda en fazla bu kadar Magick çözmesi (tam çözünürlükte açar: 96 MP TIFF ~300 MB).</summary>
    public const int MagickConcurrency = 2;
    static readonly SemaphoreSlim MagickGate = new(MagickConcurrency, MagickConcurrency);
    static int _magickNow, _magickPeak;
    internal static int MagickPeak => _magickPeak;
    internal static void ResetMagickPeak() => _magickPeak = 0;

    /// <summary>
    /// En fazla <paramref name="maxWidth"/> genişlikte çözer (yönden önceki genişlik, WPF'in DecodePixelWidth'i gibi),
    /// sonra EXIF yönünü uygular. HEIC / HEIF'te yön uygulanmaz: libheif kaptaki dönüşümü (irot) zaten uygular, EXIF
    /// yönü yalnız bilgi amaçlıdır (iPhone dikey çekimi iki kez dönmesin). <paramref name="maxWidth"/> ≤ 0 ya da
    /// <see cref="int.MaxValue"/>: tam çözünürlük. Görüntü büyütülmez. Uzantı içerikle uyuşmazsa (ör. JPEG içerikli
    /// <c>.heic</c>) öbür çözücü denenir. Çözülemezse null ve <paramref name="error"/>.
    /// </summary>
    public static DecodedImage? Decode(string path, int orientation, int maxWidth, out string? error)
    {
        error = null;
        try
        {
            if (!File.Exists(path)) { error = "Dosya yok"; return null; }
            bool skiaFirst = UsesSkia(Path.GetExtension(path));
            var (img, selfOriented) = skiaFirst ? TrySkia(path, maxWidth, ref error) : TryMagick(path, maxWidth, ref error);
            if (img is null)
                (img, selfOriented) = skiaFirst ? TryMagick(path, maxWidth, ref error) : TrySkia(path, maxWidth, ref error);
            if (img is null) { error ??= "Çözülemedi"; return null; }
            error = null;
            return selfOriented ? img : img.Oriented(orientation);
        }
        catch (Exception ex) { error = ex.Message; return null; }
    }

    static (DecodedImage?, bool) TrySkia(string path, int maxWidth, ref string? error)
    {
        try { return (DecodeSkia(path, maxWidth), false); }
        catch (Exception ex) { error ??= ex.Message; return (null, false); }
    }

    static (DecodedImage?, bool) TryMagick(string path, int maxWidth, ref string? error)
    {
        try { return DecodeMagick(path, maxWidth); }
        catch (Exception ex) { error ??= ex.Message; return (null, false); }
    }

    /// <summary>Piksel boyutu (yönsüz); RAW'da algılayıcı boyutu. Okunamazsa null.</summary>
    public static (int Width, int Height)? ReadSize(string path)
    {
        try
        {
            if (UsesSkia(Path.GetExtension(path)))
            {
                using var codec = OpenCodec(path);
                return codec is null ? null : (codec.Info.Width, codec.Info.Height);
            }
            using var img = new MagickImage();
            img.Ping(path, Settings(rawPreview: false));
            return ((int)img.Width, (int)img.Height);
        }
        catch (Exception) { return null; }
    }

    static FileStream Open(string path) => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

    /// <summary>
    /// Çözücü dosyanın bellekteki kopyasından açılır, .NET akışından değil: Windows'ta SkiaSharp akıştan okurken resim
    /// verisi olmayan bir JPEG'de (yalnız EXIF) süreci çökertiyordu (0xC0000005, sk_codec_new_from_stream).
    /// </summary>
    static SKCodec? OpenCodec(string path)
    {
        using var fs = Open(path);
        using var data = SKData.Create(fs);
        return data is null ? null : SKCodec.Create(data);
    }

    static int TargetWidth(int width, int maxWidth) =>
        maxWidth <= 0 || maxWidth >= width ? width : maxWidth;

    static DecodedImage? DecodeSkia(string path, int maxWidth)
    {
        using var codec = OpenCodec(path);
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

    /// <summary>
    /// Magick dosyayı yolundan okur: biçimi içerikten (imza) ve uzantıdan kendisi bulur. Akıştan okumak HEIC ve RAW
    /// için her seferinde geçici klasöre tam bir kopya yazdırıyordu.
    /// </summary>
    static MagickReadSettings Settings(bool rawPreview)
    {
        var s = new MagickReadSettings();
        if (rawPreview) s.SetDefine("dng:read-thumbnail", "true");
        return s;
    }

    /// <returns>Görüntü ve kendi yönünü taşıyıp taşımadığı (HEIC / HEIF: libheif irot'u uyguladı).</returns>
    static (DecodedImage?, bool SelfOriented) DecodeMagick(string path, int maxWidth)
    {
        MagickGate.Wait();
        var now = Interlocked.Increment(ref _magickNow);
        InterlockedMax(ref _magickPeak, now);
        try { return DecodeMagickCore(path, maxWidth); }
        finally { Interlocked.Decrement(ref _magickNow); MagickGate.Release(); }
    }

    static void InterlockedMax(ref int target, int value)
    {
        int cur;
        while ((cur = Volatile.Read(ref target)) < value && Interlocked.CompareExchange(ref target, value, cur) != cur) { }
    }

    static (DecodedImage?, bool SelfOriented) DecodeMagickCore(string path, int maxWidth)
    {
        using var img = new MagickImage();
        bool raw = IsRaw(path);
        img.Read(path, Settings(rawPreview: raw));
        if (raw && img.Width < RawMinPreviewWidth) img.Read(path, Settings(rawPreview: false));
        bool selfOriented = img.Format is MagickFormat.Heic or MagickFormat.Heif or MagickFormat.Avif;

        if (img.ColorSpace == ColorSpace.CMYK) img.ColorSpace = ColorSpace.sRGB;
        int tw = TargetWidth((int)img.Width, maxWidth);
        if (tw < img.Width)
        {
            img.FilterType = FilterType.Triangle;
            img.Resize((uint)tw, 0);
        }
        return (new DecodedImage((int)img.Width, (int)img.Height, img.ToByteArray(MagickFormat.Bgra)), selfOriented);
    }
}
