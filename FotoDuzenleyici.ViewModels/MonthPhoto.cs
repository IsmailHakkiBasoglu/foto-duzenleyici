using System.Globalization;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace FotoDuzenleyici.ViewModels;

/// <summary>
/// Ay görünümünde bir karo. Bir JPG'nin RAW eşi <see cref="Raws"/>'ta onunla birlikte durur: JPG atılırsa RAW da gider,
/// <see cref="KeepRaw"/> seçiliyse RAW yerinde kalır.
/// </summary>
public sealed partial class MonthPhoto : ObservableObject, IThumbTarget
{
    public MonthPhoto(MediaFile file, IReadOnlyList<MediaFile> raws, bool otherMonth)
    {
        File = file;
        Raws = raws;
        OtherMonth = otherMonth;
        Taken = file.Taken ?? file.Modified;
    }

    public MediaFile File { get; }
    /// <summary>Bu fotoğrafla birlikte gidecek RAW eş(ler)i.</summary>
    public IReadOnlyList<MediaFile> Raws { get; }
    public DateTime Taken { get; }
    /// <summary>Çekim tarihi bu ayda değil (ya da hiç yok): "Başka aydan" grubunda.</summary>
    public bool OtherMonth { get; }
    public bool HasRaw => Raws.Count > 0;
    public bool IsVideo => File.Kind == FileKind.Video;

    [ObservableProperty] private bool marked;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DiscardSize), nameof(RawLabel))]
    private bool keepRaw;

    [ObservableProperty] private ImageSource? thumb;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoPreview))]
    private bool thumbFailed;

    /// <summary>Küçük resim çıkmadı ve video simgesi de yok: "Önizleme yok".</summary>
    public bool NoPreview => ThumbFailed && !IsVideo;

    /// <summary>Izgarada seçili karo (Delete bununla çalışır); yalnız görünüm durumu.</summary>
    [ObservableProperty] private bool isSelected;

    /// <summary>Izgaradaki gün başlığı (ViewModel kurar).</summary>
    public string DayHeader { get; internal set; } = "";

    /// <summary>Seri çekim: serinin bütün kareleri (kendisi dahil, zamana göre); seri değilse boş.</summary>
    public IReadOnlyList<MonthPhoto> Burst { get; set; } = Array.Empty<MonthPhoto>();
    public bool InBurst => Burst.Count > 0;

    /// <summary>Galeride yığın başı ise serinin kare sayısı (karoda "×12"); değilse 0.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStack), nameof(StackText))]
    private int stackCount;

    public bool IsStack => StackCount > 0;
    /// <summary>Seriler toplu değilken galeride seri karesinin köşesindeki işaret.</summary>
    public bool ShowBurstDot => InBurst && !IsStack;
    public string StackText => $"×{StackCount:N0}";

    /// <summary>Atılırsa boşalacak yer: dosya + tutulmayan RAW'lar.</summary>
    public long DiscardSize => File.Size + (KeepRaw ? 0 : Raws.Sum(r => r.Size));

    public string RawLabel => KeepRaw ? "RAW kalır" : "+RAW";

    public string Name => Path.GetFileName(File.Path);
    public string SizeText => Sizes.Text(File.Size);
    /// <summary>Ayıkla başlığı: "15 Ağustos 2026 · 10:42".</summary>
    public string TakenText => Taken.ToString("d MMMM yyyy · HH:mm", CultureInfo.CurrentCulture);
    /// <summary>Gözden geçir karosu: "15 Ağu".</summary>
    public string ShortDay => Taken.ToString("d MMM", CultureInfo.CurrentCulture);
}

/// <summary>Karoların seri bağları: <see cref="Bursts.Group"/> ile her karenin <see cref="MonthPhoto.Burst"/>'ü atanır.</summary>
public static class BurstLinks
{
    public static void Assign(IReadOnlyList<MonthPhoto> photos)
    {
        var byFile = new Dictionary<MediaFile, MonthPhoto>(ReferenceEqualityComparer.Instance);
        foreach (var p in photos)
        {
            byFile[p.File] = p;
            p.Burst = Array.Empty<MonthPhoto>();
            p.StackCount = 0;
        }
        foreach (var g in Bursts.Group(photos.Select(p => p.File).ToList()))
        {
            var frames = g.Select(f => byFile[f]).ToList();
            foreach (var p in frames) p.Burst = frames;
        }
    }
}
