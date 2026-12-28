using System.Text.Json;

namespace FotoDuzenleyici.Core;

/// <summary>Bir döndürme: <paramref name="Offset"/> yön değerinin dosyadaki konumu, <paramref name="Time"/> UTC.</summary>
/// <param name="Cancelled">true: aynı dosyanın bir önceki satırı uygulanamadı, yok sayılır.</param>
public sealed record RotationEntry(string Path, long Offset, int From, int To, DateTime Time, bool Cancelled = false);

/// <param name="Skipped">"ad.jpg: neden" metinleri.</param>
public sealed record RotationUndoResult(int Undone, IReadOnlyList<string> Skipped);

/// <summary>
/// Görüntüleyicideki döndürmelerin günlüğü (<c>_Gunluk\Dondur-*.jsonl</c>, satır başına bir JSON). Geri Al satırları
/// sondan başa gezer; dosyanın yönü hâlâ günlükteki "to" ise "from" yazılır, değilse dosya atlanır.
/// Yol, günlüğün arşivine göre göreli ve <c>/</c> ile yazılır (arşiv başka makinede, başka yolda da çalışsın);
/// eski satırlardaki mutlak yollar da okunur. Satır dosyaya yazmadan önce eklenir;
/// yazılamayan döndürmenin satırı <see cref="Write"/> ile iptal edilir. Bellekteki <see cref="RotationEntry.Path"/> mutlaktır.
/// </summary>
public static class RotationJournal
{
    public const string Prefix = "Dondur-";
    const string Folder = "_Gunluk";

    static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static string NewPath(string root, DateTime now) =>
        Path.Combine(root, Folder, $"{Prefix}{now:yyyyMMdd-HHmmss}.jsonl");

    public static void Append(string journal, RotationEntry e)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(journal)!);
        var home = JournalRoots.HomeOf(journal);
        var stored = PathUtil.IsUnder(e.Path, home)
            ? Path.GetRelativePath(home, Path.GetFullPath(e.Path)).Replace(Path.DirectorySeparatorChar, '/')
            : e.Path;
        File.AppendAllText(journal, JsonSerializer.Serialize(e with { Path = stored }, Json) + "\n");
    }

    /// <summary>
    /// Önce günlük, sonra dosya. Dosya yazılamazsa satır iptal edilir: yoksa aynı döndürme sonradan başka programda
    /// yapılınca Geri Al onu bozardı. Günlük yazılamazsa istisna atar, dosyaya dokunulmaz.
    /// </summary>
    /// <returns>null: döndürüldü; değilse neden döndürülmediği.</returns>
    public static string? Write(string journal, RotationEntry e)
    {
        Append(journal, e);
        var err = OrientationWriter.Write(e.Path, e.From, e.To);
        if (err is null || OrientationWriter.Check(e.Path) is { Ok: true } c && c.Current == e.To) return err;
        try { Append(journal, e with { Cancelled = true }); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return err;
    }

    /// <summary>Günlük satırları; yolu bu makinede çözülemeyen satır günlükteki yoluyla döner (Geri Al onu atlar).</summary>
    public static IReadOnlyList<RotationEntry> Read(string journal) =>
        Lines(journal).Select(x => x.Path is null ? x.Line : x.Line with { Path = x.Path }).ToList();

    /// <summary>Satır ve bu makinedeki mutlak yolu (çözülemediyse null).</summary>
    static List<(RotationEntry Line, string? Path)> Lines(string journal)
    {
        var list = new List<(RotationEntry, string?)>();
        foreach (var line in File.ReadLines(journal))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            try
            {
                if (JsonSerializer.Deserialize<RotationEntry>(line, Json) is { Path: { Length: > 0 }, Offset: > 0 } e)
                {
                    if (!e.Cancelled) list.Add((e, Resolve(journal, e.Path)));
                    else if (list.FindLastIndex(x => x.Item1.Path == e.Path) is >= 0 and var i) list.RemoveAt(i);
                }
            }
            catch (JsonException) { }
        }
        return list;
    }

    static string? Resolve(string journal, string stored)
    {
        bool absolute = stored.StartsWith('/') || stored.StartsWith('\\') || stored.Length >= 2 && stored[1] == ':';
        if (absolute) return JournalRoots.DecodeLegacy(stored, journal);
        var home = JournalRoots.HomeOf(journal);
        var full = Path.GetFullPath(Path.Combine([home, .. stored.Split('/', StringSplitOptions.RemoveEmptyEntries)]));
        return PathUtil.IsUnder(full, home) ? full : null;
    }

    /// <summary>Adı "Dondur-" ile başlar ve en az bir geçerli döndürme satırı vardır.</summary>
    public static bool IsRotationJournal(string path)
    {
        if (!Path.GetFileName(path).StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return false;
        try { return File.Exists(path) && Read(path).Count > 0; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    public static IEnumerable<string> FindJournals(string dir)
    {
        if (!Directory.Exists(dir)) return [];
        return Directory.GetFiles(dir, Prefix + "*.jsonl").Where(IsRotationJournal)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// Satırları sondan başa geri alır. Geri alınanlar aynı klasörde yeni bir döndürme günlüğüne (ters yönde, şimdiki
    /// zamanla) yazılır: Yedekle dosya tarihi değişmediği hâlde geri almayı görür, yeni günlük de geri alınabilir.
    /// </summary>
    public static RotationUndoResult Undo(string journal, DateTime? now = null)
    {
        int undone = 0;
        var skipped = new List<string>();
        string? reverse = null;
        foreach (var (line, path) in Lines(journal).AsEnumerable().Reverse())
        {
            if (path is null)
            {
                var raw = line.Path.TrimEnd('/', '\\');
                skipped.Add($"{raw[(raw.LastIndexOfAny(['/', '\\']) + 1)..]}: bu makinede bulunamadı");
                continue;
            }
            var e = line with { Path = path };
            var name = Path.GetFileName(e.Path);
            if (!File.Exists(e.Path)) { skipped.Add($"{name}: artık yok"); continue; }
            if (OrientationWriter.Check(e.Path) is var c && (!c.Ok || c.Current != e.To))
            {
                skipped.Add($"{name}: {(c.Ok ? $"yönü sonradan değişmiş ({c.Current}, beklenen {e.To})" : c.Reason)}");
                continue;
            }
            reverse ??= FreePath(Path.GetDirectoryName(journal)!, now ?? DateTime.Now);
            string? err;
            try { err = Write(reverse, new RotationEntry(e.Path, e.Offset, e.To, e.From, DateTime.UtcNow)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { skipped.Add($"{name}: günlüğe yazılamadığı için geri alınmadı ({ex.Message})"); continue; }
            if (err is not null) { skipped.Add($"{name}: {err}"); continue; }
            undone++;
        }
        return new RotationUndoResult(undone, skipped);
    }

    /// <summary>Klasörde boş bir "Dondur-yyyyMMdd-HHmmss[-n].jsonl" adı.</summary>
    static string FreePath(string dir, DateTime now)
    {
        var path = Path.Combine(dir, $"{Prefix}{now:yyyyMMdd-HHmmss}.jsonl");
        for (int i = 2; File.Exists(path); i++) path = Path.Combine(dir, $"{Prefix}{now:yyyyMMdd-HHmmss}-{i}.jsonl");
        return path;
    }
}
