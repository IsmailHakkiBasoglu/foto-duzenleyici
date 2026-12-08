using System.Runtime.InteropServices;
using LibVLCSharp.Shared;

namespace FotoDuzenleyici.Desktop.Video;

/// <summary>
/// Uygulamada tek <see cref="LibVLC"/>: ilk kullanımda kurulur. Yerel kitaplıklar yüklenemezse <see cref="Lib"/> null
/// ve <see cref="Error"/> nedeni söyler; görüntüleyici videoyu "Varsayılan uygulamayla aç"a bırakır.
/// </summary>
public static class VlcRuntime
{
    static readonly Lazy<(LibVLC? Lib, string? Error)> State = new(Create, LazyThreadSafetyMode.ExecutionAndPublication);

    public static LibVLC? Lib => State.Value.Lib;
    public static string? Error => State.Value.Error;

    static readonly Lazy<Task<LibVLC?>> Loading = new(() =>
        Task.Factory.StartNew(() => Lib, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default));

    /// <summary>
    /// Arka planda kurar; arayüz bunu bekler, <see cref="Lib"/>'i değil. macOS yüzlerce VLC kitaplığını ilk yüklemede tek tek
    /// denetler (40 sn kadar; sonrakiler yarım saniye).
    /// </summary>
    public static Task<LibVLC?> LoadAsync() => Loading.Value;

    /// <summary>
    /// Mac'te paketlemede, Windows'ta kurulumda bir kez: VLC'nin eklenti listesini (plugins.dat) yazar. Liste varken VLC bütün eklentileri değil, yalnız
    /// gerekenleri yükler.
    /// </summary>
    public static bool WritePluginCache()
    {
        var start = DateTime.UtcNow.AddSeconds(-2);
        try
        {
            Initialize();
            using var lib = new LibVLC("--quiet", "--reset-plugins-cache");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return false;
        }
        var dir = Path.Combine(AppContext.BaseDirectory, "libvlc");
        var cache = Directory.Exists(dir) ? Directory.GetFiles(dir, "plugins.dat", SearchOption.AllDirectories) : [];
        if (cache.Any(c => File.GetLastWriteTimeUtc(c) >= start)) return true;
        Console.Error.WriteLine($"plugins.dat yazılmadı: {dir}");
        return false;
    }

    /// <summary>
    /// Windows'ta VLC'nin klasörü uygulamanın yanından verilir: tek dosyalı pakette (zip) LibVLCSharp kendi yerini bulamaz.
    /// </summary>
    static void Initialize() => LibVLCSharp.Shared.Core.Initialize(
        OperatingSystem.IsWindows() ? WindowsDirectory(AppContext.BaseDirectory, RuntimeInformation.ProcessArchitecture) : null);

    internal static string? WindowsDirectory(string appDir, Architecture arch)
    {
        var dir = Path.Combine(appDir, "libvlc", "win-" + arch.ToString().ToLowerInvariant());
        return Directory.Exists(dir) ? dir : null;
    }

    static (LibVLC?, string?) Create()
    {
        try
        {
            Initialize();
            return (new LibVLC("--quiet", "--no-video-title-show", "--no-osd", "--no-stats"), null);
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }
}
