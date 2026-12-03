using Avalonia;
using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.Desktop;

static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        RunningMarker.Hold();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}
