using Avalonia.Controls;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Açık pencereler, açılış sırasıyla: diyaloğun sahibi en üstteki (karşılaştırma penceresi açıksa o).</summary>
public static class WindowStack
{
    static readonly List<Window> Open = new();

    public static void Track(Window w)
    {
        w.Opened += (_, _) => { if (!Open.Contains(w)) Open.Add(w); };
        w.Closed += (_, _) => Open.Remove(w);
    }

    public static Window? Top => Open.LastOrDefault(w => w.IsVisible);
}
