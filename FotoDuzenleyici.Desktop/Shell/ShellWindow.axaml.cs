using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

public partial class ShellWindow : Window
{
    readonly ShellViewModel _vm;

    public ShellWindow(ShellViewModel vm)
    {
        InitializeComponent();
        WindowStack.Track(this);
        _vm = vm;
        DataContext = vm;
        var menu = (MenuFlyout)MenuButton.Flyout!;
        menu.Items.OfType<MenuItem>().Last().Header =
            "Sürüm " + (Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "?");
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ShellViewModel.Theme)) ApplyTheme(); };
        ApplyTheme();
        _cardTimer = new DispatcherTimer(TimeSpan.FromSeconds(2), DispatcherPriority.Background, (_, _) => PollCards());
        _inboxTimer = new DispatcherTimer(TimeSpan.FromSeconds(5), DispatcherPriority.Background, (_, _) => PollInbox());
        Opened += (_, _) => { PollCards(); _cardTimer.Start(); _inboxTimer.Start(); };
        Closed += (_, _) => { _cardTimer.Stop(); _inboxTimer.Stop(); };
    }

    readonly DispatcherTimer _inboxTimer;
    bool _inboxPolling;

    /// <summary>Gelen kutusu iş parçacığında listelenir; yerleştirme bitmeden yeni yoklama başlamaz.</summary>
    async void PollInbox()
    {
        if (_inboxPolling || _vm.Settings.InboxFolder is not { } folder) return;
        _inboxPolling = true;
        try
        {
            var now = await Task.Run(() => Inbox.Snapshot(folder));
            // Geri Al onayı gibi bir diyalog açıkken başlamaz: evet denince iki iş çakışırdı.
            if (!UiWait.IsWaiting) await _vm.InboxTick(now, DateTime.UtcNow);
        }
        catch (Exception) { }
        finally { _inboxPolling = false; }
    }

    readonly DispatcherTimer _cardTimer;
    bool _polling;

    /// <summary>Takılı kartlar iş parçacığında listelenir (yavaş disk pencereyi dondurmasın); önceki bitmeden yenisi başlamaz.</summary>
    async void PollCards()
    {
        if (_polling) return;
        _polling = true;
        try { _vm.CardsChanged(await Task.Run(CameraCards.Mounted)); }
        catch (Exception) { }
        finally { _polling = false; }
    }

    void ApplyTheme()
    {
        if (Application.Current is { } app)
            app.RequestedThemeVariant = _vm.Theme switch { "Koyu" => ThemeVariant.Dark, "Açık" => ThemeVariant.Light, _ => ThemeVariant.Default };
    }

    void Theme_Click(object? sender, RoutedEventArgs e) => _vm.Theme = (string)((MenuItem)sender!).Tag!;

    /// <summary>
    /// Uygulama sürüyorsa önce sorulur; durdurulursa iş bitince pencere kendiliğinden kapanır. Mac'te ⌘Q da buraya
    /// gelir: kapanış iptal edilirse uygulama da kapanmaz.
    /// </summary>
    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        var running = _vm.RunningTask;
        switch (_vm.RequestClose())
        {
            case CloseDecision.Close:
                base.OnClosing(e);
                return;
            case CloseDecision.Stay:
                e.Cancel = true;
                return;
            case CloseDecision.WaitThenClose:
                // O anki dosya bitirilsin; bekleme sürerken yeniden kapatılmak istenirse model "Stay" der.
                e.Cancel = true;
                if (running is not null) { try { await running; } catch { } }
                Close();
                return;
        }
    }
}
