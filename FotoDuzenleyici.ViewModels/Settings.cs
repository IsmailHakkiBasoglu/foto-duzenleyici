using System.Text.Json;

namespace FotoDuzenleyici.ViewModels;

/// <param name="Priority">Temizle: kopyalarda öncelikli klasörler. Düzenle'de null.</param>
public sealed record RecentPair(List<string> Sources, string Archive, DateTime Used, List<string>? Priority = null);

/// <summary>Son yedekleme: hangi arşiv hangi klasöre, tekrarlar dahil mi.</summary>
public sealed record BackupPair(string Archive, string Backup, bool IncludeDuplicates, DateTime Used);

/// <summary>Uygulama ayarları: son kullanılan klasörler, düzen seçenekleri, tema, Geri Dönüşüm seçimi.</summary>
public sealed class AppSettings
{
    public const int MaxRecent = 5;

    public List<RecentPair> Recent { get; set; } = new();
    /// <summary>Son temizlenen klasörler (Archive boş, öncelikli klasörler Priority'de).</summary>
    public List<RecentPair> RecentClean { get; set; } = new();
    public BackupPair? LastBackup { get; set; }
    /// <summary>Zaman çizelgesinde son seçilen klasör.</summary>
    public string? LastTimelineFolder { get; set; }
    /// <summary>Ay görünümünde son seçilen görünüm: Grid | Calendar.</summary>
    public string MonthView { get; set; } = "Grid";
    /// <summary>Zaman çizelgesi: "Gallery" (sürekli galeri) ya da "Table".</summary>
    public string TimelineView { get; set; } = "Gallery";
    /// <summary>Görüntüleyicide bilgi paneli açık.</summary>
    public bool ViewerInfoOpen { get; set; } = true;
    /// <summary>Galeride seri çekimler tek karoda toplanır.</summary>
    public bool GalleryStackBursts { get; set; } = true;
    public SourceFolderMode SourceFolder { get; set; } = SourceFolderMode.None;
    public bool RenameWithDate { get; set; }
    public bool AppendSourceToName { get; set; }
    public bool SeparateRawFolder { get; set; } = true;
    /// <summary>Sistem | Açık | Koyu</summary>
    public string Theme { get; set; } = "Sistem";
    public bool RecycleSource { get; set; } = true;
    /// <summary>Taramada benzer fotoğrafları ara (küçültülmüş kopya, seri çekim).</summary>
    public bool FindSimilar { get; set; } = true;
    /// <summary>Taramada bulanık / karanlık kareleri işaretle.</summary>
    public bool MarkFlawed { get; set; } = true;
    /// <summary>Gelen kutusu: uygulama açıkken içine düşen fotoğraf ve videolar <see cref="InboxArchive"/>'e yerleşir. null → kapalı.</summary>
    public string? InboxFolder { get; set; }
    public string? InboxArchive { get; set; }

    /// <summary>Çifti başa ekler. Aynı kaynak kümesi + arşiv (sıra, sondaki ayıraç ve harf büyüklüğü fark etmez) tek kayıttır.</summary>
    public void AddRecent(IEnumerable<string> sources, string archive, DateTime now)
    {
        var list = sources.ToList();
        var key = Key(list, archive);
        Recent.RemoveAll(r => Key(r.Sources, r.Archive) == key);
        Recent.Insert(0, new RecentPair(list, archive, now));
        if (Recent.Count > MaxRecent) Recent.RemoveRange(MaxRecent, Recent.Count - MaxRecent);
    }

    /// <summary>Temizle: klasör kümesi + öncelikli klasörler başa eklenir; aynı küme tek kayıttır.</summary>
    public void AddRecentClean(IEnumerable<string> sources, IEnumerable<string> priority, DateTime now)
    {
        var list = sources.ToList();
        var pri = priority.ToList();
        var key = Key(list, "");
        RecentClean.RemoveAll(r => Key(r.Sources, "") == key);
        RecentClean.Insert(0, new RecentPair(list, "", now, pri));
        if (RecentClean.Count > MaxRecent) RecentClean.RemoveRange(MaxRecent, RecentClean.Count - MaxRecent);
    }

    static string Key(IEnumerable<string> sources, string archive) =>
        string.Join("|", sources.Select(Norm).OrderBy(s => s, StringComparer.Ordinal)) + ">" + Norm(archive);

    static string Norm(string p) => p.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).ToUpperInvariant();
}

/// <summary>Ayarlar bir JSON dosyasında; kayıt atomiktir (.tmp üzerinden).</summary>
public sealed class JsonSettingsStore : ISettingsStore
{
    readonly string _path;
    /// <summary>Bu uygulamanın bildiği gelen kutusu: ilk okunan ya da son kaydedilen.</summary>
    string? _inbox;
    public JsonSettingsStore(string path) => _path = path;

    public static string DefaultPath => Inbox.SettingsPath;

    public bool LoadFailed { get; private set; }

    public AppSettings Load()
    {
        LoadFailed = false;
        try
        {
            if (!File.Exists(_path)) return new AppSettings();
            var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path)) ?? throw new JsonException("boş");
            s.Recent ??= new();
            s.Recent.RemoveAll(r => r is null || r.Sources is null || r.Archive is null);
            s.RecentClean ??= new();
            s.RecentClean.RemoveAll(r => r is null || r.Sources is null);
            if (s.LastBackup is not null && (s.LastBackup.Archive is null || s.LastBackup.Backup is null)) s.LastBackup = null;
            s.Theme ??= "Sistem";
            _inbox ??= s.InboxFolder;
            return s;
        }
        catch (Exception) { LoadFailed = true; return new AppSettings(); }
    }

    /// <summary>
    /// Uygulama açıkken komut satırından Geri Al kutuyu dosyada kapattıysa (<see cref="Inbox.TurnOffFor"/>) ilgisiz bir
    /// ayar kaydı onu yeniden açmaz; <paramref name="s"/> de kapatılır.
    /// </summary>
    public void Save(AppSettings s)
    {
        if (_inbox is not null && s.InboxFolder == _inbox && ClosedOnDisk()) (s.InboxFolder, s.InboxArchive) = (null, null);
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, _path, overwrite: true);
        _inbox = s.InboxFolder;
    }

    bool ClosedOnDisk()
    {
        try { return File.Exists(_path) && JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path)) is { InboxFolder: null }; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return false; }
    }
}
