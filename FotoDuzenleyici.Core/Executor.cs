using System.Text.Json;

namespace FotoDuzenleyici.Core;

public sealed class JournalEntry
{
    public string Source { get; set; } = "";
    public string Target { get; set; } = "";
    public string Action { get; set; } = "";
    public string Sha256 { get; set; } = "";
    /// <summary>
    /// Planned = işlem başında plana alındı; Started = bu dosyaya başlandı; Copied = hedefe kopyalandı ve doğrulandı;
    /// Recycled = kaynak Geri Dönüşüm Kutusu'na alındı; Failed = dokunulmadı; Skipped = yarım işlemden vazgeçildi.
    /// Bir dosya için birden çok satır olabilir, geçerli olan sonuncusudur.
    /// </summary>
    public string State { get; set; } = "";
    /// <summary>true ise kaynak Geri Dönüşüm Kutusu'na alınmaz (devam ederken de aynı seçim korunur).</summary>
    public bool KeepSource { get; set; }
    /// <summary>true ise kopyalanmaz, aynı diskte yeniden adlandırılarak taşınır (Temizle); son durum Moved.</summary>
    public bool Move { get; set; }
    /// <summary>Taşınan bir kopyanın korunan eşi: taşımadan hemen önce hâlâ yerinde mi diye bakılır.</summary>
    public string? Keeper { get; set; }
    public string? Error { get; set; }
    /// <summary>Hedefin yanındaki geçici kopyanın adı (Started satırında); eski günlükte yok.</summary>
    public string? Temp { get; set; }
    /// <summary>Plana alınırken kaynağın boyutu; eski günlükte yok. Kök başka yerde bulunduysa dosyanın o dosya olduğunu doğrular.</summary>
    public long? Size { get; set; }

    // Günlükteki hâli (kodlanmış ya da eski mutlak yol); yeniden yazılırken aynen kullanılır.
    [System.Text.Json.Serialization.JsonIgnore] internal string? RawSource { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] internal string? RawTarget { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] internal string? RawKeeper { get; set; }
    /// <summary>false: yolu bu makinede çözülemedi; satır işlenmez.</summary>
    [System.Text.Json.Serialization.JsonIgnore] internal bool Resolved { get; set; } = true;
    /// <summary>Kökü kullanıcının gösterdiği klasörde bulundu.</summary>
    [System.Text.Json.Serialization.JsonIgnore] internal bool Relocated { get; set; }

    internal JournalEntry Clone() => (JournalEntry)MemberwiseClone();
}

public sealed class ExecuteResult
{
    public int Done, Failed, Skipped;
    public List<string> Errors { get; } = new();
    /// <summary>Bu makinede bulunamayan köklerin günlükteki yolları; o köklerin satırları atlandı (Skipped).</summary>
    public List<string> NotFoundHere { get; } = new();
}

/// <summary>
/// Güvenli uygulama: kopyala → SHA-256 ile doğrula → zaman damgalarını doğrula → ancak sonra kaynağı
/// Geri Dönüşüm Kutusu'na al. Hedefte var olan hiçbir dosyanın üzerine yazmaz. Günlük (JSONL) tutar.
/// İşlem başında planın tamamı günlüğe yazılır; yarıda kalırsa <see cref="Resume"/> kaldığı yerden sürdürür.
/// </summary>
public sealed class Executor
{
    const string TempPrefix = ".fd-", TempSuffix = ".kopya_tmp";
    /// <summary>Uyarı: kopya tamam ama kaynak çöpe gidemedi (satır başarısız sayılmaz).</summary>
    public const string KeptNote = "Kopyalandı; kaynak çöpe gönderilemediği için yerinde bırakıldı: ";
    /// <summary>Uyarı: kaynak kopyalanırken değişti; arşivde önceki hâli var, yenisi yerinde duruyor.</summary>
    public const string ChangedNote = "Kopyalandı; kaynak bu arada değiştiği için yerinde bırakıldı";
    readonly string _journalPath;
    readonly Action<string> _recycle;
    readonly IEnumerable<string>? _roots;
    Func<string, string?>? _locate;

    /// <summary>
    /// Yarım kalmış kopya. Ad rastgeledir ve kopyalamadan önce Started satırıyla yazılır: günlükte adı olmayan dosya bu
    /// işin değildir, silinmez. Ad uygulamanın verdiği biçimde değilse (bozuk ya da elle değiştirilmiş günlük) de silinmez.
    /// </summary>
    static void DeleteTemp(JournalEntry e)
    {
        if (e.Temp is not { } name || !IsTempName(name)) return;
        var tmp = Path.Combine(Path.GetDirectoryName(e.Target)!, name);
        if (File.Exists(tmp)) File.Delete(tmp);
    }

    static bool IsTempName(string name) =>
        name.StartsWith(TempPrefix, StringComparison.Ordinal) && name.EndsWith(TempSuffix, StringComparison.Ordinal)
        && name.Length > TempPrefix.Length + TempSuffix.Length
        && Guid.TryParseExact(name[TempPrefix.Length..^TempSuffix.Length], "N", out _);

    /// <summary>Yeni işin günlüğü: aynı saniyede başka iş başladıysa ada sıra eklenir, iki iş tek günlükte birleşmez.</summary>
    public static string NewJournalPath(string archive, string prefix, DateTime now)
    {
        var stem = Path.Combine(archive, "_Gunluk", $"{prefix}-{now:yyyyMMdd-HHmmss}");
        var p = stem + ".jsonl";
        for (int i = 2; File.Exists(p); i++) p = $"{stem}-{i}.jsonl";
        return p;
    }

    /// <param name="recycle">Kaynağı kaldırma adımı; verilmezse bu sistemin çöp kutusu (testler başka klasör verir).</param>
    /// <param name="roots">Yeni günlüğün kökleri (Düzenle: kaynak klasörleri; Temizle: bütün kökler). Arşiv her zaman kök 0'dır.</param>
    public Executor(string journalPath, Action<string>? recycle = null, IEnumerable<string>? roots = null)
    {
        _journalPath = journalPath;
        _recycle = recycle ?? RecycleWith(RecycleBins.Current);
        _roots = roots;
    }

    /// <summary>Var olan günlüğün bu makinede bulunamayan kökü için sorulur (null: atlanır).</summary>
    /// <summary>Her dosyaya başlamadan sorulur; false → dokunulmaz (gelen kutusu: onaylanan sürüm mü).</summary>
    public Executor WithGuard(Func<string, bool> ready) { _ready = ready; return this; }
    Func<string, bool>? _ready;

    public Executor WithLocate(Func<string, string?> locate) { _locate = locate; return this; }

    /// <summary>
    /// Kutuya gönderen kaldırma adımı. Kutu dosyayı almazsa (çıkarılabilir diskte kutu yok, kutu kapalı) istisna:
    /// kaynak yerinde kalır, satır başarısız olur. Kalıcı silme hiçbir koşulda olmaz.
    /// </summary>
    public static Action<string> RecycleWith(IRecycleBin bin) => path =>
    {
        if (!bin.Send(path)) throw new IOException("Çöpe gönderilemedi; dosya yerinde: " + path);
    };

    /// <param name="move">true: kopyala-doğrula yerine aynı diskte yeniden adlandırarak taşı (Temizle).</param>
    public ExecuteResult Run(IEnumerable<PlanItem> items, bool recycleSource = true,
        IProgress<(int done, int total, string current)>? progress = null, CancellationToken ct = default, bool move = false)
    {
        var planned = items.Where(i => i.Action != PlanAction.AlreadyInPlace).Select(it => new JournalEntry
        {
            Source = it.File.Path, Target = it.TargetPath, Action = it.Action.ToString(),
            Sha256 = it.File.Sha256 ?? "", State = "Planned", KeepSource = !recycleSource, Move = move,
            Keeper = move ? it.DuplicateOf?.Path : null,
            Size = File.Exists(it.File.Path) ? new FileInfo(it.File.Path).Length : null,
        }).ToList();
        Directory.CreateDirectory(Path.GetDirectoryName(_journalPath)!);
        bool fresh = JournalFile.IsEmpty(_journalPath);
        var jf = fresh
            ? JournalFile.New(_journalPath, planned.SelectMany(p => new[] { p.Source, p.Target, p.Keeper }).OfType<string>(), _roots)
            : JournalFile.Load(_journalPath, _locate);
        using (var jw = OpenJournal())
        {
            if (fresh) jw.WriteLine(jf.HeaderLine);
            foreach (var p in planned) jw.WriteLine(jf.Serialize(p));
        }
        return Execute(planned, jf, progress, ct);
    }

    /// <summary>
    /// Günlükte henüz bitmemiş dosyaları işler; yeniden tarama ve hash gerekmez. Kökü bu makinede bulunamayan satırlar
    /// atlanır (<see cref="ExecuteResult.NotFoundHere"/>) ve bitmemiş kalır.
    /// </summary>
    public ExecuteResult Resume(IProgress<(int done, int total, string current)>? progress = null, CancellationToken ct = default)
    {
        var jf = JournalFile.Load(_journalPath, _locate);
        var final = jf.Final();
        var res = Execute(final.Where(e => e.Resolved && e.State is "Planned" or "Started").ToList(), jf, progress, ct);
        res.Skipped += final.Count(e => !e.Resolved && e.State is "Planned" or "Started");
        res.NotFoundHere.AddRange(jf.Unresolved);
        return res;
    }

    StreamWriter OpenJournal()
    {
        // Kesintide son satır yarım kalmışsa yeni satır ona yapışmasın.
        bool partial = false;
        if (File.Exists(_journalPath))
            using (var fs = new FileStream(_journalPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                if (fs.Length > 0) { fs.Seek(-1, SeekOrigin.End); partial = fs.ReadByte() != '\n'; }
        var w = new StreamWriter(_journalPath, append: true, new System.Text.UTF8Encoding(false)) { AutoFlush = true };
        if (partial) w.WriteLine();
        return w;
    }

    ExecuteResult Execute(List<JournalEntry> list, JournalFile jf, IProgress<(int done, int total, string current)>? progress, CancellationToken ct)
    {
        var res = new ExecuteResult();
        using var jw = OpenJournal();
        int n = 0;
        foreach (var p in list)
        {
            progress?.Report((n++, list.Count, Path.GetFileName(p.Source)));
            ct.ThrowIfCancellationRequested();
            var entry = p.Clone();
            entry.Error = null;
            try
            {
                // Kök kullanıcının gösterdiği klasörde: oradaki dosya plandaki dosya mı (yanlış kart / klasör).
                if (entry.Relocated && entry.Size is { } size && File.Exists(entry.Source) && !File.Exists(entry.Target)
                    && new FileInfo(entry.Source).Length != size)
                    throw new IOException("Kaynak beklenen dosya değil; dokunulmadı");
                // Hash'i başlamadan günlüğe yaz: kaynak Geri Dönüşüm Kutusu'na gidip satır yazılamazsa hedef yine doğrulanabilsin.
                // Taşımada içerik okunmaz: yeniden adlandırma içeriğe dokunmaz.
                if (!entry.Move && entry.Sha256.Length == 0 && File.Exists(p.Source)) entry.Sha256 = DuplicateFinder.Hash(p.Source);
                if (_ready?.Invoke(p.Source) == false) throw new IOException("Kaynak bu arada değişti; dokunulmadı");
                DeleteTemp(entry); // önceki turda kopyalama ortasında kesilmiş, kaynak hâlâ yerinde
                entry.Temp = entry.Move ? null : $"{TempPrefix}{Guid.NewGuid():N}{TempSuffix}";
                entry.State = "Started";
                jw.WriteLine(jf.Serialize(entry));
                Process(entry);
                res.Done++;
                if (entry.State == "Copied" && entry.Error is not null) res.Errors.Add($"{p.Source}: {entry.Error}");
            }
            catch (Exception ex)
            {
                entry.Error = ex.Message; entry.State = "Failed";
                res.Failed++; res.Errors.Add($"{p.Source}: {ex.Message}");
            }
            jw.WriteLine(jf.Serialize(entry));
        }
        return res;
    }

    /// <summary>Tek dosya. Önceki bir turda yarıda kalmışsa oradan tamamlar; State'i sonuca göre ayarlar.</summary>
    void Process(JournalEntry e)
    {
        if (e.Move) { ProcessMove(e); return; }
        var tmp = Path.Combine(Path.GetDirectoryName(e.Target)!, e.Temp!);
        bool changed;

        if (File.Exists(e.Target))
        {
            // Hedefe yerleşmiş ama sonucu yazılamamış olabilir: içerik aynıysa kopyalama bitmiştir.
            if (e.Sha256.Length == 0 || DuplicateFinder.Hash(e.Target) != e.Sha256)
                throw new IOException("Hedef zaten var, üzerine yazılmaz");
            if (!File.Exists(e.Source)) { e.State = "Recycled"; return; }
            changed = !e.KeepSource && DuplicateFinder.Hash(e.Source) != e.Sha256;
        }
        else
        {
            if (!File.Exists(e.Source)) throw new FileNotFoundException("Kaynak yok");
            Directory.CreateDirectory(Path.GetDirectoryName(e.Target)!);

            var srcInfo = new FileInfo(e.Source);
            var (length, written) = (srcInfo.Length, srcInfo.LastWriteTimeUtc); // kopyalamadan önceki hâli
            File.Copy(e.Source, tmp, overwrite: false);

            // Doğrulama: boyut + tam hash
            var dstHash = DuplicateFinder.Hash(tmp);
            if (new FileInfo(tmp).Length != srcInfo.Length || e.Sha256 != dstHash)
            {
                File.Delete(tmp);
                throw new IOException("Doğrulama başarısız (hash uyuşmadı)");
            }
            // Zaman damgalarını kaynakla eşitle ve doğrula
            File.SetCreationTime(tmp, srcInfo.CreationTime);
            File.SetLastWriteTime(tmp, srcInfo.LastWriteTime);
            File.Move(tmp, e.Target);
            var dstInfo = new FileInfo(e.Target);
            if (dstInfo.LastWriteTime != srcInfo.LastWriteTime || dstInfo.CreationTime != srcInfo.CreationTime)
                throw new IOException("Zaman damgası korunamadı; kaynak silinmedi");
            var after = new FileInfo(e.Source);
            changed = after.Exists && (after.Length != length || after.LastWriteTimeUtc != written);
        }

        e.State = "Copied";
        if (!e.KeepSource && changed)
        {
            // Çöpe gidecek olan artık arşivlenen içerik değil: yeni hâli yerinde kalır.
            e.KeepSource = true;
            e.Error = ChangedNote;
            return;
        }
        if (!e.KeepSource)
        {
            try { _recycle(e.Source); }
            catch (Exception ex)
            {
                // Kopya doğrulandı, iş yapıldı; kaynak çöpe gidemedi (ör. kutusu olmayan SD kart): yerinde bırakılır.
                // KeepSource günlüğe yazılır, devamda yeniden denenmez. Geri Al bu satırda kaynağa dokunmaz.
                e.KeepSource = true;
                e.Error = KeptNote + ex.Message;
                return;
            }
            e.State = "Recycled";
        }
    }

    /// <summary>Taşıma: hedefe yazılmaz, yalnız aynı sürücüde yeniden adlandırılır. Yarıda kalmışsa tamamlanmış sayılır.</summary>
    static void ProcessMove(JournalEntry e)
    {
        if (!File.Exists(e.Source) && File.Exists(e.Target)) { e.State = "Moved"; return; } // önceki turda taşınmış
        // Yarım iş sürdürülürken: dosya bu arada değiştirilmiş ya da kök yanlış klasör olabilir.
        if (e.Size is { } size && File.Exists(e.Source) && new FileInfo(e.Source).Length != size)
            throw new IOException("Kaynak beklenen dosya değil; taşınmadı");
        // Plan ile uygulama arasında korunan kopya kaybolduysa ya da değiştiyse son kopya ayıklanmasın.
        if (!string.IsNullOrEmpty(e.Keeper))
        {
            if (!File.Exists(e.Keeper)) throw new IOException("Korunan kopya artık yok; taşınmadı: " + e.Keeper);
            if (File.Exists(e.Source) && new FileInfo(e.Keeper).Length != new FileInfo(e.Source).Length)
                throw new IOException("Korunan kopya değişmiş; taşınmadı: " + e.Keeper);
        }
        if (File.Exists(e.Target)) throw new IOException("Hedef zaten var, üzerine yazılmaz");
        if (!File.Exists(e.Source)) throw new FileNotFoundException("Kaynak yok");
        // Unix'te File.Move diskler arasında sessizce kopyalayıp siler; doğrulamasız kopya olmasın.
        if (!Volumes.SameVolume(e.Source, e.Target))
            throw new IOException("Farklı disk; taşıma yapılmaz");
        Directory.CreateDirectory(Path.GetDirectoryName(e.Target)!);
        File.Move(e.Source, e.Target, overwrite: false);
        e.State = "Moved";
    }

    /// <summary>
    /// Geri alma: hedefteki dosyayı doğrulayarak eski yerine kopyalar, ancak sonra hedefi Geri Dönüşüm Kutusu'na alır.
    /// Eski yerde başka bir dosya varsa dokunmaz.
    /// </summary>
    public static ExecuteResult Undo(string journalPath, IProgress<(int done, int total, string current)>? progress = null,
        CancellationToken ct = default, Action<string>? recycle = null, Func<string, string?>? locate = null)
    {
        recycle ??= RecycleWith(RecycleBins.Current);
        if (!File.Exists(journalPath)) return new ExecuteResult(); // tam geri alınmış temizliğin günlüğü silinmiştir
        var jf = JournalFile.Load(journalPath, locate);
        var final = jf.Final();
        var all = final.Where(e => e.Resolved).ToList();
        // Taşıma bitmiş ama "Moved" satırı yazılamadan süreç durmuşsa (Planned/Started, kaynak yok, hedef var) o da geri alınır.
        var entries = all.Where(e => e.State is "Copied" or "Recycled" or "Moved" ||
            (e.Move && e.State is "Planned" or "Started" or Unverified && !File.Exists(e.Source) && File.Exists(e.Target)) ||
            // Kopya yerleşmiş, kaynak çöpe gitmiş ama sonucu yazılamamış; içerik aşağıda SHA-256 ile doğrulanır.
            (!e.Move && e.State is "Started" or Unverified && e.Sha256.Length > 0 && !File.Exists(e.Source) && File.Exists(e.Target))).ToList();
        var res = new ExecuteResult(); int n = 0;
        res.NotFoundHere.AddRange(jf.Unresolved);
        res.Skipped += final.Count(e => !e.Resolved && e.State is "Copied" or "Recycled" or "Moved" or Unverified);
        // Yarım satır geri alınınca kapanır: sonra Devam et onu yeniden taşımasın.
        void Close(JournalEntry e)
        {
            if (e.State is not ("Planned" or "Started")) return;
            var closed = e.Clone();
            closed.State = "Skipped";
            using var jw = new Executor(journalPath).OpenJournal();
            jw.WriteLine(jf.Serialize(closed));
        }
        foreach (var e in entries)
        {
            ct.ThrowIfCancellationRequested();
            progress?.Report((n++, entries.Count, Path.GetFileName(e.Target)));
            try
            {
                if (!File.Exists(e.Target)) { res.Skipped++; continue; }
                if (File.Exists(e.Source)) { res.Skipped++; continue; }
                // Kök başka yerde bulunduysa (kullanıcı gösterdi) dosya o dosya mı: boyut tutmalı.
                if (e.Relocated && e.Size is { } size && new FileInfo(e.Target).Length != size)
                    throw new IOException("beklenen dosya değil; dokunulmadı");
                if (e.Move)
                {
                    // Taşınmıştı: aynı diskte geri adlandır; Geri Dönüşüm Kutusu kullanılmaz.
                    Directory.CreateDirectory(Path.GetDirectoryName(e.Source)!);
                    File.Move(e.Target, e.Source, overwrite: false);
                    Close(e);
                    res.Done++;
                    continue;
                }
                var t = new FileInfo(e.Target);
                Directory.CreateDirectory(Path.GetDirectoryName(e.Source)!);
                var tmp = Path.Combine(Path.GetDirectoryName(e.Source)!, $".fd-{Guid.NewGuid():N}.geri_tmp");
                File.Copy(e.Target, tmp, false);
                if (DuplicateFinder.Hash(tmp) != e.Sha256) { File.Delete(tmp); throw new IOException("Doğrulama başarısız"); }
                File.SetCreationTime(tmp, t.CreationTime); File.SetLastWriteTime(tmp, t.LastWriteTime);
                File.Move(tmp, e.Source);
                Close(e);
                recycle(e.Target);
                res.Done++;
            }
            catch (Exception ex) { res.Failed++; res.Errors.Add($"{e.Target}: {ex.Message}"); }
        }
        RemoveLeftovers(journalPath, all, entries, res, keepJournal: all.Count != final.Count);
        return res;
    }

    /// <summary>
    /// Geri alma sonrası bu işin boş kalan hedef klasörlerini kaldırır; içinde bir şey kalan klasöre dokunulmaz.
    /// Temizle'de her şey döndüyse günlük de silinir, böylece <c>_Ayiklananlar</c> kalmaz. Düzenle'de arşiv klasörü ve
    /// günlüğü kalır. Burada çıkan hata geri almayı bozmaz: en kötü boş bir klasör kalır.
    /// </summary>
    static void RemoveLeftovers(string journalPath, List<JournalEntry> all, List<JournalEntry> undone, ExecuteResult res, bool keepJournal)
    {
        var journalDir = Path.GetDirectoryName(Path.GetFullPath(journalPath))!;
        var journalRoot = Path.GetDirectoryName(journalDir);
        if (journalRoot is null) return;

        foreach (var dir in undone.Select(e => Path.GetDirectoryName(Path.GetFullPath(e.Target))!)
                     .Distinct(StringComparer.OrdinalIgnoreCase))
            PruneEmpty(dir, RejectsParent(dir) ?? journalRoot);

        var parent = RejectsParent(journalDir);
        if (parent is null || keepJournal || res.Failed > 0 || all.Any(e => File.Exists(e.Target))) return;
        try { File.Delete(journalPath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; }
        PruneEmpty(journalDir, parent);
    }

    /// <summary><c>_Ayiklananlar</c> klasörünün içindeyse onun üst klasörü: temizlik buradan yukarı çıkmaz.</summary>
    static string? RejectsParent(string dir)
    {
        for (var d = dir; d is not null; d = Path.GetDirectoryName(d))
            if (Path.GetFileName(d).Equals(CleanSession.RejectsFolder, StringComparison.OrdinalIgnoreCase))
                return Path.GetDirectoryName(d);
        return null;
    }

    /// <summary>Boş klasörleri yukarı doğru siler; <paramref name="stop"/> ve üstüne çıkmaz, ilk dolu klasörde durur.</summary>
    static void PruneEmpty(string dir, string stop)
    {
        var prefix = Path.EndsInDirectorySeparator(stop) ? stop : stop + Path.DirectorySeparatorChar;
        for (var d = dir; d is not null && d.StartsWith(prefix, StringComparison.OrdinalIgnoreCase); d = Path.GetDirectoryName(d))
        {
            try
            {
                if (!Directory.Exists(d)) continue;
                if (Directory.EnumerateFileSystemEntries(d).Any()) return;
                Directory.Delete(d);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; }
        }
    }

    /// <summary>
    /// Günlüğün bu makinede çözülebilen satırları. Elektrik kesintisinde yarım kalmış satır atlanır; başlığı yarım
    /// günlükte hiç satır yoktur.
    /// </summary>
    public static List<JournalEntry> ReadJournal(string path, Func<string, string?>? locate = null) =>
        JournalFile.Load(path, locate).Lines.Where(e => e.Resolved).ToList();

    /// <summary>Her dosyanın son durumu, plandaki sırasıyla (yalnız bu makinede çözülebilenler).</summary>
    public static List<JournalEntry> FinalStates(string path, Func<string, string?>? locate = null) =>
        JournalFile.Load(path, locate).Final().Where(e => e.Resolved).ToList();

    /// <summary>Plana alınmış ama sonucu yazılmamış dosyalar.</summary>
    public static List<JournalEntry> Pending(string path, Func<string, string?>? locate = null) =>
        FinalStates(path, locate).Where(e => e.State is "Planned" or "Started").ToList();

    /// <summary>
    /// Günlükteki yerinde bulunamayan bekleyen dosyaların adı ve boyutu (eski günlükte boyut yok: null). Kökü çözülmüş
    /// görünen satıra da bakılır: eski günlükteki mutlak yol, diski takılı olmasa da çözülmüş sayılır.
    /// </summary>
    internal static List<(string Name, long? Size)> PendingNotFound(string path) =>
        JournalFile.Load(path, null).Final().Where(e => e.State is "Planned" or "Started" && (!e.Resolved || !File.Exists(e.Source)))
            .Select(e => (JournalRoots.NameOf(e.Source), e.Size)).ToList();

    /// <summary>Günlüğün bu makinede bulunamayan kökleri (soru sorulmadan).</summary>
    public static IReadOnlyList<string> UnresolvedRoots(string journalPath) => JournalFile.Load(journalPath, null).Askable;

    /// <summary>Hedefin _Gunluk klasöründe bitmemiş dosyası olan günlükler.</summary>
    public static List<(string Journal, int Remaining)> FindUnfinished(string destinationRoot, Func<string, string?>? locate = null) =>
        FindUnfinishedIn(Path.Combine(destinationRoot, "_Gunluk"), locate);

    /// <summary>
    /// Verilen günlük klasöründe bitmemiş dosyası olan günlükler (Temizle: <c>_Ayiklananlar\_Gunluk</c>). Kökü bu
    /// makinede bulunamayan satırlar da sayılır: iş görünsün, devam ederken kök sorulsun.
    /// </summary>
    public static List<(string Journal, int Remaining)> FindUnfinishedIn(string dir, Func<string, string?>? locate = null)
    {
        if (!Directory.Exists(dir)) return new();
        return Directory.GetFiles(dir, "*.jsonl").OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .Select(f => (f, JournalFile.Load(f, locate).Final().Count(e => e.State is "Planned" or "Started")))
            .Where(x => x.Item2 > 0).ToList();
    }

    /// <summary>
    /// Vazgeçildi ama diski takılı olmadığı için taşınıp taşınmadığı bilinmiyor: iş yarım sayılmaz, disk gelince Geri Al
    /// yine de doğrulayıp geri getirir.
    /// </summary>
    const string Unverified = "Unverified";

    /// <summary>
    /// Vazgeçilen satırın gerçek durumu: süreç, dosya yerleştikten sonra ama sonucu yazılmadan durduysa iş bitmiştir;
    /// Skipped yazılırsa Geri Al o dosyayı bir daha bulamazdı.
    /// </summary>
    static string Settled(JournalEntry e)
    {
        if (!File.Exists(e.Target)) return "Skipped";
        if (e.Move) return File.Exists(e.Source) ? "Skipped" : "Moved";
        if (e.State != "Started" || e.Sha256.Length == 0 || DuplicateFinder.Hash(e.Target) != e.Sha256) return "Skipped";
        return File.Exists(e.Source) ? "Copied" : "Recycled";
    }

    /// <summary>
    /// Yarım işlemden vazgeç: kalan dosyalar Skipped olarak işaretlenir, dosyalara dokunulmaz. Kökü bu makinede
    /// bulunamayan satırlar da işaretlenir (yolları günlükteki gibi yazılır); Started olanı
    /// <see cref="Unverified"/> olur.
    /// </summary>
    public static void Abandon(string journalPath, Func<string, string?>? locate = null)
    {
        var jf = JournalFile.Load(journalPath, locate);
        var pending = jf.Final().Where(e => e.State is "Planned" or "Started").ToList();
        if (pending.Count == 0) return;
        using var jw = new Executor(journalPath).OpenJournal();
        foreach (var e in pending)
        {
            if (e.Resolved) DeleteTemp(e);
            e.State = e.Resolved ? Settled(e) : e.State == "Started" ? Unverified : "Skipped"; jw.WriteLine(jf.Serialize(e));
        }
    }
}
