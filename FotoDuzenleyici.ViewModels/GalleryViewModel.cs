using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FotoDuzenleyici.ViewModels;

/// <summary>
/// Galeride bir ay. <paramref name="Photos"/>: görünen karolar (seriler toplu ise her seriden yalnız baş);
/// <paramref name="FileCount"/>: tablodaki sayıyla aynı (süzgece göre RAW eşleri de); null → karo sayısı.
/// <paramref name="AllPhotos"/>: gizli seri kareleri dahil bütün karolar; null → <paramref name="Photos"/>.
/// </summary>
public sealed record GalleryMonth(int Year, int Month, IReadOnlyList<MonthPhoto> Photos, int? FileCount = null,
    IReadOnlyList<MonthPhoto>? AllPhotos = null)
{
    public int Files => FileCount ?? Photos.Count;
    public IReadOnlyList<MonthPhoto> All => AllPhotos ?? Photos;
    public string ShortTitle => $"{CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(Month)} {Year}";
    public string Title => $"{ShortTitle} · {Files:N0}";
}

/// <summary>
/// Sürekli galeri: kataloğun bütün ayları yeniden eskiye, ay içinde fotoğraflar yeniden eskiye (klasör adlarında
/// tarihi başka aya düşenler ayın sonunda). Karoya çift tıklama görüntüleyiciyi açar.
/// </summary>
public sealed partial class GalleryViewModel : ObservableObject
{
    readonly Services _s;

    GalleryViewModel(Services s, IReadOnlyList<GalleryMonth> months)
    {
        _s = s;
        Months = months;
    }

    public IReadOnlyList<GalleryMonth> Months { get; }
    public bool IsEmpty => Months.Count == 0;

    /// <summary>Gizli seri kareleri dahil bütün karolar (işaret oturumu bunlarda arar).</summary>
    public IReadOnlyList<MonthPhoto> AllPhotos => Months.SelectMany(m => m.All).ToList();

    /// <summary>Görüntüleyicinin gezinme listesi: görünen karolar, galeri sırasıyla.</summary>
    public IReadOnlyList<MonthPhoto> VisiblePhotos => Months.SelectMany(m => m.Photos).ToList();

    /// <summary>Karoya çift tık / Enter: zaman çizelgesi görüntüleyiciyi açar.</summary>
    public event Action<MonthPhoto>? ViewerRequested;

    /// <summary>Ay başlığındaki "Ayıkla ▶": zaman çizelgesi o ayın ay görünümünü açar.</summary>
    public event Action<int, int>? MonthRequested;

    /// <param name="stackBursts">Seri çekimler tek karoda toplanır (baş: serinin ilk karesi, serinin galeride ilk
    /// görüldüğü yerde).</param>
    public static GalleryViewModel Build(MediaCatalog c, KindFilter filter, Services s, bool stackBursts = false)
    {
        var months = c.Items
            .GroupBy(i => (i.Year, i.Month))
            .OrderByDescending(g => g.Key)
            .Select(g =>
            {
                var photos = MonthItems.Build(g.Select(i => i.File).ToList(), filter, g.Key.Year, g.Key.Month);
                var ordered = photos.Where(p => !p.OtherMonth).OrderByDescending(p => p.Taken).ThenBy(p => p.File.Path, StringComparer.OrdinalIgnoreCase)
                    .Concat(photos.Where(p => p.OtherMonth).OrderByDescending(p => p.Taken).ThenBy(p => p.File.Path, StringComparer.OrdinalIgnoreCase))
                    .ToList();
                BurstLinks.Assign(ordered);
                int files = ordered.Count + (filter == KindFilter.All ? ordered.Sum(p => p.Raws.Count) : 0);
                return new GalleryMonth(g.Key.Year, g.Key.Month, stackBursts ? Stack(ordered) : ordered, files, ordered);
            })
            .Where(m => m.Photos.Count > 0)
            .ToList();
        return new GalleryViewModel(s, months);
    }

    static List<MonthPhoto> Stack(IReadOnlyList<MonthPhoto> ordered)
    {
        var shown = new List<MonthPhoto>(ordered.Count);
        var seen = new HashSet<IReadOnlyList<MonthPhoto>>(ReferenceEqualityComparer.Instance);
        foreach (var p in ordered)
        {
            if (!p.InBurst) { shown.Add(p); continue; }
            if (!seen.Add(p.Burst)) continue;
            var head = p.Burst[0];
            head.StackCount = p.Burst.Count;
            shown.Add(head);
        }
        return shown;
    }

    [RelayCommand]
    void OpenMonth(GalleryMonth? m)
    {
        if (m is not null) MonthRequested?.Invoke(m.Year, m.Month);
    }

    /// <summary>Çift tık / Enter: uygulamanın görüntüleyicisi.</summary>
    [RelayCommand]
    void OpenFile(MonthPhoto? p)
    {
        if (p is not null) ViewerRequested?.Invoke(p);
    }

    /// <summary>⋯ menüsü: Windows'un varsayılan uygulaması; dosyaya dokunulmaz.</summary>
    [RelayCommand]
    void OpenDefault(MonthPhoto? p)
    {
        if (p is not null) _s.Shell.OpenFile(p.File.Path);
    }
}
