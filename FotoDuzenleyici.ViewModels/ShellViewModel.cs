using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FotoDuzenleyici.ViewModels;

/// <summary>Pencerenin kendisi: açık sayfa, Geri Al, Klasik görünüm, tema, hata şeridi.</summary>
public sealed partial class ShellViewModel : ObservableObject
{
    readonly Services _s;
    readonly AppSettings _settings;

    public ShellViewModel(Services s, string? startFolder = null)
    {
        _s = s;
        _settings = s.Settings.Load();
        if (s.Settings.LoadFailed) errorMessage = "Ayar dosyası okunamadı; varsayılan ayarlarla başlandı.";
        theme = _settings.Theme;
        _startFolder = startFolder;
        currentPage = NewHome();
    }

    /// <summary>Sağ tıkla verilen klasör; bir akış başlayınca ya da × ile unutulur.</summary>
    string? _startFolder;

    public AppSettings Settings => _settings;

    /// <summary>Oturum kataloğu: zaman çizelgesi her açılışta aynı depoyu kullanır.</summary>
    public CatalogStore Catalogs { get; } = new();

    [ObservableProperty] private object currentPage;

    /// <summary>Zaman çizelgesinden hangi yolla çıkılırsa çıkılsın (Ana ekran, Geri Al…) sayım durur: dosyaları okumaya devam etmesin.</summary>
    partial void OnCurrentPageChanging(object value)
    {
        if (currentPage is TimelineViewModel t && !ReferenceEquals(t, value)) t.RequestStop();
    }
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private string theme;

    partial void OnThemeChanged(string value)
    {
        _settings.Theme = value;
        try { _s.Settings.Save(_settings); }
        catch (Exception ex) { ErrorMessage = "Ayarlar kaydedilemedi: " + ex.Message; }
    }

    OrganizeFlowViewModel? Flow => CurrentPage as OrganizeFlowViewModel;

    ILongRunningPage? Long => CurrentPage as ILongRunningPage;

    bool Locked => Long is { IsLocked: true };

    /// <summary>Sayfanın çıkış sorusu varsa (ay görünümünde işaretli dosyalar) sorar; hayır → false.</summary>
    bool MayLeave() => CurrentPage is not ILeaveGuard { LeaveQuestion: { } q } || _s.Dialogs.Confirm("Ay görünümü", q);

    HomeViewModel NewHome()
    {
        var h = new HomeViewModel(_settings, _startFolder);
        h.OrganizeRequested += StartOrganize;
        h.CleanRequested += StartClean;
        h.SelectedFolderCleared += () => _startFolder = null;
        h.BackupRequested += () => StartBackup(null);
        h.TimelineRequested += StartTimeline;
        return h;
    }

    /// <summary>Salt okunur ekran: sağ tık klasörü unutulmaz, Düzenle'de hâlâ kullanılabilir.</summary>
    void StartTimeline()
    {
        if (Locked) return;
        var vm = new TimelineViewModel(_s, _settings, _startFolder, Catalogs);
        CurrentPage = vm;
        _ = vm.CountAsync();
    }

    void StartClean(RecentPair? p)
    {
        _startFolder = null;
        Catalogs.Invalidate();
        var f = new OrganizeFlowViewModel(_s, _settings, FlowKind.Clean);
        if (p is not null) f.Folders.Load(p);
        CurrentPage = f;
    }

    void StartOrganize(RecentPair? p) => StartOrganize(p, fromCard: false);

    void StartOrganize(RecentPair? p, bool fromCard)
    {
        _startFolder = null;
        Catalogs.Invalidate();
        var f = NewOrganize(fromCard);
        if (p is not null) f.Folders.Load(p);
        CurrentPage = f;
    }

    /// <summary>Düzenle akışı; Bitti ekranındaki Yedekle… düğmesi kabuğa bağlı.</summary>
    OrganizeFlowViewModel NewOrganize(bool fromCard = false)
    {
        var f = new OrganizeFlowViewModel(_s, _settings) { FromCard = fromCard };
        f.BackupRequested += StartBackup;
        return f;
    }

    /// <param name="archive">Düzenle'nin Bitti ekranından: o işin arşivi; null → son kullanılan.</param>
    public void StartBackup(string? archive)
    {
        if (Locked || !MayLeave()) return;
        Flow?.FlushReviews();
        CurrentPage = new BackupFlowViewModel(_s, _settings, archive);
    }

    [RelayCommand]
    void GoHome()
    {
        if (Locked || !MayLeave()) return;
        Flow?.FlushReviews();
        CurrentPage = NewHome();
    }

    [RelayCommand]
    async Task Undo()
    {
        if (Locked || !MayLeave()) return;
        var initial = _settings.Recent.FirstOrDefault()?.Archive is { } a ? Path.Combine(a, "_Gunluk")
            : _settings.LastTimelineFolder is { } t ? Path.Combine(t, "_Gunluk") : null;
        var journal = _s.Files.OpenJournal(initial);
        if (journal is null) return;
        if (_s.ReadOnlyError([JournalRoots.HomeOf(journal)]) is { } ro) { ErrorMessage = ro; return; }
        if (RotationJournal.IsRotationJournal(journal)) { UndoRotations(journal); return; }
        if (!_s.Dialogs.Confirm("Geri Al", ApplyStepViewModel.UndoText(journal)))
            return;
        // Durdurulmuş bir işin kalanları bırakılır: geri alınan iş sonra "yarım" sanılıp Devam et diye önerilmesin.
        Catalogs.Invalidate();
        try { if (Executor.Pending(journal).Count > 0) Executor.Abandon(journal); }
        catch (Exception ex) { ErrorMessage = ex.Message; return; }
        var f = NewOrganize();
        CurrentPage = f;
        try { await f.StartUndo(journal); }
        catch (Exception ex) { ErrorMessage = ex.Message; }
    }

    /// <summary>
    /// Görüntüleyicinin döndürme günlüğü: Düzenle akışına gitmeden yönler geri konur, sonuç iletiyle gösterilir. Katalog
    /// bırakılır; zaman çizelgesi açıksa yeniden okunur (küçük resimler yeni yönle gelir).
    /// </summary>
    void UndoRotations(string journal)
    {
        int n;
        try { n = RotationJournal.Read(journal).Count; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ErrorMessage = ex.Message; return; }
        if (!_s.Dialogs.Confirm("Geri Al", $"Bu günlükteki {n:N0} döndürme geri alınsın mı?")) return;
        RotationUndoResult r;
        try { r = RotationJournal.Undo(journal); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ErrorMessage = ex.Message; return; }
        var text = $"{r.Undone:N0} fotoğrafın yönü geri alındı";
        if (r.Skipped.Count > 0) text += "\nAtlananlar: " + string.Join("; ", r.Skipped.Take(5));
        _s.Dialogs.Info("Geri Al", text);
        Catalogs.Invalidate();
        if (CurrentPage is TimelineViewModel tl) tl.RecountCommand.Execute(null);
    }

    /// <summary>Uygulama sürerken açılmaz: eski pencere aynı günlüğü "yarım" sanıp ikinci bir işlem başlatabilir.</summary>
    [RelayCommand]
    void OpenClassic()
    {
        if (Locked) { ErrorMessage = "İşlem sürerken Klasik görünüm açılamaz; bitmesini bekle ya da durdur."; return; }
        ClassicStart? start = null;
        // Klasik pencerede Temizle yok: Temizle akışından boş açılır.
        if (Flow?.Folders is { CanScan: true, Kind: FlowKind.Organize } fo)
            start = new ClassicStart(fo.ExistingSources.ToList(), fo.Archive!, _settings.SourceFolder,
                _settings.RenameWithDate, _settings.AppendSourceToName, _settings.SeparateRawFolder, _settings.RecycleSource);
        // Klasik pencere karar dosyasını açılışta okur: bekleyen kararlar önce yazılsın.
        Flow?.FlushReviews();
        // Klasik pencerede Düzenle dosya taşıyabilir: oturum kataloğu eskir.
        Catalogs.Invalidate();
        _s.Shell.OpenClassic(start);
    }

    [RelayCommand]
    void DismissError() => ErrorMessage = null;

    readonly CardWatcher _cards = new();

    /// <summary>Takılı olup henüz sorulan kart; null → bant gizli.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CardText))]
    private CameraCard? card;

    public string? CardText => Card is { } c ? $"{c.Name} takıldı" : null;

    /// <summary>Pencere kart listesini yokladıkça çağırır.</summary>
    public void CardsChanged(IReadOnlyList<CameraCard> now)
    {
        if (_cards.Update(now)) Card = _cards.Offered;
    }

    [RelayCommand]
    void DismissCard()
    {
        _cards.Dismiss();
        Card = null;
    }

    /// <summary>Kaynağı kartın kökü (videolar DCIM dışında da olabilir), arşivi son kullanılan Düzenle akışı.</summary>
    [RelayCommand]
    void ImportCard()
    {
        if (Card is not { } c || Locked || !MayLeave()) return;
        Flow?.FlushReviews();
        DismissCard();
        StartOrganize(new RecentPair(new() { c.Root }, _settings.Recent.FirstOrDefault()?.Archive ?? "", DateTime.Now), fromCard: true);
    }

    bool _waitingToClose;

    /// <summary>
    /// Pencere kapanmadan önce. İş yoksa kapanır. İş sürüyorsa sorar: evet → durdurur ve
    /// <see cref="CloseDecision.WaitThenClose"/> (pencere <see cref="RunningTask"/>'ı bekleyip kapanır); hayır → kalır.
    /// Bekleme sürerken yeniden kapatmak istenirse sorulmaz ve kalınır: o anki dosya yarıda kesilmez.
    /// </summary>
    public CloseDecision RequestClose()
    {
        if (Long is not { MustConfirmClose: true } p)
        {
            if (!MayLeave()) return CloseDecision.Stay;
            _waitingToClose = false;
            Flow?.FlushReviews();
            Long?.RequestStop(); // Yalnız tarama sürüyor olabilir: yazılan bir şey yok, sormadan durur.
            return CloseDecision.Close;
        }
        if (_waitingToClose) return CloseDecision.Stay;
        if (!_s.Dialogs.Confirm("İşlem sürüyor", p.CloseQuestion))
            return CloseDecision.Stay;
        p.RequestStop();
        _waitingToClose = true;
        return CloseDecision.WaitThenClose;
    }

    /// <summary>Sürmekte olan uygulama / geri alma / yedekleme işi; yoksa null.</summary>
    public Task? RunningTask => Long is { MustConfirmClose: true } p ? p.RunningTask : null;
}

public enum CloseDecision { Close, Stay, WaitThenClose }
