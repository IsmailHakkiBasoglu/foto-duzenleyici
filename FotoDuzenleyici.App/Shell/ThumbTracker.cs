using System.Windows;
using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.App.Shell;

/// <summary>
/// İnceleme kartlarının küçük resimleri: yalnız ekranda görünen kart için istenir, kart kaldırılınca iptal edilir
/// (klasik penceredeki mantık). Kartın satırı Tag'de tutulur: kart kaldırılırken DataContext çoktan "bağlantısız"
/// olabilir, iptal yine doğru satıra gitsin. Sanallaştırmada geri dönüştürülen kartın satırı değişince eskisi iptal,
/// yenisi istenir. Bütün bölümler tek yükleyiciyi paylaşır (arayüz iş parçacığında kurulur).
/// </summary>
static class ThumbTracker
{
    static ThumbnailLoader? _loader;
    static ThumbnailLoader Loader => _loader ??= new ThumbnailLoader(ThumbnailLoader.DefaultDecoder(WpfImages.VideoThumb));

    /// <summary>Kartın Loaded olayından çağrılır; kartın DataContext'i bir <see cref="IThumbTarget"/> olmalı.</summary>
    public static void Attach(FrameworkElement card)
    {
        if (card.Tag is null)
        {
            card.Unloaded += (_, _) => Track(card, null);
            card.DataContextChanged += (_, e) => { if (card.IsLoaded) Track(card, e.NewValue as IThumbTarget); };
        }
        Track(card, card.DataContext as IThumbTarget);
    }

    static void Track(FrameworkElement card, IThumbTarget? row)
    {
        if (card.Tag is IThumbTarget old && old != row) Loader.Cancel(old);
        card.Tag = row ?? (object)false; // false: olaylar bağlandı ama satır yok
        if (row is not null) Loader.Request(row);
    }

    /// <summary>Dosya döndürüldü: eski küçük resim düşer, yenisi istenir.</summary>
    public static void Refresh(IThumbTarget row)
    {
        Loader.Forget(row.File);
        row.Thumb = null;
        row.ThumbFailed = false;
        Loader.Request(row);
    }

    /// <summary>Yeniden taramada: önbellek ve bekleyen istekler bırakılır.</summary>
    public static void Clear() => _loader?.Clear();

    /// <summary>Zaman çizelgesi sürüklenirken çözme bekletilir; bırakınca görünenler yüklenir.</summary>
    public static void Pause(bool paused) => Loader.Paused = paused;
}
