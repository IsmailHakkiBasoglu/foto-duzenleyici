namespace FotoDuzenleyici.Core;

/// <summary>
/// Seri çekim: aynı makinenin (marka + model + gövde no) ardışık iki karesi arasında en çok <see cref="MaxGap"/> varsa
/// zincire girer; en az <see cref="MinFrames"/> kare olan zincir seridir. Yalnız EXIF tarihli fotoğraflar; görüntü
/// karşılaştırması yok.
/// </summary>
public static class Bursts
{
    public static readonly TimeSpan MaxGap = TimeSpan.FromSeconds(2);
    public const int MinFrames = 3;

    /// <returns>Seriler zamana göre; seri içindeki kareler zamana göre artan.</returns>
    public static IReadOnlyList<IReadOnlyList<MediaFile>> Group(IReadOnlyList<MediaFile> files)
    {
        var result = new List<(DateTime Start, IReadOnlyList<MediaFile> Frames)>();
        var eligible = files.Where(f => f.Kind == FileKind.Photo && f.DateSource == DateSource.Exif && f.Taken is not null);
        foreach (var camera in eligible.GroupBy(f => (Norm(f.Make), Norm(f.Model), Norm(f.Serial))))
        {
            var ordered = camera.OrderBy(Time).ThenBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToList();
            var run = new List<MediaFile>();
            foreach (var f in ordered)
            {
                if (run.Count > 0 && Time(f) - Time(run[^1]) > MaxGap) Flush(run, result);
                run.Add(f);
            }
            Flush(run, result);
        }
        return result.OrderBy(r => r.Start).Select(r => r.Frames).ToList();
    }

    static void Flush(List<MediaFile> run, List<(DateTime, IReadOnlyList<MediaFile>)> result)
    {
        if (run.Count >= MinFrames) result.Add((Time(run[0]), run.ToList()));
        run.Clear();
    }

    static string Norm(string? s) => (s ?? "").Trim().ToUpperInvariant();

    /// <summary>Çekim zamanı + SubSec (ilk 3 hane milisaniye).</summary>
    static DateTime Time(MediaFile f)
    {
        var t = f.Taken!.Value;
        if (f.SubSec is { Length: > 0 } s && s.All(char.IsAsciiDigit))
        {
            var ms = s.Length >= 3 ? s[..3] : s.PadRight(3, '0');
            t = t.AddMilliseconds(int.Parse(ms));
        }
        return t;
    }
}
