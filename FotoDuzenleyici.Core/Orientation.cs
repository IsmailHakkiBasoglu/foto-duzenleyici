using System.Buffers.Binary;
using System.Text;

namespace FotoDuzenleyici.Core;

/// <summary>Görüntüleyicideki döndürme / aynalama işlemi.</summary>
public enum OrientOp { RotateRight, RotateLeft, MirrorHorizontal }

/// <summary>EXIF yönü (1–8) üzerinde döndürme ve aynalama hesabı.</summary>
public static class Orientation
{
    // Dizin: yön - 1. Değer: işlem uygulandıktan sonra ekranda görünen hâli veren yeni yön.
    static readonly int[] Right = [6, 7, 8, 5, 2, 3, 4, 1];
    static readonly int[] Left = [8, 5, 6, 7, 4, 1, 2, 3];
    static readonly int[] Mirror = [2, 1, 4, 3, 6, 5, 8, 7];

    public static int Compose(int current, OrientOp op)
    {
        if (current is < 1 or > 8) current = 1;
        return op switch
        {
            OrientOp.RotateRight => Right[current - 1],
            OrientOp.RotateLeft => Left[current - 1],
            _ => Mirror[current - 1],
        };
    }

    /// <summary>5–8: genişlik ve yükseklik yer değiştirir.</summary>
    public static bool SwapsAxes(int o) => o is >= 5 and <= 8;
}

/// <param name="Offset">Yön değerinin dosyadaki bayt konumu.</param>
public sealed record OrientationCheck(bool Ok, int Current, long Offset, bool BigEndian, string? Reason);

/// <summary>
/// JPEG'in EXIF yön etiketini yerinde değiştirir: yalnız o etiketin 2 baytı yazılır, dosya uzunluğu, öbür bütün baytlar
/// ve dosya tarihleri aynı kalır. Yazdıktan sonra dosya yeniden okunup doğrulanır; tutmazsa eski hâline döndürülür.
/// </summary>
public static class OrientationWriter
{
    const int HeadBytes = 256 * 1024;

    /// <summary>Test kancası: doğrulamanın yerine geçer (tutmayan doğrulamayı denemek için). İş parçacığına özel:
    /// paralel çalışan testlerin yazmalarını etkilemez.</summary>
    internal static Func<byte[], byte[], long, bool>? VerifyForTest { get => _verifyForTest; set => _verifyForTest = value; }
    [ThreadStatic] static Func<byte[], byte[], long, bool>? _verifyForTest;

    public static OrientationCheck Check(string path)
    {
        var ext = Path.GetExtension(path);
        if (!ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
            return Fail("Yalnız JPEG döndürülebilir");
        byte[] head;
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReadOnly) != 0) return Fail("Dosya salt okunur");
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            head = new byte[(int)Math.Min(HeadBytes, fs.Length)];
            fs.ReadExactly(head);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Fail("Dosya açılamadı: " + ex.Message);
        }
        return Parse(head);
    }

    /// <returns>null: yazıldı; değilse neden yazılmadığı.</returns>
    public static string? Write(string path, int expectedOld, int newValue)
    {
        if (newValue is < 1 or > 8) return "Geçersiz yön";
        var pre = Check(path);
        if (!pre.Ok) return pre.Reason;

        byte[] original;
        OrientationCheck c;
        DateTime created, written;
        try
        {
            created = File.GetCreationTimeUtc(path);
            written = File.GetLastWriteTimeUtc(path);
            using var fs = OpenExclusive(path);
            original = new byte[fs.Length];
            fs.ReadExactly(original);
            c = Parse(original);
            if (!c.Ok) return c.Reason;
            if (c.Current != expectedOld)
                return $"Dosya başka yerde değişmiş (yönü {c.Current}, beklenen {expectedOld}); yeniden aç";
            var value = new byte[2];
            if (c.BigEndian) BinaryPrimitives.WriteUInt16BigEndian(value, (ushort)newValue);
            else BinaryPrimitives.WriteUInt16LittleEndian(value, (ushort)newValue);
            fs.Position = c.Offset;
            fs.Write(value);
            fs.Flush(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "Dosya açılamadı: " + ex.Message;
        }

        try
        {
            File.SetCreationTimeUtc(path, created);
            File.SetLastWriteTimeUtc(path, written);
            var after = File.ReadAllBytes(path);
            if ((VerifyForTest ?? Verified)(original, after, c.Offset)) return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _ = ex; }

        // Geri alma: önce yalnız o 2 bayt yerine konur (dosya hiç kesilmez). Fark daha genişse asıl hâl yanına
        // yazılıp File.Replace ile değiştirilir; yarıda kalırsa asıl dosya yerinde kalır.
        try
        {
            using (var fs = OpenExclusive(path))
            {
                fs.Position = c.Offset;
                fs.Write(original, (int)c.Offset, 2);
                fs.Flush(true);
            }
            File.SetCreationTimeUtc(path, created);
            File.SetLastWriteTimeUtc(path, written);
            if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(original))
            {
                var tmp = $"{path}.{Guid.NewGuid():N}.fd-geri"; // var olan dosyanın üzerine yazılmaz
                using (var fs = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    fs.Write(original);
                    fs.Flush(true);
                }
                File.Replace(tmp, path, null);
                File.SetCreationTimeUtc(path, created);
                File.SetLastWriteTimeUtc(path, written);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "Doğrulama tutmadı ve dosya geri yazılamadı: " + ex.Message;
        }
        return "Doğrulama tutmadı; dosya eski hâline döndürüldü";
    }

    /// <summary>
    /// Dosyayı tek başına açar. Küçük resim / önizleme gibi kısa okumalar dosyayı tutuyorsa (paylaşım ihlali) birkaç kez
    /// kısa aralıkla yeniden dener: art arda döndürmede ikinci basış "dosya kullanımda" demesin.
    /// </summary>
    static FileStream OpenExclusive(string path)
    {
        for (int attempt = 0; ; attempt++)
        {
            try { return new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException ex) when (attempt < 8 && (ex.HResult & 0xFFFF) is 32 or 33)
            {
                Thread.Sleep(60);
            }
        }
    }

    static bool Verified(byte[] before, byte[] after, long offset)
    {
        if (before.Length != after.Length) return false;
        for (long i = 0; i < before.Length; i++)
            if (before[i] != after[i] && i != offset && i != offset + 1) return false;
        return true;
    }

    static OrientationCheck Fail(string reason) => new(false, 0, 0, false, reason);

    static readonly byte[] ExifId = "Exif\0\0"u8.ToArray();
    static readonly byte[] XmpId = Encoding.ASCII.GetBytes("http://ns.adobe.com/xap/1.0/\0");
    static readonly byte[] XmpOrientation = Encoding.ASCII.GetBytes("tiff:Orientation");

    /// <summary>JPEG segmentlerini SOS'a kadar gezer; Exif APP1'de IFD0 yön girdisini, XMP'de tiff:Orientation'ı arar.</summary>
    static OrientationCheck Parse(byte[] b)
    {
        if (b.Length < 4 || b[0] != 0xFF || b[1] != 0xD8) return Fail("Dosya geçerli bir JPEG değil");
        OrientationCheck? found = null;
        bool xmpOrientation = false;
        int pos = 2;
        while (pos + 4 <= b.Length)
        {
            if (b[pos] != 0xFF) break;
            byte marker = b[pos + 1];
            if (marker == 0xFF) { pos++; continue; }
            if (marker is 0xD9 or 0xDA) break;
            if (marker is >= 0xD0 and <= 0xD7 or 0x01) { pos += 2; continue; }
            int len = (b[pos + 2] << 8) | b[pos + 3];
            if (len < 2) break;
            int start = pos + 4, end = Math.Min(pos + 2 + len, b.Length);
            if (marker == 0xE1)
            {
                var seg = b.AsSpan(start, end - start);
                if (found is null && seg.StartsWith(ExifId)) found = Tiff(b, start + ExifId.Length, end);
                else if (seg.StartsWith(XmpId) && seg.IndexOf(XmpOrientation) >= 0) xmpOrientation = true;
            }
            pos += 2 + len;
        }
        if (found is not { Ok: true } f) return found ?? Fail("Bu dosyada yön etiketi yok");
        if (xmpOrientation) return Fail("Bu dosyada XMP yön bilgisi var");
        return f;
    }

    static OrientationCheck Tiff(byte[] b, int t, int end)
    {
        if (t + 8 > end) return Fail("Bu dosyada yön etiketi yok");
        bool big;
        if (b[t] == 'M' && b[t + 1] == 'M') big = true;
        else if (b[t] == 'I' && b[t + 1] == 'I') big = false;
        else return Fail("Bu dosyada yön etiketi yok");
        ushort U16(int at) => big ? BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(at)) : BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(at));
        uint U32(int at) => big ? BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(at)) : BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(at));
        if (U16(t + 2) != 42) return Fail("Bu dosyada yön etiketi yok");
        long ifd = t + (long)U32(t + 4);
        if (ifd + 2 > end) return Fail("Bu dosyada yön etiketi yok");
        int n = U16((int)ifd);
        for (int i = 0; i < n; i++)
        {
            int e = (int)ifd + 2 + 12 * i;
            if (e + 12 > end) break;
            if (U16(e) != 0x0112) continue;
            if (U16(e + 2) != 3 || U32(e + 4) != 1) return Fail("Bu dosyada yön etiketi yok");
            int v = U16(e + 8);
            if (v is < 1 or > 8) return Fail("Yön etiketinin değeri geçersiz");
            return new OrientationCheck(true, v, e + 8, big, null);
        }
        return Fail("Bu dosyada yön etiketi yok");
    }
}
