using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FotoDuzenleyici.Desktop.Shell;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

/// <summary>Düzenle / Temizle akışı pencerede, düğmelere tıklanarak; gerçek Core ve geçici klasörlerle.</summary>
public class OrganizeFlowViewTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_avflow_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();

    public OrganizeFlowViewTests()
    {
        var bin = Path.Combine(_tmp, "_cop");
        Directory.CreateDirectory(bin);
        _f.Recycle = p => File.Move(p, Path.Combine(bin, Guid.NewGuid().ToString("N") + Path.GetExtension(p)));
        Directory.CreateDirectory(Src);
        Directory.CreateDirectory(Arc);
    }

    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    string Src => Path.Combine(_tmp, "kaynak");
    string Arc => Path.Combine(_tmp, "arsiv");

    void Make(string name, DateTime t)
    {
        var p = Path.Combine(Src, name);
        File.WriteAllText(p, name);
        File.SetCreationTime(p, t); File.SetLastWriteTime(p, t);
    }

    ShellWindow Shell() => Ui.Show(new ShellWindow(new ShellViewModel(_f.Services, null)) { Height = 1000 });

    static ShellViewModel Vm(Window w) => (ShellViewModel)w.DataContext!;
    static OrganizeFlowViewModel Flow(Window w) => (OrganizeFlowViewModel)Vm(w).CurrentPage;

    /// <summary>Ana ekran → Düzenle → kaynak ve arşiv seçilir.</summary>
    ShellWindow OpenOrganize()
    {
        var w = Shell();
        Ui.Click(Ui.Button(w, "Başla →"));
        _f.Folders.Next.Enqueue(Src);
        Ui.Click(Ui.Button(w, "Klasör ekle"));
        _f.Folders.Next.Enqueue(Arc);
        Ui.Click(Ui.Button(w, "Seç…"));
        return w;
    }

    void ScanToConfirm(Window w)
    {
        Ui.Click(Ui.Button(w, "Tara ve incele →"));
        Ui.WaitUntil(() => Flow(w).Step == FlowStep.Review && !Flow(w).IsBusy);
        Snap.Save(w, "review");
        Ui.Click(Ui.Button(w, "Onay ekranına →"));
        Assert.Equal(FlowStep.Confirm, Flow(w).Step);
        Snap.Save(w, "confirm");
    }

    [AvaloniaFact]
    public void Folders_AddSource_UsesPicker()
    {
        var w = OpenOrganize();
        Assert.Single(Flow(w).Folders.Sources);
        Assert.Contains(Src, Ui.Texts(w));
    }

    [AvaloniaFact]
    public void Folders_ScanDisabled_WithoutSource()
    {
        var w = Shell();
        Ui.Click(Ui.Button(w, "Başla →"));
        Assert.False(Ui.Button(w, "Tara ve incele →").IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Apply_RunsAndShowsDone()
    {
        Make("a.pdf", new DateTime(2024, 3, 12));
        Make("b.pdf", new DateTime(2023, 12, 25));
        var w = OpenOrganize();
        ScanToConfirm(w);
        Ui.Click(Ui.Button(w, "Uygula · 2 işlem"));
        Ui.WaitUntil(() => Flow(w).ApplyTask is { IsCompleted: true });
        var texts = Ui.Texts(w);
        Snap.Save(w, "apply-done");
        Assert.Contains("Arşiv düzenlendi", texts);
        Assert.Contains("Başarılı", texts);
        Assert.Contains("2", texts);
    }

    [AvaloniaFact]
    public void Confirm_ShowsSpaceAndUnfinished()
    {
        Make("a.pdf", new DateTime(2024, 3, 12));
        Make("b.pdf", new DateTime(2023, 12, 25));
        var w = OpenOrganize();
        ScanToConfirm(w);
        var flow = Flow(w);
        flow.OnApplyProgressForTest = done => { if (done >= 1) Avalonia.Threading.Dispatcher.UIThread.Invoke(() => flow.Apply?.CancelCommand.Execute(null)); };
        Ui.Click(Ui.Button(w, "Uygula · 2 işlem"));
        Ui.WaitUntil(() => Flow(w).ApplyTask is { IsCompleted: true });
        Assert.True(Flow(w).Apply!.Stopped, "stopped=" + Flow(w).Apply!.Stopped + " done=" + Flow(w).Apply!.DoneCount + " texts=" + string.Join("|", Ui.Texts(w)));
        Assert.Contains("Durduruldu", Ui.Texts(w));

        Flow(w).OnApplyProgressForTest = null;
        Ui.Click(Ui.Button(w, "Yeni işlem"));
        ScanToConfirm(w);
        var texts = Ui.Texts(w);
        Assert.Contains(texts, t => t.StartsWith("Yarım kalmış bir işlem var:"));
        Assert.Contains(texts, t => t.StartsWith("Yer:"));
        Assert.True(Ui.Button(w, "Devam et").IsEffectivelyVisible);
        Assert.True(Ui.Button(w, "Vazgeç").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Close_WhileApplyRunning_AsksThenWaits()
    {
        Make("a.pdf", new DateTime(2024, 3, 12));
        Make("b.pdf", new DateTime(2023, 12, 25));
        var w = OpenOrganize();
        ScanToConfirm(w);
        using var gate = new ManualResetEventSlim();
        Flow(w).OnApplyProgressForTest = done => { if (done == 1) gate.Wait(TimeSpan.FromSeconds(10)); };
        Ui.Click(Ui.Button(w, "Uygula · 2 işlem"));
        Ui.WaitUntil(() => Flow(w).Apply?.IsRunning == true);

        _f.Dialogs.Answer = true;
        w.Close();
        Ui.WaitUntil(() => true);
        Assert.Contains(_f.Dialogs.Asked, a => a.StartsWith("İşlem sürüyor"));
        Assert.True(w.IsVisible); // o anki dosya bitene kadar açık
        gate.Set();
        Ui.WaitUntil(() => !w.IsVisible);
    }

    [AvaloniaFact]
    public void Undo_FromShell_RunsInApplyPage()
    {
        Make("a.pdf", new DateTime(2024, 3, 12));
        var w = OpenOrganize();
        ScanToConfirm(w);
        Ui.Click(Ui.Button(w, "Uygula · 1 işlem"));
        Ui.WaitUntil(() => Flow(w).ApplyTask is { IsCompleted: true });
        _f.Files.Journal = Flow(w).Apply!.Journal;
        _f.Dialogs.Answer = true;

        Ui.Click(w.FindControl<Button>("UndoButton")!);
        Ui.WaitUntil(() => Vm(w).CurrentPage is OrganizeFlowViewModel { ApplyTask.IsCompleted: true, Apply.Mode: ApplyMode.Undo });
        Assert.Contains("Geri alındı", Ui.Texts(w));
        Assert.True(File.Exists(Path.Combine(Src, "a.pdf")));
    }

    [AvaloniaFact]
    public void Clean_FlowKind_ShowsCleanTitles()
    {
        var w = Shell();
        Ui.Click(Ui.All<Button>(w).Where(b => Ui.Text(b) == "Başla →").ElementAt(1));
        Assert.Equal(FlowKind.Clean, Flow(w).Kind);
        var texts = Ui.Texts(w);
        Assert.Contains("Hangi klasörler?", texts);
        Assert.DoesNotContain("Nereden?", texts);
        Assert.DoesNotContain("Nereye?", texts);
        Snap.Save(w, "clean-folders");
    }
}
