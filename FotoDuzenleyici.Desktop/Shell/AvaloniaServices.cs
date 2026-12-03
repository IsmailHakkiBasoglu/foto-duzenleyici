using Avalonia.Platform.Storage;
using Avalonia.Threading;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Hizmet arayüzlerinin Avalonia uygulamaları. Seçiciler ve iletiler modaldır; sonuç gelene kadar bekler.</summary>
public sealed class AvaloniaServices : IFolderPicker, IFilePicker, IDialogs, IShell
{
    static IStorageProvider? Storage => WindowStack.Top?.StorageProvider;

    public string? PickFolder(string title, string? initial = null) => Storage is { } sp ? UiWait.Run(PickFolderAsync(sp, title, initial)) : null;

    static async Task<string?> PickFolderAsync(IStorageProvider sp, string title, string? initial)
    {
        var o = new FolderPickerOpenOptions { Title = title, AllowMultiple = false };
        if (!string.IsNullOrEmpty(initial) && Directory.Exists(initial)) o.SuggestedStartLocation = await sp.TryGetFolderFromPathAsync(initial);
        var r = await sp.OpenFolderPickerAsync(o);
        return r.Count > 0 ? r[0].TryGetLocalPath() : null;
    }

    public string? OpenJournal(string? initialDir) => Storage is { } sp ? UiWait.Run(OpenJournalAsync(sp, initialDir)) : null;

    static async Task<string?> OpenJournalAsync(IStorageProvider sp, string? initialDir)
    {
        var o = new FilePickerOpenOptions
        {
            Title = "Geri alınacak işlem günlüğünü seç",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Günlük (*.jsonl)") { Patterns = ["*.jsonl"] }],
        };
        if (initialDir is not null && Directory.Exists(initialDir)) o.SuggestedStartLocation = await sp.TryGetFolderFromPathAsync(initialDir);
        var r = await sp.OpenFilePickerAsync(o);
        return r.Count > 0 ? r[0].TryGetLocalPath() : null;
    }

    public string? SaveCsv(string suggestedName) => Storage is { } sp ? UiWait.Run(SaveCsvAsync(sp, suggestedName)) : null;

    static async Task<string?> SaveCsvAsync(IStorageProvider sp, string name)
    {
        var f = await sp.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = name,
            DefaultExtension = "csv",
            FileTypeChoices = [new FilePickerFileType("CSV") { Patterns = ["*.csv"] }],
        });
        return f?.TryGetLocalPath();
    }

    public bool Confirm(string title, string message) => MessageDialog.Confirm(title, message);
    public void Info(string title, string message) => MessageDialog.Info(title, message);
    public Answer Ask(string title, string message) => MessageDialog.Ask(title, message);

    public void OpenFile(string path)
    {
        try { PlatformShell.Open(path); }
        catch (Exception ex) { Info("Dosya açılamadı", ex.Message); }
    }

    public void OpenUrl(string url)
    {
        try { PlatformShell.Open(url); }
        catch (Exception ex) { Info("Tarayıcı açılamadı", ex.Message); }
    }

    public void RevealFile(string path)
    {
        if (File.Exists(path)) PlatformShell.Start(PlatformShell.Reveal(path, PlatformShell.Mac), PlatformShell.Mac);
        else OpenFolder(Path.GetDirectoryName(path) ?? path);
    }

    public void OpenFolder(string path)
    {
        if (Directory.Exists(path)) PlatformShell.Start(PlatformShell.OpenFolder(path, PlatformShell.Mac), PlatformShell.Mac);
    }

    /// <summary>Eski pencere yalnız WPF uygulamasında; bu arayüzde menüde de yok.</summary>
    public void OpenClassic(ClassicStart? start) => Info("Klasik görünüm", "Klasik görünüm yalnız Windows'taki eski pencerede var.");

    public static long FreeSpace(string path) => Volumes.FreeSpace(path) ?? long.MaxValue;

    public static Services Create()
    {
        var s = new AvaloniaServices();
        return new Services(s, s, s, s, new JsonSettingsStore(JsonSettingsStore.DefaultPath), FreeSpace, Schedule: Later, Compare: new AvaloniaCompare());
    }

    /// <summary>Arayüz iş parçacığında, gecikmeyle tek sefer. Dispose bekleyeni iptal eder.</summary>
    public static IDisposable Later(TimeSpan delay, Action work)
    {
        var t = new DispatcherTimer { Interval = delay };
        t.Tick += (_, _) => { t.Stop(); work(); };
        t.Start();
        return new Stopper(t);
    }

    sealed class Stopper(DispatcherTimer t) : IDisposable { public void Dispose() => t.Stop(); }
}
