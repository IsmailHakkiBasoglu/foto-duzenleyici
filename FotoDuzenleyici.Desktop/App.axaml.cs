using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using FotoDuzenleyici.Desktop.Shell;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop;

/// <summary>
/// Açılışta kabuk. Sayı ve tarih biçimi (12.458, 214,6 GB) bilgisayarın diliyle: Avalonia bağlamaları
/// <see cref="System.Globalization.CultureInfo.CurrentCulture"/>'ı kullanır, değiştirilmez.
/// </summary>
public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
        {
            // Beklenmeyen bir hata pencereyi kapatmasın: dosya durumu günlükte, devam ya da Geri Al mümkün kalır.
            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                e.Handled = true;
                var msg = e.Exception.Message;
                Dispatcher.UIThread.Post(() => MessageDialog.Info("Beklenmeyen hata",
                    msg + "\n\nYarıda kalan bir işlem varsa günlükten devam ettirilebilir ya da Geri Al ile geri alınabilir."));
            };
            var vm = new ShellViewModel(AvaloniaServices.Create(), StartArgs.Folder(d.Args ?? [], Directory.Exists));
            d.MainWindow = new ShellWindow(vm);
            _ = Video.VlcRuntime.LoadAsync(); // ilk video açılana kadar hazır olsun
        }
        base.OnFrameworkInitializationCompleted();
    }
}
