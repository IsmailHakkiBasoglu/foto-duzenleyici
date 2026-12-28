using System.Text;
using System.Text.RegularExpressions;

namespace FotoDuzenleyici.Core;

/// <summary>Günlükteki bir kök: kimlik ve günlüğü yazan makinedeki mutlak yol.</summary>
public sealed record JournalRoot(string Id, string Path);

/// <summary>Taşınabilir günlüğün ilk satırı. İçinde <c>"FormatVersion"</c> geçen ilk satır başlıktır.</summary>
public sealed record JournalHeader(int FormatVersion, IReadOnlyList<JournalRoot> Roots)
{
    public const int Current = 2;
}

/// <summary>
/// Günlük yollarını makineden bağımsız yazar: <c>"{kök kimliği}:{göreli yol, / ile}"</c>. Kök <c>0</c> her zaman günlüğün
/// durduğu arşivdir ve günlüğün bulunduğu yerden çözülür; öbür kökler bu makinede yoksa sorulur, tahmin edilmez.
/// Çözülemeyen yol null döner: o satır atlanır ve raporlanır.
/// </summary>
public sealed class JournalRoots
{
    readonly Dictionary<string, string?> _resolved; // kimlik → bu makinedeki yol (null: çözülemedi)
    readonly HashSet<string> _relocated = new();

    public JournalHeader Header { get; }
    /// <summary>Bu makinede bulunamayan köklerin başlıktaki yolları.</summary>
    public IReadOnlyList<string> Unresolved { get; }

    JournalRoots(JournalHeader header, Dictionary<string, string?> resolved, HashSet<string>? relocated = null)
    {
        Header = header;
        _resolved = resolved;
        if (relocated is not null) _relocated = relocated;
        Unresolved = header.Roots.Where(r => resolved.GetValueOrDefault(r.Id) is null).Select(r => r.Path).ToList();
    }

    /// <summary>Günlüğün arşivi: <c>_Gunluk</c> klasörünün üstü; o da <c>_Ayiklananlar</c> ise bir üstü daha.</summary>
    public static string HomeOf(string journalPath)
    {
        var journalDir = Path.GetDirectoryName(Path.GetFullPath(journalPath))!;
        var home = Path.GetDirectoryName(journalDir) ?? journalDir;
        if (Path.GetFileName(home).Equals(CleanSession.RejectsFolder, StringComparison.OrdinalIgnoreCase))
            home = Path.GetDirectoryName(home) ?? home;
        return home;
    }

    /// <summary>Yeni günlük: kök 0 arşiv, ardından verilen kökler; hiçbir köke düşmeyen yolun klasörü de kök olur.</summary>
    public static JournalRoots Create(string journalPath, IEnumerable<string> paths, IEnumerable<string>? roots = null)
    {
        var home = HomeOf(journalPath);
        var candidates = new List<string>();
        void Add(string dir)
        {
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir));
            if (!candidates.Contains(full, StringComparer.OrdinalIgnoreCase)) candidates.Add(full);
        }
        foreach (var r in roots ?? []) Add(r);
        foreach (var p in paths)
            if (!PathUtil.IsUnder(p, home) && !candidates.Any(c => PathUtil.IsUnder(p, c)))
                Add(Path.GetDirectoryName(Path.GetFullPath(p))!);

        var kept = candidates.Where(c => !PathUtil.IsUnder(c, home) &&
            !candidates.Any(o => !ReferenceEquals(o, c) && PathUtil.IsUnder(c, o))).ToList();

        var list = new List<JournalRoot> { new("0", home) };
        list.AddRange(kept.Select((c, i) => new JournalRoot((i + 1).ToString(), c)));
        var header = new JournalHeader(JournalHeader.Current, list);
        return new JournalRoots(header, list.ToDictionary(r => r.Id, r => (string?)r.Path));
    }

    /// <summary>Var olan günlük: kök 0 günlüğün yerinden; öbürleri bu makinede varsa kendisi, yoksa <paramref name="locate"/>.</summary>
    public static JournalRoots Resolve(string journalPath, JournalHeader header, Func<string, string?>? locate)
    {
        var resolved = new Dictionary<string, string?>();
        var relocated = new HashSet<string>();
        foreach (var r in header.Roots)
        {
            if (r.Id == "0") { resolved[r.Id] = HomeOf(journalPath); continue; }
            if (Path.IsPathFullyQualified(r.Path) && Directory.Exists(r.Path)) { resolved[r.Id] = Path.GetFullPath(r.Path); continue; }
            var found = locate?.Invoke(r.Path);
            if (found is not null && Directory.Exists(found))
            {
                resolved[r.Id] = Path.TrimEndingDirectorySeparator(Path.GetFullPath(found));
                relocated.Add(r.Id);
            }
            else resolved[r.Id] = null;
        }
        if (!resolved.ContainsKey("0")) resolved["0"] = HomeOf(journalPath);
        return new JournalRoots(header, resolved, relocated);
    }

    /// <summary>Kodlanmış yol; yolu kapsayan en uzun kök seçilir. Hiçbir köke düşmeyen yol programlama hatasıdır.</summary>
    public string Encode(string absolutePath)
    {
        var full = Path.GetFullPath(absolutePath);
        var best = _resolved.Where(kv => kv.Value is not null && PathUtil.IsUnder(full, kv.Value))
            .OrderByDescending(kv => kv.Value!.Length).FirstOrDefault();
        if (best.Value is null) throw new InvalidOperationException("Yol günlüğün köklerinde değil: " + absolutePath);
        var rel = Path.GetRelativePath(best.Value, full);
        if (rel == ".") rel = "";
        return best.Key + ":" + rel.Replace(Path.DirectorySeparatorChar, '/');
    }

    /// <summary>Bu makinedeki mutlak yol; kök çözülemediyse ya da biçim bozuksa null. Kökün dışına çıkan yol da null.</summary>
    public string? Decode(string stored)
    {
        if (!TrySplit(stored, out var id, out var rel)) return null;
        if (_resolved.GetValueOrDefault(id) is not { } root) return null;
        var parts = rel.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var full = Path.GetFullPath(Path.Combine([root, .. parts]));
        return PathUtil.IsUnder(full, root) ? full : null;
    }

    /// <summary>Kök bu makinede <c>locate</c> ile bulunduysa true: dosyanın beklenen dosya olduğu ayrıca doğrulanmalı.</summary>
    public bool WasRelocated(string stored) => TrySplit(stored, out var id, out _) && _relocated.Contains(id);

    /// <summary>Günlükteki yolun (kodlanmış ya da eski mutlak) dosya adı; kökün bulunması gerekmez.</summary>
    public static string NameOf(string stored) => TrySplit(stored, out _, out var rel)
        ? rel[(rel.LastIndexOf('/') + 1)..]
        : stored[(stored.LastIndexOfAny(['/', '\\']) + 1)..];

    static bool TrySplit(string stored, out string id, out string rel)
    {
        id = rel = "";
        int i = stored.IndexOf(':');
        if (i <= 0 || !stored[..i].All(char.IsAsciiDigit)) return false;
        id = stored[..i]; rel = stored[(i + 1)..];
        return true;
    }

    static readonly Regex WindowsAbs = new(@"^[A-Za-z]:\\", RegexOptions.CultureInvariant);

    /// <summary>
    /// Eski (mutlak yollu) günlük satırı, kendi önekiyle (<see cref="LegacyPrefix"/>). Bir günlüğün bütün satırları için
    /// <see cref="DecodeLegacy(string, string, string?)"/> ve günlüğün hedeflerinden bulunan tek önek kullanılmalı.
    /// </summary>
    public static string? DecodeLegacy(string absolute, string journalPath) =>
        DecodeLegacy(absolute, journalPath, LegacyPrefix(absolute, journalPath));

    /// <summary>
    /// Eski günlüğün arşivinin Windows'taki yolu (<c>E:\Arsiv</c>; arşiv bir disk köküyse <c>E:</c>): son parçası
    /// günlüğün arşivinin adıyla aynı olan ilk önek. Windows yolu değilse ya da eşleşmiyorsa null.
    /// </summary>
    internal static string? LegacyPrefix(string windowsAbs, string journalPath)
    {
        if (!WindowsAbs.IsMatch(windowsAbs)) return null;
        var home = HomeOf(journalPath);
        var drive = windowsAbs[..2];
        if (string.Equals(Volumes.RootOf(home), home, StringComparison.OrdinalIgnoreCase)) return drive;
        var name = Path.GetFileName(home).Normalize(NormalizationForm.FormC);
        var parts = windowsAbs[3..].Split('\\', StringSplitOptions.RemoveEmptyEntries);
        int i = Array.FindIndex(parts, p => p.Normalize(NormalizationForm.FormC).Equals(name, StringComparison.OrdinalIgnoreCase));
        return i < 0 ? null : drive + "\\" + string.Join('\\', parts[..(i + 1)]);
    }

    /// <summary>
    /// Eski satır: bu sistemin biçimindeyse olduğu gibi. Unix'te Windows yolu ise yalnız <paramref name="prefix"/> ile
    /// başlıyorsa arşive çevrilir; başka sürücü ya da klasördeki yol tahmin edilmez, null döner.
    /// </summary>
    internal static string? DecodeLegacy(string absolute, string journalPath, string? prefix)
    {
        if (OperatingSystem.IsWindows() || absolute.StartsWith('/')) return absolute;
        if (prefix is null || !WindowsAbs.IsMatch(absolute)) return null;
        var p = prefix.TrimEnd('\\');
        string rest;
        if (absolute.TrimEnd('\\').Equals(p, StringComparison.OrdinalIgnoreCase)) rest = "";
        else if (absolute.StartsWith(p + "\\", StringComparison.OrdinalIgnoreCase)) rest = absolute[(p.Length + 1)..];
        else return null;
        var home = HomeOf(journalPath);
        var full = Path.GetFullPath(Path.Combine([home, .. rest.Split('\\', StringSplitOptions.RemoveEmptyEntries)]));
        return PathUtil.IsUnder(full, home) ? full : null;
    }
}
