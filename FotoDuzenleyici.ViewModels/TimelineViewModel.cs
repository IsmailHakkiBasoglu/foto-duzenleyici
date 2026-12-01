using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FotoDuzenleyici.ViewModels;

/// <summary>
/// Zaman çizelgesi: seçilen klasördeki dosyalar yıl × ay tablosunda. Salt okunur; gezinmeyi kilitlemez,
/// sayfadan çıkışta ve pencere kapanışında sayım sessizce durur.
/// </summary>
/// <summary>Zaman çizelgesinin görünümü: sürekli galeri ya da yıl × ay tablosu.</summary>
public enum TimelineViewKind { Gallery, Table }

public sealed partial class TimelineViewModel : ObservableObject, ILongRunningPage, ILeaveGuard
{
    readonly Services _s;
    readonly AppSettings _settings;
    CancellationTokenSource? _cts;
    int _generation;
    bool _quietMethod;
    TimelineMethod? _defaultMethod;

    /// <param name="startFolder">Sağ tıkla açılmış klasör; yoksa son zaman çizelgesi klasörü, o da yoksa son arşiv.</param>
    /// <param name="catalogs">Oturum kataloğu deposu (kabuktan); null → bu sayfaya özel.</param>
    public TimelineViewModel(Services s, AppSettings settings, string? startFolder = null, CatalogStore? catalogs = null)
    {
        _s = s;
        _settings = settings;
        Catalogs = catalogs ?? new CatalogStore();
        view = Enum.TryParse<TimelineViewKind>(settings.TimelineView, out var v) ? v : TimelineViewKind.Gallery;
        stackBursts = settings.GalleryStackBursts;
        folder = new[] { startFolder, settings.LastTimelineFolder, settings.Recent.FirstOrDefault()?.Archive }
            .FirstOrDefault(f => !string.IsNullOrWhiteSpace(f) && Directory.Exists(f));
        if (folder is not null)
        {
            _defaultMethod = Timeline.DefaultMethod(folder);
            method = _defaultMethod.Value;
        }
    }

    public CatalogStore Catalogs { get; }

    /// <summary>Okunmuş katalog (galeri ve ay görünümü bunu kullanır); klasör adlarından hızlı tablo sayımında null.</summary>
    public MediaCatalog? Catalog { get; private set; }

    /// <summary>Katalog değişti (okundu, tazelendi, atılanlar düşüldü): galeri yeniden kurulsun.</summary>
    public event Action? CatalogChanged;

    [ObservableProperty] private TimelineViewKind view;

    /// <summary>Sürekli galeri: katalog ya da süzgeç değişince yeniden kurulur; katalog yokken null.</summary>
    [ObservableProperty] private GalleryViewModel? gallery;

    void RebuildGallery()
    {
        if (Catalog is null) { Gallery = null; return; }
        var g = GalleryViewModel.Build(Catalog, Filter, _s, StackBursts);
        g.MonthRequested += OpenMonth;
        g.ViewerRequested += OpenViewer;
        Gallery = g;
    }

    /// <summary>Galeride seri çekimler tek karoda ("Serileri topla").</summary>
    [ObservableProperty] private bool stackBursts;

    partial void OnStackBurstsChanged(bool value)
    {
        _settings.GalleryStackBursts = value;
        _s.Settings.TrySave(_settings);
        RebuildGallery();
    }

    // ── Galeriden görüntüleyici ──────────────────────────────────

    /// <summary>Galeriden açılan görüntüleyici; kapalıyken null.</summary>
    [ObservableProperty] private ViewerViewModel? viewer;

    /// <summary>Galeri görüntüleyicisinin işaret oturumu (Gözden geçir ekranı buna bağlanır).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGalleryReview))]
    private MarkSession? galleryMarks;

    public bool IsGalleryReview => GalleryMarks?.IsReview == true;

    /// <summary>Görüntüleyicide en son gösterilen kare: galeri onu seçip görünür yapar.</summary>
    [ObservableProperty] private MonthPhoto? lastViewed;

    /// <summary>Test kancası: görüntüleyicinin bilgi okuyucusu.</summary>
    internal Func<string, MediaDetails>? ReadInfoForTest { get; set; }

    void OpenViewer(MonthPhoto p)
    {
        if (Gallery is not { } g || Result is not { } r || Viewer is not null) return;
        if (GalleryMarks is not { HasMarked: true }) GalleryMarks = NewGalleryMarks(r.Root);
        var v = new ViewerViewModel(_s, _settings, g.VisiblePhotos, p, GalleryMarks!, r.Root, ReadInfoForTest);
        v.CloseRequested += () => { if (ReferenceEquals(Viewer, v)) CloseViewer(); };
        Viewer = v;
    }

    MarkSession NewGalleryMarks(string root)
    {
        var logDir = Path.Combine(Path.GetDirectoryName(_s.CacheFiles.Reviews)!, "Ayikla");
        var m = new MarkSession(_s, root, logDir, () => Gallery?.AllPhotos ?? (IReadOnlyList<MonthPhoto>)Array.Empty<MonthPhoto>(),
            "Zaman çizelgesi") { ReviewTitle = "Atılacaklar — galeriden" };
        m.Refresh();
        m.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MarkSession.IsReview) && ReferenceEquals(GalleryMarks, m)) OnPropertyChanged(nameof(IsGalleryReview));
        };
        m.ReviewCancelled += () => { if (ReferenceEquals(GalleryMarks, m) && LastViewed is { } last) OpenViewer(last); };
        m.DiscardFinished += res =>
        {
            PatchFiles(res.Done.Select(d => (d.File, d.Route == DiscardRoute.MoveToRejects)).ToList(), null);
            // Galeri yeniden kurulunca karolar yenilenir: atılamayanlar işaretli kalsın (yeniden denenebilsin).
            var failed = res.Failed.Select(f => f.Step.File.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (failed.Count > 0 && Gallery is { } g)
                foreach (var p in g.AllPhotos.Where(p => failed.Contains(p.File.Path))) p.Marked = true;
            m.Refresh();
        };
        return m;
    }

    /// <summary>Görüntüleyici kapandı: işaretli varsa Gözden geçir açılır.</summary>
    void CloseViewer()
    {
        if (Viewer is not { } v) return;
        LastViewed = v.Current;
        Viewer = null;
        if (GalleryMarks is { HasMarked: true } m) m.OpenReviewCommand.Execute(null);
    }

    /// <summary>Test kancası: katalog ve ay görünümü okuyucusu; null → <see cref="Scanner.ReadFile"/>.</summary>
    internal Func<string, MediaFile>? ReadForTest { get; set; }

    [ObservableProperty] private string? folder;
    [ObservableProperty] private TimelineMethod method;
    [ObservableProperty] private KindFilter filter = KindFilter.Photo;
    [ObservableProperty] private bool isCounting;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    private int done;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    private int total;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FooterLines), nameof(CanUseCaptureDate))]
    private TimelineResult? result;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FooterLines))]
    private TimelineTable? table;
    [ObservableProperty] private bool stopped;
    /// <summary>Açık ay görünümü (dolu bir aya tıklanınca); null → tablo.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMonth))]
    private MonthViewModel? month;

    public bool HasMonth => Month is not null;

    /// <summary>Test kancası: sayım başlamadan, arka plan iş parçacığında; sayılan klasörle çağrılır.</summary>
    internal Action<string>? BeforeCountForTest { get; set; }

    public bool HasFolder => Folder is not null;

    public string MethodReason => _defaultMethod switch
    {
        TimelineMethod.FolderNames => "Bu klasörde \"Yıl-Ay\" klasörü bulundu, bu yüzden Klasör adlarından seçildi.",
        TimelineMethod.CaptureDate => "Bu klasörde \"Yıl-Ay\" klasörü bulunamadı, bu yüzden Çekim tarihinden seçildi.",
        _ => "",
    };

    public string ProgressText => Total > 0 ? $"{Done:N0} / {Total:N0} dosya okundu" : "Sayılıyor…";

    /// <summary>Klasör adlarından sayımda Yıl-Ay dışında dosya varsa: çekim tarihine geçme önerisi.</summary>
    public bool CanUseCaptureDate => Result is { Method: TimelineMethod.FolderNames, Outside: > 0 };

    public IReadOnlyList<string> FooterLines
    {
        get
        {
            if (Result is not { } r) return Array.Empty<string>();
            var lines = new List<string>();
            if (r.Method == TimelineMethod.FolderNames && r.Outside > 0)
                lines.Add($"{r.Outside:N0} dosya Yıl-Ay klasörleri dışında");
            foreach (var (name, n) in r.Special) lines.Add($"{name}: {n:N0} dosya");
            if (r.Method == TimelineMethod.CaptureDate)
            {
                int guessed = Table?.Rows.SelectMany(row => row.Months).Sum(c => c.NotFromMetadata) ?? 0;
                if (guessed > 0) lines.Add($"{guessed:N0} dosyanın tarihi dosya adından / dosya zamanından");
                lines.Add("Kopyalar ayıklanmaz; aynı fotoğrafın kopyaları ayrı sayılır.");
            }
            if (r.Errors.Count > 0) lines.Add($"{r.Errors.Count:N0} dosya ya da klasör okunamadı");
            return lines;
        }
    }

    /// <summary>Seçilen köke göre kısa yol; kökün kendisi ".".</summary>
    public string ShortPath(string path) => Folder is null ? path : Path.GetRelativePath(Folder, path);

    partial void OnFolderChanged(string? value)
    {
        OnPropertyChanged(nameof(HasFolder));
        _defaultMethod = value is null ? null : Timeline.DefaultMethod(value);
        OnPropertyChanged(nameof(MethodReason));
        if (value is null) return;
        _settings.LastTimelineFolder = value;
        _s.Settings.TrySave(_settings);
        _quietMethod = true;
        try { Method = _defaultMethod!.Value; }
        finally { _quietMethod = false; }
        _ = CountAsync();
    }

    partial void OnMethodChanged(TimelineMethod value)
    {
        if (!_quietMethod) _ = CountAsync();
    }

    partial void OnFilterChanged(KindFilter value)
    {
        Rebuild();
        RebuildGallery();
    }

    partial void OnViewChanged(TimelineViewKind value)
    {
        _settings.TimelineView = value.ToString();
        _s.Settings.TrySave(_settings);
        if (value == TimelineViewKind.Gallery) _ = EnsureCatalogAsync();
    }

    /// <summary>Galeri için: katalog yoksa (klasör adlarından hızlı sayımdan sonra) okur.</summary>
    public Task EnsureCatalogAsync() =>
        Catalog is not null || Folder is null || (IsCounting && _countFull) ? _countTask ?? Task.CompletedTask : CountAsync();

    /// <summary>Süren sayım katalog okuyor mu (klasör adlarından hızlı sayım değil mi).</summary>
    bool _countFull;

    void SetCatalog(MediaCatalog? c)
    {
        Catalog = c;
        OnPropertyChanged(nameof(Catalog));
        RebuildGallery();
        CatalogChanged?.Invoke();
    }

    void Rebuild()
    {
        Table = Result is null ? null : TimelineTable.Build(Result.Entries, Filter);
    }

    Task? _countTask;

    /// <summary>Ay görünümünde atma sürüyorsa o iş (pencere bekler), yoksa sayım (beklenmez).</summary>
    public Task? RunningTask => Month is { IsDiscarding: true } m ? m.DiscardTask
        : GalleryMarks is { IsDiscarding: true } g ? g.DiscardTask : _countTask;

    /// <summary>Önceki sayımı iptal edip baştan sayar. Klasör yoksa hiçbir şey yapmaz.</summary>
    public Task CountAsync()
    {
        if (Folder is not { } f) return Task.CompletedTask;
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        int gen = ++_generation;
        var m = Method;
        Stopped = false;
        Result = null;
        Table = null;
        CloseMonth();
        Viewer = null;
        if (GalleryMarks is { IsDiscarding: false }) GalleryMarks = null;
        Done = 0;
        Total = 0;
        if (Catalogs.Get(f, m) is { } cached)
        {
            SetCatalog(cached);
            Result = cached.ToResult();
            Rebuild();
            IsCounting = false;
            _countTask = Task.CompletedTask;
            return _countTask;
        }
        if (Catalog is not null) SetCatalog(null);
        IsCounting = true;
        bool full = m == TimelineMethod.CaptureDate || View == TimelineViewKind.Gallery;
        _countFull = full;
        var task = Run(f, m, full, gen, _cts.Token);
        _countTask = task;
        return task;
    }

    async Task Run(string f, TimelineMethod m, bool full, int gen, CancellationToken ct)
    {
        // Bildirimler sırasız gelebilir (Progress arka plandan gönderir): sayaç geri gitmesin.
        IProgress<(int done, int total)> ui = new Progress<(int done, int total)>(v =>
        {
            if (gen != _generation || v.done < Done) return;
            Done = v.done;
            Total = v.total;
        });
        var hook = BeforeCountForTest;
        var read = ReadForTest;
        try
        {
            // Tam okuma: her dosya bir kez okunur, katalog depoya; tablo katalogdan. Yoksa klasör adlarından hızlı sayım.
            var (r, c) = await Task.Run(() =>
            {
                hook?.Invoke(f);
                if (!full) return (Timeline.ByFolders(f, ct), (MediaCatalog?)null);
                var cat = CatalogReader.Read(f, m, ui, ct, read);
                return (cat.ToResult(), cat);
            });
            if (gen != _generation || ct.IsCancellationRequested || r.Cancelled) return;
            if (full) { Total = Math.Max(Total, r.Entries.Count); Done = Total; }
            if (c is not null) { Catalogs.Set(c); SetCatalog(c); }
            Result = r;
            Rebuild();
        }
        catch (Exception ex) when (gen == _generation)
        {
            Result = new TimelineResult { Root = f, Method = m };
            Result.Errors.Add($"{f}: {ex.Message}");
            Rebuild();
        }
        finally
        {
            if (gen == _generation) IsCounting = false;
        }
    }

    [RelayCommand]
    void ChangeFolder()
    {
        var picked = _s.Folders.PickFolder("Zaman çizelgesi için klasör seç", Folder);
        if (picked is null) return;
        if (string.Equals(picked, Folder, StringComparison.OrdinalIgnoreCase)) { _ = CountAsync(); return; }
        Folder = picked;
    }

    /// <summary>"Yeniden tara": oturum kataloğu bırakılır, her şey baştan okunur.</summary>
    [RelayCommand]
    void Recount()
    {
        Catalogs.Invalidate();
        _ = CountAsync();
    }

    [RelayCommand]
    void Stop()
    {
        _cts?.Cancel();
        _generation++;
        IsCounting = false;
        Result = null;
        Table = null;
        Stopped = true;
    }

    [RelayCommand]
    void UseCaptureDate() => Method = TimelineMethod.CaptureDate;

    [RelayCommand]
    void OpenCell(TimelineCell? cell)
    {
        if (cell is not { IsEmpty: false } || cell.Folders.Count == 0 || Result is null || Month is not null) return;
        var m = new MonthViewModel(_s, _settings, Result.Root, Result.Method, cell.Year, cell.Month,
            cell.Folders.Select(f => f.Folder).ToList(), Filter, ReadForTest,
            preloaded: Catalog?.FilesOf(cell.Year, cell.Month));
        m.BackRequested += () => { if (ReferenceEquals(Month, m)) { CloseMonth(); Patch(m); } };
        Month = m;
        _ = m.LoadAsync();
    }

    /// <summary>Galerideki ay başlığından: o ayın ay görünümü (tablodaki hücreyle aynı iş).</summary>
    public void OpenMonth(int year, int month)
    {
        var cell = Table?.Rows.SelectMany(r => r.Months).FirstOrDefault(c => c.Year == year && c.Month == month);
        OpenCell(cell);
    }

    void CloseMonth()
    {
        if (Month is null) return;
        Month.StopCommand.Execute(null);
        Month = null;
    }

    /// <summary>
    /// Atılan dosyaları tablodan düşer (yeniden sayım yok): ayın her atılan dosyası için aynı tür ve boyutta, aynı
    /// klasördeki (klasör adlarından: ay klasörünün altındaki) bir kayıt silinir; taşınanlar _Ayiklananlar'a eklenir.
    /// </summary>
    void Patch(MonthViewModel m)
    {
        // Her çıkış yolunda bir kez (Geri, Ana ekran, pencere kapanışı): atılanlar oturum kataloğunda kalmasın.
        if (!_patched.Add(m)) return;
        PatchFiles(m.Discarded, m);
    }

    /// <summary>Atılanları katalogdan (yoksa tablodan) düşer. <paramref name="m"/>: katalogsuz düşmede ayın yeri.</summary>
    void PatchFiles(IReadOnlyList<(MediaFile File, bool Moved)> discarded, MonthViewModel? m)
    {
        if (Result is not { } r || discarded.Count == 0) return;
        // Bu sayfa katalogsuz (hızlı tablo) çalışıyorsa depodaki başka yöntemin kataloğu eskidi.
        if (Catalog is null) Catalogs.Invalidate();
        if (Catalog is { } cat)
        {
            cat.Remove(discarded.Select(d => d.File.Path));
            int moved = discarded.Count(d => d.Moved);
            if (moved > 0) cat.Special[CleanSession.RejectsFolder] = cat.Special.GetValueOrDefault(CleanSession.RejectsFolder) + moved;
            Result = cat.ToResult();
            Rebuild();
            OnPropertyChanged(nameof(FooterLines));
            RebuildGallery();
            CatalogChanged?.Invoke();
            return;
        }
        if (m is null) return;
        foreach (var (file, moved) in discarded)
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(file.Path)) ?? "";
            int i = r.Entries.FindIndex(e => e.Year == m.Year && e.Month == m.MonthNumber && e.Kind == file.Kind
                && e.Size == file.Size && InFolder(dir, e.Folder, r.Method));
            if (i >= 0) r.Entries.RemoveAt(i);
            if (moved) r.Special[CleanSession.RejectsFolder] = r.Special.GetValueOrDefault(CleanSession.RejectsFolder) + 1;
        }
        Rebuild();
        OnPropertyChanged(nameof(FooterLines));
    }

    static bool InFolder(string fileDir, string folder, TimelineMethod method)
    {
        var f = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        return string.Equals(fileDir, f, StringComparison.OrdinalIgnoreCase)
            || (method == TimelineMethod.FolderNames && fileDir.StartsWith(f + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
    }

    public string? LeaveQuestion => Month?.LeaveQuestion ?? GalleryMarks?.LeaveQuestion;

    bool Discarding => Month is { IsDiscarding: true } || GalleryMarks is { IsDiscarding: true };
    bool ILongRunningPage.IsLocked => Discarding;
    bool ILongRunningPage.MustConfirmClose => Discarding;
    string ILongRunningPage.CloseQuestion => "Dosyalar atılıyor. Durdurulup pencere kapatılsın mı? Sıradaki dosyalar yerinde kalır.";

    readonly HashSet<MonthViewModel> _patched = new();

    public void RequestStop()
    {
        if (IsCounting) Stop();
        Month?.RequestStop();
        GalleryMarks?.RequestStop();
        // Ana ekrana ya da başka sayfaya çıkılırken de atılanlar katalogdan düşülür.
        if (Month is { } m) Patch(m);
    }
}
