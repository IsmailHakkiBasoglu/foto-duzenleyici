using Avalonia;
using Avalonia.Media;
using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.Desktop;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        RunningMarker.Hold();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().WithAppFonts().LogToTrace();

    /// <summary>
    /// Mac'te Avalonia'nın varsayılanı Helvetica: büyük harflerin üstündeki işaretler (Ö, İ, Ğ) kırpılıyor. Helvetica Neue
    /// her Mac'te var ve doğru çiziyor. Windows'ta sistemin yazı tipi kalır.
    /// </summary>
    public static AppBuilder WithAppFonts(this AppBuilder b) =>
        OperatingSystem.IsMacOS() ? b.With(new FontManagerOptions { DefaultFamilyName = "Helvetica Neue" }) : b;
}
