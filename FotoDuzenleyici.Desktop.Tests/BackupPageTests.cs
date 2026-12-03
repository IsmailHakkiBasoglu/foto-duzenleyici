using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FotoDuzenleyici.Desktop.Shell;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

/// <summary>Yedekle sayfası pencerede: klasör seçimi, özet, kopyalama ve doğrulama.</summary>
public class BackupPageTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_avbak_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();
    readonly string _arc, _bak;

    public BackupPageTests()
    {
        _arc = Path.Combine(_tmp, "arsiv");
        _bak = Path.Combine(_tmp, "yedek");
        Directory.CreateDirectory(Path.Combine(_arc, "2024", "2024-03"));
        File.WriteAllText(Path.Combine(_arc, "2024", "2024-03", "a.jpg"), "aaaa");
        File.WriteAllText(Path.Combine(_arc, "2024", "2024-03", "b.jpg"), "bbbbbb");
        _f.Recycle = _ => { };
    }

    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    static ShellViewModel Vm(Window w) => (ShellViewModel)w.DataContext!;
    static BackupFlowViewModel Flow(Window w) => (BackupFlowViewModel)Vm(w).CurrentPage;

    /// <summary>Ana ekran → Yedekle → arşiv ve yedek seçilir → Tara.</summary>
    ShellWindow ToPreview()
    {
        var w = Ui.Show(new ShellWindow(new ShellViewModel(_f.Services, null)) { Height = 1000 });
        var home = (HomeViewModel)Vm(w).CurrentPage;
        Ui.Click(Ui.All<Button>(w).First(b => b.Command == home.StartBackupCommand));
        Assert.IsType<BackupFlowViewModel>(Vm(w).CurrentPage);
        Assert.Contains("Yedekle", Ui.Texts(w));

        var browse = Ui.All<Button>(w).Where(b => Ui.Text(b) == "Gözat…").ToList();
        _f.Folders.Next.Enqueue(_arc);
        Ui.Click(browse[0]);
        _f.Folders.Next.Enqueue(_bak);
        Ui.Click(browse[1]);
        Assert.Contains(_arc, Ui.Texts(w));
        Assert.Contains(_bak, Ui.Texts(w));

        Ui.Click(Ui.Button(w, "Tara"));
        Ui.WaitUntil(() => Flow(w).Step == BackupStep.Preview && !Flow(w).IsScanning);
        return w;
    }

    [AvaloniaFact]
    public void Backup_PreviewShowsNeededAndFree()
    {
        var w = ToPreview();
        var texts = Ui.Texts(w);
        Snap.Save(w, "backup-preview");
        Assert.Contains("Yedekleme özeti", texts);
        Assert.Contains(Flow(w).NeededText, texts);
        Assert.Contains(Flow(w).FreeText, texts);
        Assert.Contains("2", texts); // yeni
    }

    [AvaloniaFact]
    public void Backup_RunThenVerify_ShowsFinished()
    {
        var w = ToPreview();
        Ui.Click(Ui.Button(w, "Yedeklemeyi başlat"));
        Ui.WaitUntil(() => Flow(w).Step == BackupStep.Finished && Flow(w).RunningTask is { IsCompleted: true });
        Assert.Contains("Bitti", Ui.Texts(w));
        Assert.Contains(Flow(w).FinishedSummary, Ui.Texts(w));
        Assert.True(File.Exists(Path.Combine(_bak, "2024", "2024-03", "a.jpg")));

        Ui.Click(Ui.Button(w, "Yedeği doğrula"));
        Ui.WaitUntil(() => Flow(w).Step == BackupStep.Finished && Flow(w).Verification is not null && Flow(w).RunningTask is { IsCompleted: true });
        var summary = Flow(w).VerifySummary;
        Snap.Save(w, "backup-verified");
        Assert.StartsWith("2 sağlam · 0 eksik · 0 bozuk", summary);
        Assert.Contains(summary, Ui.Texts(w));
    }
}
