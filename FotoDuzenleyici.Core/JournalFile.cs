using System.Text.Json;

namespace FotoDuzenleyici.Core;

/// <summary>
/// Bir işlem günlüğünün okunmuş hâli ve yazıcısı. Taşınabilir günlükte (başlıklı) yollar kök kimliği + göreli yoldur;
/// eski günlükte mutlaktır. Bellekteki <see cref="JournalEntry"/> bu makinenin mutlak yollarını taşır; satırın
/// diskteki hâli <c>Raw*</c> alanlarında saklanır ve yeniden yazılırken aynen kullanılır, böylece bir günlüğe iki
/// makinede eklenen satırlar aynı dosyayı aynı anahtarla gösterir.
/// </summary>
internal sealed class JournalFile
{
    /// <summary>null: eski (mutlak yollu) günlük.</summary>
    public JournalRoots? Roots { get; private init; }
    public List<JournalEntry> Lines { get; } = new();
    readonly List<string> _legacyMissing = new();

    /// <summary>Bu makinede bulunamayan kökler (eski günlükte: bulunamayan satırların klasörleri).</summary>
    public IReadOnlyList<string> Unresolved => Roots?.Unresolved ?? _legacyMissing;

    public static JournalFile New(string journalPath, IEnumerable<string> paths, IEnumerable<string>? roots) =>
        new() { Roots = JournalRoots.Create(journalPath, paths, roots) };

    public string HeaderLine => JsonSerializer.Serialize(Roots!.Header);

    public static bool IsEmpty(string journalPath) => !File.Exists(journalPath) || new FileInfo(journalPath).Length == 0;

    public static JournalFile Load(string journalPath, Func<string, string?>? locate)
    {
        if (!File.Exists(journalPath)) return new JournalFile();
        JournalFile? jf = null;
        foreach (var l in File.ReadLines(journalPath))
        {
            if (l.Length == 0) continue;
            if (jf is null)
            {
                if (l.Contains("\"FormatVersion\"", StringComparison.Ordinal))
                {
                    JournalHeader? h = null;
                    try { h = JsonSerializer.Deserialize<JournalHeader>(l); } catch (JsonException) { }
                    // Başlık yarım: günlük eski biçim sanılmaz, hiçbir satır çözülmez.
                    if (h?.Roots is null || h.Roots.Count == 0) return new JournalFile { Roots = BrokenRoots(journalPath) };
                    jf = new JournalFile { Roots = JournalRoots.Resolve(journalPath, h, locate) };
                    continue;
                }
                jf = new JournalFile();
            }
            JournalEntry? e = null;
            try { e = JsonSerializer.Deserialize<JournalEntry>(l); } catch (JsonException) { }
            if (e is not null) jf.Add(e, journalPath);
        }
        return jf ?? new JournalFile();
    }

    static JournalRoots BrokenRoots(string journalPath) =>
        JournalRoots.Resolve(journalPath, new JournalHeader(JournalHeader.Current, [new JournalRoot("0", "")]), null);

    void Add(JournalEntry e, string journalPath)
    {
        e.RawSource = e.Source; e.RawTarget = e.Target; e.RawKeeper = e.Keeper;
        string? Dec(string? raw) =>
            string.IsNullOrEmpty(raw) ? raw : Roots is { } r ? r.Decode(raw) : JournalRoots.DecodeLegacy(raw, journalPath);
        var s = Dec(e.Source); var t = Dec(e.Target); var k = Dec(e.Keeper);
        e.Resolved = s is not null && t is not null && (e.Keeper is null || k is not null);
        if (e.Resolved)
        {
            e.Source = s!; e.Target = t!; e.Keeper = k;
            e.Relocated = Roots is { } r && (r.WasRelocated(e.RawSource) || r.WasRelocated(e.RawTarget) ||
                                             e.RawKeeper is not null && r.WasRelocated(e.RawKeeper));
        }
        else if (Roots is null)
        {
            var dir = LegacyDir(s is null ? e.Source : e.Target);
            if (!_legacyMissing.Contains(dir, StringComparer.OrdinalIgnoreCase)) _legacyMissing.Add(dir);
        }
        Lines.Add(e);
    }

    static string LegacyDir(string raw)
    {
        int i = raw.LastIndexOfAny(['\\', '/']);
        return i > 0 ? raw[..i] : raw;
    }

    /// <summary>Her dosyanın son durumu, plandaki sırasıyla; anahtar satırın diskteki yollarıdır.</summary>
    public List<JournalEntry> Final()
    {
        var last = new Dictionary<string, JournalEntry>(StringComparer.OrdinalIgnoreCase);
        var order = new List<string>();
        foreach (var e in Lines)
        {
            var key = e.RawSource + "|" + e.RawTarget;
            if (!last.ContainsKey(key)) order.Add(key);
            last[key] = e;
        }
        return order.Select(k => last[k]).ToList();
    }

    /// <summary>Satırın diske yazılacak hâli: okunmuş satırın yolları aynen, yeni satırınki kodlanmış.</summary>
    public string Serialize(JournalEntry e)
    {
        var o = e.Clone();
        o.Source = e.RawSource ?? Encode(e.Source);
        o.Target = e.RawTarget ?? Encode(e.Target);
        o.Keeper = e.Keeper is null ? null : e.RawKeeper ?? Encode(e.Keeper);
        return JsonSerializer.Serialize(o);
    }

    string Encode(string path) => path.Length == 0 || Roots is null ? path : Roots.Encode(path);
}
