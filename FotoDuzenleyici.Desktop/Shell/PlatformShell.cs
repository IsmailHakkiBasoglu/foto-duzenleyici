using System.Diagnostics;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>
/// Dosya yöneticisi ve varsayılan uygulama komutları. Windows: Gezgin ve kabuğun varsayılanı; Mac: <c>open</c>.
/// Saf işlevler test edilir; <see cref="Start"/> çalıştırır.
/// </summary>
public static class PlatformShell
{
    /// <summary>Windows dışındaki her sistem <c>open</c> kullanır (yalnız macOS hedefleniyor).</summary>
    public static bool Mac => !OperatingSystem.IsWindows();

    public static (string File, string[] Args) Reveal(string path, bool mac) =>
        mac ? ("open", ["-R", path]) : ("explorer.exe", [$"/select,\"{path}\""]);

    public static (string File, string[] Args) OpenFolder(string path, bool mac) =>
        mac ? ("open", [path]) : ("explorer.exe", [$"\"{path}\""]);

    /// <summary>Dosya ya da adres; Windows'ta null: kabuğun varsayılanı (<c>UseShellExecute</c>).</summary>
    public static (string File, string[] Args)? OpenFile(string pathOrUrl, bool mac) => mac ? ("open", [pathOrUrl]) : null;

    /// <summary>Windows'ta argümanlar hazır tırnaklı tek satırdır; Mac'te her biri ayrı argüman.</summary>
    public static void Start((string File, string[] Args) c, bool mac)
    {
        var psi = new ProcessStartInfo(c.File) { UseShellExecute = !mac };
        if (mac) foreach (var a in c.Args) psi.ArgumentList.Add(a);
        else psi.Arguments = string.Join(' ', c.Args);
        Process.Start(psi);
    }

    public static void Open(string pathOrUrl)
    {
        if (OpenFile(pathOrUrl, Mac) is { } c) Start(c, true);
        else Process.Start(new ProcessStartInfo(pathOrUrl) { UseShellExecute = true });
    }
}
