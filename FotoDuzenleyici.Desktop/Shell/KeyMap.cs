using Avalonia.Input;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Kısayolların sistemlere göre karşılığı: Windows'taki Ctrl Mac'te ⌘; Delete Mac'te ⌫ ile de; F11 Mac'te ⌃⌘F ile de.</summary>
public static class KeyMap
{
    public static bool Mac => OperatingSystem.IsMacOS();

    public static bool IsDelete(Key key, KeyModifiers mods, bool mac) => key == Key.Delete || mac && key == Key.Back;

    public static bool IsFullscreen(Key key, KeyModifiers mods, bool mac) =>
        key == Key.F11 || mac && key == Key.F && mods == (KeyModifiers.Control | KeyModifiers.Meta);

    public static KeyModifiers CommandModifier(bool mac) => mac ? KeyModifiers.Meta : KeyModifiers.Control;

    public static bool IsDelete(KeyEventArgs e) => IsDelete(e.Key, e.KeyModifiers, Mac);
    public static bool IsFullscreen(KeyEventArgs e) => IsFullscreen(e.Key, e.KeyModifiers, Mac);
}
