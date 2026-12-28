using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FotoDuzenleyici.ViewModels;

/// <summary>
/// Uygulama içi görüntüleyici. Açan ekranın gösterdiği karolar üzerinde gezer: galeriden açılınca bütün arşiv
/// (serileri toplu ise her seri tek öğe), ay görünümünden açılınca o ay. Seri öğesinde ilk kare gösterilir, ↑ ↓
/// seri içinde gezer. Delete işaretler (<see cref="MarkSession"/>); döndürme yalnız JPEG'in yön etiketini değiştirir.
/// </summary>
public sealed partial class ViewerViewModel : ObservableObject
{
    readonly Services _s;
    readonly AppSettings _settings;
    readonly string _root;
    readonly Func<string, MediaDetails>? _readInfo;
    readonly Func<DateTime> _now;
    IReadOnlyList<MonthPhoto> _items;
    int _index;
    int _infoGeneration;
    MediaDetails _details = MediaDetails.Empty;

    /// <param name="items">Gezinme listesi (yığın başı ise tek öğe sayılır).</param>
    /// <param name="start">Açılacak kare; bir yığının gizli karesi de olabilir.</param>
    /// <param name="root">Döndürme günlüğü bu kökün <c>_Gunluk</c> klasörüne yazılır.</param>
    /// <param name="readInfo">Test kancası: verilirse bilgi eşzamanlı okunur; null → <see cref="MediaInfo.Read"/> arka planda.</param>
    public ViewerViewModel(Services s, AppSettings settings, IReadOnlyList<MonthPhoto> items, MonthPhoto start,
        MarkSession marks, string root, Func<string, MediaDetails>? readInfo = null, Func<DateTime>? now = null)
    {
        _s = s;
        _settings = settings;
        _items = items;
        _root = root;
        _readInfo = readInfo;
        _now = now ?? (() => DateTime.Now);
        Marks = marks;
        isInfoOpen = settings.ViewerInfoOpen;
        Show(start);
    }

    public MarkSession Marks { get; }
    public IReadOnlyList<MonthPhoto> Items => _items;

    /// <summary>Listedeki öğe (yığın başı ya da tek kare).</summary>
    [ObservableProperty] private MonthPhoto? item;

    /// <summary>Gösterilen kare.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Position), nameof(HasBurst), nameof(BurstPosition), nameof(Next1), nameof(IsVideo),
        nameof(HasRaw), nameof(RawName), nameof(DisplayFile), nameof(Folder))]
    private MonthPhoto? current;

    /// <summary>"3 / 1.284".</summary>
    public string Position => _items.Count > 0 && Current is not null ? $"{_index + 1:N0} / {_items.Count:N0}" : "";

    public bool HasBurst => Current?.InBurst == true;

    /// <summary>"3 / 12".</summary>
    public string BurstPosition => Current is { InBurst: true } c ? $"{IndexIn(c.Burst, c) + 1:N0} / {c.Burst.Count:N0}" : "";

    /// <summary>Sıradaki öğenin ilk karesi (büyük resmi önceden çözmek için).</summary>
    public MonthPhoto? Next1 => _index + 1 < _items.Count ? FirstFrame(_items[_index + 1]) : null;

    public bool IsVideo => Current?.IsVideo == true;
    public bool HasRaw => Current?.HasRaw == true;
    /// <summary>RAW eşinin adı (bilgi panelinde); eş yoksa null.</summary>
    public string? RawName => Current is { HasRaw: true } c ? c.Raws[0].FileName : null;
    public string? Folder => Current is { } c ? Path.GetDirectoryName(c.File.Path) : null;

    static MonthPhoto FirstFrame(MonthPhoto item) => item.IsStack ? item.Burst[0] : item;

    static int IndexIn(IReadOnlyList<MonthPhoto> list, MonthPhoto p)
    {
        for (int i = 0; i < list.Count; i++) if (ReferenceEquals(list[i], p)) return i;
        return -1;
    }

    /// <summary>Kareyi gösterir; liste öğesi ya da bir yığının karesi olabilir.</summary>
    void Show(MonthPhoto frame)
    {
        int i = IndexIn(_items, frame);
        if (i < 0)
            for (int k = 0; k < _items.Count && i < 0; k++)
                if (_items[k].IsStack && IndexIn(_items[k].Burst, frame) >= 0) i = k;
        if (i < 0)
        {
            if (_items.Count == 0) { _index = 0; Item = null; Current = null; return; }
            i = 0;
            frame = FirstFrame(_items[0]);
        }
        _index = i;
        Item = _items[i];
        Current = frame;
    }

    void GoTo(int i)
    {
        if (i < 0 || i >= _items.Count) return;
        Show(FirstFrame(_items[i]));
    }

    /// <summary>Atma sonrası liste değişti; <paramref name="show"/> gösterilir (yoksa ilk öğe).</summary>
    public void ReplaceItems(IReadOnlyList<MonthPhoto> items, MonthPhoto? show)
    {
        _items = items;
        OnPropertyChanged(nameof(Items));
        if (items.Count == 0) { _index = 0; Item = null; Current = null; }
        else Show(show ?? FirstFrame(items[0]));
        OnPropertyChanged(nameof(Position));
        OnPropertyChanged(nameof(Next1));
    }

    partial void OnCurrentChanged(MonthPhoto? value)
    {
        ShowingRaw = false;
        RotateError = null;
        VideoFailed = false;
        LoadInfo();
        UpdateRotate();
    }

    // ── Gezinme ──────────────────────────────────────────────────

    [RelayCommand] void Next() => GoTo(_index + 1);
    [RelayCommand] void Previous() => GoTo(_index - 1);
    [RelayCommand] void First() => GoTo(0);
    [RelayCommand] void Last() => GoTo(_items.Count - 1);

    [RelayCommand] void BurstNext() => BurstMove(+1);
    [RelayCommand] void BurstPrevious() => BurstMove(-1);

    void BurstMove(int step)
    {
        if (Current is not { InBurst: true } c) return;
        int i = IndexIn(c.Burst, c) + step;
        if (i >= 0 && i < c.Burst.Count) Show(c.Burst[i]);
    }

    /// <summary>Şeritte kareye tıklama.</summary>
    [RelayCommand]
    void ShowFrame(MonthPhoto? frame)
    {
        if (frame is not null && Current is { InBurst: true } c && IndexIn(c.Burst, frame) >= 0) Show(frame);
    }

    /// <summary>Yığında son kare değilse serinin sonraki karesi, değilse sonraki öğe.</summary>
    void Advance()
    {
        if (Item is { IsStack: true } && Current is { InBurst: true } c && IndexIn(c.Burst, c) + 1 < c.Burst.Count) BurstMove(+1);
        else Next();
    }

    // ── İşaret ───────────────────────────────────────────────────

    /// <summary>Delete: gösterilen kareyi işaretler ya da işareti kaldırır, sonrakine geçer.</summary>
    [RelayCommand]
    void MarkAndNext()
    {
        if (Current is null || Marks.IsDiscarding) return;
        Current.Marked = !Current.Marked;
        Advance();
    }

    /// <summary>Sola sürükleme: atılsın.</summary>
    [RelayCommand]
    void DiscardAndNext()
    {
        if (Current is null || Marks.IsDiscarding) return;
        Current.Marked = true;
        Advance();
    }

    /// <summary>Sağa sürükleme: kalsın.</summary>
    [RelayCommand]
    void KeepAndNext()
    {
        if (Current is null || Marks.IsDiscarding) return;
        Current.Marked = false;
        Advance();
    }

    [RelayCommand]
    void ToggleKeepRaw() => Marks.ToggleKeepRaw(Current);

    // ── RAW ──────────────────────────────────────────────────────

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayFile))]
    private bool showingRaw;

    /// <summary>Ekranda çözülecek dosya: RAW gösteriliyorsa RAW eşi.</summary>
    public MediaFile? DisplayFile => Current is null ? null : ShowingRaw && Current.HasRaw ? Current.Raws[0] : Current.File;

    partial void OnShowingRawChanged(bool value) => UpdateRotate();

    /// <summary>Space: JPG ↔ RAW (RAW eşi varsa).</summary>
    [RelayCommand]
    void ToggleRaw()
    {
        if (Current?.HasRaw == true) ShowingRaw = !ShowingRaw;
    }

    // ── Bilgi paneli ─────────────────────────────────────────────

    [ObservableProperty] private bool isInfoOpen;

    partial void OnIsInfoOpenChanged(bool value)
    {
        _settings.ViewerInfoOpen = value;
        _s.Settings.TrySave(_settings);
    }

    [RelayCommand] void ToggleInfo() => IsInfoOpen = !IsInfoOpen;

    [ObservableProperty] private IReadOnlyList<InfoLine> infoRows = Array.Empty<InfoLine>();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenMapCommand))]
    private string? coordinates;

    void LoadInfo()
    {
        int gen = ++_infoGeneration;
        _details = MediaDetails.Empty;
        Coordinates = null;
        if (Current is not { } c) { InfoRows = Array.Empty<InfoLine>(); return; }
        InfoRows = InfoLines.Build(c.File, _details);
        if (_readInfo is not null) { SetDetails(_readInfo(c.File.Path)); return; }
        var path = c.File.Path;
        _ = Task.Run(() => MediaInfo.Read(path)).ContinueWith(t =>
        {
            if (gen == _infoGeneration && t.IsCompletedSuccessfully) SetDetails(t.Result);
        }, UiScheduler());
    }

    /// <summary>UI bağlamı varsa ona, yoksa (testler) varsayılana döner.</summary>
    static TaskScheduler UiScheduler() =>
        SynchronizationContext.Current is null ? TaskScheduler.Default : TaskScheduler.FromCurrentSynchronizationContext();

    void SetDetails(MediaDetails d)
    {
        _details = d;
        if (Current is { } c) InfoRows = InfoLines.Build(c.File, d);
        Coordinates = MapLink.Coordinates(d);
    }

    [RelayCommand(CanExecute = nameof(HasMap))]
    void OpenMap()
    {
        if (MapLink.For(_details) is { } url) _s.Shell.OpenUrl(url);
    }

    bool HasMap() => Coordinates is not null;

    [RelayCommand]
    void RevealFile()
    {
        if (Current is { } c) _s.Shell.RevealFile(c.File.Path);
    }

    /// <summary>Windows'un varsayılan uygulamasında açar (oynatılamayan video için de).</summary>
    [RelayCommand]
    void OpenDefault()
    {
        if (DisplayFile is { } f) _s.Shell.OpenFile(f.Path);
    }

    /// <summary>Görünüm yazar: video Windows'ta oynatılamadı.</summary>
    [ObservableProperty] private bool videoFailed;

    // ── Döndürme ─────────────────────────────────────────────────

    [ObservableProperty] private bool canRotate;
    /// <summary>Döndürme kapalıysa nedeni (düğme ipucu).</summary>
    [ObservableProperty] private string? rotateReason;
    /// <summary>Son döndürme hatası; başka kareye geçince temizlenir.</summary>
    [ObservableProperty] private string? rotateError;

    /// <summary>Bu açılıştaki döndürme günlüğü; ilk döndürmeden önce null.</summary>
    public string? JournalPath { get; private set; }

    /// <summary>Bir dosyanın yönü değişti: küçük resim ve büyük resim yenilenmeli.</summary>
    public event Action<MediaFile>? FileRotated;

    readonly Dictionary<string, bool> _writable = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Dosyanın klasörüne yazılamıyorsa ileti; klasör başına bir kez denenir.</summary>
    string? WritableReason(string path)
    {
        var dir = Path.GetDirectoryName(path) ?? path;
        if (!_writable.TryGetValue(dir, out var ok)) _writable[dir] = ok = _s.Writable(dir);
        return ok ? null : $"{Services.ReadOnlyMessage}: {dir}";
    }

    void UpdateRotate()
    {
        string? reason = Current switch
        {
            null => "",
            { IsVideo: true } => "Videolar döndürülmez",
            _ when ShowingRaw || Current.File.Kind == FileKind.Raw => "RAW döndürülmez",
            _ => OrientationWriter.Check(Current.File.Path) is { Ok: false } c ? c.Reason : WritableReason(Current.File.Path),
        };
        CanRotate = reason is null;
        RotateReason = reason;
    }

    [RelayCommand] void RotateRight() => Rotate(OrientOp.RotateRight);
    [RelayCommand] void RotateLeft() => Rotate(OrientOp.RotateLeft);
    [RelayCommand] void Mirror() => Rotate(OrientOp.MirrorHorizontal);

    void Rotate(OrientOp op)
    {
        if (Current is not { } c) return;
        if (_s.Busy is { } busy) { RotateError = busy; return; }
        UpdateRotate();
        if (!CanRotate)
        {
            if (!c.IsVideo) RotateError = RotateReason;
            return;
        }
        var f = c.File;
        int from = f.Orientation, to = Orientation.Compose(from, op);
        var check = OrientationWriter.Check(f.Path);
        if (!check.Ok)
        {
            RotateError = check.Reason;
            return;
        }
        if (check.Current != from)
        {
            // Günlüğe yazılsaydı Geri Al, başka programın yaptığı döndürmeyi bozardı.
            RotateError = "Fotoğrafın yönü başka bir programda değişmiş; klasörü yeniden aç";
            return;
        }
        // Önce günlük: kesinti olsa da değişiklik Geri Al'dan ve yedekten kaçmasın.
        var journal = JournalPath ?? RotationJournal.NewPath(_root, _now());
        try
        {
            RotationJournal.Append(journal, new RotationEntry(f.Path, check.Offset, from, to, DateTime.UtcNow));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            RotateError = "Günlüğe yazılamadığı için döndürülmedi: " + ex.Message;
            return;
        }
        JournalPath = journal;
        if (OrientationWriter.Write(f.Path, from, to) is { } err)
        {
            RotateError = err;
            return;
        }
        RotateError = null;
        f.Orientation = to;
        InfoRows = InfoLines.Build(f, _details);
        FileRotated?.Invoke(f);
    }

    // ── Kapanış ──────────────────────────────────────────────────

    public event Action? CloseRequested;

    [RelayCommand] void Close() => CloseRequested?.Invoke();
}
