namespace FotoDuzenleyici.Core;

/// <summary>Bağlı bir disk: kök yolu ve etiketi (yoksa null).</summary>
public sealed record MountedVolume(string Root, string? Label);

/// <summary>Fotoğraf makinesi kartı: kök yolu ve ekranda görünen adı.</summary>
public sealed record CameraCard(string Root, string Name);

/// <summary>
/// Takılı kartları bulur. Kökünde <c>DCIM</c> klasörü olan disk karttır (DCF standardı: makineler fotoğrafı oraya yazar);
/// USB bellekler ve arşiv diskleri böylece karışmaz. Telefonlar disk olarak bağlanmadığı için burada görünmez.
/// </summary>
public static class CameraCards
{
    /// <summary>Şu an bağlı kartlar. Ağ diskleri ve hazır olmayanlar (boş kart okuyucu) yoklanmaz; Mac'te yalnız /Volumes.</summary>
    public static IReadOnlyList<CameraCard> Mounted()
    {
        var vols = new List<MountedVolume>();
        DriveInfo[] drives;
        try { drives = DriveInfo.GetDrives(); }
        catch (Exception) { return Array.Empty<CameraCard>(); }
        foreach (var d in drives)
        {
            try
            {
                var root = d.RootDirectory.FullName;
                if (OperatingSystem.IsWindows())
                {
                    if (d.DriveType == DriveType.Network || !d.IsReady) continue;
                    vols.Add(new MountedVolume(root, d.VolumeLabel));
                }
                else if (IsMacCandidate(root))
                    vols.Add(new MountedVolume(root, null));
            }
            catch (Exception) { } // çıkarılırken okunan disk
        }
        return Find(vols);
    }

    public static IReadOnlyList<CameraCard> Find(IEnumerable<MountedVolume> volumes)
    {
        var list = new List<CameraCard>();
        foreach (var v in volumes)
        {
            bool card;
            try { card = Directory.Exists(Path.Combine(v.Root, "DCIM")); }
            catch (Exception) { card = false; }
            if (card) list.Add(new CameraCard(v.Root, NameOf(v.Root, v.Label)));
        }
        return list;
    }

    /// <summary>Etiket; yoksa klasör adı (<c>/Volumes/EOS_DIGITAL</c> → EOS_DIGITAL) ya da sürücü (<c>E:\</c> → E:).</summary>
    public static string NameOf(string root, string? label)
    {
        if (!string.IsNullOrWhiteSpace(label)) return label.Trim();
        var trimmed = root.TrimEnd('/', '\\');
        var name = trimmed.Contains('/') || trimmed.Contains('\\') ? Path.GetFileName(trimmed) : trimmed;
        return string.IsNullOrEmpty(name) ? root : name;
    }

    /// <summary>Mac'te dış diskler /Volumes altında bağlanır; sistemin kendi bölümleri (/, /System/Volumes/…) yoklanmaz.</summary>
    public static bool IsMacCandidate(string root) =>
        root.StartsWith("/Volumes/", StringComparison.OrdinalIgnoreCase) && root.Length > "/Volumes/".Length;
}
