using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Gelen kutusu kabukta: Ana ekrandan kurulur, yoklamada yerleşir, bant ve Geri al.</summary>
public class InboxShellTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_inboxshell_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();
    readonly string _in, _ar;

    public InboxShellTests()
    {
        _in = Dir("gelen");
        _ar = Dir("arsiv");
        _f.Recycle = p => File.Delete(p);
    }
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    string Dir(string n) { var p = Path.Combine(_tmp, n); Directory.CreateDirectory(p); return p; }

    string Make(string name, string content)
    {
        var p = Path.Combine(_in, name);
        File.WriteAllText(p, content);
        var when = new DateTime(2024, 7, 3, 10, 0, 0);
        File.SetCreationTime(p, when);
        File.SetLastWriteTime(p, when);
        return p;
    }

    ShellViewModel Configured()
    {
        _f.Settings.Stored.InboxFolder = _in;
        _f.Settings.Stored.InboxArchive = _ar;
        return new ShellViewModel(_f.Services);
    }

    /// <summary>İki eş yoklama: ikincisi yerleştirir.</summary>
    static async Task Poll(ShellViewModel vm, string inbox)
    {
        await vm.InboxTick(Inbox.Snapshot(inbox), DateTime.UtcNow);
        await vm.InboxTick(Inbox.Snapshot(inbox), DateTime.UtcNow);
    }

    [Fact]
    public void SetUp_PicksFolder_UsesLastArchive_AsksOnce_Saves()
    {
        _f.Settings.Stored.AddRecent(new[] { Dir("eski") }, _ar, DateTime.Now);
        _f.Folders.Next.Enqueue(_in);
        var vm = new ShellViewModel(_f.Services);

        ((HomeViewModel)vm.CurrentPage).SetUpInboxCommand.Execute(null);

        Assert.Equal(_in, _f.Settings.Stored.InboxFolder);
        Assert.Equal(_ar, _f.Settings.Stored.InboxArchive);
        Assert.Contains(_f.Dialogs.Asked, q => q.Contains(_ar));
        var home = Assert.IsType<HomeViewModel>(vm.CurrentPage);
        Assert.True(home.HasInbox);
        Assert.Equal(_in, home.InboxFolder);
    }

    [Fact]
    public void SetUp_NoRecentArchive_AsksForArchive()
    {
        _f.Folders.Next.Enqueue(_in);
        _f.Folders.Next.Enqueue(_ar);
        var vm = new ShellViewModel(_f.Services);
        ((HomeViewModel)vm.CurrentPage).SetUpInboxCommand.Execute(null);
        Assert.Equal(_ar, _f.Settings.Stored.InboxArchive);
    }

    [Fact]
    public void SetUp_InsideArchive_Refused()
    {
        _f.Settings.Stored.AddRecent(new[] { Dir("eski") }, _ar, DateTime.Now);
        _f.Folders.Next.Enqueue(Path.Combine(_ar, "gelen"));
        var vm = new ShellViewModel(_f.Services);
        ((HomeViewModel)vm.CurrentPage).SetUpInboxCommand.Execute(null);
        Assert.Null(_f.Settings.Stored.InboxFolder);
        Assert.NotNull(vm.ErrorMessage);
    }

    [Fact]
    public void SetUp_Declined_NotSaved()
    {
        _f.Settings.Stored.AddRecent(new[] { Dir("eski") }, _ar, DateTime.Now);
        _f.Folders.Next.Enqueue(_in);
        _f.Dialogs.Answer = false;
        var vm = new ShellViewModel(_f.Services);
        ((HomeViewModel)vm.CurrentPage).SetUpInboxCommand.Execute(null);
        Assert.Null(_f.Settings.Stored.InboxFolder);
    }

    [Fact]
    public void TurnOff_ClearsSetting()
    {
        var vm = Configured();
        ((HomeViewModel)vm.CurrentPage).TurnOffInboxCommand.Execute(null);
        Assert.Null(_f.Settings.Stored.InboxFolder);
        Assert.False(((HomeViewModel)vm.CurrentPage).HasInbox);
    }

    [Fact]
    public async Task Tick_OnHome_Places_ShowsBanner()
    {
        var a = Make("a.jpg", "A");
        var vm = Configured();

        await Poll(vm, _in);

        Assert.False(File.Exists(a));
        Assert.Equal("Gelen kutusundan 1 dosya arşive yerleşti", vm.InboxText);
        Assert.NotNull(vm.InboxJournal);
        Assert.False(vm.InboxBusy);
    }

    [Fact]
    public async Task Tick_DuplicateAndFailure_InBannerText()
    {
        Make("a.jpg", "AYNI");
        var vm = Configured();
        await Poll(vm, _in);
        Make("b.jpg", "AYNI");
        await Poll(vm, _in);
        Assert.Equal("Gelen kutusundan 0 dosya arşive yerleşti · 1 kopya _Tekrarlar'a", vm.InboxText);
    }

    [Fact]
    public async Task Tick_FlowOpen_DoesNotPlace()
    {
        var a = Make("a.jpg", "A");
        var vm = Configured();
        ((HomeViewModel)vm.CurrentPage).OrganizeCardCommand.Execute(null);
        Assert.IsType<OrganizeFlowViewModel>(vm.CurrentPage);

        await Poll(vm, _in);

        Assert.True(File.Exists(a));
        Assert.Null(vm.InboxText);
    }

    [Fact]
    public async Task Tick_NotConfigured_DoesNothing()
    {
        var a = Make("a.jpg", "A");
        var vm = new ShellViewModel(_f.Services);
        await Poll(vm, _in);
        Assert.True(File.Exists(a));
    }

    [Fact]
    public async Task Tick_ReadOnlyArchive_ShowsError_NoMove()
    {
        var a = Make("a.jpg", "A");
        _f.CanWrite = d => !d.StartsWith(_ar);
        var vm = Configured();
        await Poll(vm, _in);
        Assert.True(File.Exists(a));
        Assert.NotNull(vm.ErrorMessage);
    }

    [Fact]
    public async Task Undo_ReturnsFileToInbox_HidesBanner()
    {
        var a = Make("a.jpg", "A");
        var vm = Configured();
        await Poll(vm, _in);

        await vm.UndoInboxCommand.ExecuteAsync(null);
        var flow = Assert.IsType<OrganizeFlowViewModel>(vm.CurrentPage);
        await flow.ApplyTask!;

        Assert.True(File.Exists(a));
        Assert.Null(vm.InboxText);
    }

    [Fact]
    public async Task OpenArchive_OpensFolder_Dismiss_Hides()
    {
        Make("a.jpg", "A");
        var vm = Configured();
        await Poll(vm, _in);
        vm.OpenInboxArchiveCommand.Execute(null);
        Assert.Equal(new[] { _ar }, _f.Shell.Opened);
        vm.DismissInboxCommand.Execute(null);
        Assert.Null(vm.InboxText);
    }

    /// <summary>Geri dönen dosyalar yeniden yerleşmesin: geri alma gelen kutusunu kapatır.</summary>
    [Fact]
    public async Task Undo_TurnsInboxOff_FileStays()
    {
        var a = Make("a.jpg", "A");
        var vm = Configured();
        await Poll(vm, _in);

        await vm.UndoInboxCommand.ExecuteAsync(null);
        await ((OrganizeFlowViewModel)vm.CurrentPage).ApplyTask!;
        Assert.Null(_f.Settings.Stored.InboxFolder);
        Assert.Contains("Gelen kutusu kapatıldı", vm.ErrorMessage);

        vm.GoHomeCommand.Execute(null);
        await Poll(vm, _in);
        Assert.True(File.Exists(a));
    }

    [Fact]
    public async Task Undo_OtherFoldersJournal_KeepsInboxOn()
    {
        var other = Dir("baska");
        File.WriteAllText(Path.Combine(other, "x.jpg"), "X");
        var r = Inbox.Place(other, Inbox.Snapshot(other), new PlanOptions { DestinationRoot = _ar }, p => File.Delete(p), DateTime.Now);
        var vm = Configured();
        _f.Files.Journal = r.Journal;

        await vm.UndoCommand.ExecuteAsync(null);
        await ((OrganizeFlowViewModel)vm.CurrentPage).ApplyTask!;

        Assert.True(File.Exists(Path.Combine(other, "x.jpg")));
        Assert.Equal(_in, _f.Settings.Stored.InboxFolder);
    }

    [Fact]
    public async Task Tick_ArchiveMissing_NotRecreated_PlacesWhenBack()
    {
        var a = Make("a.jpg", "A");
        Directory.Delete(_ar);
        var vm = Configured();
        await Poll(vm, _in);
        Assert.False(Directory.Exists(_ar));
        Assert.True(File.Exists(a));
        Assert.Contains(_ar, vm.ErrorMessage);

        vm.DismissErrorCommand.Execute(null);
        await Poll(vm, _in);
        Assert.Null(vm.ErrorMessage); // her yoklamada yinelenmez

        Directory.CreateDirectory(_ar);
        await Poll(vm, _in);
        Assert.False(File.Exists(a));
    }

    /// <summary>Çöpü olmayan disk: kaynak kalır; her yeni dosyada _Tekrarlar'a bir kopyası daha düşmesin.</summary>
    [Fact]
    public async Task Tick_SourceCannotBeRecycled_TurnsInboxOff()
    {
        var a = Make("a.jpg", "A");
        _f.Recycle = _ => throw new IOException("çöp yok");
        var vm = Configured();
        await Poll(vm, _in);

        Assert.True(File.Exists(a));
        Assert.Equal("Gelen kutusundan 1 dosya arşive yerleşti", vm.InboxText);
        Assert.Null(_f.Settings.Stored.InboxFolder);
        Assert.Contains("çöpe gönderilemedi", vm.ErrorMessage);
    }

    [Fact]
    public async Task Busy_BlocksOrganizeAndClassic_CloseAsksOnceToWait()
    {
        Make("a.jpg", "A");
        using var entered = new ManualResetEventSlim();
        using var go = new ManualResetEventSlim();
        _f.Recycle = p => { entered.Set(); go.Wait(TimeSpan.FromSeconds(10)); File.Delete(p); };
        var vm = Configured();
        await vm.InboxTick(Inbox.Snapshot(_in), DateTime.UtcNow);
        var run = vm.InboxTick(Inbox.Snapshot(_in), DateTime.UtcNow);
        try
        {
            Assert.True(entered.Wait(TimeSpan.FromSeconds(10)));
            ((HomeViewModel)vm.CurrentPage).OrganizeCardCommand.Execute(null);
            Assert.IsType<HomeViewModel>(vm.CurrentPage);
            Assert.NotNull(vm.ErrorMessage);
            vm.OpenClassicCommand.Execute(null);
            Assert.Equal(0, _f.Shell.Classic);
            Assert.Equal(CloseDecision.WaitThenClose, vm.RequestClose());
            Assert.Equal(CloseDecision.Stay, vm.RequestClose());
        }
        finally { go.Set(); }
        await run;
        Assert.Equal(CloseDecision.Close, vm.RequestClose());
    }

    [Fact]
    public async Task Undo_Declined_KeepsBanner()
    {
        Make("a.jpg", "A");
        var vm = Configured();
        await Poll(vm, _in);
        _f.Dialogs.Answer = false;
        await vm.UndoInboxCommand.ExecuteAsync(null);
        Assert.NotNull(vm.InboxText);
        Assert.NotNull(vm.InboxJournal);
        Assert.Equal(_in, _f.Settings.Stored.InboxFolder);
    }

    [Fact]
    public void SetUp_ConfirmText_SaysExistingFilesIncluded()
    {
        _f.Settings.Stored.AddRecent(new[] { Dir("eski") }, _ar, DateTime.Now);
        _f.Folders.Next.Enqueue(_in);
        var vm = new ShellViewModel(_f.Services);
        ((HomeViewModel)vm.CurrentPage).SetUpInboxCommand.Execute(null);
        Assert.Contains(_f.Dialogs.Asked, q => q.Contains("Şu anda içinde olanlar"));
    }

    /// <summary>Yerleştirme sürerken gelen dosya sonraki yoklamada alınır, "denendi" sayılmaz.</summary>
    [Fact]
    public async Task Tick_FileArrivesDuringRun_PlacedNext()
    {
        Make("a.jpg", "A");
        string? late = null;
        _f.Recycle = p => { File.Delete(p); late ??= Make("gec.jpg", "GEC"); };
        var vm = Configured();
        await Poll(vm, _in);
        Assert.True(File.Exists(late));
        await Poll(vm, _in);
        Assert.False(File.Exists(late));
    }

    [Fact]
    public async Task Tick_DialogOpen_Waits()
    {
        var a = Make("a.jpg", "A");
        var vm = Configured();
        var open = false;
        vm.DialogOpen = () => open;
        // Disk denetlenirken onay açılıyor.
        _f.CanWrite = _ => open = true;
        vm = new ShellViewModel(_f.Services) { DialogOpen = () => open };
        await Poll(vm, _in);
        Assert.True(File.Exists(a));
        Assert.Null(vm.InboxText);

        _f.CanWrite = null;
        open = false;
        vm = new ShellViewModel(_f.Services) { DialogOpen = () => open };
        await Poll(vm, _in);
        Assert.False(File.Exists(a));
    }

    [Fact]
    public async Task Close_DuringDiskCheck_NothingStarts()
    {
        var a = Make("a.jpg", "A");
        using var entered = new ManualResetEventSlim();
        using var go = new ManualResetEventSlim();
        _f.CanWrite = _ => { entered.Set(); go.Wait(TimeSpan.FromSeconds(10)); return true; };
        var vm = Configured();
        await vm.InboxTick(Inbox.Snapshot(_in), DateTime.UtcNow);
        var run = vm.InboxTick(Inbox.Snapshot(_in), DateTime.UtcNow);
        try
        {
            Assert.True(entered.Wait(TimeSpan.FromSeconds(10)));
            Assert.Equal(CloseDecision.WaitThenClose, vm.RequestClose());
        }
        finally { go.Set(); }
        await run;
        Assert.True(File.Exists(a));
        Assert.Null(vm.InboxText);
    }

    [Fact]
    public async Task Undo_SettingCannotBeSaved_DoesNotStart()
    {
        var a = Make("a.jpg", "A");
        var vm = Configured();
        await Poll(vm, _in);
        _f.Settings.ThrowOnSave = true;
        await vm.UndoInboxCommand.ExecuteAsync(null);
        var flow = (OrganizeFlowViewModel)vm.CurrentPage;
        await flow.ApplyTask!;
        Assert.False(File.Exists(a));
        Assert.Contains("geri alma başlamadı", flow.Apply!.ErrorMessage);
        Assert.Equal(_in, vm.Settings.InboxFolder);
    }

    /// <summary>Kutu bir bağlantıdan, geri alınan iş aynı klasöre giden başka bir bağlantıdan: yine kapanır.</summary>
    [Fact]
    public async Task Undo_JournalThroughAnotherLink_TurnsInboxOff()
    {
        var (l1, l2) = (Path.Combine(_tmp, "bag1"), Path.Combine(_tmp, "bag2"));
        try { Directory.CreateSymbolicLink(l1, _in); Directory.CreateSymbolicLink(l2, _in); } catch (IOException) { return; }
        Make("a.jpg", "A");
        var r = Inbox.Place(l1, Inbox.Snapshot(l1), new PlanOptions { DestinationRoot = _ar }, p => File.Delete(p), DateTime.Now);
        Assert.Equal(1, r.Moved);
        var vm = Configured();
        _f.Settings.Stored.InboxFolder = l2;
        vm = new ShellViewModel(_f.Services);
        _f.Files.Journal = r.Journal;

        await vm.UndoCommand.ExecuteAsync(null);
        await ((OrganizeFlowViewModel)vm.CurrentPage).ApplyTask!;

        Assert.Null(_f.Settings.Stored.InboxFolder);
    }

    /// <summary>Bekleyen dosyanın yarım işinden vazgeçilince dosya değişmeden de yerleşir.</summary>
    [Fact]
    public async Task Waiting_JobAbandoned_PlacedAfterReturningHome()
    {
        var a = Make("a.jpg", "A");
        var journal = Path.Combine(_ar, "_Gunluk", "islem-1.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(journal)!);
        File.WriteAllText(journal, System.Text.Json.JsonSerializer.Serialize(new JournalEntry
            { Source = a, Target = Path.Combine(_ar, "2024", "a.jpg"), Action = "Move", State = "Planned" }) + "\n");
        var vm = Configured();
        await Poll(vm, _in);
        Assert.True(File.Exists(a));

        Executor.Abandon(journal);
        vm.GoHomeCommand.Execute(null);
        await Poll(vm, _in);

        Assert.False(File.Exists(a));
    }

    /// <summary>Yerleştirme sürerken Kapat: kalan dosyalara dokunulmaz, yerleşen geri alınabilir, yarım iş kalmaz.</summary>
    [Fact]
    public async Task TurnOff_WhilePlacing_StopsRest()
    {
        foreach (var n in new[] { "a", "b", "c" }) Make(n + ".jpg", n + n);
        using var first = new ManualResetEventSlim();
        using var go = new ManualResetEventSlim();
        _f.Recycle = p => { File.Delete(p); first.Set(); go.Wait(5000); };
        var vm = Configured();
        var home = (HomeViewModel)vm.CurrentPage;

        var run = Poll(vm, _in);
        Assert.True(first.Wait(5000));
        home.TurnOffInboxCommand.Execute(null);
        go.Set();
        await run;

        Assert.Equal(2, Inbox.Snapshot(_in).Count);
        Assert.Null(_f.Settings.Stored.InboxFolder);
        Assert.NotNull(vm.InboxJournal);
        Assert.Contains("1 dosya", vm.InboxText);
        Assert.Empty(Executor.FindUnfinished(_ar));
    }

    /// <summary>Uygulama açıkken komut satırından Geri Al: bellekteki eski ayarla yeniden yerleştirilmez.</summary>
    [Fact]
    public async Task Tick_TurnedOffInSettingsFile_NotPlaced()
    {
        var a = Make("a.jpg", "A");
        var path = Path.Combine(_tmp, "ayarlar.json");
        var store = new JsonSettingsStore(path);
        store.Save(new AppSettings { InboxFolder = _in, InboxArchive = _ar });
        var vm = new ShellViewModel(_f.Services with { Settings = store });
        Assert.Equal(_in, Inbox.TurnOffFor(path, [a]));

        await Poll(vm, _in);

        Assert.True(File.Exists(a));
        Assert.False(((HomeViewModel)vm.CurrentPage).HasInbox);
        Assert.Contains("komut satırından", vm.ErrorMessage);
    }

    /// <summary>Dışarıdan kapatılan kutuyu ilgisiz bir ayar kaydı (tema) açmaz; kullanıcı yeniden açabilir.</summary>
    [Fact]
    public void Save_AfterOutsideTurnOff_DoesNotReopen_UserCan()
    {
        var path = Path.Combine(_tmp, "ayarlar.json");
        new JsonSettingsStore(path).Save(new AppSettings { InboxFolder = _in, InboxArchive = _ar });
        var store = new JsonSettingsStore(path);
        var s = store.Load();
        Inbox.TurnOffFor(path, [Path.Combine(_in, "a.jpg")]);

        s.Theme = "Koyu";
        store.Save(s);
        Assert.Null(s.InboxFolder);
        Assert.Null(new JsonSettingsStore(path).Load().InboxFolder);
        Assert.Equal("Koyu", new JsonSettingsStore(path).Load().Theme);

        (s.InboxFolder, s.InboxArchive) = (_in, _ar);
        store.Save(s);
        store.Save(s);
        Assert.Equal(_in, new JsonSettingsStore(path).Load().InboxFolder);
    }
}
