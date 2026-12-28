namespace FotoDuzenleyici.Core;

/// <summary>Gelen kutusundaki bir medya dosyası: yol, boyut, son yazılma anı (UTC).</summary>
public sealed record InboxEntry(string Path, long Size, DateTime WrittenUtc);

/// <param name="Moved">Arşivin tarih klasörlerine yerleşen dosya.</param>
/// <param name="Duplicates">Arşivde zaten olduğu için _Tekrarlar'a giden dosya.</param>
/// <param name="Kept">Arşive kopyalanan ama çöpe gönderilemediği için gelen kutusunda da kalan dosya.</param>
/// <param name="Waiting">Kullanıcının yarım kalmış bir işine ait olduğu için dokunulmayan dosya.</param>
/// <param name="Journal">İş günlüğü; yapılacak bir şey yoksa null.</param>
public sealed record InboxResult(int Moved, int Duplicates, int Failed, int Kept, int Waiting, string? Journal, IReadOnlyList<string> Errors);

/// <summary>
/// Gelen kutusu klasörü: içine düşen fotoğraf ve videolar sormadan arşive yerleşir. Düzenle'nin motoru; arşiv de taranır
/// (kopyaları tanımak için) ama yalnız gelen kutusundaki dosyalara dokunulur.
/// </summary>
public static class Inbox
{
    /// <summary>Gelen kutusu işlerinin günlük adı: yarım kalanı kullanıcının Düzenle işinden ayırır.</summary>
    public const string JournalPrefix = "gelen";

    // PDF yok: İndirilenler'deki belgeler sormadan taşınmasın.
    static readonly HashSet<FileKind> Kinds = [FileKind.Photo, FileKind.Raw, FileKind.Video];

    /// <summary>
    /// Yerleşecek fotoğraf ve videolar, yola göre sıralı; taramayla aynı klasörlere girilir (bağlantılar izlenmez), gizli
    /// dosyalar ve inmekte olanlar alınmaz. Klasör yoksa boş.
    /// </summary>
    public static IReadOnlyList<InboxEntry> Snapshot(string folder)
    {
        if (!Directory.Exists(folder)) return [];
        var list = new List<InboxEntry>();
        foreach (var p in new Scanner(new ScanOptions { Roots = [folder], IncludedKinds = Kinds }).EnumerateFiles())
        {
            if (System.IO.Path.GetFileName(p).StartsWith('.')) continue;
            if (Read(p) is { } e) list.Add(e);
        }
        list.Sort((a, b) => string.CompareOrdinal(a.Path, b.Path));
        return list;
    }

    static InboxEntry? Read(string p)
    {
        try
        {
            var fi = new FileInfo(p);
            return fi.Exists && !fi.Attributes.HasFlag(FileAttributes.Hidden) ? new InboxEntry(p, fi.Length, fi.LastWriteTimeUtc) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Gelen kutusu arşivle aynı ya da biri öbürünün içindeyse açıklama (bağlantılar izlenir); uygunsa null.</summary>
    public static string? Problem(string inbox, string archive)
    {
        var (i, a) = (PathUtil.Physical(inbox), PathUtil.Physical(archive));
        if (PathUtil.IsUnder(i, a)) return "Gelen kutusu arşivin içinde olamaz; arşivin dışında bir klasör seç.";
        if (PathUtil.IsUnder(a, i)) return "Arşiv gelen kutusunun içinde olamaz; başka bir klasör seç.";
        return null;
    }

    /// <summary>Gelen kutusunu arşive yerleştirir: kopyala + doğrula, kaynak <paramref name="recycle"/> ile çöpe.</summary>
    /// <param name="settled">Yazılması bitmiş dosyalar (<see cref="Snapshot"/>): listede olmayan ya da bu arada değişen dosyaya dokunulmaz.</param>
    /// <param name="recycle">null → bu sistemin çöp kutusu.</param>
    /// <param name="stop">Kullanıcı kutuyu kapattı: kalan dosyalar bırakılır, yerleşenler sonuçta döner (geri alınabilsin).
    /// <paramref name="ct"/> ise pencere kapanırken: istisna atar, yarım günlüğü sonraki yerleştirme üstlenir.</param>
    public static InboxResult Place(string inbox, IReadOnlyList<InboxEntry> settled, PlanOptions opt, Action<string>? recycle,
        DateTime now, CancellationToken ct = default, CancellationToken stop = default)
    {
        // Bağlantı kurulumdan sonra değişmiş olabilir.
        if (Problem(inbox, opt.DestinationRoot) is { } problem) throw new InvalidOperationException(problem);
        var session = new OrganizeSession([inbox], opt);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(ct, stop);
        session.Scan(ct: either.Token);
        either.Token.ThrowIfCancellationRequested();
        var ready = settled.ToDictionary(e => PathUtil.Normalize(e.Path));
        var items = session.BuildPlan().Items
            .Where(i => i.Action is PlanAction.Move or PlanAction.Duplicate
                        && ready.TryGetValue(PathUtil.Normalize(i.File.Path), out var e) && Read(e.Path) == e)
            .ToList();
        var real = PhysicalFiles();
        var (others, lost) = TakeOverUnfinished(inbox, opt.DestinationRoot, real);
        int waiting = items.RemoveAll(i => others.Contains(real(i.File.Path))
            || lost.Any(l => (l.Size ?? i.File.Size) == i.File.Size && l.Name.Equals(i.File.FileName, StringComparison.OrdinalIgnoreCase)));
        if (items.Count == 0) return new InboxResult(0, 0, 0, 0, waiting, null, session.ScanErrors);
        // Tarama uzun sürer: bu arada çıkarılan ya da adı değişen arşivin yerine boş bir arşiv yaratılmaz.
        if (!Directory.Exists(opt.DestinationRoot)) throw new DirectoryNotFoundException("Arşiv bulunamadı: " + opt.DestinationRoot);
        var journal = Executor.NewJournalPath(opt.DestinationRoot, JournalPrefix, now);
        var r = new ExecuteResult();
        try
        {
            r = new Executor(journal, recycle, [inbox])
                .WithGuard(p => ready.TryGetValue(PathUtil.Normalize(p), out var e) && Read(e.Path) == e)
                .Run(items, recycleSource: true, ct: either.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested && !ct.IsCancellationRequested) { Executor.Abandon(journal); }
        var final = Executor.FinalStates(journal);
        var done = final.Where(e => e.State is "Copied" or "Recycled").ToList();
        int Placed(PlanAction a) => done.Count(e => e.Action == a.ToString());
        return new InboxResult(Placed(PlanAction.Move), Placed(PlanAction.Duplicate), final.Count(e => e.State == "Failed"),
            done.Count(e => e.Error?.StartsWith(Executor.KeptNote, StringComparison.Ordinal) == true), waiting, journal, r.Errors);
    }

    /// <summary>Masaüstü uygulamasının ayar dosyası.</summary>
    public static string SettingsPath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FotoDuzenleyici", "ayarlar.json");

    /// <summary>Geri alınan dosyalardan gelen kutusuna dönen var mı (bağlantılar izlenir).</summary>
    public static bool Returns(string inbox, IEnumerable<string> returning)
    {
        var real = PathUtil.Physical(inbox);
        return returning.Any(p => PathUtil.IsUnder(p, inbox) || PathUtil.IsUnder(PathUtil.Physical(p), real));
    }

    /// <summary>
    /// Komut satırından Geri Al: dosyalar gelen kutusuna dönecekse kutu ayar dosyasında kapatılır, yoksa uygulama
    /// açılınca yeniden yerleşirlerdi. Öbür ayarlara dokunulmaz.
    /// </summary>
    /// <returns>Kapatılan gelen kutusu; kapatılacak bir şey yoksa null.</returns>
    public static string? TurnOffFor(string settingsPath, IEnumerable<string> returning)
    {
        if (!File.Exists(settingsPath)) return null;
        System.Text.Json.Nodes.JsonObject? s;
        string? inbox;
        try
        {
            s = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(settingsPath)) as System.Text.Json.Nodes.JsonObject;
            inbox = (string?)s?["InboxFolder"];
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidOperationException) { return null; } // uygulama da okuyamaz
        if (s is null || string.IsNullOrEmpty(inbox) || !Returns(inbox, returning)) return null;
        s["InboxFolder"] = null;
        s["InboxArchive"] = null;
        var tmp = settingsPath + ".tmp";
        File.WriteAllText(tmp, s.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, settingsPath, overwrite: true);
        return inbox;
    }

    /// <summary>Dosyanın bağlantısız yolu (aynı klasöre iki yoldan bakılıyor olabilir); klasör başına bir kez çözülür.</summary>
    static Func<string, string> PhysicalFiles()
    {
        var dirs = new Dictionary<string, string>();
        return p =>
        {
            var full = PathUtil.Normalize(p);
            var dir = System.IO.Path.GetDirectoryName(full)!;
            if (!dirs.TryGetValue(dir, out var d)) dirs[dir] = d = PathUtil.Physical(dir);
            return System.IO.Path.Combine(d, System.IO.Path.GetFileName(full));
        };
    }

    /// <summary>
    /// Yarıda kesilmiş gelen kutusu işini bu yerleştirme üstlenir: eski günlük kapanır, sonra Devam et diye önerilmez.
    /// Kullanıcının kendi yarım işine dokunulmaz; dönen küme o işlerin bekleyen kaynakları.
    /// Kökü bulunamayanlar (disk başka yoldan bağlanmış olabilir) ad ve boyutla döner: aynısı gelen kutusundaysa bekler.
    /// </summary>
    static (HashSet<string> Paths, List<(string Name, long? Size)> Lost) TakeOverUnfinished(string inbox, string archive, Func<string, string> real)
    {
        var others = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lost = new List<(string Name, long? Size)>();
        foreach (var (journal, remaining) in Executor.FindUnfinished(archive))
        {
            var pending = Executor.Pending(journal);
            if (System.IO.Path.GetFileName(journal).StartsWith(JournalPrefix + "-", StringComparison.Ordinal)
                && pending.Count == remaining && pending.All(e => PathUtil.IsUnder(e.Source, inbox)))
                Executor.Abandon(journal);
            else
            {
                foreach (var e in pending) others.Add(real(e.Source));
                lost.AddRange(Executor.PendingNotFound(journal));
            }
        }
        return (others, lost);
    }
}
