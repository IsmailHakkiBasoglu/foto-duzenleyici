using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

/// <summary>ViewModel testleri için sahte hizmetler: seçiciler sıradaki yanıtı döner, onay sabit yanıtlıdır.</summary>
sealed class FakeFolders : IFolderPicker
{
    public Queue<string?> Next { get; } = new();
    public string? PickFolder(string title, string? initial = null) => Next.Count > 0 ? Next.Dequeue() : null;
}

sealed class FakeFiles : IFilePicker
{
    public string? Journal; public string? Csv;
    public string? InitialDir;
    public string? OpenJournal(string? initialDir) { InitialDir = initialDir; return Journal; }
    public string? SaveCsv(string suggestedName) => Csv;
}

sealed class FakeDialogs : IDialogs
{
    public bool Answer = true;
    public List<string> Asked { get; } = new();
    public List<string> Infos { get; } = new();
    public bool Confirm(string title, string message) { Asked.Add(title + ": " + message); return Answer; }
    public void Info(string title, string message) => Infos.Add(title + ": " + message);
    public ViewModels.Answer NextAsk = ViewModels.Answer.Yes;
    public int AskedCount;
    public ViewModels.Answer Ask(string title, string message) { AskedCount++; Asked.Add(title + ": " + message); return NextAsk; }
}

sealed class FakeShell : IShell
{
    public List<string> Opened { get; } = new();
    public int Classic;
    public List<ClassicStart?> Starts { get; } = new();
    public void OpenFolder(string path) => Opened.Add(path);
    public void OpenClassic(ClassicStart? start) { Classic++; Starts.Add(start); }
    public List<string> Files { get; } = new();
    public void OpenFile(string path) => Files.Add(path);
    public List<string> Urls { get; } = new();
    public void OpenUrl(string url) => Urls.Add(url);
    public List<string> Revealed { get; } = new();
    public void RevealFile(string path) => Revealed.Add(path);
}

sealed class MemorySettings : ISettingsStore
{
    public AppSettings Stored = new();
    public int Saves;
    public bool LoadFailed { get; set; }
    public AppSettings Load() => Stored;
    public bool ThrowOnSave;
    public void Save(AppSettings s) { if (ThrowOnSave) throw new IOException("ayarlar.json kilitli"); Stored = s; Saves++; }
}

sealed class Fakes
{
    public FakeFolders Folders = new();
    public FakeFiles Files = new();
    public FakeDialogs Dialogs = new();
    public FakeShell Shell = new();
    public MemorySettings Settings = new();
    public long Free = long.MaxValue;
    public Action<string>? Recycle;

    public Func<string, long>? FreeFn;
    /// <summary>Her Fakes kendi geçici klasöründe: testler kullanıcının karar ve önbellek dosyalarına dokunmaz.</summary>
    public CachePaths Caches = Temp();
    public Func<TimeSpan, Action, IDisposable>? Schedule = null;

    static CachePaths Temp()
    {
        var d = Path.Combine(Path.GetTempPath(), "fd_caches_" + Guid.NewGuid().ToString("N"));
        return new CachePaths(Path.Combine(d, "kararlar.json"), Path.Combine(d, "iz.bin"), Path.Combine(d, "netlik.bin"));
    }
    public FakeBin Bin = new();
    /// <summary>Yazılabilir disk denetimi; null → gerçek deneme (PathUtil.CanWrite).</summary>
    public Func<string, bool>? CanWrite;
    public Services Services => new(Folders, Files, Dialogs, Shell, Settings, FreeFn ?? (_ => Free), Recycle, Caches, Schedule, null, Bin, CanWrite);
}

/// <summary>Sahte Geri Dönüşüm Kutusu: gönderilen dosyayı siler (gerçek kutuya dokunmaz), çağrıları kaydeder.</summary>
sealed class FakeBin : FotoDuzenleyici.Core.IRecycleBin
{
    public Func<string, long, bool> Can = (_, _) => true;
    public Func<string, bool>? SendFunc;
    public List<string> Sent { get; } = new();
    public bool CanRecycle(string path, long size) => Can(path, size);
    public bool Send(string path)
    {
        lock (Sent) Sent.Add(path);
        if (SendFunc is not null) return SendFunc(path);
        File.Delete(path);
        return true;
    }
}
