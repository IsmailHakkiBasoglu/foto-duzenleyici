using FotoDuzenleyici.Core;
using LibVLCSharp.Shared;

namespace FotoDuzenleyici.Desktop.Video;

/// <summary>
/// Video küçük resmi: dosya sessizce oynatılır, %10 konumundaki (süre bilinmiyorsa ilk) kare alınır. En çok 5 sn
/// beklenir; açılamayan dosyada null. Aynı anda tek video çözülür.
/// </summary>
public static class VlcThumbnails
{
    static readonly SemaphoreSlim One = new(1, 1);
    static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    public static DecodedImage? Get(string path, int size)
    {
        if (VlcRuntime.Lib is not { } lib || !File.Exists(path)) return null;
        One.Wait();
        try
        {
            using var media = new Media(lib, path, FromType.FromPath, ":no-audio");
            using var mp = new MediaPlayer(media);
            using var frames = new VlcFrames(size);
            frames.Attach(mp);
            bool failed = false;
            mp.EncounteredError += (_, _) => failed = true;
            mp.EndReached += (_, _) => failed = frames.Count == 0;
            if (!mp.Play()) return null;
            try
            {
                var end = DateTime.UtcNow + Limit;
                while (frames.Count == 0 && !failed && DateTime.UtcNow < end) Thread.Sleep(10);
                if (frames.Count == 0) return null;
                if (mp.Length > 0 && mp.IsSeekable)
                {
                    int before = frames.Count;
                    mp.Position = 0.1f;
                    var seekEnd = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                    while (frames.Count == before && DateTime.UtcNow < seekEnd && DateTime.UtcNow < end) Thread.Sleep(10);
                }
                return frames.Snapshot();
            }
            finally { mp.Stop(); }
        }
        catch (Exception)
        {
            return null;
        }
        finally { One.Release(); }
    }
}
