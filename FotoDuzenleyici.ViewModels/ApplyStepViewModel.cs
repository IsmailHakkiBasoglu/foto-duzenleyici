using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FotoDuzenleyici.ViewModels;

public enum ApplyMode { Run, Resume, Undo }

/// <summary>3a/3b: uygulanıyor (ilerleme, Durdur) ve bitti (sonuç, hatalar, Geri Al).</summary>
public sealed partial class ApplyStepViewModel : ObservableObject
{
    public const int EtaAfter = 20;

    readonly Services _s;
    CancellationTokenSource? _cts;

    public ApplyStepViewModel(Services s, string archive)
    {
        _s = s;
        Archive = archive;
    }

    public string Archive { get; }

    /// <summary>Bitti ekranındaki düğme: Temizle'de (ya da temizlik günlüğünün Geri Al'ında) _Ayiklananlar açılır.</summary>
    /// <summary>Geri Al onay metni, günlüğün türüne göre.</summary>
    public static string UndoText(string journal) => IsCleanFolder(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(journal))) ?? "")
        ? "Bu temizlik geri alınır: Ayıklananlar eski yerlerine taşınır; hiçbir şey silinmez. Devam edilsin mi?"
        : "Bu günlükteki dosyalar doğrulanarak eski yerlerine döner; arşivdeki kopyaları Geri Dönüşüm Kutusu'na gider. Devam edilsin mi?";

    static bool IsCleanFolder(string folder) => Path.GetFileName(Path.TrimEndingDirectorySeparator(folder))
        .Equals(CleanSession.RejectsFolder, StringComparison.OrdinalIgnoreCase);

    public string OpenTitle => IsClean ? "Ayıklananları aç" : "Arşivi aç";

    /// <summary>Temizle işi (ya da temizlik günlüğünün Geri Al'ı): klasör _Ayiklananlar.</summary>
    public bool IsClean => IsCleanFolder(Archive);

    [ObservableProperty] private ApplyMode mode;
    [ObservableProperty] private bool isRunning;
    [ObservableProperty] private bool stopped;
    [ObservableProperty] private int done;
    [ObservableProperty] private int total;
    [ObservableProperty] private string? current;
    [ObservableProperty] private TimeSpan? remaining;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DoneCount), nameof(FailedCount), nameof(SkippedCount), nameof(Errors))]
    private ExecuteResult? result;

    // ExecuteResult sayıları alan (field); WPF yalnız özelliklere bağlanır.
    public int DoneCount => Result?.Done ?? 0;
    public int FailedCount => Result?.Failed ?? 0;
    public int SkippedCount => Result?.Skipped ?? 0;
    public IReadOnlyList<string> Errors => Result?.Errors ?? (IReadOnlyList<string>)Array.Empty<string>();
    [ObservableProperty] private string journal = "";
    /// <summary>Durdurulduysa günlükte bekleyen dosya sayısı (Onayla ekranında devam ettirilebilir).</summary>
    [ObservableProperty] private int pendingAfterStop;
    [ObservableProperty] private string? errorMessage;

    /// <summary>Test kancası: her ilerleme bildiriminde (yapılan sayı), arka plan iş parçacığında.</summary>
    internal Action<int>? OnProgressForTest { get; set; }

    /// <summary>Test kancası: işlem, iptal edilmiş bir belirteçle başlar.</summary>
    internal bool CancelBeforeStartForTest { get; set; }

    /// <param name="move">true: Temizle; kopyalanmaz, aynı disk içinde yeri değişir.</param>
    /// <param name="roots">Düzenle'nin kaynak klasörleri ya da Temizle'nin kökleri: günlüğe kök olarak yazılır; kaynaktan
    /// bir şey kalkacaksa (çöp, taşıma) yazılabilir olmaları denetlenir.</param>
    public Task RunAsync(IReadOnlyList<PlanItem> items, string journal, bool recycle, bool move = false,
        IReadOnlyList<string>? roots = null)
    {
        var mustWrite = new List<string> { Archive };
        if ((recycle || move) && roots is not null) mustWrite.AddRange(roots);
        return Execute(ApplyMode.Run, journal, mustWrite, null,
            (prog, ct, _) => new Executor(journal, _s.Recycle, roots).Run(items, recycle, prog, ct, move));
    }

    public Task ResumeAsync(string journal) =>
        Execute(ApplyMode.Resume, journal, [JournalRoots.HomeOf(journal)], journal,
            (prog, ct, locate) => new Executor(journal, _s.Recycle).WithLocate(locate).Resume(prog, ct));

    /// <summary>Geri alma başlıyor: dosyaların döneceği yollar (kökler sorulduktan sonra). Kabuk gelen kutusunu kapatabilir.</summary>
    public event Action<IReadOnlyList<string>>? UndoStarting;

    public Task UndoAsync(string journal) =>
        Execute(ApplyMode.Undo, journal, [JournalRoots.HomeOf(journal)], journal,
            (prog, ct, locate) => Executor.Undo(journal, prog, ct, _s.Recycle, locate),
            async locate =>
            {
                if (UndoStarting is null || !File.Exists(journal)) return;
                UndoStarting(await Task.Run(() => Executor.FinalStates(journal, locate).Select(e => e.Source).ToList()));
            });

    /// <summary>
    /// Günlüğün bu bilgisayarda bulunamayan köklerini kullanıcıya sorar (arayüz iş parçacığında, iş başlamadan).
    /// Vazgeçilen kökün satırları atlanır ve sonuçta raporlanır.
    /// </summary>
    Func<string, string?> AskMissingRoots(string journal)
    {
        var map = new Dictionary<string, string?>();
        IReadOnlyList<string> missing;
        try { missing = Executor.UnresolvedRoots(journal); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { missing = []; }
        foreach (var root in missing)
            map[root] = _s.Folders.PickFolder($"Bu klasör bu bilgisayarda nerede? {root}");
        return root => map.GetValueOrDefault(root);
    }

    public const string NotFoundPrefix = "Bu bilgisayarda bulunamadı, atlandı: ";

    async Task Execute(ApplyMode mode, string journal, IEnumerable<string> mustWrite, string? existingJournal,
        Func<IProgress<(int, int, string)>, CancellationToken, Func<string, string?>, ExecuteResult> work,
        Func<Func<string, string?>, Task>? before = null)
    {
        if (IsRunning) return;
        Mode = mode; Journal = journal;
        Stopped = false; Result = null; ErrorMessage = null; PendingAfterStop = 0;
        Done = 0; Total = 0; Current = null; Remaining = null;
        if (_s.ReadOnlyError(mustWrite) is { } ro) { ErrorMessage = ro; return; }
        Func<string, string?> locate = existingJournal is null ? _ => null : AskMissingRoots(existingJournal);
        IsRunning = true;
        _cts = new CancellationTokenSource();
        if (CancelBeforeStartForTest) _cts.Cancel();
        var ct = _cts.Token;
        var sw = Stopwatch.StartNew();
        var prog = new Progress<(int d, int t, string c)>(p =>
        {
            Done = p.d; Total = p.t; Current = p.c;
            Remaining = Eta(p.d, p.t, sw.Elapsed);
        });
        try
        {
            if (before is not null) await before(locate);
            var hook = OnProgressForTest;
            IProgress<(int, int, string)> report = hook is null ? prog : new Tap(prog, hook);
            var r = await Task.Run(() => work(report, ct, locate));
            foreach (var root in r.NotFoundHere) r.Errors.Add(NotFoundPrefix + root);
            Result = r;
            Done = Total;
        }
        catch (OperationCanceledException)
        {
            Stopped = true;
            if (mode != ApplyMode.Undo && File.Exists(journal))
            {
                Result = FromJournal(journal);
                PendingAfterStop = Executor.Pending(journal).Count;
            }
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally
        {
            Remaining = null;
            IsRunning = false;
            _cts = null;
        }
    }

    /// <summary>İptalde Executor kısmi sonucu döndürmez; günlükteki son durumlardan hesaplanır.</summary>
    static ExecuteResult FromJournal(string journal)
    {
        var r = new ExecuteResult();
        foreach (var e in Executor.FinalStates(journal))
            switch (e.State)
            {
                case "Copied" or "Recycled" or "Moved": r.Done++; break;
                case "Failed": r.Failed++; r.Errors.Add($"{e.Source}: {e.Error}"); break;
                case "Skipped": r.Skipped++; break;
            }
        return r;
    }

    /// <summary>İlk <see cref="EtaAfter"/> işlemden sonra: geçen süre / yapılan × kalan.</summary>
    public static TimeSpan? Eta(int done, int total, TimeSpan elapsed) =>
        done < EtaAfter || total <= done ? null : TimeSpan.FromTicks(elapsed.Ticks / done * (total - done));

    sealed class Tap(IProgress<(int, int, string)> inner, Action<int> hook) : IProgress<(int, int, string)>
    {
        public void Report((int, int, string) v) { hook(v.Item1); inner.Report(v); }
    }

    [RelayCommand]
    void Cancel() => _cts?.Cancel();

    /// <summary>Durdur istendi, iş henüz bitmedi.</summary>
    public bool IsCancellationRequested => _cts?.IsCancellationRequested == true;

    [RelayCommand]
    async Task Undo()
    {
        if (IsRunning || string.IsNullOrEmpty(Journal)) return;
        if (!_s.Dialogs.Confirm("Geri Al", UndoText(Journal)))
            return;
        // Durdurulmuş bir işte kalanlar: geri alınan işin "yarım" sayılıp sonra Devam et diye önerilmemesi için
        // bırakılır (dosyalarına dokunulmaz).
        var journal = Journal;
        if (_s.ReadOnlyError([JournalRoots.HomeOf(journal)]) is { } ro) { ErrorMessage = ro; return; }
        if (File.Exists(journal) && Executor.Pending(journal).Count > 0)
        {
            try { Executor.Abandon(journal); }
            catch (Exception ex) { ErrorMessage = ex.Message; return; }
        }
        await UndoAsync(journal);
    }

    [RelayCommand]
    void OpenArchive() => _s.Shell.OpenFolder(Archive);

    /// <summary>Durdurulan işi yeniden taramadan, aynı günlükten sürdürür.</summary>
    [RelayCommand]
    async Task Resume()
    {
        if (IsRunning || !Stopped || Mode == ApplyMode.Undo || string.IsNullOrEmpty(Journal)) return;
        await ResumeAsync(Journal);
    }
}
