using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

/// <summary>Kart takılınca kabuğun bandı ve İçe aktar: kaynağı kart olan Düzenle akışı.</summary>
public class CardImportShellTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_cardshell_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();
    public CardImportShellTests() => Directory.CreateDirectory(_tmp);
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    string Dir(string n) { var p = Path.Combine(_tmp, n); Directory.CreateDirectory(p); return p; }

    [Fact]
    public void Inserted_ShowsBanner_DismissHides()
    {
        var vm = new ShellViewModel(_f.Services);
        var card = new CameraCard(Dir("kart"), "NIKON D750");
        vm.CardsChanged(new[] { card });
        Assert.Equal(card, vm.Card);
        Assert.Equal("NIKON D750 takıldı", vm.CardText);

        vm.DismissCardCommand.Execute(null);
        Assert.Null(vm.Card);
        vm.CardsChanged(new[] { card });
        Assert.Null(vm.Card);
    }

    [Fact]
    public async Task Import_OpensOrganize_CardAsSource_LastArchive_KeepsCard()
    {
        var ar = Dir("arsiv");
        _f.Settings.Stored.AddRecent(new[] { Dir("eski") }, ar, DateTime.Now);
        _f.Settings.Stored.RecycleSource = true;
        var root = Dir("kart");
        Directory.CreateDirectory(Path.Combine(root, "DCIM", "100NIKON"));
        File.WriteAllText(Path.Combine(root, "DCIM", "100NIKON", "a.pdf"), "A");
        var vm = new ShellViewModel(_f.Services);
        vm.CardsChanged(new[] { new CameraCard(root, "NIKON") });

        vm.ImportCardCommand.Execute(null);

        var flow = Assert.IsType<OrganizeFlowViewModel>(vm.CurrentPage);
        Assert.Equal(new[] { root }, flow.Folders.ExistingSources);
        Assert.Equal(ar, flow.Folders.Archive);
        Assert.Null(vm.Card);

        await flow.ScanCommand.ExecuteAsync(null);
        flow.GoToConfirmCommand.Execute(null);
        Assert.False(flow.Confirm!.RecycleSource);
        flow.Confirm.RecycleSource = true;
        flow.Confirm.RecycleSource = false;
        Assert.True(_f.Settings.Stored.RecycleSource); // karttaki seçim genel ayarı değiştirmez
    }

    [Fact]
    public void Import_NoRecentArchive_ArchiveEmpty()
    {
        var root = Dir("kart");
        var vm = new ShellViewModel(_f.Services);
        vm.CardsChanged(new[] { new CameraCard(root, "K") });
        vm.ImportCardCommand.Execute(null);
        var flow = Assert.IsType<OrganizeFlowViewModel>(vm.CurrentPage);
        Assert.Null(flow.Folders.Archive);
        Assert.Equal(new[] { root }, flow.Folders.ExistingSources);
    }

    [Fact]
    public void Organize_FromHome_StillUsesSettingForRecycle()
    {
        var src = Dir("kaynak"); var ar = Dir("arsiv");
        File.WriteAllText(Path.Combine(src, "a.pdf"), "A");
        _f.Settings.Stored.RecycleSource = true;
        _f.Settings.Stored.AddRecent(new[] { src }, ar, DateTime.Now);
        var vm = new ShellViewModel(_f.Services);
        var home = (HomeViewModel)vm.CurrentPage;
        home.StartOrganizeCommand.Execute(home.LastOrganize);
        var flow = (OrganizeFlowViewModel)vm.CurrentPage;
        flow.ScanCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        flow.GoToConfirmCommand.Execute(null);
        Assert.True(flow.Confirm!.RecycleSource);
    }
}
