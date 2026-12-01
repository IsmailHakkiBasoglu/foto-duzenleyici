namespace FotoDuzenleyici.Core;

/// <summary>
/// Çözülmüş görüntü: BGRA8888, ön çarpımsız, satır adımı <c>Width * 4</c>. Arayüzden bağımsızdır; WPF ve Avalonia kendi
/// görüntü tipine çevirir. Oluşturulduktan sonra değiştirilmez (iş parçacıkları arasında paylaşılabilir).
/// </summary>
public sealed record DecodedImage(int Width, int Height, byte[] Bgra)
{
    /// <summary>Gri tonlar (satır adımı <see cref="Width"/>): <c>(299R + 587G + 114B + 500) / 1000</c>.</summary>
    public byte[] ToGray()
    {
        var g = new byte[Width * Height];
        for (int i = 0, j = 0; i < g.Length; i++, j += 4)
            g[i] = (byte)((299 * Bgra[j + 2] + 587 * Bgra[j + 1] + 114 * Bgra[j] + 500) / 1000);
        return g;
    }

    /// <summary>EXIF yönü (1–8) uygulanmış kopya: fotoğrafın ekranda görünmesi gereken hâli. 1 ve geçersiz değer aynı nesne.</summary>
    public DecodedImage Oriented(int orientation)
    {
        if (orientation is < 2 or > 8) return this;
        bool swap = orientation >= 5;
        int w = Width, h = Height, nw = swap ? h : w, nh = swap ? w : h;
        var dst = new byte[Bgra.Length];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var (dx, dy) = orientation switch
            {
                2 => (w - 1 - x, y),
                3 => (w - 1 - x, h - 1 - y),
                4 => (x, h - 1 - y),
                5 => (y, x),
                6 => (h - 1 - y, x),
                7 => (h - 1 - y, w - 1 - x),
                _ => (y, w - 1 - x), // 8
            };
            Buffer.BlockCopy(Bgra, (y * w + x) * 4, dst, (dy * nw + dx) * 4, 4);
        }
        return new DecodedImage(nw, nh, dst);
    }
}
