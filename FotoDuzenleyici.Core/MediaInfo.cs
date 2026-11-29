using System.Globalization;
using System.Text.RegularExpressions;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.QuickTime;

namespace FotoDuzenleyici.Core;

/// <summary>Görüntüleyicinin bilgi paneli için, dosya açılınca okunan ayrıntı. Olmayan alan null.</summary>
public sealed record MediaDetails(string? Lens, double? FNumber, double? ExposureSeconds, int? Iso, double? FocalLength,
    double? Latitude, double? Longitude, TimeSpan? Duration, int? Width, int? Height, double? Fps)
{
    public static MediaDetails Empty { get; } = new(null, null, null, null, null, null, null, null, null, null, null);
}

/// <summary>Katalog okumasından ayrı: yalnız görüntüleyicide gösterilen dosya için okunur. İstisna atmaz.</summary>
public static partial class MediaInfo
{
    public static MediaDetails Read(string path)
    {
        IReadOnlyList<MetadataExtractor.Directory> dirs;
        // Paylaşıma açık okunur: arka planda okurken dosya atılabilsin / döndürülebilsin.
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            dirs = ImageMetadataReader.ReadMetadata(fs);
        }
        catch (Exception) { return MediaDetails.Empty; }

        string? lens = null;
        double? f = null, exp = null, focal = null, lat = null, lon = null, fps = null;
        int? iso = null, w = null, h = null;
        TimeSpan? dur = null;

        foreach (var d in dirs.OfType<ExifSubIfdDirectory>())
        {
            lens ??= Clean(d.GetString(ExifDirectoryBase.TagLensModel));
            if (lens is null && Clean(d.GetString(ExifDirectoryBase.TagLensMake)) is { } make)
                lens = Clean($"{make} {d.GetDescription(ExifDirectoryBase.TagLensSpecification)}");
            f ??= Rational(d, ExifDirectoryBase.TagFNumber);
            exp ??= Rational(d, ExifDirectoryBase.TagExposureTime);
            focal ??= Rational(d, ExifDirectoryBase.TagFocalLength);
            if (iso is null && d.TryGetInt32(ExifDirectoryBase.TagIsoEquivalent, out var i) && i > 0) iso = i;
        }
        foreach (var d in dirs.OfType<GpsDirectory>())
        {
            if (lat is null && d.TryGetGeoLocation(out var g) && !(g.Latitude == 0 && g.Longitude == 0))
            {
                lat = g.Latitude;
                lon = g.Longitude;
            }
        }
        foreach (var d in dirs.OfType<QuickTimeMovieHeaderDirectory>())
        {
            if (dur is not null) continue;
            var o = d.GetObject(QuickTimeMovieHeaderDirectory.TagDuration);
            dur = o switch
            {
                TimeSpan t => t,
                _ when d.TryGetDouble(QuickTimeMovieHeaderDirectory.TagDuration, out var s) => TimeSpan.FromSeconds(s),
                _ => null,
            };
            if (dur is { Ticks: <= 0 }) dur = null;
        }
        foreach (var d in dirs.OfType<QuickTimeTrackHeaderDirectory>())
        {
            if (w is null && d.TryGetInt32(QuickTimeTrackHeaderDirectory.TagWidth, out var tw) && tw > 0 &&
                d.TryGetInt32(QuickTimeTrackHeaderDirectory.TagHeight, out var th) && th > 0)
            { w = tw; h = th; }
        }
        foreach (var d in dirs.OfType<QuickTimeMetadataHeaderDirectory>())
        {
            if (lat is null && Iso6709(d.GetString(QuickTimeMetadataHeaderDirectory.TagGpsLocation)) is { } p)
            {
                lat = p.lat;
                lon = p.lon;
            }
        }
        return new MediaDetails(lens, f, exp, iso, focal, lat, lon, dur, w, h, fps);
    }

    static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim().TrimEnd('\0').Trim();

    static double? Rational(MetadataExtractor.Directory d, int tag) =>
        d.TryGetRational(tag, out var r) && r.Denominator != 0 && r.ToDouble() > 0 ? r.ToDouble() : null;

    [GeneratedRegex(@"^([+-]\d+(?:\.\d+)?)([+-]\d+(?:\.\d+)?)")]
    private static partial Regex Iso6709Pattern();

    /// <summary>"+41.0082+028.9784+012.000/" gibi ISO 6709 metni.</summary>
    static (double lat, double lon)? Iso6709(string? s)
    {
        if (s is null || Iso6709Pattern().Match(s.Trim()) is not { Success: true } m) return null;
        return (double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture));
    }
}
