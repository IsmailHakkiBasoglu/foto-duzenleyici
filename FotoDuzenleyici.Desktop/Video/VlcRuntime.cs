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

    static (LibVLC?, string?) Create()
    {
        try
        {
            LibVLCSharp.Shared.Core.Initialize();
            return (new LibVLC("--quiet", "--no-video-title-show", "--no-osd", "--no-stats"), null);
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }
}
