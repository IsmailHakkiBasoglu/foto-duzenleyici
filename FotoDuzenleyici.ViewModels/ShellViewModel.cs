using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FotoDuzenleyici.Core;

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
        h.InboxSetupRequested += SetUpInbox;
        h.InboxOffRequested += TurnOffInbox;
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
        if (InboxBlocks()) return;
        _startFolder = null;
        Catalogs.Invalidate();
        var f = new OrganizeFlowViewModel(_s, _settings, FlowKind.Clean);
        if (p is not null) f.Folders.Load(p);
        f.UndoStarting += ReleaseInbox;
        CurrentPage = f;
    }

    void StartOrganize(RecentPair? p) => StartOrganize(p, fromCard: false);

    void StartOrganize(RecentPair? p, bool fromCard)
    {
        if (InboxBlocks()) return;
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
        f.UndoStarting += ReleaseInbox;
        return f;
    }

    /// <param name="archive">Düzenle'nin Bitti ekranından: o işin arşivi; null → son kullanılan.</param>
    public void StartBackup(string? archive)
    {
        if (Locked || InboxBlocks() || !MayLeave()) return;
        Flow?.FlushReviews();
        CurrentPage = new BackupFlowViewModel(_s, _settings, archive);
    }

    [RelayCommand]
    void GoHome()
    {
        if (Locked || !MayLeave()) return;
        Flow?.FlushReviews();
        CurrentPage = NewHome();
        // Bekleyenlerin yarım işi bu arada sürdürülmüş ya da bırakılmış olabilir: bir kez daha denenir.
        if (_inboxWaiting) { _inboxWaiting = false; _inbox.Reset(); }
    }

    [RelayCommand]
    async Task Undo()
    {
        if (Locked || InboxBlocks() || !MayLeave()) return;
        var initial = _settings.Recent.FirstOrDefault()?.Archive is { } a ? Path.Combine(a, "_Gunluk")
            : _settings.LastTimelineFolder is { } t ? Path.Combine(t, "_Gunluk") : null;
        var journal = _s.Files.OpenJournal(initial);
        if (journal is null) return;
        await UndoJournal(journal);
    }

    /// <summary>Seçilen ya da gelen kutusu bandının günlüğünü geri alır (onay sorulur).</summary>
    /// <param name="started">Onaylandı, geri alma başlıyor.</param>
    async Task UndoJournal(string journal, Action? started = null)
    {
        if (_s.ReadOnlyError([JournalRoots.HomeOf(journal)]) is { } ro) { ErrorMessage = ro; return; }
        if (RotationJournal.IsRotationJournal(journal)) { UndoRotations(journal); return; }
        if (!_s.Dialogs.Confirm("Geri Al", ApplyStepViewModel.UndoText(journal)))
            return;
        // Durdurulmuş bir işin kalanları bırakılır: geri alınan iş sonra "yarım" sanılıp Devam et diye önerilmesin.
        Catalogs.Invalidate();
        try { if (Executor.Pending(journal).Count > 0) Executor.Abandon(journal); }
        catch (Exception ex) { ErrorMessage = ex.Message; return; }
        started?.Invoke();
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
        if (InboxBlocks()) return;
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
        if (Card is not { } c || Locked || InboxBlocks() || !MayLeave()) return;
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
        // Gelen kutusu yerleşiyorsa sormadan durdurulur: o anki dosya biter, kalanı günlükten "Devam et" ile sürer.
        if (_inboxRun is { IsCompleted: false })
        {
            if (_waitingToClose) return CloseDecision.Stay;
            _inboxCts?.Cancel();
            _waitingToClose = true;
            return CloseDecision.WaitThenClose;
        }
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
    public Task? RunningTask => _inboxRun is { IsCompleted: false } i ? i
        : Long is { MustConfirmClose: true } p ? p.RunningTask : null;

    // ---- Gelen kutusu ----

    readonly InboxWatcher _inbox = new();
    Task? _inboxRun;
    CancellationTokenSource? _inboxCts;
    /// <summary>Kutu kapatılınca süren yerleştirmeyi durdurur; yerleşenler bantta geri alınabilir kalır.</summary>
    CancellationTokenSource? _inboxStop;

    /// <summary>Gelen kutusu bandı: sürerken ya da bitince; null → gizli.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(InboxDone))]
    private string? inboxText;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(InboxDone))]
    private bool inboxBusy;

    /// <summary>Son yerleştirmenin günlüğü (Geri al).</summary>
    [ObservableProperty] private string? inboxJournal;

    /// <summary>Bitti bandı: Arşivi aç / Geri al düğmeleri.</summary>
    public bool InboxDone => InboxText is not null && !InboxBusy;

    const string InboxBusyMessage = "Gelen kutusu arşive yerleştiriliyor; bitince yeniden dene.";

    partial void OnInboxBusyChanged(bool value) => _s.Busy = value ? InboxBusyMessage : null;

    bool InboxBlocks()
    {
        if (!InboxBusy) return false;
        ErrorMessage = InboxBusyMessage;
        return true;
    }

    void SetUpInbox()
    {
        if (Locked) return;
        var folder = _s.Folders.PickFolder("Gelen kutusu klasörünü seç");
        if (folder is null) return;
        var archive = _settings.Recent.FirstOrDefault()?.Archive is { Length: > 0 } a && Directory.Exists(a) ? a
            : _s.Folders.PickFolder("Fotoğraflar hangi arşive yerleşsin?");
        if (archive is null) return;
        if (Inbox.Problem(folder, archive) is { } problem) { ErrorMessage = problem; return; }
        if (!_s.Dialogs.Confirm("Gelen kutusu",
                $"Uygulama açıkken bu klasördeki fotoğraf ve videolar sormadan arşive yerleşir:\n{folder}\n→ {archive}\n\n" +
                "Şu anda içinde olanlar ve alt klasörleri de buna dahil; PDF ve öbür dosyalara dokunulmaz.\n\n" +
                "Arşivde zaten olanlar _Tekrarlar'a gider, gelen kutusundakiler Geri Dönüşüm Kutusu'na. " +
                "Her yerleştirme Geri Al ile geri alınabilir. Açılsın mı?"))
            return;
        _settings.InboxFolder = folder;
        _settings.InboxArchive = archive;
        SaveInboxSetting();
    }

    /// <summary>Geri alınan dosyalar gelen kutusuna dönüyorsa kutu kapanır; yoksa birkaç saniye sonra yeniden yerleşirlerdi.</summary>
    void ReleaseInbox(IReadOnlyList<string> returning)
    {
        if (_settings.InboxFolder is not { } folder) return;
        if (!Inbox.Returns(folder, returning)) return;
        var archive = _settings.InboxArchive;
        (_settings.InboxFolder, _settings.InboxArchive) = (null, null);
        try { _s.Settings.Save(_settings); }
        catch (Exception ex)
        {
            // Yalnız bellekte kapansaydı sonraki açılışta geri alınan dosyalar yeniden taşınırdı.
            (_settings.InboxFolder, _settings.InboxArchive) = (folder, archive);
            throw new IOException("Gelen kutusu kapatılamadığı için geri alma başlamadı: " + ex.Message, ex);
        }
        _inbox.Reset();
        ErrorMessage = "Gelen kutusu kapatıldı: geri alınan dosyalar yeniden arşive yerleşmesin. Ana ekrandan yeniden açabilirsin.";
    }

    void TurnOffInbox()
    {
        _inboxStop?.Cancel(); // süren yerleştirme de durur
        _settings.InboxFolder = null;
        _settings.InboxArchive = null;
        SaveInboxSetting();
    }

    void SaveInboxSetting()
    {
        _inbox.Reset();
        try { _s.Settings.Save(_settings); }
        catch (Exception ex) { ErrorMessage = "Ayarlar kaydedilemedi: " + ex.Message; }
        if (CurrentPage is HomeViewModel) CurrentPage = NewHome();
    }

    /// <summary>
    /// Pencere gelen kutusunu yokladıkça çağırır. Yalnız Ana ekran ya da Zaman çizelgesi açıkken ve iş yokken; liste
    /// oturmuşsa (bkz. <see cref="InboxWatcher"/>) yerleştirir. Dönen görev yerleştirme bitince tamamlanır.
    /// </summary>
    public Task InboxTick(IReadOnlyList<InboxEntry> snapshot, DateTime utcNow)
    {
        if (_settings.InboxFolder is not { } folder || _settings.InboxArchive is not { } archive) return Task.CompletedTask;
        if (!InboxMayRun) return Task.CompletedTask;
        if (!_inbox.ShouldPlace(snapshot, utcNow)) return Task.CompletedTask;
        return _inboxRun = PlaceInbox(folder, archive, snapshot);
    }

    /// <summary>Pencere verir: bir onay ya da klasör seçici açıkken yerleştirme başlamaz (evet denince iki iş çakışırdı).</summary>
    public Func<bool> DialogOpen { get; set; } = () => false;

    /// <summary>Zaman çizelgesinde atma sürerken (<see cref="Locked"/>) başlamaz.</summary>
    bool InboxMayRun => !InboxBusy && !Locked && !DialogOpen() && CurrentPage is (HomeViewModel or TimelineViewModel);

    /// <summary>Arşiv yok iletisi gösterildi; arşiv geri gelene kadar yinelenmez.</summary>
    bool _inboxArchiveMissing;

    /// <summary>Son yerleştirmede yarım bir Düzenle işini bekleyen dosya kaldı.</summary>
    bool _inboxWaiting;

    /// <summary>Banttaki işin arşivi: ayar bu arada değişmiş olabilir.</summary>
    string? _inboxDoneArchive;

    /// <param name="settled">Yazılması bitmiş dosyalar: yalnız bunlar yerleşir, sonradan gelenler sonraki yoklamaya kalır.</param>
    async Task PlaceInbox(string folder, string archive, IReadOnlyList<InboxEntry> settled)
    {
        // Belirteç ilk beklemeden önce: pencere disk denetlenirken kapatılırsa yerleştirme hiç başlamasın.
        using var cts = _inboxCts = new CancellationTokenSource();
        var ct = cts.Token;
        // Yavaş disk pencereyi dondurmasın.
        var (exists, readOnly, turnedOff) = await Task.Run(() =>
            (Directory.Exists(archive), _s.ReadOnlyError([archive, folder]), TurnedOffOutside(folder)));
        if (ct.IsCancellationRequested || !InboxMayRun || _settings.InboxFolder != folder || _settings.InboxArchive != archive) return; // bu arada başka iş başladı
        if (turnedOff)
        {
            TurnOffInbox();
            ErrorMessage ??= "Gelen kutusu komut satırından Geri Al ile kapatıldı: geri alınan dosyalar yeniden arşive yerleşmesin. Ana ekrandan yeniden açabilirsin.";
            return;
        }
        // Çıkarılmış disk ya da taşınmış klasör: boş bir arşiv yaratılmaz, geri gelince sürer.
        if (!exists)
        {
            if (!_inboxArchiveMissing) ErrorMessage = "Gelen kutusu bekliyor, arşiv bulunamadı: " + archive;
            _inboxArchiveMissing = true;
            return;
        }
        _inboxArchiveMissing = false;
        if (readOnly is not null)
        {
            ErrorMessage = readOnly;
            _inbox.Placed(settled);
            return;
        }
        var opt = new PlanOptions
        {
            DestinationRoot = Path.GetFullPath(archive),
            SourceFolder = _settings.SourceFolder,
            RenameWithDate = _settings.RenameWithDate,
            AppendSourceToName = _settings.AppendSourceToName,
            SeparateRawFolder = _settings.SeparateRawFolder,
        };
        using var stop = _inboxStop = new CancellationTokenSource();
        InboxBusy = true;
        InboxText = "Gelen kutusu arşive yerleştiriliyor…";
        InboxJournal = null;
        _inboxDoneArchive = archive;
        try
        {
            var r = await Task.Run(() => Inbox.Place(folder, settled, opt, _s.Recycle, DateTime.Now, ct, stop.Token));
            _inbox.Placed(settled); // aynı hâliyle kalan dosya (kilitli, bekleyen) değişmedikçe denenmez
            Catalogs.Invalidate();
            InboxJournal = r.Journal;
            InboxText = r.Journal is null ? null : InboxSummary(r) + (stop.IsCancellationRequested ? " · gelen kutusu kapatıldı, kalanlara dokunulmadı" : "");
            if (r.Journal is not null && CurrentPage is TimelineViewModel { Month: null, Viewer: null, GalleryMarks: null or { HasMarked: false }, Folder: { } shown } tl
                && PathUtil.IsUnder(archive, shown))
                tl.RecountCommand.Execute(null); // açık sayım eskidi
            _inboxWaiting = r.Waiting > 0;
            if (r.Waiting > 0)
                ErrorMessage = $"Gelen kutusundaki {r.Waiting:N0} dosya yarım kalmış bir Düzenle işine ait, dokunulmadı. Düzenle'de o işi sürdür ya da bırak.";
            if (r.Kept > 0)
            {
                // Kaynağı kalan dosya her yeni dosyada kopya sayılıp _Tekrarlar'a bir daha düşerdi.
                ErrorMessage = null;
                TurnOffInbox();
                ErrorMessage ??= $"Gelen kutusu kapatıldı: {r.Kept:N0} dosya arşive kopyalandı ama çöpe gönderilemedi, gelen kutusunda duruyor.";
            }
        }
        catch (OperationCanceledException) { InboxText = null; }
        catch (Exception ex)
        {
            InboxText = null;
            ErrorMessage = "Gelen kutusu yerleştirilemedi: " + ex.Message;
            _inbox.Placed(settled);
        }
        finally
        {
            _inboxStop = null;
            InboxBusy = false;
        }
    }

    /// <summary>Uygulama açıkken komut satırından Geri Al ayar dosyasında kutuyu kapattı (<see cref="Inbox.TurnOffFor"/>).</summary>
    bool TurnedOffOutside(string folder)
    {
        var stored = _s.Settings.Load();
        return !_s.Settings.LoadFailed && stored.InboxFolder != folder;
    }

    static string InboxSummary(InboxResult r)
    {
        var text = $"Gelen kutusundan {r.Moved:N0} dosya arşive yerleşti";
        if (r.Duplicates > 0) text += $" · {r.Duplicates:N0} kopya _Tekrarlar'a";
        if (r.Errors.Count(e => e.Contains(Executor.ChangedNote, StringComparison.Ordinal)) is > 0 and var changed)
            text += $" · {changed:N0} dosya bu sırada değişti, yeni hâli ayrıca yerleşecek";
        if (r.Failed > 0) text += $" · {r.Failed:N0} dosya taşınamadı, gelen kutusunda kaldı";
        return text;
    }

    [RelayCommand]
    void DismissInbox()
    {
        if (InboxBusy) return;
        InboxText = null;
        InboxJournal = null;
    }

    [RelayCommand]
    void OpenInboxArchive()
    {
        if (_inboxDoneArchive is { } a) _s.Shell.OpenFolder(a);
    }

    [RelayCommand]
    async Task UndoInbox()
    {
        if (InboxJournal is not { } j || Locked || InboxBusy || !MayLeave()) return;
        Flow?.FlushReviews();
        await UndoJournal(j, DismissInbox);
    }
}

public enum CloseDecision { Close, Stay, WaitThenClose }
