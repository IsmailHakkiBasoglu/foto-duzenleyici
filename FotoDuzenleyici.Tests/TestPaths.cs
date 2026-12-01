namespace FotoDuzenleyici.Tests;

/// <summary>Sistemin biçiminde mutlak örnek yollar: Windows'ta <c>D:\…</c>, Unix'te <c>/Volumes/D/…</c>.</summary>
static class TestPaths
{
    public static string Abs(params string[] parts) => Drive("D", parts);

    /// <summary>
    /// Windows biçiminde yazılmış örnek yolu sistemin biçimine çevirir: Windows'ta aynen; Unix'te <c>X:\a\b</c> →
    /// <c>/Volumes/X/a/b</c>, göreli <c>a\b</c> → <c>a/b</c>.
    /// </summary>
    public static string W(string windowsPath)
    {
        if (OperatingSystem.IsWindows()) return windowsPath;
        var p = windowsPath;
        if (p.Length >= 2 && p[1] == ':' && char.IsLetter(p[0]))
            return "/Volumes/" + p[0] + "/" + p[2..].TrimStart('\\').Replace('\\', '/');
        return p.Replace('\\', '/');
    }

    /// <summary>Başka bir sürücü / disk (<c>E:\…</c> ya da <c>/Volumes/E/…</c>).</summary>
    public static string Drive(string letter, params string[] parts)
    {
        var root = OperatingSystem.IsWindows() ? letter + @":\" : "/Volumes/" + letter + "/";
        return parts.Length == 0 ? root : Path.Combine([root, .. parts]);
    }
}
