namespace FotoDuzenleyici.Core;

/// <summary>
/// Hangi disk: "aynı disk mi" (Temizle yalnız aynı diskte yeniden adlandırarak taşır) ve boş yer. Windows'ta sürücü
/// kökü (<c>E:\</c>). Mac'te her yolun kökü <c>/</c> görünür; disk, yolu kapsayan en uzun bağlama noktasıdır
/// (<c>/Volumes/Arsiv</c>). Takılı olmayan <c>/Volumes/X</c> altındaki yol X diskinde sayılır (ihtiyatlı: "farklı disk").
/// </summary>
public static class Volumes
{
    public static string RootOf(string path)
    {
        var full = Path.GetFullPath(path);
        if (OperatingSystem.IsWindows()) return Path.GetPathRoot(full) ?? full;
        IEnumerable<string> mounts;
        try { mounts = DriveInfo.GetDrives().Select(d => d.RootDirectory.FullName); }
        catch (Exception) { mounts = new[] { "/" }; }
        return RootOf(full, mounts);
    }

    /// <summary>Unix kuralı, verilen bağlama noktalarıyla (testler için).</summary>
    internal static string RootOf(string fullPath, IEnumerable<string> mountPoints)
    {
        static string Trim(string p) => p.Length > 1 ? p.TrimEnd('/') : p;
        static bool Under(string p, string m) =>
            m == "/" || p.Equals(m, StringComparison.OrdinalIgnoreCase) || p.StartsWith(m + "/", StringComparison.OrdinalIgnoreCase);

        var p = Trim(fullPath);
        var best = mountPoints.Select(Trim).Where(m => Under(p, m)).OrderByDescending(m => m.Length).FirstOrDefault() ?? "/";

        // /Volumes/X/... : bağlama listesinde yoksa (çıkarılmış disk, eksik liste) yine X'in diski sayılır.
        const string vol = "/Volumes/";
        if (p.StartsWith(vol, StringComparison.OrdinalIgnoreCase))
        {
            int end = p.IndexOf('/', vol.Length);
            var disk = end < 0 ? p : p[..end];
            if (disk.Length > best.Length) best = disk;
        }
        return best;
    }

    public static bool SameVolume(string a, string b) =>
        string.Equals(RootOf(a), RootOf(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>Yolun diskindeki boş bayt; ölçülemiyorsa (ağ yolu, takılı değil) null.</summary>
    public static long? FreeSpace(string path)
    {
        try { return new DriveInfo(RootOf(path)).AvailableFreeSpace; }
        catch (Exception) { return null; }
    }
}
