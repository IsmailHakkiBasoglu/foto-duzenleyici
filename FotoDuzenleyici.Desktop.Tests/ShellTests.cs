using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FotoDuzenleyici.Desktop.Shell;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

public class ShellTests
{
    readonly Fakes _f = new();

    ShellWindow NewShell() => Ui.Show(new ShellWindow(new ShellViewModel(_f.Services, null)));

    [AvaloniaFact]
    public void Shell_StartsOnHome()
    {
        var w = NewShell();
        Assert.Single(Ui.All<HomePage>(w));
        Snap.Save(w, "home");
    }

    [AvaloniaFact]
    public void Home_OrganizeCard_OpensFlow()
    {
        var w = NewShell();
        Ui.Click(Ui.All<Button>(w).First(b => Ui.Text(b) == "Başla →"));
        Assert.IsType<OrganizeFlowViewModel>(((ShellViewModel)w.DataContext!).CurrentPage);
    }

    [AvaloniaFact]
    public void ErrorBanner_ShowsAndDismisses()
    {
        var w = NewShell();
        var vm = (ShellViewModel)w.DataContext!;
        var banner = w.FindControl<Border>("ErrorBanner")!;
        Assert.False(banner.IsVisible);
        vm.ErrorMessage = "x";
        Dispatcher.UIThread.RunJobs();
        Assert.True(banner.IsVisible);
        Ui.Click(w.FindControl<Button>("ErrorClose")!);
        Assert.Null(vm.ErrorMessage);
        Assert.False(banner.IsVisible);
    }

    [AvaloniaFact]
    public void CardBanner_ShowsName_ImportOpensFlow()
    {
        var w = NewShell();
        var vm = (ShellViewModel)w.DataContext!;
        var banner = w.FindControl<Border>("CardBanner")!;
        Assert.False(banner.IsVisible);
        var root = Directory.CreateTempSubdirectory("fd_kart_").FullName;
        try
        {
            vm.CardsChanged(new[] { new FotoDuzenleyici.Core.CameraCard(root, "NIKON D750") });
            Dispatcher.UIThread.RunJobs();
            Assert.True(banner.IsVisible);
            Snap.Save(w, "kart");
            var text = banner.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Inlines?.Count > 0);
            Assert.Equal("NIKON D750 takıldı", text.Inlines!.OfType<Avalonia.Controls.Documents.Run>().First().Text);
            Ui.Click(w.FindControl<Button>("CardImport")!);
            var flow = Assert.IsType<OrganizeFlowViewModel>(vm.CurrentPage);
            Assert.Equal(new[] { root }, flow.Folders.ExistingSources);
            Assert.False(banner.IsVisible);
        }
        finally { Directory.Delete(root, true); }
    }

    [AvaloniaFact]
    public void InboxPanel_SetUp_ThenBanner_AfterPlacing()
    {
        var tmp = Directory.CreateTempSubdirectory("fd_gelen_").FullName;
        try
        {
            var inbox = Path.Combine(tmp, "gelen"); var archive = Path.Combine(tmp, "arsiv");
            Directory.CreateDirectory(inbox); Directory.CreateDirectory(archive);
            File.WriteAllText(Path.Combine(inbox, "a.jpg"), "A");
            File.SetLastWriteTime(Path.Combine(inbox, "a.jpg"), new DateTime(2024, 7, 3));
            _f.Recycle = p => File.Delete(p);
            _f.Folders.Next.Enqueue(inbox);
            _f.Folders.Next.Enqueue(archive);
            var w = NewShell();
            var vm = (ShellViewModel)w.DataContext!;

            Ui.Click(Ui.All<Button>(w).Single(b => b.Name == "InboxSetUp"));
            Dispatcher.UIThread.RunJobs();
            Assert.True(Ui.All<Button>(w).Single(b => b.Name == "InboxOff").IsVisible);

            var banner = w.FindControl<Border>("InboxBanner")!;
            Assert.False(banner.IsVisible);
            _ = vm.InboxTick(FotoDuzenleyici.Core.Inbox.Snapshot(inbox), DateTime.UtcNow);
            var run = vm.InboxTick(FotoDuzenleyici.Core.Inbox.Snapshot(inbox), DateTime.UtcNow);
            var until = DateTime.UtcNow.AddSeconds(30);
            while (!run.IsCompleted && DateTime.UtcNow < until) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
            Assert.True(run.IsCompleted);
            Dispatcher.UIThread.RunJobs();
            Assert.True(banner.IsVisible);
            Assert.Equal("Gelen kutusundan 1 dosya arşive yerleşti", w.FindControl<TextBlock>("InboxMessage")!.Text);
            Assert.True(w.FindControl<Button>("InboxUndo")!.IsVisible);
            Snap.Save(w, "gelen-kutusu");
        }
        finally { Directory.Delete(tmp, true); }
    }

    [AvaloniaFact]
    public void Theme_Koyu_SetsDarkVariant()
    {
        var w = NewShell();
        var vm = (ShellViewModel)w.DataContext!;
        try
        {
            vm.Theme = "Koyu";
            Assert.Equal(ThemeVariant.Dark, Application.Current!.RequestedThemeVariant);
            vm.Theme = "Açık";
            Assert.Equal(ThemeVariant.Light, Application.Current!.RequestedThemeVariant);
            vm.Theme = "Sistem";
            Assert.Equal(ThemeVariant.Default, Application.Current!.RequestedThemeVariant);
        }
        finally { Application.Current!.RequestedThemeVariant = ThemeVariant.Default; }
    }

    [AvaloniaFact]
    public void Settings_HasNoClassicItem()
    {
        var w = NewShell();
        var menu = (MenuFlyout)w.FindControl<Button>("MenuButton")!.Flyout!;
        var headers = menu.Items.OfType<MenuItem>().Select(i => i.Header as string).ToList();
        Assert.Contains("Tema: koyu", headers);
        Assert.DoesNotContain("Klasik görünüm", headers);
        Assert.Contains(headers, h => h?.StartsWith("Sürüm ") == true);
    }

    [AvaloniaFact]
    public void UiWait_ReturnsTaskResult()
    {
        int ticks = 0;
        var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(5), DispatcherPriority.Normal, (_, _) => ticks++);
        timer.Start();
        var r = UiWait.Run(Task.Run(async () => { await Task.Delay(50); return 7; }));
        timer.Stop();
        Assert.Equal(7, r);
        Assert.True(ticks > 0);
    }

    [AvaloniaFact]
    public void Confirm_WhileOpen_OwnerBlocked()
    {
        var w = NewShell();
        var vm = (ShellViewModel)w.DataContext!;
        var services = new AvaloniaServices();
        var home = Ui.All<Button>(w).First(b => Ui.Text(b) == "Başla →");
        bool ownerWasEnabled = true;
        Dispatcher.UIThread.Post(() =>
        {
            var dlg = MessageDialog.Open!;
            ownerWasEnabled = w.IsEnabled;
            // Diyalog açıkken ana penceredeki düğme tıklanamaz.
            Ui.Click(home);
            Ui.Click(Ui.Button(dlg, "Hayır"));
        }, DispatcherPriority.Background);
        var r = services.Confirm("Soru", "Emin misin?");
        Assert.False(r);
        Assert.False(ownerWasEnabled);
        Assert.IsType<HomeViewModel>(vm.CurrentPage);
        Assert.True(w.IsEnabled);
    }
}
