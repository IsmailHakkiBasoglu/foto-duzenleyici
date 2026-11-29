using System.Globalization;

namespace FotoDuzenleyici.ViewModels;

/// <summary>Bilgi panelinde bir satır: küçük gri etiket, altında metin.</summary>
public sealed record InfoLine(string Label, string Text);

/// <summary>
/// Görüntüleyicinin bilgi paneli: çekim, makine, objektif, ayarlar, süre, dosya. Olmayan bilginin satırı hiç çıkmaz.
/// Konum (Haritada aç) ve klasör satırı panelde ayrıca gösterilir.
/// </summary>
public static class InfoLines
{
    public static IReadOnlyList<InfoLine> Build(MediaFile file, MediaDetails d)
    {
        var c = CultureInfo.CurrentCulture;
        var lines = new List<InfoLine>();

        if (file.Taken is { } t)
        {
            var text = t.ToString("d MMMM yyyy dddd, HH:mm:ss", c);
            text += file.DateSource switch
            {
                DateSource.FileName => " (dosya adından)",
                DateSource.FileTime => " (dosya zamanından)",
                _ => "",
            };
            lines.Add(new("Çekim", text));
        }

        if (Camera(file.Make, file.Model) is { } cam) lines.Add(new("Makine", cam));
        if (d.Lens is { } lens) lines.Add(new("Objektif", lens));

        var settings = new List<string>();
        if (d.FNumber is { } f) settings.Add("f/" + f.ToString("0.#", c));
        if (d.ExposureSeconds is { } e) settings.Add(Exposure(e, c));
        if (d.Iso is { } iso) settings.Add($"ISO {iso}");
        if (d.FocalLength is { } fl) settings.Add(fl.ToString("0.#", c) + " mm");
        if (settings.Count > 0) lines.Add(new("Ayarlar", string.Join(" · ", settings)));

        if (d.Duration is { } dur) lines.Add(new("Süre", Duration(dur)));

        int? w = file.Width ?? d.Width, h = file.Height ?? d.Height;
        if (w is not null && h is not null && Orientation.SwapsAxes(file.Orientation)) (w, h) = (h, w);
        var size = Sizes.Text(file.Size);
        lines.Add(new("Dosya", w is not null && h is not null ? $"{w} × {h} · {size}" : size));
        return lines;
    }

    static string? Camera(string? make, string? model)
    {
        make = string.IsNullOrWhiteSpace(make) ? null : make.Trim();
        model = string.IsNullOrWhiteSpace(model) ? null : model.Trim();
        if (make is null) return model;
        if (model is null) return make;
        return model.StartsWith(make, StringComparison.OrdinalIgnoreCase) ? model : $"{make} {model}";
    }

    static string Exposure(double s, CultureInfo c) =>
        s >= 1 ? s.ToString("0.#", c) + " sn" : $"1/{Math.Round(1 / s):0} sn";

    static string Duration(TimeSpan d) =>
        d.TotalHours >= 1 ? $"{(int)d.TotalHours}:{d.Minutes:00}:{d.Seconds:00}" : $"{(int)d.TotalMinutes}:{d.Seconds:00}";
}

/// <summary>Konum metni ve OpenStreetMap adresi (nokta ile, 5 ondalık). Uygulama adresi yalnız tarayıcıya verir.</summary>
public static class MapLink
{
    static string N(double v) => v.ToString("F5", CultureInfo.InvariantCulture);

    public static string? Coordinates(MediaDetails d) =>
        d is { Latitude: { } lat, Longitude: { } lon } ? $"{N(lat)}, {N(lon)}" : null;

    public static string? For(MediaDetails d) =>
        d is { Latitude: { } lat, Longitude: { } lon }
            ? $"https://www.openstreetmap.org/?mlat={N(lat)}&mlon={N(lon)}#map=16/{N(lat)}/{N(lon)}"
            : null;
}
