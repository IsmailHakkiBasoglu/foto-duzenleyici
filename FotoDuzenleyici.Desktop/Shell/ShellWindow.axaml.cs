using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;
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
