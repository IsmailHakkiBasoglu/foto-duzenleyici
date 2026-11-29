using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FotoDuzenleyici.ViewModels;

/// <summary>
/// İşaretleme, Ayıkla (tek tek büyük görünüm), Gözden geçir ve atma. İşaret / Gözden geçir / atma
/// <see cref="MarkSession"/>'dadır; buradaki üyeler onu ay görünümünün adlarıyla yönlendirir.
/// </summary>
public sealed partial class MonthViewModel : ILeaveGuard
{
    MarkSession? _marks;

    /// <summary>Bu ayın işaret oturumu (Gözden geçir ekranı buna bağlanır).</summary>
    public MarkSession Marks => _marks ??= CreateMarks();

    MarkSession CreateMarks()
    {
        var m = new MarkSession(_s, Root, _logDir, () => Photos) { ReviewTitle = $"Atılacaklar — {Title}" };
        m.PropertyChanged += Marks_PropertyChanged;
        m.DiscardFinished += OnDiscardFinished;
        return m;
    }

    void Marks_PropertyChanged(object? sender, PropertyChangedEventArgs e) => OnPropertyChanged(e.PropertyName);

    // ── İşaretler (yönlendirme) ──────────────────────────────────

    public int MarkedCount => Marks.MarkedCount;
    public long MarkedSize => Marks.MarkedSize;
    public bool HasMarked => Marks.HasMarked;
    public string MarkedText => Marks.MarkedText;
    public string? LeaveQuestion => Marks.LeaveQuestion;

    partial void PhotosChanged()
    {
        Marks.Refresh();
        OnPropertyChanged(nameof(Position));
    }

    public IRelayCommand<MonthPhoto?> ToggleMarkCommand => Marks.ToggleMarkCommand;

    // ── Ayıkla ───────────────────────────────────────────────────

    [ObservableProperty] private bool isTriage;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Position), nameof(Next1))]
    private MonthPhoto? current;

    /// <summary>"58 / 140".</summary>
    public string Position => Current is { } c && Photos.Count > 0 ? $"{IndexOf(c) + 1:N0} / {Photos.Count:N0}" : "";

    /// <summary>Bir sonraki fotoğraf (büyük resmi önceden yüklemek için).</summary>
    public MonthPhoto? Next1 => Current is { } c && IndexOf(c) is var i && i >= 0 && i + 1 < Photos.Count ? Photos[i + 1] : null;

    int IndexOf(MonthPhoto p)
    {
        for (int i = 0; i < Photos.Count; i++) if (ReferenceEquals(Photos[i], p)) return i;
        return -1;
    }

    /// <summary>Ayıkla açıkken görüntüleyici (o ayın karoları üzerinde); kapalıyken null.</summary>
    [ObservableProperty] private ViewerViewModel? viewer;

    /// <summary>Test kancası: görüntüleyicinin bilgi okuyucusu.</summary>
    internal Func<string, MediaDetails>? ReadInfoForTest { get; set; }

    [RelayCommand]
    void StartTriage(MonthPhoto? from)
    {
        if (Photos.Count == 0 || IsReview) return;
        var start = from is not null && IndexOf(from) >= 0 ? from : Photos[0];
        var v = new ViewerViewModel(_s, _settings, Photos, start, Marks, Root, ReadInfoForTest);
        v.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ViewerViewModel.Current) && ReferenceEquals(Viewer, v) && v.Current is not null)
                Current = v.Current;
        };
        v.CloseRequested += () => { if (ReferenceEquals(Viewer, v)) CloseTriage(); };
        Viewer = v;
        Current = v.Current;
        IsTriage = true;
    }

    [RelayCommand]
    void Next() => Viewer?.NextCommand.Execute(null);

    [RelayCommand]
    void Previous() => Viewer?.PreviousCommand.Execute(null);

    /// <summary>Delete: işareti koyar ya da kaldırır, sonrakine geçer.</summary>
    [RelayCommand]
    void MarkAndNext() => Viewer?.MarkAndNextCommand.Execute(null);

    /// <summary>Sola sürükleme: atılsın, sonrakine geç.</summary>
    [RelayCommand]
    void DiscardAndNext() => Viewer?.DiscardAndNextCommand.Execute(null);

    /// <summary>Sağa sürükleme: kalsın, sonrakine geç.</summary>
    [RelayCommand]
    void KeepAndNext() => Viewer?.KeepAndNextCommand.Execute(null);

    /// <summary>"RAW'ı tut": bu fotoğraf atılırsa RAW eşi yerinde kalır. Parametresiz: Ayıkla'da açık olan.</summary>
    [RelayCommand]
    void ToggleKeepRaw(MonthPhoto? p) => Marks.ToggleKeepRaw(p ?? Current);

    /// <summary>Ay görünümüne dönülür; işaretler kalır, Gözden geçir açılmaz.</summary>
    [RelayCommand]
    void CloseTriage()
    {
        IsTriage = false;
        Viewer = null;
    }

    // ── Gözden geçir (yönlendirme) ───────────────────────────────

    public bool IsReview => Marks.IsReview;
    public IReadOnlyList<ReviewLine> ReviewLines => Marks.ReviewLines;
    public string ReviewTotal => Marks.ReviewTotal;
    public bool HasRejectRoute => Marks.HasRejectRoute;
    public string DiscardButtonText => Marks.DiscardButtonText;
    public IRelayCommand OpenReviewCommand => Marks.OpenReviewCommand;
    public IRelayCommand<MonthPhoto?> UnmarkCommand => Marks.UnmarkCommand;
    public IRelayCommand CancelReviewCommand => Marks.CancelReviewCommand;

    // ── Atma (yönlendirme) ───────────────────────────────────────

    public bool IsDiscarding => Marks.IsDiscarding;
    public string? ResultMessage => Marks.ResultMessage;
    public bool HasFailures => Marks.HasFailures;
    public string DiscardProgress => Marks.DiscardProgress;
    public Task? DiscardTask => Marks.DiscardTask;
    public IReadOnlyList<(MediaFile File, bool Moved)> Discarded => Marks.Discarded;
    public IAsyncRelayCommand DiscardCommand => Marks.DiscardCommand;

    /// <summary>Atılanlar karolardan düşer; Ayıkla'daki fotoğraf atıldıysa yerindeki fotoğrafa geçilir.</summary>
    void OnDiscardFinished(DiscardResult res)
    {
        var done = res.Done.Select(s => s.File).ToHashSet();
        var keepCurrent = Current;
        int currentIndex = Current is null ? -1 : IndexOf(Current);
        var remaining = Photos.Where(p => !done.Contains(p.File)).ToList();
        SetPhotos(remaining);

        if (keepCurrent is not null && !remaining.Contains(keepCurrent))
            Current = remaining.Count == 0 ? null : remaining[Math.Min(Math.Max(currentIndex, 0), remaining.Count - 1)];
        Viewer?.ReplaceItems(remaining, Current);
        if (remaining.Count == 0) CloseTriage();
    }

    /// <summary>Pencere kapanırken: okuma durur, atma sıradaki dosyadan önce durur (o anki dosya yarıda kalmaz).</summary>
    public void RequestStop()
    {
        if (IsLoading) StopCommand.Execute(null);
        Marks.RequestStop();
    }

    partial void CheckLeave(ref bool ok) => ok = Marks.MayLeave();
}
