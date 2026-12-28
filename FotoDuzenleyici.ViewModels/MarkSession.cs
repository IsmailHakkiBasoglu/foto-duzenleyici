using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FotoDuzenleyici.ViewModels;

/// <summary>Gözden geçir'de bir karo: fotoğrafın ve (tutulmuyorsa) RAW'ının nereye gideceği.</summary>
public sealed record ReviewLine(MonthPhoto Photo, DiscardRoute Route, bool RawToRejects)
{
    public bool ToRejects => Route == DiscardRoute.MoveToRejects || RawToRejects;
}

/// <summary>Gözden geçir'de bir ayın karoları; başlık yalnız birden çok ay varken görünür.</summary>
public sealed record ReviewGroup(string Header, IReadOnlyList<ReviewLine> Lines, bool ShowHeader);

/// <summary>
/// "Atılsın" işaretleri, Gözden geçir ve atma. Ay görünümü (o ayın karoları) ve galeriden açılan görüntüleyici
/// (bütün arşivin karoları, galeride gizli seri kareleri dahil) aynı sınıfı kullanır. Atma yalnız Gözden geçir'deki
/// düğmeyle olur: Geri Dönüşüm Kutusu, alamazsa <c>_Ayiklananlar\Ayikla</c>.
/// </summary>
public sealed partial class MarkSession : ObservableObject
{
    readonly Services _s;
    readonly string _logDir;
    readonly string _title;
    readonly Func<IReadOnlyList<MonthPhoto>> _photos;
    readonly HashSet<MonthPhoto> _watched = new(ReferenceEqualityComparer.Instance);
    readonly List<(MediaFile File, bool Moved)> _discarded = new();
    List<DiscardStep> _steps = new();
    CancellationTokenSource? _discardCts;

    /// <param name="root">Atılan dosyaların <c>_Ayiklananlar</c> klasörünün açılacağı kök.</param>
    /// <param name="logDir">Geri Dönüşüm Kutusu'na gönderilenlerin kaydı.</param>
    /// <param name="photos">İşaret aranacak bütün karolar.</param>
    /// <param name="title">Çıkarken sorulan sorunun başlığı.</param>
    public MarkSession(Services s, string root, string logDir, Func<IReadOnlyList<MonthPhoto>> photos, string title = "Ay görünümü")
    {
        _s = s;
        Root = root;
        _logDir = logDir;
        _photos = photos;
        _title = title;
    }

    public string Root { get; }

    IEnumerable<MonthPhoto> MarkedPhotos => _photos().Where(p => p.Marked);

    // ── İşaretler ────────────────────────────────────────────────

    public int MarkedCount => MarkedPhotos.Count();
    public long MarkedSize => MarkedPhotos.Sum(p => p.DiscardSize);
    public bool HasMarked => MarkedPhotos.Any();
    public string MarkedText => $"🗑 Atılacaklar: {MarkedCount:N0} · {Sizes.Text(MarkedSize)}";

    /// <summary>İşaretliyken çıkılmak istenirse sorulacak soru; işaret yoksa null.</summary>
    public string? LeaveQuestion => MarkedCount > 0 ? $"{MarkedCount:N0} dosya atılmak üzere işaretli. Bırakıp çıkılsın mı?" : null;

    /// <summary>Karolar değişti: yenilerine abone olunur, sayılar yenilenir.</summary>
    public void Refresh()
    {
        foreach (var p in _photos())
            if (_watched.Add(p)) p.PropertyChanged += PhotoChanged;
        MarksChanged();
    }

    void PhotoChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MonthPhoto.Marked) or nameof(MonthPhoto.KeepRaw)) MarksChanged();
    }

    void MarksChanged()
    {
        OnPropertyChanged(nameof(MarkedCount));
        OnPropertyChanged(nameof(MarkedSize));
        OnPropertyChanged(nameof(HasMarked));
        OnPropertyChanged(nameof(MarkedText));
        OnPropertyChanged(nameof(LeaveQuestion));
    }

    [RelayCommand]
    void ToggleMark(MonthPhoto? p)
    {
        if (p is null || IsDiscarding) return;
        p.Marked = !p.Marked;
    }

    /// <summary>"RAW'ı tut": bu fotoğraf atılırsa RAW eşi yerinde kalır.</summary>
    [RelayCommand]
    public void ToggleKeepRaw(MonthPhoto? p)
    {
        if (p is not { HasRaw: true } || IsDiscarding) return;
        p.KeepRaw = !p.KeepRaw;
        if (IsReview) Replan();
    }

    /// <summary>Bütün işaretleri kaldırır, Gözden geçir'i kapatır.</summary>
    [RelayCommand]
    void DropMarks()
    {
        if (IsDiscarding) return;
        foreach (var p in MarkedPhotos.ToList()) p.Marked = false;
        IsReview = false;
    }

    // ── Gözden geçir ─────────────────────────────────────────────

    [ObservableProperty] private bool isReview;
    public IReadOnlyList<ReviewLine> ReviewLines { get; private set; } = Array.Empty<ReviewLine>();
    /// <summary>Karolar çekim ayına göre (yeniden eskiye).</summary>
    public IReadOnlyList<ReviewGroup> ReviewGroups { get; private set; } = Array.Empty<ReviewGroup>();
    /// <summary>Gözden geçir başlığı ("Atılacaklar — Ağustos 2026").</summary>
    public string ReviewTitle { get; set; } = "Atılacaklar";

    /// <summary>"6 dosya · 48 MB": işaretli fotoğraflar + tutulmayan RAW'lar.</summary>
    public string ReviewTotal
    {
        get
        {
            var marked = ReviewLines.Select(l => l.Photo).ToList();
            int files = marked.Sum(p => 1 + (p.KeepRaw ? 0 : p.Raws.Count));
            return $"{files:N0} dosya · {Sizes.Text(marked.Sum(p => p.DiscardSize))}";
        }
    }

    public bool HasRejectRoute => _steps.Any(s => s.Route == DiscardRoute.MoveToRejects);

    public string DiscardButtonText
    {
        get
        {
            int bin = _steps.Count(s => s.Route == DiscardRoute.RecycleBin);
            int move = _steps.Count - bin;
            return (bin, move) switch
            {
                (_, 0) => $"{bin:N0} dosyayı Geri Dönüşüm Kutusu'na at",
                (0, _) => $"{move:N0} dosyayı _Ayiklananlar'a taşı",
                _ => $"{bin:N0} dosyayı Geri Dönüşüm Kutusu'na at, {move:N0} dosyayı _Ayiklananlar'a taşı",
            };
        }
    }

    [RelayCommand]
    void OpenReview()
    {
        if (!HasMarked || IsDiscarding) return;
        ResultMessage = null;
        HasFailures = false;
        Replan();
        IsReview = true;
    }

    void Replan()
    {
        var marked = MarkedPhotos.ToList();
        var files = marked.SelectMany(p => p.KeepRaw ? new[] { p.File } : new[] { p.File }.Concat(p.Raws)).ToList();
        _steps = Discarder.Plan(files, Root, _s.RecycleBin);
        var route = _steps.ToDictionary(s => s.File, s => s.Route);
        ReviewLines = marked.Select(p => new ReviewLine(p,
            route.TryGetValue(p.File, out var r) ? r : DiscardRoute.MoveToRejects,
            !p.KeepRaw && p.Raws.Any(x => route.TryGetValue(x, out var rr) && rr == DiscardRoute.MoveToRejects))).ToList();
        var fmt = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat;
        var groups = ReviewLines.GroupBy(l => (l.Photo.Taken.Year, l.Photo.Taken.Month))
            .OrderByDescending(g => g.Key).ToList();
        ReviewGroups = groups.Select(g => new ReviewGroup($"{fmt.GetMonthName(g.Key.Month)} {g.Key.Year}", g.ToList(), groups.Count > 1)).ToList();
        OnPropertyChanged(nameof(ReviewLines));
        OnPropertyChanged(nameof(ReviewGroups));
        OnPropertyChanged(nameof(ReviewTotal));
        OnPropertyChanged(nameof(HasRejectRoute));
        OnPropertyChanged(nameof(DiscardButtonText));
    }

    /// <summary>Gözden geçir'de karoya tıklama: listeden (ve işaretten) çıkar.</summary>
    [RelayCommand]
    void Unmark(MonthPhoto? p)
    {
        if (p is null || IsDiscarding) return;
        p.Marked = false;
        if (!IsReview) return;
        if (HasMarked) Replan();
        else IsReview = false;
    }

    /// <summary>Gözden geçir'den vazgeç: işaretler kalır.</summary>
    [RelayCommand]
    void CancelReview()
    {
        if (IsDiscarding) return;
        IsReview = false;
        ReviewCancelled?.Invoke();
    }

    /// <summary>Gözden geçir "Vazgeç" ile kapandı (galeri görüntüleyiciyi yeniden açar).</summary>
    public event Action? ReviewCancelled;

    // ── Atma ─────────────────────────────────────────────────────

    [ObservableProperty] private bool isDiscarding;
    [ObservableProperty] private string? resultMessage;
    /// <summary>Son atmada atılamayan dosya oldu (sonuç sarı gösterilir).</summary>
    [ObservableProperty] private bool hasFailures;
    [ObservableProperty] private string discardProgress = "";

    /// <summary>Sonuç iletisini kapatır.</summary>
    [RelayCommand]
    void DismissResult()
    {
        ResultMessage = null;
        HasFailures = false;
    }

    /// <summary>Sürmekte olan atma işlemi (pencere kapanışı bekler).</summary>
    public Task? DiscardTask { get; private set; }

    /// <summary>Bu oturumda atılan bütün dosyalar (RAW'lar dahil); Moved: _Ayiklananlar'a taşındı.</summary>
    public IReadOnlyList<(MediaFile File, bool Moved)> Discarded => _discarded;

    /// <summary>Atma bitti; işaretleri kalkan karolar atılanlar. Sahibi karolarını düşer.</summary>
    public event Action<DiscardResult>? DiscardFinished;

    [RelayCommand]
    async Task Discard()
    {
        if (!IsReview || IsDiscarding || _steps.Count == 0) return;
        if (_s.Busy is { } busy) { ResultMessage = busy; return; }
        if (_s.ReadOnlyError([Root]) is { } ro) { ResultMessage = ro; return; }
        var steps = _steps;
        var planned = steps.Select(s => s.File).ToHashSet();
        int notPlanned = MarkedPhotos
            .SelectMany(p => p.KeepRaw ? new[] { p.File } : new[] { p.File }.Concat(p.Raws))
            .Count(f => !planned.Contains(f));
        IsDiscarding = true;
        IProgress<(int done, int total, string current)> ui = new Progress<(int done, int total, string current)>(v =>
            DiscardProgress = $"{v.done:N0} / {v.total:N0} · {v.current}");
        var (root, bin, logDir) = (Root, _s.RecycleBin, _logDir);
        _discardCts = new CancellationTokenSource();
        var ct = _discardCts.Token;
        try
        {
            var task = Task.Run(() => Discarder.Run(steps, root, bin, logDir, ui, ct));
            DiscardTask = task;
            var res = await task;
            Apply(res, notPlanned);
        }
        catch (Exception ex)
        {
            ResultMessage = "Atma yarıda kaldı: " + ex.Message;
        }
        finally
        {
            IsDiscarding = false;
            IsReview = false;
            DiscardProgress = "";
            _steps = new();
        }
    }

    void Apply(DiscardResult res, int notPlanned)
    {
        var done = res.Done.ToDictionary(s => s.File, s => s.Route == DiscardRoute.MoveToRejects);
        foreach (var (f, moved) in done) _discarded.Add((f, moved));
        foreach (var p in _photos().Where(p => done.ContainsKey(p.File))) p.Marked = false;

        DiscardFinished?.Invoke(res);

        int failed = res.Failed.Count + notPlanned;
        HasFailures = failed > 0;
        var reasons = res.Failed.Select(f => f.Error).Prepend(res.Error).OfType<string>().Distinct().Take(3).ToList();
        ResultMessage = failed == 0
            ? $"{done.Count:N0} dosya atıldı"
            : $"{done.Count:N0} dosya atıldı, {failed:N0} dosya atılamadı" + (reasons.Count > 0 ? ": " + string.Join("; ", reasons) : "");
    }

    /// <summary>Pencere kapanırken: atma sıradaki dosyadan önce durur (o anki dosya yarıda kalmaz).</summary>
    public void RequestStop() => _discardCts?.Cancel();

    /// <summary>Atma sürerken hayır; işaretliyse sorar.</summary>
    public bool MayLeave()
    {
        if (IsDiscarding) return false;
        return LeaveQuestion is not { } q || _s.Dialogs.Confirm(_title, q);
    }
}
