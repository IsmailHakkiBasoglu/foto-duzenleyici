using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.ViewModels;

/// <summary>
/// Yoklanan kart listesinin farkı: yeni takılan kart sorulur (birden çoksa son takılan), çıkarılınca soru kalkar.
/// Kapatılan kart çıkarılıp yeniden takılana kadar bir daha sorulmaz.
/// </summary>
public sealed class CardWatcher
{
    HashSet<string> _known = new(StringComparer.OrdinalIgnoreCase);

    public CameraCard? Offered { get; private set; }

    /// <returns>Sorulan kart değiştiyse true.</returns>
    public bool Update(IReadOnlyList<CameraCard> now)
    {
        var before = Offered;
        var fresh = now.Where(c => !_known.Contains(c.Root)).ToList();
        _known = new HashSet<string>(now.Select(c => c.Root), StringComparer.OrdinalIgnoreCase);
        if (Offered is { } o && !_known.Contains(o.Root)) Offered = null;
        if (fresh.Count > 0) Offered = fresh[^1];
        return !Equals(before, Offered);
    }

    public void Dismiss() => Offered = null;
}
