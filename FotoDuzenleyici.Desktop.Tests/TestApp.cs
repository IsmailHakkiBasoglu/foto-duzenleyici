using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

[assembly: Avalonia.Headless.AvaloniaTestApplication(typeof(FotoDuzenleyici.Tests.TestApp))]

namespace FotoDuzenleyici.Tests;

/// <summary>Uygulamanın kendi App sınıfı (stiller, dönüştürücüler, sayfa eşlemeleri), başsız platformda.</summary>
public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<FotoDuzenleyici.Desktop.App>()
        .UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

static class Ui
{
    public static T Show<T>(T w) where T : Window
    {
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return w;
    }

    public static IEnumerable<T> All<T>(Visual root) where T : Visual => root.GetVisualDescendants().OfType<T>();

    public static Button Button(Visual root, string text) =>
        All<Button>(root).First(b => b.IsEffectivelyVisible && Text(b) == text);

    /// <summary>Düğmenin görünen metni: düz içerik ya da içindeki TextBlock'lar.</summary>
    public static string Text(ContentControl c) => c.Content as string ??
        string.Join(" ", c.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).Where(t => !string.IsNullOrEmpty(t)));

    /// <summary>Gerçek fare tıklaması, düğmenin ortasına: devre dışı ya da örtülü düğme tıklanmaz.</summary>
    public static void Click(Control c)
    {
        Dispatcher.UIThread.RunJobs();
        var top = (Window)TopLevel.GetTopLevel(c)!;
        var p = c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), top)!.Value;
        top.MouseDown(p, Avalonia.Input.MouseButton.Left);
        top.MouseUp(p, Avalonia.Input.MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}

/// <summary>Görsel denetim: FD_SNAP klasörü verilmişse pencerenin görüntüsünü oraya PNG olarak yazar (CI'da yazmaz).</summary>
static class Snap
{
    public static void Save(Window w, string name)
    {
        var dir = Environment.GetEnvironmentVariable("FD_SNAP");
        if (string.IsNullOrEmpty(dir)) return;
        Directory.CreateDirectory(dir);
        Dispatcher.UIThread.RunJobs();
        w.CaptureRenderedFrame()?.Save(Path.Combine(dir, name + ".png"));
    }
}
