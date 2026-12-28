using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.ViewModels;

/// <summary>
/// Gelen kutusu ne zaman yerleştirilir: dosya listesi (yol, boyut, yazılma anı) iki ardışık yoklamada aynıysa ve en yeni
/// dosya en az <see cref="Quiet"/> önce yazıldıysa. Denenip kalan dosyalar değişmedikçe yeniden denenmez.
/// </summary>
public sealed class InboxWatcher
{
    public static readonly TimeSpan Quiet = TimeSpan.FromSeconds(10);

    IReadOnlyList<InboxEntry>? _last;
    HashSet<InboxEntry> _handled = [];

    public bool ShouldPlace(IReadOnlyList<InboxEntry> now, DateTime utcNow)
    {
        bool same = _last is not null && _last.SequenceEqual(now);
        _last = now;
        return same && now.Count > 0
               && now.All(e => IsQuiet(e.WrittenUtc, utcNow))
               && now.Any(e => !_handled.Contains(e));
    }

    /// <summary>Tarihi gelecekte olan dosya (saati yanlış makine) bütün kutuyu bekletmesin.</summary>
    static bool IsQuiet(DateTime written, DateTime utcNow) => written <= utcNow - Quiet || written > utcNow + Quiet;

    /// <summary>Denenen ama gelen kutusunda aynı hâliyle kalan dosyalar: değişmedikçe yeniden denenmez.</summary>
    public void Placed(IEnumerable<InboxEntry> remaining) => _handled = [.. remaining];

    /// <summary>Gelen kutusu değişti ya da kapatıldı.</summary>
    public void Reset() { _last = null; _handled = []; }
}
