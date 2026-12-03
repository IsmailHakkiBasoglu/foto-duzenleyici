using Avalonia.Controls;
using Avalonia.Threading;
using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>
/// İnceleme kartlarının küçük resimleri: yalnız ekranda görünen kart için istenir, kart kaldırılınca iptal edilir.
/// Kartın satırı Tag'de tutulur: kart kaldırılırken DataContext çoktan değişmiş olabilir, iptal yine doğru satıra
/// gitsin. Sanallaştırmada geri dönüştürülen kartın satırı değişince eskisi iptal, yenisi istenir. Bütün bölümler
/// tek yükleyiciyi paylaşır (arayüz iş parçacığında kurulur).
/// </summary>
public static class ThumbTracker
{
    static ThumbnailLoader? _loader;
    static ThumbnailLoader Loader => _loader ??= Create();

    /// <summary>
    /// Yükleyici sonuçları kurulduğu bağlama gönderir. Kurulduğu anın bağlamı yerine gönderim anındaki arayüz
    /// dispatcher'ı kullanılır, Normal öncelikle: kart Loaded'dan (düşük öncelikli işten) kurulsa da sonuçlar gecikmez.
    /// </summary>
    static ThumbnailLoader Create()
    {
        var prev = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new UiPost());
        try { return new ThumbnailLoader(ThumbnailLoader.DefaultDecoder(AvaloniaImages.VideoThumb)); }
        finally { SynchronizationContext.SetSynchronizationContext(prev); }
    }

    sealed class UiPost : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state) => Dispatcher.UIThread.Post(() => d(state), DispatcherPriority.Normal);
    }

    /// <summary>Kartın Loaded olayından çağrılır; kartın DataContext'i bir <see cref="IThumbTarget"/> olmalı.</summary>
    public static void Attach(Control card)
    {
        if (card.Tag is null)
        {
            card.Unloaded += (_, _) => Track(card, null);
            card.DataContextChanged += (_, _) => { if (card.IsLoaded) Track(card, card.DataContext as IThumbTarget); };
        }
        Track(card, card.DataContext as IThumbTarget);
    }

    // Satırı gösteren kart sayısı: sanallaştırmada eski kart kaldırılmadan yenisi aynı satırla yüklenebilir; istek
    // ancak son kart da gidince iptal edilir.
    static readonly Dictionary<IThumbTarget, int> Cards = new(ReferenceEqualityComparer.Instance);

    static void Track(Control card, IThumbTarget? row)
    {
        var old = card.Tag as IThumbTarget;
        if (old == row) { if (row is not null) Loader.Request(row); return; }
        if (old is not null && Cards.TryGetValue(old, out var n))
        {
            if (n <= 1) { Cards.Remove(old); Loader.Cancel(old); }
            else Cards[old] = n - 1;
        }
        card.Tag = row ?? (object)false; // false: olaylar bağlandı ama satır yok
        if (row is null) return;
        Cards[row] = Cards.GetValueOrDefault(row) + 1;
        Loader.Request(row);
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
