using SkiaSharp;

namespace FotoDuzenleyici.Tests;

/// <summary>
/// Benzerlik testleri için gerçek piksel verisi olan görüntüler (SkiaSharp ile; Windows ve Mac'te aynı bayt).
/// Desen kesirli koordinatlarla tanımlıdır; aynı seed farklı çözünürlükte aynı görüntüyü verir (küçültülmüş kopya gibi).
/// </summary>
static class TestImages
{
    /// <param name="rotate90">Pikselleri saat yönünde 90° döndürür (fiziksel döndürme).</param>
    /// <param name="orientation">EXIF yön etiketi (1–8); null ise yazılmaz.</param>
    public static byte[] PatternJpeg(int width, int height, int seed, int quality = 90,
        ushort? orientation = null, bool rotate90 = false)
    {
        var px = Pattern(width, height, seed);
        int w = width, h = height;
        if (rotate90) (px, w, h) = (RotateCw(px, width, height), height, width);
        var jpeg = EncodeJpeg(px, w, h, quality);
        return orientation is { } o ? WithOrientation(jpeg, o) : jpeg;
    }

    public static byte[] SolidJpeg(byte r, byte g, byte b)
    {
        var px = new byte[64 * 64 * 3];
        for (int i = 0; i < px.Length; i += 3) { px[i] = b; px[i + 1] = g; px[i + 2] = r; }
        return EncodeJpeg(px, 64, 64);
    }

    /// <summary>Soldan sağa yumuşak gri gradyan (gökyüzü gibi), 600×400.</summary>
    public static byte[] GradientJpeg(byte from, byte to)
    {
        const int w = 600, h = 400;
        var px = new byte[w * h * 3];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            byte v = (byte)(from + (to - from) * x / (w - 1));
            int i = (y * w + x) * 3;
            px[i] = px[i + 1] = px[i + 2] = v;
        }
        return EncodeJpeg(px, w, h);
    }

    /// <summary>8×8 dama deseni PNG; istenirse yarısı saydam.</summary>
    public static byte[] TinyPng(bool transparent)
    {
        using var bmp = new SKBitmap(new SKImageInfo(8, 8, SKColorType.Bgra8888, SKAlphaType.Unpremul));
        for (int y = 0; y < 8; y++)
        for (int x = 0; x < 8; x++)
        {
            byte v = (byte)((x + y) % 2 == 0 ? 240 : 20);
            bmp.SetPixel(x, y, new SKColor(v, v, v, (byte)(transparent && x < 4 ? 0 : 255)));
        }
        using var data = bmp.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>Desenin <paramref name="radius"/> yarıçaplı kutu bulanıklığıyla (iki geçiş) yumuşatılmışı.</summary>
    public static byte[] BlurredPatternJpeg(int w, int h, int seed, int radius) =>
        EncodeJpeg(Blur(Pattern(w, h, seed), w, h, radius, 0, w), w, h);

    /// <summary>Sol yarısı keskin, sağ yarısı bulanık desen: arkası flu portre gibi.</summary>
    public static byte[] HalfBlurredPatternJpeg(int w, int h, int seed, int radius) =>
        EncodeJpeg(Blur(Pattern(w, h, seed), w, h, radius, w / 2, w), w, h);

    /// <summary>Desenin parlaklığı <paramref name="scale"/> ile çarpılmış (gece çekimi gibi karanlık).</summary>
    public static byte[] DarkPatternJpeg(int w, int h, int seed, double scale)
    {
        var px = Pattern(w, h, seed);
        for (int i = 0; i < px.Length; i++) px[i] = (byte)(px[i] * scale);
        return EncodeJpeg(px, w, h);
    }

    /// <summary>Desen, BGR24 (gerçek fotoğraf yerine geçen ham pikseller).</summary>
    public static SKBitmap PatternBitmap(int w, int h, int seed) => ToBitmap(Pattern(w, h, seed), w, h);

    static SKBitmap ToBitmap(byte[] bgr, int w, int h)
    {
        var bmp = new SKBitmap(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Opaque));
        var dst = new byte[w * h * 4];
        for (int i = 0, j = 0; i < bgr.Length; i += 3, j += 4)
        { dst[j] = bgr[i]; dst[j + 1] = bgr[i + 1]; dst[j + 2] = bgr[i + 2]; dst[j + 3] = 255; }
        System.Runtime.InteropServices.Marshal.Copy(dst, 0, bmp.GetPixels(), dst.Length);
        return bmp;
    }

    static byte[] EncodeJpeg(byte[] bgr, int w, int h, int quality = 90)
    {
        using var bmp = ToBitmap(bgr, w, h);
        using var data = bmp.Encode(SKEncodedImageFormat.Jpeg, quality);
        return data.ToArray();
    }

    /// <summary>
    /// JPEG'e yalnız EXIF yön etiketi (274) taşıyan en küçük APP1 bölümünü ekler (SOI'den hemen sonra).
    /// TIFF başlığı büyük-endian ("MM"), tek IFD girdisi.
    /// </summary>
    public static byte[] WithOrientation(byte[] jpeg, ushort orientation)
    {
        byte[] tiff =
        {
            (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8,   // başlık, IFD0 8'de
            0, 1,                                      // 1 girdi
            0x01, 0x12, 0, 3, 0, 0, 0, 1,              // etiket 274, SHORT, 1 adet
            (byte)(orientation >> 8), (byte)orientation, 0, 0,
            0, 0, 0, 0,                                // sonraki IFD yok
        };
        var exif = new byte[] { (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0 }.Concat(tiff).ToArray();
        int len = exif.Length + 2;
        var app1 = new byte[] { 0xFF, 0xE1, (byte)(len >> 8), (byte)len }.Concat(exif).ToArray();
        return jpeg.Take(2).Concat(app1).Concat(jpeg.Skip(2)).ToArray();
    }

    /// <summary>[x0, x1) sütunlarında yatay + dikey kutu bulanıklığı, iki kez.</summary>
    static byte[] Blur(byte[] px, int w, int h, int r, int x0, int x1)
    {
        for (int pass = 0; pass < 2; pass++)
        {
            var src = (byte[])px.Clone();
            for (int y = 0; y < h; y++)
            for (int x = x0; x < x1; x++)
            for (int c = 0; c < 3; c++)
            {
                int sum = 0, n = 0;
                for (int k = -r; k <= r; k++)
                {
                    int xx = Math.Clamp(x + k, 0, w - 1);
                    sum += src[(y * w + xx) * 3 + c]; n++;
                }
                px[(y * w + x) * 3 + c] = (byte)(sum / n);
            }
            src = (byte[])px.Clone();
            for (int y = 0; y < h; y++)
            for (int x = x0; x < x1; x++)
            for (int c = 0; c < 3; c++)
            {
                int sum = 0, n = 0;
                for (int k = -r; k <= r; k++)
                {
                    int yy = Math.Clamp(y + k, 0, h - 1);
                    sum += src[(yy * w + x) * 3 + c]; n++;
                }
                px[(y * w + x) * 3 + c] = (byte)(sum / n);
            }
        }
        return px;
    }

    static byte[] Pattern(int w, int h, int seed)
    {
        var rnd = new Random(seed);
        var rects = Enumerable.Range(0, 8).Select(_ => (
            x0: rnd.NextDouble() * 0.8, y0: rnd.NextDouble() * 0.8, sw: 0.1 + rnd.NextDouble() * 0.3,
            sh: 0.1 + rnd.NextDouble() * 0.3, c: (b: (byte)rnd.Next(256), g: (byte)rnd.Next(256), r: (byte)rnd.Next(256))))
            .ToList();
        var gx = rnd.NextDouble() < 0.5;
        var px = new byte[w * h * 3];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            double fx = (x + 0.5) / w, fy = (y + 0.5) / h;
            byte v = (byte)(255 * (gx ? fx : fy));
            (byte b, byte g, byte r) c = (v, v, v);
            foreach (var q in rects)
                if (fx >= q.x0 && fx < q.x0 + q.sw && fy >= q.y0 && fy < q.y0 + q.sh) c = q.c;
            int i = (y * w + x) * 3;
            px[i] = c.b; px[i + 1] = c.g; px[i + 2] = c.r;
        }
        return px;
    }

    static byte[] RotateCw(byte[] px, int w, int h)
    {
        var dst = new byte[px.Length];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int nx = h - 1 - y, ny = x; // yeni genişlik h
            Array.Copy(px, (y * w + x) * 3, dst, (ny * h + nx) * 3, 3);
        }
        return dst;
    }
}
