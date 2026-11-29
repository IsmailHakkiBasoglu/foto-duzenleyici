using System.Text.Json;

namespace FotoDuzenleyici.Core;

/// <summary>Bir döndürme: <paramref name="Offset"/> yön değerinin dosyadaki konumu, <paramref name="Time"/> UTC.</summary>
public sealed record RotationEntry(string Path, long Offset, int From, int To, DateTime Time);

/// <param name="Skipped">"ad.jpg: neden" metinleri.</param>
public sealed record RotationUndoResult(int Undone, IReadOnlyList<string> Skipped);

/// <summary>
/// Görüntüleyicideki döndürmelerin günlüğü (<c>_Gunluk\Dondur-*.jsonl</c>, satır başına bir JSON). Geri Al satırları
/// sondan başa gezer; dosyanın yönü hâlâ günlükteki "to" ise "from" yazılır, değilse dosya atlanır.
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
        File.AppendAllText(journal, JsonSerializer.Serialize(e, Json) + "\n");
    }

    public static IReadOnlyList<RotationEntry> Read(string journal)
    {
        var list = new List<RotationEntry>();
        foreach (var line in File.ReadLines(journal))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            try
            {
                if (JsonSerializer.Deserialize<RotationEntry>(line, Json) is { Path: { Length: > 0 }, Offset: > 0 } e) list.Add(e);
            }
            catch (JsonException) { }
        }
        return list;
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
        foreach (var e in Read(journal).Reverse())
        {
            var name = Path.GetFileName(e.Path);
            if (!File.Exists(e.Path)) { skipped.Add($"{name}: artık yok"); continue; }
            var err = OrientationWriter.Write(e.Path, e.To, e.From);
            if (err is not null) { skipped.Add($"{name}: {err}"); continue; }
            undone++;
            reverse ??= FreePath(Path.GetDirectoryName(journal)!, now ?? DateTime.Now);
            try { Append(reverse, new RotationEntry(e.Path, e.Offset, e.To, e.From, DateTime.UtcNow)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { skipped.Add($"{name}: geri alındı ama günlüğe yazılamadı ({ex.Message})"); }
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
