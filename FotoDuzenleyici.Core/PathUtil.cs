namespace FotoDuzenleyici.Core;

/// <summary>
/// Windows ve Mac'te aynı davranan yol yardımcıları. Karşılaştırmalar büyük/küçük harf duyarsızdır (NTFS, APFS ve
/// exFAT'ın varsayılanı).
/// </summary>
public static class PathUtil
{
    /// <summary>Tam yol, sonunda tek bir ayırıcıyla (<c>D:\Arsiv\</c>, <c>/Volumes/Arsiv/</c>).</summary>
    public static string WithTrailingSeparator(string dir)
    {
        var full = Path.GetFullPath(dir); // kök (E:\, /) zaten ayırıcıyla biter; ikinci kez eklenmez
        return Path.EndsInDirectorySeparator(full) ? full : full + Path.DirectorySeparatorChar;
    }

    /// <summary><paramref name="path"/>, <paramref name="dir"/>'in kendisi ya da içinde mi. <c>Arsiv2</c>, <c>Arsiv</c>'in içinde değildir.</summary>
    public static bool IsUnder(string path, string dir)
    {
        var p = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        var d = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir));
        return p.Equals(d, StringComparison.OrdinalIgnoreCase)
            || p.StartsWith(d + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || d.EndsWith(Path.DirectorySeparatorChar) && p.StartsWith(d, StringComparison.OrdinalIgnoreCase); // kök: "/" ya da "D:\"
    }

    /// <summary>Tam yol; Windows'ta <c>/</c> → <c>\</c> (Unix'te <c>\</c> geçerli bir ad karakteridir, dokunulmaz); sondaki ayırıcı kırpılır.</summary>
    public static string Normalize(string p) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(OperatingSystem.IsWindows() ? p.Replace('/', '\\') : p));

    /// <summary>
    /// Taramada girilmeyen klasör. Bağlantı noktaları (junction, symlink, bağlı birim): aynı dosya iki yoldan sayılıp
    /// kendi kopyası sanılmasın. Windows'ta gizli + sistem klasörler (<c>$RECYCLE.BIN</c>, <c>System Volume Information</c>);
    /// Mac'te noktayla başlayanlar (<c>.Trashes</c>, <c>.Spotlight-V100</c>, <c>.fseventsd</c>).
    /// </summary>
    public static bool SkipDirectory(string dir, FileAttributes a)
    {
        if (a.HasFlag(FileAttributes.ReparsePoint)) return true;
        if (OperatingSystem.IsWindows()) return a.HasFlag(FileAttributes.Hidden) && a.HasFlag(FileAttributes.System);
        return Path.GetFileName(Path.TrimEndingDirectorySeparator(dir)).StartsWith('.');
    }

    /// <summary>
    /// Fotoğraf olmayan Mac ekleri: exFAT / FAT diskte her dosyanın yanında oluşan <c>._ad</c> (AppleDouble) ve
    /// <c>.DS_Store</c>. Uzantısı <c>.JPG</c> olsa da fotoğraf değildir; iki sistemde de taranmaz.
    /// </summary>
    public static bool IsJunkFile(string path)
    {
        var name = Path.GetFileName(path);
        return name.StartsWith("._", StringComparison.Ordinal) || name.Equals(".DS_Store", StringComparison.OrdinalIgnoreCase);
    }
}
